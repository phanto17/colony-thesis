# 10 · Kolejka produkcji

**W jednym zdaniu:** każda fabryka ma własną kolejkę zleceń, a jej miejsca produkcji po kolei robią przedmioty: biorą wejścia z magazynu, gdy przedmiot się zaczyna, i oddają wyjścia, gdy się kończy, o ile zmieszczą się w magazynie.

**Stan:** prototyp. Kolejka działa w scenie głównej: gracz klika fabrykę, wybiera przepis i liczbę sztuk, a fabryka je robi. Fabryka na poziomie 1 robi jeden przedmiot naraz, na poziomie 2 dwa, ale ulepszania jeszcze nie ma, więc w grze każda fabryka ma poziom 1. Bez zasilania cała produkcja stoi. Załoga fabryki nie jest jeszcze sprawdzana, bo nie ma kolonistów (zadanie T07). Jest jeden przepis zastępczy: stal.

## Po co nam to

Fabryka to serce gospodarki (GDD, rozdział 9): wiertnice wydobywają surowce (zob. 15), a fabryka zamienia je na materiały budowlane, części i Tools. Bez niej gracz miałby tylko to, co wykopie, i nie mógłby zbudować droższych budynków (np. turbiny wiatrowej, która potrzebuje stali).

GDD opisuje, jak to ma wyglądać dla gracza: wybiera przepis, ustala liczbę sztuk i dodaje zlecenie do kolejki. Każdy przedmiot potrzebuje surowców i czasu. Fabryka na poziomie 1 robi jeden przedmiot naraz, na poziomie 2 dwa. Potrzebujemy więc reguły, która:

- pamięta zlecenia każdej fabryki w kolejności dodania;
- w każdym ticku posuwa robione przedmioty i zaczyna następne;
- pobiera i oddaje surowce do magazynu globalnego (zob. 07);
- staje, gdy kolonia nie ma zasilania (zob. 09).

## Jak to działa

1. **Jedna kolejka na fabrykę.** Gdy gracz stawia fabrykę, rejestr budynków (zob. 05) tworzy dla niej kolejkę produkcji (`ProductionQueue`) i przekazuje ją systemowi produkcji (`ProductionSystem`), który w każdym ticku ją uruchamia. Gdy fabryka znika, jej kolejka przestaje działać. Każda fabryka ma więc własne zlecenia, tak jak w GDD.
2. **Miejsca produkcji.** Kolejka ma tyle miejsc produkcji (slotów), ile przedmiotów fabryka robi naraz na swoim poziomie. Ta liczba jest w danych budynku (zob. 06): fabryka ma 1 na poziomie 1 i 2 na poziomie 2. Budynek ma kolejkę tylko wtedy, gdy na poziomie 1 robi co najmniej jeden przedmiot; dzięki temu kod nigdzie nie sprawdza, czy budynek „jest fabryką”.
3. **Zlecenie.** Gracz dodaje zlecenie: przepis i liczbę sztuk, np. 3 × stal. Zlecenie trafia na koniec kolejki. W tej chwili nic nie jest pobierane z magazynu.
4. **Jeden tick kolejki.** W każdym ticku z zasilaniem każde miejsce produkcji po kolei:
   1. jeśli jest wolne, próbuje zacząć następny przedmiot z **pierwszego** zlecenia: zabiera z magazynu jego wejścia (wszystkie albo nic, zob. 07) i odejmuje jedną sztukę od zlecenia; zlecenie, w którym nie zostały już sztuki do zaczęcia, znika z kolejki;
   2. jeśli robi przedmiot, posuwa go o jeden tick;
   3. jeśli przedmiot jest gotowy, wkłada do magazynu wszystkie jego wyjścia, ale tylko wtedy, gdy wszystkie się zmieszczą; wtedy miejsce od razu, w tym samym ticku, zaczyna następny przedmiot, żeby żaden tick nie przepadł.
5. **Czas w tickach.** Przepis ma czas w sekundach (np. 10 s). Kolejka zamienia go na ticki, gdy przedmiot się zaczyna: 10 s przy ticku 0,1 s to 100 ticków. Czas jest zaokrąglany do najbliższego ticka, a bardzo krótki przepis trwa co najmniej 1 tick. Zaokrąglanie jest napisane raz, w klasie `TickDuration`, i wydobycie używa tego samego kodu (zob. 15). Przykład: zlecenie dodane między tickami; w pierwszym ticku przedmiot się zaczyna (żelazo maleje o 2), a w setnym ticku stal trafia do magazynu.
6. **Brak surowców.** Gdy magazyn nie ma wejść pierwszego zlecenia, miejsce zostaje wolne i nic nie jest pobierane. Kolejka zapamiętuje wtedy, że **czeka na materiały**, a panel fabryki to pokazuje. Późniejsze zlecenia nie przeskakują pierwszego: kolejka idzie ściśle po kolei. Gdy surowce się pojawią, przedmiot zaczyna się w następnym ticku.
7. **Pełny magazyn.** Gdy gotowe wyjścia nie mieszczą się w magazynie, przedmiot czeka w swoim miejscu (stan „storage full”) i nic nie przepada. Miejsce jest w tym czasie zajęte. Gdy w magazynie zwolni się miejsce, przedmiot trafia do niego, a miejsce zaczyna następny. To odpowiedź na otwarte pytanie z magazynu „co robi produkcja z nadmiarem” (decyzja z 3 grudnia 2026).
8. **Brak zasilania.** System produkcji w każdym ticku pyta bilans energii (zob. 09), czy kolonia ma zasilanie. Jeśli nie, żadna kolejka nie rusza: postęp się nie zmienia, nic się nie zaczyna i nic nie jest oddawane. Postęp nie przepada; gdy zasilanie wraca, przedmiot jest robiony dalej. System produkcji jest dodany do symulacji po bilansie energii i po wydobyciu (zob. 15), więc tick, w którym zabraknie energii, już zatrzymuje produkcję.
9. **Kilka fabryk.** Kolejki działają w kolejności, w jakiej postawiono fabryki. Gdy surowców wystarczy tylko na jeden przedmiot, dostaje je fabryka postawiona najwcześniej.
10. **Anulowanie zlecenia.** Gracz może anulować zlecenie z kolejki. Znikają sztuki, których jeszcze nie zaczęto. Przedmiot, który już jest w miejscu produkcji, zostaje dokończony. Nie ma czego zwracać, bo niezaczęte sztuki nic nie pobrały.
11. **Usunięcie fabryki.** Gdy gracz usuwa fabrykę, znika ona razem z kolejką. Surowce w przedmiotach, które były w trakcie robienia, przepadają, zgodnie z zasadą „przy usuwaniu nic nie wraca” (zob. 05).
12. **Stan do zapisu gry.** Kolejka zapisuje się razem ze swoją fabryką (zob. 05): lista zleceń (przepis i liczba sztuk do zaczęcia) oraz każde miejsce produkcji (przepis albo puste, ticki zrobione i ticki potrzebne). Ticki potrzebne są zapisane, więc przedmiot zaczęty przed zmianą czasu przepisu kończy się tak, jak go zaczęto. `Restore` najpierw sprawdza cały stan (liczba miejsc zgodna z poziomem fabryki, każde zlecenie z przepisem i co najmniej jedną sztuką, ticki, które mają sens) i przy błędzie niczego nie zmienia. Znacznik „czeka na materiały” nie jest zapisywany: liczy się na nowo w następnym ticku. Sam system produkcji nie ma własnego stanu do zapisu.

### Panel fabryki

Gracz klika lewym przyciskiem stojącą fabrykę (jej podstawę, tak jak przy usuwaniu, zob. 05). Zamiast próby postawienia budynku po prawej stronie ekranu otwiera się panel fabryki (`FactoryPanelView`, zob. 08):

- tytuł z nazwą i poziomem, np. „Factory · level 1”, i przycisk zamknięcia „×”;
- przycisk dla każdego przepisu z bazy danych gry, np. „Steel: 2 Iron → 1 Steel · 10 s”; wybrany przepis ma zieloną ramkę;
- liczba sztuk z przyciskami „−” i „+” (od 1 do 99; to ograniczenie panelu, a nie reguła gry) i przycisk „Add order”;
- czerwone ostrzeżenie: „No power: production paused” albo „Waiting for materials”; brak zasilania ma pierwszeństwo, bo zatrzymuje wszystko;
- „Making now”: jeden wiersz na miejsce produkcji, np. „Idle”, „Steel 40%” albo „Steel: storage full”;
- „Queue”: zlecenia w kolejności, np. „Steel × 3”, każde z przyciskiem „Cancel”, albo „No orders”.

Panel tylko woła publiczne metody kolejki (`AddOrder`, `CancelOrder`) i czyta jej stan; reguły są w kolejce. Odczytuje stan w każdej klatce, ale tekst buduje od nowa tylko wtedy, gdy coś się zmieniło, tak jak HUD. Kliknięcia w panel nie trafiają w świat za nim. Gdy fabryka zostanie usunięta, jej panel sam się zamyka.

### Wartości zastępcze

- Fabryka: 1 przedmiot naraz na poziomie 1, 2 na poziomie 2 (`Factory.asset`, grupa pól „Production”).
- Przepis stal: 2 żelaza na 1 stal w 10 s (zob. 06).
- Fabryka zużywa 2 jednostki energii na sekundę (zob. 09), więc bez źródła energii kolonia traci zasilanie po pół sekundy.

### Najważniejsze klasy

| Klasa | Zadanie |
| --- | --- |
| `ProductionSystem` (w `Colony.Economy`) | System symulacji (`ISimulationSystem`): `CreateQueue`, `AddQueue`, `RemoveQueue`, `Tick`, `IsPaused`. Uruchamia kolejki stojących fabryk, gdy kolonia ma zasilanie. |
| `ProductionQueue` | Kolejka jednej fabryki: `AddOrder`, `CancelOrder`, `Orders`, `Slots`, `IsWaitingForMaterials`, `CaptureState`, `Restore`. Tu są reguły z punktów 4 do 7. |
| `ProductionOrder` | Jedno zlecenie: przepis i liczba sztuk do zaczęcia. |
| `ProductionSlot` | Jedno miejsce produkcji: przepis, ticki zrobione i potrzebne, stan. |
| `ProductionSlotStatus` | Trzy stany miejsca: `Idle` (wolne), `Working` (robi), `WaitingForSpace` (gotowe, czeka na miejsce w magazynie). |
| `ProductionQueueState`, `ProductionOrderState`, `ProductionSlotState` | Stan kolejki do zapisu gry. |
| `BuildingDefinition` (w `Colony.Data`) | `ProductionSlotsAtLevelOne`, `ProductionSlotsAtLevelTwo`, `GetProductionSlots(poziom)`, `HasProductionQueue` (zob. 06). |
| `PlacedBuilding`, `BuildingRegistry` (w `Colony.Building`) | Postawiony budynek ma poziom i, jeśli jest fabryką, kolejkę; rejestr ją tworzy, uruchamia, zatrzymuje i zapisuje (zob. 05). |
| `FactoryPanelView`, `FactoryPanelText` (w `Colony.UI`) | Panel fabryki i jego teksty (zob. 08). |
| `BuildingPlacementController` (w `Colony.Game`) | Kliknięcie fabryki otwiera panel zamiast stawiać budynek. |

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| Jedna wspólna kolejka dla całej kolonii, z miejscami wszystkich fabryk | Prostszy interfejs, ale GDD mówi o kolejce fabryki i o poziomie fabryki. Zespół wybrał kolejkę dla każdej fabryki (3 grudnia 2026). |
| Pełny magazyn: nadmiar przepada | Tak robi energia (zob. 09), ale gracz traciłby surowce, które już wydał na wejścia, i nie wiedziałby dlaczego. Zespół wybrał czekanie: nic nie ginie, a gracz widzi „storage full”. |
| Pełny magazyn: nie zaczynać przedmiotu, którego wyjście się teraz nie mieści | Zasada sprawdzałaby przyszłość, a magazyn może się zmienić, zanim przedmiot się skończy. Czekanie gotowego przedmiotu jest prostsze i zawsze poprawne. |
| Pobierać wejścia wszystkich sztuk przy dodaniu zlecenia | Zlecenie 50 sztuk zablokowałoby magazyn na długo, a anulowanie wymagałoby zwrotów. Pobieranie przy zaczęciu przedmiotu jest prostsze i nie wymaga zwrotów. |
| Późniejsze zlecenie przeskakuje pierwsze, gdy temu brakuje surowców | Gracz nie wiedziałby, co fabryka zrobi następnie. Ścisła kolejność jest przewidywalna i łatwa do wyjaśnienia; gracz może anulować albo przesunąć zlecenie sam. |
| Czas przedmiotu liczony w sekundach z ułamkiem | Suma 0,1 s po 100 tickach nie musi dać dokładnie 10,0 (zob. 09). Całe ticki są dokładne i testy mogą sprawdzić konkretny tick. |
| Fabryka częściowo działa przy słabym zasilaniu | Bilans energii zna tylko „jest albo nie ma zasilania” (zob. 09), więc produkcja zachowuje się tak samo. |
| Kolejka w budynku (`Colony.Building`) | Produkcja to gospodarka, a moduł budynków ma tylko stawiać i usuwać. Kolejka jest w `Colony.Economy`, a rejestr budynków tylko ją tworzy i przekazuje, tak jak sumy bilansu energii. |
| Poziom 2 bez pola w danych, np. „zawsze dwa razy więcej” | GDD podaje liczby dla fabryki, ale inne budynki mogą kiedyś działać inaczej. Dwie liczby w danych są jasne i projektant je zmieni bez programisty. |
| **Kolejka dla każdej fabryki, wejścia przy zaczęciu, ścisła kolejność, czekanie na miejsce w magazynie, pauza bez zasilania (wybrane)** | Mało zasad, każdą da się wyjaśnić jednym zdaniem i sprawdzić testem. |

## Gdzie to jest w projekcie

- `Assets/_Project/Scripts/Economy/`: `ProductionSystem`, `ProductionQueue`, `ProductionOrder`, `ProductionSlot`, `ProductionSlotStatus`, `ProductionQueueState`, `ProductionOrderState`, `ProductionSlotState`.
- `Assets/_Project/Scripts/Data/BuildingDefinition.cs`, `BuildingDefinitionCheck.cs`: liczba miejsc produkcji na każdym poziomie i jej sprawdzanie.
- `Assets/_Project/Scripts/Building/`: `PlacedBuilding` (poziom i kolejka), `PlacedBuildingState`, `BuildingRegistry`.
- `Assets/_Project/Scripts/UI/FactoryPanelView.cs`, `FactoryPanelText.cs`; `Assets/_Project/UI/FactoryPanel.uxml`, `FactoryPanel.uss`: panel fabryki.
- `Assets/_Project/Scripts/Game/BuildingPlacementController.cs`: kliknięcie fabryki; `GameBootstrap.cs`: tworzy system produkcji po bilansie energii i po systemie wydobycia.
- `Assets/_Project/Data/Buildings/Factory.asset`: liczba miejsc produkcji fabryki.
- `Main.unity`: obiekt `Factory Panel` (UI Document i `FactoryPanelView`), przypisany do `Game Bootstrap`.
- `Assets/_Project/Tests/EditMode/Economy/ProductionQueueTests.cs`, `ProductionSystemTests.cs`, `ProductionTestColony.cs`; `Assets/_Project/Tests/EditMode/Building/BuildingRegistryProductionTests.cs`; `Assets/_Project/Tests/EditMode/Data/GameDatabaseBuildingRulesTests.cs`; `Assets/_Project/Tests/EditMode/UI/FactoryPanelTextTests.cs`: testy.

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), 112 dla tego dokumentu (1005 w całym projekcie). Testy przesuwają czas przez `Simulation.Step`. Przepis stal w testach to 2 żelaza na 1 stal w 100 tickach.

- `ProductionQueueTests` (37): dodanie zlecenia niczego nie pobiera; zlecenie na 0 albo −1 sztuk, bez przepisu albo z przepisem o czasie 0 lub „nie liczba” rzuca wyjątek; pierwszy tick zabiera wejścia jednej sztuki; tick przed końcem nie ma jeszcze stali, a w setnym ticku stal jest w magazynie i miejsce jest wolne; zlecenie 3 sztuk daje jedną stal co 100 ticków; dwa miejsca robią dwie sztuki naraz; zlecenia są robione w kolejności dodania; przepis krótszy niż tick trwa 1 tick, a 0,26 s trwa 3 ticki; brak wejść nic nie pobiera i ustawia „czeka na materiały”; późniejsze zlecenie nie przeskakuje pierwszego; surowce dodane później pozwalają zacząć; pusta kolejka nie czeka na materiały; pełny magazyn zatrzymuje gotowy przedmiot bez strat, a gdy zwolni się miejsce, przedmiot trafia do magazynu i następny zaczyna się w tym samym ticku; anulowanie usuwa niezaczęte sztuki, a zaczęta się kończy; anulowanie cudzego albo pustego zlecenia rzuca wyjątek; zapis i odtworzenie dają tę samą kolejkę; stan z inną liczbą miejsc, zleceniem bez przepisu albo z mniej niż jedną sztuką, niemożliwymi tickami albo tickami w wolnym miejscu jest odrzucany; odtworzony gotowy przedmiot dalej czeka na miejsce; zlecenie anulowane po rozpoczęciu jednej sztuki znika z listy, a ta sztuka i tak zostaje dokończona; brak zapisanego stanu albo stan bez zleceń lub bez miejsc jest błędem.
- `ProductionSystemTests` (20): błędne argumenty konstruktora; kolejka z 1 i 2 miejscami, a z 0 miejsc rzuca wyjątek; kolejka utworzona, ale niedodana nie działa; dodanie dwa razy i usunięcie niedodanej rzuca wyjątek; usunięta kolejka przestaje działać; z zasilaniem produkcja nie jest wstrzymana; bez zasilania postęp stoi, ale nie przepada, i nic się nie zaczyna; po powrocie zasilania przedmiot jest robiony dalej od tego samego ticka; przy dwóch fabrykach surowce dostaje ta dodana wcześniej; dodanie albo usunięcie bez kolejki i nieskończona długość ticka są błędami.
- `BuildingRegistryProductionTests` (19) i `BuildingRegistryTests` (1): postawiona fabryka ma poziom 1 i pustą kolejkę z jednym miejscem, a inne budynki nie mają kolejki; kolejka postawionej fabryki działa, a po usunięciu fabryki przestaje; zapis fabryki zawiera poziom i kolejkę, a innego budynku nie zawiera kolejki; odtworzona fabryka robi przedmiot dalej, a stara kolejka już nie działa; fabryka na poziomie 2 ma dwa miejsca; poziom 0 i 3, poziom 2 budynku bez ulepszeń, fabryka bez kolejki, kolejka u budynku, który nic nie robi, i kolejka z błędną liczbą miejsc są odrzucane bez żadnej zmiany; `PlacedBuilding` sam odrzuca brak kolejki, złą liczbę miejsc, kolejkę u zwykłego budynku i zbyt wysoki poziom; rejestr bez systemu produkcji rzuca wyjątek.
- `GameDatabaseBuildingRulesTests` (13 dla tego dokumentu): 1 i 2 miejsca przy poziomie maksymalnym 2 oraz 1 miejsce przy poziomie maksymalnym 1 są poprawne; ujemna liczba miejsc, miejsca na poziomie 2 u budynku bez ulepszeń, mniej miejsc na poziomie 2 niż na 1 i miejsca tylko na poziomie 2 dają po jednym problemie; `GetProductionSlots` zwraca liczbę dla poziomu, a dla poziomu 0 i 3 rzuca wyjątek; `HasProductionQueue` zależy od liczby miejsc na poziomie 1.
- `FactoryPanelTextTests` (22): tytuł, przepis z jednym i z kilkoma wejściami, czas z ułamkiem, stany miejsca, procent zaokrąglany w dół, zlecenie, kolejność ostrzeżeń; nieznany stan miejsca i brak nazwy są błędami.

Sprawdzenie ręczne:

1. Otwórz `Main.unity` i wciśnij Play. Postaw fabrykę (klawisz 3). Po pół sekundy w HUD pojawia się „No power”: fabryka zużywa 2 jednostki energii na sekundę, a magazyn energii jest pusty.
2. Kliknij lewym przyciskiem podstawę fabryki. Po prawej otwiera się panel „Factory · level 1” z przepisem „Steel: 2 Iron → 1 Steel · 10 s” i czerwonym „No power: production paused”.
3. Kliknij „+” dwa razy (liczba 3) i „Add order”. W kolejce jest „Steel × 3”, miejsce pokazuje „Idle”, a żelazo w HUD się nie zmienia.
4. Postaw dwie turbiny wiatrowe (klawisz 6). „No power” znika, żelazo od razu maleje o 2, a wiersz miejsca pokazuje rosnący procent. Po 10 sekundach stal rośnie o 1, kolejka pokazuje „Steel × 1”, a żelazo znów maleje o 2.
5. Kliknij „Cancel” przy zleceniu. Kolejka pokazuje „No orders”, a przedmiot w miejscu produkcji kończy się i stal rośnie jeszcze o 1.
6. Usuń fabrykę prawym przyciskiem: panel się zamyka.
7. Zatrzymaj grę, w `Assets/_Project/Data/Buildings/Factory.asset` ustaw Production Slots At Level Two na 0 i wciśnij Play: konsola pokaże „Building 'Factory': it has 0 production slot(s) at level 2, fewer than the 1 at level 1.”, a gra nie wystartuje. Przywróć 2.
8. Przeczytaj test `Tick_SpaceFreesUp_DeliversAndStartsTheNextItemOnTheSameTick` w `ProductionQueueTests.cs`: pokazuje czekanie na miejsce w magazynie krok po kroku.

## Pytania, które mogą paść

**Kiedy fabryka zabiera surowce?** W chwili, gdy przedmiot się zaczyna, a nie gdy gracz dodaje zlecenie. Zlecenie 10 sztuk zabiera wejścia jednej sztuki naraz.

**Co się dzieje, gdy magazyn stali jest pełny?** Gotowy przedmiot czeka w swoim miejscu, aż zmieszczą się wszystkie jego wyjścia. Nic nie przepada, a panel pokazuje „storage full”. Inne miejsca tej fabryki dalej pracują.

**Co, gdy brakuje żelaza?** Miejsce zostaje wolne, nic nie jest pobierane, a panel pokazuje „Waiting for materials”. Gdy żelazo się pojawi, przedmiot zaczyna się w następnym ticku.

**Dlaczego późniejsze zlecenie nie wskoczy przed pierwsze, któremu brakuje surowców?** Żeby kolejka była przewidywalna: fabryka robi rzeczy w kolejności, w jakiej gracz je zlecił. Gracz może anulować pierwsze zlecenie, jeśli chce coś innego.

**Co robi poziom 2?** Daje drugie miejsce produkcji, więc fabryka robi dwa przedmioty naraz. Jeden przedmiot nie trwa krócej (GDD, rozdział 9). Ulepszania jeszcze nie ma; testy sprawdzają poziom 2 przez wczytanie stanu.

**Dlaczego bez zasilania stoi cała produkcja, a nie tylko jedna fabryka?** Bo zasilanie jest wspólne dla całej kolonii (zob. 09). Postęp przedmiotów nie przepada, tylko czeka.

**Czy anulowanie oddaje surowce?** Nie musi: anulowane są tylko sztuki, których jeszcze nie zaczęto, a te nic nie pobrały. Przedmiot w trakcie robienia zostaje dokończony.

**Ile trwa przedmiot i dlaczego w tickach?** Tyle, ile mówi przepis, zamienione na ticki: 10 s to 100 ticków. Całe ticki są dokładne, a sekundy z ułamkiem nie zawsze sumują się do równej liczby (zob. 09).

**Skąd fabryka wie, co może robić?** Każda fabryka może robić każdy przepis z bazy danych gry (zob. 06). Gdy laboratorium zacznie odblokowywać przepisy (faza 3), ta lista będzie krótsza.

**Czy produkcja jest w zapisie gry?** Tak: kolejka każdej fabryki, z postępem każdego miejsca, zapisuje się razem z fabryką (zob. 05). W pliku zapisu przepisy są zapisane jako identyfikatory, a wolne miejsce ma pusty identyfikator (zob. 12).

**Dlaczego załoga fabryki nic nie zmienia?** Bo koloniści są na razie tylko liczbą (zob. 11) i nie da się ich jeszcze przydzielić do budynków. Gdy powstanie przydział, produkcja będzie też sprawdzać, czy fabryka ma załogę.
