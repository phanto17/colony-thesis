# 15 · Wydobycie

**W jednym zdaniu:** każda wiertnica stojąca na złożu odlicza cykl wydobycia, a po jego zakończeniu dodaje do magazynu globalnego porcję surowca tego złoża, o ile cała porcja się zmieści i kolonia ma zasilanie.

**Stan:** prototyp. Wydobycie działa w scenie głównej: wiertnica postawiona na złożu żelaza dodaje 1 żelazo co 5 sekund gry. Złoża się nie wyczerpują. Załoga wiertnicy nie jest jeszcze sprawdzana, bo nie ma przydzielania kolonistów do budynków. Na ekranie nie ma nowego elementu: gracz widzi wydobycie po rosnącej liczbie żelaza w HUD. Jest jedno złoże zastępcze: złoże żelaza.

## Po co nam to

Pętla gospodarki z GDD (rozdział 9) zaczyna się od wiertnic: wiertnice wydobywają surowce, surowce trafiają do magazynu, a fabryka robi z nich materiały. Do tej pory wiertnicę dało się postawić na złożu (zob. 05), ale nic nie robiła. Żelaza mogło więc tylko ubywać: gracz wydawał zapas startowy na budynki i na stal, a nowego żelaza nie dostawał.

Potrzebujemy reguły, która:

- dodaje do magazynu surowiec złoża, na którym stoi wiertnica, w tempie zapisanym w danych;
- wie, co zrobić, gdy magazyn jest pełny;
- staje, gdy kolonia nie ma zasilania (zob. 09);
- pamięta postęp po zapisie i wczytaniu gry (zob. 12).

## Jak to działa

1. **Co jest wiertnicą.** Wiertnicą jest każdy budynek, którego dane wskazują wymagane złoże (`RequiredDeposit`, zob. 06). Kod nigdzie nie sprawdza nazwy budynku. Gdy kiedyś dojdzie wiertnica na złoże lodu, wystarczy nowy plik danych.
2. **Tempo jest w danych złoża.** Rodzaj złoża (`DepositDefinition`) ma dwie liczby: ile sztuk surowca daje jeden cykl i ile sekund gry trwa cykl. Złoże żelaza daje 1 żelazo co 5 sekund. Tempo zależy więc od tego, na czym wiertnica stoi, a nie od samej wiertnicy.
3. **Jeden cykl wydobycia na wiertnicę.** Gdy gracz stawia wiertnicę, rejestr budynków (zob. 05) tworzy dla niej cykl wydobycia (`MiningCycle`) i przekazuje go systemowi wydobycia (`MiningSystem`), który uruchamia go w każdym ticku. Cykl to licznik: ile ticków już minęło i ile jest potrzebnych. Gdy wiertnica znika, jej cykl przestaje działać.
4. **Czas w tickach.** Sekundy z danych są zamieniane na ticki, tak jak czas przepisu w fabryce (zob. 10): 5 s przy ticku 0,1 s to 50 ticków. Czas jest zaokrąglany do najbliższego ticka, a bardzo krótki cykl trwa co najmniej 1 tick. Zaokrąglanie to ten sam kod co dla przepisów (`TickDuration`).
5. **Jeden tick cyklu.** W każdym ticku z zasilaniem każdy cykl po kolei:
   1. jeśli nie jest skończony, posuwa się o jeden tick;
   2. jeśli jest skończony i w magazynie zmieści się **cała** porcja, porcja trafia do magazynu, a licznik zaczyna od zera. Liczbę potrzebnych ticków cykl bierze wtedy na nowo z danych złoża.
   
   Przykład: wiertnica postawiona między tickami dodaje żelazo w ticku 50, 100 i 150. Dostawa i początek następnego cyklu wypadają w tym samym ticku, więc żaden tick nie przepada i tempo wynosi dokładnie 1 żelazo na 5 sekund.
6. **Pełny magazyn.** Gdy porcja się nie mieści, cykl czeka skończony i nic nie przepada. Wiertnica nie wydobywa wtedy „na zapas”: po długim czekaniu oddaje jedną porcję, a nie kilka. Gdy w magazynie zwolni się miejsce, porcja trafia do niego w następnym ticku i zaczyna się nowy cykl. Porcja wchodzi w całości albo wcale: jeśli złoże daje 3 sztuki, a miejsca jest na 2, wiertnica czeka. To ta sama zasada co w fabryce (zob. 10) i odpowiedź na pytanie „co robi wiertnica z nadmiarem” (decyzja z 22 grudnia 2026).
7. **Brak zasilania.** System wydobycia w każdym ticku pyta bilans energii (zob. 09), czy kolonia ma zasilanie. Jeśli nie, żaden cykl się nie posuwa i nic nie trafia do magazynu. Postęp nie przepada; gdy zasilanie wraca, cykl idzie dalej od tego samego ticka. Wiertnica zużywa 1 jednostkę energii na sekundę.
8. **Kolejność w ticku.** `GameBootstrap` dodaje systemy do symulacji w kolejności: bilans energii, wydobycie, produkcja. Dlatego tick, w którym zabraknie energii, od razu zatrzymuje wiertnice, a żelazo wydobyte w danym ticku fabryka może zużyć jeszcze w tym samym ticku.
9. **Kilka wiertnic.** Każda wiertnica ma własny cykl, więc dwie wiertnice dają dwa razy więcej. Cykle działają w kolejności, w jakiej postawiono wiertnice. Gdy w magazynie jest miejsce tylko na jedną porcję, oddaje ją wiertnica postawiona najwcześniej.
10. **Usunięcie wiertnicy.** Wiertnica znika razem ze swoim cyklem. Postęp niedokończonego cyklu przepada, zgodnie z zasadą „przy usuwaniu nic nie wraca” (zob. 05).
11. **Stan do zapisu gry.** Cykl zapisuje się razem ze swoją wiertnicą (zob. 05 i 12): ticki zrobione i ticki potrzebne. Po wczytaniu następne żelazo przychodzi po tym samym czasie, jaki zostawał przy zapisie. Ticki potrzebne są zapisane, więc cykl zaczęty przed zmianą liczby w danych kończy się tak, jak go zaczęto, a następny idzie już według nowych danych. `Restore` odrzuca stan, który nie ma sensu (mniej niż 1 potrzebny tick, ticki zrobione ujemne albo większe od potrzebnych), i niczego wtedy nie zmienia. Rejestr budynków odrzuca też wiertnicę bez zapisanego cyklu i zwykły budynek z zapisanym cyklem. Sam system wydobycia nie ma własnego stanu do zapisu.

### Wartości zastępcze

- Złoże żelaza: 1 żelazo na cykl, cykl trwa 5 s (`IronDeposit.asset`, grupa pól „Extraction”). Jedna wiertnica zasila dokładnie jedno miejsce produkcji robiące stal (przepis bierze 2 żelaza na 10 s, zob. 10).
- Wiertnica: 1 jednostka energii na sekundę (`MiningDrill.asset`, grupa pól „Crew and energy”). Jeden panel słoneczny (5 jednostek na sekundę za dnia) wystarcza na pięć wiertnic.

### Najważniejsze klasy

| Klasa | Zadanie |
| --- | --- |
| `MiningSystem` (w `Colony.Economy`) | System symulacji (`ISimulationSystem`): `CreateCycle`, `AddCycle`, `RemoveCycle`, `Tick`, `IsPaused`. Uruchamia cykle stojących wiertnic, gdy kolonia ma zasilanie. `CreateCycle` odrzuca złoże bez surowca, z surowcem, którego nie ma w magazynie, i z błędnymi liczbami. |
| `MiningCycle` | Cykl jednej wiertnicy: `Deposit`, `TicksDone`, `TicksNeeded`, `CaptureState`, `Restore`. Tu są reguły z punktów 5 i 6. |
| `MiningCycleState` | Stan cyklu do zapisu gry: ticki zrobione i potrzebne. |
| `DepositDefinition` (w `Colony.Data`) | `AmountPerCycle`, `CycleSeconds` (zob. 06). |
| `GameDatabase` | Przed startem gry sprawdza, czy porcja wynosi co najmniej 1, a czas cyklu jest liczbą większą od 0. |
| `PlacedBuilding`, `BuildingRegistry` (w `Colony.Building`) | Postawiona wiertnica ma cykl wydobycia; rejestr go tworzy, uruchamia, zatrzymuje, zapisuje i odtwarza (zob. 05). |
| `SavedMiningCycle`, `SavedBuilding` (w `Colony.Persistence`) | Cykl w pliku zapisu (zob. 12). |
| `GameBootstrap` (w `Colony.Game`) | Tworzy system wydobycia i dodaje go do symulacji po bilansie energii, a przed produkcją. |

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| Tempo zapisane w danych wiertnicy | Każde złoże dawałoby tyle samo, a GDD mówi, że surowiec zależy od złoża. Lód i żelazo nie mogłyby mieć różnego tempa bez drugiego budynku. Szybszą wiertnicę na poziomie 2 da się dodać później, np. jako mnożnik w danych budynku. |
| Pełny magazyn: nadmiar przepada | Tak robi energia (zob. 09), ale gracz traciłby żelazo i nie widziałby tego. Zespół wybrał czekanie, tak jak w fabryce: nic nie ginie. |
| Pełny magazyn: dodać tyle, ile się zmieści, a resztę trzymać | Wiertnica musiałaby pamiętać resztę porcji, czyli mieć dodatkowy stan w zapisie gry. „Cała porcja albo nic” to jedna zasada, ta sama co dla wyrobów fabryki. |
| Wydobycie ciągłe, w ułamkach na tick, jak energia | Magazyn przechowuje liczby całkowite. Trzeba by liczyć „cząstki żelaza”, tak jak cząstki energii (zob. 09). Cykl w całych tickach jest dokładny, łatwy do sprawdzenia testem i działa tak samo jak przedmiot w fabryce. |
| Złoża, które się wyczerpują | GDD tego nie opisuje. Każde złoże na mapie potrzebowałoby zapasu w danych, stanu w zapisie gry i sposobu pokazania na mapie. Zespół zdecydował, że na razie złoża są bez końca (22 grudnia 2026); można to dodać jako osobne zadanie. |
| Użyć kolejki produkcji fabryki z przepisem bez wejść | Kolejka ma zlecenia, liczbę sztuk i panel, których wiertnica nie potrzebuje, a przepis bez wejść łamie sprawdzanie danych przepisu. Osobny, mały cykl jest prostszy do wyjaśnienia. |
| Wiertnica działa bez zasilania | Gracz nigdy by się nie zablokował, ale energia przestałaby mieć znaczenie dla wydobycia (GDD, rozdział 10: energia napędza infrastrukturę). Zespół wybrał pauzę bez zasilania, tak jak w fabryce. |
| Cykl w budynku (`Colony.Building`) | Wydobycie to gospodarka, a moduł budynków ma tylko stawiać i usuwać. Cykl jest w `Colony.Economy`, a rejestr budynków tylko go tworzy i przekazuje, tak jak kolejkę produkcji. |
| **Tempo w danych złoża, cykl w tickach, cała porcja albo czekanie, pauza bez zasilania (wybrane)** | Mało zasad, każdą da się wyjaśnić jednym zdaniem i sprawdzić testem; wiertnica zachowuje się tak jak fabryka, więc gracz i zespół uczą się jednej reguły. |

### Znane ograniczenia

- Wiertnica, która czeka na miejsce w magazynie, dalej zużywa 1 jednostkę energii na sekundę, tak jak bezczynna fabryka zużywa swoje 2. Bilans energii liczy stojące budynki, a nie to, czy pracują (zob. 09).
- Porcja większa niż cała pojemność surowca nigdy by się nie zmieściła i wiertnica czekałaby bez końca. Sprawdzanie danych tego nie wykrywa; to samo dotyczy dziś wyrobów przepisu. Przy obecnych liczbach (porcja 1, pojemność 500) to nie grozi.
- Gdy kolonia nie ma zasilania i brakuje żelaza na panel słoneczny albo turbinę, wiertnice stoją i gracz nie ma skąd wziąć żelaza. To świadoma decyzja; zapas startowy (100 żelaza) wystarcza na panel (10) i wiertnicę (15).

## Gdzie to jest w projekcie

- `Assets/_Project/Scripts/Economy/`: `MiningSystem`, `MiningCycle`, `MiningCycleState`.
- `Assets/_Project/Scripts/Data/DepositDefinition.cs`, `GameDatabase.cs`: tempo wydobycia i jego sprawdzanie.
- `Assets/_Project/Scripts/Building/`: `PlacedBuilding` (cykl wydobycia), `PlacedBuildingState`, `BuildingRegistry`.
- `Assets/_Project/Scripts/Persistence/`: `SavedMiningCycle`, `SavedBuilding`, `SaveFileConverter`, `SaveFile` (wersja formatu 3).
- `Assets/_Project/Scripts/Game/GameBootstrap.cs`: tworzy system wydobycia.
- `Assets/_Project/Data/Deposits/IronDeposit.asset`: porcja i czas cyklu; `Assets/_Project/Data/Buildings/MiningDrill.asset`: zużycie energii.
- `Assets/_Project/Tests/EditMode/Economy/MiningSystemTests.cs`, `MiningTestColony.cs`; `Assets/_Project/Tests/EditMode/Building/BuildingRegistryMiningTests.cs`; `Assets/_Project/Tests/EditMode/Data/GameDatabaseDepositTests.cs`; testy zapisu w `Assets/_Project/Tests/EditMode/Persistence/`.

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), 62 dla tego dokumentu (1005 w całym projekcie). Testy przesuwają czas przez `Simulation.Step`. Złoże w testach daje 1 żelazo na 50 ticków, a magazyn żelaza ma pojemność 10.

- `MiningSystemTests` (46): błędne argumenty konstruktora; nowy cykl zaczyna od zera z liczbą ticków złoża; brak złoża, złoże bez surowca, surowiec spoza magazynu, porcja 0 albo −1 i czas cyklu ujemny, „nie liczba” albo nieskończony rzucają wyjątek; cykl krótszy niż tick trwa 1 tick; cykl utworzony, ale niedodany nie działa; dodanie pustego cyklu, dodanie dwa razy i usunięcie niedodanego rzucają wyjątek; usunięty cykl przestaje wydobywać; przed końcem cyklu magazyn się nie zmienia, a w ostatnim ticku rośnie o porcję; trzy cykle dają trzy porcje bez straconego ticka; złoże dające kilka sztuk dodaje je razem; dwie wiertnice oddają obie; pełny magazyn zatrzymuje skończony cykl; gdy pojawi się miejsce, porcja przychodzi w następnym ticku; po długim czekaniu przychodzi tylko jedna porcja; porcja większa niż wolne miejsce nie jest dodawana wcale; przy miejscu na jedną porcję oddaje wiertnica dodana wcześniej; z zasilaniem wydobycie nie jest wstrzymane; bez zasilania postęp stoi, ale nie przepada, a po powrocie zasilania idzie dalej; zapis w połowie cyklu trzyma ticki; odtworzony cykl oddaje po pozostałych tickach, a ten, który czekał na miejsce, w następnym ticku; cykl zapisany z inną długością kończy się tak, jak zapisano, a następny idzie według złoża; brak stanu i niemożliwe ticki (51 z 50, 0 z 0, 0 z −5) są odrzucane bez zmiany; czas cyklu między dwoma tickami jest zaokrąglany do najbliższego; usunięcie bez cyklu i nieskończona długość ticka są błędami.
- `BuildingRegistryMiningTests` (15) i `BuildingRegistryTests` (1): postawiona wiertnica ma cykl wydobycia na początku, a budynek bez złoża go nie ma; wiertnica wydobywa przez `Simulation.Step`; wiertnica, na którą nie było surowców, niczego nie zaczyna; usunięta wiertnica przestaje wydobywać; zapis wiertnicy zawiera postęp, a zapis innego budynku nie zawiera cyklu; odtworzona wiertnica idzie dalej od zapisanego ticka, a cykl zastąpionej wiertnicy już nie działa; wiertnica bez zapisanego cyklu, zwykły budynek z cyklem i niemożliwy postęp są odrzucane, a kolonia się nie zmienia; `PlacedBuilding` sam odrzuca wiertnicę bez cyklu, z cyklem innego złoża i zwykły budynek z cyklem; rejestr bez systemu wydobycia rzuca wyjątek.
- Sprawdzanie liczb złoża opisuje dokument 06 (`GameDatabaseDepositTests`), a zapis postępu dokument 12 (`SaveFileConverterTests`, `SaveFileJsonTests`, `ColonySaverTests`).

Sprawdzenie ręczne:

1. Otwórz `Main.unity` i wciśnij Play. Wciśnij 4 i postaw wiertnicę na brązowym bloku (złoże żelaza, zob. 05). Żelaza ubywa o 15. Po około sekundzie HUD pokazuje „use 1/s” i czerwone „No power”, a żelazo stoi: wiertnica bez zasilania nie wydobywa.
2. Za dnia wciśnij 5 i postaw panel słoneczny. „No power” znika, a żelazo rośnie o 1 co 5 sekund. Postaw drugą wiertnicę na innym miejscu tego samego bloku: żelazo rośnie o 2 co 5 sekund.
3. Wciśnij F5, poczekaj, aż żelazo wzrośnie o 2, i wciśnij F9. Żelazo wraca do liczby z chwili zapisu i rośnie dalej w tym samym rytmie.
4. Zatrzymaj grę. W `Assets/_Project/Data/Deposits/IronDeposit.asset` ustaw Amount Per Cycle na 100 i wciśnij Play. Postaw panel słoneczny i wiertnicę: żelazo rośnie o 100 co 5 sekund do 475 i staje, bo następna setka nie mieści się w pojemności 500. Postaw silos (klawisz 1): pojemność rośnie do 700, a czekająca porcja przychodzi od razu.
5. Zatrzymaj grę, ustaw Cycle Seconds na 0 i wciśnij Play: konsola pokaże „Deposit 'IronDeposit': a cycle lasts 0 seconds; it must be a number above 0.”, a gra nie wystartuje. Przywróć 1 i 5.
6. Przeczytaj test `Tick_AfterALongWait_DeliversOnlyOneAmount` w `MiningSystemTests.cs`: pokazuje czekanie na miejsce w magazynie krok po kroku.

## Pytania, które mogą paść

**Skąd wiertnica wie, co wydobywa i jak szybko?** Z danych złoża, którego wymaga jej typ budynku: rodzaj złoża mówi, jaki to surowiec, ile sztuk daje cykl i ile sekund trwa. Wiertnica na złożu żelaza daje 1 żelazo co 5 sekund.

**Co się dzieje, gdy magazyn żelaza jest pełny?** Wiertnica kończy cykl i czeka z gotową porcją. Nic nie przepada i nic nie zbiera się na zapas. Gdy zwolni się miejsce na całą porcję, trafia ona do magazynu w następnym ticku.

**Czy wiertnica potrzebuje energii?** Tak, 1 jednostki na sekundę. Gdy kolonia nie ma zasilania, wszystkie wiertnice stoją, tak jak fabryki, ale zachowują postęp.

**Czy złoże może się wyczerpać?** Na razie nie. To decyzja zespołu z 22 grudnia 2026: GDD tego nie opisuje, a wyczerpywanie wymagałoby zapasu dla każdego złoża, zapisu tego stanu i pokazania go na mapie.

**Dlaczego wydobycie liczy cykle, a nie dodaje po trochu w każdym ticku?** Bo magazyn przechowuje liczby całkowite. Jedno żelazo na 50 ticków to 0,02 żelaza na tick; trzeba by pamiętać ułamki. Cykl w całych tickach jest dokładny i działa tak samo jak przedmiot w fabryce.

**Co daje druga wiertnica na tym samym złożu?** Drugie tyle surowca. Każda wiertnica ma własny cykl, a złoże nie dzieli tempa między wiertnice.

**Która wiertnica oddaje pierwsza, gdy miejsca jest mało?** Ta postawiona najwcześniej, bo cykle działają w kolejności postawienia.

**Czy postęp wydobycia jest w zapisie gry?** Tak: ticki zrobione i potrzebne każdej wiertnicy zapisują się razem z nią. Dlatego plik zapisu ma wersję formatu 3; starsze pliki nie mają tych liczb i gra je odrzuca (zob. 12).

**Co się stanie, gdy projektant zmieni czas cyklu?** Nowe cykle od razu idą według nowej liczby. Cykl zaczęty wcześniej i wczytany z zapisu kończy się po starej liczbie ticków, a następny bierze już nową.

**Dlaczego załoga wiertnicy nic nie zmienia?** Bo koloniści są na razie tylko liczbą (zob. 11) i nie da się ich przydzielić do budynków. Liczba 1 zostaje w danych wiertnicy dla późniejszego zadania.

**Dlaczego czekająca wiertnica dalej zużywa energię?** Bo bilans energii sumuje zużycie stojących budynków i nie pyta, czy pracują (zob. 09). Tak samo jest z fabryką bez zleceń.
