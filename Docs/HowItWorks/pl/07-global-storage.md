# 07 · Magazyn globalny

**W jednym zdaniu:** wszystkie surowce kolonii leżą w jednym wspólnym magazynie, w którym każdy surowiec ma własną pojemność; magazyn przyjmuje tylko tyle, ile się zmieści, i wydaje koszt w całości albo wcale.

**Stan:** magazyn powstaje przy starcie gry i dostaje zapas startowy. Stawianie budynków płaci z niego koszt budowy (zob. 05), a fabryki biorą z niego materiały i oddają do niego wyroby (zob. 10). Jego zawartość widać w HUD (zob. 08). Każdy postawiony silos zwiększa pojemność przedmiotów.

## Po co nam to

W naszej grze nie ma transportu między budynkami (GDD, rozdział 7). Wiertło wydobywa żelazo, a żelazo od razu jest dostępne dla każdej budowy i każdej fabryki. Potrzebujemy więc jednego miejsca, które wie, ile czego kolonia ma, i pilnuje trzech zasad:

- nie można mieć więcej, niż mieści magazyn;
- nie można wydać czegoś, czego nie ma;
- budowa nie może zabrać połowy kosztu i utknąć, bo zabrakło drugiego surowca.

Z magazynu będą korzystać prawie wszystkie systemy: stawianie budynków (koszty), produkcja (materiały i wyroby), energia (zapas na noc, zob. 09) i koloniści (codzienna żywność i woda, zob. 11). Dlatego musi działać pewnie i być dobrze przetestowany.

## Jak to działa

1. **Jedna pula.** Magazyn zna wszystkie surowce z bazy danych gry (zob. 06) i dla każdego pamięta jedną liczbę całkowitą: ile sztuk leży w magazynie. Na początku wszystkie są zerami.
2. **Pojemność surowca.** Każdy surowiec ma własną pojemność, niezależną od innych. Przykład: żelazo mieści się do 500 sztuk, a stal do 400. Pełny magazyn żelaza nie zabiera miejsca stali. Do tego każdy stojący silos zwiększa pojemność każdego przedmiotu (kategoria `Item`, zob. 06) o tę samą stałą wartość; opisuje to podrozdział „Premia do pojemności (silosy)” poniżej.
3. **Dodawanie.** `Add(surowiec, ilość)` wkłada tyle, ile mieści się w wolnym miejscu tego surowca, i zwraca nadmiar, czyli sztuki, które się nie zmieściły. Przykład: w magazynie jest 180 wody na 200 miejsc, dodajemy 25, więc wchodzi 20, a `Add` zwraca 5. Fabryka do nadmiaru nie dopuszcza: wstrzymuje oddanie wyrobów, dopóki się nie zmieszczą (zob. 10).
4. **Sprawdzanie kosztu.** `CanAfford(koszt)` odpowiada, czy w magazynie jest każdy surowiec z listy w wymaganej ilości. Niczego nie zmienia, więc stawianie budynków pyta o to w każdej klatce, żeby pokolorować podgląd (zob. 05).
5. **Wydawanie „wszystko albo nic”.** `TryRemove(koszt)` najpierw sprawdza całą listę. Jeśli czegokolwiek brakuje, zwraca `false` i niczego nie zabiera. Jeśli wszystko jest, zabiera każdą pozycję i zwraca `true`. Przykład: fabryka kosztuje 30 żelaza i 10 stali, a mamy 100 żelaza i 4 stali. `TryRemove` zwraca `false`, a w magazynie dalej jest 100 żelaza.
   Bilans energii (zob. 09) potrzebuje prostszego wydawania: w każdym ticku zabiera najwyżej kilka jednostek jednego surowca. Służy do tego `Remove(surowiec, ilość)`. Nie zwraca `false`: bilans sam sprawdza wcześniej, czy energii wystarczy, więc próba zabrania więcej, niż jest, to błąd w kodzie i kończy się wyjątkiem. `Remove` nie tworzy listy, więc nie zajmuje pamięci w każdym ticku.
6. **Zdarzenie po każdej zmianie.** Gdy ilość jakiegoś surowca naprawdę się zmieni, magazyn wysyła przez szynę zdarzeń (zob. 03) komunikat `StoredAmountChanged`: który surowiec i ile go teraz jest. HUD go słucha i odświeża tylko zmieniony surowiec, zamiast sprawdzać magazyn w każdej klatce (zob. 08). Gdy nic się nie zmieniło (np. dodano 0 albo surowiec już jest pełny), komunikatu nie ma.
7. **Ustawienia i zapas startowy.** Plik `StorageSettings.asset` zawiera dwie listy: pojemność każdego surowca oraz zapas startowy, czyli surowce na początek nowej gry. `GameBootstrap` (zob. 04) tworzy magazyn i wywołuje `AddStartingStock()`. Przy wczytaniu zapisu zapas startowy nie jest dodawany, bo zawartość magazynu przychodzi z zapisu.
8. **Sprawdzanie ustawień.** `StorageSettings.Validate()` działa jak sprawdzanie bazy danych gry (zob. 06): zwraca listę problemów, po jednym zdaniu na problem. Każdy surowiec z bazy danych musi mieć pojemność co najmniej 1, żadna pozycja nie może się powtarzać, a zapas startowy każdego surowca musi zmieścić się w jego pojemności. `GameBootstrap` sprawdza to razem z bazą danych gry i przy błędach nie uruchamia gry.
9. **Stan do zapisu gry.** `CaptureState()` zwraca listę surowców, których jest więcej niż zero, z ich ilościami (`GlobalStorageState`). `Restore(stan)` robi odwrotnie: najpierw sprawdza cały stan (nieznany surowiec, ujemna ilość albo ten sam surowiec dwa razy to błąd i nic się nie zmienia), a potem zastępuje całą zawartość magazynu. W pliku zapisu każdy surowiec jest zapisany jako identyfikator i ilość (zob. 12).
10. **Więcej niż pojemność po wczytaniu.** Jeśli zapis ma więcej danego surowca, niż obecnie mieści magazyn (np. projektant zmniejszył pojemność), `Restore` zostawia zapisaną ilość. Gracz niczego nie traci, a `Add` po prostu nie przyjmie więcej tego surowca, dopóki jego ilość nie spadnie poniżej pojemności.
11. **Błędy programisty.** Nieznany surowiec, ujemna ilość albo ten sam surowiec dwa razy w jednym koszcie oznaczają błąd w kodzie, a nie sytuację w grze. Wtedy magazyn rzuca wyjątek z opisem, zamiast po cichu zgadywać, co miało się stać. Natomiast „za mało surowców” to zwykła sytuacja w grze, więc `TryRemove` zwraca wtedy `false`.

### Premia do pojemności (silosy)

GDD (rozdział 7) mówi, że każdy silos zwiększa pojemność magazynu dla przedmiotów o stałą wartość.

- **Skąd się bierze liczba.** Każdy typ budynku ma w danych pole `ItemCapacityBonus`, czyli premię do pojemności (zob. 06). Silos ma 200, pozostałe budynki 0. Kod nigdzie nie sprawdza, czy budynek „jest silosem”; liczy się tylko to pole. Gdyby inny budynek też miał powiększać magazyn, wystarczy wpisać mu liczbę w Inspectorze.
- **Jak liczy magazyn.** `GlobalStorage` pamięta jedną liczbę: łączną premię dla przedmiotów. Pojemność przedmiotu to wartość z `StorageSettings.asset` plus ta premia. Żywności, wody i energii premia nie dotyczy. Przykład: żelazo mieści 500, a stal 400. Po postawieniu dwóch silosów żelazo mieści 900, a stal 800; woda dalej 200.
- **Kto zmienia premię.** Rejestr budynków (`BuildingRegistry`, zob. 05). Gdy budynek staje, rejestr wywołuje `AddItemCapacityBonus` z premią tego budynku, a gdy budynek znika, `RemoveItemCapacityBonus`. Stawianie, usuwanie i wczytywanie zapisu przechodzą przez te same dwa miejsca, więc premia zawsze odpowiada budynkom, które naprawdę stoją.
- **Komunikat o zmianie pojemności.** Po każdej zmianie premii magazyn wysyła przez szynę zdarzeń komunikat `StorageCapacityChanged` (surowiec i jego nowa pojemność), po jednym dla każdego przedmiotu. HUD od razu pokazuje nową pojemność (zob. 08).
- **Rozebranie silosu przy pełnym magazynie.** Jeśli po usunięciu silosu w magazynie jest więcej, niż mieści nowa pojemność, ilość zostaje (decyzja z 3 grudnia 2026). Przykład: stoją dwa silosy, w magazynie jest 850 żelaza na 900 miejsc. Gracz usuwa jeden silos: pojemność spada do 700, a żelaza dalej jest 850. `Add` nie przyjmie więcej żelaza, dopóki jego ilość nie spadnie poniżej 700. To ta sama zasada co przy wczytaniu zapisu (punkt 10).
- **Premia nie trafia do zapisu gry.** Wynika z budynków, które stoją, a budynki są w zapisie (zob. 05). Przy wczytaniu rejestr najpierw usuwa stare budynki (premia spada do 0), a potem stawia zapisane (premia rośnie o ich wartości). Gdyby premia była zapisana osobno, mogłaby przestać zgadzać się z budynkami.
- **Błędy programisty.** Ujemna premia albo zdjęcie większej premii, niż dodano, rzuca wyjątek. W poprawnej grze to się nie zdarza, bo sprawdzanie danych (zob. 06) nie przepuszcza ujemnej wartości.

### Wartości zastępcze

Pojemność: żelazo 500, stal 400, żywność 200, woda 200, energia 1000. Zapas startowy: 100 żelaza, 20 stali, 50 żywności, 50 wody, 0 energii. Przy obecnych kosztach (zob. 06) wystarcza to na kilka budynków, potem surowców zabraknie; ręczne sprawdzenie w dokumencie 05 korzysta właśnie z tego. Wszystkie liczby są w `StorageSettings.asset` i można je zmienić w Inspectorze bez programisty. Premia silosu: 200 dla każdego przedmiotu, w `Assets/_Project/Data/Buildings/Silo.asset`.

### Najważniejsze klasy

| Klasa | Zadanie |
| --- | --- |
| `GlobalStorage` | Magazyn: `Holds`, `GetAmount`, `GetCapacity`, `GetFreeSpace`, `CanAfford`, `TryRemove`, `Remove`, `Add`, `AddItemCapacityBonus`, `RemoveItemCapacityBonus`, `AddStartingStock`, `CaptureState`, `Restore`. Zwykła klasa C#, bez Unity. |
| `StoredAmountChanged` | Komunikat szyny zdarzeń: surowiec i jego nowa ilość. |
| `StorageCapacityChanged` | Komunikat szyny zdarzeń: surowiec i jego nowa pojemność. |
| `BuildingRegistry` (w `Colony.Building`) | Dodaje premię budynku przy stawianiu i wczytywaniu, a zdejmuje ją przy usuwaniu (zob. 05). |
| `GlobalStorageState` | Zawartość magazynu w jednej chwili, do zapisu gry. |
| `StorageSettings` | Plik danych: pojemność każdego surowca i zapas startowy, oraz `Validate()`. **Create > Colony > Storage Settings**. |
| `ResourceAmountListCheck` | Wspólne sprawdzanie list „surowiec i ilość” dla kosztów budowy, pojemności i zapasu startowego. |
| `GameBootstrap` | Sprawdza ustawienia magazynu razem z bazą danych gry, tworzy magazyn i dodaje zapas startowy. |

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| Jedna wspólna pojemność na kategorię (np. 500 na wszystkie przedmioty razem) | Rozważaliśmy to najpierw. Wtedy dużo żelaza zabierałoby miejsce stali i gracz musiałby pilnować proporcji. Zespół wybrał osobny limit dla każdego surowca: jest czytelniejszy na pasku surowców i łatwiej go balansować. |
| Pojemność zapisana w pliku każdego surowca (`ResourceDefinition`) | Też by działało, ale wszystkie liczby magazynu są teraz w jednym pliku, `StorageSettings.asset`, więc projektant zmienia je w jednym miejscu. |
| Osobne magazyny w budynkach i transport | GDD wprost wyklucza transport. Kosztowałoby to dużo pracy (ścieżki, pojazdy) przy niewielkim zysku dla gry ekonomicznej. |
| Wydawanie koszt po koszcie, bez sprawdzenia całości | Przy braku drugiego surowca pierwszy byłby już zabrany. Trzeba by go oddawać, a łatwo przy tym o błąd. „Wszystko albo nic” wyklucza ten problem. |
| Wyjątek, gdy brakuje surowców | Brak surowców to normalna sytuacja w grze, nie błąd. Wyjątki zostawiamy na błędy w kodzie; na sytuacje w grze odpowiadamy wynikiem (`false`). |
| HUD sprawdza magazyn w każdej klatce | Działałoby, ale byłoby niepotrzebną pracą co klatkę. Komunikat przychodzi tylko wtedy, gdy coś się zmieni. |
| Liczby zmiennoprzecinkowe (np. 9,5 wody) | Liczby całkowite są dokładne, a sztuki materiału i tak są całe. Energia produkowana co tick wymaga ułamków, ale bilans energii liczy je sam w cząstkach i oddaje magazynowi tylko całe jednostki (zob. 09). |
| Przycinanie do pojemności przy wczytaniu | Gracz po cichu straciłby surowce. Zostawiamy zapisane ilości i po prostu nie przyjmujemy więcej. |
| Magazyn liczy silosy albo sprawdza identyfikator `silo` | Magazyn musiałby wiedzieć, czym jest silos, a tekst jako warunek w kodzie łatwo zepsuć literówką. Pole w danych budynku działa dla każdego budynku bez zmian w kodzie. |
| Premia w pliku `StorageSettings` z odwołaniem do pliku silosu | Wszystkie liczby magazynu byłyby w jednym pliku, ale silos stałby się wyjątkiem w kodzie. Zespół wybrał pole na budynku (3 grudnia 2026). |
| Premia zapisywana w stanie magazynu | Ta sama informacja byłaby w zapisie dwa razy (budynki i premia) i mogłaby się nie zgadzać. Liczymy ją z budynków. |
| Wyrzucenie nadmiaru albo zakaz rozbiórki silosu przy pełnym magazynie | Wyrzucenie zabrałoby graczowi surowce bez ostrzeżenia. Zakaz wymagałby nowego komunikatu dla gracza. Zostawienie ilości jest najprostsze i zgodne z zasadą wczytywania. |
| Magazyn sam słucha zdarzeń rejestru budynków | Moduł magazynu (`Colony.Economy`) nie może znać modułu budynków (`Colony.Building`), bo to budynki zależą od magazynu, a nie odwrotnie (zob. 02). Dlatego to rejestr woła magazyn. |
| **Jedna pula, osobna pojemność każdego surowca, wydawanie „wszystko albo nic”, komunikaty o zmianach (wybrane)** | Proste zasady, zgodne z GDD, łatwe do przetestowania i do wyjaśnienia graczowi. |

## Gdzie to jest w projekcie

- `Assets/_Project/Scripts/Economy/`: `GlobalStorage`, `StoredAmountChanged`, `StorageCapacityChanged`, `GlobalStorageState`.
- `Assets/_Project/Scripts/Building/BuildingRegistry.cs`: dodaje i zdejmuje premię do pojemności.
- `Assets/_Project/Data/Buildings/Silo.asset`: premia silosu (pole Item Capacity Bonus).
- `Assets/_Project/Scripts/Data/`: `StorageSettings`, `ResourceAmountListCheck`.
- `Assets/_Project/Data/StorageSettings.asset`: pojemności i zapas startowy, przypisane do `Game Bootstrap` w `Main.unity`.
- `Assets/_Project/Scripts/Game/GameBootstrap.cs`: tworzy magazyn.
- `Assets/_Project/Tests/EditMode/Economy/GlobalStorageTests.cs`, `Assets/_Project/Tests/EditMode/Data/StorageSettingsTests.cs`, `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`, `Assets/_Project/Tests/EditMode/Building/BuildingRegistryTests.cs`: testy.

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), 94 dla tego dokumentu (1005 w całym projekcie):

- `GlobalStorageTests` (66): nowy magazyn jest pusty; magazyn nie powstanie, gdy surowiec nie ma pojemności; dodawanie z wolnym miejscem, dokładnie do pojemności i ponad nią (nadmiar wraca); pełne żelazo nie blokuje stali; wolne miejsce to pojemność minus ilość; `CanAfford` przy nadmiarze, dokładnie wystarczającej ilości, braku jednej sztuki i pustym koszcie; `TryRemove` zabiera wszystko albo nic i wtedy nie wysyła komunikatów; komunikat ma właściwy surowiec i nową ilość, a dodanie 0 lub do pełnego surowca nie wysyła żadnego; zapas startowy; zapis i wczytanie dają te same ilości; wczytanie ponad pojemność zostawia ilość; błędne dane (nieznany surowiec, ujemna ilość, powtórzony surowiec, brak argumentu) rzucają wyjątek i niczego nie zmieniają; premia do pojemności podnosi pojemność każdego przedmiotu i nie zmienia innych kategorii, dwie premie się sumują, po premii do pełnego przedmiotu da się dołożyć, każda zmiana wysyła jeden komunikat na przedmiot (premia 0 żadnego), zdjęcie premii przywraca pojemność bazową i zostawia zapas ponad nową pojemnością, a ujemna premia i zdjęcie większej premii, niż dodano, rzucają wyjątek; `Remove` zostawia resztę, zabranie wszystkiego daje 0 i jeden komunikat, zabranie 0 nie wysyła komunikatu, a zabranie więcej, niż jest, ujemna ilość i nieznany surowiec rzucają wyjątek; `Holds` odpowiada „tak” dla surowca, z którym magazyn powstał, i „nie” dla każdego innego, a brak surowca jest błędem.
- `BuildingRegistryTests` (8 dla tego dokumentu): postawienie silosu podnosi pojemność, dwa silosy podnoszą ją dwa razy; budynek bez premii i odrzucone postawienie jej nie zmieniają; usunięcie silosu ją obniża; wczytanie zapisu liczy premię tylko z wczytanych budynków, także gdy wcześniej stały inne, a błędny zapis jej nie zmienia.
- `StorageSettingsTests` (19): każdy surowiec ma własną pojemność; brak pojemności i brak surowca rzucają wyjątek; poprawne dane nie dają problemów; surowiec bez pojemności, pojemność 0 i ujemna, powtórzona pojemność, pozycja zapasu bez surowca, surowiec spoza bazy, powtórzony surowiec w zapasie, ilość 0 i zapas większy niż pojemność dają po jednym problemie; zapas równy pojemności jest poprawny; `HasCapacity` odpowiada „tak” dla surowca z listy i „nie” dla brakującego, a brak argumentu jest błędem.
- `ProjectSetupTests.StorageSettingsAsset_ProjectData_IsValidForTheGameDatabase`: prawdziwy plik `StorageSettings.asset` istnieje i pasuje do bazy danych gry.

Sprawdzenie ręczne:

1. Otwórz `Main.unity` i wciśnij Play. Konsola jest pusta. HUD w lewym górnym rogu pokazuje zapas startowy z pojemnościami, np. „Iron 100 / 500” (zob. 08).
2. Zaznacz `Assets/_Project/Data/StorageSettings.asset` i na liście Capacity Array ustaw wodzie (Water) 10. Wciśnij Play: konsola pokaże błąd „the starting stock holds 50 'Water', more than its capacity of 10”, a gra nie wystartuje. Przywróć 200.
3. Wciśnij Play i postaw silos (klawisz 1): wiersze żelaza i stali w HUD zmieniają się na „90 / 700” i „20 / 600”, a żywność, woda i energia zostają bez zmian. Usuń silos prawym przyciskiem myszy: pojemności wracają do 500 i 400, a żelaza zostaje 90, bo usunięcie niczego nie zwraca.
4. Przeczytaj test `TryRemove_OneResourceShort_ReturnsFalseAndRemovesNothing` w `GlobalStorageTests.cs`: pokazuje zasadę „wszystko albo nic” na liczbach.

## Pytania, które mogą paść

**Dlaczego magazyn jest jeden dla całej kolonii?** Tak zakłada projekt gry (GDD, rozdział 7): nie ma transportu, a gracz zarządza ekonomią, nie logistyką. Jedna pula jest też łatwa do pokazania na pasku surowców.

**Dlaczego każdy surowiec ma osobną pojemność, a nie jedną wspólną na przedmioty?** Taką decyzję podjął zespół (1 grudnia 2026). Gracz widzi przy każdym surowcu jego własny limit, a zapełnienie jednego nie blokuje innych. Silos zwiększa limit każdego przedmiotu o tyle samo.

**Czy silos zwiększa też miejsce na żywność, wodę albo energię?** Nie. GDD mówi tylko o przedmiotach. Jak rośnie pojemność żywności, wody i energii, to wciąż otwarte pytanie.

**Co się stanie, gdy gracz rozbierze silos, a magazyn jest pełny?** Nic nie znika. Pojemność spada, ale zapas zostaje; magazyn po prostu nie przyjmie więcej tego przedmiotu, dopóki gracz go nie zużyje poniżej nowej pojemności.

**Dlaczego premii silosów nie ma w zapisie gry?** Bo wynika z budynków, które już są w zapisie. Po wczytaniu rejestr stawia budynki od nowa, a każdy silos dodaje swoją premię. Jedno źródło prawdy oznacza, że premia i budynki nie mogą się rozjechać.

**Co się dzieje, gdy surowiec jest pełny?** `Add` przyjmuje tyle, ile się zmieści, i zwraca resztę. Nic nie znika po cichu: ten, kto dodaje, wie, ile się nie zmieściło. Fabryka nie dopuszcza do nadmiaru: gotowy przedmiot czeka w swoim miejscu produkcji, aż w magazynie zmieszczą się wszystkie jego wyroby (`GetFreeSpace`), i dopiero wtedy je oddaje (decyzja z 2026-12-03, zob. 10). Wiertnica robi tak samo: skończony cykl wydobycia czeka, aż zmieści się cała porcja (decyzja z 2026-12-22, zob. 15).

**Dlaczego budowa nie może zabrać części kosztu?** Bo wtedy przy braku drugiego surowca kolonia straciłaby pierwszy bez budynku. `TryRemove` sprawdza całą listę, zanim cokolwiek zabierze.

**Skąd HUD wie, że coś się zmieniło?** Z komunikatu `StoredAmountChanged` na szynie zdarzeń. Magazyn nie wie, że HUD istnieje; to HUD go słucha. Dzięki temu logika gry nie zależy od interfejsu.

**Dlaczego magazyn nie jest systemem tickowanym?** Sam z siebie nic nie robi w czasie. Zmieniają go inne systemy: produkcja, bilans energii (który sam jest tickowany, zob. 09), koloniści i budowanie. Dlatego to zwykła klasa, którą te systemy dostaną od `GameBootstrap`.

**Gdzie projektant zmieni pojemność albo zapas startowy?** W `Assets/_Project/Data/StorageSettings.asset`, w Inspectorze, na listach Capacity Array i Starting Stock Array. Nowy surowiec trzeba tam dopisać z pojemnością; jeśli ktoś zapomni, gra wypisze błąd i nie wystartuje, a test projektu też to zgłosi.

**Jak magazyn trafia do zapisu gry?** `CaptureState()` zwraca listę „surowiec i ilość”, a `Restore()` ją przywraca. Przy zapisie (F5) surowce są zamieniane na identyfikatory (zob. 06) i trafiają do pliku zapisu (zob. 12).

**Dlaczego przy wczytaniu nie przycinamy ilości do pojemności?** Gracz straciłby surowce bez ostrzeżenia, np. po zmianie pojemności w nowej wersji gry albo po rozebraniu silosu. Lepiej zostawić zapisane ilości i nie przyjmować więcej, dopóki nie zrobi się miejsce.
