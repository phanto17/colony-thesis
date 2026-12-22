# 04 · Pakiety i scena główna

**W jednym zdaniu:** projekt ma jedną scenę główną, `Main.unity`, w której jeden obiekt, `GameBootstrap`, przy starcie tworzy symulację i w każdej klatce przesuwa ją do przodu, a długość dnia w grze odczytuje z pliku danych.

**Stan:** scena główna działa, a symulacja w niej płynie. Na razie nie ma w niej reguł gry działających w czasie; upływ czasu widać w HUD (dzień i godzina, zob. 08).

## Po co nam to

Rdzeń symulacji (zob. 03) to zwykły C#. Sam z siebie nic nie robi: ktoś musi go utworzyć i co klatkę przekazać mu, ile minęło czasu. Tym kimś jest scena. Potrzebujemy więc jednej sceny, od której zaczyna się gra, i jednego obiektu w niej, który wszystko uruchamia.

Potrzebujemy też jasnego spisu pakietów, czyli gotowych części Unity dołączonych do projektu (np. obsługa klawiatury i myszy). Każdy pakiet to kod, który ktoś z zespołu musi umieć wyjaśnić, więc dodajemy tylko te, których naprawdę używamy.

## Jak to działa

1. **Pakiety.** Lista pakietów jest w pliku `Packages/manifest.json`. Używamy:
   - **Input System** (`com.unity.inputsystem`): odczytuje klawiaturę i mysz przez nazwane akcje („przesuń kamerę”, „postaw budynek”) zamiast przez sprawdzanie konkretnych klawiszy w kodzie.
   - **URP** (`com.unity.render-pipelines.universal`): sposób, w jaki Unity rysuje obraz (światło, materiały).
   - **Test Framework** (`com.unity.test-framework`): uruchamia nasze testy Edit Mode. Unity 6.6 dołącza go samo, dlatego nie ma go w `manifest.json`, a mimo to jest w projekcie.
   - **`com.unity.pipeline`**: pakiet działający tylko w edytorze, który pozwala sterować otwartym edytorem z wiersza poleceń (na przykład uruchomić testy). Nie ma go w gotowej grze.
   - **Cinemachine** (`com.unity.cinemachine`, wersja 6.6.0): oficjalny pakiet Unity do prowadzenia kamery; ustawia kamerę gry płynnie za punktem, który przesuwa gracz (zob. 05). Dodany w zadaniu T09 (decyzja z 2026-12-01). Unity samo doinstalowało trzy pakiety, których Cinemachine potrzebuje: Splines, Mathematics i Settings Manager. Autorów i licencje wszystkich czterech zapisujemy w `Docs/ThirdParty.md`.
   - **URP Volumetric Fog** (`com.cqf.urpvolumetricfog`, wersja 0.5.91, autor Cristian Qiu, licencja MIT): jedyny pakiet, który nie pochodzi od Unity. Rysuje mgłę wolumetryczną w atmosferze Marsa (zob. 13). Przyszedł od grafika razem z mapą i jest pakietem osadzonym: jego pliki leżą w folderze `Packages/com.cqf.urpvolumetricfog/` i w repozytorium, a w `manifest.json` go nie ma. Dodany w zadaniu T13 (decyzja z 2026-12-08) i zapisany w `Docs/ThirdParty.md`.
   - Pozostałe pakiety pochodzą z szablonu projektu Unity (połączenie z edytorami kodu i z Unity Version Control, stary system interfejsu uGUI, wbudowane moduły). Jeden z wbudowanych modułów to UI Toolkit, którego używamy do interfejsu gracza (zob. 08).
2. **Ustawienie wejścia.** W **Edit > Project Settings > Player > Active Input Handling** wybrane jest **Input System Package**. Stary system wejścia Unity jest wyłączony, więc każdy skrypt musi korzystać z Input System. Dzięki temu w projekcie jest jeden sposób czytania klawiszy, a nie dwa.
3. **Scena główna.** `Assets/_Project/Scenes/Main.unity` to jedyna scena na liście scen gry (**File > Build Profiles**, numer 0), więc gotowa gra zaczyna się właśnie od niej. Zawiera kamerę (`Main Camera`, a do jej prowadzenia `Camera Focus` i `Isometric Camera`, zob. 05), światło, mapę Marsa `MARS_MAP_TILES` i obiekt atmosfery `MARS_Atmosphere` (zob. 13), obiekty gry `Game Bootstrap`, `Building Placement`, `Placed Buildings` i `Ground Features` (przeszkody i złoża, zob. 05) oraz dwa obiekty interfejsu: `Game UI` (pasek wyboru budynku) i `HUD` (zob. 08). Powstała z dawnej sceny prototypu (`Prototype.unity`), przeniesionej i przemianowanej w edytorze, żeby zachować wszystkie połączenia między obiektami.
4. **Start gry.** Gdy scena się wczytuje, `GameBootstrap` najpierw sprawdza, czy w Inspectorze przypisano mu wszystkie potrzebne pliki i obiekty. Jeśli czegoś brakuje, wypisuje błąd w konsoli i niczego nie uruchamia; kamera i stawianie budynków też wtedy wypisują błąd i same się wyłączają. Jeśli wszystko jest na miejscu, sprawdza dane gry, ustawienia symulacji, ustawienia magazynu, ustawienia energii, ustawienia kolonistów, ustawienia siatki i układ mapy (zob. 05, 06, 07, 09 i 11); gdy są w nich błędy, wypisuje je i również niczego nie uruchamia. Jeśli dane są poprawne, tworzy symulację, potem magazyn globalny z zapasem startowym (zob. 07), bilans energii, który dodaje do symulacji jako system (zob. 09), grunt z przeszkodami i złożami, siatkę budowania, sterowanie i elementy do stawiania budynków (zob. 05). Na końcu przekazuje paskowi wyboru listę budynków, a HUD-owi kalendarz, magazyn, listę surowców, bilans energii i szynę zdarzeń (zob. 08).
5. **Długość dnia z danych.** Długość dnia w grze (2880 s, czyli 48 minut; wartość zastępcza, jeszcze niepotwierdzona) jest zapisana w pliku `Assets/_Project/Data/SimulationSettings.asset`. `GameBootstrap` odczytuje ją i przekazuje symulacji. Projektanci mogą ją zmienić w Inspectorze bez ruszania kodu. Długość ticka (0,1 s) zostaje stałą w kodzie, bo to wartość techniczna, a nie liczba do balansowania gry. W tym samym pliku jest lista prędkości gry, które gracz wybiera w HUD (1, 2 i 3; zob. 08). Przed startem gry `GameBootstrap` sprawdza tę listę (`Validate`): musi zawierać normalną prędkość 1, a prędkości muszą być dodatnie i rosnąć.
6. **Co klatkę.** W każdej klatce `GameBootstrap` przekazuje symulacji, ile trwała klatka w czasie rzeczywistym, a symulacja wykonuje ticki, które się w nim mieszczą (zob. 03). Używamy czasu nieskalowanego (`Time.unscaledDeltaTime`), czyli czasu klatki, którego Unity nie mnoży przez własną prędkość czasu. Symulacja ma własną pauzę i prędkość, więc czas nie może być zmieniany dwa razy.

### Najważniejsze klasy

| Klasa | Zadanie |
| --- | --- |
| `GameBootstrap` | Jedyny punkt wejścia gry: przy starcie sprawdza dane gry, tworzy symulację, magazyn, bilans energii i pozostałe części, w każdej klatce wywołuje `Simulation.Update`, przy zamknięciu sceny zwalnia sterowanie. |
| `SimulationSettings` | Plik danych (ScriptableObject) z długością dnia w grze i listą prędkości gry. Tworzy się go przez **Create > Colony > Simulation Settings**. |
| `Simulation` | Rdzeń symulacji (zob. 03); tutaj tylko tworzony i aktualizowany. |

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| Osobna scena prototypu obok nowej, pustej sceny głównej | Dwie sceny do utrzymania, a `GameBootstrap` musiałby działać także bez kamery i elementów do stawiania budynków. Po przeniesieniu jest jedna scena z jednym obiektem startowym. |
| Kilka scen wczytywanych naraz (osobna scena startowa) | Przydaje się w dużych grach z wieloma poziomami. Nasza gra ma jedną mapę, więc byłaby to złożoność bez korzyści. Menu dodamy jako osobną scenę dopiero wtedy, gdy będzie potrzebne. |
| Długość dnia jako stała w kodzie | Zmiana wymagałaby programisty i nowej kompilacji. Nasza zasada brzmi: liczby do balansowania gry trzymamy w danych. |
| Zwykły czas klatki (`Time.deltaTime`) | Jest mnożony przez `Time.timeScale` z Unity. Gdyby ktoś kiedyś zmienił tę wartość, gra przyspieszyłaby albo zatrzymała się poza kontrolą symulacji, a pauza działałaby w dwóch miejscach naraz. |
| Oba systemy wejścia włączone naraz | Unity na to pozwala, ale wtedy część skryptów mogłaby czytać klawisze po staremu i sterowanie zachowywałoby się różnie w różnych miejscach. |
| **Jedna scena, jeden obiekt startowy, długość dnia w danych, czas nieskalowany (wybrane)** | Jedno miejsce, od którego zaczyna się gra, wszystkie liczby do balansowania w danych, a pauza i prędkość wyłącznie w symulacji. |

## Gdzie to jest w projekcie

- `Assets/_Project/Scenes/Main.unity`: scena główna.
- `Assets/_Project/Scripts/Game/GameBootstrap.cs`: obiekt startowy.
- `Assets/_Project/Scripts/Data/SimulationSettings.cs` i `Assets/_Project/Data/SimulationSettings.asset`: długość dnia i prędkości gry.
- `Assets/_Project/Tests/EditMode/Data/SimulationSettingsTests.cs`: testy sprawdzania listy prędkości.
- `Packages/manifest.json`: lista pakietów.
- `Packages/com.cqf.urpvolumetricfog/`: pakiet osadzony z mgłą wolumetryczną.
- `ProjectSettings/EditorBuildSettings.asset`: lista scen gry (zmieniana w **File > Build Profiles**, nie ręcznie).
- `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: testy ustawień projektu.

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), 4 dla tego dokumentu i 19 dla sprawdzania ustawień symulacji (1005 w całym projekcie):

- `SimulationSettingsAsset_ProjectData_CreatesSimulation`: plik `SimulationSettings.asset` istnieje, a z zapisanej w nim długości dnia da się utworzyć symulację. Test nie przejdzie, jeśli ktoś usunie plik albo wpisze dzień krótszy niż jeden tick.
- `SimulationSettingsAsset_ProjectData_IsValid`: długość dnia i lista prędkości w pliku nie mają błędów.
- `SimulationSettingsAsset_ProjectData_OffersNormalDoubleAndTripleSpeed`: lista prędkości w pliku zawiera 1, 2 i 3.
- `SimulationSettingsTests`: poprawna lista nie ma błędów, także sama prędkość 1 i prędkość wolniejsza niż normalna; pusta lista, prędkość zerowa, ujemna, nieskończona albo niebędąca liczbą, zła kolejność, powtórzenie i brak prędkości 1 dają po jednym błędzie; dzień długości dokładnie jednego ticka jest poprawny, a dzień krótszy, zerowy, ujemny, nieskończony albo niebędący liczbą daje jeden błąd.
- `BuildScenes_ProjectSettings_MainSceneIsFirstAndOnly`: na liście scen gry jest dokładnie jedna scena, `Main.unity`, i jest włączona.

Sprawdzenie ręczne:

1. Otwórz `Assets/_Project/Scenes/Main.unity` i wciśnij Play.
2. W konsoli (**Window > General > Console**) nie powinno być błędów ani ostrzeżeń.
3. Stawianie budynków działa jak w dokumencie 05.
4. Zaznacz `SimulationSettings.asset`, zmień długość dnia na 0 i wciśnij Play: konsola pokaże błąd, że dzień musi trwać co najmniej jeden tick, a po nim komunikaty, że kamera i stawianie budynków nie zostały uruchomione. Przywróć 2880.

Ticki płyną (podczas sprawdzania w trybie Play: około 10 na sekundę, dzień = 28 800 ticków). Widać to w HUD: godzina rośnie o minutę co około 2 sekundy (zob. 08).

## Pytania, które mogą paść

**Od czego zaczyna się gra?** Od sceny `Main.unity`, jedynej na liście scen gry. Jej obiekt `Game Bootstrap` przy starcie tworzy symulację i wszystkie pozostałe części.

**Dlaczego tylko jeden obiekt tworzy wszystko?** Bo wtedy kolejność startu jest zawsze ta sama i widać ją w jednej metodzie. Żaden skrypt nie musi szukać innego ani korzystać z obiektu globalnego, który Unity zachowywałoby między uruchomieniami gry w edytorze.

**Co się stanie, jeśli ktoś zapomni przypisać plik w Inspectorze?** `GameBootstrap` wypisze w konsoli błąd z nazwą problemu i niczego nie uruchomi. Gra nie wystartuje w połowie, z brakującymi częściami.

**Dlaczego używacie czasu nieskalowanego?** Symulacja ma własną pauzę i prędkość gry. Gdyby dostawała czas już przemnożony przez prędkość czasu Unity, prędkość byłaby liczona dwa razy, a pauza mogłaby działać w dwóch miejscach.

**Gdzie zmienić długość dnia?** W pliku `Assets/_Project/Data/SimulationSettings.asset`, w Inspectorze. Kod się nie zmienia; zmiana działa od następnego wciśnięcia Play.

**Dlaczego Test Framework nie jest w `manifest.json`, skoro go używacie?** W Unity 6.6 jest pakietem wbudowanym, dołączanym automatycznie. Widać go w pliku `Packages/packages-lock.json` i w Package Manager.

**Dlaczego jeden pakiet leży w folderze `Packages/`, a nie na liście w `manifest.json`?** To pakiet osadzony: mgła wolumetryczna od zewnętrznego autora, która przyszła razem z mapą. Jego pliki są w naszym repozytorium, więc każdy w zespole ma tę samą wersję i nikt nie musi jej pobierać z sieci. Unity znajduje taki pakiet samo i zapisuje go w `packages-lock.json` jako „embedded”.

**Dlaczego wyłączyliście stary system wejścia?** Żeby w projekcie był jeden sposób czytania klawiatury i myszy. Input System pozwala opisać sterowanie jako akcje i później zmieniać klawisze bez zmiany kodu gry.

**Dlaczego scena prototypu została sceną główną, a nie powstała nowa?** Scena prototypu miała już działające połączenia między kamerą, stawianiem budynków i obiektem startowym. Przeniesienie jej w edytorze zachowało te połączenia, a nowa scena wymagałaby ustawiania wszystkiego od nowa.
