# 09 · Bilans energii

**W jednym zdaniu:** w każdym ticku stojące budynki wytwarzają i zużywają energię; nadwyżka trafia do magazynu, niedobór jest z niego pobierany, a gdy magazyn jest pusty, cała kolonia traci zasilanie, dopóki energia znów się nie zbierze.

**Stan:** prototyp. Bilans działa w scenie głównej od pierwszego ticka. Panele słoneczne produkują tylko za dnia, turbiny wiatrowe według stałej siły wiatru z danych (pogoda zmieni ją w fazie 2). Bez zasilania staje produkcja w fabrykach (zob. 10) i wydobycie w wiertnicach (zob. 15); kopuła zacznie z tego korzystać później.

## Po co nam to

Energia jest w naszej grze surowcem jak żelazo czy woda: leży w magazynie globalnym (GDD, rozdział 7). Różni się tym, że zmienia się bez przerwy, a nie tylko wtedy, gdy gracz coś zbuduje. Budynki ciągle ją zużywają, panele słoneczne produkują ją tylko za dnia (GDD, rozdział 10), a turbiny tylko przy wietrze. Gracz musi więc zgromadzić zapas na noc i na bezwietrzną pogodę. To jedna z głównych trudności gry (GDD, rozdział 2: „zarządzanie energią”).

Potrzebujemy jednego miejsca, które w każdym ticku:

- liczy, ile energii kolonia wytworzyła i ile zużyła;
- dokłada nadwyżkę do magazynu albo pobiera z niego niedobór;
- wie, kiedy energii zabrakło, żeby inne systemy mogły przestać działać.

## Jak to działa

1. **Sumy z budynków.** Bilans energii (`PowerSystem`) pamięta cztery liczby: łączne zużycie wszystkich stojących budynków oraz łączną produkcję osobno dla każdego źródła energii (stałe, słońce, wiatr). Gdy budynek staje, rejestr budynków (zob. 05) dodaje jego liczby do tych sum, a gdy znika, odejmuje je. Przy wczytaniu zapisu dzieje się to samo, więc sumy zawsze zgadzają się z budynkami na mapie. To ta sama zasada co przy premii silosu do pojemności (zob. 07).
2. **Źródło energii w danych budynku.** Każdy typ budynku ma pole `EnergySource` (zob. 06): `Steady` (pełna moc zawsze), `Solar` (pełna moc między wschodem a zachodem słońca, w nocy nic) albo `Wind` (moc pomnożona przez siłę wiatru). Kod nigdzie nie sprawdza, czy budynek „jest panelem”; liczy się tylko to pole.
3. **Dzień i noc.** W każdym ticku bilans zamienia postęp dnia z kalendarza (zob. 03) na godzinę: postęp × 24. Panele produkują, gdy godzina jest co najmniej równa godzinie wschodu i mniejsza niż godzina zachodu. Przy wartościach zastępczych (6 i 18) panel produkuje od 06:00 do 17:59, a o 18:00 przestaje. To ta sama godzina, którą gracz widzi w HUD (zob. 08). Bilans odczytuje godzinę z kalendarza za każdym razem, gdy jej potrzebuje, i nigdzie jej nie zapamiętuje, więc produkcja pokazywana w HUD jest poprawna od razu po wczytaniu gry (zob. 12).
4. **Wiatr.** Siła wiatru to liczba procent od 0 do 100 w danych (wartość zastępcza 50). Turbina, która przy pełnym wietrze daje 3 jednostki na sekundę, przy 50% daje 1,5. Dopóki nie ma pogody, siła wiatru się nie zmienia.
5. **Cząstki energii.** Magazyn liczy energię w całych jednostkach (zob. 07), a budynki mają moc w jednostkach na sekundę. Tick trwa 0,1 s, a wiatr daje ułamki. Dlatego bilans dzieli jedną jednostkę energii na 1000 cząstek: 100 (bo siła wiatru jest w procentach) razy 10 ticków na sekundę. Wtedy jeden tick każdego budynku przy każdej sile wiatru to zawsze cała liczba cząstek. Przykład: turbina 3 jednostki na sekundę przy 50% wiatru daje w jednym ticku 3 × 50 = 150 cząstek. Po 7 tickach uzbiera się 1050 cząstek, czyli jedna cała jednostka trafia do magazynu, a 50 cząstek czeka na następny tick. Wszystko to są liczby całkowite, więc przy zaokrąglaniu nic nie ginie.
6. **Jeden tick bilansu.** W każdym ticku bilans:
   1. sprawdza, czy kolonia bez zasilania może je odzyskać (punkt 8);
   2. dodaje do oczekujących cząstek produkcję tego ticka i odejmuje zużycie (tylko gdy kolonia ma zasilanie);
   3. przenosi całe jednostki: nadwyżkę wkłada do magazynu, a niedobór z niego zabiera. Reszta mniejsza niż jedna jednostka czeka na kolejny tick.
7. **Pełny magazyn i brak energii.** Nadwyżka, która nie mieści się w magazynie, przepada (zadanie T05: „nadwyżka ograniczona pojemnością”). Gdy magazyn nie ma całej potrzebnej jednostki, bilans niczego nie zabiera, kasuje dług i ustawia stan „brak zasilania” dla całej kolonii. Od tej chwili żaden budynek nie pobiera energii, a produkcja (jeśli jest) napełnia magazyn.
8. **Powrót zasilania.** Kolonia bez zasilania odzyskuje je na początku ticka, gdy spełniony jest jeden z dwóch warunków: magazyn ma co najmniej **próg ponownego włączenia** (wartość zastępcza 50 jednostek) albo sama produkcja pokrywa zużycie (np. gracz postawił turbinę). Bez progu kolonia włączałaby się i wyłączała co kilka ticków: pierwsza zebrana jednostka od razu zostałaby zużyta i zasilanie znów by zniknęło.
9. **Komunikat o zmianie.** Każda zmiana stanu zasilania wysyła przez szynę zdarzeń (zob. 03) komunikat `PowerStateChanged` (czy kolonia ma teraz zasilanie). HUD pokazuje wtedy albo chowa czerwony napis „No power” (zob. 08). System wydobycia (zob. 15) i system produkcji (zob. 10) w każdym ticku pytają o `IsPowered`. Są dodane do symulacji po bilansie energii, więc widzą stan zasilania już z tego samego ticka. Przyszłe systemy mogą słuchać komunikatu albo pytać tak samo.
10. **Kolonia bez odbiorców.** Gdy nic nie zużywa energii, produkcja zawsze pokrywa zużycie (0), więc kolonia ma zasilanie.
11. **Stan do zapisu gry.** `CaptureState()` zwraca dwie rzeczy: czy kolonia ma zasilanie oraz oczekujące cząstki (mniej niż jedna jednostka w jedną albo drugą stronę). `Restore(stan)` je przywraca, a resztę większą niż jedna jednostka odrzuca jako błąd. Sum zużycia i produkcji nie zapisujemy, bo wynikają z budynków, które są w zapisie (zob. 05). Sama energia w magazynie jest zapisana razem z magazynem (zob. 07).

### Ustawienia energii

Wszystkie liczby bilansu, które nie należą do jednego budynku, są w pliku `Assets/_Project/Data/EnergySettings.asset` (**Create > Colony > Energy Settings**):

- **Energy Resource:** który surowiec jest energią (musi mieć kategorię `Energy`, zob. 06);
- **Sunrise Hour** i **Sunset Hour:** godzina wschodu i zachodu słońca (6 i 18);
- **Wind Strength Percent:** siła wiatru w procentach (50);
- **Restart Energy Amount:** próg ponownego włączenia w całych jednostkach (50).

`EnergySettings.Validate()` działa jak sprawdzanie bazy danych gry (zob. 06) i zwraca listę problemów, po jednym zdaniu na problem: brak surowca energii, surowiec spoza bazy danych albo z inną kategorią, wschód nie przed zachodem lub poza zakresem od 0 do 24, wiatr poza zakresem od 0 do 100%, próg mniejszy niż 1 albo większy niż pojemność magazynu dla energii (wtedy zapas nigdy nie przywróciłby zasilania). `GameBootstrap` sprawdza te ustawienia razem z resztą danych i przy błędach nie uruchamia gry.

### Wartości zastępcze

- Panel słoneczny (`solar-panel`, klawisz 5): 2 × 2 komórki, 10 żelaza, 5 jednostek energii na sekundę za dnia.
- Turbina wiatrowa (`wind-turbine`, klawisz 6): 1 × 1 komórka, 15 żelaza i 5 stali, 3 jednostki na sekundę przy pełnym wietrze, czyli 1,5 przy obecnych 50%.
- Zużycie: budynek mieszkalny 1, wiertnica 1, fabryka 2 jednostki na sekundę (zob. 06).
- Pojemność magazynu dla energii: 1000, zapas startowy: 0 (zob. 07).

Wszystkie te liczby są w plikach danych i można je zmienić w Inspectorze bez programisty.

### Najważniejsze klasy

| Klasa | Zadanie |
| --- | --- |
| `PowerSystem` (w `Colony.Economy`) | Bilans energii, system symulacji (`ISimulationSystem`): `AddBuilding`, `RemoveBuilding`, `Tick`, `IsPowered`, `UsePerSecond`, `ProductionPerSecond`, `CaptureState`, `Restore`. Zwykła klasa C#. |
| `PowerStateChanged` | Komunikat szyny zdarzeń: kolonia straciła albo odzyskała zasilanie. |
| `PowerSystemState` | Stan bilansu do zapisu gry: czy jest zasilanie i oczekujące cząstki. |
| `EnergySettings` (w `Colony.Data`) | Plik danych: surowiec energii, wschód i zachód słońca, siła wiatru, próg ponownego włączenia, oraz `Validate()`. |
| `EnergySource` (w `Colony.Data`) | Trzy źródła energii budynku: `Steady`, `Solar`, `Wind`. |
| `GlobalStorage.Remove` | Zabiera z magazynu ilość jednego surowca, np. energię zużytą w ticku (zob. 07). |
| `BuildingRegistry` (w `Colony.Building`) | Dodaje budynek do sum bilansu, gdy staje, i odejmuje go, gdy znika (zob. 05). |
| `GameBootstrap` | Sprawdza ustawienia energii, tworzy bilans i dodaje go do symulacji jako pierwszy system. |

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| Współczynnik zasilania (każdy budynek dostaje np. 60% potrzebnej energii i działa o 60% wolniej) | Płynne, ale trudniejsze do wyjaśnienia graczowi i każdy przyszły system musiałby liczyć z ułamkami. Zespół wybrał prostsze „jest albo nie ma” (3 grudnia 2026). |
| Kolejność ważności (najpierw kopuła, potem fabryki, aż zabraknie energii) | Najbardziej realistyczne, ale każdy budynek potrzebowałby priorytetu w danych, a GDD o tym nic nie mówi. Można to dodać później. |
| Zasilanie wraca, gdy tylko w magazynie jest 1 jednostka | Kolonia migałaby: włączała się, zużywała tę jednostkę w ułamku sekundy i wyłączała. Próg ponownego włączenia zatrzymuje to migotanie. |
| Liczby zmiennoprzecinkowe zamiast cząstek | 0,1 nie da się dokładnie zapisać w liczbie zmiennoprzecinkowej; po 10 tickach suma mogłaby wynieść 0,9999 i jednostka nie trafiłaby do magazynu. Cząstki to liczby całkowite, więc wynik jest zawsze dokładny i test może sprawdzić konkretną liczbę. |
| Zaokrąglanie produkcji każdego ticka do całych jednostek | Budynek z mocą 3 na sekundę daje 0,3 na tick; po zaokrągleniu dawałby 0 i nigdy nic by nie wyprodukował. |
| Słońce jako krzywa (najwięcej w południe) | Ładniejsze, ale to kolejny wzór do wyjaśnienia. GDD mówi tylko, że panele działają „w ciągu dnia”. Zespół wybrał „włączone albo wyłączone” według godzin z danych. |
| Klasa `WindState`, którą steruje pogoda | Pogody jeszcze nie ma. Na razie stała siła wiatru w danych wystarcza; pogoda (faza 2) zastąpi tę stałą. |
| Bilans sam słucha zdarzeń rejestru budynków | Moduł energii (`Colony.Economy`) nie może znać modułu budynków (`Colony.Building`), bo to budynki zależą od ekonomii (zob. 02). Dlatego to rejestr woła bilans, tak jak przy premii silosu. |
| Sumy zużycia i produkcji w zapisie gry | Ta sama informacja byłaby w zapisie dwa razy i mogłaby się nie zgadzać z budynkami. Liczymy je z budynków. |
| **Bilans co tick w cząstkach, wspólne zasilanie całej kolonii z progiem ponownego włączenia (wybrane)** | Proste zasady, dokładne liczby całkowite, łatwe do przetestowania i do wyjaśnienia. |

## Gdzie to jest w projekcie

- `Assets/_Project/Scripts/Economy/`: `PowerSystem`, `PowerStateChanged`, `PowerSystemState`, `GlobalStorage` (metoda `Remove`).
- `Assets/_Project/Scripts/Data/`: `EnergySettings`, `EnergySource`, `BuildingDefinition` (pole `EnergySource`).
- `Assets/_Project/Scripts/Building/BuildingRegistry.cs`: przekazuje budynki do bilansu.
- `Assets/_Project/Scripts/UI/HudView.cs`, `HudText.cs`: wiersz energii w HUD (zob. 08).
- `Assets/_Project/Scripts/Game/GameBootstrap.cs`: tworzy bilans i dodaje go do symulacji.
- `Assets/_Project/Data/EnergySettings.asset`: ustawienia energii, przypisane do `Game Bootstrap` w `Main.unity`.
- `Assets/_Project/Data/Buildings/SolarPanel.asset`, `WindTurbine.asset`: budynki produkujące energię.
- `Assets/_Project/Tests/EditMode/Economy/PowerSystemTests.cs`, `Assets/_Project/Tests/EditMode/Data/EnergySettingsTests.cs`, `Assets/_Project/Tests/EditMode/Building/BuildingRegistryTests.cs`, `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: testy.

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), 84 dla tego dokumentu (1005 w całym projekcie). Testy bilansu przesuwają czas przez `Simulation.Step` przy dniu długości 240 s, więc wschód słońca to tick 600, a zachód tick 1800.

- `PowerSystemTests` (55): stała nadwyżka przez sekundę daje dokładnie tyle jednostek, ile wynosi moc; pół jednostki jeszcze nie trafia do magazynu; nadwyżka zatrzymuje się na pojemności; zużycie przez pół sekundy jeszcze nic nie zabiera, a przez sekundę zabiera jedną jednostkę; równa produkcja i zużycie nie zmieniają magazynu; panel w nocy nic nie daje, tuż przed wschodem nic, o wschodzie i tuż przed zachodem pełną moc, o zachodzie nic, a przez sekundę dnia daje 10 jednostek; turbina przy 50% wiatru ma moc 1,5 i w dwie sekundy daje 3 jednostki, a bez wiatru nic; noc bez wiatru wyczerpuje magazyn, a kolonia ma zasilanie, dopóki zapas trwa; niedobór bez zapasu wyłącza zasilanie; bez zasilania nic nie jest pobierane, a produkcja napełnia magazyn; poniżej progu zasilanie nie wraca, przy progu wraca, a gdy produkcja pokryje zużycie, wraca od razu; kolonia bez budynków ma zasilanie; utrata i powrót zasilania wysyłają po jednym komunikacie; sumy rosną przy dodaniu i maleją przy usunięciu budynku, a usunięcie budynku, którego nie dodano, rzuca wyjątek; podział jednostki na cząstki przy 10 i 4 tickach na sekundę; błędne argumenty konstruktora i długość ticka, przy której sekunda nie jest całą liczbą ticków, rzucają wyjątek; zapis i wczytanie zachowują resztę cząstek; wczytanie stanu bez zasilania wysyła komunikat, a reszta równa jednej jednostce lub większa jest odrzucana i niczego nie zmienia; po przywróceniu czasu na dzień albo na noc pokazywana produkcja zmienia się od razu, jeszcze przed następnym tickiem; budynek z nieznanym źródłem energii i brak kalendarza są błędami.
- `EnergySettingsTests` (23): poprawne ustawienia nie dają problemów; brak surowca, surowiec spoza bazy i surowiec innej kategorii; wschód i zachód w złej kolejności, równe, poza dobą albo niebędące liczbą; wiatr 0 i 100% jest poprawny, a −1 i 101% nie; próg 1 i równy pojemności jest poprawny, a 0, ujemny i większy niż pojemność nie; wszystkie liczby błędne naraz dają trzy problemy; brak argumentu rzuca wyjątek.
- `BuildingRegistryTests` (5 dla tego dokumentu): postawienie budynku dodaje jego zużycie i produkcję do bilansu, a odrzucone postawienie nie; usunięcie je odejmuje; wczytanie zapisu liczy tylko wczytane budynki, także w nowym rejestrze z nowym bilansem.
- `ProjectSetupTests.EnergySettingsAsset_ProjectData_IsValidForTheGameDatabaseAndStorage`: prawdziwy plik `EnergySettings.asset` istnieje i pasuje do bazy danych gry i ustawień magazynu.

Sprawdzenie ręczne:

1. Otwórz `Main.unity` i wciśnij Play. Konsola jest pusta. Pod surowcami w HUD jest wiersz „Power +0.0/s · use 0/s”, a napisu „No power” nie ma.
2. Postaw budynek mieszkalny (klawisz 2). Wiersz zmienia się na „Power +0.0/s · use 1/s”. Magazyn energii jest pusty, więc po około sekundzie, gdy budynek potrzebuje pierwszej całej jednostki, pojawia się czerwony napis „No power”.
3. Postaw turbinę wiatrową (klawisz 6). Wiersz pokazuje „Power +1.5/s · use 1/s”, a napis „No power” znika od razu, bo produkcja pokrywa zużycie. Energia w magazynie rośnie o około pół jednostki na sekundę.
4. Postaw panel słoneczny (klawisz 5) przed godziną 06:00 w HUD: produkcja się nie zmienia. O 06:00 rośnie o 5, a o 18:00 spada z powrotem.
5. Zaznacz `Assets/_Project/Data/EnergySettings.asset` i ustaw Restart Energy Amount na 2000. Wciśnij Play: konsola pokaże błąd „more than the energy capacity of 1000”, a gra nie wystartuje. Przywróć 50.
6. Przeczytaj test `Tick_TurbineAtHalfWindForTwoSeconds_StoresThreeUnits` w `PowerSystemTests.cs`: pokazuje cząstki na liczbach.

## Pytania, które mogą paść

**Co znaczy „brak zasilania”?** Że magazyn nie miał energii na zużycie budynków. Wtedy cała kolonia jest bez zasilania naraz: żaden budynek nie pobiera energii, a produkcja zbiera się w magazynie. Fabryki wtedy stoją: nic nie zaczynają, nie robią postępu i nie oddają wyrobów, ale zachowują postęp (zob. 10). Wiertnice też stoją i też zachowują postęp (zob. 15). Kopuła też będzie sprawdzać `IsPowered`.

**Dlaczego cała kolonia naraz, a nie budynek po budynku?** To najprostsza zasada do wyjaśnienia i do sprawdzenia. Zespół rozważył współczynnik zasilania i kolejność ważności (tabela wyżej) i wybrał ją świadomie (3 grudnia 2026).

**Po co próg ponownego włączenia?** Żeby kolonia nie migała. Bez niego pierwsza zebrana jednostka od razu by się zużyła i zasilanie znów by zniknęło. Z progiem kolonia czeka, aż zbierze się zapas na dłużej.

**Co to są cząstki energii i dlaczego 1000?** To mniejsze kawałki jednej jednostki, żeby moc na sekundę dało się podzielić na ticki bez ułamków. 1000 = 100 (procenty wiatru) × 10 (ticków na sekundę). Gracz ich nie widzi; w magazynie są zawsze całe jednostki.

**Czy przy zaokrąglaniu nie ginie energia?** Nie. Reszta mniejsza niż jedna jednostka nie jest wyrzucana, tylko czeka na następny tick, i trafia nawet do zapisu gry. Jedyne miejsce, gdzie energia znika celowo, to nadwyżka przy pełnym magazynie i dług kasowany przy utracie zasilania.

**Dlaczego panel działa od 06:00 do 18:00?** To wartości zastępcze w `EnergySettings.asset`. Projektanci mogą je zmienić w Inspectorze. Godziny liczymy z tego samego postępu dnia, z którego HUD pokazuje zegar, więc to, co widzi gracz, zgadza się z regułą.

**Skąd turbiny wiedzą, czy wieje?** Na razie z jednej stałej liczby w danych (50%). Gdy powstanie pogoda (faza 2), będzie ona zmieniać siłę wiatru w trakcie gry.

**Dlaczego bilans jest systemem tickowanym, a magazyn nie?** Bo energia zmienia się z każdą chwilą, nawet gdy gracz nic nie robi. Magazyn sam z siebie nic nie robi w czasie; zmieniają go inne systemy, a bilans energii jest jednym z nich.

**Co się stanie z energią po wczytaniu gry?** Ilość energii wraca z magazynem (zob. 07), stan zasilania i reszta cząstek z bilansem, a sumy zużycia i produkcji z budynkami (zob. 05). Dlatego przy wczytaniu budynki są odtwarzane przed zasilaniem (zob. 12).

**Gdzie projektant zmieni moc panelu albo zużycie fabryki?** W pliku danego budynku w `Assets/_Project/Data/Buildings/`, w grupie pól „Crew and energy” (zob. 06). Godziny słońca, wiatr i próg są w `EnergySettings.asset`.
