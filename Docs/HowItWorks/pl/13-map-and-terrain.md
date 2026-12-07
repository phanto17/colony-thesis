# 13 · Mapa i teren

**W jednym zdaniu:** świat gry to jeden model terenu Marsa, podzielony na 16 kafli, z trzema materiałami i własnym shaderem, który nakłada piasek, żwir i skałę według położenia w świecie, a nie według siatki UV.

**Stan:** teren jest w scenie głównej i widać go w grze. Siatka budowania jest do niego dopasowana: obejmuje płaskie dno niecki, poziom zabudowy leży nad prawie całym tamtejszym gruntem, a wysokie skały, kratery i wzniesienia są przeszkodami wyznaczonymi z modelu (zob. 05 i 14). Niebo, mgła i światło Marsa to osobne, późniejsze zadanie.

## Po co nam to

GDD (rozdział 3) opisuje świat gry jako kwadratowy fragment wrogiej planety, z kolonią pośrodku. Do tej pory zastępowała go płaska, szara płyta. Żeby ocenić, czy gra wygląda i czyta się dobrze, potrzebujemy prawdziwego terenu: niecki, w której stanie kolonia, gór dookoła, skał i kraterów.

Teren to też największe pliki w projekcie (model ma 30 MB, obrazy kolejne 30 MB). Musimy więc umieć wyjaśnić, skąd pochodzą, jak są przechowywane i dlaczego nie spowalniają pracy z repozytorium.

## Jak to działa

1. **Jeden model.** Całą mapę wymodelował w Blenderze grafik zespołu (Oliwier). Do projektu trafia jako jeden plik `MARS_MAP_TILES.fbx`. Jedna jednostka w Unity to jeden metr, oś Y wskazuje w górę, a środek mapy leży w punkcie (0, 0, 0).
2. **Rozmiary.** Mapa ma około 1227 × 1227 m, a jej wysokość zmienia się od około -6 m do 111 m. Część przeznaczona do gry to **niecka** pośrodku. Jej płaskie dno ma około 480 × 490 m (pomiar na modelu z 2026-12-07; pierwsza notatka grafika mówiła o 375 m) i leży wokół środka świata, więc siatki nie trzeba przesuwać. Dno nie jest idealnie płaskie: jego wysokość zmienia się od około -4,5 m do 4,2 m, a dziewięć dziesiątych leży między -2,2 m a 1,9 m. Dookoła niej są pasma górskie, które zamykają widok i wyznaczają granicę świata.
3. **Kafle.** Mapa jest pocięta na 16 **kafli** w układzie 4 × 4, każdy o boku około 307 m. Nazywają się od `TILE_r0_c0` do `TILE_r3_c3` (r to wiersz, c to kolumna; wiersze są liczone w stronę -Z, kolumny w stronę -X). Każdy kafel to pusty obiekt, pod którym leżą jego części: kawałek terenu (`TERRAIN_...`), głazy i wychodnie skalne (`BOULDERS_...`, `OUTCROPS_...`), formacje skalne oraz kratery z taflą lodu. Razem to 83 siatki i około 596 tysięcy trójkątów, z czego cztery środkowe kafle (niecka) są najdokładniejsze.
4. **Trzy materiały.** Materiał mówi Unity, jak narysować powierzchnię. Mapa ma trzy: `MARS_Terrain` (grunt), `MARS_Rock` (głazy, formacje, brzegi kraterów) i `MARS_Ice` (lód w kraterach). Dwa pierwsze korzystają z naszego shadera, trzeci ze zwykłego shadera Unity (URP Lit).
5. **Shader terenu.** Shader to mały program karty graficznej, który liczy kolor każdego punktu na ekranie. Nasz nazywa się „Beyond The Dome/Mars Triplanar” i robi trzy rzeczy:
   - **Nakłada obrazy według położenia w świecie.** Zwykle model ma siatkę UV, czyli przepis, który kawałek obrazu trafia na który trójkąt. Dla terenu o boku ponad kilometra taki przepis dawałby szwy i rozciągnięte obrazy. Nasz shader go nie używa: pyta, w którym miejscu świata (w metrach) leży punkt, i powtarza obraz co kilka metrów.
   - **Miesza trzy warstwy.** Na płaskim gruncie kładzie piasek, miejscami plamy żwiru, a na stromych zboczach skałę. To, czy miejsce jest strome, odczytuje z nachylenia powierzchni.
   - **Rzutuje skałę z trzech stron.** Na pionowej ścianie obraz nakładany z góry rozciągnąłby się w smugi. Shader nakłada więc skałę osobno wzdłuż każdej z trzech osi i miesza wyniki zależnie od tego, w którą stronę zwrócona jest ściana. To jest właśnie rzutowanie trójplanarne.
6. **Maski w wierzchołkach.** Kawałki terenu mają w wierzchołkach zapisane trzy liczby, przygotowane w Blenderze: zagłębienia, wysokość i duże plamy. Shader używa ich do przyciemnienia zagłębień i lekkiej zmiany odcienia, żeby grunt nie wyglądał wszędzie tak samo. Materiał skał ma tę opcję wyłączoną, bo skały takich liczb nie mają.
7. **Tekstury.** Obrazy pochodzą z biblioteki Poly Haven (licencja CC0, czyli domena publiczna). Są cztery zestawy: piasek, żwir, skała i śnieg. Z każdego używamy dwóch obrazów o boku 2048 pikseli: obrazu koloru i mapy normalnych, która mówi światłu, gdzie powierzchnia ma drobne wypukłości. Autorów i adresy zapisujemy w `Docs/ThirdParty.md`.
8. **Przypisanie materiałów.** Model przychodzi z Blendera z własnymi nazwami materiałów. Skrypt edytora `BeyondDomeMapSetup` (menu **Tools > Beyond the Dome > Setup Map Materials**) przechodzi po wszystkich częściach mapy w scenie i podmienia je według nazwy: „regolith” na `MARS_Terrain`, skały („ROCK”, „sandstone”, „basalt”) na `MARS_Rock`, a lód i pianę („ICE”, „foam”) na `MARS_Ice`. Pilnuje też ustawień importu obrazów (mapa normalnych, powtarzanie, filtrowanie). Wynik jest zapisany w scenie, więc skrypt uruchamia się tylko po przyjściu nowej wersji modelu. Działa wyłącznie w edytorze i nie trafia do gotowej gry.
9. **W scenie.** W `Main.unity` mapa to obiekt `MARS_MAP_TILES` w punkcie (0, 0, 0), bez obrotu i w skali 1. Zastąpił płaski zastępczy teren.
10. **Gra a teren.** Mapa nie ma kształtów kolizji i gra ich nie potrzebuje. Wskaźnik myszy jest rzutowany na niewidoczną, płaską płaszczyznę na poziomie zabudowy, a nie na teren (zob. 05). Gra w trakcie działania w ogóle nie czyta terenu. To, które komórki blokują skały, kratery i wzniesienia, zostało zmierzone na modelu wcześniej, w edytorze, i zapisane w układzie mapy (zob. 14).
11. **Duże pliki.** Model i obrazy są przechowywane przez Git LFS (zob. 01): w historii gita leży tylko krótkie odwołanie, a sam plik jest pobierany osobno. Każdy plik ma obok plik `.meta` z identyfikatorem. Materiały znajdują shader i obrazy właśnie po tych identyfikatorach, więc pliki `.meta` przyszły razem z paczką i nie wolno ich usuwać ani tworzyć od nowa.

### Najważniejsze pliki

| Plik | Zadanie |
| --- | --- |
| `MARS_MAP_TILES.fbx` | Model całej mapy: 16 kafli z terenem, skałami i kraterami. |
| `MarsTriplanar.shader` | Shader terenu i skał: obrazy według położenia w świecie, trzy warstwy, rzutowanie trójplanarne. |
| `MARS_Terrain.mat`, `MARS_Rock.mat`, `MARS_Ice.mat` | Trzy materiały mapy z ustawieniami shadera i przypisanymi obrazami. |
| `BeyondDomeMapSetup.cs` | Skrypt edytora, który przypisuje materiały częściom mapy w scenie. |

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| Teren Unity (Terrain) rzeźbiony w edytorze | Opisuje grunt jedną wysokością na punkt, więc nie odda nawisów ani pionowych ścian skalnych. Mapa powstała w Blenderze, w tym samym programie i w tej samej skali co modele budynków. |
| Jedna siatka na całą mapę | Unity pomija przy rysowaniu obiekty, których kamera nie widzi, ale tylko całe. Przy jednej siatce zawsze rysowałoby wszystkie 596 tysięcy trójkątów. Kafle poza kadrem są pomijane, a każdą siatkę da się opisać krótszymi, 16-bitowymi numerami wierzchołków. |
| Zwykłe nakładanie obrazów przez siatkę UV | Na terenie tej wielkości widać szwy między kaflami i rozciągnięte obrazy na zboczach. Położenie w świecie daje ciągły wzór na całej mapie. |
| Jeden duży obraz całej mapy | Żeby z bliska był ostry, musiałby mieć ogromną rozdzielczość. Małe obrazy powtarzane co kilka metrów są ostre wszędzie i zajmują mało pamięci. |
| Folder mapy w `Assets/_Project/Art/` | Tak układamy własne zasoby, ale paczka mapy przychodzi od grafika w całości, a jego skrypt zna ścieżkę folderu. Zostawiamy `Assets/underthedome_map/` bez zmian, żeby kolejne wersje dało się rozpakować w to samo miejsce (decyzja z 2026-12-07). |
| Skrypt grafika przepisany według naszych zasad kodu | Byłby nasz do utrzymania i rozjechałby się z kolejnymi wersjami paczki. Zostaje bez zmian jako narzędzie graficzne, które działa tylko w edytorze (decyzja z 2026-12-07). |
| Kafle oznaczone jako Static | Nie zapisujemy z góry obliczonego światła ani danych o zasłanianiu, więc dałoby to tylko łączenie siatek kosztem pamięci. Wrócimy do tego, jeśli pomiar płynności pokaże taką potrzebę. |
| Obrazy chropowatości (roughness) z zestawów Poly Haven | Żaden materiał ich nie używa, więc nie trafiły do projektu. |
| **Jeden model w 16 kaflach, shader liczony w przestrzeni świata, paczka w osobnym folderze (wybrane)** | Mapa wygląda spójnie bez szwów, rysowane jest tylko to, co widać, a nową wersję od grafika wystarczy rozpakować. |

## Gdzie to jest w projekcie

- `Assets/underthedome_map/Models/MARS_MAP_TILES.fbx`: model mapy.
- `Assets/underthedome_map/Materials/`: trzy materiały.
- `Assets/underthedome_map/Shaders/MarsTriplanar.shader`: shader terenu i skał.
- `Assets/underthedome_map/Textures/`: cztery zestawy obrazów (kolor i mapa normalnych).
- `Assets/underthedome_map/Editor/BeyondDomeMapSetup.cs`: skrypt edytora przypisujący materiały.
- `Assets/_Project/Scenes/Main.unity`: scena główna z obiektem `MARS_MAP_TILES`.
- `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: testy powiązań materiałów.
- `Docs/ThirdParty.md`: źródła, autorzy i licencje obrazów.
- `.gitattributes`: reguły, które kierują pliki `.fbx` i `.jpg` do Git LFS.

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), 6 dla tego dokumentu (778 w całym projekcie):

- `MapMaterial_ProjectArt_UsesItsShader` (3 przypadki): każdy z trzech materiałów istnieje i korzysta ze swojego shadera. Gdyby zgubił się plik `.meta` shadera, materiał przeszedłby na shader błędu, a mapa zrobiłaby się różowa.
- `MapMaterial_ProjectArt_HasAllItsTextures` (3 przypadki): materiały gruntu i skał mają po 6 różnych obrazów (piasek, żwir i skała, każde z kolorem i mapą normalnych), a materiał lodu 2. Test nie przejdzie, jeśli któryś obraz zniknie albo zmieni identyfikator.

Sprawdzenie ręczne:

1. Otwórz `Assets/_Project/Scenes/Main.unity` i wciśnij Play. Zamiast szarej płyty widać czerwony grunt Marsa, a w konsoli nie ma błędów ani ostrzeżeń.
2. Oddal kamerę i obróć ją klawiszami Q i E: dookoła niecki widać góry, a na ich zboczach skałę zamiast piasku.
3. Przybliż kamerę do gruntu: piasek jest ostry, miejscami widać plamy żwiru, a między kaflami nie ma szwów.
4. Postaw i usuń budynek: działa jak w dokumencie 05. Budynek stoi na poziomie zabudowy (3 m), więc jego podłoga jest nad gruntem. Odstęp pod nią jest miejscem na płyty i pale modeli budynków; zastępcze bryły jeszcze ich nie mają.
5. W terminalu wpisz `git lfs ls-files`: na liście jest model i osiem obrazów mapy.

## Pytania, które mogą paść

**Kto zrobił mapę i w czym?** Grafik zespołu, w Blenderze. Geometria, shader, materiały i skrypt edytora to praca własna zespołu. Z zewnątrz pochodzą tylko obrazy z Poly Haven na licencji CC0, zapisane w `Docs/ThirdParty.md`.

**Dlaczego mapa jest pocięta na kafle?** Unity nie rysuje obiektów, których kamera nie widzi. Przy 16 kaflach pomija te poza kadrem, a przy jednej siatce rysowałoby zawsze całą mapę.

**Co to jest shader trójplanarny?** Shader, który nakłada obraz z trzech kierunków (wzdłuż osi X, Y i Z) i miesza wyniki zależnie od tego, w którą stronę zwrócona jest powierzchnia. Dzięki temu skała na pionowej ścianie nie rozciąga się w smugi.

**Dlaczego teren nie ma siatki UV?** Bo przy mapie o boku ponad kilometra dawałaby szwy i rozciągnięcia. Shader bierze położenie punktu w świecie w metrach i według niego powtarza obraz.

**Skąd shader wie, gdzie położyć skałę, a gdzie piasek?** Z nachylenia powierzchni: płaskie miejsca dostają piasek i żwir, strome skałę. Granice nachylenia są suwakami w materiale.

**Czy budynki stoją na terenie?** Nie bezpośrednio. Wszystkie stoją na jednym poziomie zabudowy (3 m), który na dnie niecki prawie wszędzie leży nad gruntem, a mysz wskazuje miejsce na płaskiej płaszczyźnie na tej wysokości (zob. 05). Komórki, w których grunt albo skała sięga ponad ten poziom, oraz kratery z lodem są przeszkodami (zob. 14).

**Dlaczego mapa nie ma kolizji?** Gra ich nie używa: nic po terenie nie chodzi ani się z nim nie zderza, a wskazane miejsce liczymy z przecięcia promienia z płaszczyzną.

**Dlaczego folder mapy leży poza `Assets/_Project/`?** Paczka przychodzi od grafika w całości i jego skrypt zna jej ścieżkę. Zostawiona bez zmian pozwala rozpakować kolejną wersję w to samo miejsce.

**Co się stanie, jeśli ktoś usunie plik `.meta` obrazu?** Unity nada obrazowi nowy identyfikator, materiał straci do niego odwołanie i fragment mapy zmieni wygląd. Wykryje to test `MapMaterial_ProjectArt_HasAllItsTextures`.

**Ile pamięci zajmują obrazy mapy?** Osiem obrazów o boku 2048 pikseli. Według pomiaru grafika to około 30 do 35 MB pamięci karty graficznej.
