# 14 · Przeszkody wyznaczane z mapy

**W jednym zdaniu:** polecenie w edytorze Unity mierzy model mapy komórka po komórce i wpisuje do układu mapy każdą komórkę, na której budynek nie może stanąć, dzięki czemu przeszkody w danych gry zgadzają się ze skałami, kraterami i wzniesieniami, które widzi gracz.

**Stan:** gotowe dla dzisiejszej mapy: 105 komórek z przeszkodami na 2304, zapisanych jako 36 prostokątów. Polecenie trzeba uruchomić ponownie po każdej zmianie modelu mapy, siatki budowania albo poziomu zabudowy; gdy o tym zapomnimy, przypomni o tym test.

## Po co nam to

Siatka budowania nic nie wie o terenie. Zna tylko listę komórek z przeszkodami z układu mapy (zob. 05 i 06). Do tej pory na tej liście były trzy wymyślone prostokąty, które nie pasowały do niczego na mapie, więc fabrykę dało się postawić w środku skały.

Wpisywanie prawdziwych przeszkód ręcznie oznaczałoby porównywanie na oko 2304 komórek z modelem, i to od nowa po każdej nowej wersji mapy od grafika. Człowiek by się mylił i nikt nie umiałby powiedzieć, dlaczego dana komórka jest zablokowana. Polecenie, które stosuje jedną zapisaną regułę, daje za każdym razem ten sam wynik, a regułę da się wyjaśnić jednym zdaniem.

## Jak to działa

1. **Reguła.** Komórka jest przeszkodą w dwóch przypadkach. Pierwszy: coś w niej, grunt albo skała, sięga ponad poziom zabudowy (3 m, zob. 05), więc przebiłoby podłogę budynku. Drugi: komórka leży pod lodem w kraterze, nieważne jak nisko, bo budynek nie może stać w kraterze.
2. **Co mierzymy.** Model mapy składa się z **siatek modelu**: powierzchni zbudowanych z trójkątów. Narożniki trójkątów to **wierzchołki**. Polecenie ogląda każdy wierzchołek każdej siatki modelu mapy: gdzie leży (X i Z) i jak wysoko (Y). Bierze położenie w świecie, a nie w pliku modelu, więc mapa przesunięta albo obrócona w scenie jest mierzona tam, gdzie stoi.
3. **Najwyższy punkt każdej komórki.** Dla każdego wierzchołka polecenie znajduje komórkę siatki budowania, w której on leży, tą samą klasą, której używa gra (`BuildGridGeometry`, zob. 05), i zapamiętuje najwyższy punkt widziany w tej komórce. Wierzchołki poza siatką budowania są pomijane, bo mapa (około 1227 m) jest dużo większa od siatki (480 m).
4. **Materiały zawsze blokujące.** Siatka modelu rysowana materiałem z listy „zawsze blokujących” blokuje każdą komórkę, w której ma wierzchołek. Dziś na liście jest jeden materiał: `MARS_Ice`, czyli lód w kraterach (zob. 13).
5. **Odpowiedź dla każdej komórki.** Gdy wszystkie siatki modelu są zmierzone, każda komórka dostaje odpowiedź. Jest przeszkodą, jeśli zablokował ją materiał albo jej najwyższy punkt leży ponad poziomem zabudowy. Punkt dokładnie na poziomie zabudowy nie blokuje. Komórka, w której niczego nie zmierzono, jest wolna.
6. **Łączenie komórek w prostokąty.** Układ mapy przechowuje prostokąty, a nie pojedyncze komórki. Polecenie przechodzi siatkę budowania wiersz po wierszu. Przy pierwszej komórce z przeszkodą, która nie jest jeszcze zajęta, rozciąga prostokąt wzdłuż wiersza tak daleko, jak ciągną się komórki z przeszkodą. Potem rozszerza go na kolejne wiersze, dopóki cały ten odcinek jest przeszkodą także w następnym wierszu. Skała, która zajmuje sześć komórek, to wtedy jeden wpis zamiast sześciu. Prostokąty razem pokrywają dokładnie komórki z przeszkodami, żadnej dwa razy.
7. **Zapis wyniku.** Prostokąty zastępują listę przeszkód w `MapLayout.asset`. Złoża zostają nietknięte. Plik jest zapisywany od razu, a zmiana trafia do historii cofania edytora.
8. **Raport.** Konsola pokazuje jedną linię, na przykład „105 obstacle cells in 36 rectangles written to Assets/_Project/Data/MapLayout.asset”. Potem polecenie sprawdza cały układ (`MapLayout.Validate`, zob. 06). Jeśli złoże leży teraz na nowej przeszkodzie, konsola pokaże problem, a złoże trzeba przesunąć ręcznie.
9. **Ustawienia.** To, na czym polecenie pracuje, jest w pliku danych `MapObstacleSettings.asset`: model mapy, materiały zawsze blokujące, ustawienia siatki, układ mapy i baza danych gry (potrzebna do sprawdzenia z punktu 8). Polecenie znajduje mapę w otwartej scenie jako kopię tego modelu, a nie po nazwie obiektu, więc zmiana nazwy obiektu niczego nie psuje.
10. **Dzisiejszy wynik.** Na mapie z 2026-12-07, przy siatce 48 × 48 komórek i poziomie zabudowy 3 m: 105 komórek z przeszkodami na 2304 (4,6 %). 29 z nich to grunt powyżej poziomu zabudowy, 56 to skały, a 20 to lód w kraterach.
11. **Czego reguła nie blokuje.** Skała niższa niż poziom zabudowy nie blokuje swojej komórki: podłoga budynku przechodzi nad nią. Taką skałę, wysoką na 1 do 3 m, ma około 70 komórek. To decyzja (2026-12-07), a nie przeoczenie; zob. pytania niżej.

**Kiedy uruchamiać polecenie.** Otwórz `Main.unity` i wybierz **Tools > Colony > Mark Obstacles From Map** po każdej z tych zmian: nowa wersja modelu mapy, zmiana rozmiaru siatki albo komórki, zmiana poziomu zabudowy, przesunięcie mapy w scenie.

### Najważniejsze klasy

| Klasa | Zadanie |
| --- | --- |
| `MapHeightSurvey` | Notatnik pomiaru: dla każdej komórki siatki najwyższy widziany punkt i to, czy komórka jest zawsze zablokowana. `FindObstacleCells` odpowiada, które komórki są przeszkodami przy danym poziomie zabudowy. Zwykły C#, nie potrzebuje sceny. |
| `ObstacleRectangles` | `Merge` łączy komórki z przeszkodami w prostokąty. |
| `MapObstacleFinder` | Przechodzi przez wszystkie siatki modelu pod obiektem mapy, przekazuje ich wierzchołki do pomiaru i zwraca prostokąty. |
| `MapObstacleSettings` | Plik danych z modelem, materiałami, ustawieniami siatki, układem i bazą danych. `Validate()` wymienia to, czego nie wybrano. **Create > Colony > Map Obstacle Settings**. |
| `MapObstacleCommand` | Polecenie z menu: znajduje ustawienia i mapę w otwartej scenie, uruchamia pomiar, zapisuje układ i pisze raport do konsoli. |
| `MapLayout.ReplaceObstacleAreas` | Podmienia listę przeszkód w układzie. Może ją wywołać tylko assembly narzędzia; gra nie może. |

Wszystko to leży w osobnym assembly `Colony.EditorTools`, które istnieje tylko w edytorze Unity. Nie jest częścią zbudowanej gry. Narzędzie zna dane gry (`Colony.Data`) i siatkę budowania (`Colony.Building`); żadne assembly gry nie zna narzędzia.

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| Przeszkody wpisywane ręcznie w Inspectorze | 2304 komórki do porównania z modelem na oko, od nowa po każdej nowej wersji mapy. Wolno, łatwo o pomyłkę i nikt nie umiałby uzasadnić każdej komórki. |
| Sprawdzanie terenu w trakcie gry | Mapa potrzebowałaby kształtów kolizji (zob. 13), a reguły stawiania zależałyby od sceny i fizyki. Nasze reguły to zwykły C# sprawdzany testami bez sceny (zob. 02); wystarcza im lista komórek. Teren nie zmienia się w trakcie gry, więc wystarczy zmierzyć go raz. |
| Blokowanie każdej komórki z jakąkolwiek skałą | Zablokowałoby też komórki ze skałami wysokimi na 1 do 3 m (około 70), które mieszczą się pod podłogą. Nie wymaga nowego kodu: wystarczy dodać materiał skał do listy zawsze blokujących. Zostawiamy to do czasu, gdy zobaczymy modele budynków na palach (decyzja z 2026-12-07). |
| Mierzenie całych trójkątów zamiast wierzchołków | Najwyższy punkt trójkąta to zawsze jeden z jego narożników, więc wierzchołki nie gubią wysokości. Mogą przeoczyć tylko trójkąt, który przecina komórkę, a nie ma w niej żadnego narożnika. Na gruncie wierzchołki leżą co około 1,2 m, czyli około 70 w komórce 10 m, więc tam to się nie zdarzy; tylko duży trójkąt skały mógłby zahaczyć o róg sąsiedniej komórki. Dokładna geometria „trójkąt kontra komórka” to dużo więcej kodu dla tego rzadkiego przypadku. |
| Mierzenie pliku modelu zamiast mapy w scenie | Plik modelu nie wie, jaki materiał ma każda część: materiały są przypisane kopii w scenie (zob. 13). Pomiar z pliku przeoczył komórki z lodem w kraterach. Plik nie wie też, gdzie mapa stoi w scenie. |
| Narzędzie w assembly gry | Kod, który używa edytora, nie może być częścią zbudowanej gry. Osobne assembly tylko dla edytora trzyma go poza grą i pilnuje, żeby zależność szła w jedną stronę. |
| Rozbudowa skryptu edytora od grafika | Ten skrypt to narzędzie grafika i przychodzi z każdą paczką mapy (zob. 13). Nasza zmiana przepadłaby przy następnej wersji. |
| Okienko z wynikiem | Polecenie pisze do konsoli, więc można je uruchomić także z wiersza poleceń i nikt nie musi zamykać okienka. |

## Gdzie to jest w projekcie

- `Assets/_Project/Scripts/EditorTools/`: pięć klas narzędzia i `Colony.EditorTools.asmdef` (tylko edytor; korzysta z `Colony.Data` i `Colony.Building`).
- `Assets/_Project/Data/MapObstacleSettings.asset`: ustawienia polecenia.
- `Assets/_Project/Data/MapLayout.asset`: plik, do którego trafia wynik.
- `Assets/_Project/Scripts/Data/MapLayout.cs`: `ReplaceObstacleAreas`.
- `Assets/underthedome_map/Models/MARS_MAP_TILES.fbx`: mierzony model mapy.
- `Assets/_Project/Tests/EditMode/EditorTools/`: testy narzędzia.
- `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: sprawdzenia prawdziwych plików.

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), 45 dla tego dokumentu (1005 w całym projekcie):

- `MapHeightSurveyTests` (16): pusty pomiar zostawia wszystkie komórki wolne; punkt powyżej poziomu zabudowy oznacza swoją komórkę i żadną inną; punkt poniżej poziomu zabudowy albo dokładnie na nim nie oznacza; z dwóch punktów w jednej komórce liczy się wyższy, niezależnie od kolejności; punkty poza siatką są pomijane; zablokowana komórka jest przeszkodą nawet przy niskim gruncie, a blokowanie poza siatką jest pomijane; wysokość, która nie jest liczbą, oraz zerowy rozmiar siatki albo komórki są błędem programisty. Nieskończona wysokość jest odrzucana tak samo jak wysokość niebędąca liczbą.
- `ObstacleRectanglesTests` (10): brak przeszkód nie daje prostokątów; jedna komórka daje jeden prostokąt; ciąg wzdłuż wiersza i pełny blok dają po jednym prostokącie; kształt litery L daje dwa; komórki stykające się tylko rogami dają po jednym prostokącie; prostokąt przy krawędzi siatki nie wychodzi poza nią; rozrzucone kształty są pokryte dokładnie, każda komórka z przeszkodą raz i żadna wolna; przekazana tablica zostaje bez zmian; brak tablicy jest błędem programisty. Testy rysują komórki jako tekst, więc kształt widać w samym teście.
- `MapObstacleFinderTests` (13): testy budują małe siatki modelu w pamięci. Mapa bez siatek modelu nie daje nic; siatka modelu powyżej poziomu zabudowy daje swoją komórkę, a poniżej nic; siatka modelu przesunięta w scenie jest mierzona tam, gdzie stoi; niska siatka modelu z materiałem zawsze blokującym daje swoją komórkę, a z innym materiałem nic; brak mapy, ustawień siatki albo listy materiałów jest błędem programisty; filtr siatki bez siatki jest pomijany, niska siatka bez renderera niczego nie blokuje, a pusta pozycja na liście materiałów zawsze blokujących jest odrzucana.
- `MapObstacleSettingsTests` (4): pełne ustawienia oraz ustawienia bez żadnego materiału blokującego nie mają problemów; puste ustawienia zgłaszają każde wymagane powiązanie; puste miejsce na liście materiałów jest zgłaszane.
- `ProjectSetupTests` (2 dla tego dokumentu): prawdziwy plik `MapObstacleSettings.asset` ma wszystkie powiązania; przeszkody zapisane w `MapLayout.asset` są równe świeżemu pomiarowi mapy w zapisanej scenie głównej. Drugi test wczytuje `Main.unity` z boku (jako scenę podglądu, bez zmieniania tego, co jest otwarte w edytorze), mierzy mapę i porównuje. Nie przechodzi, gdy zmieni się model, siatka, poziom zabudowy albo położenie mapy, a nikt nie uruchomił polecenia ponownie.

Sprawdzenie ręczne:

1. Otwórz `Main.unity` i wybierz **Tools > Colony > Mark Obstacles From Map**. Konsola pokaże „Tools/Colony/Mark Obstacles From Map: 105 obstacle cells in 36 rectangles written to Assets/_Project/Data/MapLayout.asset.” i żadnych błędów. `git status` nie pokazuje zmiany w `MapLayout.asset`: zapisany wynik był już aktualny.
2. Wciśnij Play i wybierz budynek. Przesuń podgląd nad wysoką skałę, nad krater z lodem i na zbocze przy krawędzi niecki: podgląd jest czerwony, a kliknięcie niczego nie stawia. Na otwartym gruncie jest zielony.
3. Znajdź niską skałę na otwartym gruncie: podgląd zostaje tam zielony. To punkt 11 powyżej.
4. Wyjdź z Play. W `BuildGridSettings.asset` zmień poziom zabudowy z 3 na 1 i uruchom test `MapLayoutAsset_ProjectData_ObstaclesMatchTheMapInTheMainScene`: nie przechodzi, bo zapisane przeszkody były mierzone dla 3 m. Przywróć poziom zabudowy 3; test znowu przechodzi.
5. Zaznacz `MapObstacleSettings.asset`, wyczyść pole Map Layout i uruchom polecenie: konsola pokaże „Map obstacle settings: the map layout is not chosen.” i nic nie zostanie zapisane. Wstaw `MapLayout.asset` z powrotem.

## Pytania, które mogą paść

**Dlaczego przeszkody są zapisane w danych, a nie wyliczane w trakcie gry?** Teren nie zmienia się w trakcie gry. Dlatego mierzymy go raz, w edytorze, a wynik zapisujemy w układzie mapy. Reguły gry zostają proste i szybkie, sprawdzamy je testami bez sceny, a mapa nie potrzebuje kształtów kolizji.

**Co dokładnie sprawia, że komórka jest przeszkodą?** Jedna z dwóch rzeczy: coś w komórce, grunt albo skała, sięga ponad poziom zabudowy, albo komórka leży pod lodem w kraterze.

**Dlaczego budynek może stać nad małą skałą?** Skała niższa niż poziom zabudowy (3 m) mieści się pod podłogą budynku, który stoi na palach. Blokuje tylko to, co przebiłoby podłogę. Jeśli przy docelowych modelach budynków będzie to źle wyglądać, wystarczy dodać materiał skał do listy zawsze blokujących i każda skała będzie blokować, bez zmiany w kodzie.

**Dlaczego narzędzie patrzy na wierzchołki, a nie na całą powierzchnię?** Najwyższy punkt trójkąta to zawsze jeden z jego narożników, więc żadna wysokość nie ginie. Na gruncie wierzchołki leżą co około 1,2 m, więc każda komórka 10 m ma ich kilkadziesiąt.

**Co robimy, gdy grafik przyśle nową mapę?** Rozpakowujemy ją, uruchamiamy polecenie grafika do materiałów (zob. 13), potem **Tools > Colony > Mark Obstacles From Map**, czytamy konsolę i zatwierdzamy zmieniony `MapLayout.asset` w commicie. Jeśli ktoś o tym zapomni, test `MapLayoutAsset_ProjectData_ObstaclesMatchTheMapInTheMainScene` nie przejdzie.

**Dlaczego ten test otwiera scenę, zamiast mierzyć plik modelu?** Bo materiały są przypisane kopii mapy w scenie. Sam plik modelu nie mówi, które części są lodem, więc pomiar z pliku pomija kratery.

**Czy polecenie może zepsuć złoża?** Nie. Podmienia tylko przeszkody. Jeśli nowa przeszkoda trafi na złoże, sprawdzenie układu zgłosi to w konsoli, a gra nie wystartowałaby z takim układem (zob. 06), więc nie da się tego przeoczyć.

**Dlaczego prostokąty, a nie lista pojedynczych komórek?** Układ mapy już wcześniej przechowywał prostokąty (zob. 06). 36 wpisów łatwiej przeczytać w Inspectorze i w porównaniu zmian w gicie niż 105.

**Czy narzędzie jest częścią gotowej gry?** Nie. Jego assembly istnieje tylko w edytorze Unity. Gra dostaje tylko wynik: listę przeszkód w układzie mapy.

**Dlaczego krawędź niecki jest zablokowana bez osobnej reguły?** Tam, gdzie zbocza wokół niecki wchodzą na siatkę budowania, grunt sięga ponad poziom zabudowy, więc ta sama reguła oznacza te komórki. Poza siatką i tak nie da się niczego postawić.
