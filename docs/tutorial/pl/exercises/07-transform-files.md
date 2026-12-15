# Ćwiczenie 7. Usuwamy spacje z końców wierszy

Utwórz folder `transform-kopie`. Skopiuj do niego dwa niewielkie pliki `.md`. Na końcu kilku wierszy w kopiach dopisz po parę spacji i zapisz zmiany. Dzięki temu będzie wiadomo, czego się spodziewać przy wyszukiwaniu.

W osobnym pliku `usun-spacje.inix` zapisz poniższy tekst. Po ostatnim znaku równości niczego nie dopisuj.

```ini
[Trim trailing whitespace]
Options=multiline
Find=[ \t]+$
Replace=
```

W nowym dokumencie wpisz pełne ścieżki do obu kopii, po jednej w wierszu. Sprawdź, czy w obu ścieżkach występuje `transform-kopie`.

## Najpierw policzmy poprawki

Naciśnij `Alt+=`, wybierz plik `usun-spacje.inix` i skorzystaj z opcji **Test**. Usłyszysz nazwy plików, nazwę sekcji i liczbę dopasowań. Spacje w obu kopiach powinny jeszcze być na swoim miejscu.

Jeśli wynik się zgadza, powtórz operację, tym razem wybierając **Run**. Puste pole `Replace` oznacza, że znalezione spacje i tabulatory mają zniknąć. **Verbose** zrobi to samo, podając przy okazji więcej informacji. Obie opcje zapisują pliki z dopasowaniami.

Gdybyś chciał jedynie zebrać dopasowania w schowku, użyj osobnej sekcji z `Extract=true`. Działanie tej sekcji nie zmienia plików.

Nie da się cofnąć zmian we wszystkich plikach jednym skrótem. Jeżeli zechcesz powtórzyć ćwiczenie, zrób nowe kopie z zachowanych oryginałów.

[Wróć do podręcznika](../podrecznik.md)
