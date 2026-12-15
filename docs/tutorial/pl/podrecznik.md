# EdSharpNG 5.0.148 – podręcznik do pracy z tekstem

Załóżmy, że po spotkaniu mamy do napisania krótką notatkę. Na razie przyda się kilka zdań, za chwilę dojdzie lista spraw do załatwienia, a na końcu podpis, który wpisujemy po raz kolejny. Przy tej okazji poznamy kilka możliwości EdSharpa.

Możesz też zacząć od razu od interesującego Cię rozdziału. Do ćwiczeń załóż osobny folder. Wersja podręcznika jest robocza, więc nazwy niektórych pozycji menu mogą się różnić od tych, które znajdziesz u siebie.

<!-- lesson: document-save -->
## 1. Dokument i zapis

Naciśnij `Ctrl+N`. Wpisz tytuł spotkania i dwa zdania. Gdy zechcesz wrócić do tej notatki za kilka dni, pewnie łatwiej będzie Ci ją znaleźć po nazwie niż po pierwszym zdaniu.

Naciśnij `Ctrl+Shift+S`, wybierz folder ćwiczeń i nadaj plikowi nazwę `notatka.md`. Rozszerzenie `.md` przyda się za chwilę, gdy zechcemy skorzystać z podglądu Markdown.

Dopisz trzecie zdanie i naciśnij `Ctrl+S`. EdSharp zna już nazwę pliku, więc zapisze zmiany w tym samym miejscu. Gdybyś chciał zachować obie wersje, przed zapisaniem zmian wybierz ponownie `Ctrl+Shift+S` i podaj inną nazwę.

Jeśli otworzyłeś plik z uniksowymi końcami wierszy, EdSharp zachowa je przy zapisie. Gdy program zgłosi, że plik zmienił się na dysku, a chcesz porównać obie wersje, zapisz swoją pod inną nazwą.

Ostatnią zmianę tekstu cofniesz klawiszami `Ctrl+Z`. Przy zamykaniu pliku możesz też zrezygnować z zapisania wszystkich zmian od ostatniego zapisu.

[Ćwiczenie 1. Zapisujemy notatkę i sprawdzamy, co w niej zostało](exercises/01-dokument-i-zapis.md)

<!-- lesson: selection-search -->
## 2. Zaznaczanie i wyszukiwanie

Przy dłuższym fragmencie wygodnie jest najpierw zaznaczyć sobie miejsce, od którego zaczniemy. Naciśnij tam `F8`. Teraz możesz już spokojnie czytać tekst. Kiedy dojdziesz do końca interesującego Cię fragmentu, naciśnij `Shift+F8`.

Jeśli zgubisz zaznaczenie, odtworzysz je przez `Ctrl+Shift+F8`. A gdy zechcesz wrócić dokładnie tam, gdzie nacisnąłeś `F8`, użyj `Alt+Shift+F8`. Ma to znaczenie zwłaszcza wtedy, gdy zaznaczałeś tekst w górę. Miejsce, od którego zacząłeś, jest wówczas na dole.

Słowa możesz poszukać przez `Ctrl+F`. Jeżeli masz je już pod kursorem albo zaznaczyłeś szukany tekst, użyj `Alt+F3`. Do następnego wystąpienia przejdziesz klawiszem `F3`, do poprzedniego skrótem `Shift+F3`.

A jeśli chcesz po prostu przejrzeć tekst akapit po akapicie? W czasie edycji naciśnij Ctrl+strzałka w dół albo Ctrl+strzałka w górę. EdSharp rozpoznaje akapity po pustych wierszach. Samo zawinięcie długiego wiersza na ekranie nie tworzy nowego akapitu. Wciśnij Escape i spróbuj jeszcze raz. W podglądzie Ctrl ze strzałką w dół od razu przeniesie Cię do kolejnego wiersza z tekstem, choćby po drodze były trzy puste wiersze. W górę działa to tak samo. Chcesz sprawdzić, ile odstępu zostawiłeś? Przejdź po wierszach samymi strzałkami. W pliku nic się nie zmienia.

Szukasz konkretnego rozdziału? Naciśnij F6. Strzałkami przejrzyj drzewo nagłówków. Enter przeniesie Cię do wybranego miejsca. Escape zamknie drzewo bez skoku, a kiedy znów je otworzysz, zastaniesz zaznaczenie tam, gdzie je zostawiłeś, o ile tekst się nie zmienił.

Ctrl+Page Down i Ctrl+Page Up prowadzą po wszystkich nagłówkach. Przytrzymaj jeszcze Shift, żeby pominąć podrozdziały i zostać na tym samym poziomie. Jeśli masz już spis treści, Shift+F6 przeniesie Cię z jego pozycji do rozdziału i z powrotem.

Czytam ramówkę i chcę wrócić do audycji z listopada. Ustawiam kursor na jej tytule i naciskam Ctrl+B. Do następnej zakładki przechodzę przez Shift+Page Down, do poprzedniej przez Shift+Page Up. Gdy zakładek jest kilka, Alt+B otwiera listę. Strzałką w lewo mogę odsłuchać wiersz bez przechodzenia do niego. Enter przenosi mnie do tekstu, Escape zamyka listę, a Delete usuwa wybraną zakładkę. Przy jednej dostępnej zakładce Alt+B od razu do niej przechodzi. Dopóki plik jest otwarty, EdSharp próbuje odnaleźć tekst przy nowej zakładce po zmianach. Jeśli tekst się powtarza albo zniknął, skok może być niedostępny. Po ponownym otwarciu liczy się zapisana pozycja. Dlatego w zmienionej ramówce stara zakładka może prowadzić do innej audycji. Jeśli wolisz nadać zakładce nazwę, użyj Ctrl+Shift+B. Nazwane zakładki znajdziesz pod Alt+Shift+B.

W edycji Ctrl+F6 otwiera listę łączy. Znasz początek nazwy? Wpisz kilka liter. Pamiętasz tylko słowo ze środka? Naciśnij Ctrl+J, wpisz je i zatwierdź Enterem. F3 znajdzie kolejne wystąpienie na liście, a Shift+F3 poprzednie. W podglądzie naciśnij F7. Jeśli w dokumencie jest kilka rodzajów elementów, najpierw wybierz rodzaj, na przykład Łącza. Możesz też od razu użyć liter. H prowadzi po nagłówkach, K po łączach, L po listach, I po ich elementach, a T po tabelach. Z Shiftem wracasz. W podglądzie odłączonym po Escape wrócisz do miejsca, w którym przerwałeś pisanie.

[Ćwiczenie 2. Zaznaczamy dwa wiersze i szukamy powtarzającego się słowa](exercises/02-zaznaczanie-i-wyszukiwanie.md)

<!-- lesson: markdown-preview -->
F7 – sprawdź pisownię zaznaczonego fragmentu albo tekstu od kursora do końca.

Escape – zamknij listę błędów. Jeśli nie było zamian, wrócisz do poprzedniego zaznaczenia. Gdy poprawiasz jedno słowo z listy, pierwsze naciśnięcie wraca do listy.

F6 – otwórz drzewo nagłówków po powrocie do edycji.

## 3. Markdown i podgląd

Otwórz naszą notatkę. Na początku wiersza z tytułem wpisz znak kratki i spację, tak by cały wiersz brzmiał `# Spotkanie`. Zostaw pusty wiersz, a w następnym wpisz `- kawa`.

Naciśnij `Escape`. Usłyszysz „Podgląd”. Możesz teraz przeczytać notatkę w samym EdSharpie, bez otwierania przeglądarki. Drugie naciśnięcie `Escape` przywraca edycję. Usłyszysz „Edycja”, a w tekście nadal będą wpisane wcześniej znaki Markdown.

Przypuśćmy, że w trakcie pisania chcesz zajrzeć na koniec dokumentu, a potem pisać dalej w miejscu, w którym przerwałeś. Wejdź do podglądu przez `Shift+Escape`. Usłyszysz „Podgląd odłączony”. Po przeczytaniu końcówki naciśnij `Escape`. Wrócisz do poprzedniego miejsca edycji. W otwartym podglądzie `Shift+Escape` przełącza między podglądem odłączonym a zsynchronizowanym.

Gdy w czasie czytania przełączysz się do innego programu, po powrocie przez Alt+Tab powinieneś nadal być w podglądzie. Jeśli chcesz dalej czytać, wystarczy strzałka. Escape przyda się dopiero wtedy, kiedy zechcesz wrócić do pisania.

A jak tekst będzie wyglądał w przeglądarce? Zapisz plik i naciśnij `F5`. W menu **Widok** znajdziesz **Podgląd Markdown w przeglądarce**, a także polecenia **Zawijanie wierszy** i **Wyłącz zawijanie wierszy**.

[Ćwiczenie 3. Czytamy notatkę i wracamy do pisania](exercises/03-markdown-i-podglad.md)

<!-- lesson: tasks-tables -->
## 4. Zadania i tabele

Zazwyczaj po spotkaniu ktoś ma do kogoś zadzwonić, coś wysłać albo o czymś przypomnieć. Wpisz każdą taką sprawę w osobnym wierszu, zaznacz te wiersze i naciśnij `Ctrl+Shift+F2`.

Kiedy już zadzwonisz, ustaw kursor w odpowiednim wierszu i naciśnij `Ctrl+Shift+X`. Usłyszysz „Wykonane”. Gdyby się okazało, że trzeba jeszcze raz zadzwonić, naciśnij ten sam skrót. Usłyszysz „Niewykonane”. Postęp sprawdzisz przez `Alt+Shift+F2`.

W menu **Przegląd > Zadania** nazwa podpowiada, co możesz zrobić z bieżącym zadaniem. Będzie to **Oznacz jako wykonane** albo **Oznacz jako niewykonane**. W pomocy i w palecie szukaj nazwy **Przełącz wykonanie zadania**.

Jeśli przy każdej sprawie chcesz dopisać nazwisko i termin, przyda się tabela. Wybierz **Wstawianie > Wstaw tabelę…** albo naciśnij `Ctrl+Shift+T`. Wypełnij pola i zatwierdź przez `Ctrl+Enter`. Tabela trafi do dokumentu. Ostatnią zmianę możesz cofnąć przez `Ctrl+Z`.

[Ćwiczenie 4. Dwa zadania i mała tabela](exercises/04-zadania-i-tabela.md)

<!-- lesson: snippets -->
## 5. Snippety, czyli teksty, które często wpisujemy

Ile razy zdarza Ci się wpisywać ten sam podpis, adres czy kilka słów na zakończenie listu? Taki fragment można zapisać raz, nadać mu nazwę i wstawiać w miarę potrzeby. W EdSharpie nazywa się on snippetem.

### Gdzie zapisywać fragmenty

Wybierz **Ustawienia > Opcje konfiguracji…** (`Ctrl+,`). W polu **Folder biblioteki fragmentów** przyciskiem **Przeglądaj…** wskaż istniejący folder, w którym chcesz przechowywać swoje teksty, i zatwierdź wybór. Jeśli pozostawisz pole puste, EdSharp skorzysta z `Snippets\Default`. Jeśli wskażesz folder, który później stanie się niedostępny, program zgłosi błąd.

Z tego samego folderu korzystają polecenia zapisu, wstawiania, edycji i rozwijania fragmentów oraz obsługa tokenów.

### Jak wstawić podpis

1. Zaznacz podpis i naciśnij `Alt+S` (**Zapisz Snippet…**). Nazwij go `podpis`.
2. Przejdź do miejsca, gdzie chcesz go wstawić. Naciśnij `Alt+V` (**Wstaw Snippet…**) i wybierz podpis z listy.
3. Jeżeli chcesz zmienić sam wzór podpisu, naciśnij `Alt+Shift+V` (**Edytuj Snippet…**).

Możesz też wpisać `podpis` i od razu nacisnąć `Ctrl+Shift+Space` (**Rozwiń Snippet**). EdSharp sprawdzi kolejno pełną nazwę, jej początek i fragment. Jeżeli pasuje kilka nazw, wybierzesz jedną z listy. Zwróć uwagę na Shift. Samo `Ctrl+Space` zaznacza ciąg znaków bez spacji.

### Jak przenieść bibliotekę

W menu **Narzędzia > Snippety** wybierz **Eksportuj bibliotekę Snippetów…**. Plik ZIP zapisz poza folderem biblioteki. Na drugim komputerze skorzystaj z polecenia **Importuj bibliotekę Snippetów…**.

Jeżeli masz już fragment o takiej samej nazwie, możesz go pominąć, zachować oba albo zastąpić dotychczasowy z utworzeniem kopii zapasowej. W razie wątpliwości anuluj import. Przed importem zachowaj własną kopię folderu. `Ctrl+Z` cofnie wstawienie podpisu w tekście, ale nie przywróci poprzedniej biblioteki.

[Ćwiczenie 5. Zapisujemy podpis i przenosimy go w pliku ZIP](exercises/05-snippety.md)

<!-- lesson: lists -->
## 6. Porządkowanie i porównywanie list

Na liście uczestników ktoś wpisał tę samą osobę dwa razy, raz wielką, raz małą literą. Zaznacz wiersze z nazwiskami i naciśnij `Alt+Shift+K`. Program pozostawi pierwszą pisownię. `Alt+Shift+O` porządkuje pozycje bez rozróżniania wielkich i małych liter, a `Alt+Shift+Z` odwraca ich kolejność. Zaznacz tylko listę, bo bez zaznaczenia polecenie może objąć cały dokument. Ostatnią zmianę cofniesz przez `Ctrl+Z`.

A jeśli mamy dwie listy, na przykład osób zaproszonych i tych, które już odpowiedziały? Wpisz jedną pod drugą i ustaw kursor w pierwszym wierszu drugiej listy. Do pierwszej należy wszystko powyżej kursora, do drugiej cały bieżący wiersz i dalsza część dokumentu.

- `Alt+Shift+G` – kto z pierwszej listy nie figuruje na drugiej?
- `Alt+Shift+Q` – kto jest na obu listach?

Wynik pojawi się w nowym oknie. Przy porównywaniu wielkość liter ma znaczenie. W wyniku pozostaną kolejność i powtórzenia z pierwszej listy. Oba polecenia znajdziesz w menu **Narzędzia > Przekształcenia tekstu**.

[Ćwiczenie 6. Dlaczego Ala i ala dają różne wyniki](exercises/06-listy.md)

<!-- lesson: transform-files -->
## 7. Ta sama poprawka w kilku plikach

Zanim poprawisz coś w kilku plikach naraz, sprawdź, w ilu miejscach EdSharp zamierza to zrobić. Do pierwszej próby przygotuj kopie w osobnym folderze. W nowym dokumencie wpisz pełne ścieżki do kopii, każdą w osobnym wierszu.

Naciśnij `Alt+=` lub wybierz **Narzędzia > Przekształcenia tekstu > Przekształć pliki**. Wskaż plik `.inix` z opisem zmian. Do wyboru masz trzy możliwości.

- **Test** – policzy dopasowania, zostawiając pliki bez zmian. Od tego zacznij.
- **Run** – zapisze zmiany w plikach, w których znalazł szukany tekst.
- **Verbose** – również zapisze zmiany, a dodatkowo poda nazwy sekcji i liczbę dopasowań.

Sekcja z `Extract=true` zbiera dopasowania do schowka bez zmieniania plików. Nie cofniesz jednym poleceniem poprawek w wielu plikach. Zachowaj oryginały, żeby w razie potrzeby móc ponowić próbę na świeżych kopiach.

[Ćwiczenie 7. Usuwamy zbędne spacje na końcu wierszy](exercises/07-transform-files.md)

<!-- lesson: updates-settings-and-file-lists -->
## 8. Pomoc, aktualizacje, ustawienia i listy plików

### Jak wrócić do tego podręcznika

Naciśnij `Ctrl+Alt+F1` albo wybierz **Pomoc > Podręcznik**. W polskiej wersji EdSharpa otworzy się podręcznik po polsku, w angielskiej po angielsku. Do czytania nie potrzebujesz internetu. Samo `F1` (**Pomoc > Dokumentacja**) otwiera plik `EdSharp.htm`, a skrót **EdSharpNG Tutorial** w menu Start prowadzi do starszego `Tutorial.htm`.

### Co się stanie z otwartymi dokumentami przy aktualizacji

Naciśnij `F11` (**Pomoc > Aktualizacja wersji**). EdSharp pobierze instalator i porówna jego sumę SHA-256 z opublikowaną. Jeśli się nie zgadzają, instalator się nie uruchomi.

Przed zamknięciem programu na czas zaakceptowanej aktualizacji EdSharp zapamięta tekst otwartych dokumentów, zaznaczenia i zakładki, żeby odtworzyć je po aktualizacji. Ta kopia służy tylko do tego jednego przejścia między wersjami. Ważne pliki zapisz też we własnym zakresie.

Opcja **Automatycznie instaluj sprawdzoną aktualizację przy następnym zwykłym uruchomieniu** jest domyślnie wyłączona. Jeśli ją włączysz, EdSharp może wcześniej pobrać i sprawdzić instalator w tle. Zainstaluje przygotowaną aktualizację przy kolejnym zwykłym uruchomieniu, przed otwarciem dokumentu. Pominie ją, gdy odzyskujesz pracę albo otwierasz plik z wiersza polecenia.

### Co po przerwie w pracy albo po awarii

W menu **Ustawienia > Ciągłość pracy** znajdziesz dwie przydatne opcje.

- **Restore open files and cursor positions on startup** – przy kolejnym uruchomieniu wrócisz do otwartych plików i miejsc, w których skończyłeś czytać.
- **Auto save a recovery copy of unsaved changes** – EdSharp zapisuje osobną kopię zmian w swoim katalogu danych. Przyda się choćby po zaniku zasilania. Plik na dysku pozostaje bez zmian, dopóki sam go nie zapiszesz.

Jeśli chcesz zachować cały profil, zamknij EdSharp i skopiuj `%APPDATA%\EdSharp` w bezpieczne miejsce. Osobno skopiuj dokumenty, fragmenty i pliki konfiguracji, które trzymasz poza tym folderem. Przed przywróceniem profilu zamknij program i zachowaj kopię obecnego folderu.

### Jak przenieść skróty na drugi komputer

Wybierz **Ustawienia > Eksportuj ustawienia…** i zapisz `EdSharpNG-settings.json` poza folderem profilu. Na drugim komputerze wybierz **Ustawienia > Importuj ustawienia…**. Program zachowa kopię dotychczasowego pliku ustawień, jeśli taki plik istnieje. Zaimportowane skróty zastąpią dotychczasowe od razu. Część ustawień interfejsu zacznie działać po ponownym uruchomieniu programu.

W pliku znajdziesz wybrane ustawienia i przypisania skrótów. Poza nim zostają dokumenty, historia, listy ostatnich i ulubionych plików, tokeny, dane sesji i odzyskiwania, dzienniki diagnostyczne oraz decyzja o automatycznej instalacji. Import nie zmienia dokumentów ani historii. Jeżeli używany plik `EdSharp.inix` narzuca wartość którejś z importowanych opcji, program przerwie cały import. Sprawdź tę konfigurację przed kolejną próbą.

### Pamiętam tylko kawałek nazwy pliku

Otwórz listę **Ostatnie** (`Alt+R`) albo **Ulubione** (`Alt+L`). Szukasz pliku o nazwie `Audio`? Naciśnij szybko po sobie `A` i `U`. EdSharp szuka początku nazwy pliku, pomijając nazwę folderu. Podobnie możesz poruszać się po innych listach wyboru. Jeśli kolejne powtórzenie tej samej litery nie pasuje już do dłuższej nazwy, przejdziesz do następnej pozycji zaczynającej się tą literą.

A gdy pamiętasz tylko środek nazwy, naciśnij `Ctrl+J` i wpisz ten fragment. Wielkość liter nie ma znaczenia. `F3` prowadzi do następnego trafienia, `Shift+F3` do poprzedniego. Listę bez wybierania pliku zamkniesz klawiszem `Escape`.

## O podręczniku

To roboczy opis polskiego i angielskiego menu. Jeśli nazwy poleceń lub komunikaty czytnika ekranu różnią się u Ciebie od podanych, przy zgłoszeniu podaj wersję programu, użyty skrót i to, co usłyszałeś.
