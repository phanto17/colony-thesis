# 07 · Magazyn globalny

**W jednym zdaniu:** wszystkie surowce kolonii leżą w jednym wspólnym magazynie, w którym każdy surowiec ma własną pojemność; magazyn przyjmuje tylko tyle, ile się zmieści, i wydaje koszt w całości albo wcale.

**Stan:** magazyn powstaje przy starcie gry i dostaje zapas startowy. Nic jeszcze z niego nie pobiera: stawianie budynków zacznie płacić z magazynu w zadaniu T04, a pasek z surowcami (HUD) pokaże jego zawartość w zadaniu T10.

## Po co nam to

W naszej grze nie ma transportu między budynkami (GDD, rozdział 7). Wiertło wydobywa żelazo, a żelazo od razu jest dostępne dla każdej budowy i każdej fabryki. Potrzebujemy więc jednego miejsca, które wie, ile czego kolonia ma, i pilnuje trzech zasad:

- nie można mieć więcej, niż mieści magazyn;
- nie można wydać czegoś, czego nie ma;
- budowa nie może zabrać połowy kosztu i utknąć, bo zabrakło drugiego surowca.

Z magazynu będą korzystać prawie wszystkie systemy: stawianie budynków (koszty), produkcja (materiały i wyroby), energia (zapas na noc) i koloniści (codzienna żywność i woda). Dlatego musi działać pewnie i być dobrze przetestowany.

## Jak to działa

1. **Jedna pula.** Magazyn zna wszystkie surowce z bazy danych gry (zob. 06) i dla każdego pamięta jedną liczbę całkowitą: ile sztuk leży w magazynie. Na początku wszystkie są zerami.
2. **Pojemność surowca.** Każdy surowiec ma własną pojemność, niezależną od innych. Przykład: żelazo mieści się do 500 sztuk, a stal do 400. Pełny magazyn żelaza nie zabiera miejsca stali. Silos (zadanie T03b) zwiększy pojemność każdego przedmiotu (kategoria `Item`, zob. 06) o tę samą stałą wartość.
3. **Dodawanie.** `Add(surowiec, ilość)` wkłada tyle, ile mieści się w wolnym miejscu tego surowca, i zwraca nadmiar, czyli sztuki, które się nie zmieściły. Przykład: w magazynie jest 180 wody na 200 miejsc, dodajemy 25, więc wchodzi 20, a `Add` zwraca 5. Co zrobić z nadmiarem (zmarnować go czy wstrzymać produkcję), zdecyduje produkcja w zadaniu T06.
4. **Sprawdzanie kosztu.** `CanAfford(koszt)` odpowiada, czy w magazynie jest każdy surowiec z listy w wymaganej ilości. Niczego nie zmienia, więc stawianie budynków będzie mogło pytać o to w każdej klatce, żeby pokolorować podgląd.
5. **Wydawanie „wszystko albo nic”.** `TryRemove(koszt)` najpierw sprawdza całą listę. Jeśli czegokolwiek brakuje, zwraca `false` i niczego nie zabiera. Jeśli wszystko jest, zabiera każdą pozycję i zwraca `true`. Przykład: fabryka kosztuje 30 żelaza i 10 stali, a mamy 100 żelaza i 4 stali. `TryRemove` zwraca `false`, a w magazynie dalej jest 100 żelaza.
6. **Zdarzenie po każdej zmianie.** Gdy ilość jakiegoś surowca naprawdę się zmieni, magazyn wysyła przez szynę zdarzeń (zob. 03) komunikat `StoredAmountChanged`: który surowiec i ile go teraz jest. HUD będzie go słuchał i odświeżał tylko zmieniony surowiec, zamiast sprawdzać magazyn w każdej klatce. Gdy nic się nie zmieniło (np. dodano 0 albo surowiec już jest pełny), komunikatu nie ma.
7. **Ustawienia i zapas startowy.** Plik `StorageSettings.asset` zawiera dwie listy: pojemność każdego surowca oraz zapas startowy, czyli surowce na początek nowej gry. `GameBootstrap` (zob. 04) tworzy magazyn i wywołuje `AddStartingStock()`. Przy wczytaniu zapisu zapas startowy nie jest dodawany, bo zawartość magazynu przychodzi z zapisu.
8. **Sprawdzanie ustawień.** `StorageSettings.Validate()` działa jak sprawdzanie bazy danych gry (zob. 06): zwraca listę problemów, po jednym zdaniu na problem. Każdy surowiec z bazy danych musi mieć pojemność co najmniej 1, żadna pozycja nie może się powtarzać, a zapas startowy każdego surowca musi zmieścić się w jego pojemności. `GameBootstrap` sprawdza to razem z bazą danych gry i przy błędach nie uruchamia gry.
9. **Stan do zapisu gry.** `CaptureState()` zwraca listę surowców, których jest więcej niż zero, z ich ilościami (`GlobalStorageState`). `Restore(stan)` robi odwrotnie: najpierw sprawdza cały stan (nieznany surowiec, ujemna ilość albo ten sam surowiec dwa razy to błąd i nic się nie zmienia), a potem zastępuje całą zawartość magazynu. Zamiana tych danych na plik zapisu powstanie w zadaniu T08.
10. **Więcej niż pojemność po wczytaniu.** Jeśli zapis ma więcej danego surowca, niż obecnie mieści magazyn (np. projektant zmniejszył pojemność), `Restore` zostawia zapisaną ilość. Gracz niczego nie traci, a `Add` po prostu nie przyjmie więcej tego surowca, dopóki jego ilość nie spadnie poniżej pojemności.
11. **Błędy programisty.** Nieznany surowiec, ujemna ilość albo ten sam surowiec dwa razy w jednym koszcie oznaczają błąd w kodzie, a nie sytuację w grze. Wtedy magazyn rzuca wyjątek z opisem, zamiast po cichu zgadywać, co miało się stać. Natomiast „za mało surowców” to zwykła sytuacja w grze, więc `TryRemove` zwraca wtedy `false`.

### Wartości zastępcze

Pojemność: żelazo 500, stal 400, żywność 200, woda 200, energia 1000. Zapas startowy: 100 żelaza, 20 stali, 50 żywności, 50 wody, 0 energii. Przy obecnych kosztach (zob. 06) wystarcza to na kilka budynków, potem surowców zabraknie, co przyda się do sprawdzenia T04. Wszystkie liczby są w `StorageSettings.asset` i można je zmienić w Inspectorze bez programisty.

### Najważniejsze klasy

| Klasa | Zadanie |
| --- | --- |
| `GlobalStorage` | Magazyn: `GetAmount`, `GetCapacity`, `GetFreeSpace`, `CanAfford`, `TryRemove`, `Add`, `AddStartingStock`, `CaptureState`, `Restore`. Zwykła klasa C#, bez Unity. |
| `StoredAmountChanged` | Komunikat szyny zdarzeń: surowiec i jego nowa ilość. |
| `GlobalStorageState` | Zawartość magazynu w jednej chwili, do zapisu gry. |
| `StorageSettings` | Plik danych: pojemność każdego surowca i zapas startowy, oraz `Validate()`. **Create > Colony > Storage Settings**. |
| `ResourceAmountListCheck` | Wspólne sprawdzanie list „surowiec i ilość” dla kosztów budowy, pojemności i zapasu startowego. |
| `GameBootstrap` | Sprawdza ustawienia magazynu razem z bazą danych gry, tworzy magazyn i dodaje zapas startowy. |

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| Jedna wspólna pojemność na kategorię (np. 500 na wszystkie przedmioty razem) | Rozważaliśmy to najpierw. Wtedy dużo żelaza zabierałoby miejsce stali i gracz musiałby pilnować proporcji. Zespół wybrał osobny limit dla każdego surowca: jest czytelniejszy na pasku surowców i łatwiej go balansować. |
| Pojemność zapisana w pliku każdego surowca (`ResourceDefinition`) | Też by działało, ale wszystkie liczby magazynu są teraz w jednym pliku, `StorageSettings.asset`, więc projektant zmienia je w jednym miejscu. |
| Osobne magazyny w budynkach i transport | GDD wprost wyklucza transport. Kosztowałoby to dużo pracy (ścieżki, pojazdy) przy niewielkim zysku dla gry ekonomicznej. |
| Wydawanie koszt po koszcie, bez sprawdzenia całości | Przy braku drugiego surowca pierwszy byłby już zabrany. Trzeba by go oddawać, a łatwo przy tym o błąd. „Wszystko albo nic” wyklucza ten problem. |
| Wyjątek, gdy brakuje surowców | Brak surowców to normalna sytuacja w grze, nie błąd. Wyjątki zostawiamy na błędy w kodzie; na sytuacje w grze odpowiadamy wynikiem (`false`). |
| HUD sprawdza magazyn w każdej klatce | Działałoby, ale byłoby niepotrzebną pracą co klatkę. Komunikat przychodzi tylko wtedy, gdy coś się zmieni. |
| Liczby zmiennoprzecinkowe (np. 9,5 wody) | Liczby całkowite są dokładne, a sztuki materiału i tak są całe. Energia produkowana co tick może później wymagać ułamków; zdecydujemy o tym w zadaniu T05. |
| Przycinanie do pojemności przy wczytaniu | Gracz po cichu straciłby surowce. Zostawiamy zapisane ilości i po prostu nie przyjmujemy więcej. |
| **Jedna pula, osobna pojemność każdego surowca, wydawanie „wszystko albo nic”, komunikaty o zmianach (wybrane)** | Proste zasady, zgodne z GDD, łatwe do przetestowania i do wyjaśnienia graczowi. |

## Gdzie to jest w projekcie

- `Assets/_Project/Scripts/Economy/`: `GlobalStorage`, `StoredAmountChanged`, `GlobalStorageState`.
- `Assets/_Project/Scripts/Data/`: `StorageSettings`, `ResourceAmountListCheck`.
- `Assets/_Project/Data/StorageSettings.asset`: pojemności i zapas startowy, przypisane do `Game Bootstrap` w `Main.unity`.
- `Assets/_Project/Scripts/Game/GameBootstrap.cs`: tworzy magazyn.
- `Assets/_Project/Tests/EditMode/Economy/GlobalStorageTests.cs`, `Assets/_Project/Tests/EditMode/Data/StorageSettingsTests.cs`, `Assets/_Project/Tests/EditMode/Project/ProjectSetupTests.cs`: testy.

## Skąd wiemy, że działa

Testy Edit Mode (**Window > General > Test Runner > EditMode**), 60 dla tego dokumentu (221 w całym projekcie):

- `GlobalStorageTests` (42): nowy magazyn jest pusty; magazyn nie powstanie, gdy surowiec nie ma pojemności; dodawanie z wolnym miejscem, dokładnie do pojemności i ponad nią (nadmiar wraca); pełne żelazo nie blokuje stali; wolne miejsce to pojemność minus ilość; `CanAfford` przy nadmiarze, dokładnie wystarczającej ilości, braku jednej sztuki i pustym koszcie; `TryRemove` zabiera wszystko albo nic i wtedy nie wysyła komunikatów; komunikat ma właściwy surowiec i nową ilość, a dodanie 0 lub do pełnego surowca nie wysyła żadnego; zapas startowy; zapis i wczytanie dają te same ilości; wczytanie ponad pojemność zostawia ilość; błędne dane (nieznany surowiec, ujemna ilość, powtórzony surowiec, brak argumentu) rzucają wyjątek i niczego nie zmieniają.
- `StorageSettingsTests` (17): każdy surowiec ma własną pojemność; brak pojemności i brak surowca rzucają wyjątek; poprawne dane nie dają problemów; surowiec bez pojemności, pojemność 0 i ujemna, powtórzona pojemność, pozycja zapasu bez surowca, surowiec spoza bazy, powtórzony surowiec w zapasie, ilość 0 i zapas większy niż pojemność dają po jednym problemie; zapas równy pojemności jest poprawny.
- `ProjectSetupTests.StorageSettingsAsset_ProjectData_IsValidForTheGameDatabase`: prawdziwy plik `StorageSettings.asset` istnieje i pasuje do bazy danych gry.

Sprawdzenie ręczne:

1. Otwórz `Main.unity` i wciśnij Play. Konsola jest pusta. Zawartości magazynu nie widać, dopóki nie powstanie HUD (T10).
2. Zaznacz `Assets/_Project/Data/StorageSettings.asset` i na liście Capacity Array ustaw wodzie (Water) 10. Wciśnij Play: konsola pokaże błąd „the starting stock holds 50 'Water', more than its capacity of 10”, a gra nie wystartuje. Przywróć 200.
3. Przeczytaj test `TryRemove_OneResourceShort_ReturnsFalseAndRemovesNothing` w `GlobalStorageTests.cs`: pokazuje zasadę „wszystko albo nic” na liczbach.

## Pytania, które mogą paść

**Dlaczego magazyn jest jeden dla całej kolonii?** Tak zakłada projekt gry (GDD, rozdział 7): nie ma transportu, a gracz zarządza ekonomią, nie logistyką. Jedna pula jest też łatwa do pokazania na pasku surowców.

**Dlaczego każdy surowiec ma osobną pojemność, a nie jedną wspólną na przedmioty?** Taką decyzję podjął zespół (1 grudnia 2026). Gracz widzi przy każdym surowcu jego własny limit, a zapełnienie jednego nie blokuje innych. Silos zwiększy limit każdego przedmiotu.

**Co się dzieje, gdy surowiec jest pełny?** `Add` przyjmuje tyle, ile się zmieści, i zwraca resztę. Nic nie znika po cichu: ten, kto dodaje, wie, ile się nie zmieściło. Co zrobi z nadmiarem fabryka albo wiertło, zdecydujemy przy produkcji (T06).

**Dlaczego budowa nie może zabrać części kosztu?** Bo wtedy przy braku drugiego surowca kolonia straciłaby pierwszy bez budynku. `TryRemove` sprawdza całą listę, zanim cokolwiek zabierze.

**Skąd HUD będzie wiedział, że coś się zmieniło?** Z komunikatu `StoredAmountChanged` na szynie zdarzeń. Magazyn nie wie, że HUD istnieje; to HUD go słucha. Dzięki temu logika gry nie zależy od interfejsu.

**Dlaczego magazyn nie jest systemem tickowanym?** Sam z siebie nic nie robi w czasie. Zmieniają go inne systemy: produkcja, energia, koloniści i budowanie. Dlatego to zwykła klasa, którą te systemy dostaną od `GameBootstrap`.

**Gdzie projektant zmieni pojemność albo zapas startowy?** W `Assets/_Project/Data/StorageSettings.asset`, w Inspectorze, na listach Capacity Array i Starting Stock Array. Nowy surowiec trzeba tam dopisać z pojemnością; jeśli ktoś zapomni, gra wypisze błąd i nie wystartuje, a test projektu też to zgłosi.

**Jak magazyn trafi do zapisu gry?** `CaptureState()` zwraca listę „surowiec i ilość”, a `Restore()` ją przywraca. Zadanie T08 zamieni surowce na identyfikatory (zob. 06) i zapisze je do pliku.

**Dlaczego przy wczytaniu nie przycinamy ilości do pojemności?** Gracz straciłby surowce bez ostrzeżenia, np. po zmianie pojemności w nowej wersji gry albo po rozebraniu silosu. Lepiej zostawić zapisane ilości i nie przyjmować więcej, dopóki nie zrobi się miejsce.
