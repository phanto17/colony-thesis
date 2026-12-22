# 11 · Koloniści, żywność i woda

**W jednym zdaniu:** na początku każdego dnia koloniści jedzą i piją z magazynu globalnego; zapas wystarcza tylko dla części z nich (budżet żywnościowy), a każdy kolonista spoza budżetu tego dnia umiera, i gdy nikt nie zostanie, kolonia przegrywa.

**Stan:** prototyp. Koloniści, codzienne utrzymanie, głód i przegrana kolonii działają w scenie głównej, a HUD pokazuje liczbę kolonistów. Nie ma jeszcze budynków mieszkalnych z miejscami dla kolonistów, wzywania nowych kolonistów ze statku-matki ani przydziału kolonistów do budynków (załogi); to osobne, późniejsze zadania. Nic jeszcze nie produkuje żywności ani wody, więc zapas startowy w końcu się kończy.

## Po co nam to

Koloniści to jeden z głównych zasobów kolonii (GDD, rozdział 6). Żeby przeżyć, potrzebują żywności i wody, a brak jedzenia i picia to jedyny sposób przegrania gry (GDD, rozdział 15). Ta reguła daje grze stałą presję: gracz musi dbać o zapasy, a nie tylko budować.

Potrzebujemy jednego miejsca, które:

- pamięta, ilu kolonistów żyje;
- raz dziennie pobiera z magazynu ich żywność i wodę;
- decyduje, kto umiera z głodu, i kiedy kolonia przegrała;
- daje się zapisać i wczytać razem z resztą gry.

## Jak to działa

1. **Liczba kolonistów.** System populacji (`PopulationSystem`) pamięta jedną liczbę: ilu kolonistów żyje. Nowa gra zaczyna się od liczby z danych (wartość zastępcza 10). Koloniści nie są osobnymi postaciami; na razie to tylko liczba.
2. **Raz dziennie, nie co tick.** Między dniami nic się z kolonistami nie dzieje, dlatego system populacji nie działa w każdym ticku, jak bilans energii (zob. 09). Słucha za to zdarzenia „zaczął się nowy dzień” z kalendarza (`GameCalendar.OnDayStarted`, zob. 03). Pierwszy raz koloniści jedzą na początku dnia 2 w HUD (w kodzie dzień 1, bo kod liczy dni od 0). W pierwszym dniu przylatują najedzeni.
3. **Budżet żywnościowy.** Na początku dnia system liczy, ilu kolonistów wykarmi zapas: żywność w magazynie podzielona przez porcję jednego kolonisty, z resztą odrzuconą. To samo robi z wodą. Budżet to najmniejsza z trzech liczb: liczba żyjących kolonistów, ilu wykarmi żywność, ilu napoi woda. Decyduje więc to, czego jest mniej. Przykład: 10 kolonistów, 6 żywności, 50 wody, po 1 na osobę. Żywność wystarczy dla 6, woda dla 50, więc budżet to 6.
4. **Jedzenie.** Koloniści w budżecie zjadają i wypijają swoje porcje: z magazynu znika budżet × porcja żywności i budżet × porcja wody (`GlobalStorage.Remove`, zob. 07). W przykładzie z kroku 3 znika 6 żywności i 6 wody. Zostaje 0 żywności i 44 wody. Koloniści spoza budżetu niczego nie biorą.
5. **Głód.** Każdy kolonista spoza budżetu umiera tego samego dnia. W przykładzie umiera 4 i zostaje 6. Tak mówi GDD: „każdego dnia koloniści spoza budżetu żywnościowego umierają” (zespół potwierdził to 4 grudnia 2026). Następnego dnia rachunek zaczyna się od nowa, od 6 kolonistów.
6. **Porcja 0.** Gdy porcja żywności albo wody w danych wynosi 0, koloniści tego surowca nie potrzebują i nie ogranicza on budżetu. To przydaje się w testach i przy strojeniu gry.
7. **Przegrana kolonii.** Po jedzeniu system sprawdza, czy żyje najwyżej tylu kolonistów, ile wynosi liczba przegranej z danych (wartość zastępcza 0, czyli „nikt nie został”). Jeśli tak, kolonia przegrywa: `IsLost` zmienia się na prawdę, a od tej chwili utrzymanie już nie działa. Nic się nie zjada i nikt więcej nie umiera, nawet gdy w magazynie znów pojawi się żywność.
8. **Komunikaty.** Każde utrzymanie wysyła przez szynę zdarzeń (zob. 03) komunikat `DailyUpkeepDone`: który dzień, ilu kolonistów zjadło i ilu umarło. Gdy ktoś umarł, idzie też `ColonistCountChanged` z nową liczbą. Przy przegranej idzie jeden komunikat `ColonyLost`.
9. **Co widzi gracz.** HUD (zob. 08) ma pod energią wiersz „Colonists 10”, zmieniany po komunikacie `ColonistCountChanged`. Po komunikacie `ColonyLost` pokazuje się czerwony napis „Colony lost”. Ten sam komunikat odbiera `GameBootstrap` i włącza pauzę zegara symulacji (zob. 03). Czas staje, więc napis zostaje nad zatrzymaną kolonią. Przyciski pauzy i prędkości robią się wtedy szare, a spacja nic nie robi (zob. 08), więc gracz nie może wyłączyć pauzy; może tylko wczytać zapis (F9).
10. **Stan do zapisu gry.** `CaptureState()` zwraca liczbę kolonistów i to, czy kolonia przegrała. `Restore(stan)` je przywraca i wysyła `ColonistCountChanged`, żeby HUD pokazał wczytaną liczbę. Ujemną liczbę kolonistów odrzuca jako błąd i niczego wtedy nie zmienia. Wczytanie nie uruchamia utrzymania za dni, które już minęły (zob. 03). Oba pola trafiają do pliku zapisu (zob. 12).

### Przykład z wartościami zastępczymi

Na starcie jest 10 kolonistów, 50 żywności i 50 wody, a każdy kolonista zjada 1 żywności i wypija 1 wody dziennie.

| Dzień w HUD | Przed jedzeniem (żywność / woda) | Zjadło | Umarło | Po jedzeniu |
| --- | --- | --- | --- | --- |
| 1 | 50 / 50 | nikt (przylot) | 0 | 50 / 50, 10 kolonistów |
| 2 | 50 / 50 | 10 | 0 | 40 / 40, 10 kolonistów |
| 3–6 | 40 / 40 … 10 / 10 | po 10 | 0 | … 0 / 0, 10 kolonistów |
| 7 | 0 / 0 | 0 | 10 | 0 kolonistów, **Colony lost** |

Przy dniu długości 48 minut zapas starcza na niecałe 5 godzin gry. Nic jeszcze nie produkuje żywności (szklarnia przyjdzie później), więc w prototypie ten koniec jest pewny. Liczby można zmienić w danych.

### Ustawienia populacji

Wszystkie liczby kolonistów są w pliku `Assets/_Project/Data/PopulationSettings.asset` (**Create > Colony > Population Settings**):

- **Food Resource** i **Water Resource:** który surowiec jest żywnością, a który wodą (muszą mieć kategorię `Food` i `Water`, zob. 06);
- **Starting Colonist Count:** liczba kolonistów na początku nowej gry (10);
- **Food Per Colonist Per Day** i **Water Per Colonist Per Day:** porcja jednego kolonisty na dzień, w całych jednostkach (1 i 1);
- **Lost At Colonist Count:** kolonia przegrywa, gdy zostanie tylu kolonistów albo mniej (0).

`PopulationSettings.Validate()` działa jak sprawdzanie bazy danych gry (zob. 06) i zwraca listę problemów, po jednym zdaniu na problem: brak surowca żywności albo wody, surowiec spoza bazy danych albo z inną kategorią, liczba startowa mniejsza niż 1, ujemna porcja, ujemna liczba przegranej i liczba przegranej nie mniejsza niż liczba startowa (wtedy kolonia przegrałaby od razu). `GameBootstrap` sprawdza te ustawienia razem z resztą danych i przy błędach nie uruchamia gry.

### Najważniejsze klasy

| Klasa | Zadanie |
| --- | --- |
| `PopulationSystem` (w `Colony.Population`) | System populacji: `ColonistCount`, `IsLost`, codzienne utrzymanie po `OnDayStarted`, `CaptureState`, `Restore`. Zwykła klasa C#. |
| `DailyUpkeepDone` | Komunikat szyny zdarzeń: koloniści zjedli; który dzień, ilu zjadło, ilu umarło. |
| `ColonistCountChanged` | Komunikat szyny zdarzeń: zmieniła się liczba kolonistów. |
| `ColonyLost` | Komunikat szyny zdarzeń: kolonia przegrała. Wysyłany raz. |
| `PopulationState` | Stan populacji do zapisu gry: liczba kolonistów i to, czy kolonia przegrała. |
| `PopulationSettings` (w `Colony.Data`) | Plik danych: żywność, woda, liczba startowa, porcje, liczba przegranej, oraz `Validate()`. |
| `GlobalStorage.Remove` | Zabiera z magazynu ilość jednego surowca (zob. 07). |
| `HudView`, `HudText` (w `Colony.UI`) | Wiersz „Colonists” i napis „Colony lost” w HUD (zob. 08). |
| `GameBootstrap` | Sprawdza ustawienia populacji, tworzy system populacji, przekazuje go do HUD i włącza pauzę po przegranej. |

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| Umiera jeden kolonista dziennie, dopóki brakuje jedzenia | Łagodniejsze i daje graczowi czas, ale GDD mówi wprost, że umierają koloniści spoza budżetu. Zespół wybrał dosłowne czytanie GDD (4 grudnia 2026). |
| Głodny kolonista przeżywa jeden dzień i umiera dopiero następnego | Dodaje stan „głodny”, który trzeba pamiętać i zapisywać. Za dużo jak na prototyp. |
| Jedzenie po trochu w każdym ticku | Więcej obliczeń w każdym ticku i trudniejszy rachunek dla gracza. GDD mówi o budżecie dziennym, a zasady projektu każą regułom dziennym słuchać `OnDayStarted`. |
| System populacji jako system tickowany (`ISimulationSystem`) | W każdym ticku sprawdzałby tylko „czy to już nowy dzień?”. Kalendarz już to wie i ogłasza zdarzeniem, więc system populacji po prostu go słucha. |
| Przy niedoborze niech zjedzą, ile jest, i nikt nie umrze | Wtedy brak jedzenia nie miałby skutków, a to jedyny sposób przegrania gry (GDD, rozdział 15). |
| Koniec gry przy progu innym niż 0 | Możliwy bez zmiany kodu: wystarczy zmienić Lost At Colonist Count w danych. Zespół zostawił 0, czyli „nikt nie został” (4 grudnia 2026), bo próg nie jest jeszcze ustalony. |
| Po przegranej gra działa dalej | Gracz widziałby napis „Colony lost” nad kolonią, w której dalej leci czas i działają fabryki. Pauza jasno pokazuje, że gra się skończyła. |
| Moduł populacji sam włącza pauzę | Reguła gry nie powinna sterować zegarem; to decyzja o przebiegu gry, a nie o kolonistach. Dlatego pauzę włącza `GameBootstrap`, który i tak łączy wszystkie części. |
| **Raz dziennie budżet z żywności i wody, wszyscy spoza budżetu umierają, przegrana przy liczbie z danych (wybrane)** | Prosta reguła zgodna z GDD, łatwa do wyjaśnienia i do przetestowania, a liczby można stroić w danych. |

## Gdzie to jest w projekcie

- `Assets/_Project/Scripts/Population/`: `PopulationSystem`, `PopulationState`, `DailyUpkeepDone`, `ColonistCountChanged`, `ColonyLost`.
- `Assets/_Project/Scripts/Data/PopulationSettings.cs`: ustawienia populacji.
- `Assets/_Project/Scripts/UI/HudView.cs`, `HudText.cs`, `Assets/_Project/UI/Hud.uxml`, `Hud.uss`: wiersz kolonistów i napis „Colony lost” (zob. 08).
- `Assets/_Project/Scripts/Game/GameBootstrap.cs`: tworzy system populacji i włącza pauzę po przegranej.
- `Assets/_Project/Data/PopulationSettings.asset`: ustawienia populacji, przypisane do `Game Bootstrap` w `Main.unity`.
- `Assets/_Project/Tests/EditMode/Population/PopulationSystemTests.cs`, `Assets/_Project/Tests/EditMode/Data/PopulationSettingsTests.cs`, `Assets/_Project/Tests/EditMode/UI/HudTextTests.cs`, `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: testy.

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), 54 dla tego dokumentu (1005 w całym projekcie). Testy populacji przesuwają czas przez `Simulation.Step` przy dniu długości 1 s, czyli 10 ticków, więc pierwsze utrzymanie jest w ticku 10.

- `PopulationSystemTests` (34): nowa kolonia ma liczbę startową i nie przegrała; magazyn bez wody przy tworzeniu rzuca wyjątek; w dniu 0 nic nie znika; przy pełnym zapasie wszyscy jedzą, zapas maleje o 10 i idzie tylko `DailyUpkeepDone`, bez zmiany liczby; przez trzy dni utrzymanie jest trzy razy; zapas dokładnie na wszystkich wystarcza i kończy się na 0; żywność dla 6 to 6 żywych i 4 zmarłych, a wodę piją tylko ci żywi; mniej wody niż żywności ustala budżet według wody; przy porcji 2 resztka 1 żywności nikogo nie karmi; śmierć wysyła nową liczbę; porcja 0 przy pustym magazynie nikogo nie zabija; pusty magazyn zabija wszystkich i wysyła jeden `ColonyLost`; zapas na 5 dni daje przegraną w dniu 6 (w kodzie); po przegranej nic się nie dzieje, nawet z nową żywnością; spadek do liczby przegranej przegrywa, a pozostanie powyżej nie; zapis zawiera liczbę i przegraną; wczytanie przywraca stan i wysyła liczbę; wczytana przegrana zatrzymuje utrzymanie; ujemna liczba jest odrzucana i niczego nie zmienia; brak stanu rzuca wyjątek; ustawienia bez surowca żywności, liczba poniżej minimum (brak kolonistów na starcie, ujemna porcja, ujemny próg przegranej) oraz brak kalendarza, magazynu, ustawień albo szyny zdarzeń są błędami przy tworzeniu.
- `PopulationSettingsTests` (15): poprawne ustawienia i porcje 0 nie dają problemów; brak listy surowców rzuca wyjątek; brak żywności albo wody; żywność spoza bazy; woda jako żywność i żywność jako woda; liczba startowa 0; ujemna liczba przegranej; liczba przegranej równa startowej to problem, a o jeden mniejsza nie; ujemna porcja żywności albo wody; kilka błędów naraz daje cztery problemy.
- `HudTextTests` (4 dla tego dokumentu): „Colonists 10”, „Colonists 1”, „Colonists 0”; ujemna liczba rzuca wyjątek.
- `ProjectSetupTests.PopulationSettingsAsset_ProjectData_IsValidForTheGameDatabase`: prawdziwy plik `PopulationSettings.asset` istnieje i pasuje do bazy danych gry.

Sprawdzenie ręczne:

1. Otwórz `Main.unity` i wciśnij Play. Konsola jest pusta. Pod energią w HUD jest wiersz „Colonists 10”, a napisu „Colony lost” nie ma.
2. Wyjdź z Play. Zaznacz `Assets/_Project/Data/SimulationSettings.asset` i na chwilę ustaw Day Length Seconds na 10 (dzień trwa wtedy 10 sekund).
3. Wciśnij Play. Co 10 sekund, gdy HUD pokazuje nowy dzień, żywność i woda spadają o 10: „Food 40 / 200”, „Water 40 / 200” i tak dalej. Liczba kolonistów zostaje 10.
4. Po około minucie, na początku dnia 7, zapas jest pusty: wiersz zmienia się na „Colonists 0”, pojawia się czerwony napis „Colony lost”, a zegar w HUD staje.
5. Wyjdź z Play i przywróć Day Length Seconds na 2880.
6. Zaznacz `Assets/_Project/Data/PopulationSettings.asset` i ustaw Lost At Colonist Count na 10. Wciśnij Play: konsola pokaże błąd „would be lost from the start”, a gra nie wystartuje. Przywróć 0.
7. Przeczytaj test `Step_WithFoodForSix_SixLiveAndFourStarve` w `PopulationSystemTests.cs`: pokazuje budżet żywnościowy na liczbach z kroku 3 w „Jak to działa”.

## Pytania, które mogą paść

**Co to jest budżet żywnościowy?** Liczba kolonistów, których wykarmi i napoi to, co leży w magazynie na początku dnia. Liczy się osobno dla żywności i dla wody i bierze mniejszą liczbę, bo kolonista potrzebuje obu.

**Dlaczego umierają wszyscy spoza budżetu naraz, a nie po jednym?** Tak mówi GDD (rozdziały 6 i 15). Zespół rozważył łagodniejsze wersje (tabela wyżej) i 4 grudnia 2026 wybrał dosłowne czytanie GDD. To reguła w jednej metodzie, więc łatwo ją zmienić, jeśli projektanci zdecydują inaczej.

**Dlaczego koloniści nie jedzą w pierwszym dniu?** Kalendarz ogłasza tylko dni, które się zaczynają w trakcie gry; dzień 0 już trwa, gdy gra startuje. Koloniści przylatują najedzeni, a pierwszy raz jedzą na początku drugiego dnia.

**Czy ci, którzy umarli, też zjedli swoją porcję?** Nie. Jedzą tylko koloniści w budżecie. Dzięki temu nic się nie marnuje, a przy wodzie, której jest więcej niż żywności, zostaje zapas na następny dzień.

**Co się dzieje po przegranej?** Wysyłany jest komunikat `ColonyLost`. HUD pokazuje „Colony lost”, a `GameBootstrap` zatrzymuje zegar symulacji. Utrzymanie już nie działa, nawet gdyby w magazynie pojawiła się żywność.

**Dlaczego system populacji nie jest dodany do symulacji jak bilans energii?** Bo nie ma nic do zrobienia w każdym ticku. Zasady projektu mówią, że reguły dzienne słuchają `OnDayStarted` (zob. 03), a kalendarz wywołuje to zdarzenie dokładnie w ticku, w którym zaczyna się dzień.

**Gdzie są budynki mieszkalne i wzywanie kolonistów?** To osobne zadania. Na razie liczba kolonistów może tylko maleć. Pojemność budynków mieszkalnych, wzywanie ze statku-matki za opłatą i przydział do budynków (załoga, zob. 06) dojdą później.

**Co się stanie z kolonistami po wczytaniu gry?** Liczba kolonistów i przegrana wracają z `Restore`, a żywność i woda z magazynem (zob. 07). Utrzymanie za dni, które już były, nie jest liczone drugi raz. Gdy wczytana kolonia przegrała, czas zostaje zatrzymany, a HUD pokazuje „Colony lost”; gdy żyje, czas rusza (zob. 12).

**Gdzie projektant zmieni porcję albo liczbę startową?** W `Assets/_Project/Data/PopulationSettings.asset`, w Inspectorze. Zmiana nie wymaga programisty.
