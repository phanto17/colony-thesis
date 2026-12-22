# 08 · Interfejs gracza

**W jednym zdaniu:** wszystko, co gracz widzi na ekranie poza samym światem gry (pasek przycisków wyboru budynku u dołu ekranu, HUD z dniem, godziną, przyciskami pauzy i prędkości gry, surowcami, energią, kolonistami i krótkimi komunikatami w lewym górnym rogu oraz panel fabryki po prawej), jest zbudowane w UI Toolkit, w którym układ elementów opisuje plik UXML, a wygląd plik USS.

**Stan:** prototyp. Są trzy elementy: pasek wyboru budynku, HUD i panel fabryki. HUD pokazuje stan gry i ma przyciski pauzy i prędkości gry (zadanie T10b).

## Po co nam to

Same klawisze 1, 2 i 3 nie wystarczą graczowi: nie widać, który klawisz to który budynek, ile budynek kosztuje ani który jest teraz wybrany. Pasek u dołu ekranu pokazuje to wszystko naraz i pozwala wybrać budynek myszą.

Gracz musi też widzieć, ile ma surowców i ile jeszcze zmieści magazyn, zanim postawi budynek, oraz który jest dzień i która godzina, bo od czasu zależą reguły dzienne (utrzymanie, wzrost trawy) i noc bez energii słonecznej. To pokazuje HUD, czyli stały panel z najważniejszymi informacjami, który leży nad obrazem gry.

Interfejs będzie rósł (HUD, okna budynków, menu, samouczek), więc od pierwszego elementu potrzebujemy jednego, spójnego sposobu jego budowania: wspólnego skalowania do rozmiaru ekranu, wspólnego wyglądu i jasnej granicy między interfejsem a regułami gry.

## Jak to działa

1. **Układ i wygląd w osobnych plikach.** UI Toolkit działa podobnie do strony internetowej. Plik UXML (`BuildingPicker.uxml`) mówi, *co* jest na ekranie i co w czym leży: element `screen`, który wypełnia cały ekran, a w nim pusty pasek `building-picker`. Plik USS (`BuildingPicker.uss`) mówi, *jak* to wygląda: pasek ma ciemne, lekko przezroczyste tło i leży na środku u dołu, przyciski mają stałą szerokość, a przycisk wybranego budynku zieloną ramkę. Wygląd przypisuje się przez klasy, czyli nazwy nadane elementom, np. `building-button` i `building-button--selected`.
2. **Skalowanie do ekranu.** Plik `ColonyPanelSettings.asset` (Panel Settings) ustawia, jak interfejs dopasowuje się do ekranu. Wybraliśmy **Scale With Screen Size** z rozmiarem odniesienia 1920 × 1080: interfejs jest projektowany dla ekranu Full HD i powiększa się albo zmniejsza razem z oknem gry, więc na każdym ekranie zajmuje tę samą część obrazu. Ten sam plik wskazuje motyw `ColonyRuntimeTheme.tss`, który dołącza domyślny wygląd kontrolek Unity (czcionki, przyciski); nasze pliki USS tylko go uzupełniają.
3. **Wyświetlenie w scenie.** Obiekt `Game UI` ma komponent `UIDocument`, któremu przypisano Panel Settings i plik UXML. Gdy obiekt się włącza, `UIDocument` buduje z pliku UXML drzewo elementów i rysuje je nad obrazem z kamery.
4. **Przyciski z danych.** Pliku UXML nie trzeba zmieniać, gdy dochodzi nowy budynek. `GameBootstrap` przekazuje paskowi listę budynków z bazy danych gry (zob. 06), a `BuildingPickerView` tworzy po jednym przycisku na budynek, w tej samej kolejności, w jakiej klawisze 1, 2, 3, 4 wybierają budynki. Napis na przycisku składa klasa `BuildingPickerText`: numer klawisza, nazwa i koszt, np. „1. Silo” i pod spodem „10 Iron”. Kilka surowców w koszcie oddziela kropka („20 Iron · 5 Steel”), a budynek bez kosztu ma napis „free”.
5. **Kiedy powstają przyciski.** `UIDocument` buduje drzewo elementów dopiero w chwili włączenia, a Unity nie gwarantuje, czy stanie się to przed, czy po starcie `GameBootstrap`. Dlatego `Initialize` tylko zapamiętuje listę budynków, a przyciski powstają w `Start`, który Unity wywołuje dopiero wtedy, gdy wszystkie obiekty sceny są już włączone.
6. **Kliknięcie.** Kliknięcie przycisku wywołuje zdarzenie `OnBuildingPicked` z wybranym budynkiem. Pasek nie pamięta wyboru: nasłuchuje go `BuildingPlacementController` (zob. 05), który zapamiętuje budynek i odsyła paskowi „pokaż ten jako wybrany” (`ShowSelected`). Klawisze 1–4 przechodzą przez tę samą metodę kontrolera, więc klawisz i przycisk zawsze pokazują ten sam budynek. Wybór jest w jednym miejscu, a pasek go tylko pokazuje.
7. **Kliknięcie w pasek nie trafia w świat.** Kontroler w każdej klatce najpierw pyta pasek: „czy wskaźnik jest nad tobą?” (`IsPointerOverBar`). Jeśli tak, chowa podgląd i w tej klatce nie stawia ani nie usuwa budynku. Żeby odpowiedzieć, pasek przelicza pozycję wskaźnika: Input System liczy piksele od dołu ekranu, a UI Toolkit od góry, więc wysokość jest odwracana. Potem pozycja jest przeliczana na jednostki panelu (uwzględniając skalowanie z kroku 2) i porównywana z prostokątem paska. Pytanie pada co klatkę, więc odpowiedź nie tworzy żadnych nowych obiektów w pamięci.
8. **Reszta ekranu przepuszcza kliknięcia.** Element `screen` wypełnia cały ekran, ale ma ustawione `picking-mode="Ignore"`, czyli nie łapie kliknięć. Kliknięcia blokuje tylko sam pasek.
9. **Gdy czegoś brakuje.** Jeśli obiektowi `Game UI` nie przypisano dokumentu albo w UXML nie ma elementu `building-picker`, w konsoli pojawia się błąd z wyjaśnieniem, a gra działa dalej bez paska: budynki nadal wybiera się klawiszami.

Kroki 10–16 opisują HUD.

10. **Osobny dokument, te same ustawienia.** HUD to osobny obiekt sceny `HUD` z własnym `UIDocument`, plikiem układu `Hud.uxml` i wyglądem `Hud.uss`, ale z tym samym `ColonyPanelSettings` co pasek. Dzięki temu oba skalują się z ekranem tak samo, a każdy można zmieniać bez ruszania drugiego. Panel ma te same kolory co pasek: ciemne, lekko przezroczyste tło i jasny tekst.
11. **Co pokazuje.** U góry panelu jest dzień i godzina, np. „Day 3” i „14:30”. Pod spodem jest po jednym wierszu na każdy surowiec z bazy danych gry, w tej samej kolejności: nazwa po lewej, a po prawej ile go jest i ile się zmieści, np. „Iron 100 / 500”. Wiersze powstają z danych tak jak przyciski paska, więc nowy surowiec dostaje wiersz bez zmiany UXML. Na starcie gry panel pokazuje zapas startowy. Tak jak przyciski paska, wiersze powstają w `Start`, a `Initialize` tylko zapamiętuje, co pokazywać (zob. krok 5).
12. **Surowce zmieniają się tylko po komunikacie.** HUD nie sprawdza magazynu w każdej klatce. Słucha komunikatu `StoredAmountChanged` na szynie zdarzeń (zob. 03 i 07). Gdy na przykład postawienie silosu zabierze 10 żelaza, magazyn wysyła komunikat „Iron, teraz 90”, a HUD zmienia napis tylko w wierszu żelaza. Pojemność HUD odczytuje z magazynu przy każdej takiej zmianie. Słucha też komunikatu `StorageCapacityChanged`: gdy postawienie albo usunięcie silosu zmieni pojemność przedmiotów, HUD od razu przepisuje wiersze żelaza i stali z nową pojemnością (zob. 07). Przy zniszczeniu obiektu HUD wypisuje się z szyny, żeby szyna nie wywoływała metody obiektu, którego już nie ma.
13. **Dzień i godzina: odczyt co klatkę, nowy napis tylko przy zmianie.** Kalendarz (zob. 03) nie wysyła komunikatu co minutę gry, więc HUD w każdej klatce odczytuje z niego numer dnia (`DayIndex`) i postęp dnia (`DayProgress`, od 0 do prawie 1). To tylko odczyt dwóch liczb. Nowy napis powstaje dopiero wtedy, gdy zmieni się dzień albo pełna minuta gry. Tworzenie napisu zajmuje pamięć, więc robimy to rzadko: przy dniu trwającym 2880 sekund jedna minuta gry trwa 2 sekundy czasu rzeczywistego.
14. **Zegar 24-godzinny.** Postęp dnia jest mnożony przez 24 godziny po 60 minut i zaokrąglany w dół do pełnej minuty: 0 to „00:00”, połowa dnia to „12:00”, ostatnia chwila dnia to „23:59”. Dzień liczymy w kodzie od 0, a gracz od 1, więc HUD dodaje jedynkę: pierwszy dzień to „Day 1”. Te obliczenia są w osobnej klasie `HudText`, która nie potrzebuje sceny, więc sprawdzają je testy Edit Mode.
15. **Kliknięcie w HUD nie trafia w świat.** Panel HUD łapie wskaźnik, bo są na nim przyciski pauzy i prędkości (kroki 21–25). Kontroler stawiania budynków pyta HUD o wskaźnik tak samo jak pasek (krok 7): `IsPointerOverPanel`, z tym samym odwróceniem wysokości. Gdy wskaźnik jest nad panelem, w tej klatce nie powstaje ani nie znika żaden budynek. Napisy w panelu dalej ignorują wskaźnik; liczy się prostokąt całego panelu. Do zadania T10b było inaczej: panel przepuszczał kliknięcia i budynek stawał pod nim.
16. **Energia i koloniści.** Pod surowcami jest wiersz bilansu energii (zob. 09), np. „Power +1.5/s · use 1/s”: ile energii wszystkie budynki produkują na sekundę (z jedną cyfrą po przecinku, bo wiatr daje ułamki) i ile zużywają. Produkcja zmienia się o wschodzie i zachodzie słońca, a na to nie ma komunikatu, więc HUD odczytuje obie liczby w każdej klatce i tworzy nowy napis tylko wtedy, gdy któraś się zmieni, tak jak przy godzinie (krok 13). Pod tym wierszem jest czerwony napis „No power”, widoczny tylko wtedy, gdy kolonia nie ma zasilania. HUD włącza go i wyłącza po komunikacie `PowerStateChanged`. Na samym dole jest wiersz „Colonists 10” (zob. 11), zmieniany po komunikacie `ColonistCountChanged`, i ukryty czerwony napis „Colony lost”, który pojawia się po komunikacie `ColonyLost`. Po komunikacie `ColonistCountChanged` HUD też sprawdza, czy kolonia przegrała, i chowa albo pokazuje ten napis, bo wczytanie gry wysyła tylko nową liczbę kolonistów, a nie `ColonyLost` (zob. 12). Pod spodem jest ukryty wiersz komunikatu: po szybkim zapisie (F5) albo wczytaniu (F9) `GameBootstrap` wywołuje `ShowMessage`, a HUD na 4 sekundy pokazuje „Game saved”, „Game loaded” albo powód błędu. Długi komunikat zawija się do kolejnej linii, zamiast poszerzać panel. Czas mierzy zegar Unity bez skalowania, więc komunikat znika także w czasie pauzy.

Kroki 17–20 opisują panel fabryki. Co panel pokazuje i jak działa sama kolejka, opisuje dokument 10.

17. **Trzeci dokument.** Panel to osobny obiekt sceny `Factory Panel` z własnym `UIDocument`, układem `FactoryPanel.uxml` i wyglądem `FactoryPanel.uss`, na tych samych `ColonyPanelSettings` co pasek i HUD. Jego kolejność rysowania (Sort Order) wynosi 1, więc leży nad pozostałymi dokumentami. Na starcie gry jest ukryty (`display: none`).
18. **Otwieranie i zamykanie.** Kontroler stawiania budynków (zob. 05) po kliknięciu lewym przyciskiem w fabrykę wywołuje `Open` z tą fabryką, a panel się pokazuje. Przycisk „×” albo usunięcie tej fabryki (komunikat `OnBuildingRemoved` z rejestru budynków) go zamyka. Przyciski przepisów powstają z bazy danych gry w `Start`, tak jak przyciski paska (krok 5).
19. **Odczyt co klatkę, nowy napis tylko przy zmianie.** Kolejka nie wysyła komunikatów, więc otwarty panel w każdej klatce odczytuje stan każdego miejsca produkcji, procent i listę zleceń. Zapamiętuje, co ostatnio pokazał, i zmienia napis tylko wtedy, gdy coś się zmieniło, a wiersze zleceń buduje od nowa tylko wtedy, gdy zmieniła się lista albo liczba sztuk. Napisy tworzy osobna klasa `FactoryPanelText`, która nie potrzebuje sceny, więc ma testy Edit Mode (tak jak `HudText`).
20. **Kliknięcie w panel nie trafia w świat.** Panel odpowiada na to samo pytanie co pasek (krok 7): `IsPointerOverPanel`, z tym samym odwróceniem wysokości. Ukryty panel zawsze odpowiada „nie”.

Kroki 21–25 opisują pauzę i prędkość gry.

21. **Wiersz przycisków.** Pod dniem i godziną jest wiersz czterech przycisków: „Pause”, „1×”, „2×” i „3×”. Leży w tym samym dokumencie co HUD (pusty element `time-controls` w `Hud.uxml`), ale przyciski tworzy osobny komponent `TimeControlsView` na obiekcie `HUD`. Przyciski prędkości powstają z listy prędkości w danych (`SimulationSettings`, zob. 04), tak jak przyciski paska z listy budynków: dopisanie 5 do listy da przycisk „5×” bez zmiany kodu. Tak jak przyciski paska, powstają w `Start` (zob. krok 5).
22. **Co robią.** „Pause” zatrzymuje czas, a drugie kliknięcie znowu go uruchamia. Spacja robi to samo co ten przycisk. Przycisk prędkości ustawia prędkość zegara symulacji (zob. 03) i uruchamia czas, jeśli stał. Przy „2×” w ciągu sekundy czasu rzeczywistego wykonuje się dwa razy więcej ticków, więc godzina na HUD rośnie dwa razy szybciej. Pauza nie zmienia wybranej prędkości: po ponownym uruchomieniu czas płynie tak szybko jak przed pauzą. Kamera, wybór budynku i stawianie budynków działają także w czasie pauzy, bo nie zależą od ticków.
23. **Reguły w osobnej klasie.** To, co robią przyciski i spacja, jest w klasie `GameSpeedControl`. Nie potrzebuje ona sceny, więc sprawdzają ją testy Edit Mode (tak jak `HudText`). `TimeControlsView` tylko przekazuje jej kliknięcia i pokazuje wynik. `GameBootstrap` tworzy jeden obiekt `GameSpeedControl` i przekazuje go widokowi; po wciśnięciu spacji wywołuje `TogglePause` tego samego obiektu, więc klawisz i przycisk działają według tych samych reguł.
24. **Co pokazują.** Wybrana prędkość ma zieloną ramkę, taką jak wybrany budynek na pasku. Ramka zostaje także w czasie pauzy, żeby gracz widział, do jakiej prędkości wróci. W czasie pauzy przycisk „Pause” ma bursztynową ramkę. Czas może stanąć albo ruszyć także bez przycisku: po przegranej kolonii i po szybkim wczytaniu (zob. 12). Dlatego widok w każdej klatce odczytuje z zegara pauzę i prędkość, ale styl przycisków zmienia tylko wtedy, gdy coś się zmieniło. Odczyt nie tworzy nowych obiektów w pamięci.
25. **Po przegranej przyciski są wyłączone.** Gdy kolonia przegra (zob. 11), cały wiersz robi się szary i nie reaguje na kliknięcia, a spacja nic nie robi. Czas zostaje zatrzymany nad napisem „Colony lost”. `GameSpeedControl` za każdym razem pyta system populacji, czy kolonia przegrała, bo wczytanie gry może przywrócić kolonię, która żyje; wtedy przyciski znów działają. Przyciski nie przejmują fokusu klawiatury. Gdyby go przejmowały, spacja kliknęłaby też ostatnio kliknięty przycisk i jedno wciśnięcie zadziałałoby dwa razy.

### Najważniejsze klasy i pliki

| Klasa lub plik | Zadanie |
| --- | --- |
| `BuildingPickerView` (w `Colony.UI`) | Tworzy przyciski z listy budynków, zgłasza kliknięcia (`OnBuildingPicked`), podświetla wybrany budynek (`ShowSelected`), odpowiada, czy wskaźnik jest nad paskiem (`IsPointerOverBar`). |
| `BuildingPickerText` (w `Colony.UI`) | Zamienia budynek na napis jego przycisku: numer klawisza, nazwę i koszt. Nie potrzebuje sceny, więc ma testy Edit Mode. |
| `PanelPointer` (w `Colony.UI`) | Odpowiada, czy wskaźnik jest nad elementem interfejsu, z odwróceniem wysokości z kroku 7. Pytają go pasek, HUD i panel fabryki, więc przeliczenie jest napisane raz. |
| `BuildingPicker.uxml` | Układ: element na cały ekran, w nim pusty pasek na przyciski. |
| `BuildingPicker.uss` | Wygląd paska, przycisków, przycisku pod wskaźnikiem i przycisku wybranego. |
| `ColonyPanelSettings.asset` | Skalowanie interfejsu do ekranu (odniesienie 1920 × 1080) i motyw. |
| `ColonyRuntimeTheme.tss` | Motyw: dołącza domyślny wygląd kontrolek Unity. |
| `UIDocument` (komponent Unity) | Na obiekcie `Game UI`: buduje drzewo elementów z UXML i rysuje je na ekranie. |
| `BuildingPlacementController` (w `Colony.Game`) | Pamięta wybrany budynek; nasłuchuje paska i mówi mu, co podświetlić (zob. 05). |
| `HudView` (w `Colony.UI`) | HUD: tworzy wiersze surowców, słucha `StoredAmountChanged`, `StorageCapacityChanged` i `PowerStateChanged`, co klatkę odczytuje kalendarz i bilans energii i zmienia napisy tylko przy zmianie; `ShowMessage` pokazuje komunikat na 4 sekundy; `IsPointerOverPanel` odpowiada, czy wskaźnik jest nad panelem. |
| `HudText` (w `Colony.UI`) | Zamienia liczby na napisy HUD: dzień liczony od 1, godzina z postępu dnia, „ilość / pojemność”, produkcja i zużycie energii, liczba kolonistów, komunikaty o zapisie i wczytaniu gry, napis prędkości („2×”). Nie potrzebuje sceny, więc ma testy Edit Mode. |
| `FactoryPanelView` (w `Colony.UI`) | Panel fabryki: tworzy przyciski przepisów, otwiera się dla jednej fabryki (`Open`), zamyka (`Close`), dodaje i anuluje zlecenia przez publiczne metody kolejki, co klatkę odczytuje kolejkę i zmienia napisy tylko przy zmianie, odpowiada, czy wskaźnik jest nad panelem (`IsPointerOverPanel`). |
| `FactoryPanelText` (w `Colony.UI`) | Zamienia stan kolejki na napisy panelu: tytuł z poziomem, przepis („2 Iron → 1 Steel · 10 s”), miejsce produkcji, zlecenie, ostrzeżenie. Ma testy Edit Mode. |
| `FactoryPanel.uxml`, `FactoryPanel.uss` | Układ i wygląd panelu fabryki po prawej stronie ekranu. |
| `TimeControlsView` (w `Colony.UI`) | Tworzy przycisk pauzy i przyciski prędkości z danych, przekazuje kliknięcia do `GameSpeedControl`, co klatkę odczytuje stan zegara i zmienia styl przycisków tylko przy zmianie, wyłącza wiersz po przegranej. |
| `GameSpeedControl` (w `Colony.UI`) | Reguły pauzy i prędkości: `TogglePause`, `ChooseSpeed`, która prędkość jest wybrana (`ChosenSpeedIndex`, puste, gdy zegar działa z prędkością spoza listy), blokada po przegranej (`IsLocked`). Nie potrzebuje sceny, więc ma testy Edit Mode. |
| `Hud.uxml`, `Hud.uss` | Układ i wygląd HUD: panel w lewym górnym rogu, w nim dzień i godzina, pod nimi pusty wiersz na przyciski pauzy i prędkości (z wyglądem przycisku wybranego, wstrzymanego i wyłączonego), pod nim pusta lista na wiersze surowców, pod nimi wiersz energii i ukryty napis „No power”, pod nimi wiersz kolonistów i ukryty napis „Colony lost”, a na dole ukryty wiersz komunikatu. |

Assembly `Colony.UI` widzi dane i reguły gry (np. `BuildingDefinition`, `GlobalStorage`), ale nie widzi `Colony.Game`. To `Colony.Game` zna pasek, HUD i panel fabryki i łączy je z resztą, a nie odwrotnie. Pasek może tylko zgłosić, co kliknął gracz. HUD dostaje magazyn i kalendarz, ale tylko z nich czyta. Przyciski pauzy i prędkości zmieniają zegar symulacji, ale tylko przez jego publiczne metody (`Pause`, `Resume`, `SetSpeed`); czas dalej płynie wyłącznie przez `Simulation`. Panel fabryki zmienia kolejkę, ale tylko przez jej publiczne metody, które same pilnują reguł.

## Dlaczego takie rozwiązanie

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| uGUI (komponent Canvas, starszy system interfejsu Unity) | Każdy element to osobny obiekt w scenie z własnymi ustawieniami wyglądu, więc wspólny styl trzeba pilnować ręcznie, a zmiany w scenie trudniej przeglądać w gicie. Zespół wybrał UI Toolkit dla całego interfejsu na początku projektu. |
| IMGUI (`OnGUI`) | Przeznaczony do narzędzi w edytorze i szybkiego debugowania: interfejs jest rysowany od nowa kodem w każdej klatce i nie ma stylów. |
| Same klawisze, bez paska | Gracz nie wie, który klawisz to który budynek, ile kosztuje i co jest wybrane. |
| Przyciski wpisane na stałe w UXML | Każdy nowy budynek wymagałby zmiany w dwóch miejscach (dane i UXML), a kolejność mogłaby się rozjechać z klawiszami. Przyciski tworzone z bazy danych gry zawsze pasują do danych. |
| Pasek pamięta wybrany budynek | Wybór byłby w dwóch miejscach (pasek i kontroler) i mógłby się rozjechać, np. po wciśnięciu klawisza. |
| **UI Toolkit: układ w UXML, wygląd w USS, przyciski z danych, wybór w kontrolerze (wybrane)** | Układ i wygląd można zmieniać bez kodu, interfejs skaluje się z ekranem, nowy budynek dostaje przycisk sam, a wybór jest w jednym miejscu. |

Dla HUD:

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| HUD sprawdza magazyn w każdej klatce | Działałoby, ale co klatkę powstawałyby nowe napisy dla wszystkich surowców, choć prawie zawsze nic się nie zmienia. Komunikat przychodzi tylko przy zmianie. |
| Kalendarz wysyła komunikat co minutę gry | Rdzeń symulacji musiałby wiedzieć o minutach i zegarze, które są tylko sposobem wyświetlania. Odczyt dwóch liczb co klatkę prawie nic nie kosztuje. |
| Nowy napis dnia i godziny w każdej klatce | Tworzyłby nowy tekst w pamięci około 60 razy na sekundę; reguła projektu zabrania tego w kodzie wykonywanym co klatkę. |
| Godzina jako procent dnia albo pasek postępu | Gracze myślą o czasie w godzinach, a procent trudniej odczytać. Wybraliśmy zegar 24-godzinny. |
| HUD w tym samym pliku UXML co pasek | Jeden plik i jeden skrypt rosłyby z każdym elementem interfejsu. Osobne dokumenty na wspólnych ustawieniach można zmieniać niezależnie. |
| **Osobny dokument, surowce po komunikacie, czas odczytywany co klatkę, nowy napis tylko przy zmianie, napisy w osobnej klasie z testami (wybrane)** | Mało pracy w każdej klatce, brak zbędnych obiektów w pamięci, a sposób wyświetlania jest sprawdzony testami. |

Dla pauzy i prędkości gry:

| Możliwość | Dlaczego nie (albo dlaczego tak) |
| --- | --- |
| Prędkość przez `Time.timeScale` z Unity | Symulacja dostaje czas nieskalowany (zob. 04), więc zmiana `Time.timeScale` nic by jej nie zrobiła. Gdyby dostawała czas skalowany, razem z grą zwalniałyby kamera i komunikaty HUD. Pauza i prędkość należą do zegara symulacji. |
| Prędkości wpisane na stałe w kodzie | Reguła projektu: liczby do balansowania są w danych. Lista w `SimulationSettings` pozwala zmienić prędkości bez programisty. |
| Klawisze 1–3 dla prędkości | Klawisze 1–9 wybierają już budynki. Spacja do pauzy to częsty wybór w grach strategicznych (decyzja Tymoteusza). |
| Przyciski działają po przegranej | Gracz mógłby uruchomić czas nad przegraną kolonią, w której nic się już nie dzieje. Wyłączone przyciski jasno pokazują koniec gry, a F9 nadal wczytuje zapis. |
| Reguły w samym widoku | Bez sceny nie dałoby się ich sprawdzić testami. W osobnej klasie mają testy Edit Mode. |
| **Wiersz w HUD, prędkości z danych, spacja do pauzy, reguły w `GameSpeedControl`, blokada po przegranej (wybrane)** | Jedno miejsce z regułami dla przycisków i klawisza, prędkości do zmiany w danych, wszystko sprawdzone testami. |

## Gdzie to jest w projekcie

- `Assets/_Project/Scripts/UI/BuildingPickerView.cs`: pasek wyboru budynku.
- `Assets/_Project/UI/BuildingPicker.uxml`, `BuildingPicker.uss`: układ i wygląd paska.
- `Assets/_Project/UI/ColonyPanelSettings.asset`, `ColonyRuntimeTheme.tss`: skalowanie i motyw całego interfejsu.
- `Assets/_Project/Scripts/Game/BuildingPlacementController.cs`, `GameBootstrap.cs`: kto pasek łączy i kto go słucha.
- `Assets/_Project/Scripts/UI/HudView.cs`, `HudText.cs`: HUD i zamiana liczb na jego napisy.
- `Assets/_Project/UI/Hud.uxml`, `Hud.uss`: układ i wygląd HUD.
- `Assets/_Project/Tests/EditMode/UI/HudTextTests.cs`: testy napisów HUD.
- `Assets/_Project/Scripts/UI/TimeControlsView.cs`, `GameSpeedControl.cs`: przyciski pauzy i prędkości oraz ich reguły.
- `Assets/_Project/Tests/EditMode/UI/GameSpeedControlTests.cs`: testy reguł pauzy i prędkości.
- `Assets/_Project/Scripts/UI/BuildingPickerText.cs`, `PanelPointer.cs`: napisy przycisków paska oraz wspólna odpowiedź na pytanie „czy wskaźnik jest nad tym elementem”.
- `Assets/_Project/Tests/EditMode/UI/BuildingPickerTextTests.cs`: testy napisów przycisków.
- `Assets/_Project/Scripts/UI/FactoryPanelView.cs`, `FactoryPanelText.cs`: panel fabryki i jego napisy.
- `Assets/_Project/UI/FactoryPanel.uxml`, `FactoryPanel.uss`: układ i wygląd panelu fabryki.
- `Assets/_Project/Tests/EditMode/UI/FactoryPanelTextTests.cs`: testy napisów panelu fabryki.
- `Assets/_Project/Scenes/Main.unity`: obiekty `Game UI` (komponenty `UIDocument` i `BuildingPickerView`), `HUD` (komponenty `UIDocument`, `HudView` i `TimeControlsView`) oraz `Factory Panel` (komponenty `UIDocument` i `FactoryPanelView`).

## Skąd wiemy, że działa

Pasek, `HudView` i `TimeControlsView` to warstwa prezentacji, więc sprawdza się je ręcznie. Napisy HUD (`HudText`) mają 40 testów Edit Mode w `HudTextTests`: pierwszy dzień to „Day 1”, północ, południe i ostatnia minuta dnia, zaokrąglanie w dół, zera z przodu („06:05”), ilość powyżej pojemności po wczytaniu gry, wiersz energii z całą i ułamkową produkcją oraz zerami, wiersz kolonistów (10, 1 i 0), komunikaty „Could not save: …” i „Could not load: …”, napis prędkości („1×”, „3×”, „1.5×”), a także błędne wartości (ujemny dzień, postęp spoza dnia, minuta spoza doby, ujemna produkcja albo niebędąca liczbą, ujemne zużycie, ujemna liczba kolonistów, brak powodu błędu, prędkość zerowa, ujemna, nieskończona albo niebędąca liczbą). Reguły pauzy i prędkości (`GameSpeedControl`) mają 16 testów w `GameSpeedControlTests`: nowa gra działa z prędkością 1×; pauza zatrzymuje ticki, a drugie przełączenie je wznawia; przy 2× klatka daje dwa razy więcej ticków; wybór prędkości w czasie pauzy wznawia czas; pauza zachowuje wybraną prędkość; prędkość spoza listy jest odrzucana; po przegranej przełączanie pauzy i wybór prędkości nic nie robią; wczytanie żywej kolonii zdejmuje blokadę. Napisy panelu fabryki (`FactoryPanelText`) mają 22 testy w `FactoryPanelTextTests`: tytuł z poziomem, przepis z jednym i z kilkoma wejściami, czas z ułamkiem sekundy, brak przepisu, każdy stan miejsca produkcji, procent zaokrąglany w dół (także przy 0 potrzebnych ticków), zlecenie oraz ostrzeżenie, w którym brak zasilania ma pierwszeństwo przed brakiem materiałów. Wszystkie 729 testów projektu przechodzą. Napisy przycisków paska (`BuildingPickerText`) mają 6 testów w `BuildingPickerTextTests`: brak kosztu to „free”, jeden surowiec, dwa surowce oddzielone kropką, numer klawisza i nazwa nad kosztem, a brak listy albo nazwy jest błędem.

Pasek:

1. Otwórz `Assets/_Project/Scenes/Main.unity` i wciśnij Play. U dołu ekranu jest pasek z sześcioma przyciskami: „1. Silo / 10 Iron”, „2. Residential Building / 20 Iron · 5 Steel”, „3. Factory / 30 Iron · 10 Steel”, „4. Mining Drill / 15 Iron”, „5. Solar Panel / 10 Iron”, „6. Wind Turbine / 15 Iron · 5 Steel”. Pierwszy ma zieloną ramkę.
2. Kliknij „2. Residential Building”: ramka przechodzi na ten przycisk, a podgląd na ziemi ma 2 × 2 komórki. Za paskiem nic nie staje.
3. Wciśnij 3: ramka przechodzi na „3. Factory”.
4. Przesuń wskaźnik nad pasek: podgląd znika. Kliknij lewym i prawym przyciskiem nad paskiem: nic nie staje i nic nie znika.
5. Najedź na przycisk: jego tło się rozjaśnia.
6. Zmień rozmiar okna Game (np. wybierz inną rozdzielczość w jego menu): pasek zmienia rozmiar razem z oknem i zostaje na środku u dołu.
7. W konsoli nie ma błędów ani ostrzeżeń.

HUD:

8. Po wciśnięciu Play w lewym górnym rogu jest panel: „Day 1” i godzina, która zaczyna się od „00:00” i co około 2 sekundy rośnie o minutę. Pod spodem: „Iron 100 / 500”, „Steel 20 / 400”, „Food 50 / 200”, „Water 50 / 200”, „Energy 0 / 1000”, pod nimi „Power +0.0/s · use 0/s”, a na dole „Colonists 10”.
9. Postaw silos: wiersz żelaza zmienia się na „90 / 700”, a stali na „20 / 600” (silos zabrał 10 żelaza i dodał 200 miejsca każdemu przedmiotowi). Wiersze żywności, wody i energii się nie zmieniają.
10. Postaw budynek mieszkalny: żelazo spada o 20, stal o 5. Usuń go prawym przyciskiem: liczby się nie zmieniają (koszt nie jest zwracany, zob. 05).
11. Zmień rozmiar okna Game: panel zmienia rozmiar razem z oknem i zostaje w lewym górnym rogu.
12. Kliknij lewym i prawym przyciskiem nad panelem HUD: nic nie staje i nic nie znika (zob. krok 15 w „Jak to działa”).
13. Postaw budynek mieszkalny, a potem turbinę wiatrową: wiersz energii zmienia się na „use 1/s”, po około sekundzie pojawia się „No power”, a po postawieniu turbiny wiersz pokazuje „+1.5/s” i napis znika (szczegóły w 09).

14. Wciśnij F5: pod kolonistami pojawia się „Game saved” i znika po 4 sekundach. Pełne kroki sprawdzenia zapisu i wczytania są w 12.

Panel fabryki:

15. Postaw fabrykę (klawisz 3) i kliknij lewym przyciskiem jej podstawę: po prawej otwiera się panel „Factory · level 1”. Kliknięcie w panel nie stawia budynku za nim. Przycisk „×” zamyka panel. Pełne kroki sprawdzenia kolejki są w 10.

Pauza i prędkość gry:

16. Po wciśnięciu Play pod dniem i godziną są przyciski „Pause”, „1×”, „2×”, „3×”; „1×” ma zieloną ramkę.
17. Kliknij „Pause”: przycisk dostaje bursztynową ramkę, a godzina przestaje rosnąć. Kliknij go jeszcze raz: godzina znowu rośnie. To samo zrób spacją.
18. Kliknij „3×”: ramka przechodzi na „3×”, a godzina rośnie trzy razy szybciej (minuta gry co około 0,7 sekundy). Wciśnij spację: czas staje, a „3×” zachowuje zieloną ramkę. Kliknij „2×”: czas rusza z prędkością 2×.
19. W czasie pauzy przesuń i obróć kamerę i postaw budynek: wszystko działa, a godzina stoi.
20. Doprowadź do przegranej (kroki w 11): po „Colony lost” wiersz przycisków jest szary, a kliknięcia i spacja nic nie robią.
21. Potem wciśnij F9, żeby wczytać zapis żywej kolonii: czas rusza z prędkością sprzed wczytania, a przyciski znów działają.

## Pytania, które mogą paść

**Czym różni się UXML od USS?** UXML opisuje, jakie elementy są na ekranie i co w czym leży. USS opisuje, jak wyglądają: kolory, rozmiary, odstępy. To ten sam podział co HTML i CSS na stronach internetowych.

**Skąd pasek wie, jakie budynki pokazać?** Dostaje listę z bazy danych gry od `GameBootstrap`. Nowy budynek w danych dostaje przycisk bez żadnej zmiany w kodzie ani w UXML.

**Kto pamięta, który budynek jest wybrany?** Kontroler stawiania budynków. Pasek tylko zgłasza kliknięcia i podświetla to, co kontroler mu wskaże. Dzięki temu klawisz i przycisk nie mogą wskazywać różnych budynków.

**Dlaczego przyciski powstają w `Start`, a nie od razu w `Initialize`?** Bo w chwili, gdy `GameBootstrap` wywołuje `Initialize`, dokument UI może jeszcze nie mieć zbudowanego drzewa elementów. `Start` jest wywoływany, gdy wszystkie obiekty sceny są już gotowe.

**Dlaczego przy sprawdzaniu wskaźnika odwracacie wysokość?** Input System liczy piksele od dolnej krawędzi ekranu, a UI Toolkit od górnej. Bez odwrócenia pasek na dole ekranu „łapałby” kliknięcia na górze.

**Jak interfejs wygląda na innym ekranie?** Panel Settings skaluje go względem ekranu 1920 × 1080, więc zajmuje tę samą część obrazu na każdym ekranie.

**Czy interfejs może zmienić stan gry?** Panel fabryki tak, ale tylko tak, jak mógłby gracz: dodaje i anuluje zlecenia przez publiczne metody kolejki, które same sprawdzają reguły. Pasek nie: nigdy nie dostaje rejestru budynków ani magazynu, zgłasza tylko kliknięcie, a decyzję podejmuje kontroler w `Colony.Game`. HUD dostaje magazyn, ale tylko z niego czyta (`GetAmount`, `GetCapacity`). Kompilator by tego nie zablokował, bo magazyn ma też metody zmieniające stan; pilnuje tego przegląd kodu. Gdyby to zaczęło przeszkadzać, HUD może dostawać węższy interfejs tylko do odczytu.

**Skąd HUD wie, że zmieniła się ilość surowca?** Z komunikatu `StoredAmountChanged` na szynie zdarzeń. Magazyn nie wie, że HUD istnieje; to HUD go słucha.

**Skąd się bierze godzina, skoro symulacja liczy ticki?** Kalendarz zna postęp dnia od 0 do prawie 1. HUD mnoży go przez 24 · 60 minut i zaokrągla w dół. Godzina istnieje tylko na ekranie; reguły gry jej nie używają.

**Dlaczego HUD odczytuje kalendarz w każdej klatce, skoro surowce dostaje komunikatem?** Bo surowce zmieniają się rzadko, a czas płynie bez przerwy. Odczyt dwóch liczb prawie nic nie kosztuje; kosztuje tylko tworzenie napisu, a to dzieje się raz na minutę gry.

**Co się stanie, gdy zmieni się pojemność magazynu, np. po postawieniu silosu?** Magazyn wysyła komunikat `StorageCapacityChanged` dla każdego przedmiotu, a HUD od razu przepisuje te wiersze z nową pojemnością. Nie musi czekać, aż zmieni się ilość.

**Czy pauza zatrzymuje całą grę?** Zatrzymuje symulację, czyli ticki: dzień, produkcję, energię i kolonistów. Kamera, wybór budynku i stawianie budynków działają dalej, bo nie zależą od ticków. Komunikaty HUD też znikają w czasie pauzy, bo liczą czas bez skalowania.

**Czy przy prędkości 3× gra liczy coś inaczej?** Nie. Każdy tick trwa tyle samo czasu gry i robi to samo. Przy 3× w ciągu sekundy wykonuje się po prostu trzy razy więcej ticków (zob. 03).

**Gdzie zmienić dostępne prędkości?** W `SimulationSettings.asset`, w polu Game Speeds. Każda prędkość dostaje przycisk. Lista musi zawierać 1, a prędkości muszą być dodatnie i rosnąć; inaczej po wciśnięciu Play konsola pokaże, co jest nie tak, a gra się nie uruchomi.

**Czy pauza i prędkość są zapisywane?** Nie (decyzja z T00b, zob. 12). Po wczytaniu czas rusza z prędkością, która była wybrana przed wczytaniem.

**Dlaczego spacja nie klika ostatnio klikniętego przycisku?** Bo przyciski nie przejmują fokusu klawiatury (krok 25). Inaczej jedno wciśnięcie spacji przełączyłoby pauzę i jeszcze raz kliknęło przycisk.
