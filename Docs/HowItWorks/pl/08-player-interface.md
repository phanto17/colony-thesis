# 08 · Interfejs gracza

**W jednym zdaniu:** wszystko, co gracz widzi na ekranie poza samym światem gry (na razie pasek przycisków wyboru budynku u dołu ekranu), jest zbudowane w UI Toolkit, w którym układ elementów opisuje plik UXML, a wygląd plik USS.

**Stan:** prototyp. Jest jeden element: pasek wyboru budynku. Pasek z surowcami, dniem i godziną (HUD) powstanie w zadaniu T10 na tych samych zasadach.

## Po co nam to

Same klawisze 1, 2 i 3 nie wystarczą graczowi: nie widać, który klawisz to który budynek, ile budynek kosztuje ani który jest teraz wybrany. Pasek u dołu ekranu pokazuje to wszystko naraz i pozwala wybrać budynek myszą.

Interfejs będzie rósł (HUD, okna budynków, menu, samouczek), więc od pierwszego elementu potrzebujemy jednego, spójnego sposobu jego budowania: wspólnego skalowania do rozmiaru ekranu, wspólnego wyglądu i jasnej granicy między interfejsem a regułami gry.

## Jak to działa

1. **Układ i wygląd w osobnych plikach.** UI Toolkit działa podobnie do strony internetowej. Plik UXML (`BuildingPicker.uxml`) mówi, *co* jest na ekranie i co w czym leży: element `screen`, który wypełnia cały ekran, a w nim pusty pasek `building-picker`. Plik USS (`BuildingPicker.uss`) mówi, *jak* to wygląda: pasek ma ciemne, lekko przezroczyste tło i leży na środku u dołu, przyciski mają stałą szerokość, a przycisk wybranego budynku zieloną ramkę. Wygląd przypisuje się przez klasy, czyli nazwy nadane elementom, np. `building-button` i `building-button--selected`.
2. **Skalowanie do ekranu.** Plik `ColonyPanelSettings.asset` (Panel Settings) ustawia, jak interfejs dopasowuje się do ekranu. Wybraliśmy **Scale With Screen Size** z rozmiarem odniesienia 1920 × 1080: interfejs jest projektowany dla ekranu Full HD i powiększa się albo zmniejsza razem z oknem gry, więc na każdym ekranie zajmuje tę samą część obrazu. Ten sam plik wskazuje motyw `ColonyRuntimeTheme.tss`, który dołącza domyślny wygląd kontrolek Unity (czcionki, przyciski); nasze pliki USS tylko go uzupełniają.
3. **Wyświetlenie w scenie.** Obiekt `Game UI` ma komponent `UIDocument`, któremu przypisano Panel Settings i plik UXML. Gdy obiekt się włącza, `UIDocument` buduje z pliku UXML drzewo elementów i rysuje je nad obrazem z kamery.
4. **Przyciski z danych.** Pliku UXML nie trzeba zmieniać, gdy dochodzi nowy budynek. `GameBootstrap` przekazuje paskowi listę budynków z bazy danych gry (zob. 06), a `BuildingPickerView` tworzy po jednym przycisku na budynek, w tej samej kolejności, w jakiej klawisze 1, 2, 3 wybierają budynki. Napis na przycisku to numer klawisza, nazwa i koszt, np. „1. Silo” i pod spodem „10 Iron”. Kilka surowców w koszcie oddziela kropka („20 Iron · 5 Steel”), a budynek bez kosztu ma napis „free”.
5. **Kiedy powstają przyciski.** `UIDocument` buduje drzewo elementów dopiero w chwili włączenia, a Unity nie gwarantuje, czy stanie się to przed, czy po starcie `GameBootstrap`. Dlatego `Initialize` tylko zapamiętuje listę budynków, a przyciski powstają w `Start`, który Unity wywołuje dopiero wtedy, gdy wszystkie obiekty sceny są już włączone.
6. **Kliknięcie.** Kliknięcie przycisku wywołuje zdarzenie `OnBuildingPicked` z wybranym budynkiem. Pasek nie pamięta wyboru: nasłuchuje go `BuildingPlacementController` (zob. 05), który zapamiętuje budynek i odsyła paskowi „pokaż ten jako wybrany” (`ShowSelected`). Klawisze 1–3 przechodzą przez tę samą metodę kontrolera, więc klawisz i przycisk zawsze pokazują ten sam budynek. Wybór jest w jednym miejscu, a pasek go tylko pokazuje.
7. **Kliknięcie w pasek nie trafia w świat.** Kontroler w każdej klatce najpierw pyta pasek: „czy wskaźnik jest nad tobą?” (`IsPointerOverBar`). Jeśli tak, chowa podgląd i w tej klatce nie stawia ani nie usuwa budynku. Żeby odpowiedzieć, pasek przelicza pozycję wskaźnika: Input System liczy piksele od dołu ekranu, a UI Toolkit od góry, więc wysokość jest odwracana. Potem pozycja jest przeliczana na jednostki panelu (uwzględniając skalowanie z kroku 2) i porównywana z prostokątem paska. Pytanie pada co klatkę, więc odpowiedź nie tworzy żadnych nowych obiektów w pamięci.
8. **Reszta ekranu przepuszcza kliknięcia.** Element `screen` wypełnia cały ekran, ale ma ustawione `picking-mode="Ignore"`, czyli nie łapie kliknięć. Kliknięcia blokuje tylko sam pasek.
9. **Gdy czegoś brakuje.** Jeśli obiektowi `Game UI` nie przypisano dokumentu albo w UXML nie ma elementu `building-picker`, w konsoli pojawia się błąd z wyjaśnieniem, a gra działa dalej bez paska: budynki nadal wybiera się klawiszami.

### Najważniejsze klasy i pliki

| Klasa lub plik | Zadanie |
| --- | --- |
| `BuildingPickerView` (w `Colony.UI`) | Tworzy przyciski z listy budynków, zgłasza kliknięcia (`OnBuildingPicked`), podświetla wybrany budynek (`ShowSelected`), odpowiada, czy wskaźnik jest nad paskiem (`IsPointerOverBar`). |
| `BuildingPicker.uxml` | Układ: element na cały ekran, w nim pusty pasek na przyciski. |
| `BuildingPicker.uss` | Wygląd paska, przycisków, przycisku pod wskaźnikiem i przycisku wybranego. |
| `ColonyPanelSettings.asset` | Skalowanie interfejsu do ekranu (odniesienie 1920 × 1080) i motyw. |
| `ColonyRuntimeTheme.tss` | Motyw: dołącza domyślny wygląd kontrolek Unity. |
| `UIDocument` (komponent Unity) | Na obiekcie `Game UI`: buduje drzewo elementów z UXML i rysuje je na ekranie. |
| `BuildingPlacementController` (w `Colony.Game`) | Pamięta wybrany budynek; nasłuchuje paska i mówi mu, co podświetlić (zob. 05). |

Assembly `Colony.UI` widzi dane i reguły gry (np. `BuildingDefinition`), ale nie widzi `Colony.Game`. To `Colony.Game` zna pasek i łączy go z resztą, a nie odwrotnie. Dzięki temu interfejs nie może sam zmienić stanu gry: może tylko zgłosić, co kliknął gracz.

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| uGUI (komponent Canvas, starszy system interfejsu Unity) | Każdy element to osobny obiekt w scenie z własnymi ustawieniami wyglądu, więc wspólny styl trzeba pilnować ręcznie, a zmiany w scenie trudniej przeglądać w gicie. Zespół wybrał UI Toolkit dla całego interfejsu na początku projektu. |
| IMGUI (`OnGUI`) | Przeznaczony do narzędzi w edytorze i szybkiego debugowania: interfejs jest rysowany od nowa kodem w każdej klatce i nie ma stylów. |
| Same klawisze, bez paska | Gracz nie wie, który klawisz to który budynek, ile kosztuje i co jest wybrane. |
| Przyciski wpisane na stałe w UXML | Każdy nowy budynek wymagałby zmiany w dwóch miejscach (dane i UXML), a kolejność mogłaby się rozjechać z klawiszami. Przyciski tworzone z bazy danych gry zawsze pasują do danych. |
| Pasek pamięta wybrany budynek | Wybór byłby w dwóch miejscach (pasek i kontroler) i mógłby się rozjechać, np. po wciśnięciu klawisza. |
| **UI Toolkit: układ w UXML, wygląd w USS, przyciski z danych, wybór w kontrolerze (wybrane)** | Układ i wygląd można zmieniać bez kodu, interfejs skaluje się z ekranem, nowy budynek dostaje przycisk sam, a wybór jest w jednym miejscu. |

## Gdzie to jest w projekcie

- `Assets/_Project/Scripts/UI/BuildingPickerView.cs`: pasek wyboru budynku.
- `Assets/_Project/UI/BuildingPicker.uxml`, `BuildingPicker.uss`: układ i wygląd paska.
- `Assets/_Project/UI/ColonyPanelSettings.asset`, `ColonyRuntimeTheme.tss`: skalowanie i motyw całego interfejsu.
- `Assets/_Project/Scripts/Game/BuildingPlacementController.cs`, `GameBootstrap.cs`: kto pasek łączy i kto go słucha.
- `Assets/_Project/Scenes/Main.unity`: obiekt `Game UI` (komponenty `UIDocument` i `BuildingPickerView`).

## Skąd wiemy, że działa

Pasek to warstwa prezentacji, więc nie ma testów Edit Mode; wszystkie 263 testy projektu nadal przechodzą. Sprawdza się go ręcznie:

1. Otwórz `Assets/_Project/Scenes/Main.unity` i wciśnij Play. U dołu ekranu jest pasek z trzema przyciskami: „1. Silo / 10 Iron”, „2. Residential Building / 20 Iron · 5 Steel”, „3. Factory / 30 Iron · 10 Steel”. Pierwszy ma zieloną ramkę.
2. Kliknij „2. Residential Building”: ramka przechodzi na ten przycisk, a podgląd na ziemi ma 2 × 2 komórki. Za paskiem nic nie staje.
3. Wciśnij 3: ramka przechodzi na „3. Factory”.
4. Przesuń wskaźnik nad pasek: podgląd znika. Kliknij lewym i prawym przyciskiem nad paskiem: nic nie staje i nic nie znika.
5. Najedź na przycisk: jego tło się rozjaśnia.
6. Zmień rozmiar okna Game (np. wybierz inną rozdzielczość w jego menu): pasek zmienia rozmiar razem z oknem i zostaje na środku u dołu.
7. W konsoli nie ma błędów ani ostrzeżeń.

## Pytania, które mogą paść

**Czym różni się UXML od USS?** UXML opisuje, jakie elementy są na ekranie i co w czym leży. USS opisuje, jak wyglądają: kolory, rozmiary, odstępy. To ten sam podział co HTML i CSS na stronach internetowych.

**Skąd pasek wie, jakie budynki pokazać?** Dostaje listę z bazy danych gry od `GameBootstrap`. Nowy budynek w danych dostaje przycisk bez żadnej zmiany w kodzie ani w UXML.

**Kto pamięta, który budynek jest wybrany?** Kontroler stawiania budynków. Pasek tylko zgłasza kliknięcia i podświetla to, co kontroler mu wskaże. Dzięki temu klawisz i przycisk nie mogą wskazywać różnych budynków.

**Dlaczego przyciski powstają w `Start`, a nie od razu w `Initialize`?** Bo w chwili, gdy `GameBootstrap` wywołuje `Initialize`, dokument UI może jeszcze nie mieć zbudowanego drzewa elementów. `Start` jest wywoływany, gdy wszystkie obiekty sceny są już gotowe.

**Dlaczego przy sprawdzaniu wskaźnika odwracacie wysokość?** Input System liczy piksele od dolnej krawędzi ekranu, a UI Toolkit od górnej. Bez odwrócenia pasek na dole ekranu „łapałby” kliknięcia na górze.

**Jak interfejs wygląda na innym ekranie?** Panel Settings skaluje go względem ekranu 1920 × 1080, więc zajmuje tę samą część obrazu na każdym ekranie.

**Czy interfejs może zmienić stan gry?** Nie bezpośrednio. `Colony.UI` nie widzi `Colony.Game`, a pasek nigdy nie dostaje rejestru budynków ani magazynu. Zgłasza tylko kliknięcie, a decyzję podejmuje kontroler w `Colony.Game`.
