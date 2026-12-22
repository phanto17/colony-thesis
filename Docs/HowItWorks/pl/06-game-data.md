# 06 · Dane gry: surowce, budynki, przepisy, złoża i baza danych gry

**W jednym zdaniu:** każdy surowiec, budynek, przepis i rodzaj złoża jest opisany w osobnym pliku danych, baza danych gry zbiera je wszystkie, układ mapy mówi, gdzie leżą przeszkody i złoża, a przed startem gry wszystko to jest sprawdzane.

**Stan:** dane istnieją i są sprawdzane przy każdym starcie gry. Koszt budowy jest pobierany z magazynu (zob. 07) przy stawianiu budynku (zob. 05), a wymagane złoże sprawdza stawianie wiertnicy (zob. 05). Energii używa bilans energii (zob. 09), a przepisów i miejsc produkcji kolejka produkcji w fabryce (zob. 10). Tempa wydobycia zapisanego w złożu używa wydobycie (zob. 15). Pozostałe dane budynku (załoga, koszt ulepszenia, stawianie poza kopułą) są na razie tylko opisane i sprawdzane. Reguły, które ich użyją (ulepszenia, kopuła, koloniści), powstaną w kolejnych zadaniach.

## Po co nam to

Gra ekonomiczna to w dużej części liczby: ile kosztuje budynek, ile mieści magazyn, ile trwa produkcja, ile energii zużywa fabryka. Te liczby będą się wielokrotnie zmieniać podczas balansowania gry, więc nie mogą być wpisane w kod. Każda zmiana wymagałaby wtedy programisty i nowej kompilacji.

Gdy danych przybywa, łatwo o pomyłkę: dwa budynki z tym samym identyfikatorem, koszt bez wybranego surowca, przepis, który trwa 0 sekund, budynek z poziomem 3, choć gra pozwala tylko na 2. Taki błąd mógłby wyjść na jaw dopiero po godzinie gry albo przy wczytaniu zapisu. Dlatego wszystkie dane są sprawdzane w jednym miejscu, zanim gra wystartuje.

Przepisy, złoża i nowe pola budynku opisujemy już teraz, przed regułami, które z nich korzystają. Dzięki temu projektanci mogą wpisywać i poprawiać liczby równolegle z programowaniem, a każda kolejna reguła dostaje gotowe, sprawdzone dane.

## Jak to działa

1. **Surowiec.** Wszystko, co kolonia gromadzi w magazynie, to surowiec. Każdy ma swój plik danych (`ResourceDefinition`) z identyfikatorem, nazwą wyświetlaną, kategorią i ikoną (na razie pustą, bo nie ma jeszcze grafik).
2. **Kategoria surowca.** Jest jedną z czterech: przedmioty (`Item`: materiały, części, narzędzia Tools), żywność (`Food`), woda (`Water`) i energia (`Energy`). Kategoria służy regułom, które dotyczą całego rodzaju surowców, np. silos zwiększa pojemność magazynu dla każdego przedmiotu (GDD, rozdział 7). Pojemność ma każdy surowiec osobno (zob. 07).
3. **Surowce zastępcze.** Na potrzeby prototypu istnieje pięć: żelazo (Iron) i stal (Steel) jako przedmioty oraz żywność, woda i energia. Pozostałe materiały z GDD (węgiel, miedź, krzem, ropa, elektronika, plastik, Tools) dojdą razem z produkcją i złożami.
4. **Koszt budowy.** Każdy typ budynku (`BuildingDefinition`) ma, oprócz identyfikatora, nazwy i obrysu (zob. 05), listę kosztów. Jedna pozycja (`ResourceAmount`) to surowiec i liczba całkowita, na przykład „20 żelaza”. Koszty zastępcze: silos 10 żelaza, budynek mieszkalny 20 żelaza i 5 stali, fabryka 30 żelaza i 10 stali, wiertnica (Mining Drill) 15 żelaza.
5. **Załoga i energia.** Budynek ma też trzy liczby całkowite, każda co najmniej 0:
   - załoga (`CrewRequired`): ilu kolonistów trzeba przydzielić, żeby budynek działał (GDD, rozdział 6);
   - zużycie energii na sekundę (`EnergyUsePerSecond`): ile jednostek energii działający budynek bierze z magazynu w każdej sekundzie gry;
   - produkcja energii na sekundę (`EnergyProductionPerSecond`): ile jednostek energii budynek dodaje do magazynu w każdej sekundzie gry przy pełnej wydajności, np. panel słoneczny w pełnym słońcu.
   Zużycie i produkcja to dwa osobne pola, a nie jedna liczba ze znakiem, bo niektóre budynki mogą robić jedno i drugie. Wartości zastępcze: silos 0 załogi i 0 energii, budynek mieszkalny 0 załogi i 1 jednostka energii na sekundę, fabryka 2 osoby załogi i 2 jednostki energii na sekundę, wiertnica 1 osoba załogi i 1 jednostka energii na sekundę. Energię produkują dwa budynki zastępcze: panel słoneczny (5 jednostek na sekundę) i turbina wiatrowa (3 jednostki na sekundę).
   Czwarte pole, źródło energii (`EnergySource`), mówi, od czego zależy produkcja: `Steady` (stała, domyślnie), `Solar` (tylko w dzień) albo `Wind` (zależy od siły wiatru). Panel słoneczny ma źródło `Solar`, turbina wiatrowa `Wind`. Godziny wschodu i zachodu słońca, siłę wiatru i próg ponownego włączenia zasilania trzyma osobny plik `EnergySettings.asset`; opisuje go dokument 09.
   **Premia do pojemności.** Pole `ItemCapacityBonus` (w Inspectorze w grupie Storage, co najmniej 0) mówi, o ile stojący budynek zwiększa pojemność magazynu dla każdego przedmiotu. Silos ma 200 (wartość zastępcza), pozostałe budynki 0. Jak magazyn z tego korzysta, opisuje dokument 07.
   **Miejsca produkcji.** Dwa pola w grupie Production (oba co najmniej 0) mówią, ile przedmiotów budynek robi naraz na poziomie 1 (`ProductionSlotsAtLevelOne`) i na poziomie 2 (`ProductionSlotsAtLevelTwo`). Budynek z co najmniej jednym miejscem na poziomie 1 jest fabryką: dostaje kolejkę produkcji (zob. 10). Fabryka ma 1 i 2 (GDD, rozdział 9), pozostałe budynki 0 i 0.
6. **Poziom budynku i koszt ulepszenia.** Każdy budynek po postawieniu ma poziom 1. Pole `MaxLevel` mówi, czy da się go ulepszyć: 1 oznacza „nie”, 2 oznacza „tak, do poziomu 2” (GDD, rozdział 5: ulepszenia tylko do poziomu 2). Budynek z poziomem maksymalnym 2 ma listę kosztów ulepszenia (`UpgradeCost`), zbudowaną tak samo jak koszt budowy. Wartości zastępcze: silos 1 (GDD nie mówi o ulepszaniu silosu), budynek mieszkalny 2 z kosztem 20 żelaza i 10 stali, fabryka 2 z kosztem 30 żelaza i 20 stali, wiertnica 1.
7. **Gdzie budynek może stać.** Dwa pola:
   - wymagane złoże (`RequiredDeposit`): rodzaj złoża, na którym budynek musi stać, np. wiertnica na złożu żelaza (GDD, rozdział 3). Puste pole znaczy „bez złoża”;
   - stawianie poza kopułą (`PlaceableOutsideDome`): czy budynek może stać poza kopułą. Domyślnie nie, bo większość kolonii stoi pod kopułą (GDD, rozdział 3); wiertnice i wieżyczki będą miały „tak”.
   Silos, budynek mieszkalny i fabryka nie wymagają złoża i nie mogą stać poza kopułą. Wiertnica (wartości zastępcze: obrys 2 × 2) wymaga złoża żelaza i może stać poza kopułą. Regułę złoża sprawdza stawianie budynków (zob. 05). Kopuły jeszcze nie ma, więc pole „poza kopułą” na razie niczego nie zmienia.
8. **Złoże.** Rodzaj złoża (`DepositDefinition`) ma identyfikator, nazwę wyświetlaną, surowiec, który wiertnica z niego wydobywa, oraz tempo wydobycia: ile sztuk daje jeden cykl (`AmountPerCycle`) i ile sekund gry trwa cykl (`CycleSeconds`). Plik danych opisuje rodzaj złoża, a nie konkretne miejsce na mapie: na mapie może być wiele złóż żelaza, a wszystkie wskazują ten sam plik. Złoże zastępcze: złoże żelaza (`iron-deposit`), daje 1 żelazo co 5 sekund (zob. 15).
9. **Przepis.** Przepis (`RecipeDefinition`) opisuje jeden przedmiot, który może zrobić fabryka (GDD, rozdział 9): identyfikator, nazwę, listę wejść (co bierze z magazynu), listę wyjść (co oddaje do magazynu) i czas trwania w sekundach gry. Czas jest liczbą z częścią ułamkową, bo projektant może chcieć np. 2,5 s; kolejka produkcji zamienia go na ticki (zob. 10). Przepis zastępczy: stal (`steel`), 2 żelaza na 1 stal w 10 s. Według GDD stal wymaga też węgla, ale węgla jeszcze nie ma wśród surowców.
10. **Baza danych gry.** Jeden plik, `GameDatabase.asset`, zawiera listy wszystkich surowców, złóż, przepisów i budynków. Kolejność budynków na liście to kolejność klawiszy wyboru: 1 to silos, 2 budynek mieszkalny, 3 fabryka, 4 wiertnica, 5 panel słoneczny, 6 turbina wiatrowa. Gdy dodajemy nowy element, wystarczy dopisać go do właściwej listy.
11. **Sprawdzanie danych.** `GameDatabase.Validate()` przegląda wszystkie cztery listy i zwraca listę problemów, po jednym zdaniu na problem. Pusta lista oznacza poprawne dane. Sprawdza, czy:
    - na żadnej liście nie ma pustej pozycji;
    - każdy surowiec, złoże, przepis i budynek ma identyfikator i nazwę wyświetlaną;
    - żaden identyfikator nie powtarza się w obrębie jednej listy (elementy z różnych list mogą mieć ten sam, np. surowiec `steel` i przepis `steel`);
    - każda pozycja na liście ilości (koszt budowy, koszt ulepszenia, wejścia i wyjścia przepisu) ma wybrany surowiec, ten surowiec jest w bazie danych, nie powtarza się na tej samej liście, a ilość wynosi co najmniej 1;
    - złoże ma wybrany surowiec i ten surowiec jest w bazie danych;
    - złoże daje co najmniej 1 sztukę na cykl, a czas cyklu jest liczbą większą od 0;
    - przepis trwa dłużej niż 0 sekund, ma co najmniej jedno wejście i co najmniej jedno wyjście;
    - każdy bok obrysu budynku ma co najmniej 1 komórkę;
    - załoga, zużycie i produkcja energii budynku nie są ujemne;
    - budynek ze źródłem energii `Solar` albo `Wind` produkuje więcej niż 0 energii na sekundę (inaczej źródło nie miałoby znaczenia, a zero to najpewniej zapomniana liczba);
    - poziom maksymalny to 1 albo 2; przy poziomie 2 koszt ulepszenia nie jest pusty, a przy poziomie 1 jest pusty;
    - liczba miejsc produkcji na każdym poziomie nie jest ujemna; budynek, którego nie da się ulepszyć, nie ma miejsc na poziomie 2; na poziomie 2 nie ma mniej miejsc niż na poziomie 1; budynek z miejscami na poziomie 2 ma też miejsca na poziomie 1;
    - wymagane złoże, jeśli jest wybrane, jest w bazie danych.
12. **Sprawdzanie przy starcie.** `GameBootstrap` (zob. 04) sprawdza bazę danych, zanim cokolwiek utworzy. Jeśli są problemy, wypisuje jeden błąd z ich pełną listą i nie uruchamia gry. Przykład, gdy silos dostanie identyfikator fabryki: „Building 'Factory': the id 'factory' is used more than once.”
13. **Identyfikatory.** Identyfikator to krótki, stały tekst, np. `iron` albo `residential-building`. Gracz go nie widzi. Służy do zapisu gry: plik zapisu mówi „stoi tu `silo`” albo „fabryka robi `steel`”, a po wczytaniu baza danych znajduje element o tym identyfikatorze (zob. 12).
14. **Układ mapy.** Plik `MapLayout.asset` (`MapLayout`, **Create > Colony > Map Layout**) mówi, gdzie na siatce leżą przeszkody i złoża (decyzja z 2026-12-03: układ jest stały, a nie losowany). Złoża układamy ręcznie w Inspectorze. Przeszkody wpisuje polecenie **Tools > Colony > Mark Obstacles From Map**, które mierzy model mapy (zob. 14), więc nikt nie wpisuje ich ręcznie. Plik zawiera dwie listy prostokątów komórek. Prostokąt ma cztery liczby: x to pierwsza kolumna, y pierwszy wiersz, potem szerokość w kolumnach i wysokość w wierszach. Pozycja złoża (`DepositPlacement`) to jeszcze rodzaj złoża. `MapLayout.Validate()` działa jak sprawdzanie bazy danych: zwraca wszystkie problemy, po jednym zdaniu. Sprawdza, czy każdy prostokąt ma oba boki co najmniej 1 i mieści się w siatce, czy każde złoże ma wybrany rodzaj z bazy danych i czy żadne dwa wpisy (przeszkody lub złoża) nie zajmują tej samej komórki. `GameBootstrap` sprawdza układ razem z bazą danych i ustawieniami magazynu. Dzisiejszy układ: 36 prostokątów przeszkód, które zajmują 105 komórek (wysokie skały, lód w kraterach i grunt powyżej poziomu zabudowy), oraz trzy zastępcze złoża żelaza po 3 × 3 komórki w (36, 26), (12, 31) i (24, 8), na otwartym gruncie na wschód, północny zachód i południe od środka siatki 48 × 48. Jak gra używa układu, opisuje dokument 05.

### Najważniejsze klasy

| Klasa | Zadanie |
| --- | --- |
| `ResourceCategory` | Cztery kategorie surowców: `Item`, `Food`, `Water`, `Energy`. |
| `ResourceDefinition` | Plik danych jednego surowca: identyfikator, nazwa, kategoria, ikona. **Create > Colony > Resource Definition**. |
| `ResourceAmount` | Jedna pozycja listy: surowiec i liczba całkowita. Używana w kosztach budowy i ulepszenia, w wejściach i wyjściach przepisów, a także w pojemnościach i zapasie startowym magazynu (zob. 07). |
| `DepositDefinition` | Plik danych jednego rodzaju złoża: identyfikator, nazwa, wydobywany surowiec, porcja na cykl i czas cyklu. **Create > Colony > Deposit Definition**. |
| `RecipeDefinition` | Plik danych jednego przepisu: identyfikator, nazwa, wejścia, wyjścia, czas w sekundach. **Create > Colony > Recipe Definition**. |
| `BuildingDefinition` | Plik danych jednego typu budynku: identyfikator, nazwa, obrys, koszt budowy, załoga, energia i jej źródło, premia do pojemności, poziom maksymalny, koszt ulepszenia, wymagane złoże, stawianie poza kopułą. |
| `GameDatabase` | Listy wszystkich surowców, złóż, przepisów i budynków oraz `Validate()`. **Create > Colony > Game Database**. |
| `MapLayout` | Układ mapy: prostokąty przeszkód i pozycje złóż na siatce oraz `Validate()`. Listę przeszkód można podmienić w całości, ale tylko z narzędzia do przeszkód (zob. 14). **Create > Colony > Map Layout**. |
| `DepositPlacement` | Jedna pozycja złoża w układzie mapy: rodzaj złoża i prostokąt komórek. |
| `BuildingDefinitionCheck` | Sprawdzanie jednego budynku (wszystko oprócz identyfikatora i nazwy). Wydzielone z `GameDatabase`, żeby ta klasa pozostała krótka. |
| `ResourceAmountListCheck` | Sprawdzanie jednej listy ilości; to samo dla kosztów, przepisów i ustawień magazynu. |
| `RoleResourceCheck` | Sprawdzanie surowca, który ustawienia wybierają do jakiejś roli (energia, żywność, woda): czy jest ustawiony, czy jest w bazie danych i czy ma właściwą kategorię. Wspólne dla ustawień energii i ustawień kolonistów. |
| `DefinitionListCheck` | Odpowiada, czy definicja jest na liście; używane wszędzie tam, gdzie ustawienia sprawdzają, czy to, na co wskazują, jest w bazie danych. |
| `GameBootstrap` | Przy starcie wywołuje `Validate()` bazy danych i układu mapy i przekazuje listę budynków do stawiania budynków. |

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| Surowce jako wyliczenie w kodzie (`enum Resource { Iron, Steel }`) | Każdy nowy surowiec wymagałby zmiany kodu. Plik danych może dodać projektant. |
| Koszty wpisane w kodzie budynku | Balansowanie wymagałoby programisty. Nasza zasada: liczby do balansowania gry trzymamy w danych. |
| Zapis gry przez wewnętrzne identyfikatory plików Unity (GUID) | Działają tylko wewnątrz edytora i są nieczytelne (32 znaki szesnastkowe). Nasz identyfikator jest krótki, czytelny i niezależny od nazwy pliku. |
| Folder `Resources` w Unity | Unity traktuje każdy folder o tej nazwie specjalnie: pakuje całą jego zawartość do gotowej gry i pozwala wczytywać pliki po nazwie. Nie potrzebujemy tego, bo baza danych trzyma bezpośrednie odwołania. Dlatego nasz folder nazywa się `ResourceTypes`. |
| Sprawdzanie tylko w Inspectorze (np. najmniejsza wartość pola) | Inspector pilnuje pojedynczego pola, ale nie zauważy powtórzonego identyfikatora w dwóch różnych plikach ani pustej pozycji na liście. Dlatego pola mają ograniczenia w Inspectorze (np. poziom tylko 1 albo 2), a mimo to `Validate()` sprawdza je jeszcze raz: plik mógł zostać zmieniony poza Inspectorem, np. przy łączeniu gałęzi. |
| Zatrzymanie gry na pierwszym problemie | Poprawianie danych trwałoby dłużej: po każdej poprawce kolejne Play i kolejny błąd. Lista wszystkich problemów naraz jest szybsza. |
| Energia jako liczba z częścią ułamkową (np. 0,5 na sekundę) | Magazyn przechowuje energię w liczbach całkowitych (zob. 07), więc ułamki trzeba by zaokrąglać i część energii mogłaby ginąć. Liczby całkowite są dokładne. Jak bilans energii rozkłada np. 3 jednostki na sekundę na 10 ticków, opisuje dokument 09 (cząstki energii). |
| Jedna liczba energii ze znakiem (ujemna = zużycie) | Łatwo o pomyłkę ze znakiem, a budynek nie mógłby jednocześnie zużywać i produkować. Dwa pola z nazwami mówią same za siebie. |
| Poziom maksymalny 1 z niepustym kosztem ulepszenia uznany za poprawny | Taki koszt nigdy by się nie przydał, a najpewniej to pomyłka: projektant wpisał koszt i zapomniał zmienić poziom. Lepiej zgłosić to od razu. |
| Własny typ prostokąta w danych układu mapy | Typ `RectInt` z Unity robi to samo, a Inspector umie go pokazać (x, y, szerokość, wysokość). Kod gry zamienia go na swój obszar komórek w jednym miejscu (`GridArea.FromRect`, zob. 05). |
| Układ mapy jako część bazy danych gry | Baza danych opisuje rodzaje rzeczy, które istnieją w grze, a układ mapy jedno konkretne miejsce. Druga mapa miałaby własny plik układu i tę samą bazę danych. |
| **Pliki danych, jedna baza danych, sprawdzanie przy starcie i w testach (wybrane)** | Projektanci zmieniają liczby bez programisty, a błędne dane wychodzą na jaw od razu, z dokładnym opisem. |

## Gdzie to jest w projekcie

- `Assets/_Project/Scripts/Data/`: `ResourceCategory`, `ResourceDefinition`, `ResourceAmount`, `DepositDefinition`, `RecipeDefinition`, `BuildingDefinition`, `BuildingDefinitionCheck`, `ResourceAmountListCheck`, `RoleResourceCheck`, `DefinitionListCheck`, `GameDatabase`, `MapLayout`, `DepositPlacement`.
- `Assets/_Project/Data/ResourceTypes/`: pliki surowców (Iron, Steel, Food, Water, Energy).
- `Assets/_Project/Data/Deposits/`: pliki złóż (IronDeposit).
- `Assets/_Project/Data/Recipes/`: pliki przepisów (Steel).
- `Assets/_Project/Data/Buildings/`: pliki budynków z kosztami, załogą, energią i poziomem.
- `Assets/_Project/Data/GameDatabase.asset`: baza danych gry, przypisana do `Game Bootstrap` w `Main.unity`.
- `Assets/_Project/Data/MapLayout.asset`: układ mapy, także przypisany do `Game Bootstrap`.
- `Assets/_Project/Tests/EditMode/Data/`: `GameDatabaseTests`, `GameDatabaseDepositTests`, `GameDatabaseRecipeTests`, `GameDatabaseBuildingRulesTests`, `MapLayoutTests` i pomocnicza klasa `DataTestObjects`; do tego `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`.

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), 110 dla tego dokumentu (1005 w całym projekcie):

- `GameDatabaseTests` (22): poprawne dane i pusta baza nie dają problemów; każdy rodzaj błędu surowca i budynku (pusta pozycja, pusty identyfikator, w tym sam odstęp i brak wartości, powtórzony identyfikator surowca i budynku, obrys 0 i mniejszy, koszt bez surowca, ilość 0 i ujemna, surowiec spoza bazy, ten sam surowiec dwa razy w jednym koszcie) daje dokładnie jeden problem z właściwym opisem; ilość 1 jest poprawna; ten sam identyfikator surowca i budynku jest dozwolony; ten sam surowiec w kosztach dwóch budynków jest dozwolony; kilka błędów naraz daje kilka opisów.
- `GameDatabaseDepositTests` (14): poprawne złoże nie daje problemów; pusta pozycja, pusty i powtórzony identyfikator, złoże bez surowca i złoże z surowcem spoza bazy dają po jednym problemie; dwa złoża tego samego surowca są dozwolone; złoże z porcją 1 i krótkim cyklem jest poprawne; porcja 0 albo −3 oraz czas cyklu 0, −5, „nie liczba” albo nieskończony dają po jednym problemie.
- `GameDatabaseRecipeTests` (17): poprawny przepis nie daje problemów; pusta pozycja, pusty i powtórzony identyfikator, czas 0, ujemny, „nie liczba” i nieskończony, brak wejść, brak wyjść, ilość wejścia 0 i wyjście spoza bazy dają po jednym problemie; bardzo krótki dodatni czas (0,001 s i 0,1 s) jest poprawny; ten sam identyfikator przepisu i surowca jest dozwolony; ten sam surowiec na wejściu i wyjściu jest dozwolony.
- `GameDatabaseBuildingRulesTests` (35): nowy budynek z wartościami domyślnymi (poziom 1, pod kopułą, źródło energii `Steady`) jest poprawny; budynek ze wszystkimi polami ustawionymi poprawnie też; ujemna załoga, ujemne zużycie i ujemna produkcja energii, ujemna premia do pojemności, poziom 0, 3 i −1, poziom 2 bez kosztu ulepszenia, poziom 1 z kosztem ulepszenia, ilość 0 w koszcie ulepszenia, surowiec spoza bazy w koszcie ulepszenia i wymagane złoże spoza bazy dają po jednym problemie; źródło `Solar` albo `Wind` przy produkcji 0 daje problem, a przy produkcji większej od 0 nie; ujemna liczba miejsc produkcji na poziomie 1 albo 2, miejsca na poziomie 2 przy poziomie maksymalnym 1, mniej miejsc na poziomie 2 niż na 1 i miejsca tylko na poziomie 2 dają po jednym problemie, a 1 i 2 miejsca albo 1 miejsce przy poziomie maksymalnym 1 są poprawne; budynek bez miejsc nie ma kolejki, a z miejscami ma; `GetProductionSlots` zwraca liczbę miejsc dla poziomu 1 i 2, a dla innego poziomu zgłasza błąd.
- `MapLayoutTests` (17): pusty układ, poprawny układ i prostokąt dotykający dalekiego narożnika siatki nie dają problemów; prostokąt o szerokości albo wysokości 0, wystający poza dalszą krawędź, zaczynający się w ujemnym wierszu, złoże bez rodzaju, złoże spoza bazy danych, przeszkoda na złożu i dwa nachodzące na siebie złoża dają po jednym problemie; prostokąt poza siatką nie jest dodatkowo zgłaszany jako nachodzący; brak bazy danych albo ustawień siatki jest błędem programisty; podmiana przeszkód zastępuje całą listę, późniejsze zmiany przekazanej listy nie trafiają do układu, a brak listy jest błędem programisty.
- `ProjectSetupTests` (5 dla tego dokumentu): prawdziwy plik `GameDatabase.asset` z projektu istnieje, nie ma problemów i zawiera co najmniej jeden budynek, jeden przepis i jedno złoże; prawdziwy `MapLayout.asset` nie ma problemów dla tej bazy danych i siatki. Popsute dane wychodzą więc na jaw w testach, nawet bez wciskania Play.

Sprawdzenie ręczne:

1. Otwórz `Main.unity` i wciśnij Play. Konsola jest pusta, a klawisze 1–6 wybierają silos, budynek mieszkalny, fabrykę, wiertnicę, panel słoneczny i turbinę wiatrową.
2. Zaznacz `Assets/_Project/Data/Buildings/Silo.asset` i zmień identyfikator na `factory`. Wciśnij Play: konsola pokaże błąd z opisem problemu, a gra nie wystartuje. Przywróć `silo`.
3. Zaznacz `Assets/_Project/Data/Buildings/Factory.asset` i obejrzyj w Inspectorze grupy pól „Crew and energy”, „Production”, „Upgrade” i „Where it may stand”. Suwak Max Level pozwala wybrać tylko 1 albo 2.
4. W tym samym pliku ustaw Max Level na 1 (koszt ulepszenia zostaje). Wciśnij Play: konsola pokaże „Building 'Factory': the max level is 1, so it cannot be upgraded, but it has an upgrade cost.” Przywróć 2.
5. Zaznacz `Assets/_Project/Data/Recipes/Steel.asset` i ustaw Duration Seconds na 0. Wciśnij Play: konsola pokaże problem z czasem trwania. Przywróć 10.
6. Zaznacz `GameDatabase.asset` i obejrzyj wszystkie cztery listy w Inspectorze.
7. Zaznacz `MapLayout.asset` i w pierwszej przeszkodzie ustaw X na 47. Wciśnij Play: konsola pokaże „Obstacle 1: the rectangle from column 47, row 2, 3 × 2 cells, reaches outside the 48 × 48 grid.”, a gra nie wystartuje. Przywróć 21.

## Pytania, które mogą paść

**Gdzie projektant zmieni koszt budynku?** W pliku tego budynku w `Assets/_Project/Data/Buildings/`, w Inspectorze, na liście Build Cost. Koszt ulepszenia jest na liście Upgrade Cost w tym samym pliku. Kod się nie zmienia.

**Jak dodać nowy surowiec?** **Create > Colony > Resource Definition** w folderze `ResourceTypes`, uzupełnić identyfikator, nazwę i kategorię, a potem dopisać go do listy surowców w `GameDatabase.asset`. Jeśli zapomnimy o ostatnim kroku, a jakiś budynek go użyje, sprawdzanie danych to wykaże. Przepis i złoże dodaje się tak samo, z własnym menu i własną listą.

**Po co identyfikator tekstowy, skoro Unity samo łączy pliki?** Odwołania Unity działają wewnątrz edytora i gry. Plik zapisu gry jest jednak zwykłym tekstem poza Unity i musi wskazać budynek albo przepis czymś trwałym i czytelnym. Identyfikator się nie zmienia, nawet gdy zmienimy nazwę wyświetlaną albo nazwę pliku.

**Dlaczego koszty są liczbami całkowitymi?** Koszt budowy to sztuki materiału, a liczby całkowite są dokładne. Nie ma ryzyka, że po wielu operacjach w magazynie zostanie 9,9999 żelaza.

**Dlaczego energia na sekundę jest liczbą całkowitą, a czas przepisu nie?** Energia trafia do magazynu, który liczy w całych jednostkach, więc ułamki trzeba by gdzieś zaokrąglać. Ułamki i tak się pojawiają (turbina przy połowie siły wiatru daje 1,5 jednostki na sekundę), ale bilans energii liczy je dokładnie w cząstkach (zob. 09), a dane zostają w liczbach całkowitych. Czas przepisu nie trafia do magazynu; kolejka produkcji zamienia go na liczbę ticków (np. 2,5 s to 25 ticków, zob. 10).

**Po co sprawdzać, że czas przepisu jest skończoną liczbą?** Liczba zmiennoprzecinkowa może mieć specjalne wartości „nieskończoność” i „nie liczba”. Przepis z takim czasem nigdy by się nie skończył albo zepsułby obliczenia, więc sprawdzanie je odrzuca.

**Co się stanie, jeśli ktoś popełni błąd w danych?** Gra nie wystartuje, a konsola wypisze każdy problem jednym zdaniem z nazwą pliku albo numerem pozycji na liście. Ten sam błąd zgłosi też test projektu.

**Dlaczego gra w ogóle nie startuje, zamiast pominąć błędny budynek?** Gra z częściowo błędnymi danymi mogłaby działać pozornie dobrze, a błąd ujawniłby się później, na przykład przy wczytaniu zapisu. Zatrzymanie od razu jest bezpieczniejsze i szybciej prowadzi do poprawki.

**Dlaczego `ResourceAmount` jest strukturą, której pola nie są tylko do odczytu?** Unity zapisuje i wczytuje tylko pola, które wolno mu zmieniać. Pola są jednak prywatne, więc reszta kodu może je wyłącznie odczytać.

**Kiedy koszt jest naprawdę pobierany?** W chwili postawienia budynku, dokładnie raz (zob. 05). Budynek staje tylko wtedy, gdy w magazynie (zob. 07) wystarczy wszystkich surowców z listy. Koszt ulepszenia nie jest jeszcze nigdzie pobierany, bo ulepszania jeszcze nie ma.

**Czy złoże w danych to miejsce na mapie?** Nie. Plik złoża opisuje rodzaj złoża (np. „złoże żelaza daje żelazo”). Miejsca złóż na mapie zapisuje układ mapy (`MapLayout.asset`): każda pozycja wskazuje rodzaj złoża i prostokąt komórek. Czy wiertnica stoi na złożu, sprawdza reguła stawiania (zob. 05).

**Dlaczego układ mapy jest osobnym plikiem, a nie częścią bazy danych gry?** Baza danych opisuje rodzaje rzeczy, które istnieją w grze. Układ mapy opisuje jedno konkretne miejsce: gdzie co leży na tej mapie. Druga mapa miałaby drugi plik układu, a bazę danych tę samą.

**Czy załoga i energia mogą być inne na poziomie 2?** Na razie nie: budynek ma jedną wartość każdej z tych liczb. GDD mówi, że ulepszenie zwiększa wydajność, ale nie podaje jak. Zdecydujemy to razem z regułą ulepszania.
