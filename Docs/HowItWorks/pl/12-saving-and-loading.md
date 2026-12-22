# 12 · Zapis i wczytywanie gry

**W jednym zdaniu:** klawisz F5 zapisuje całą kolonię (czas, magazyn, budynki z kolejkami produkcji, zasilanie i kolonistów) do jednego pliku tekstowego JSON, a F9 wczytuje ją z powrotem; wczytanie udaje się w całości albo niczego nie zmienia.

**Stan:** prototyp. Jest jeden plik zapisu i dwa klawisze: szybki zapis (F5) i szybkie wczytanie (F9). Nie ma jeszcze zapisu automatycznego, menu z listą zapisów ani kilku miejsc na zapis; to późniejsze zadania (decyzja z 5 grudnia 2026). Pauza i prędkość gry nie są zapisywane.

## Po co nam to

GDD (rozdział 16) mówi, że stan gry można zapisać i wczytać. Gra ekonomiczna trwa godzinami, więc gracz musi móc przerwać i wrócić. Zapis przydaje się też zespołowi: można zapisać ciekawą sytuację (np. kolonię tuż przed głodem) i wracać do niej przy testach.

Od zadania T03 każdy system umie skopiować swój stan i go odtworzyć (stan do zapisu gry, zob. 05, 07, 09, 10, 11). Brakowało części, która:

- zbiera stany wszystkich systemów w jedną całość;
- zamienia je na tekst, który da się zapisać na dysku i odczytać po zamknięciu gry;
- przy wczytaniu sprawdza, czy plik pasuje do naszej gry, i nie zostawia kolonii „wczytanej do połowy”;
- nie psuje starego zapisu, gdy gra przerwie się w trakcie zapisywania.

## Jak to działa

1. **Migawka kolonii.** `ColonySaver.Capture()` prosi każdy system o jego stan do zapisu gry i składa je w jedną migawkę kolonii (`ColonySnapshot`): liczbę ticków od startu gry (z niej wynika dzień i godzina, zob. 03), zawartość magazynu, listę budynków z poziomami, kolejkami produkcji i cyklami wydobycia, stan zasilania oraz liczbę kolonistów i to, czy kolonia przegrała. Migawka trzyma obiekty gry, np. plik danych budynku, a nie tekst.
2. **Identyfikatory zamiast odwołań.** W grze budynek wskazuje swój plik danych (zasób Unity). Takiego wskazania nie da się zapisać w zwykłym pliku tekstowym poza Unity. Dlatego `SaveFileConverter` zamienia każdy surowiec, budynek i przepis na jego identyfikator (zob. 06), np. `silo` albo `steel`. Przy wczytaniu robi odwrotnie: szuka identyfikatora w bazie danych gry. Nieznany identyfikator, np. budynek usunięty z gry po zapisaniu, to błąd z dokładnym miejscem, np. „Saved building 3: unknown building 'x'”.
3. **Tekst JSON.** Zamieniona migawka (`SaveFile`) jest zapisywana jako tekst w formacie JSON przez `JsonUtility`, narzędzie wbudowane w Unity. Zamiana danych na tekst i z powrotem to serializacja. Tekst jest wcięty, więc każdy w zespole może otworzyć plik i przeczytać, co zapisano. Fragment z jednym silosem:

   ```json
   "_buildingArray": [
       {
           "_buildingId": "silo",
           "_column": 9,
           "_row": 2,
           "_level": 1,
           "_hasProduction": false,
           "_production": {
               "_orderArray": [],
               "_slotArray": []
           },
           "_hasMining": false,
           "_mining": {
               "_ticksDone": 0,
               "_ticksNeeded": 0
           }
       }
   ],
   ```

4. **Wersja formatu.** Na początku pliku jest numer wersji formatu (`_formatVersion`, teraz 3). Gra czyta tylko pliki tej wersji. Plik pusty, niebędący JSON-em albo z innym numerem jest odrzucany z wyjaśnieniem, np. „The save file has format version 2; this game reads version 3”. Numer podnosimy zawsze, gdy stare pliki zostałyby źle odczytane. Dzieje się tak, gdy zmienia się układ pliku, ale też wtedy, gdy te same liczby zaczynają znaczyć coś innego. Wersja 2 pojawiła się 2026-12-07 razem z dopasowaniem siatki do mapy (zob. 05): numer komórki ze starej siatki 100 × 100 wskazuje na siatce 48 × 48 inne miejsce albo żadne. Wersja 3 pojawiła się 2026-12-22 razem z wydobyciem (zob. 15): wiertnica ma teraz w pliku swój cykl wydobycia, a w starszych plikach go nie ma.
5. **Ograniczenia `JsonUtility`.** To narzędzie nie umie zapisać „braku obiektu” ani „braku tekstu”. Dlatego budynek bez kolejki produkcji ma w pliku znacznik `_hasProduction: false`, budynek bez cyklu wydobycia znacznik `_hasMining: false`, a wolne miejsce produkcji ma pusty identyfikator przepisu. Klasy pliku same zamieniają to z powrotem na „brak kolejki” i „wolne miejsce”, więc reszta kodu tego nie widzi.
6. **Zapis na dysk bez ryzyka.** `SaveFileStore` najpierw zapisuje nowy tekst do pliku tymczasowego obok (`colony-save.json.tmp`), a dopiero potem jednym krokiem podmienia nim stary plik. Gdyby gra przerwała się w trakcie pisania, stary zapis zostaje cały. Plik leży w folderze danych gry (`Application.persistentDataPath`); na Windowsie to `%USERPROFILE%\AppData\LocalLow\DefaultCompany\colony-thesis\colony-save.json`.
7. **Wczytanie: najpierw sprawdzenie pliku.** Jeśli żadna gra nie została jeszcze zapisana, HUD pokazuje „No saved game yet” i nic więcej się nie dzieje: wciśnięcie F9 przed pierwszym F5 to zwykła sytuacja, więc jest odpowiedzią (`TryRead` zwraca fałsz), a nie błędem. W przeciwnym razie F9 czyta tekst z dysku, sprawdza wersję, sprawdza, czy są wszystkie części (czas, magazyn, budynki, zasilanie, koloniści), i zamienia identyfikatory z powrotem na obiekty gry. Każdy błąd na tym etapie kończy wczytanie, zanim cokolwiek w grze się zmieni.
8. **Wczytanie: kolejność systemów.** `ColonySaver.Apply(migawka)` odtwarza systemy w stałej kolejności: najpierw czas (`Simulation.Restore`, bez wywołania zdarzeń dnia, zob. 03), potem budynki, potem magazyn, zasilanie i kolonistów. Budynki idą przed magazynem i zasilaniem, bo ich zamiana zmienia pojemność magazynu (silosy, zob. 07) i sumy produkcji i zużycia energii (zob. 09). Zapisane ilości i stan zasilania kładziemy na kolonię, którą tworzą już wczytane budynki.
9. **Wczytanie w całości albo wcale.** Każdy system sam sprawdza swoją część (np. czy budynki nie nachodzą na siebie, zob. 05, albo czy liczba kolonistów nie jest ujemna, zob. 11). Jeśli któryś odrzuci swoją część, gdy wcześniejsze systemy są już podmienione, `ColonySaver` przywraca migawkę zrobioną tuż przed wczytaniem. To wycofanie wczytania: gracz dalej gra tą samą kolonią, co przed naciśnięciem F9, a HUD pokazuje powód.
10. **Po wczytaniu.** Pauza i prędkość nie są w pliku. Jeśli wczytana kolonia przegrała, czas zostaje zatrzymany i widać „Colony lost”. W przeciwnym razie czas rusza, nawet jeśli przed wczytaniem gra stała po przegranej albo gracz włączył pauzę (decyzja z 5 grudnia 2026). Wybrana prędkość zostaje taka jak przed wczytaniem. HUD sam odświeża liczby, bo każdy system po odtworzeniu wysyła swoje komunikaty (np. `StoredAmountChanged`, `ColonistCountChanged`), a widok budynków dostaje zdarzenia o usuniętych i postawionych budynkach.
11. **Co widzi gracz.** Pod kolonistami w HUD na 4 sekundy pojawia się krótki napis: „Game saved”, „Game loaded”, „Could not save: …” albo „Could not load: …” z powodem. Ten sam powód trafia do konsoli Unity jako ostrzeżenie.

### Co jest w pliku, a czego nie ma

| W pliku | Poza plikiem i dlaczego |
| --- | --- |
| Liczba ticków od startu gry | Dzień i godzina, bo wynikają z liczby ticków. |
| Zawartość magazynu (identyfikator surowca i ilość) | Pojemność magazynu i premie silosów, bo wynikają z danych i postawionych budynków. |
| Budynki: identyfikator, komórka narożnika, poziom, kolejka produkcji (zlecenia i miejsca z postępem w tickach), cykl wydobycia wiertnicy (ticki zrobione i potrzebne) | Zajęte komórki, bo wynikają z obrysu budynku. Przeszkody i złoża, bo pochodzą z układu mapy w danych (zob. 05). |
| Zasilanie: czy kolonia je ma i reszta cząstek energii | Sumy produkcji i zużycia energii, bo wracają razem z budynkami. |
| Koloniści: liczba i to, czy kolonia przegrała | Ustawienia populacji (porcje, liczba startowa), bo są w danych. |
| Numer wersji formatu | Pauza i prędkość gry (decyzja z T00b). Położenie kamery. |

### Najważniejsze klasy

Wszystkie są w `Colony.Persistence`, chyba że napisano inaczej.

| Klasa | Zadanie |
| --- | --- |
| `ColonySnapshot` | Migawka kolonii: liczba ticków i stany do zapisu gry wszystkich systemów. Nie wie nic o plikach. |
| `ColonySaver` | `Capture()` robi migawkę całej kolonii, `Apply(migawka)` ją odtwarza w stałej kolejności i przy błędzie wycofuje wczytanie. |
| `SaveFileConverter` | Zamienia migawkę na tekst JSON i z powrotem (`ToJson`, `FromJson`); zamienia obiekty gry na identyfikatory i szuka ich w bazie danych gry. |
| `SaveFile` i klasy `Saved…` (`SavedBuilding`, `SavedProductionQueue`, `SavedProductionOrder`, `SavedProductionSlot`, `SavedResourceAmount`, `SavedPower`, `SavedPopulation`) | Kształt pliku zapisu. Nazwy ich pól to klucze w pliku JSON. Widoczne tylko wewnątrz `Colony.Persistence`. |
| `SaveFileJson` | Zapisuje `SaveFile` jako JSON i czyta go z powrotem, sprawdzając wersję formatu. |
| `SaveFileStore` | Jeden plik zapisu na dysku: zapis przez plik tymczasowy, odczyt (`TryRead`), który odpowiada „nie”, gdy pliku jeszcze nie ma, a zgłasza jasny błąd, gdy plik jest, ale nie da się go odczytać. |
| `SaveFileException` | Jeden rodzaj błędu „tego zapisu nie da się użyć” z czytelnym powodem. Gra łapie właśnie ten błąd i pokazuje powód w HUD. |
| `PrototypeControls` (w `Colony.Game`) | Klawisze F5 i F9. |
| `GameBootstrap` (w `Colony.Game`) | Tworzy `ColonySaver`, `SaveFileConverter` i `SaveFileStore`, obsługuje F5 i F9, po wczytaniu włącza albo wyłącza pauzę. |
| `HudView`, `HudText` (w `Colony.UI`) | Napis o zapisie albo wczytaniu i odświeżenie „Colony lost” po wczytaniu (zob. 08). |

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| Zapis automatyczny co dzień albo tylko zapis automatyczny | Zespół wybrał na początek jeden zapis ręczny (5 grudnia 2026). Zapis automatyczny łatwo dodać później: wywoła ten sam `ColonySaver` i `SaveFileStore` z innym plikiem. |
| Biblioteka Newtonsoft Json.NET | Umie więcej (słowniki, brak obiektu, dziedziczenie), ale jest w projekcie tylko jako zależność innego pakietu, więc trzeba by ją dodać do `Packages/manifest.json` i zapisać jako materiał zewnętrzny. Nasze dane są proste, a wbudowane `JsonUtility` wystarcza (decyzja z 5 grudnia 2026). |
| Format binarny | Mniejszy plik, ale nieczytelny dla człowieka i trudniejszy do sprawdzenia przy błędzie. Nasz plik ma kilka kilobajtów, więc rozmiar nie ma znaczenia. |
| Zapis odwołań Unity (GUID pliku) zamiast identyfikatorów | Działają tylko wewnątrz edytora i są nieczytelne (zob. 06). Identyfikator jest krótki i nie zmienia się, gdy zmienimy nazwę pliku. |
| Jedna klasa, która od razu pisze stan każdego systemu do JSON | Mieszałaby reguły gry z formatem pliku. Osobna migawka (obiekty gry) i osobny `SaveFile` (identyfikatory i tekst) pozwalają testować odtwarzanie bez plików, a format pliku zmieniać bez ruszania systemów. |
| Każdy system zapisuje własny plik | Kilka plików mogłoby się rozjechać (np. budynki z innego zapisu niż magazyn). Jeden plik to jedna chwila gry. |
| Wczytanie bez wycofania (każdy system po kolei, przerwanie przy błędzie) | Przy błędzie w połowie zostałaby kolonia złożona z dwóch gier, np. nowe budynki ze starym magazynem. Wycofanie gwarantuje „w całości albo wcale”. |
| Sprawdzenie całego pliku przez jedną klasę przed wczytaniem | Musiałaby powtarzać reguły każdego systemu (nachodzenie budynków, poprawne kolejki), a powtórzone reguły się rozjeżdżają. Każdy system sprawdza swoją część sam, a wycofanie załatwia resztę. |
| Zapis wprost do pliku docelowego | Przerwa w trakcie pisania (awaria, brak prądu) zostawiłaby uszkodzony plik i gracz straciłby też stary zapis. Plik tymczasowy i podmiana chronią stary zapis. |
| **Migawka kolonii, identyfikatory, JSON z numerem wersji, zapis przez plik tymczasowy, wczytanie z wycofaniem (wybrane)** | Proste, czytelne, sprawdzone testami. Każdy krok można wyjaśnić osobno i osobno zmienić. |

## Gdzie to jest w projekcie

- `Assets/_Project/Scripts/Persistence/`: `ColonySnapshot`, `ColonySaver`, `SaveFileConverter`, `SaveFile`, klasy `Saved…`, `SaveFileJson`, `SaveFileStore`, `SaveFileException`.
- `Assets/_Project/Scripts/Game/GameBootstrap.cs`, `PrototypeControls.cs`: klawisze F5 i F9 oraz połączenie z resztą gry.
- `Assets/_Project/Scripts/UI/HudView.cs`, `HudText.cs`, `Assets/_Project/UI/Hud.uxml`, `Hud.uss`: napis o zapisie i wczytaniu (zob. 08).
- `Assets/_Project/Tests/EditMode/Persistence/`: testy i ich pomocnicze klasy (`SaveTestDefinitions`, `SaveTestColony`, `SaveTestSnapshots`).
- Plik zapisu (poza repozytorium): `%USERPROFILE%\AppData\LocalLow\DefaultCompany\colony-thesis\colony-save.json`.

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), 88 dla tego dokumentu (1005 w całym projekcie). Testy budują kolonię z małych danych testowych: pięć surowców, przepis na stal, fabrykę 2 × 2, silos, dom oraz złoże żelaza z wiertnicą 2 × 2.

- `SaveFileConverterTests` (30): migawka zamieniona na plik i z powrotem zachowuje liczbę ticków, ilości w magazynie, budynki z komórkami i poziomami, zlecenia, zajęte i wolne miejsce produkcji, zasilanie i kolonistów; budynek bez kolejki nadal jej nie ma; postęp cyklu wydobycia wiertnicy wraca, a budynek bez złoża nadal nie ma cyklu; nieznany surowiec, budynek, przepis w zleceniu i przepis w miejscu są odrzucane z nazwą i miejscem błędu; ujemna liczba ticków, brak budynków, brak kolonistów i pusty wpis budynku są odrzucane; baza danych z powtórzonym identyfikatorem, brak bazy i brak migawki dają błąd; każda brakująca część i każda pusta pozycja (ilości w magazynie, budynki, zasilanie, koloniści, zlecenie, miejsce produkcji, kolejka bez zleceń albo bez miejsc) jest odrzucana z komunikatem, który ją nazywa.
- `SaveFileJsonTests` (17): przez tekst JSON przechodzą czas, zasilanie, koloniści, magazyn, budynki, kolejka i cykl wydobycia; budynek bez kolejki, budynek bez cyklu wydobycia i wolne miejsce produkcji przetrwają, choć `JsonUtility` nie zapisuje „braku”; brak tekstu (trzy przypadki), tekst niebędący JSON-em, pusty obiekt `{}` i inna wersja formatu są odrzucane, a komunikat podaje obie wersje; pliki w wersji 1, sprzed dopasowania siatki do mapy, i w wersji 2, sprzed wydobycia, też są odrzucane; tekst zapisu obcięty do wersji i czasu jest odrzucany.
- `ColonySaverTests` (21): migawka działającej kolonii (fabryka ze zleceniem 10 stali, silos i dom, dzień i 30 ticków) wczytana do innej kolonii przywraca liczbę ticków i dzień, magazyn, budynki w miejsce starych, premię silosu, kolejkę fabryki, zasilanie i kolonistów; wiertnica postawiona przed zapisem wraca z tym samym postępem cyklu, a potem obie kolonie wydobywają tyle samo; obie kolonie po kolejnym dniu mają te same ilości; cała droga przez tekst JSON daje tę samą kolonię; przegrana kolonia zostaje przegrana; nachodzące budynki i ujemna liczba kolonistów są odrzucane, a kolonia wraca do stanu sprzed wczytania (czas, budynki, magazyn, pojemność, koloniści); brak migawki i brak symulacji dają błąd; liczba ticków spoza ostatniego dnia, który kalendarz potrafi policzyć, jest odrzucana, a kolonia zostaje bez zmian; obiektu zapisującego nie da się utworzyć bez którejś części.
- `SaveFileStoreTests` (11): zapisany tekst wraca przy odczycie; nowy zapis podmienia stary; brakujący folder jest tworzony; po dwóch zapisach w folderze jest tylko plik zapisu, bez pliku tymczasowego; brak pliku daje odpowiedź „nie”, bez błędu; plik zajęty przez inny program i ścieżka folderu, która jest plikiem, dają błąd ze ścieżką; brak tekstu i brak ścieżki (trzy przypadki) dają błąd.
- `ColonySnapshotTests` (5): migawki kolonii nie da się utworzyć z ujemną liczbą ticków ani bez którejś części.
- `HudTextTests` (4 dla tego dokumentu): „Could not save: …” i „Could not load: …” z powodem; brak powodu daje błąd.

Sprawdzenie ręczne:

1. Otwórz `Main.unity` i wciśnij Play. Postaw dwa budynki i zapamiętaj ilości w HUD.
2. Wciśnij F5. Pod kolonistami pojawia się „Game saved” i znika po 4 sekundach.
3. Usuń jeden budynek prawym przyciskiem i postaw inny w innym miejscu. Ilości w HUD się zmieniają.
4. Wciśnij F9. Pojawia się „Game loaded”, budynki i ilości są takie jak w kroku 2, a dzień i godzina cofają się do chwili zapisu.
5. Otwórz plik `%USERPROFILE%\AppData\LocalLow\DefaultCompany\colony-thesis\colony-save.json` w Notatniku. Znajdziesz w nim identyfikatory postawionych budynków i ich komórki.
6. Wyjdź z Play. W pliku zmień `"_formatVersion": 3` na `2` i zapisz. Wciśnij Play i F9: HUD pokazuje „Could not load: The save file has format version 2; this game reads version 3.”, a gra działa dalej. Przywróć `3`.
7. Zmień w pliku identyfikator jednego budynku na `xyz`. W Play wciśnij F9: HUD pokazuje „unknown building 'xyz'”, a kolonia się nie zmienia. Usuń plik, żeby zacząć od czystej gry.
8. Przeczytaj test `Apply_NegativeColonistCount_ThrowsSaveFileExceptionAndPutsBackEarlierParts` w `ColonySaverTests.cs`: pokazuje wycofanie wczytania, gdy błąd wychodzi dopiero przy ostatnim systemie.
9. Usuń plik zapisu i w Play wciśnij F9: HUD pokazuje „No saved game yet”, a gra działa dalej.

## Pytania, które mogą paść

**Dlaczego w pliku są identyfikatory, a nie zasoby Unity?** Plik zapisu to zwykły tekst poza Unity. Zasób Unity można wskazać tylko wewnątrz edytora albo gry. Identyfikator (np. `silo`) jest krótki, czytelny i stały (zob. 06).

**Co się stanie, gdy w nowej wersji gry usuniemy budynek, który jest w czyimś zapisie?** Wczytanie zgłosi „unknown building” z numerem budynku w pliku i niczego nie zmieni. Gra nie zgaduje, co zrobić z nieznanym budynkiem.

**Po co numer wersji formatu?** Żeby gra rozpoznała plik zapisany w innym układzie i odrzuciła go z jasnym komunikatem, zamiast źle go odczytać. Zmiana nazwy pola w klasach pliku wymaga podniesienia tego numeru. Tak samo zmiana znaczenia zapisanych liczb: po dopasowaniu siatki do mapy numer wzrósł z 1 do 2, bo komórki w starych plikach wskazywały inne miejsca. Z 2 do 3 wzrósł razem z wydobyciem, bo wiertnice w starych plikach nie mają cyklu wydobycia.

**Co się dzieje z zapisami sprzed dopasowania siatki do mapy?** Gra odrzuca je z komunikatem o wersji i działa dalej. Nie przeliczamy ich, bo budynki ze starej siatki mogłyby trafić pod góry albo poza nową siatkę (decyzja z 2026-12-07).

**Co to znaczy, że wczytanie jest „w całości albo wcale”?** Jeśli którykolwiek system odrzuci swoją część zapisu, gra przywraca kolonię sprzed naciśnięcia F9. Nigdy nie powstaje kolonia złożona z części dwóch gier.

**Dlaczego przy wczytaniu dni nie są liczone jeszcze raz?** Liczba ticków jest ustawiana bez ogłaszania dni (zob. 03). Utrzymanie za te dni zostało już policzone przed zapisem; drugi raz zabrałoby żywność podwójnie.

**Czy po wczytaniu koszty budynków są pobierane ponownie?** Nie. Gracz zapłacił je przed zapisem, a magazyn wraca z zapisanymi ilościami (zob. 05 i 07).

**Co, jeśli gra się zawiesi w trakcie zapisu?** Nowy tekst trafia najpierw do pliku tymczasowego. Stary plik zostaje podmieniony dopiero, gdy nowy jest cały, więc w najgorszym razie zostaje stary zapis.

**Dlaczego pauza nie jest zapisywana?** Zespół zdecydował tak w T00b: pauza i prędkość to ustawienia gracza w trakcie gry, a nie stan kolonii. Po wczytaniu czas rusza, chyba że kolonia przegrała.

**Dlaczego tylko jeden zapis?** Tak zdecydował zespół na wersję pierwszą (5 grudnia 2026). Kilka miejsc na zapis, menu zapisów i zapis automatyczny to osobne zadania; użyją tych samych klas.
