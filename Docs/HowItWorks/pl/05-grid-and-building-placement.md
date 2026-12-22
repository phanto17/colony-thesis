# 05 · Siatka i stawianie budynków

**W jednym zdaniu:** teren kolonii jest podzielony na niewidoczne kwadratowe komórki, każdy budynek zajmuje całkowitą liczbę komórek, a wszystkie budynki stoją na jednej stałej wysokości, zwanej poziomem zabudowy.

**Stan:** prototyp. Budynki są pokazywane jako zwykłe pudełka. Postawienie budynku pobiera jego koszt budowy z magazynu globalnego (zob. 07), a prawy przycisk myszy usuwa budynek. Budynek wybiera się klawiszem albo przyciskiem na pasku u dołu ekranu (zob. 08), a kamerą steruje pakiet Cinemachine. Trzymanie klawisza Q albo E przesuwa kamerę w lewo albo w prawo po okręgu wokół miejsca, na które patrzy. Siatka pokrywa płaskie dno niecki na mapie Marsa (zob. 13). Przeszkody wyznacza z terenu narzędzie edytora (zob. 14), złoża są układane ręcznie w układzie mapy, a wiertnica staje tylko na złożu. Postawione budynki są zapisywane do pliku zapisu klawiszem F5 i wczytywane klawiszem F9 (zob. 12). Kliknięcie lewym przyciskiem w postawioną fabrykę otwiera jej panel z kolejką produkcji (zob. 08 i 10). Budynków nie można obracać.

## Po co nam to

Budynki nie mogą na siebie nachodzić (GDD §3), a każdy ma stały rozmiar. Sprawdzanie tego przy dowolnych pozycjach i kształtach modeli byłoby wolne i nieprzewidywalne. Siatka zamienia pytanie „czy te dwa budynki się zderzają?” na pytanie „czy któraś z tych komórek jest już zajęta?”, a to proste sprawdzenie w tabeli.

Teren nie jest płaski, ale nasze budynki są modelowane na betonowych płytach i palach. Żeby każdy model pasował w każdym miejscu, wszystkie budynki stoją dokładnie na tej samej wysokości. Płyta albo pale modelu sięgają w dół do nierównego gruntu.

Mapa nie jest pusta. Na niektórych komórkach leżą przeszkody, na których nic nie stanie, a na innych złoża surowców. Wiertnica wydobywa surowiec tylko wtedy, gdy stoi na złożu (GDD §3), więc reguły stawiania muszą wiedzieć, co leży pod budynkiem.

Budowanie musi też kosztować: inaczej gracz nie musiałby planować, a cała gospodarka (wydobycie, produkcja, magazyn) nie miałaby celu. Dlatego stawianie budynku pobiera surowce z magazynu globalnego.

## Jak to działa

1. **Siatka.** Obszar gry ma 48 × 48 komórek, każda 10 m × 10 m (łącznie 480 m × 480 m). Pokrywa płaskie dno niecki na mapie Marsa (zob. 13; decyzja z 2026-12-07). Siatka jest wyśrodkowana na środku mapy. Komórka (0, 0) to narożnik o najmniejszych wartościach X i Z; kolumny biegną wzdłuż osi X, wiersze wzdłuż osi Z. Siatka nigdy nie jest rysowana: gracz widzi tylko, jak podgląd budynku przeskakuje z komórki na komórkę.
2. **Obrys budynku.** Każdy typ budynku określa, ile komórek zajmuje, na przykład 2 kolumny × 2 wiersze. To jego obrys. Silos (w danych gry: Silo) ma 1 × 1, budynek mieszkalny (Residential Building) 2 × 2, fabryka (Factory) 3 × 2. To rozmiary tymczasowe.
3. **Przyciąganie do siatki.** Gdy gracz wskazuje miejsce na ziemi, szukamy obrysu, którego środek leży najbliżej wskaźnika. Budynek 1 × 1 jest wyśrodkowany w komórce pod wskaźnikiem. Budynek 2 × 2 jest wyśrodkowany w najbliższym narożniku, w którym stykają się cztery komórki. Każda oś jest przyciągana osobno, więc budynek 3 × 2 jest wzdłuż osi X wyśrodkowany w komórce, a wzdłuż osi Z na granicy komórek.
4. **Grunt pod siatką.** Pod siatką leży grunt (`GroundMap`), który dla każdej komórki pamięta, czy jest na niej przeszkoda (np. skała), złoże albo nic. Przeszkody i złoża pochodzą z układu mapy (`MapLayout`, zob. 06): to dwie listy prostokątów komórek. Złoża są tam układane ręcznie. Przeszkody wpisuje tam narzędzie edytora, które mierzy teren (zob. 14). Grunt powstaje raz, przy starcie gry, a stawianie i usuwanie budynków go nie zmienia. Na przeszkodzie nie może stanąć żaden budynek. Wiertnica (budynek z wymaganym złożem) musi mieć każdą komórkę obrysu na złożu właściwego rodzaju (decyzja z 2026-12-03). Pozostałe budynki mogą stać na złożu: złoże ma znaczenie tylko dla wiertnic.
5. **Sprawdzanie.** Miejsce jest sprawdzane w pięciu krokach: po pierwsze, czy wszystkie komórki obrysu mieszczą się w siatce; po drugie, czy żadna z nich nie jest przeszkodą; po trzecie, czy każda jest wolna; po czwarte, jeśli budynek wymaga złoża, czy każda leży na złożu tego rodzaju; po piąte, czy w magazynie jest cały koszt budowy. Odpowiedź to jedna z sześciu wartości: dozwolone, poza siatką, przeszkoda, zajęte, nie na wymaganym złożu, brak surowców. Komórki są sprawdzane przed kosztem, więc gdy miejsce jest zajęte, a surowców też brakuje, odpowiedź brzmi „zajęte”: gracz dowiaduje się najpierw, że w tym miejscu i tak nic nie stanie.
6. **Stawianie.** Jeśli odpowiedź brzmi „dozwolone”, koszt budowy zostaje pobrany z magazynu dokładnie raz, komórki zapamiętują, który budynek je zajął, budynek trafia na listę postawionych budynków, a zdarzenie ogłasza to, żeby scena mogła go pokazać. Każdy budynek dostaje poziom 1. Fabryka (budynek z miejscami produkcji, zob. 06) dostaje też własną, pustą kolejkę produkcji, którą rejestr przekazuje systemowi produkcji (zob. 10). Pobranie działa na zasadzie „wszystko albo nic” (zob. 07): jeśli brakuje choć jednego surowca, nic nie zostaje pobrane i nic nie staje.
7. **Który budynek stoi w tej komórce.** Każda komórka pamięta nie tylko, że jest zajęta, ale też przez który budynek. Dzięki temu pytanie „co stoi w komórce (12, 30)?” to jedno odczytanie z tabeli, a nie przeszukiwanie listy wszystkich budynków.
8. **Usuwanie.** Usunięcie budynku zwalnia dokładnie jego komórki, usuwa go z listy i ogłasza to zdarzeniem, żeby scena zabrała jego pudełko. Magazyn niczego nie odzyskuje: nie ma zwrotu kosztów (decyzja z 2026-12-01). Usunięcie fabryki zatrzymuje też jej kolejkę produkcji; materiały pobrane na zaczęte przedmioty przepadają.
9. **Stan do zapisu gry.** `CaptureState()` kopiuje listę budynków: dla każdego jego typ, komórkę, w której leży jego najniższy narożnik, i poziom; dla fabryki także stan jej kolejki produkcji, a dla wiertnicy stan jej cyklu wydobycia (zob. 15). Pozostałe komórki da się z tego wyliczyć, bo obrys wynika z typu. `Restore(stan)` robi odwrotnie. Najpierw sprawdza cały zapisany stan na osobnej, pustej siatce postawionej na tym samym gruncie. Jeśli któryś wpis jest pusty, wystaje poza siatkę, stoi na przeszkodzie, nachodzi na inny, jest wiertnicą poza swoim złożem, ma poziom, którego ten typ budynku nie ma, albo ma błędną kolejkę produkcji (fabryka bez kolejki, kolejka przy budynku, który niczego nie produkuje, albo kolejka, której nie da się odtworzyć) albo błędny cykl wydobycia (wiertnica bez cyklu, cykl przy budynku, który nie wymaga złoża, albo cykl z niemożliwym postępem), nic się nie zmienia i zgłaszany jest błąd. Dopiero gdy wszystko się zgadza, usuwa obecne budynki i stawia zapisane. Kosztu nie pobiera ponownie, bo gracz zapłacił go przed zapisem. W pliku zapisu typ budynku i przepisy kolejki są zapisane jako identyfikatory (zob. 12).
10. **Poziom zabudowy.** Pozycja na siatce to tylko dwie liczby (X i Z). Wysokość nie jest jej częścią: to jedna wartość dla całej mapy, przechowywana w ustawieniach siatki. Żadna reguła nie może nadać budynkowi innej wysokości. Poziom zabudowy wynosi teraz 3 m (decyzja z 2026-12-07; wartość tymczasowa, dopóki nie wiemy, jak długie są pale pod modelami budynków). Grunt na dnie niecki leży między -4,5 m a +4,2 m, w większości poniżej 2 m, więc na wysokości 3 m podłoga prawie wszędzie stoi nad gruntem. Tam, gdzie grunt albo skała sięga wyżej, komórka jest przeszkodą (zob. 14).

Przykład: wskaźnik znajduje się 1 m na wschód i 1 m na północ od środka mapy. Dla silosu (1 × 1) wynikiem jest komórka (24, 24), której środek leży 5 m na wschód i 5 m na północ od środka mapy. Dla budynku mieszkalnego (2 × 2) wynikiem są komórki od (23, 23) do (24, 24), wyśrodkowane dokładnie na środku mapy.

Przykład z kosztem: na starcie magazyn ma 100 żelaza i 20 stali, a budynek mieszkalny kosztuje 20 żelaza i 5 stali (wartości tymczasowe, zob. 06 i 07). Po czterech budynkach mieszkalnych zostaje 20 żelaza i 0 stali. Piąty nie stanie: podgląd jest czerwony z powodu braku stali, a kliknięcie niczego nie pobiera. Silos (10 żelaza, bez stali) wciąż można postawić. Usunięcie budynku mieszkalnego nie oddaje żelaza ani stali.

Przykład ze złożem: jedno ze złóż żelaza zajmuje komórki od (36, 26) do (38, 28), czyli 3 × 3. Wiertnica (Mining Drill) ma obrys 2 × 2, więc mieści się na tym złożu w czterech miejscach, np. na komórkach od (36, 26) do (37, 27). Przesunięta o jedną komórkę na wschód, na komórki od (38, 26) do (39, 27), ma dwie komórki poza złożem, więc odpowiedź brzmi „nie na wymaganym złożu”. Silos postawiony na tym samym złożu jest dozwolony.

### Najważniejsze klasy

| Klasa | Zadanie |
| --- | --- |
| `BuildGridSettings` (dane) | Rozmiar komórki, liczba kolumn i wierszy, wysokość poziomu zabudowy. `Validate()` zgłasza rozmiar komórki, który nie jest większy od 0, siatkę bez komórek i wysokość niebędącą liczbą, więc `GameBootstrap` wypisuje je razem z pozostałymi problemami w danych. |
| `BuildingDefinition` (dane) | Jeden typ budynku: identyfikator, nazwa, obrys w komórkach, koszt budowy i pozostałe dane budynku (zob. 06). Lista budynków do wyboru pochodzi z bazy danych gry (`GameDatabase`). |
| `MapLayout` (dane) | Ręcznie ułożony układ mapy: prostokąty przeszkód i złóż (zob. 06). |
| `GridCell` | Adres jednej komórki: kolumna i wiersz. |
| `GridArea` | Prostokąt komórek: obrys budynku w konkretnym miejscu. `FromRect` zamienia prostokąt z danych na taki obszar. |
| `GroundMap` | Grunt pod siatką: dla każdej komórki przeszkoda, złoże albo nic. Odpowiada, czy obszar ma przeszkodę i czy cały leży na danym rodzaju złoża. |
| `GroundPoint` | Pozycja na poziomie zabudowy w metrach (tylko `XMetres` i `ZMetres`). Odrzuca odległość, która nie jest liczbą. |
| `BuildGridGeometry` | Przelicza metry na komórki (przyciąganie do siatki, komórka pod punktem) i komórki z powrotem na metry. |
| `BuildGrid` | Stoi na gruncie (`GroundMap`) i pamięta, który budynek zajmuje każdą komórkę; odpowiada: dozwolone / poza siatką / przeszkoda / zajęte; zajmuje i zwalnia komórki budynku. |
| `PlacementResult` | Odpowiedź na pytanie „czy budynek może tu stanąć?”: dozwolone, poza siatką, przeszkoda, zajęte, nie na wymaganym złożu, brak surowców. |
| `BuildingRegistry` | Lista postawionych budynków; jedyny sposób dodania i usunięcia budynku; sprawdza regułę złoża dla wiertnic; przy stawianiu pobiera koszt z magazynu (`GlobalStorage`); dodaje do magazynu premię do pojemności budynku, gdy budynek staje, i zdejmuje ją, gdy znika (silos, zob. 07); tak samo dopisuje zużycie i produkcję energii budynku do bilansu energii (`PowerSystem`, zob. 09) i je odejmuje; tworzy kolejkę produkcji fabryki, przekazuje ją systemowi produkcji (`ProductionSystem`, zob. 10) i zabiera ją przy usunięciu; tak samo tworzy cykl wydobycia wiertnicy i przekazuje go systemowi wydobycia (`MiningSystem`, zob. 15); wywołuje `OnBuildingPlaced` i `OnBuildingRemoved`; kopiuje i odtwarza stan. |
| `PlacedBuilding` | Jeden budynek na siatce: jego typ, jego komórki, poziom i (tylko fabryka) kolejka produkcji. |
| `BuildingRegistryState`, `PlacedBuildingState` | Stan do zapisu gry: lista budynków, każdy jako typ, komórka narożnika, poziom i (tylko fabryka) stan kolejki produkcji. |

Wszystkie te klasy, poza trzema klasami danych, to zwykły C# bez żadnego związku ze sceną, więc można je testować bez wciskania Play (zob. 02).

### W scenie: wskazywanie, podgląd i kamera

1. **Na co wskazuje mysz.** Prowadzimy wyobrażoną linię prostą (promień) od kamery przez wskaźnik myszy. Nie pytamy, gdzie ta linia trafia w teren. Pytamy, gdzie przecina płaską, poziomą, niewidoczną płaszczyznę na wysokości poziomu zabudowy. To cała „blokada wysokości”: wzniesienia i zagłębienia terenu nie mogą zmienić wyniku, a teren nie potrzebuje kształtu kolizji na potrzeby budowania.
2. **Podgląd.** Punkt przecięcia jest przyciągany do komórek (krok 3 powyżej) i w tym miejscu pojawia się pudełko podglądu, stojące na poziomie zabudowy. Jest zielone, gdy reguły odpowiadają „dozwolone”, a czerwone w pozostałych przypadkach (poza siatką, przeszkoda, zajęte, nie na wymaganym złożu albo brak surowców).
3. **Stawianie.** Kliknięcie lewym przyciskiem myszy prosi reguły o postawienie wybranego budynku. Jeśli się zgodzą, koszt znika z magazynu, a w tym miejscu pojawia się szare pudełko. Budynek wybiera się na dwa sposoby, które zawsze się zgadzają: klawiszami od 1 do 4 (silos, budynek mieszkalny, fabryka, wiertnica) albo kliknięciem przycisku na pasku u dołu ekranu. Przycisk wybranego budynku ma zieloną ramkę. Kliknięcie w pasek nigdy nie stawia ani nie usuwa budynku stojącego za nim: gdy wskaźnik jest nad paskiem, podgląd znika (szczegóły paska w 08). Kliknięcie lewym przyciskiem w postawioną fabrykę nie stawia nowego budynku, tylko otwiera panel tej fabryki (zob. 08 i 10). Tak samo jak pasek, panel zatrzymuje kliknięcia: kliknięcie w panel nie trafia w budynki za nim.
4. **Usuwanie.** Kliknięcie prawym przyciskiem myszy szuka komórki pod wskaźnikiem (tym samym promieniem do poziomu zabudowy) i usuwa budynek, który ją zajmuje. Jego pudełko znika. Kliknięcie w pustą komórkę nic nie robi. Uwaga: liczy się komórka na poziomie zabudowy, więc trzeba wskazać podstawę pudełka, a nie jego dach, bo dach wysokiego pudełka zasłania komórki leżące za nim.
5. **Kamera.** Kamera patrzy pod stałym kątem w dół (50° od poziomu, obrócona o 45°), na niewidoczny punkt skupienia (obiekt `Camera Focus`) leżący na poziomie zabudowy. Klawisze W, A, S, D albo strzałki przesuwają ten punkt, a kółko myszy zmienia odległość kamery od niego (od 60 do 240 m, na starcie 220 m). Punkt nie może wyjść poza siatkę. Samą kamerę ustawia pakiet Cinemachine: nasza kamera wirtualna (obiekt `Isometric Camera`) podąża za punktem skupienia w zadanej odległości, z lekkim wygładzeniem (tłumieniem) ruchu, a mózg Cinemachine (`CinemachineBrain`) na prawdziwej kamerze (`Main Camera`) co klatkę kopiuje jej położenie. Nasz skrypt mówi tylko, gdzie jest punkt i jak daleko ma być kamera; płynne dojście do tego miejsca robi Cinemachine.

   **Granice widoku.** Mapa kończy się za pasmem gór, a dalej nie ma nic: widać tylko jednolity kolor nieba. Im dalej jest kamera, tym więcej terenu pokazuje, więc z daleka zajrzałaby za góry. Dlatego kamera ma dwa ograniczenia. Po pierwsze, nie oddala się bardziej niż na 240 m. Po drugie, jej **zasięg przesuwania** maleje z odległością: do 160 m punkt skupienia może dojść do każdej krawędzi siatki (240 m od środka mapy), dalej zasięg zmniejsza się równomiernie, a przy najdalszym oddaleniu wynosi 80 m od środka. Przykład: przy odległości startowej 220 m punkt może odejść od środka o 120 m. Gdy gracz oddala kamerę, patrząc na brzeg siatki, widok sam przesuwa się w stronę środka. Zasięg nigdy nie spada do zera, więc klawisze W, A, S, D przesuwają widok przy każdej odległości. Liczby 160, 240 i 80 m wynikają z pomiaru na wysokościach terenu dla ekranu 16:9 (zob. „Skąd wiemy, że działa”): przy większych wartościach w kadrze pojawia się pustka za krawędzią mapy. Z najdalszego oddalenia widać naraz około 70% siatki; resztę gracz ogląda, przesuwając albo przybliżając kamerę.
6. **Obracanie kamery.** Dopóki gracz trzyma klawisz Q, kamera przesuwa się w lewo, a dopóki trzyma E, w prawo, po okręgu wokół punktu skupienia. Puszczenie klawisza ją zatrzymuje, w dowolnym miejscu okręgu (decyzja z 2026-12-07). Kamera cały czas patrzy na to samo miejsce, tylko z innej strony, więc teren na ekranie obraca się w przeciwną stronę niż kamera. Działa to w dwóch krokach. Klawisz przesuwa tylko kąt docelowy, o 90° na sekundę (pełne okrążenie w 4 sekundy). Prawdziwy kąt kamery podąża za docelowym jak ciężar na sprężynie (`Mathf.SmoothDamp`, czas wygładzenia 0,3 s): po wciśnięciu klawisza rusza łagodnie i rozpędza się, a w czasie obrotu zostaje trochę za celem. Po puszczeniu klawisza cel staje, a kamera łagodnie do niego dojeżdża i zwalnia, tak samo jak kamera dochodzi do punktu skupienia po przesunięciu klawiszami W, A, S, D. Gdy do celu brakuje mniej niż 0,01°, obrót się kończy. Krótkie stuknięcie klawisza obraca kamerę tylko o kilka stopni. Kamera może kręcić się bez końca; żeby liczby kątów nie rosły, oba kąty są przesuwane razem o pełne 360°, gdy obecny wyjdzie poza zakres 0–360°. Różnica między nimi się nie zmienia, więc na ekranie tego nie widać. Kąt w dół (50°) się nie zmienia. Klawisze W, A, S, D zawsze przesuwają widok względem ekranu: W w górę ekranu, przy każdym kącie kamery. Czas obrotu liczy zegar Unity bez skalowania, tak samo jak przy przesuwaniu, więc kamera obraca się także wtedy, gdy czas w grze stoi (np. po przegranej kolonii, zob. 11). Siatka się nie obraca: obrysy budynków nadal biegną wzdłuż osi X i Z, a na ekranie widać je tylko z innej strony. Stawianie i usuwanie nie wymagało żadnej zmiany, bo promień ze wskazywania (krok 1) zawsze wychodzi z prawdziwej kamery, w jej aktualnym położeniu. Kąt kamery nie trafia do zapisu gry (decyzja z 2026-12-05): po wczytaniu kamera patrzy tak, jak patrzyła przed nim.
7. **Przeszkody i złoża.** Przeszkody nie mają własnego znacznika: są nimi wysokie skały, kratery i wysoki grunt, które gracz i tak widzi na terenie. Przy starcie `GroundFeaturesView` rysuje każde złoże jako brązowy blok. Jego płaski wierzch leży na poziomie zabudowy, czyli tam, gdzie stanie podłoga wiertnicy, a sam blok sięga 10 m w dół, więc jego dolną część zasłania teren. Cienka płytka się nie nadaje: gra nie zna wysokości terenu, więc nie umiałaby położyć jej na gruncie. Bloki są rysowane raz, bo złoża w trakcie gry się nie zmieniają.
8. **Kto co łączy.** Jeden obiekt w scenie, `GameBootstrap`, przy starcie sceny sprawdza dane (także układ mapy), tworzy magazyn, grunt, siatkę, bilans energii, system produkcji, reguły i sterowanie. Magazyn, bilans energii i system produkcji przekazuje regułom stawiania, listę budynków paskowi wyboru, przepisy panelowi fabryki, a wszystko razem kamerze, kontrolerowi stawiania budynków i widokowi. Kontroler nasłuchuje kliknięć paska. Żaden skrypt nie szuka innego skryptu.

| Klasa (w `Colony.Game`, chyba że zaznaczono inaczej) | Zadanie |
| --- | --- |
| `GameBootstrap` | Tworzy wszystko przy starcie sceny i łączy części ze sobą. |
| `PrototypeControls` | Klawisze i przyciski myszy używane w prototypie, odczytywane przez Input System z Unity. `TurnDirection` mówi, czy teraz jest trzymany Q, czyli kamera w lewo (-1), E, czyli kamera w prawo (1), czy żaden z nich albo oba naraz (0). |
| `BuildSite` | Poziom zabudowy w scenie: wskaźnik na ekranie → obrys albo jedna komórka oraz komórki → pozycja w świecie. |
| `BuildingPlacementController` | Pamięta wybrany budynek (z klawisza albo z paska). W każdej klatce: pomija świat, gdy wskaźnik jest nad paskiem albo panelem fabryki, usuwa budynek po kliknięciu prawym przyciskiem, otwiera panel po kliknięciu lewym w fabrykę, znajduje komórki pod wskaźnikiem, pokazuje podgląd, stawia budynek po kliknięciu lewym. |
| `PlaceholderBox` | Pudełko zastępujące model: budynku (o rozmiarze obrysu i wysokości 8 m) albo złoża (o podanej wysokości). Rysuje je materiał, który podaje widok tworzący pudełko; wszystkie trzy widoki mają w scenie podpięty ten sam materiał `PlaceholderBox`. Kolor każdego pudełka nadaje kod. |
| `GroundFeaturesView` | Rysuje raz, przy starcie, złoża z układu mapy jako bloki zastępcze. |
| `PlacedBuildingsView` | Nasłuchuje `OnBuildingPlaced` i `OnBuildingRemoved`: tworzy pudełko dla każdego postawionego budynku i niszczy pudełko usuniętego. |
| `IsometricCameraRig` | Ustawia kąt kamery wirtualnej Cinemachine, przesuwa punkt skupienia, zmienia odległość kamery (przybliżanie) i obraca kamerę. Pamięta dwa kąty obrotu: obecny i docelowy. Trzymany Q albo E przesuwa docelowy o 90° na sekundę, a obecny co klatkę zbliża się do docelowego jak na sprężynie (`Mathf.SmoothDamp`), z prędkością, którą klasa też pamięta. Co klatkę pyta też `CameraPanRange` o zasięg przesuwania dla obecnej odległości i trzyma punkt skupienia w tym zasięgu. |
| `CameraPanRange` | Zasięg przesuwania kamery: mówi, jak daleko od środka mapy może leżeć punkt skupienia przy danej odległości kamery. Do odległości pełnego zasięgu (160 m) oddaje całą siatkę, przy najdalszym oddaleniu (240 m) zasięg, który ma tam zostać (80 m), a pomiędzy zmniejsza zasięg równomiernie. To zwykła struktura bez dostępu do sceny, więc ma własne testy. `GetLimitMetres` odpowiada dla jednej odległości kamery; `GetFullLimitMetres` podaje zasięg bliskiej kamery, czyli połowę siatki wzdłuż każdej osi, i jest jedynym miejscem, które go oblicza. Wszystkie trzy liczby są zapisane w scenie, na obiekcie `Isometric Camera`. |
| `BuildingPickerView` (w `Colony.UI`) | Pasek przycisków wyboru budynku: zgłasza kliknięcia, podświetla wybrany budynek, odpowiada, czy wskaźnik jest nad paskiem (zob. 08). |
| `FactoryPanelView` (w `Colony.UI`) | Panel fabryki: kolejka produkcji jednej fabryki, przyciski przepisów i zleceń; odpowiada, czy wskaźnik jest nad panelem (zob. 08 i 10). |

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| Swobodne stawianie, nachodzenie sprawdzane fizyką Unity | Liczba możliwych pozycji jest nieograniczona, więc budynki stają prawie na styk albo lekko obrócone; sprawdzenie zależy od kształtów kolizji (colliderów) w scenie i nie da się go testować poza trybem Play. |
| Siatka sześciokątna (jak w *Surviving Mars*) | Dobrze pasuje do okrągłych kopuł, ale obrysy, rozmiary modeli i obliczenia są trudniejsze; nasze budynki są prostokątne. |
| Widoczne linie siatki podczas budowania | Zespół zdecydował, że ich nie będzie: podgląd przyciągany do komórek wystarcza graczowi jako informacja, a widok pozostaje czysty. |
| Budynki dopasowane do wysokości terenu | Każdy model musiałby pasować do każdego zbocza; sąsiednie budynki stałyby na różnych wysokościach. |
| Wyrównywanie terenu pod każdym budynkiem | Wymaga edycji terenu w trakcie gry i zmienia teren przygotowany przez grafika. |
| **Ukryta siatka kwadratowa, jeden poziom zabudowy (wybrane)** | Nachodzenie to sprawdzenie w tabeli, rozmiary to całe komórki, każdy model pasuje w każdym miejscu, a reguły są zwykłym kodem, który można sprawdzić testami. |
| Szukanie wskazanego miejsca fizycznym raycastem w teren | Wymaga kształtu kolizji dla całego terenu (kosztowne przy szczegółowym modelu terenu) i zwraca wysokość terenu, której nie chcemy. Przecięcie promienia z płaską płaszczyzną to jedno krótkie obliczenie. |
| Komórka pamięta tylko „zajęta / wolna”, a budynku szukamy na liście | Przy usuwaniu trzeba by przeszukiwać wszystkie budynki, a dwie informacje (tabela i lista) mogłyby się rozjechać. Zapamiętanie budynku w komórce daje odpowiedź od razu i zwalnia dokładnie te komórki, które ten budynek zajął. |
| Osobna klasa `PlacementValidator` (była w planie zadania) | Te same reguły byłyby w dwóch miejscach. Siatka już sprawdza granice i nachodzenie, a rejestr dokłada koszt; trzecia klasa nic by nie dodała (decyzja z 2026-12-01). |
| Najpierw sprawdzić `CanAfford`, potem pobrać koszt | `TryRemove` w magazynie sam działa na zasadzie „wszystko albo nic”, więc jedno wywołanie wystarcza. `CanAfford` służy tylko do kolorowania podglądu, bo niczego nie zmienia. |
| Zwrot części kosztów przy usuwaniu | Projekt gry tego nie określa. Zespół zdecydował: na razie bez zwrotu, bo to najprostsza reguła i nie ma czego stroić. Jeśli to się zmieni, procent zwrotu trafi do danych. |
| Odtwarzanie zapisu budynek po budynku, z przerwaniem przy pierwszym błędzie | Przy błędzie w połowie zostałaby połowa kolonii. Sprawdzenie całego stanu na osobnej siatce przed jakąkolwiek zmianą gwarantuje, że wczytanie albo udaje się w całości, albo niczego nie zmienia. |
| Własny skrypt, który sam ustawia kamerę (tak było w prototypie przed T09) | Działał, ale każde wygładzenie ruchu, ograniczenia czy późniejsze obracanie kamery (T09b) trzeba by pisać i testować samemu. |
| Losowe rozmieszczenie złóż przy starcie gry (GDD, rozdział 8) | Na razie nie: wymaga generatora, zapisu ziarna losowania albo położenia złóż w zapisie gry i testów ze stałym ziarnem. Ręczny układ mapy to dane, więc nie trzeba go zapisywać. Losowanie może później wypełniać ten sam `GroundMap` (decyzja z 2026-12-03). |
| Wiertnica może dotykać złoża tylko jedną komórką | Łatwiej ją postawić, ale reguła byłaby mniej czytelna. „Cały obrys na złożu” widać od razu (decyzja z 2026-12-03). |
| Złoże zarezerwowane tylko dla wiertnic | GDD tego nie wymaga; gracz sam decyduje, czy zabuduje złoże (decyzja z 2026-12-03). |
| Przeszkody jako „budynki” w rejestrze | Gracz mógłby je usuwać prawym przyciskiem, a zapis gry musiałby je pomijać. Przeszkoda to część terenu, a nie budynek. |
| **Osobny grunt (`GroundMap`) pod siatką budynków (wybrane)** | Siatka nadal ma jedno zadanie (który budynek zajmuje komórkę), a grunt drugie (co leży pod spodem). Sprawdzanie zapisu przy wczytaniu stawia siatkę próbną na tym samym gruncie, więc reguły przeszkód i złóż działają także tam. |
| **Pakiet kamery Cinemachine (wybrane, decyzja z 2026-12-01)** | To oficjalny pakiet Unity: wygładzanie ruchu, odległość od celu i ustawienia obiektywu ma gotowe i sprawdzone. Nasz skrypt tylko przesuwa punkt skupienia i zmienia odległość. Koszt: nowy pakiet w projekcie (zapisany w `Docs/ThirdParty.md`) i jedno nowe odwołanie w `Colony.Game`. |
| Obrót kamery skokiem, od razu o 90° | Najprostsze, ale gracz łatwo traci orientację: obraz zmienia się w jednej klatce i nie widać, w którą stronę obrócił się świat. Płynny obrót pokazuje to wyraźnie (decyzja z 2026-12-05). |
| Obrót ze stałą prędkością (360° na sekundę, ćwierć sekundy na obrót) | Tak było w pierwszej wersji T09b. Tymoteusz sprawdził ją w grze: obrót ruszał i stawał gwałtownie, a przez to wyglądał prawie jak skok i nie pasował do łagodnego przesuwania kamery. Sprężyna rusza i staje łagodnie (decyzja z 2026-12-07). |
| Obrót o 90° na jedno wciśnięcie (druga wersja T09b) | Gracz mógł patrzeć tylko z czterech stron, a żeby obrócić kamerę dalej, musiał wciskać klawisz wiele razy. Tymoteusz zdecydował, że trzymanie klawisza ma obracać kamerę bez przerwy (decyzja z 2026-12-07). |
| Po puszczeniu klawisza dojazd do najbliższego z czterech widoków | Zachowałby cztery stałe widoki, a krótkie stuknięcie nadal dawałoby 90°. Tymoteusz wybrał zatrzymanie w miejscu: gracz sam ustawia kąt, z którego najlepiej widać zasłonięte budynki (decyzja z 2026-12-07). |
| Komponent orbity Cinemachine (`CinemachineOrbitalFollow`) | Robi to samo: kamera krąży wokół celu. Wymagałby jednak przebudowy kamery wirtualnej w scenie i nowego sposobu ustawiania odległości, a obecny układ potrzebował tylko zmiany kąta. |
| **Obrót trzymaniem Q (kamera w lewo) albo E (kamera w prawo), 90° na sekundę, zatrzymanie w dowolnym miejscu, wygładzony jak sprężyna (wybrane, decyzje z 2026-12-05 i 2026-12-07)** | Działa tak jak przesuwanie kamery: trzymasz klawisz, kamera jedzie, puszczasz, łagodnie staje. Gracz sam wybiera kąt. Dowolny kąt niczego nie psuje, bo stawianie budynków działa przy każdym położeniu kamery (krok 1). Q i E leżą obok W, A, S, D, którymi gracz już przesuwa kamerę. |
| Kamera oddalana do 600 m, z przesuwaniem po całej siatce przy każdej odległości (tak było do 2026-12-08) | Z daleka kamera pokazywała pustkę za górami: mapa ma 1227 m szerokości, a kamera z 600 m widzi dalej. Z brzegu siatki pustka była widoczna już od około 190 m. |
| Tylko mniejsze najdalsze oddalenie (180 m), przesuwanie bez zmian | Wystarczyłaby jedna liczba zamiast reguły, ale 180 m to bliżej niż widok startowy (220 m), więc gracz widziałby naraz mniejszą część kolonii. |
| Zostawić 600 m i poczekać, aż grafik doda teren wokół mapy | Do tego czasu pustka byłaby widoczna, a większy teren to więcej pracy dla grafika i więcej do rysowania w każdej klatce. Gdy otoczenie mapy powstanie, wystarczy zmienić liczby kamery w scenie. |
| Kamera, która przy oddalaniu pochyla się coraz bardziej w dół | Kamera patrząca bardziej z góry widzi mniej daleko, więc mogłaby się oddalić bardziej (przy kącie 80° na około 470 m, z prawie całą siatką w kadrze). Zmienia to jednak wygląd gry przy oddaleniu i wymaga więcej kodu; wybrano prostszą regułę. |
| Najdalsze oddalenie 270 m i zasięg przesuwania malejący do zera (pierwsza wersja z 2026-12-08) | Pustki nie było widać, ale przy najdalszym oddaleniu kamera stała przypięta do środka mapy, a krok bliżej zostawało tylko 44 m ruchu. Tymoteusz sprawdził to w grze: wyglądało, jakby W, A, S, D przestały działać. |
| **Najdalsze oddalenie 240 m i zasięg przesuwania malejący od 160 m do 80 m (wybrane, decyzja z 2026-12-08)** | Pustka nigdy nie wchodzi w kadr, z bliska gracz nadal dojeżdża do każdej krawędzi siatki, a przesuwanie działa przy każdej odległości. Reguła to cztery liczby i jedna prosta funkcja, którą sprawdzają testy. Cena: z najdalszego oddalenia widać naraz około 70% siatki, a nie całą. |

Dlaczego rozmiar komórki i poziom zabudowy są w zasobie z danymi, a nie w kodzie: to wartości projektowe, które zespół może zmienić (liczby w GDD nie są ostateczne). Ich zmiana to edycja w Inspectorze, a nie zmiana kodu.

## Gdzie to jest w projekcie

- `Assets/_Project/Scripts/Building/`: `GridCell`, `GridArea`, `GroundPoint`, `GroundMap`, `PlacementResult`, `BuildGrid`, `BuildGridGeometry`, `GridSizeCheck`, `PlacedBuilding`, `BuildingRegistry`, `BuildingRegistryState`, `PlacedBuildingState`.
- `Assets/_Project/Scripts/Data/`: `BuildGridSettings`, `BuildingDefinition`, `MapLayout`, `DepositPlacement`.
- `Assets/_Project/Data/BuildGridSettings.asset`: wartości siatki.
- `Assets/_Project/Data/MapLayout.asset`: przeszkody i złoża na mapie.
- `Assets/_Project/Data/Buildings/`: jeden zasób na każdy typ budynku.
- `Assets/_Project/Tests/EditMode/Building/`: testy.
- `Assets/_Project/Scripts/Game/`: `GameBootstrap`, `PrototypeControls`, `BuildSite`, `BuildingPlacementController`, `PlaceholderBox`, `PlacedBuildingsView`, `GroundFeaturesView`, `IsometricCameraRig`, `CameraPanRange`.
- `Assets/_Project/Tests/EditMode/Game/CameraPanRangeTests.cs` i `Assets/_Project/Tests/EditMode/Project/CameraViewTests.cs`: testy granic widoku kamery.
- `Assets/_Project/Art/Materials/PlaceholderBox.mat`: materiał wszystkich pudełek (shader Lit z URP, kolor biały).
- `Assets/_Project/Tests/EditMode/Game/PlaceholderBoxTests.cs` i test `PlaceholderBoxView_MainScene_HasLitBoxMaterial` w `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: testy materiału pudełek.
- `Assets/_Project/Scripts/UI/BuildingPickerView.cs` oraz `Assets/_Project/UI/`: pasek wyboru budynku (zob. 08).
- `Assets/_Project/Scenes/Main.unity`: scena główna (zob. 04) (kamera `Main Camera` z `CinemachineBrain`, kamera wirtualna `Isometric Camera`, punkt `Camera Focus`, światło, mapa Marsa `MARS_MAP_TILES` (zob. 13), obiekty `Game Bootstrap`, `Building Placement`, `Placed Buildings`, `Ground Features`, `Game UI`, `Factory Panel`).

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), 203 w folderze `Building`:

- `BuildGridGeometryTests`: przyciąganie dla obrysów nieparzystych i parzystych, wskaźnik dokładnie na granicy komórek, wskaźnik poza siatką oraz to, że przyciągnięty środek nigdy nie leży dalej niż pół komórki od wskaźnika; komórka pod punktem, także na granicy komórek i poza siatką; obrys bez komórek jest odrzucany.
- `BuildGridTests`: obrys dotykający krawędzi siatki jest dozwolony, a wysunięty o jedną komórkę dalej jest odrzucany; nachodzenie na jedną zajętą komórkę jest odrzucane; stanie tuż obok budynku jest dozwolone; obrys nachodzący na jedną komórkę przeszkody dostaje odpowiedź „przeszkoda”, a stanie tuż obok niej jest dozwolone; obrys poza siatką i zarazem na przeszkodzie dostaje „poza siatką”; zwolnienie budynku zwalnia dokładnie jego komórki, a próba zwolnienia budynku, który tam nie stoi, jest błędem; wyszukanie budynku w komórce zajętej, wolnej i poza siatką.
- `BuildingRegistryTests`: rejestr nie powstanie bez bilansu energii ani bez systemu produkcji; postawienie dodaje budynek, wywołuje zdarzenie jeden raz i pobiera koszt dokładnie raz; przy koszcie równym zawartości magazynu budynek staje, a magazyn jest pusty; gdy brakuje jednej sztuki, budynek nie staje i nic się nie zmienia; drugi budynek na tych samych komórkach jest odrzucany i nie pobiera kosztu; miejsce zajęte i zarazem za drogie daje odpowiedź „zajęte”; budynek da się znaleźć po każdej jego komórce; usunięcie zwalnia komórki, wywołuje zdarzenie jeden raz i niczego nie oddaje; usunięcie tego samego budynku drugi raz albo budynku z innego rejestru jest błędem; skopiowany stan odtworzony w nowym rejestrze daje te same budynki bez pobierania kosztu; stan z nachodzącymi budynkami, z budynkiem poza siatką albo z pustym wpisem jest odrzucany i niczego nie zmienia; postawienie, usunięcie i wczytanie silosu zmienia pojemność magazynu o jego premię (szczegóły w 07); postawienie, usunięcie i wczytanie budynku zmienia sumy bilansu energii, a odrzucone postawienie ich nie zmienia (szczegóły w 09).
- `BuildingRegistryProductionTests`: postawiona fabryka ma poziom 1 i pustą kolejkę z jednym miejscem, która działa w systemie produkcji, a silos nie ma kolejki; usunięcie fabryki zatrzymuje jej kolejkę; zapis i wczytanie oddają poziom i kolejkę, a stara kolejka zastąpionej fabryki przestaje działać; fabryka wczytana na poziomie 2 ma dwa miejsca; wczytanie poziomu, którego budynek nie ma, fabryki bez kolejki, kolejki przy budynku, który niczego nie produkuje, albo zepsutej kolejki jest odrzucane i niczego nie zmienia; `PlacedBuilding` odrzuca fabrykę bez kolejki, kolejkę ze złą liczbą miejsc i poziom powyżej maksymalnego.
- `GroundMapTests`: przeszkody i złoża zajmują dokładnie swoje komórki; przeszkoda albo złoże poza siatką lub na komórkach, na których już coś leży, są odrzucane; obszar cały na złożu, wystający o jedną komórkę, na innym rodzaju złoża i na dwóch stykających się złożach tego samego rodzaju; grunt zbudowany z układu mapy; pytanie, czy komórka poza siatką jest przeszkodą, jest błędem.
- `BuildingRegistryGroundTests`: wiertnica cała na swoim złożu staje i płaci raz; wiertnica w połowie na złożu, na innym rodzaju złoża i na zwykłym gruncie jest odrzucana i nic nie płaci; wiertnica na złożu zajętym przez inny budynek dostaje „zajęte”; wiertnica poza złożem przy braku surowców dostaje najpierw „nie na wymaganym złożu”; zwykły budynek może stać na złożu; budynek na przeszkodzie jest odrzucany i nic nie płaci; wczytanie wiertnicy poza złożem albo budynku na przeszkodzie jest odrzucane i niczego nie zmienia.
- `GridAreaTests`: obrys o rozmiarze zerowym lub ujemnym jest odrzucany; `FromRect` odczytuje kolumnę, wiersz, szerokość i wysokość.
- `GroundPointTests`: punkt przechowuje swoje dwie odległości; odległość niebędąca liczbą albo nieskończona jest odrzucana.
- `BuildingRegistryStateTests`: stanu do zapisu gry nie da się utworzyć bez listy, a stan trzyma własną kopię przekazanej listy.
- `BuildGridSettingsTests` (folder `Data`, 12 testów): poprawne liczby i najmniejsza siatka nie dają problemów; rozmiar komórki 0, ujemny, nieskończony albo niebędący liczbą, bok bez komórek i poziom zabudowy niebędący liczbą dają po jednym problemie; poziom zabudowy poniżej zera jest poprawny.

Granice widoku kamery mają 21 testów w dwóch innych folderach:

- `CameraPanRangeTests` (folder `Game`, 20 testów): cały zasięg przesuwania aż do odległości pełnego zasięgu; przy najdalszym oddaleniu i za nim zasięg, który ma tam zostać (także zero, jeśli tak ustawiono); pomiędzy nimi zasięg maleje równomiernie, osobno wzdłuż osi X i Z; zasięg przy najdalszym oddaleniu nie może być większy niż pełny; gdy obie odległości są równe, cały zasięg obowiązuje aż do najdalszego oddalenia; zasięg bliskiej kamery to połowa siatki wzdłuż każdej osi; ujemny zasięg oraz odległość pełnego zasięgu ujemna albo większa niż najdalsze oddalenie są odrzucane.
- `CameraViewTests` (folder `Project`, 1 test): bierze liczby kamery zapisane w scenie głównej, rozmiar siatki i wysokości terenu (obraz wysokości, który powstał dla mgły przy gruncie, zob. 13). Ustawia kamerę co 10 m odległości, w środku, na bokach i w narożnikach dozwolonego obszaru, z 24 stron, i z 63 punktów kadru prowadzi promienie, aż trafią w teren. Test nie przechodzi, jeśli choć jeden promień wyleci poza mapę, nie trafiając w grunt. Sprawdziliśmy, że test wykrywa błąd: z dawną wartością 600 m nie przechodzi.

Materiał pudełek mają 4 testy:

- `PlaceholderBoxTests` (folder `Game`, 1 test): pudełka bez materiału nie da się utworzyć. Brak materiału daje błąd od razu, zamiast różowego pudełka dopiero w zbudowanej grze.
- `PlaceholderBoxView_MainScene_HasLitBoxMaterial` (folder `Project`, 3 przypadki): w zapisanej scenie głównej każdy z trzech widoków, które tworzą pudełka (`BuildingPlacementController`, `PlacedBuildingsView`, `GroundFeaturesView`), ma materiał z shaderem Lit z URP. Sprawdziliśmy, że test wykrywa błąd: zanim materiał został podpięty w scenie, nie przechodził.

Reszta części działającej w scenie (wskaźnik, podgląd, usuwanie, pasek, ruch kamery, przeszkody i złoża) nie ma testów automatycznych; sprawdza się ją ręcznie:

1. Otwórz `Assets/_Project/Scenes/Main.unity` i wciśnij Play.
2. Przesuwaj mysz nad terenem: zielone pudełko podąża za nią, skacząc co jedną komórkę.
3. Kliknij lewym przyciskiem: zostaje szare pudełko. Wskaż je ponownie: podgląd robi się czerwony, a kliknięcie nic nie daje.
4. Wciśnij 2 i postaw cztery budynki mieszkalne. Piąty podgląd jest czerwony nawet na wolnym terenie, bo zabrakło stali (20 stali na starcie, 5 na budynek), a kliknięcie nic nie stawia. Wciśnij 1: silos wciąż można postawić.
5. Wskaż podstawę szarego pudełka i kliknij prawym przyciskiem: pudełko znika, a w tym miejscu można znowu postawić budynek. Stali nie przybywa (nie ma zwrotu), więc piąty budynek mieszkalny nadal jest czerwony. Prawy klik w pusty teren nic nie robi.
6. Wciśnij 3: podgląd zmienia się na 3 × 2 komórki, a zieloną ramkę dostaje przycisk „3. Factory” na pasku.
7. Kliknij przycisk „1. Silo” na pasku: podgląd zmienia się na 1 × 1, ramka przechodzi na ten przycisk, a za paskiem nic nie staje. Przesuń wskaźnik nad pasek: podgląd znika.
8. Przesuwaj kamerę klawiszami W, A, S, D i przybliżaj kółkiem myszy: kamera dochodzi do nowego miejsca płynnie, a nie skokiem. Przybliżanie zatrzymuje się na granicach (60 i 240 m). Oddal kamerę do końca i przytrzymaj E przez pełne okrążenie: nigdzie w kadrze nie widać pustki za krawędzią mapy (jednolitego koloru nieba). Przy najdalszym oddaleniu przesuń widok klawiszami W, A, S, D w każdą stronę do oporu: widok się przesuwa (do 80 m od środka mapy) i nadal nie widać pustki. Przybliż, przesuń widok na brzeg siatki i oddalaj: widok sam wraca w stronę środka mapy. Przesuń podgląd poza krawędź terenu: robi się czerwony.
9. Zaznacz dowolne postawione pudełko w oknie Hierarchy: jego pozycja Y zawsze wynosi 7 (poziom zabudowy 3 plus połowa 8-metrowej wysokości pudełka), gdziekolwiek stoi.
10. Zatrzymaj grę, zmień `Build Level Height Metres` w `BuildGridSettings.asset` na 5 i wciśnij Play: każde pudełko i każdy blok złoża stoi teraz 2 m wyżej. Przywróć wartość 3.
11. Wciśnij Play i oddal kamerę kółkiem myszy (kamera startuje nad środkiem mapy): około 140 m od środka, na wschodzie, na północnym zachodzie i na południu, wystają z gruntu trzy brązowe bloki (złoża żelaza).
12. Wciśnij 4 (wiertnica). Na zwykłym terenie podgląd jest czerwony. Na brązowym bloku robi się zielony dopiero wtedy, gdy wszystkie cztery komórki leżą na bloku: na każdym bloku (3 × 3) są cztery takie miejsca. Kliknij: wiertnica staje, a żelaza ubywa o 15. Co wiertnica robi dalej, opisuje dokument 15.
13. Wciśnij 1 i wskaż brązowy blok: podgląd silosu jest zielony, bo zwykłe budynki mogą stać na złożu.
14. Wskaż dowolnym budynkiem wysoką skałę, krater z lodem i podnóże gór przy krawędzi siatki: podgląd jest czerwony, a kliknięcie nic nie stawia. Na niskiej skale podgląd zostaje zielony: skała jest niższa niż poziom zabudowy, więc mieści się pod podłogą.
15. Wciśnij 3, postaw fabrykę i kliknij ją lewym przyciskiem: po prawej stronie otwiera się panel „Factory · level 1”, a w miejscu kliknięcia nic nowego nie staje. Kliknięcia w panel nie stawiają budynków za nim. Usuń fabrykę prawym przyciskiem: panel się zamyka. Pracę samej kolejki sprawdza się według kroków w 10.
16. Przytrzymaj E: kamera przesuwa się w prawo po okręgu wokół środka ekranu, a teren obraca się w lewo. Rusza łagodnie i kręci się, dopóki trzymasz klawisz, około ćwierć okrążenia na sekundę. To, na co patrzyła, zostaje na środku. Puść E: kamera łagodnie zwalnia i staje tam, gdzie dojechała, a nie skokiem. Przytrzymaj Q: kamera jedzie w lewo.
17. Krótko stuknij Q: kamera obraca się tylko o kilka stopni. Przytrzymaj E dłużej niż 4 sekundy: kamera robi pełne okrążenie i jedzie dalej bez szarpnięcia.
18. Przy kilku różnych kątach kamery przytrzymaj W: widok zawsze przesuwa się w górę ekranu. A, S i D też działają względem ekranu.
19. Przy kilku różnych kątach kamery (także krzywych, np. po krótkim stuknięciu Q) postaw budynek 3 × 2 (klawisz 3): podgląd jest dokładnie pod wskaźnikiem, a budynek staje tam, gdzie był podgląd. Usuń go prawym przyciskiem, wskazując jego podstawę.
20. Gdy kolonia przegra (napis „Colony lost”, czas w grze stoi, zob. 11), przytrzymaj E: kamera nadal się obraca.
21. Zbuduj grę dla Windows (**File > Build Profiles**, **Build**) i uruchom ją: podgląd, postawione budynki i bloki złóż mają te same kolory co w edytorze. Żadne pudełko nie jest różowe.

## Pytania, które mogą paść

**Dlaczego nie widać siatki, skoro gra jej używa?** Siatka to reguła, a nie obraz. Gracz ją wyczuwa, bo podgląd przesuwa się skokami co jedną komórkę. Z rysowania linii zrezygnowaliśmy świadomie: to decyzja projektowa.

**Jak sprawdzacie, że dwa budynki na siebie nie nachodzą?** Każda komórka pamięta, który budynek ją zajmuje. Nowy budynek jest dozwolony tylko wtedy, gdy żadna z jego komórek nie jest zajęta. Nigdy nie porównujemy budynków między sobą.

**Dlaczego wszystkie budynki stoją na tej samej wysokości, skoro teren jest nierówny?** Modele są zbudowane na płytach i palach, które wypełniają odstęp do gruntu. Dzięki jednej wysokości każdy model pasuje w każdym miejscu, a sąsiednie budynki są wyrównane.

**Skąd gra wie, na co wskazuje mysz, skoro pomija teren?** Prowadzi linię od kamery przez wskaźnik i oblicza, gdzie ta linia przecina płaską płaszczyznę na poziomie zabudowy. Dane terenu nie biorą w tym udziału.

**Do czego służy `GameBootstrap`?** To jedyne miejsce, w którym części gry są tworzone i łączone przy starcie sceny. Dzięki niemu żaden skrypt nie potrzebuje obiektu globalnego ani wyszukiwania po nazwie, żeby znaleźć inny skrypt.

**Co dzieje się na krawędzi mapy?** Obrys wystający poza ostatnią kolumnę lub wiersz dostaje odpowiedź „poza siatką” i budynku nie można postawić.

**Dlaczego budynek 2 × 2 jest przyciągany do narożnika, a 1 × 1 do środka komórki?** Środek obrysu parzystego leży na linii między komórkami, a środek nieparzystego w środku komórki. Zawsze wybieramy obrys, którego środek jest najbliżej wskaźnika.

**Dlaczego rozmiar komórki i obrysy nie są wpisane w kodzie?** To wartości balansu. W zasobie z danymi projektant może je zmienić w Inspectorze, a testy nadal działają na własnych, stałych liczbach.

**Co się dzieje, gdy brakuje surowców?** Rejestr prosi magazyn o cały koszt naraz. Magazyn pobiera wszystko albo nic, więc gdy brakuje choć jednego surowca, budynek nie staje i w magazynie nic się nie zmienia. Podgląd jest wtedy czerwony.

**Czy koszt może zostać pobrany dwa razy?** Nie. Koszt jest pobierany tylko w `TryPlace`, raz, i tylko gdy komórki są wolne. Sprawdzanie (`CheckPlacement`) w każdej klatce tylko pyta i niczego nie pobiera. Test sprawdza, że po nieudanej drugiej próbie z magazynu ubył jeden koszt, a nie dwa.

**Czy po usunięciu budynku odzyskuje się surowce?** Nie. Zespół tak zdecydował na prototyp; jeśli to się zmieni, procent zwrotu trafi do danych.

**Jak gra wie, który budynek usunąć?** Promień od kamery wskazuje komórkę na poziomie zabudowy, a ta komórka pamięta, który budynek ją zajmuje. Usuwany jest cały ten budynek, nawet jeśli wskazaliśmy tylko jedną z jego komórek.

**Co, jeśli zapis gry jest uszkodzony, np. dwa budynki stoją na tych samych komórkach?** `Restore` najpierw sprawdza cały zapis na osobnej, pustej siatce. Przy pierwszym problemie zgłasza błąd z numerem wpisu i niczego w grze nie zmienia. Nie ma więc wczytania „do połowy”.

**Dlaczego przy wczytaniu nie pobiera się kosztów?** Gracz zapłacił je przed zapisem, a magazyn ma własny zapisany stan (zob. 07). Pobranie drugi raz odjęłoby surowce podwójnie.

**Po co Cinemachine, skoro wcześniej wystarczał jeden skrypt?** Cinemachine daje gotowe, płynne prowadzenie kamery i jest oficjalnym pakietem Unity. Nasz skrypt robi teraz mniej: przesuwa punkt skupienia i zmienia odległość, a to, jak kamera do niego dochodzi, ustawia się w Inspectorze. Dzięki temu obracanie kamery (T09b) wymagało tylko zmiany kąta kamery wirtualnej; resztę, czyli ustawienie kamery za punktem skupienia w tej samej odległości, nadal robi Cinemachine.

**Czym różni się kamera wirtualna od prawdziwej?** Prawdziwa kamera (`Main Camera`) renderuje obraz. Kamera wirtualna (`Isometric Camera`) to tylko opis, gdzie kamera ma być i jak ma patrzeć. Mózg Cinemachine na prawdziwej kamerze co klatkę przenosi na nią ten opis.

**Dlaczego kliknięcie w pasek nie stawia budynku za nim?** Kontroler w każdej klatce najpierw pyta pasek, czy wskaźnik jest nad nim. Jeśli tak, chowa podgląd i nie robi nic więcej w tej klatce.

**Skąd gra wie, gdzie są złoża i przeszkody?** Z pliku `MapLayout.asset`, który przechowuje prostokąty komórek. Złoża układa w nim projektant w Inspectorze. Przeszkody wpisuje do niego narzędzie edytora, które mierzy teren (zob. 14). Przy starcie gra sprawdza ten układ (zob. 06) i buduje z niego grunt.

**Dlaczego wiertnica musi stać całym obrysem na złożu?** Tak zdecydował zespół: reguła jest prosta i widać ją od razu na ekranie. Gdy choć jedna komórka wystaje poza złoże, podgląd jest czerwony.

**Czy na złożu można postawić coś innego niż wiertnicę?** Tak. Złoże ma znaczenie tylko dla budynków, które go wymagają, więc gracz może zabudować złoże, jeśli tak wybierze.

**Czy przeszkody i złoża są w zapisie gry?** Nie muszą być. Pochodzą z pliku danych, który jest częścią gry, więc po wczytaniu są takie same. Gdy kiedyś będą losowane, trzeba będzie zapisać ziarno losowania albo ich położenie.

**Czy wzniesienia terenu też blokują budowanie?** Tak, odkąd siatka jest dopasowana do mapy. Komórka, w której grunt albo skała sięga ponad poziom zabudowy (3 m), jest przeszkodą. Gra nie sprawdza tego w trakcie działania: narzędzie edytora mierzy teren raz i wpisuje przeszkody do układu mapy (zob. 14). Reguły stawiania nadal nic nie wiedzą o wysokości; widzą tylko komórki z przeszkodami.

**Dlaczego 48 × 48 komórek i poziom zabudowy 3 m?** Zmierzyliśmy teren. Płaskie dno niecki ma około 480 m szerokości i jest wyśrodkowane na środku mapy, więc pokrywa je 48 komórek po 10 m. Jego grunt leży między -4,5 m a +4,2 m. Na wysokości 3 m grunt przebija podłogę tylko w mniej więcej 1 komórce na 100, a najgłębsza szczelina pod podłogą ma około 7,5 m i tyle muszą pokonać pale modeli. Obie liczby są w danych i mogą się zmienić, gdy poznamy długość pali.

**Po co budynkowi poziom, skoro nie można go ulepszać?** Fabryka na poziomie 2 robi dwa przedmioty naraz (zob. 10), więc liczba miejsc produkcji zależy od poziomu. Poziom jest już zapisywany i sprawdzany przy wczytaniu, żeby ulepszanie, które dojdzie w późniejszym zadaniu, nie musiało zmieniać zapisu gry. Na razie każdy budynek ma poziom 1.

**Skąd gra wie, że kliknięto fabrykę, a nie chce się postawić budynku?** Przed stawianiem kontroler sprawdza komórkę pod wskaźnikiem. Jeśli stoi na niej budynek z kolejką produkcji, otwiera jego panel i w tej klatce niczego nie stawia.

**Czy postawiony budynek można obrócić albo zapisać do pliku?** Zapisać tak: F5 zapisuje budynki razem z resztą kolonii, a F9 je wczytuje (zob. 12). Obrócić nie. Obracania budynków nie ma w żadnym zaplanowanym zadaniu. Klawisze Q i E przesuwają tylko kamerę.

**Czy po obrocie kamery budynek stanie w dobrym miejscu?** Tak, i nie trzeba było w tym celu niczego zmieniać. Gra nie przelicza położenia myszy według kąta kamery. Prowadzi promień z prawdziwej kamery, tam gdzie akurat jest, przez wskaźnik, i sprawdza, gdzie przecina poziom zabudowy. Ten sam promień działa przy każdym kącie.

**Dlaczego W przesuwa widok w górę ekranu, a nie zawsze na północ mapy?** Kierunek przesuwania jest obracany o obecny kąt kamery. Gdyby W zawsze prowadziło na północ, po obrocie o 180° wciśnięcie W przesuwałoby widok w dół ekranu, co myli gracza.

**Co się dzieje, gdy gracz trzyma Q dłużej niż jedno okrążenie?** Kamera kręci się dalej. Gdy kąt przekroczy 360°, oba kąty (obecny i docelowy) są cofane razem o pełne 360°. Różnica między nimi się nie zmienia, więc ruch na ekranie jest ten sam, a liczby nie rosną bez końca.

**Co się dzieje, gdy gracz w trakcie obrotu puści Q i od razu przytrzyma E?** Cel zaczyna się przesuwać w drugą stronę. Kamera, która jeszcze jedzie w lewo, łagodnie hamuje i zawraca, bo sprężyna pamięta jej prędkość, zamiast odwracać ją w jednej klatce.

**Dlaczego obrót rusza i staje łagodnie?** Tak zdecydował zespół po sprawdzeniu pierwszej wersji: obrót ze stałą prędkością wyglądał prawie jak skok. Klawisz przesuwa tylko kąt docelowy, a kamera podąża za nim przez `Mathf.SmoothDamp`, który działa jak sprężyna: na początku prędkość rośnie od zera, a gdy cel stanie, spada do zera. Tak samo zachowuje się tłumienie Cinemachine przy przesuwaniu kamery, więc oba ruchy wyglądają podobnie.

**Dlaczego kamery nie da się oddalić bardziej?** Mapa kończy się za górami. Kamera patrząca na sam środek mapy pokazałaby pustkę za jej krawędzią z odległości większej niż około 280 m. Zatrzymujemy ją wcześniej, na 240 m, żeby przy najdalszym oddaleniu zostało jeszcze 80 m na przesuwanie widoku. Granice wynikają z pomiaru na wysokościach terenu, a nie z oceny na oko.

**Dlaczego z daleka nie mogę przesunąć widoku na brzeg siatki?** Oddalona kamera widzi więcej terenu. Gdyby jednocześnie patrzyła na brzeg siatki, w kadr weszłaby pustka za górami. Dlatego zasięg przesuwania maleje z odległością: do 160 m obejmuje całą siatkę, a przy 240 m sięga 80 m od środka mapy. Żeby obejrzeć brzeg, wystarczy przybliżyć kamerę.

**Dlaczego zasięg przesuwania nie maleje do zera?** Tak było w pierwszej wersji: kamera oddalała się do 270 m i tam stała przypięta do środka mapy. W grze wyglądało to jak zepsute sterowanie, bo W, A, S, D nic nie robiły. Dlatego najdalsze oddalenie jest teraz mniejsze, a w zamian widok zawsze da się przesunąć.

**Dlaczego z najdalszego oddalenia nie widać całej siatki?** Przy kącie 50° cała siatka mieści się w kadrze dopiero z około 600 m, a stamtąd widać też pustkę za górami. Wybrano widok bez pustki: z 240 m widać naraz około 70% siatki.

**Skąd wiadomo, że kamera nigdy nie pokaże pustki?** Sprawdza to test `CameraViewTests`: ustawia kamerę w skrajnych dozwolonych położeniach, ze wszystkich stron, i prowadzi promienie przez kadr do terenu. Jeśli ktoś zmieni najdalsze oddalenie, rozmiar siatki albo teren tak, że któryś promień wyleci poza mapę, test przestanie przechodzić.

**Czy granice widoku działają na każdym ekranie?** Liczby dobrano dla ekranu 16:9. Węższe ekrany widzą mniej na boki, więc też są bezpieczne. Na szerszym ekranie (21:9) w rogach kadru mogą się pojawić wąskie skrawki pustki, przy widoku z brzegu dozwolonego obszaru już od około 170 m. Uzależnienie granic od kształtu ekranu jest możliwe później.

**Co trzeba zmienić, gdy mapa dostanie teren dookoła?** Trzy liczby na obiekcie `Isometric Camera` w scenie: najdalsze oddalenie, odległość pełnego zasięgu i zasięg przy najdalszym oddaleniu. Test `CameraViewTests` powie, czy nowe wartości nadal trzymają pustkę poza kadrem; wcześniej trzeba odświeżyć obraz wysokości terenu poleceniem grafika (zob. 13).

**Dlaczego kąta kamery nie ma w zapisie gry?** Zapis obejmuje stan kolonii, a kamera to tylko sposób patrzenia na nią. Zapisanie położenia i kąta kamery jest na liście możliwych dalszych zadań, jeśli zespół uzna, że jest potrzebne.

**Dlaczego w zbudowanej grze pudełka były różowe, a w edytorze nie?** Pudełko powstaje w trakcie gry funkcją Unity `GameObject.CreatePrimitive`, która daje mu domyślny materiał URP. URP podaje ten materiał tylko w edytorze. W zbudowanej grze go nie ma, więc pudełko dostawało stary materiał Unity, którego URP nie umie narysować. Różowy to kolor, którym Unity oznacza powierzchnię bez działającego shadera. Naprawa: pudełka używają naszego materiału `PlaceholderBox`, podpiętego w scenie. Unity dołącza do zbudowanej gry wszystko, do czego scena się odwołuje, więc materiał zawsze tam trafia. Test pilnuje, żeby to podpięcie nie zginęło.
