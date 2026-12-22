# 13 · Mapa i teren

**W jednym zdaniu:** świat gry to jeden model terenu Marsa, podzielony na 16 kafli, z trzema materiałami i własnym shaderem, który nakłada piasek, żwir i skałę według położenia w świecie, a nie według siatki UV; nad terenem jest atmosfera Marsa: zapylone niebo, niskie słońce, mgła i korekcja barw.

**Stan:** teren jest w scenie głównej i widać go w grze. Siatka budowania jest do niego dopasowana: obejmuje płaskie dno niecki, poziom zabudowy leży nad prawie całym tamtejszym gruntem, a wysokie skały, kratery i wzniesienia są przeszkodami wyznaczonymi z modelu (zob. 05 i 14). Atmosfera Marsa (niebo, słońce, mgła, efekty końcowe) jest w scenie; jej liczby dla naszej kamery to wartości startowe z 2026-12-08, do oceny z grafikiem. Przyziemna mgła jest wyłączona.

## Po co nam to

GDD (rozdział 3) opisuje świat gry jako kwadratowy fragment wrogiej planety, z kolonią pośrodku. Do tej pory zastępowała go płaska, szara płyta. Żeby ocenić, czy gra wygląda i czyta się dobrze, potrzebujemy prawdziwego terenu: niecki, w której stanie kolonia, gór dookoła, skał i kraterów.

Teren to też największe pliki w projekcie (model ma 30 MB, obrazy kolejne 30 MB). Musimy więc umieć wyjaśnić, skąd pochodzą, jak są przechowywane i dlaczego nie spowalniają pracy z repozytorium.

Sam teren pod domyślnym, niebieskim niebem Unity i w białym świetle nie wygląda jak Mars. Atmosfera nadaje scenie kolor i głębię: góry nikną w pyle, a niskie słońce daje długie cienie, po których łatwiej ocenić wysokość budynków i skał.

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

### Atmosfera

Atmosferę przygotował grafik razem z mapą. Ustawia ją jedno polecenie edytora, a pięć ustawień zmieniliśmy potem pod naszą kamerę.

12. **Niebo.** Tło sceny rysuje nasz shader „Beyond The Dome/Mars Dusty Sky” (materiał `MARS_Sky`). Maluje przejście od koloru pyłu przy horyzoncie do ciemniejszego w zenicie i dodaje tarczę słońca z poświatą w miejscu, z którego świeci światło kierunkowe sceny. Horyzont ma ten sam kolor co mgła, więc góry płynnie w niego przechodzą.
13. **Słońce.** To jedyne światło w scenie (`Directional Light`). Stoi 28° nad horyzontem, ma ciepły kolor, jasność 1,1 i miękkie cienie. Niskie słońce daje długie cienie.
14. **Światło otoczenia.** Miejsca w cieniu nie są czarne, bo dostają słabe światło w trzech kolorach: nieba, horyzontu i gruntu (tryb Trilight w **Window > Rendering > Lighting > Environment**).
15. **Mgła odległościowa.** Im dalej od kamery leży punkt, tym bardziej jego kolor miesza się z kolorem pyłu. U nas mgła zaczyna się 500 m od kamery, a pełna jest przy 1800 m (mgła liniowa URP, ustawiana w tym samym oknie). Przy startowym ustawieniu kamery cały kadr leży bliżej niż 500 m, więc teren budowy jest czysty, a góry w tle bledną.
16. **Profil efektów.** Obiekt `MARS_Atmosphere` w scenie to globalny Volume, czyli pojemnik na efekty działające w całej scenie. Wskazuje plik `MARS_Atmosphere_Profile.asset`, w którym jest sześć efektów:
    - **mgła wolumetryczna** (z pakietu URP Volumetric Fog): pył w powietrzu, w którym widać smugi światła słonecznego. Sięga od wysokości 0 do 120 m i jest liczona do 512 m od kamery, w 32 krokach na piksel;
    - **mapowanie tonów** (Tonemapping, tryb ACES): zamienia bardzo jasne i bardzo ciemne wartości na zakres, który pokaże ekran, z filmowym kontrastem;
    - **korekcja barw** (Color Adjustments i White Balance): obraz jest jaśniejszy (Post Exposure 0,5), ma więcej kontrastu, mniej nasycenia i cieplejszy odcień;
    - **poświata** (Bloom): bardzo jasne miejsca delikatnie świecą;
    - **winieta** (Vignette): rogi obrazu są lekko przyciemnione.
17. **Efekty końcowe na kamerze.** Te efekty są nakładane na gotowy obraz klatki. Działają tylko wtedy, gdy kamera ma włączone Post Processing, więc `Main Camera` dostała składnik z ustawieniami URP, w którym jest ono włączone. Kamera rysuje teraz do 2000 m (wcześniej 3000 m), co nadal obejmuje całą mapę z najdalszego oddalenia.
18. **Cienie.** URP rysuje cienie tylko do pewnej odległości od kamery (zasięg cieni) i dzieli ten zasięg na cztery pasy o różnej dokładności (kaskady cieni). Zasięg wynosił 50 m, a nasza kamera nigdy nie jest bliżej punktu skupienia niż 60 m, więc w grze nie było widać żadnego cienia. Teraz wynosi 500 m, co obejmuje cały kadr przy startowym ustawieniu kamery. To ustawienie leży w pliku `PC_RPAsset.asset`.
19. **Dodatkowe kroki renderera.** Renderer to plik (`PC_Renderer.asset`) z listą kroków, w których URP rysuje klatkę. Atmosfera dopisała do niego dwa kroki (renderer feature): `VolumetricFog`, który rysuje mgłę wolumetryczną, i `MarsGroundFog`, który jest wyłączony.
20. **Przyziemna mgła (wyłączona).** Grafik przygotował też cienką warstwę gęstej mgły tuż nad gruntem. Trzyma się ona kształtu terenu dzięki zapisanej mapie wysokości (`MARS_TerrainHeight.asset`). Warstwa ma 0,8 m grubości i jest liczona w 32 krokach na odcinku do 280 m. Dla postaci stojącej na ziemi to wystarcza. Nasza kamera patrzy z około 170 m, więc jeden krok ma kilka metrów i prawie zawsze omija warstwę, a efekt urywa się linią 280 m od kamery. Pliki są w projekcie, bo polecenie ustawiające ich wymaga, ale krok renderera jest wyłączony, żeby nie kosztował czasu rysowania. Czy przerobić go pod widok z góry, to pytanie do grafika.
21. **Polecenie ustawiające.** Wszystko powyżej ustawia skrypt edytora `BeyondDomeAtmosphere` (menu **Tools > Beyond the Dome > Setup Mars Atmosphere**). Zmienia plik URP i renderer, światło, niebo i mgłę, tworzy `MARS_Atmosphere` z profilem i włącza efekty końcowe na kamerze. Jego liczby są dobrane dla widoku z ziemi, więc po jednym uruchomieniu zmieniliśmy pięć ustawień (tabela niżej). **Ponowne uruchomienie polecenia przywraca liczby grafika**, bo skrypt tworzy profil od nowa i nadpisuje ustawienia sceny. Po takim uruchomieniu trzeba je ustawić jeszcze raz według tabeli.

| Ustawienie | Wartość ze skryptu | Nasza wartość | Dlaczego |
| --- | --- | --- | --- |
| Zasięg cieni (`PC_RPAsset`) | 250 m | 500 m | Przy starcie górna krawędź kadru widzi grunt 493 m od kamery. |
| Mgła odległościowa, początek i koniec | 60 i 280 m | 500 i 1800 m | Kamera jest na starcie 220 m od punktu skupienia; przy liczbach ze skryptu środek kadru byłby w 73% zasłonięty mgłą. |
| Zasięg mgły wolumetrycznej (profil) | 280 m | 512 m | Największa wartość, na jaką pozwala pakiet. Przy najdalszym oddaleniu kamery (240 m, zob. 05) smugi światła sięgają za środek kadru, ale nie do jego górnej krawędzi, która widzi grunt około 550 m od kamery. |
| Krok `MarsGroundFog` (`PC_Renderer`) | włączony | wyłączony | Warstwa 0,8 m nie jest widoczna z góry (krok 20). |
| Jasność obrazu, Post Exposure (profil) | -0,1 | 0,5 | U grafika obraz rozjaśniała mgła blisko kamery. Nasza zaczyna się 500 m dalej, więc bez tej zmiany widok startowy był ciemny. |

To są wartości startowe. Cztery pierwsze wynikają z ustawienia kamery (nachylenie 50°, 220 m od punktu skupienia na starcie; zob. 05), a jasność została dobrana na oko. Liczby dobrano, gdy kamera oddalała się do 600 m. Od 2026-12-08 oddala się najwyżej na 240 m, żeby nie pokazywać pustki za górami (zob. 05), więc mgłę i zasięg cieni można jeszcze zacieśnić. Ostateczny wygląd ocenia zespół razem z grafikiem.

### Najważniejsze pliki

| Plik | Zadanie |
| --- | --- |
| `MARS_MAP_TILES.fbx` | Model całej mapy: 16 kafli z terenem, skałami i kraterami. |
| `MarsTriplanar.shader` | Shader terenu i skał: obrazy według położenia w świecie, trzy warstwy, rzutowanie trójplanarne. |
| `MARS_Terrain.mat`, `MARS_Rock.mat`, `MARS_Ice.mat` | Trzy materiały mapy z ustawieniami shadera i przypisanymi obrazami. |
| `BeyondDomeMapSetup.cs` | Skrypt edytora, który przypisuje materiały częściom mapy w scenie. |
| `MarsDustySky.shader`, `MARS_Sky.mat` | Shader i materiał nieba: kolor pyłu od horyzontu do zenitu i tarcza słońca. |
| `MARS_Atmosphere_Profile.asset` | Profil efektów: mgła wolumetryczna, mapowanie tonów, korekcja barw, poświata, winieta. |
| `BeyondDomeAtmosphere.cs` | Skrypt edytora, który ustawia atmosferę w scenie i w ustawieniach rysowania. |
| `PC_RPAsset.asset`, `PC_Renderer.asset` | Ustawienia rysowania na PC: zasięg cieni i lista kroków renderera. |
| `MarsGroundFog.shader`, `MARS_GroundFog.mat`, `MARS_TerrainHeight.asset` | Przyziemna mgła (wyłączona) i mapa wysokości terenu, z której korzysta. |
| `Packages/com.cqf.urpvolumetricfog/` | Pakiet osadzony z mgłą wolumetryczną (autor: Cristian Qiu, licencja MIT). |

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
| Własna mgła wolumetryczna zamiast pakietu | Liczenie światła w mgle to osobny, trudny shader. Gotowy pakiet na licencji MIT robi to od razu, a grafik już go użył i sprawdził. |
| Pakiet mgły pobierany z adresu git w `manifest.json` | Każdy komputer otwierający projekt musiałby mieć zainstalowanego Gita. Pakiet osadzony leży w repozytorium dokładnie w tej wersji, której użył grafik (decyzja z 2026-12-08). |
| Zmiana liczb w skrypcie grafika | Skrypt rozjechałby się z jego kolejną wersją, tak samo jak skrypt materiałów. Liczby zmieniamy w plikach ustawień i zapisujemy w tym dokumencie (decyzja z 2026-12-08). |
| Kopia pliku URP tylko dla atmosfery | Dwa dodatkowe pliki i zmiana ustawień jakości bez korzyści: gra ma jeden zestaw ustawień rysowania na PC. |
| Zasięg cieni większy niż 500 m | Mapa cieni ma stałą rozdzielczość, którą dzieli się na cały zasięg. Im większy zasięg, tym mniej dokładne cienie blisko kamery. |
| Przyziemna mgła włączona, z grubszą warstwą | Wymagałaby więcej kroków na piksel, czyli kosztowałaby czas rysowania, i nadal mogłaby dawać pasy. Czeka na decyzję grafika (2026-12-08). |
| **Jeden model w 16 kaflach, shader liczony w przestrzeni świata, paczka w osobnym folderze (wybrane)** | Mapa wygląda spójnie bez szwów, rysowane jest tylko to, co widać, a nową wersję od grafika wystarczy rozpakować. |

## Gdzie to jest w projekcie

- `Assets/underthedome_map/Models/MARS_MAP_TILES.fbx`: model mapy.
- `Assets/underthedome_map/Materials/`: trzy materiały.
- `Assets/underthedome_map/Shaders/MarsTriplanar.shader`: shader terenu i skał.
- `Assets/underthedome_map/Textures/`: cztery zestawy obrazów (kolor i mapa normalnych).
- `Assets/underthedome_map/Editor/BeyondDomeMapSetup.cs`: skrypt edytora przypisujący materiały.
- `Assets/underthedome_map/Shaders/MarsDustySky.shader` i `MarsGroundFog.shader`: shadery nieba i przyziemnej mgły.
- `Assets/underthedome_map/Settings/`: materiał nieba, profil efektów, materiał przyziemnej mgły i mapa wysokości terenu.
- `Assets/underthedome_map/Editor/BeyondDomeAtmosphere.cs`: skrypt edytora ustawiający atmosferę.
- `Packages/com.cqf.urpvolumetricfog/`: pakiet mgły wolumetrycznej razem z plikiem licencji.
- `Assets/Settings/PC_RPAsset.asset` i `PC_Renderer.asset`: zasięg cieni i kroki renderera.
- `Assets/_Project/Scenes/Main.unity`: scena główna z obiektami `MARS_MAP_TILES` i `MARS_Atmosphere`, światłem i ustawieniami nieba oraz mgły.
- `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: testy powiązań materiałów, renderera, profilu i sceny.
- `Docs/ThirdParty.md`: źródła, autorzy i licencje obrazów oraz pakietu mgły.
- `.gitattributes`: reguły, które kierują pliki `.fbx` i `.jpg` do Git LFS.

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), 12 dla tego dokumentu (1005 w całym projekcie):

- `MapMaterial_ProjectArt_UsesItsShader` (5 przypadków): trzy materiały mapy, materiał nieba i materiał przyziemnej mgły istnieją i każdy korzysta ze swojego shadera. Gdyby zgubił się plik `.meta` shadera, materiał przeszedłby na shader błędu, a mapa zrobiłaby się różowa.
- `MapMaterial_ProjectArt_HasAllItsTextures` (4 przypadki): materiały gruntu i skał mają po 6 różnych obrazów (piasek, żwir i skała, każde z kolorem i mapą normalnych), materiał lodu 2, a materiał przyziemnej mgły 1 (mapę wysokości terenu). Test nie przejdzie, jeśli któryś obraz zniknie albo zmieni identyfikator.
- `PcRenderer_ProjectSettings_HasNoMissingRendererFeature`: na liście kroków renderera nie ma pustego wpisu. Taki wpis zostaje, gdy zniknie skrypt kroku, na przykład po usunięciu pakietu mgły, a efekt po cichu przestaje być rysowany.
- `AtmosphereProfile_ProjectArt_HasNoMissingEffect`: profil efektów istnieje i każdy efekt w nim da się wczytać.
- `MainScene_ProjectScene_HasNoMissingScripts`: żaden obiekt w zapisanej scenie głównej nie ma składnika, którego skrypt zniknął.

Sprawdzenie ręczne:

1. Otwórz `Assets/_Project/Scenes/Main.unity` i wciśnij Play. Zamiast szarej płyty widać czerwony grunt Marsa, a w konsoli nie ma błędów ani ostrzeżeń.
2. Oddal kamerę i obróć ją klawiszami Q i E: dookoła niecki widać góry, a na ich zboczach skałę zamiast piasku.
3. Przybliż kamerę do gruntu: piasek jest ostry, miejscami widać plamy żwiru, a między kaflami nie ma szwów.
4. Postaw i usuń budynek: działa jak w dokumencie 05. Budynek stoi na poziomie zabudowy (3 m), więc jego podłoga jest nad gruntem. Odstęp pod nią jest miejscem na płyty i pale modeli budynków; zastępcze bryły jeszcze ich nie mają.
5. W terminalu wpisz `git lfs ls-files`: na liście jest model i osiem obrazów mapy.
6. W trybie Play niebo jest rdzawe, bez śladu niebieskiego, a słońce stoi nisko.
7. Skały i postawione budynki rzucają długie cienie.
8. Oddal kamerę do końca: góry bledną w pyle, a teren budowy pozostaje czytelny.
9. Zaznacz obiekt `MARS_Atmosphere` i wyłącz go w Inspectorze: obraz traci korekcję barw i smugi światła. Włącz go z powrotem i nie zapisuj sceny.
10. W oknie Game włącz **Stats** i odczytaj liczbę klatek na sekundę. Jeśli jest za niska, pierwszym ruchem jest zmniejszenie liczby kroków mgły wolumetrycznej w profilu (Max Steps).

## Pytania, które mogą paść

**Kto zrobił mapę i w czym?** Grafik zespołu, w Blenderze. Geometria, shader, materiały i skrypt edytora to praca własna zespołu. Z zewnątrz pochodzą obrazy z Poly Haven na licencji CC0 i pakiet mgły wolumetrycznej na licencji MIT; oba są zapisane w `Docs/ThirdParty.md`.

**Dlaczego mapa jest pocięta na kafle?** Unity nie rysuje obiektów, których kamera nie widzi. Przy 16 kaflach pomija te poza kadrem, a przy jednej siatce rysowałoby zawsze całą mapę.

**Co to jest shader trójplanarny?** Shader, który nakłada obraz z trzech kierunków (wzdłuż osi X, Y i Z) i miesza wyniki zależnie od tego, w którą stronę zwrócona jest powierzchnia. Dzięki temu skała na pionowej ścianie nie rozciąga się w smugi.

**Dlaczego teren nie ma siatki UV?** Bo przy mapie o boku ponad kilometra dawałaby szwy i rozciągnięcia. Shader bierze położenie punktu w świecie w metrach i według niego powtarza obraz.

**Skąd shader wie, gdzie położyć skałę, a gdzie piasek?** Z nachylenia powierzchni: płaskie miejsca dostają piasek i żwir, strome skałę. Granice nachylenia są suwakami w materiale.

**Czy budynki stoją na terenie?** Nie bezpośrednio. Wszystkie stoją na jednym poziomie zabudowy (3 m), który na dnie niecki prawie wszędzie leży nad gruntem, a mysz wskazuje miejsce na płaskiej płaszczyźnie na tej wysokości (zob. 05). Komórki, w których grunt albo skała sięga ponad ten poziom, oraz kratery z lodem są przeszkodami (zob. 14).

**Dlaczego mapa nie ma kolizji?** Gra ich nie używa: nic po terenie nie chodzi ani się z nim nie zderza, a wskazane miejsce liczymy z przecięcia promienia z płaszczyzną.

**Dlaczego folder mapy leży poza `Assets/_Project/`?** Paczka przychodzi od grafika w całości i jego skrypt zna jej ścieżkę. Zostawiona bez zmian pozwala rozpakować kolejną wersję w to samo miejsce.

**Co się stanie, jeśli ktoś usunie plik `.meta` obrazu?** Unity nada obrazowi nowy identyfikator, materiał straci do niego odwołanie i fragment mapy zmieni wygląd. Wykryje to test `MapMaterial_ProjectArt_HasAllItsTextures`.

**Ile pamięci zajmują obrazy mapy?** Osiem obrazów o boku 2048 pikseli. Według pomiaru grafika to około 30 do 35 MB pamięci karty graficznej.

**Z czego składa się atmosfera?** Z nieba rysowanego naszym shaderem, jednego niskiego światła słonecznego, światła otoczenia w trzech kolorach, mgły odległościowej w kolorze pyłu i profilu efektów: mgły wolumetrycznej, mapowania tonów, korekcji barw, poświaty i winiety.

**Czym różni się mgła odległościowa od wolumetrycznej?** Odległościowa tylko miesza kolor punktu z kolorem pyłu, tym mocniej, im dalej punkt leży od kamery; jest prawie darmowa. Wolumetryczna liczy, ile światła słonecznego rozprasza pył na drodze od kamery do punktu, więc widać w niej smugi światła i cienie; kosztuje 32 kroki obliczeń na każdy piksel.

**Skąd pochodzi mgła wolumetryczna?** Z pakietu URP Volumetric Fog (autor Cristian Qiu, licencja MIT). To jedyna część atmosfery, której zespół nie napisał sam. Pakiet leży w folderze `Packages/` jako pakiet osadzony, razem z plikiem licencji, i jest zapisany w `Docs/ThirdParty.md`.

**Co to jest pakiet osadzony?** Pakiet, którego pliki leżą w folderze `Packages/` projektu i w naszym repozytorium, zamiast być pobierane z sieci. Nie ma go w `manifest.json`; Unity znajduje go samo. Każdy w zespole ma dokładnie tę samą wersję.

**Dlaczego wcześniej budynki nie rzucały cieni?** URP rysuje cienie tylko do ustawionej odległości od kamery. Wynosiła 50 m, a kamera jest co najmniej 60 m od miejsca, na które patrzy. Teraz zasięg to 500 m.

**Dlaczego liczby grafika trzeba było zmienić?** Dobrał je dla postaci chodzącej po ziemi: mgła gęstniała od 60 m i była pełna przy 280 m. Nasza kamera patrzy z góry, 220 m od punktu skupienia, więc ta sama mgła zasłoniłaby prawie cały teren budowy.

**Dlaczego przyziemna mgła jest wyłączona?** Jej warstwa ma 0,8 m grubości, a obliczenie robi 32 kroki na drodze od kamery. Z wysokości około 170 m krok ma kilka metrów i omija warstwę, więc efektu prawie nie widać, a kosztuje czas rysowania.

**Co się stanie, jeśli ktoś jeszcze raz uruchomi Setup Mars Atmosphere?** Skrypt przywróci swoje liczby: mgłę od 60 do 280 m, zasięg cieni 250 m, zasięg mgły wolumetrycznej 280 m, włączoną przyziemną mgłę i ciemniejszy obraz (Post Exposure -0,1). Trzeba wtedy ustawić pięć wartości z tabeli w tym dokumencie.

**Co to są efekty końcowe?** Poprawki nakładane na gotowy obraz klatki, tak jak filtr na zdjęcie: kontrast, odcień, poświata, przyciemnione rogi. Scena jest najpierw rysowana zwyczajnie, a potem cały obraz przechodzi przez te poprawki.
