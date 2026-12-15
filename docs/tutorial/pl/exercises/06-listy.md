# Ćwiczenie 6. Czy Ala i ala to ta sama osoba?

W nowym dokumencie wpisz cztery wiersze.

```text
Ala
ala
Ola
Ala
```

Zaznacz je i naciśnij `Alt+Shift+K`. Zostaną `Ala` i `Ola`. Przy usuwaniu powtórzeń EdSharp zachowuje pierwszą pisownię imienia.

Cofnij zmianę przez `Ctrl+Z`, zaznacz ponownie cztery wiersze i uporządkuj je przez `Alt+Shift+O`. Przy sortowaniu wielkość liter również nie ma znaczenia. Cofnij zmianę, jeszcze raz zaznacz te wiersze i naciśnij `Alt+Shift+Z`, żeby odwrócić ich kolejność.

## A jak będzie przy porównywaniu?

Zastąp dotychczasową treść sześcioma wierszami.

```text
Ala
ala
Ola
Ala
Ala
ola
```

Ustaw kursor na początku piątego wiersza. Pierwsze cztery wiersze to jedna lista, ostatnie dwa to druga.

1. Naciśnij `Alt+Shift+G`. W nowym oknie przeczytasz `ala` i `Ola`. Tej pisowni brakuje na drugiej liście. Zamknij okno wyniku bez zapisywania.
2. Sprawdź, czy kursor jest w piątym wierszu, i naciśnij `Alt+Shift+Q`. Tym razem otrzymasz dwa wiersze z imieniem `Ala`. Zamknij również to okno bez zapisywania.

Przy porównywaniu wielkość liter ma znaczenie. W wyniku zachowały się oba wystąpienia imienia z pierwszej listy. Listy, które porównywałeś, pozostały bez zmian.

[Wróć do podręcznika](../podrecznik.md)
