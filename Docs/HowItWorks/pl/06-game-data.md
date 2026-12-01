# 06 · Dane gry: surowce, koszty budowy i baza danych gry

**W jednym zdaniu:** każdy surowiec i każdy budynek jest opisany w osobnym pliku danych, budynki mają listę kosztów budowy, a baza danych gry zbiera je wszystkie i przed startem gry sprawdza, czy dane są kompletne i spójne.

**Stan:** dane istnieją i są sprawdzane przy każdym starcie gry. Koszty nie są jeszcze pobierane przy stawianiu budynku: magazyn już istnieje (zob. 07), a płacenie z niego doda zadanie T04.

## Po co nam to

Gra ekonomiczna to w dużej części liczby: ile kosztuje budynek, ile mieści magazyn, ile trwa produkcja. Te liczby będą się wielokrotnie zmieniać podczas balansowania gry, więc nie mogą być wpisane w kod. Każda zmiana wymagałaby wtedy programisty i nowej kompilacji.

Gdy danych przybywa, łatwo o pomyłkę: dwa budynki z tym samym identyfikatorem, koszt bez wybranego surowca, pusta pozycja na liście. Taki błąd mógłby wyjść na jaw dopiero po godzinie gry albo przy wczytaniu zapisu. Dlatego wszystkie dane są sprawdzane w jednym miejscu, zanim gra wystartuje.

## Jak to działa

1. **Surowiec.** Wszystko, co kolonia gromadzi w magazynie, to surowiec. Każdy ma swój plik danych (`ResourceDefinition`) z identyfikatorem, nazwą wyświetlaną, kategorią i ikoną (na razie pustą, bo nie ma jeszcze grafik).
2. **Kategoria surowca.** Jest jedną z czterech: przedmioty (`Item`: materiały, części, narzędzia Tools), żywność (`Food`), woda (`Water`) i energia (`Energy`). Kategoria służy regułom, które dotyczą całego rodzaju surowców, np. silos zwiększy pojemność magazynu dla każdego przedmiotu (GDD, rozdział 7). Pojemność ma każdy surowiec osobno (zob. 07).
3. **Surowce zastępcze.** Na potrzeby prototypu istnieje pięć: żelazo (Iron) i stal (Steel) jako przedmioty oraz żywność, woda i energia. Pozostałe materiały z GDD (węgiel, miedź, krzem, ropa, elektronika, plastik, Tools) dojdą razem z produkcją i złożami.
4. **Koszt budowy.** Każdy typ budynku (`BuildingDefinition`) ma, oprócz identyfikatora, nazwy i obrysu (zob. 05), listę kosztów. Jedna pozycja (`ResourceAmount`) to surowiec i liczba całkowita, na przykład „20 żelaza”. Koszty zastępcze: silos 10 żelaza, budynek mieszkalny 20 żelaza i 5 stali, fabryka 30 żelaza i 10 stali.
5. **Baza danych gry.** Jeden plik, `GameDatabase.asset`, zawiera listę wszystkich surowców i wszystkich budynków. Kolejność budynków na liście to kolejność klawiszy wyboru: 1 to silos, 2 budynek mieszkalny, 3 fabryka. Gdy dodajemy nowy budynek, wystarczy dopisać go do tej listy.
6. **Sprawdzanie danych.** `GameDatabase.Validate()` przegląda obie listy i zwraca listę problemów, po jednym zdaniu na problem. Pusta lista oznacza poprawne dane. Sprawdza, czy:
   - na liście nie ma pustej pozycji;
   - każdy surowiec i budynek ma identyfikator i nazwę wyświetlaną;
   - żaden identyfikator nie powtarza się wśród surowców ani wśród budynków (surowiec i budynek mogą mieć ten sam, bo są na osobnych listach);
   - każdy bok obrysu budynku ma co najmniej 1 komórkę;
   - każda pozycja kosztu ma wybrany surowiec, ten surowiec jest w bazie danych, nie powtarza się w tym samym koszcie, a ilość wynosi co najmniej 1.
7. **Sprawdzanie przy starcie.** `GameBootstrap` (zob. 04) sprawdza bazę danych, zanim cokolwiek utworzy. Jeśli są problemy, wypisuje jeden błąd z ich pełną listą i nie uruchamia gry. Przykład, gdy silos dostanie identyfikator fabryki: „Building 'Factory': the id 'factory' is used more than once.”
8. **Identyfikatory.** Identyfikator to krótki, stały tekst, np. `iron` albo `residential-building`. Gracz go nie widzi. Posłuży do zapisu gry: plik zapisu powie „stoi tu `silo`”, a po wczytaniu baza danych znajdzie budynek o tym identyfikatorze.

### Najważniejsze klasy

| Klasa | Zadanie |
| --- | --- |
| `ResourceCategory` | Cztery kategorie surowców: `Item`, `Food`, `Water`, `Energy`. |
| `ResourceDefinition` | Plik danych jednego surowca: identyfikator, nazwa, kategoria, ikona. **Create > Colony > Resource Definition**. |
| `ResourceAmount` | Jedna pozycja listy: surowiec i liczba całkowita. Używana w kosztach budowy, a także w pojemnościach i zapasie startowym magazynu (zob. 07). |
| `BuildingDefinition` | Plik danych jednego typu budynku; teraz także `BuildCost`, lista kosztów. |
| `GameDatabase` | Listy wszystkich surowców i budynków oraz `Validate()`. **Create > Colony > Game Database**. |
| `GameBootstrap` | Przy starcie wywołuje `Validate()` i przekazuje listę budynków do stawiania budynków. |

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| Surowce jako wyliczenie w kodzie (`enum Resource { Iron, Steel }`) | Każdy nowy surowiec wymagałby zmiany kodu. Plik danych może dodać projektant. |
| Koszty wpisane w kodzie budynku | Balansowanie wymagałoby programisty. Nasza zasada: liczby do balansowania gry trzymamy w danych. |
| Zapis gry przez wewnętrzne identyfikatory plików Unity (GUID) | Działają tylko wewnątrz edytora i są nieczytelne (32 znaki szesnastkowe). Nasz identyfikator jest krótki, czytelny i niezależny od nazwy pliku. |
| Folder `Resources` w Unity | Unity traktuje każdy folder o tej nazwie specjalnie: pakuje całą jego zawartość do gotowej gry i pozwala wczytywać pliki po nazwie. Nie potrzebujemy tego, bo baza danych trzyma bezpośrednie odwołania. Dlatego nasz folder nazywa się `ResourceTypes`. |
| Sprawdzanie tylko w Inspectorze (np. najmniejsza wartość pola) | Inspector pilnuje pojedynczego pola, ale nie zauważy powtórzonego identyfikatora w dwóch różnych plikach ani pustej pozycji na liście. |
| Zatrzymanie gry na pierwszym problemie | Poprawianie danych trwałoby dłużej: po każdej poprawce kolejne Play i kolejny błąd. Lista wszystkich problemów naraz jest szybsza. |
| **Pliki danych, jedna baza danych, sprawdzanie przy starcie i w testach (wybrane)** | Projektanci zmieniają liczby bez programisty, a błędne dane wychodzą na jaw od razu, z dokładnym opisem. |

## Gdzie to jest w projekcie

- `Assets/_Project/Scripts/Data/`: `ResourceCategory`, `ResourceDefinition`, `ResourceAmount`, `BuildingDefinition`, `GameDatabase`.
- `Assets/_Project/Data/ResourceTypes/`: pliki surowców (Iron, Steel, Food, Water, Energy).
- `Assets/_Project/Data/Buildings/`: pliki budynków, teraz z kosztami.
- `Assets/_Project/Data/GameDatabase.asset`: baza danych gry, przypisana do `Game Bootstrap` w `Main.unity`.
- `Assets/_Project/Tests/EditMode/Data/GameDatabaseTests.cs` i `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: testy.

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), 23 dla tego dokumentu (161 w całym projekcie):

- `GameDatabaseTests` (22): poprawne dane i pusta baza nie dają problemów; każdy rodzaj błędu z punktu 6 daje dokładnie jeden problem z właściwym opisem (pusta pozycja, pusty identyfikator, w tym sam odstęp i brak wartości, powtórzony identyfikator surowca i budynku, obrys 0 i mniejszy, koszt bez surowca, ilość 0 i ujemna, surowiec spoza bazy, ten sam surowiec dwa razy w jednym koszcie); ilość 1 jest poprawna; ten sam identyfikator surowca i budynku jest dozwolony; ten sam surowiec w kosztach dwóch budynków jest dozwolony; kilka błędów naraz daje kilka opisów.
- `ProjectSetupTests.GameDatabaseAsset_ProjectData_IsValidAndHasBuildings`: prawdziwy plik `GameDatabase.asset` z projektu istnieje, nie ma problemów i zawiera co najmniej jeden budynek. Popsute dane wychodzą więc na jaw w testach, nawet bez wciskania Play.

Sprawdzenie ręczne:

1. Otwórz `Main.unity` i wciśnij Play. Konsola jest pusta, a klawisze 1–3 wybierają silos, budynek mieszkalny i fabrykę.
2. Zaznacz `Assets/_Project/Data/Buildings/Silo.asset` i zmień identyfikator na `factory`. Wciśnij Play: konsola pokaże błąd z opisem problemu, a gra nie wystartuje. Przywróć `silo`.
3. Zaznacz `GameDatabase.asset` i obejrzyj obie listy w Inspectorze.

## Pytania, które mogą paść

**Gdzie projektant zmieni koszt budynku?** W pliku tego budynku w `Assets/_Project/Data/Buildings/`, w Inspectorze, na liście Build Cost. Kod się nie zmienia.

**Jak dodać nowy surowiec?** **Create > Colony > Resource Definition** w folderze `ResourceTypes`, uzupełnić identyfikator, nazwę i kategorię, a potem dopisać go do listy surowców w `GameDatabase.asset`. Jeśli zapomnimy o ostatnim kroku, a jakiś budynek go użyje, sprawdzanie danych to wykaże.

**Po co identyfikator tekstowy, skoro Unity samo łączy pliki?** Odwołania Unity działają wewnątrz edytora i gry. Plik zapisu gry jest jednak zwykłym tekstem poza Unity i musi wskazać budynek czymś trwałym i czytelnym. Identyfikator się nie zmienia, nawet gdy zmienimy nazwę wyświetlaną albo nazwę pliku.

**Dlaczego koszty są liczbami całkowitymi?** Koszt budowy to sztuki materiału, a liczby całkowite są dokładne. Nie ma ryzyka, że po wielu operacjach w magazynie zostanie 9,9999 żelaza.

**Co się stanie, jeśli ktoś popełni błąd w danych?** Gra nie wystartuje, a konsola wypisze każdy problem jednym zdaniem z nazwą pliku albo numerem pozycji na liście. Ten sam błąd zgłosi też test projektu.

**Dlaczego gra w ogóle nie startuje, zamiast pominąć błędny budynek?** Gra z częściowo błędnymi danymi mogłaby działać pozornie dobrze, a błąd ujawniłby się później, na przykład przy wczytaniu zapisu. Zatrzymanie od razu jest bezpieczniejsze i szybciej prowadzi do poprawki.

**Dlaczego `ResourceAmount` jest strukturą, której pola nie są tylko do odczytu?** Unity zapisuje i wczytuje tylko pola, które wolno mu zmieniać. Pola są jednak prywatne, więc reszta kodu może je wyłącznie odczytać.

**Kiedy koszt zostanie naprawdę pobrany?** Magazyn już istnieje (zob. 07); koszt zostanie pobrany, gdy stawianie budynków nauczy się z niego korzystać (T04). Wtedy budynek stanie tylko wtedy, gdy w magazynie wystarczy surowców.
