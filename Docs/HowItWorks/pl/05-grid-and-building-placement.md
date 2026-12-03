# 05 · Siatka i stawianie budynków

**W jednym zdaniu:** teren kolonii jest podzielony na niewidoczne kwadratowe komórki, każdy budynek zajmuje całkowitą liczbę komórek, a wszystkie budynki stoją na jednej stałej wysokości, zwanej poziomem zabudowy.

**Stan:** prototyp. Budynki są pokazywane jako zwykłe pudełka. Postawienie budynku pobiera jego koszt budowy z magazynu globalnego (zob. 07), a prawy przycisk myszy usuwa budynek. Budynek wybiera się klawiszem albo przyciskiem na pasku u dołu ekranu (zob. 08), a kamerą steruje pakiet Cinemachine. Stan postawionych budynków można już skopiować i odtworzyć; sam plik zapisu gry powstanie w zadaniu T08. Budynków nie można obracać.

## Po co nam to

Budynki nie mogą na siebie nachodzić (GDD §3), a każdy ma stały rozmiar. Sprawdzanie tego przy dowolnych pozycjach i kształtach modeli byłoby wolne i nieprzewidywalne. Siatka zamienia pytanie „czy te dwa budynki się zderzają?” na pytanie „czy któraś z tych komórek jest już zajęta?”, a to proste sprawdzenie w tabeli.

Teren nie jest płaski, ale nasze budynki są modelowane na betonowych płytach i palach. Żeby każdy model pasował w każdym miejscu, wszystkie budynki stoją dokładnie na tej samej wysokości. Płyta albo pale modelu sięgają w dół do nierównego gruntu.

Budowanie musi też kosztować: inaczej gracz nie musiałby planować, a cała gospodarka (wydobycie, produkcja, magazyn) nie miałaby celu. Dlatego stawianie budynku pobiera surowce z magazynu globalnego.

## Jak to działa

1. **Siatka.** Obszar gry ma 100 × 100 komórek, każda 10 m × 10 m (łącznie 1 km × 1 km). Siatka jest wyśrodkowana na środku mapy. Komórka (0, 0) to narożnik o najmniejszych wartościach X i Z; kolumny biegną wzdłuż osi X, wiersze wzdłuż osi Z. Siatka nigdy nie jest rysowana: gracz widzi tylko, jak podgląd budynku przeskakuje z komórki na komórkę.
2. **Obrys budynku.** Każdy typ budynku określa, ile komórek zajmuje, na przykład 2 kolumny × 2 wiersze. To jego obrys. Silos (w danych gry: Silo) ma 1 × 1, budynek mieszkalny (Residential Building) 2 × 2, fabryka (Factory) 3 × 2. To rozmiary tymczasowe.
3. **Przyciąganie do siatki.** Gdy gracz wskazuje miejsce na ziemi, szukamy obrysu, którego środek leży najbliżej wskaźnika. Budynek 1 × 1 jest wyśrodkowany w komórce pod wskaźnikiem. Budynek 2 × 2 jest wyśrodkowany w najbliższym narożniku, w którym stykają się cztery komórki. Każda oś jest przyciągana osobno, więc budynek 3 × 2 jest wzdłuż osi X wyśrodkowany w komórce, a wzdłuż osi Z na granicy komórek.
4. **Sprawdzanie.** Miejsce jest sprawdzane w trzech krokach: po pierwsze, czy wszystkie komórki obrysu mieszczą się w siatce; po drugie, czy każda z nich jest wolna; po trzecie, czy w magazynie jest cały koszt budowy. Odpowiedź to jedna z czterech wartości: dozwolone, poza siatką, zajęte, brak surowców. Komórki są sprawdzane przed kosztem, więc gdy miejsce jest zajęte, a surowców też brakuje, odpowiedź brzmi „zajęte”: gracz dowiaduje się najpierw, że w tym miejscu i tak nic nie stanie.
5. **Stawianie.** Jeśli odpowiedź brzmi „dozwolone”, koszt budowy zostaje pobrany z magazynu dokładnie raz, komórki zapamiętują, który budynek je zajął, budynek trafia na listę postawionych budynków, a zdarzenie ogłasza to, żeby scena mogła go pokazać. Pobranie działa na zasadzie „wszystko albo nic” (zob. 07): jeśli brakuje choć jednego surowca, nic nie zostaje pobrane i nic nie staje.
6. **Który budynek stoi w tej komórce.** Każda komórka pamięta nie tylko, że jest zajęta, ale też przez który budynek. Dzięki temu pytanie „co stoi w komórce (12, 30)?” to jedno odczytanie z tabeli, a nie przeszukiwanie listy wszystkich budynków.
7. **Usuwanie.** Usunięcie budynku zwalnia dokładnie jego komórki, usuwa go z listy i ogłasza to zdarzeniem, żeby scena zabrała jego pudełko. Magazyn niczego nie odzyskuje: nie ma zwrotu kosztów (decyzja z 2026-12-01).
8. **Stan do zapisu gry.** `CaptureState()` kopiuje listę budynków: dla każdego jego typ i komórkę, w której leży jego najniższy narożnik. Pozostałe komórki da się z tego wyliczyć, bo obrys wynika z typu. `Restore(stan)` robi odwrotnie. Najpierw sprawdza cały zapisany stan na osobnej, pustej siatce tej samej wielkości. Jeśli któryś wpis jest pusty, wystaje poza siatkę albo nachodzi na inny, nic się nie zmienia i zgłaszany jest błąd. Dopiero gdy wszystko się zgadza, usuwa obecne budynki i stawia zapisane. Kosztu nie pobiera ponownie, bo gracz zapłacił go przed zapisem. Zamiana stanu na plik to zadanie T08.
9. **Poziom zabudowy.** Pozycja na siatce to tylko dwie liczby (X i Z). Wysokość nie jest jej częścią: to jedna wartość dla całej mapy, przechowywana w ustawieniach siatki. Żadna reguła nie może nadać budynkowi innej wysokości.

Przykład: wskaźnik znajduje się 1 m na wschód i 1 m na północ od środka mapy. Dla silosu (1 × 1) wynikiem jest komórka (50, 50), której środek leży 5 m na wschód i 5 m na północ od środka mapy. Dla budynku mieszkalnego (2 × 2) wynikiem są komórki od (49, 49) do (50, 50), wyśrodkowane dokładnie na środku mapy.

Przykład z kosztem: na starcie magazyn ma 100 żelaza i 20 stali, a budynek mieszkalny kosztuje 20 żelaza i 5 stali (wartości tymczasowe, zob. 06 i 07). Po czterech budynkach mieszkalnych zostaje 20 żelaza i 0 stali. Piąty nie stanie: podgląd jest czerwony z powodu braku stali, a kliknięcie niczego nie pobiera. Silos (10 żelaza, bez stali) wciąż można postawić. Usunięcie budynku mieszkalnego nie oddaje żelaza ani stali.

### Najważniejsze klasy

| Klasa | Zadanie |
| --- | --- |
| `BuildGridSettings` (dane) | Rozmiar komórki, liczba kolumn i wierszy, wysokość poziomu zabudowy. |
| `BuildingDefinition` (dane) | Jeden typ budynku: identyfikator, nazwa, obrys w komórkach, koszt budowy i pozostałe dane budynku (zob. 06). Lista budynków do wyboru pochodzi z bazy danych gry (`GameDatabase`). |
| `GridCell` | Adres jednej komórki: kolumna i wiersz. |
| `GridArea` | Prostokąt komórek: obrys budynku w konkretnym miejscu. |
| `GroundPoint` | Pozycja na poziomie zabudowy w metrach (tylko X i Z). |
| `BuildGridGeometry` | Przelicza metry na komórki (przyciąganie do siatki, komórka pod punktem) i komórki z powrotem na metry. |
| `BuildGrid` | Pamięta, który budynek zajmuje każdą komórkę; odpowiada: dozwolone / poza siatką / zajęte; zajmuje i zwalnia komórki budynku. |
| `PlacementResult` | Odpowiedź na pytanie „czy budynek może tu stanąć?”: dozwolone, poza siatką, zajęte, brak surowców. |
| `BuildingRegistry` | Lista postawionych budynków; jedyny sposób dodania i usunięcia budynku; przy stawianiu pobiera koszt z magazynu (`GlobalStorage`); dodaje do magazynu premię do pojemności budynku, gdy budynek staje, i zdejmuje ją, gdy znika (silos, zob. 07); wywołuje `OnBuildingPlaced` i `OnBuildingRemoved`; kopiuje i odtwarza stan. |
| `PlacedBuilding` | Jeden budynek na siatce: jego typ i jego komórki. |
| `BuildingRegistryState`, `PlacedBuildingState` | Stan do zapisu gry: lista budynków, każdy jako typ i komórka narożnika. |

Wszystkie te klasy, poza dwiema klasami danych, to zwykły C# bez żadnego związku ze sceną, więc można je testować bez wciskania Play (zob. 02).

### W scenie: wskazywanie, podgląd i kamera

1. **Na co wskazuje mysz.** Prowadzimy wyobrażoną linię prostą (promień) od kamery przez wskaźnik myszy. Nie pytamy, gdzie ta linia trafia w teren. Pytamy, gdzie przecina płaską, poziomą, niewidoczną płaszczyznę na wysokości poziomu zabudowy. To cała „blokada wysokości”: wzniesienia i zagłębienia terenu nie mogą zmienić wyniku, a teren nie potrzebuje kształtu kolizji na potrzeby budowania.
2. **Podgląd.** Punkt przecięcia jest przyciągany do komórek (krok 3 powyżej) i w tym miejscu pojawia się pudełko podglądu, stojące na poziomie zabudowy. Jest zielone, gdy reguły odpowiadają „dozwolone”, a czerwone w pozostałych przypadkach (poza siatką, zajęte albo brak surowców).
3. **Stawianie.** Kliknięcie lewym przyciskiem myszy prosi reguły o postawienie wybranego budynku. Jeśli się zgodzą, koszt znika z magazynu, a w tym miejscu pojawia się szare pudełko. Budynek wybiera się na dwa sposoby, które zawsze się zgadzają: klawiszami od 1 do 3 (silos, budynek mieszkalny, fabryka) albo kliknięciem przycisku na pasku u dołu ekranu. Przycisk wybranego budynku ma zieloną ramkę. Kliknięcie w pasek nigdy nie stawia ani nie usuwa budynku stojącego za nim: gdy wskaźnik jest nad paskiem, podgląd znika (szczegóły paska w 08).
4. **Usuwanie.** Kliknięcie prawym przyciskiem myszy szuka komórki pod wskaźnikiem (tym samym promieniem do poziomu zabudowy) i usuwa budynek, który ją zajmuje. Jego pudełko znika. Kliknięcie w pustą komórkę nic nie robi. Uwaga: liczy się komórka na poziomie zabudowy, więc trzeba wskazać podstawę pudełka, a nie jego dach, bo dach wysokiego pudełka zasłania komórki leżące za nim.
5. **Kamera.** Kamera patrzy pod stałym kątem w dół (50° od poziomu, obrócona o 45°), na niewidoczny punkt skupienia (obiekt `Camera Focus`) leżący na poziomie zabudowy. Klawisze W, A, S, D albo strzałki przesuwają ten punkt, a kółko myszy zmienia odległość kamery od niego (od 60 do 600 m, na starcie 220 m). Punkt nie może wyjść poza siatkę. Samą kamerę ustawia pakiet Cinemachine: nasza kamera wirtualna (obiekt `Isometric Camera`) podąża za punktem skupienia w zadanej odległości, z lekkim wygładzeniem (tłumieniem) ruchu, a mózg Cinemachine (`CinemachineBrain`) na prawdziwej kamerze (`Main Camera`) co klatkę kopiuje jej położenie. Nasz skrypt mówi tylko, gdzie jest punkt i jak daleko ma być kamera; płynne dojście do tego miejsca robi Cinemachine.
6. **Kto co łączy.** Jeden obiekt w scenie, `GameBootstrap`, przy starcie sceny tworzy magazyn, siatkę, reguły i sterowanie. Magazyn przekazuje regułom stawiania, listę budynków paskowi wyboru, a wszystko razem kamerze, kontrolerowi stawiania budynków i widokowi. Kontroler nasłuchuje kliknięć paska. Żaden skrypt nie szuka innego skryptu.

| Klasa (w `Colony.Game`, chyba że zaznaczono inaczej) | Zadanie |
| --- | --- |
| `GameBootstrap` | Tworzy wszystko przy starcie sceny i łączy części ze sobą. |
| `PrototypeControls` | Klawisze i przyciski myszy używane w prototypie, odczytywane przez Input System z Unity. |
| `BuildSite` | Poziom zabudowy w scenie: wskaźnik na ekranie → obrys albo jedna komórka oraz komórki → pozycja w świecie. |
| `BuildingPlacementController` | Pamięta wybrany budynek (z klawisza albo z paska). W każdej klatce: pomija świat, gdy wskaźnik jest nad paskiem, usuwa budynek po kliknięciu prawym przyciskiem, znajduje komórki pod wskaźnikiem, pokazuje podgląd, stawia budynek po kliknięciu lewym. |
| `BuildingPlaceholder` | Pudełko zastępujące model budynku: o rozmiarze obrysu i wysokości 8 m. |
| `PlacedBuildingsView` | Nasłuchuje `OnBuildingPlaced` i `OnBuildingRemoved`: tworzy pudełko dla każdego postawionego budynku i niszczy pudełko usuniętego. |
| `IsometricCameraRig` | Ustawia kąt kamery wirtualnej Cinemachine, przesuwa punkt skupienia i zmienia odległość kamery (przybliżanie). |
| `BuildingPickerView` (w `Colony.UI`) | Pasek przycisków wyboru budynku: zgłasza kliknięcia, podświetla wybrany budynek, odpowiada, czy wskaźnik jest nad paskiem (zob. 08). |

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
| **Pakiet kamery Cinemachine (wybrane, decyzja z 2026-12-01)** | To oficjalny pakiet Unity: wygładzanie ruchu, odległość od celu i ustawienia obiektywu ma gotowe i sprawdzone. Nasz skrypt tylko przesuwa punkt skupienia i zmienia odległość. Koszt: nowy pakiet w projekcie (zapisany w `Docs/ThirdParty.md`) i jedno nowe odwołanie w `Colony.Game`. |

Dlaczego rozmiar komórki i poziom zabudowy są w zasobie z danymi, a nie w kodzie: to wartości projektowe, które zespół może zmienić (liczby w GDD nie są ostateczne). Ich zmiana to edycja w Inspectorze, a nie zmiana kodu.

## Gdzie to jest w projekcie

- `Assets/_Project/Scripts/Building/`: `GridCell`, `GridArea`, `GroundPoint`, `PlacementResult`, `BuildGrid`, `BuildGridGeometry`, `PlacedBuilding`, `BuildingRegistry`, `BuildingRegistryState`, `PlacedBuildingState`.
- `Assets/_Project/Scripts/Data/`: `BuildGridSettings`, `BuildingDefinition`.
- `Assets/_Project/Data/BuildGridSettings.asset`: wartości siatki.
- `Assets/_Project/Data/Buildings/`: jeden zasób na każdy typ budynku.
- `Assets/_Project/Tests/EditMode/Building/`: testy.
- `Assets/_Project/Scripts/Game/`: `GameBootstrap`, `PrototypeControls`, `BuildSite`, `BuildingPlacementController`, `BuildingPlaceholder`, `PlacedBuildingsView`, `IsometricCameraRig`.
- `Assets/_Project/Scripts/UI/BuildingPickerView.cs` oraz `Assets/_Project/UI/`: pasek wyboru budynku (zob. 08).
- `Assets/_Project/Scenes/Main.unity`: scena główna (zob. 04) (kamera `Main Camera` z `CinemachineBrain`, kamera wirtualna `Isometric Camera`, punkt `Camera Focus`, światło, płaski zastępczy teren o boku 1 km, obiekty `Game Bootstrap`, `Building Placement`, `Placed Buildings`, `Game UI`).

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), łącznie 103:

- `BuildGridGeometryTests`: przyciąganie dla obrysów nieparzystych i parzystych, wskaźnik dokładnie na granicy komórek, wskaźnik poza siatką oraz to, że przyciągnięty środek nigdy nie leży dalej niż pół komórki od wskaźnika; komórka pod punktem, także na granicy komórek i poza siatką.
- `BuildGridTests`: obrys dotykający krawędzi siatki jest dozwolony, a wysunięty o jedną komórkę dalej jest odrzucany; nachodzenie na jedną zajętą komórkę jest odrzucane; stanie tuż obok budynku jest dozwolone; zwolnienie budynku zwalnia dokładnie jego komórki, a próba zwolnienia budynku, który tam nie stoi, jest błędem; wyszukanie budynku w komórce zajętej, wolnej i poza siatką.
- `BuildingRegistryTests`: postawienie dodaje budynek, wywołuje zdarzenie jeden raz i pobiera koszt dokładnie raz; przy koszcie równym zawartości magazynu budynek staje, a magazyn jest pusty; gdy brakuje jednej sztuki, budynek nie staje i nic się nie zmienia; drugi budynek na tych samych komórkach jest odrzucany i nie pobiera kosztu; miejsce zajęte i zarazem za drogie daje odpowiedź „zajęte”; budynek da się znaleźć po każdej jego komórce; usunięcie zwalnia komórki, wywołuje zdarzenie jeden raz i niczego nie oddaje; usunięcie tego samego budynku drugi raz albo budynku z innego rejestru jest błędem; skopiowany stan odtworzony w nowym rejestrze daje te same budynki bez pobierania kosztu; stan z nachodzącymi budynkami, z budynkiem poza siatką albo z pustym wpisem jest odrzucany i niczego nie zmienia; postawienie, usunięcie i wczytanie silosu zmienia pojemność magazynu o jego premię (szczegóły w 07).
- `GridAreaTests`: obrys o rozmiarze zerowym lub ujemnym jest odrzucany.

Część działająca w scenie (wskaźnik, podgląd, usuwanie, pasek, kamera) nie ma testów automatycznych; sprawdza się ją ręcznie:

1. Otwórz `Assets/_Project/Scenes/Main.unity` i wciśnij Play.
2. Przesuwaj mysz nad terenem: zielone pudełko podąża za nią, skacząc co jedną komórkę.
3. Kliknij lewym przyciskiem: zostaje szare pudełko. Wskaż je ponownie: podgląd robi się czerwony, a kliknięcie nic nie daje.
4. Wciśnij 2 i postaw cztery budynki mieszkalne. Piąty podgląd jest czerwony nawet na wolnym terenie, bo zabrakło stali (20 stali na starcie, 5 na budynek), a kliknięcie nic nie stawia. Wciśnij 1: silos wciąż można postawić.
5. Wskaż podstawę szarego pudełka i kliknij prawym przyciskiem: pudełko znika, a w tym miejscu można znowu postawić budynek. Stali nie przybywa (nie ma zwrotu), więc piąty budynek mieszkalny nadal jest czerwony. Prawy klik w pusty teren nic nie robi.
6. Wciśnij 3: podgląd zmienia się na 3 × 2 komórki, a zieloną ramkę dostaje przycisk „3. Factory” na pasku.
7. Kliknij przycisk „1. Silo” na pasku: podgląd zmienia się na 1 × 1, ramka przechodzi na ten przycisk, a za paskiem nic nie staje. Przesuń wskaźnik nad pasek: podgląd znika.
8. Przesuwaj kamerę klawiszami W, A, S, D i przybliżaj kółkiem myszy: kamera dochodzi do nowego miejsca płynnie, a nie skokiem. Przybliżanie zatrzymuje się na granicach (60 i 600 m). Przesuń podgląd poza krawędź terenu: robi się czerwony.
9. Zaznacz dowolne postawione pudełko w oknie Hierarchy: jego pozycja Y zawsze wynosi 4 (poziom zabudowy 0 plus połowa 8-metrowej wysokości pudełka), gdziekolwiek stoi.
10. Zatrzymaj grę, zmień `Build Level Height Metres` w `BuildGridSettings.asset` na 5 i wciśnij Play: każde pudełko stoi teraz 5 m wyżej. Przywróć wartość 0.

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

**Po co Cinemachine, skoro wcześniej wystarczał jeden skrypt?** Cinemachine daje gotowe, płynne prowadzenie kamery i jest oficjalnym pakietem Unity. Nasz skrypt robi teraz mniej: przesuwa punkt skupienia i zmienia odległość, a to, jak kamera do niego dochodzi, ustawia się w Inspectorze. To też przygotowuje obracanie kamery w T09b.

**Czym różni się kamera wirtualna od prawdziwej?** Prawdziwa kamera (`Main Camera`) renderuje obraz. Kamera wirtualna (`Isometric Camera`) to tylko opis, gdzie kamera ma być i jak ma patrzeć. Mózg Cinemachine na prawdziwej kamerze co klatkę przenosi na nią ten opis.

**Dlaczego kliknięcie w pasek nie stawia budynku za nim?** Kontroler w każdej klatce najpierw pyta pasek, czy wskaźnik jest nad nim. Jeśli tak, chowa podgląd i nie robi nic więcej w tej klatce.

**Czy postawiony budynek można obrócić albo zapisać do pliku?** Jeszcze nie. Stan budynków da się skopiować i odtworzyć, ale zapis do pliku to zadanie T08. Obracania budynków nie ma w żadnym zaplanowanym zadaniu (T09b obraca tylko kamerę).
