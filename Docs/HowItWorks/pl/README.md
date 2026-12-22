# Jak to działa

Opisy wszystkich systemów, narzędzi i technik użytych w projekcie, napisane prostym językiem. Dzięki nim każda osoba z zespołu potrafi wyjaśnić projekt na obronie pracy, a nie tylko ta, która zbudowała daną część.

To jest wersja główna. Wersja angielska: [How it works](../en/README.md). Mówi to samo, dokument po dokumencie.

Każdy dokument odpowiada na te same pytania, w tej samej kolejności:

1. **W jednym zdaniu:** czym to jest.
2. **Po co nam to:** jaki problem rozwiązuje w naszej grze.
3. **Jak to działa:** krok po kroku, najpierw bez kodu, potem najważniejsze klasy.
4. **Dlaczego takie rozwiązanie:** jakie inne możliwości rozważaliśmy i dlaczego ich nie wybraliśmy.
5. **Gdzie to jest w projekcie:** pliki i klasy.
6. **Skąd wiemy, że działa:** testy i sposób sprawdzenia ręcznie.
7. **Pytania, które mogą paść:** pytania, które może zadać recenzent, z krótkimi odpowiedziami.

Nazwy klas, plików, folderów i pozycji menu Unity zostają po angielsku, bo tak wyglądają w kodzie, w Unity i na GitHubie.

## Spis treści

| Nr | Temat | Zakres |
| --- | --- | --- |
| 01 | [Repozytorium i praca zespołowa](01-repository-and-teamwork.md) | Git, Git LFS, gałęzie, pull requesty, chroniona gałąź `main`, pliki meta, łączenie scen |
| 02 | [Architektura kodu](02-code-architecture.md) | Symulacja oddzielona od warstwy prezentacji, assembly, dane w ScriptableObjectach |
| 03 | [Rdzeń symulacji](03-simulation-core.md) | Stałe ticki, zegar z pauzą i prędkością, kalendarz i dni, komunikaty między modułami |
| 04 | [Pakiety i scena główna](04-packages-and-main-scene.md) | Używane pakiety, pakiet osadzony, ustawienie wejścia, scena główna, `GameBootstrap` jako jedyny punkt wejścia, długość dnia w danych |
| 05 | [Siatka i stawianie budynków](05-grid-and-building-placement.md) | Ukryta siatka kwadratowa, obrysy budynków, przyciąganie do siatki, sprawdzanie nachodzenia, siatka dopasowana do niecki mapy, przeszkody i złoża pod siatką, wiertnica tylko na złożu, jeden poziom zabudowy dla wszystkich budynków, pobieranie kosztu budowy, usuwanie budynków, stan do zapisu gry, kamera Cinemachine, granice widoku kamery |
| 06 | [Dane gry: surowce, budynki, przepisy, złoża i baza danych gry](06-game-data.md) | Surowce i ich kategorie, koszty budowy i ulepszenia, załoga i energia budynków, poziom maksymalny, przepisy fabryki, rodzaje złóż, baza danych gry, układ mapy z przeszkodami wyznaczanymi z mapy i złożami układanymi ręcznie, sprawdzanie danych przed startem |
| 07 | [Magazyn globalny](07-global-storage.md) | Jedna pula surowców, osobna pojemność każdego surowca, premia do pojemności z silosów, nadmiar, wydawanie „wszystko albo nic”, zapas startowy, stan do zapisu gry |
| 08 | [Interfejs gracza](08-player-interface.md) | UI Toolkit, układ w UXML i wygląd w USS, skalowanie do ekranu, pasek wyboru budynku, kliknięcia w pasek, które nie trafiają w świat, HUD z dniem, godziną, surowcami i zasilaniem, przyciski pauzy i prędkości gry |
| 09 | [Bilans energii](09-energy-balance.md) | Produkcja i zużycie energii co tick, nadwyżka do magazynu i niedobór z magazynu, brak zasilania całej kolonii i próg ponownego włączenia, panele słoneczne za dnia, turbiny według siły wiatru, cząstki energii zamiast ułamków |
| 10 | [Kolejka produkcji](10-production-queue.md) | Kolejka zleceń każdej fabryki, miejsca produkcji zależne od poziomu, wejścia pobierane przy zaczęciu przedmiotu, czas w tickach, ścisła kolejność, czekanie na miejsce w magazynie, pauza bez zasilania, panel fabryki, stan do zapisu gry |
| 11 | [Koloniści, żywność i woda](11-colonists-food-and-water.md) | Liczba kolonistów, codzienne utrzymanie po rozpoczęciu dnia, budżet żywnościowy z żywności i wody, głód, przegrana kolonii i pauza, wiersz kolonistów w HUD, stan do zapisu gry |
| 12 | [Zapis i wczytywanie gry](12-saving-and-loading.md) | Szybki zapis (F5) i szybkie wczytanie (F9), migawka kolonii, identyfikatory zamiast zasobów Unity, plik JSON z wersją formatu, zapis przez plik tymczasowy, kolejność odtwarzania systemów, wycofanie wczytania, komunikat w HUD |
| 13 | [Mapa i teren](13-map-and-terrain.md) | Model mapy Marsa w 16 kaflach, niecka i góry ze zmierzonymi rozmiarami, trzy materiały, shader terenu liczony w przestrzeni świata, rzutowanie trójplanarne, tekstury z Poly Haven, przypisywanie materiałów skryptem edytora, duże pliki w Git LFS, atmosfera Marsa: niebo, słońce, mgła odległościowa i wolumetryczna, efekty końcowe, zasięg cieni, polecenie ustawiające i liczby zmienione pod naszą kamerę |
| 14 | [Przeszkody wyznaczane z mapy](14-obstacles-from-the-map.md) | Polecenie edytora, które mierzy model mapy, reguła komórki z przeszkodą (powyżej poziomu zabudowy albo lód w kraterze), najwyższy punkt w komórce, łączenie komórek w prostokąty, plik ustawień, assembly tylko dla edytora, test porównujący zapisane przeszkody z mapą |
| 15 | [Wydobycie](15-mining.md) | Cykl wydobycia każdej wiertnicy, tempo w danych złoża, czas w tickach, cała porcja albo czekanie na miejsce w magazynie, pauza bez zasilania, kolejność systemów w ticku, złoża bez końca, stan do zapisu gry |

Kolejne dokumenty powstają razem z kolejnymi systemami (budynki mieszkalne i wzywanie kolonistów, pogoda, kopuła, trawa, najazdy, ekspedycje, samouczek).

## Słowniczek

| Pojęcie | Znaczenie |
| --- | --- |
| Assembly | Osobno kompilowana część kodu. Każdy nasz moduł to jedno assembly. |
| Baza danych gry | Jeden plik danych z listami wszystkich surowców, złóż, przepisów i budynków w grze. Przed startem gry sprawdza, czy dane są kompletne i spójne. W kodzie: `GameDatabase`. |
| Bilans energii | Reguła, która w każdym ticku zestawia energię wytwarzaną i zużywaną przez stojące budynki: nadwyżkę wkłada do magazynu, niedobór z niego bierze. W kodzie: `PowerSystem`. |
| Budżet żywnościowy | Liczba kolonistów, których na początku dnia wykarmi i napoi zapas z magazynu: najmniejsza z trzech liczb (żyjący koloniści, ilu wykarmi żywność, ilu napoi woda). Koloniści spoza budżetu umierają tego dnia. |
| Commit | Zapisana w gicie migawka zmian razem z opisem, co zmieniono. |
| Cykl wydobycia | Odliczanie jednej wiertnicy: ile ticków minęło i ile potrzeba do następnej porcji surowca. Gdy cykl się kończy, a cała porcja mieści się w magazynie, porcja trafia do magazynu i cykl zaczyna się od nowa. W kodzie: `MiningCycle`. |
| Czas nieskalowany | Czas klatki, którego Unity nie mnoży przez własną prędkość czasu. Symulacja dostaje właśnie ten czas, bo ma własną pauzę i prędkość. W kodzie: `Time.unscaledDeltaTime`. |
| Cząstka energii | Tysięczna część jednostki energii (przy ticku 0,1 s). Bilans energii liczy w cząstkach, żeby ułamki, np. 1,5 jednostki na sekundę z turbiny, nie ginęły przy zaokrąglaniu; do magazynu trafiają tylko całe jednostki. |
| Dzień w grze | Stała liczba ticków (28 800, czyli 48 minut gry przy normalnej prędkości; wartość do potwierdzenia). Reguły dzienne uruchamiają się, gdy zaczyna się nowy dzień. |
| Efekty końcowe | Poprawki nakładane na gotowy obraz klatki, tak jak filtr na zdjęcie: mapowanie tonów, korekcja barw, poświata, winieta. Działają tylko na kamerze z włączonym Post Processing. W Unity: post-processing. |
| Głód | Śmierć kolonistów spoza budżetu żywnościowego. Następuje raz dziennie, na początku dnia (GDD, rozdziały 6 i 15). |
| Godzina w grze | Jedna dwudziesta czwarta dnia w grze. Istnieje tylko na ekranie (zegar w HUD); reguły gry liczą ticki. Przy obecnej długości dnia trwa 2 minuty czasu rzeczywistego. |
| HUD | Stały panel nad obrazem gry z najważniejszymi informacjami: dniem, godziną, surowcami w magazynie, bilansem energii (z napisem „No power”, gdy kolonia nie ma zasilania) i liczbą kolonistów (z napisem „Colony lost” po przegranej), a po zapisie albo wczytaniu gry przez kilka sekund krótki komunikat. Na razie tylko je pokazuje. W kodzie: `HudView`. |
| Identyfikator | Krótki, stały tekst nazywający surowiec, złoże, przepis albo budynek w danych i w zapisie gry, np. `iron`. Gracz go nie widzi. W kodzie: id. |
| JSON | Prosty format tekstowy do zapisywania danych: nazwy pól w cudzysłowach, wartości po dwukropku, listy w nawiasach kwadratowych. Czyta go zarówno komputer, jak i człowiek. W tym formacie jest plik zapisu gry. |
| Kafel mapy | Jedna z 16 części, na które pocięty jest model mapy (około 307 × 307 m). Unity pomija przy rysowaniu kafle, których kamera nie widzi. W scenie: obiekty od `TILE_r0_c0` do `TILE_r3_c3`. |
| Kamera wirtualna | Opis tego, gdzie kamera ma być i jak ma patrzeć, bez rysowania obrazu. Pakiet Cinemachine co klatkę przenosi ten opis na prawdziwą kamerę. W kodzie i w scenie: `CinemachineCamera`, obiekt `Isometric Camera`. |
| Kaskady cieni | Pasy, na które URP dzieli zasięg cieni: blisko kamery cienie są dokładniejsze, dalej mniej dokładne. U nas są cztery. W Unity: shadow cascades. |
| Kategoria surowca | Rodzaj surowca: przedmioty, żywność, woda albo energia. Służy regułom dla całego rodzaju, np. silos zwiększa pojemność każdego przedmiotu. |
| Klatka | Jeden obraz narysowany na ekranie. Klatki trwają różnie długo, ticki zawsze tyle samo. |
| Kolejka produkcji | Lista zleceń jednej fabryki, w kolejności dodania, razem z miejscami produkcji, w których powstają przedmioty. Każda fabryka ma własną. W kodzie: `ProductionQueue`. |
| Kolonista | Mieszkaniec kolonii. Na razie koloniści są tylko liczbą, którą pamięta system populacji; każdy zjada i wypija dzienną porcję. W kodzie: colonist, `PopulationSystem.ColonistCount`. |
| Komórka siatki | Jeden kwadrat niewidocznej siatki budowania (10 m × 10 m). |
| Kopuła | Elektromagnetyczna kopuła ochronna nad środkiem kolonii, wytwarzana przez centrum dowodzenia (GDD, rozdział 4). Większość budynków musi stać pod nią; w danych budynku mówi o tym pole `PlaceableOutsideDome`. W kodzie: dome. |
| Koszt budowy | Lista surowców i ich ilości, które trzeba wydać, żeby postawić budynek, np. 20 żelaza i 5 stali. |
| Koszt ulepszenia | Lista surowców i ich ilości, które trzeba wydać, żeby ulepszyć budynek do poziomu 2. Mają ją tylko budynki z poziomem maksymalnym 2. W kodzie: upgrade cost. |
| LFS | Git Large File Storage: przechowuje duże pliki binarne (modele, tekstury, dźwięk) poza zwykłą historią gita. |
| Magazyn globalny | Jedna wspólna pula wszystkich surowców kolonii, bez transportu między budynkami. W kodzie: `GlobalStorage`. |
| Mapa normalnych | Obraz, który zamiast koloru przechowuje kierunek, w którym zwrócony jest każdy punkt powierzchni. Światło liczone według niego pokazuje drobne wypukłości bez dodatkowych trójkątów. W kodzie: normal map. |
| Materiał | Zasób Unity, który mówi, jak narysować powierzchnię: którym shaderem, z jakimi teksturami i z jakimi ustawieniami. |
| Mgła odległościowa | Mgła, która miesza kolor punktu z kolorem pyłu tym mocniej, im dalej punkt leży od kamery. U nas zaczyna się 500 m od kamery, a pełna jest przy 1800 m. Ustawia się ją w **Window > Rendering > Lighting > Environment**. |
| Mgła wolumetryczna | Mgła, która liczy, ile światła rozprasza pył na drodze od kamery do punktu, więc widać w niej smugi światła słonecznego. Pochodzi z zewnętrznego pakietu URP Volumetric Fog. |
| Miejsce produkcji | Miejsce w fabryce, w którym powstaje jeden przedmiot naraz. Fabryka na poziomie 1 ma jedno, na poziomie 2 dwa. Miejsce jest wolne, robi przedmiot albo trzyma gotowy przedmiot, dla którego brakuje miejsca w magazynie. W kodzie: slot, `ProductionSlot`. |
| Migawka kolonii | Stan całej kolonii z jednej chwili: liczba ticków i stany do zapisu gry wszystkich systemów (magazyn, budynki, zasilanie, koloniści). Powstaje przy zapisie i jest odtwarzana przy wczytaniu. W kodzie: `ColonySnapshot`. |
| Model zastępczy | Prosta bryła (zwykłe pudełko) używana, dopóki nie ma właściwego modelu. W kodzie: placeholder. |
| Nadmiar | Część dodawanej ilości, która nie zmieściła się w magazynie, bo surowiec osiągnął pojemność. Magazyn jej nie przyjmuje, tylko zwraca jej wielkość. W kodzie: overflow. |
| Narzędzie edytora | Kod, który działa tylko w edytorze Unity i pomaga przygotować dane gry. Nie jest częścią zbudowanej gry. Nasze leżą w assembly `Colony.EditorTools`. |
| Niecka | Płaskie zagłębienie pośrodku mapy, otoczone górami. Jej płaskie dno ma około 480 × 490 m i to je obejmuje siatka budowania. To część mapy przeznaczona do gry; tu stanie kolonia. |
| Obrys budynku | Prostokąt komórek siatki, który zajmuje budynek, na przykład 2 × 2. W kodzie: footprint. |
| Pakiet | Gotowa część Unity dołączona do projektu, na przykład Input System do obsługi klawiatury i myszy. Lista pakietów jest w `Packages/manifest.json`. |
| Pakiet osadzony | Pakiet, którego pliki leżą w folderze `Packages/` projektu i w repozytorium, zamiast być pobierane z sieci. Nie ma go w `manifest.json`. U nas to pakiet mgły wolumetrycznej. W Unity: embedded package. |
| Panel fabryki | Okno po prawej stronie ekranu, które otwiera się po kliknięciu fabryki: wybór przepisu i liczby sztuk, dodawanie i anulowanie zleceń, postęp miejsc produkcji. W kodzie: `FactoryPanelView`. |
| Panel słoneczny | Budynek, który produkuje energię tylko w dzień, od wschodu do zachodu słońca (GDD, rozdział 10). W GDD: Solar Panel. |
| Plik zapisu | Plik tekstowy JSON na dysku gracza, w którym leży zapisana kolonia (`colony-save.json`). Surowce, budynki i przepisy są w nim zapisane jako identyfikatory. W kodzie: `SaveFile`, `SaveFileStore`. |
| Pojemność magazynu | Największa ilość jednego surowca, jaką może pomieścić magazyn, np. 500 żelaza. Każdy surowiec ma własną. W kodzie: capacity. |
| Poziom budynku | Stopień rozbudowy budynku: 1 po postawieniu, 2 po ulepszeniu. Nie każdy budynek da się ulepszyć; mówi o tym jego poziom maksymalny (1 albo 2). W kodzie: level, `MaxLevel`. |
| Poziom zabudowy | Jedna wysokość, na której stoją wszystkie budynki, niezależnie od tego, jak wygląda teren pod nimi. W kodzie: build level. |
| Premia do pojemności | Liczba, o którą stojący budynek zwiększa pojemność magazynu dla każdego przedmiotu. Ma ją silos (200, wartość tymczasowa); inne budynki mają 0. Gdy budynek znika, premia też znika. W kodzie: `ItemCapacityBonus`. |
| Prędkość gry | Ile razy szybciej niż normalnie działają reguły. Zmienia liczbę ticków na sekundę czasu rzeczywistego, a nie to, co dzieje się w jednym ticku. Gracz wybiera ją przyciskami „1×”, „2×” i „3×” w HUD; dostępne prędkości są w `SimulationSettings`. |
| Profil efektów | Plik z listą efektów końcowych i ich ustawień. Obiekt Volume w scenie wskazuje profil i mówi, gdzie efekty działają; u nas w całej scenie. W Unity: Volume Profile, u nas plik `MARS_Atmosphere_Profile.asset`. |
| Promień | Wyobrażona linia prosta od kamery przez wskaźnik myszy. Pozwala ustalić, na co wskazuje gracz. |
| Próg ponownego włączenia | Ilość energii w magazynie, przy której kolonia bez zasilania znów je dostaje (wartość zastępcza 50). Dzięki niemu zasilanie nie miga, włączając się i wyłączając co chwilę. W kodzie: `RestartEnergyAmount`. |
| Przegrana kolonii | Koniec gry, gdy głód zostawi tylu kolonistów albo mniej, ile mówi liczba w danych (wartość zastępcza 0, czyli „nikt nie został”). HUD pokazuje wtedy „Colony lost”, a czas staje. W kodzie: `ColonyLost`, `IsLost`. |
| Przepis | Opis jednego przedmiotu, który może zrobić fabryka: co bierze z magazynu (wejścia), co do niego oddaje (wyjścia) i ile sekund gry to trwa. W kodzie: recipe, `RecipeDefinition`. |
| Przeszkoda | Komórki siatki, na których nie może stanąć żaden budynek, np. skała. Komórka jest przeszkodą, gdy grunt albo skała sięga w niej ponad poziom zabudowy albo gdy leży pod lodem w kraterze. Przeszkody są zapisane w układzie mapy; gra nie rysuje dla nich znacznika, bo widać same skały i kratery. W kodzie: obstacle. |
| Przyciąganie do siatki | Przesunięcie wskazanego miejsca do najbliższego dozwolonego, tutaj do całych komórek siatki. W kodzie: snapping. |
| Pull request | Prośba o włączenie gałęzi do `main`. Zmiany są przedtem sprawdzane. |
| Punkt skupienia | Niewidoczny punkt na poziomie zabudowy, na który patrzy kamera. Gracz przesuwa go klawiszami W, A, S, D, a kamera podąża za nim. Klawisze Q i E przesuwają kamerę w lewo i w prawo po okręgu wokół niego. W scenie: obiekt `Camera Focus`. |
| Renderer feature | Dodatkowy krok dopisany do listy kroków, w których URP rysuje klatkę, np. rysowanie mgły wolumetrycznej. Lista jest w pliku renderera (`PC_Renderer.asset`). |
| Rzutowanie trójplanarne | Nakładanie tekstury z trzech kierunków (wzdłuż osi X, Y i Z) i mieszanie wyników zależnie od tego, w którą stronę zwrócona jest powierzchnia. Dzięki temu tekstura nie rozciąga się na stromych ścianach. W kodzie: triplanar. |
| Scena | Plik Unity z obiektami jednego miejsca w grze (kamera, światło, teren, obiekty gry). Nasza gra ma jedną scenę główną, `Main.unity`. |
| ScriptableObject | Zasób Unity przechowujący dane (np. koszt budynku), które można zmieniać w Inspectorze. |
| Serializacja | Zamiana danych z pamięci gry na tekst (albo inny zapis), który można przechować w pliku, i odwrotna zamiana tekstu na dane. U nas robi to `JsonUtility`, narzędzie wbudowane w Unity. |
| Shader | Mały program karty graficznej, który liczy kolor każdego punktu rysowanej powierzchni. Teren i skały mapy rysuje nasz shader `MarsTriplanar`. |
| Siatka modelu | Powierzchnia modelu 3D zbudowana z trójkątów. Mapa składa się z 83 siatek modelu. To nie to samo co siatka budowania, czyli podział terenu na komórki. W kodzie: mesh. |
| Siła wiatru | Część pełnej produkcji, którą dają turbiny wiatrowe, w procentach od 0 do 100 (wartość zastępcza 50). Na razie stała w danych, w fazie 2 zmieni ją pogoda. |
| Stan do zapisu gry | Kopia danych jednego systemu z jednej chwili, z której da się ten system odtworzyć po wczytaniu gry, np. lista postawionych budynków albo zawartość magazynu. Odtwarzanie najpierw sprawdza cały stan i przy błędzie niczego nie zmienia. W kodzie: klasy z końcówką `State`, np. `BuildingRegistryState`, oraz metody `CaptureState` i `Restore`. |
| Surowiec | Wszystko, co kolonia gromadzi w magazynie: przedmioty (np. żelazo, stal), żywność, woda i energia. W kodzie: resource. |
| Symulacja | Część kodu, która przechowuje reguły i stan gry, niezależnie od tego, co widać na ekranie. |
| Szybki zapis i szybkie wczytanie | Zapis kolonii do jednego pliku jednym klawiszem (F5) i wczytanie jej z powrotem drugim (F9), bez menu. Nowy zapis zastępuje poprzedni. |
| Światło otoczenia | Słabe światło, które dociera wszędzie, także w cień, żeby miejsca bez słońca nie były czarne. U nas ma trzy kolory: nieba, horyzontu i gruntu. W Unity: ambient light. |
| Tekstura | Obraz nakładany na model, np. zdjęcie piasku. Tekstury mapy pochodzą z biblioteki Poly Haven. |
| Test Edit Mode | Test automatyczny uruchamiany w edytorze Unity bez wciskania Play. |
| Tick | Jeden stały krok symulacji (0,1 s czasu gry). |
| Tłumienie | Wygładzenie ruchu kamery: zamiast przeskoczyć do nowego miejsca, kamera dochodzi do niego płynnie w ułamku sekundy. W kodzie: damping. |
| Turbina wiatrowa | Budynek, który produkuje energię zależnie od siły wiatru, w dzień i w nocy (GDD, rozdział 10). W GDD: Wind Turbine. |
| UI Toolkit | System Unity do budowania interfejsu gracza (przyciski, paski, okna). Układ opisuje się w plikach UXML, a wygląd w plikach USS. |
| Układ mapy | Plik danych, który mówi, gdzie na siatce leżą przeszkody i złoża (prostokąty komórek). Złoża układamy ręcznie w Inspectorze, a przeszkody wpisuje polecenie, które mierzy mapę (zob. 14). W kodzie: `MapLayout`. |
| USS | Plik z wyglądem interfejsu w UI Toolkit: kolory, rozmiary, odstępy. Działa jak CSS na stronach internetowych. |
| Utrzymanie | Codzienne zużycie żywności i wody przez kolonistów, pobierane z magazynu na początku każdego dnia. W kodzie: upkeep. |
| UXML | Plik z układem interfejsu w UI Toolkit: jakie elementy są na ekranie i co w czym leży. Działa jak HTML na stronach internetowych. |
| Wersja formatu | Numer na początku pliku zapisu, który mówi, w jakim układzie plik został zapisany (teraz 3). Gra czyta tylko pliki swojej wersji, a inne odrzuca z wyjaśnieniem. W kodzie: `SaveFile.CURRENT_FORMAT_VERSION`. |
| Wiertnica | Budynek, który wydobywa surowiec ze złoża, na którym stoi (GDD, rozdział 3). W GDD: Mining Drill. |
| Wierzchołek | Narożnik trójkąta w modelu 3D. Narzędzie do przeszkód mierzy mapę po jej wierzchołkach. W kodzie: vertex. |
| Wschód i zachód słońca | Godziny, między którymi panele słoneczne produkują energię (wartości zastępcze 6:00 i 18:00). Ustawione w `EnergySettings.asset`. |
| Wycofanie wczytania | Przywrócenie kolonii sprzed wczytania, gdy któryś system odrzuci swoją część zapisu. Dzięki temu wczytanie udaje się w całości albo niczego nie zmienia. W kodzie: `ColonySaver.Apply`. |
| Wydobycie | Reguła, według której wiertnice stojące na złożach co pewien czas dodają do magazynu surowiec swojego złoża (złoże żelaza: 1 żelazo co 5 sekund, wartość zastępcza). Bez zasilania staje. W kodzie: mining, `MiningSystem`. |
| Załoga | Liczba kolonistów, których trzeba przydzielić do budynku, żeby działał (GDD, rozdział 6). W kodzie: crew, `CrewRequired`. |
| Zapas startowy | Surowce, które magazyn dostaje na początku nowej gry, np. 100 żelaza. Przy wczytaniu zapisu nie są dodawane. W kodzie: starting stock. |
| Zasięg cieni | Odległość od kamery, do której URP rysuje cienie. U nas 500 m. W Unity: shadow distance, ustawiany w pliku `PC_RPAsset.asset`. |
| Zasięg przesuwania kamery | Największa odległość od środka mapy, na jaką gracz może przesunąć punkt skupienia. Maleje, gdy kamera się oddala (cała siatka do 160 m, 80 m od środka mapy przy najdalszym oddaleniu, 240 m), żeby w kadr nie weszła pustka za górami. W kodzie: `CameraPanRange`. |
| Zasilanie | Stan całej kolonii: ma zasilanie albo go nie ma. Kolonia traci zasilanie, gdy magazyn nie pokrywa niedoboru energii, i odzyskuje je przy progu ponownego włączenia albo gdy produkcja sama pokrywa zużycie. |
| Zbudowana gra | Gra spakowana przez Unity do osobnego programu, który działa bez edytora, u nas `colony-thesis.exe` dla Windows. Trafia do niej tylko to, do czego odwołują się sceny gry (oraz to, co Unity dołącza zawsze), a części dostępne wyłącznie w edytorze w niej nie działają. W Unity: build albo player. |
| Zdarzenie | Komunikat wysyłany przez jedną część gry („aktywowano kopułę”), na który mogą zareagować inne części. |
| Zlecenie | Polecenie gracza dla fabryki: przepis i liczba sztuk, np. 3 × stal. Wejścia każdej sztuki są pobierane dopiero wtedy, gdy ta sztuka się zaczyna. W kodzie: order, `ProductionOrder`. |
| Złoże | Miejsce na mapie z jednym surowcem, np. złoże żelaza. Wiertnica postawiona na złożu wydobywa ten surowiec w tempie zapisanym w danych złoża (zob. 15). Plik danych złoża opisuje rodzaj złoża, a nie jedno miejsce. W kodzie: deposit, `DepositDefinition`. |
| Źródło energii | To, od czego zależy produkcja energii budynku: stała (`Steady`), tylko w dzień (`Solar`) albo według siły wiatru (`Wind`). W kodzie: `EnergySource`. |
