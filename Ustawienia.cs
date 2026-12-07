// Ustawienia.cs -- OKNO USTAWIEN Z POLAMI WYBORU ZAMIAST POL TEKSTOWYCH.
//
// POLECENIE MICHALA KASPERCZAKA (13.09.2026, zadanie 7 z jego listy):
// "Ctrl, przecinek, ustawienia.  Tam wszystkie ustawienia maja wartosci do
// wpisywania w polach tekstowych.  Chodzi mi o to, zeby to byly normalne opcje
// w formie checkbox, pola kombi, takie jak we wszystkich aplikacjach.  Czyli
// trzeba przelowic te wartosci numeryczne na normalne pola edycyjne z wyborem,
// nie edycyjne tylko pola z wyborem okreslonych wartosci.  Jezeli masz
// watpliwosci co i jak robic, to mozesz wrocic do programu AMC."
//
// Wzor z AMC (SettingsWindow.xaml) zmierzony przed napisaniem tego pliku:
// CheckBox z Content i podkreslnikiem klawisza dostepu, listy wyboru z
// gotowymi pozycjami, opcje podrzedne wciete pod swoim przelacznikiem.
// Tutaj to samo, tylko w WinForms przez LbcDialog, bo EdSharp nie ma XAML.
//
// CO BYLO PRZED TA ZMIANA: Dialog.MultiInput dawal 27 POL TEKSTOWYCH, po
// jednym na kazdy klucz sekcji [Options], z nazwa klucza jako etykieta.
// Czlowiek mial wpisac recznie "Y", "N", "\t", "\n----------\n\f\n" albo numer
// strony kodowej -- czyli musial znac zapis z pliku ini na pamiec.  Zadnej
// podpowiedzi, zadnej kontroli, literowka w "Y" cicho wylaczala funkcje.
//
// ZASADA TEGO PLIKU: KAZDE ustawienie, ktore ma skonczony zbior sensownych
// wartosci, dostaje przelacznik albo liste wyboru.  Pole tekstowe zostaje
// TYLKO tam, gdzie wartosc jest naprawde dowolnym tekstem (polecenie
// kompilatora, wzorzec wyrazenia regularnego, format daty) -- i nawet tam
// obok stoi lista gotowych wzorcow, gdy takie istnieja.
//
// PULAPKA, KTORA ROZSTRZYGA KSZTALT KODU: wartosci w pliku ini sa
// NIEJEDNORODNE.  Wlaczone to raz "Y", raz "y", raz "Yes"; wciecie to "\t"
// zapisane DWOMA znakami (backslash i t), a nie tabulator; kodowanie to raz
// nazwa ("cp1250"), raz numer ("1250").  Dlatego czytanie idzie przez
// funkcje tolerancyjne (CzyWlaczone, PozycjaDlaWartosci), a zapis ZAWSZE
// pisze postac kanoniczna.  Nie wolno tu "poprawiac" pliku na wejsciu: kto ma
// na dysku "yes", ten ma dzialajace ustawienie i nie moze go stracic przez to,
// ze otworzyl okno i nacisnal Anuluj.
//
// DRUGA PULAPKA: klucz E&xtraSpeech w [Options] ma ampersand w NAZWIE (to
// pozostalosc po znaczniku klawisza dostepu w starym oknie).  Lista kluczy
// czytana z pliku poda go wlasnie tak.  Ten klucz zostal wycofany, wiec go
// pomijamy -- ale nazwy kluczy porownujemy po zdjeciu ampersandu, zeby zaden
// inny klucz nie wpadl w te sama pulapke w przyszlosci.
//
// TRZECIA PULAPKA JUZ NIE ISTNIEJE: opcje byly TAKZE per-kompilator (sekcja
// [Options] w <Kompilator>.ini) i stare okno musialo pilnowac, do ktorego pliku
// pisze.  Caly mechanizm plikow per-kompilator zniknal 16.09.2026 razem
// z poleceniami budowania kodu (docs/CO-USUWAMY.md 2.3), wiec jest teraz JEDEN
// plik ustawien.  Manual Options (Alt+Shift+M) dalej otwiera go do recznej
// edycji i jest jedyna droga do kluczy, ktorych to okno nie pokazuje --
// dlatego przycisk "Edit file" prowadzi wprost tam, zamiast kazac szukac
// osobnej komendy w menu.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Drawing;
using System.ComponentModel;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using EdSharp;
using Homer;

// Jedno ustawienie w oknie: jak sie nazywa w pliku, jak brzmi po ludzku,
// jakiego jest rodzaju i jakie ma dopuszczalne wartosci.
public class Opcja
{
    public string Klucz;          // nazwa w pliku ini
    public string Etykieta;       // z & przed litera klawisza dostepu
    public string Podpowiedz;     // czytana przy wejsciu w pole
    public string Rodzaj;         // "przelacznik", "lista", "liczba", "tekst"
    public string[] Nazwy;        // pozycje listy widziane przez czlowieka
    public string[] Wartosci;     // co idzie do pliku dla kazdej pozycji
    public int Min, Max;          // granice dla rodzaju "liczba"
    public string Domyslna;       // wartosc fabryczna
    public bool Zaawansowana;     // idzie na koniec, pod nagłowek
    public string WlasnyPrzycisk, WlasnePole;

    public Opcja(string sKlucz, string sEtykieta, string sRodzaj, string sPodpowiedz)
    {
        Klucz = sKlucz; Etykieta = JezykInterfejsu.Tekst(sEtykieta); Rodzaj = sRodzaj; Podpowiedz = JezykInterfejsu.Tekst(sPodpowiedz);
        Min = 0; Max = 1000; Domyslna = ""; Zaawansowana = false;
    }
}

public class Ustawienia
{
    public const string KluczHtml = "HtmlOpenMode";
    internal const string KluczRegul = "ViewLevels";
    internal const string KluczCzcionki = "FontDefault";
    internal const string SekcjaZnacznikow = "Tokens";
    // Not a legal Windows path; legacy values stay in their original format.
    const string PrefiksTekstu = "|EdSharpText1|";

    internal static void ZastosujCzcionke(Control control, string value)
    {
        int comma = value.LastIndexOf(',');
        if (comma < 0) return;
        int color = value.IndexOf('=', comma + 1);
        if (color >= 0) {
            try { control.ForeColor = Util.String2Color(value.Substring(color + 1)); }
            catch { } // Keep the system colour when a legacy value is invalid.
        }
        string font = value.Substring(0, comma);
        try {
            control.Font = font.StartsWith("v2:", StringComparison.Ordinal)
                ? (Font)TypeDescriptor.GetConverter(typeof(Font)).ConvertFromInvariantString(font.Substring(3))
                : Util.String2Font(font);
        }
        catch { } // Keep the system font when a legacy value is invalid.
    }

    internal static string NazwaUstawieniaCzcionki()
    {
        return T("Text appearance in the editor", "Wygląd tekstu w edytorze");
    }

    internal static string EdytujCzcionke(Form owner, string original)
    {
        string draft = original;
        using (LbcDialog dlg = new LbcDialog(NazwaUstawieniaCzcionki(), owner)) {
            dlg.addLabel(T("This changes how text looks in newly opened editor windows. It does not format Markdown or plain text files.", "To ustawienie zmienia wygląd tekstu w nowo otwieranych oknach edytora. Nie formatuje plików Markdown ani zwykłego tekstu."));
            TextBox summary = dlg.addInputBox(T("Current font and colour", "Bieżąca czcionka i kolor"), "", null);
            summary.ReadOnly = true;
            Button reset = null;
            Action update = delegate {
                reset.Enabled = draft.Length > 0;
                if (draft.Length == 0) summary.Text = T("System font and colour", "Czcionka i kolor systemu");
                else using (RichTextBox preview = new RichTextBox()) {
                    ZastosujCzcionke(preview, draft);
                    summary.Text = preview.Font.Name + ", " + preview.Font.SizeInPoints.ToString("0.##") + " pt, #"
                        + (preview.ForeColor.ToArgb() & 0xFFFFFF).ToString("X6", CultureInfo.InvariantCulture);
                }
            };
            dlg.addActionButton(T("&Choose font and colour…", "&Wybierz czcionkę i kolor…"), null, delegate {
                using (RichTextBox preview = new RichTextBox())
                using (FontDialog picker = new FontDialog()) {
                    ZastosujCzcionke(preview, draft);
                    picker.Font = preview.Font;
                    picker.Color = preview.ForeColor;
                    picker.ShowColor = true;
                    picker.FontMustExist = true;
                    if (picker.ShowDialog(dlg.form) != DialogResult.OK) return;
                    draft = ZapisCzcionki(picker.Font, picker.Color);
                    update(); summary.Focus();
                }
            });
            reset = dlg.addActionButton(T("&Use system font and colour", "&Użyj czcionki i koloru systemu"), null, delegate {
                draft = ""; update(); summary.Focus();
            });
            update();
            return dlg.runOkCancel() ? draft : original;
        }
    }

    internal static string ZapisCzcionki(Font font, Color color)
    {
        return "v2:" + TypeDescriptor.GetConverter(typeof(Font)).ConvertToInvariantString(font)
            + ",Color=#" + (color.ToArgb() & 0xFFFFFF).ToString("X6", CultureInfo.InvariantCulture);
    }

    internal static bool OdczytajDoslownyZnacznik(string value, out string text)
    {
        text = null;
        if (!value.StartsWith(PrefiksTekstu, StringComparison.Ordinal)) return false;
        string payload = value.Substring(PrefiksTekstu.Length);
        // Keep the new value inline even when the optional .inix layer is active.
        payload = payload.PadRight(payload.Length + ((4 - payload.Length % 4) % 4), '=');
        try { text = new UTF8Encoding(false, true).GetString(Convert.FromBase64String(payload)); return true; }
        catch (FormatException) { return false; }
        catch (DecoderFallbackException) { return false; }
    }

    internal static string NazwaUstawieniaZnacznikow() { return T("Text tokens", "Znaczniki tekstowe"); }

    internal static List<KeyValuePair<string, string>> OdczytajZnaczniki()
    {
        List<KeyValuePair<string, string>> result = new List<KeyValuePair<string, string>>();
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string key in App.ReadSectionKeys(SekcjaZnacznikow)) {
            if (seen.Add(key)) result.Add(new KeyValuePair<string, string>(key, App.ReadValue(SekcjaZnacznikow, key, "")));
        }
        return result;
    }

    internal static List<KeyValuePair<string, string>> EdytujZnaczniki(Form owner,
        List<KeyValuePair<string, string>> draft, List<KeyValuePair<string, string>> saved)
    {
        var tokens = new List<KeyValuePair<string, string>>(draft);
        string title = NazwaUstawieniaZnacznikow();
        using (LbcDialog dlg = new LbcDialog(title, owner)) {
            dlg.addLabel(T("For example, enter %Signature% in a document and use Replace Tokens. Changes are saved when you confirm Settings.",
                "Na przykład wpisz %Podpis% w dokumencie i użyj polecenia zastępowania znaczników. Zmiany zapiszą się po zatwierdzeniu Ustawień."));
            ListBox list = dlg.addPickBox(title, null, null, null);
            list.SelectionMode = SelectionMode.One;
            foreach (var token in tokens) list.Items.Add("%" + token.Key + "%");
            Button edit = null, remove = null;
            Action<bool> modify = editing => {
                int index = editing ? list.SelectedIndex : -1;
                if (editing && index < 0) return;
                string key = editing ? tokens[index].Key : "";
                string raw = editing ? tokens[index].Value : "", value;
                bool literal = OdczytajDoslownyZnacznik(raw, out value);
                bool legacy = editing && !literal;
                if (!literal) value = raw;
                string initial = value;
                bool oldMode = legacy;
                while (true) {
                    using (LbcDialog form = new LbcDialog(editing ? T("Edit token", "Zmień znacznik") : T("Add token", "Dodaj znacznik"), dlg.form)) {
                        TextBox name = form.addInputBox(T("&Token name", "&Nazwa znacznika"), key, T("Use letters A–Z, digits and underscores, without percent signs.", "Użyj liter A–Z, cyfr i podkreślenia, bez znaków procentu."));
                        name.ReadOnly = editing;
                        TextBox text = form.addMemoBox(T("&Replacement text", "&Tekst zastępczy"), value, null);
                        CheckBox legacyBox = null;
                        if (editing && oldMode) legacyBox = form.addCheckBox(T("&Keep legacy syntax", "&Zachowaj starszą składnię"), legacy,
                            T("Old definitions can refer to snippet files or use backslash escapes. Clear this for literal text.", "Starsze definicje mogą wskazywać plik fragmentu lub używać sekwencji z ukośnikiem. Odznacz, aby użyć dosłownego tekstu."));
                        if (editing) form.setInitialFocus(text);
                        if (!form.runOkCancel()) return;
                        if (!editing) key = name.Text.Trim();
                        value = text.Text; legacy = legacyBox != null && legacyBox.Checked;
                    }
                    if (!editing && (!Regex.IsMatch(key, @"\A[A-Za-z0-9_]{1,64}\z") || tokens.Exists(t => String.Equals(t.Key, key, StringComparison.OrdinalIgnoreCase)))) {
                        Blad(dlg.form, T("Enter a unique name of up to 64 letters A–Z, digits or underscores.", "Wpisz unikalną nazwę: do 64 liter A–Z, cyfr lub podkreśleń."));
                        continue;
                    }
                    // Win32 treats INI keys case insensitively even across separate visits to this dialog.
                    if (!editing && saved.Exists(t => t.Key != key && String.Equals(t.Key, key, StringComparison.OrdinalIgnoreCase))) {
                        Blad(dlg.form, T("Confirm the removal in Settings before reusing this name with a different spelling.", "Aby użyć tej nazwy z inną wielkością liter, najpierw zatwierdź usunięcie w Ustawieniach."));
                        continue;
                    }
                    if (editing && initial == value && legacy == oldMode) return;
                    if (legacy && (value.IndexOfAny(new[] {'\r', '\n', '\0'}) >= 0 || Encoding.Default.GetString(Encoding.Default.GetBytes(value)) != value)) {
                        Blad(dlg.form, T("A legacy definition must be one line in the system encoding. Clear ‘Keep legacy syntax’ for Unicode or multiple lines.", "Starsza definicja musi mieścić się w jednym wierszu w kodowaniu systemu. Odznacz „Zachowaj starszą składnię”, aby użyć całego Unicode lub wielu wierszy."));
                        continue;
                    }
                    string stored = legacy ? value : PrefiksTekstu + Convert.ToBase64String(Encoding.UTF8.GetBytes(value)).TrimEnd('=');
                    if (stored.Length > 16000) {
                        Blad(dlg.form, T("The replacement text is too long.", "Tekst zastępczy jest za długi."));
                        continue;
                    }
                    var token = new KeyValuePair<string, string>(key, stored);
                    if (editing) tokens[index] = token;
                    else { index = tokens.Count; tokens.Add(token); list.Items.Add("%" + key + "%"); }
                    list.SelectedIndex = index; list.Focus(); return;
                }
            };
            Button add = dlg.addActionButton(T("&Add token…", "&Dodaj znacznik…"), null, delegate { modify(false); });
            edit = dlg.addActionButton(T("&Edit text…", "&Zmień treść…"), null, delegate { modify(true); });
            remove = dlg.addActionButton(T("&Remove token", "&Usuń znacznik"), null, delegate {
                int index = list.SelectedIndex;
                if (index < 0) return;
                tokens.RemoveAt(index); list.Items.RemoveAt(index);
                if (list.Items.Count == 0) add.Focus();
                else { list.SelectedIndex = Math.Min(index, list.Items.Count - 1); list.Focus(); }
            });
            list.SelectedIndexChanged += delegate { edit.Enabled = remove.Enabled = list.SelectedIndex >= 0; };
            edit.Enabled = remove.Enabled = false;
            if (tokens.Count == 0) dlg.setInitialFocus(add); else list.SelectedIndex = 0;
            return dlg.runOkCancel() ? tokens : draft;
        }
    }

    internal static bool ZapiszZnacznik(string key, string value)
    {
        if (value == null) {
            if (!App.DeleteKey(SekcjaZnacznikow, key)) return false;
            Inix.syncWrite(App.IniFile, SekcjaZnacznikow, key, "");
            return !Array.Exists(App.ReadSectionKeys(SekcjaZnacznikow), k => String.Equals(k, key, StringComparison.OrdinalIgnoreCase));
        }
        return App.WriteValue(SekcjaZnacznikow, key, value)
            && App.ReadValue(SekcjaZnacznikow, key, "") == value
            && Array.Exists(App.ReadSectionKeys(SekcjaZnacznikow), k => String.Equals(k, key, StringComparison.Ordinal));
    }

    internal static string Odczytaj(Opcja o)
    {
        if (o.Klucz == KluczHtml) return OdczytajWyborHtml(App.ReadOption(KluczHtml, ""), App.ReadOption(KluczRegul, ""));
        if (o.Klucz == "AnnounceIndentChanges")
            return App.ReadOption(o.Klucz, Kanoniczne(!App.ReadOption("E&xtraSpeech", "Y").Contains("-")));
        return App.ReadOption(o.Klucz, o.Domyslna);
    }

    internal static bool StanPola(Opcja o, string s)
    {
        if (o.Klucz == "CheckUpdateOnStartup" || o.Klucz == "CheckComponentsOnStartup")
            return !s.StartsWith("n", StringComparison.OrdinalIgnoreCase);
        if (o.Klucz == "SpellUseWord") return s.StartsWith("y", StringComparison.OrdinalIgnoreCase);
        if (o.Klucz == "DialogSpeechDelayMs") return UzywajDostepnychOkien(s);
        return CzyWlaczone(s);
    }

    internal static bool UzywajDostepnychOkien(string s)
    {
        int n;
        return !Int32.TryParse(s, out n) || n != 0;
    }

    static string T(string en, string pl) { return JezykInterfejsu.Wybierz(en, pl); }

    static void Blad(Form owner, string message)
    {
        using (LbcDialog dlg = new LbcDialog(T("Check the value", "Sprawdź wartość"), owner)) {
            TextBox text = dlg.addMemo(message, null);
            text.ReadOnly = true;
            text.AccessibleName = T("Message", "Wiadomość");
            dlg.setInitialFocus(text);
            dlg.runWithButtons(new[] { "OK" }, false);
        }
    }

    internal static void ZmienWlasnaWartosc(Form owner, Opcja o, ComboBox box)
    {
        List<string> values = new List<string>((string[])box.Tag);
        int selected = box.SelectedIndex;
        if (selected < 0) return;
        string value = values[selected];
        while (true) {
            using (LbcDialog dlg = new LbcDialog(JezykInterfejsu.Tekst(o.WlasnyPrzycisk).TrimEnd('…'), owner)) {
                TextBox input = dlg.addInputBox(JezykInterfejsu.Tekst(o.WlasnePole), value, o.Podpowiedz);
                if (!dlg.runOkCancel()) return;
                value = input.Text;
            }
            string valid = value;
            if (o.Klucz == "ExtensionDefault") valid = value.Trim().TrimStart('.');
            if (o.Klucz == "YieldEncoding") valid = value.Trim();
            if (!PoprawnaWartosc(o.Klucz, valid)) {
                Blad(owner, T("Enter a valid value of up to 259 characters.", "Wpisz poprawną wartość o długości do 259 znaków."));
                continue;
            }
            // Replace the one custom entry, or choose the matching preset.
            if (values.Count > o.Wartosci.Length) {
                values.RemoveAt(o.Wartosci.Length);
                box.Items.RemoveAt(o.Wartosci.Length);
            }
            int index = PozycjaDlaWartosci(o, valid);
            if (index < 0) {
                values.Add(valid);
                index = box.Items.Add(T("Custom: ", "Własna wartość: ") + valid);
            }
            box.Tag = values.ToArray();
            box.SelectedIndex = index;
            return;
        }
    }

    internal static bool PoprawnaWartosc(string key, string value)
    {
        if (value.Length > 259 || value.IndexOfAny(new[] { '\r', '\n', '\0' }) >= 0) return false;
        try {
            switch (key) {
                case "ExtensionDefault": return PoprawneRozszerzenie(value);
                case "IndentUnit": return Regex.IsMatch(value, @"\A(?: |\\t|\t)+\z");
                case "BraceMatch": return value.Length == 2;
                case "DateFormat": case "TimeFormat": if (value != "0") DateTime.Now.ToString(value); break;
                case "LimitItem": if (value.Length == 0) return false; new Regex(Util.Literalize(value)); break;
                case "YieldEncoding": MdiChild.ResolveYieldEncoding(value); break;
            }
            return true;
        }
        catch (ArgumentException) { return false; }
        catch (FormatException) { return false; }
        catch (NotSupportedException) { return false; }
        catch (OverflowException) { return false; }
    }

    static bool PoprawneRozszerzenie(string ext)
    {
        return ext.Length > 0 && ext.Length <= 64 && Regex.IsMatch(ext, @"\A[A-Za-z0-9_+\-]+\z");
    }

    static string RozszerzenieReguly(string rule)
    {
        int colon = rule.IndexOf(':');
        return colon > 0 ? rule.Substring(0, colon) : "";
    }

    static string NazwaReguly(string rule, string[] actions)
    {
        string ext = RozszerzenieReguly(rule);
        if (ext.Length == 0) return T("Older entry: ", "Starszy wpis: ") + rule;
        string value = rule.Substring(ext.Length + 1);
        int n;
        return "." + ext + ": " + (Int32.TryParse(value, out n) && (n == 0 || n == 1) ? actions[n] : T("Older value: ", "Starsza wartość: ") + value);
    }

    internal static string EdytujReguly(Form owner, string original)
    {
        string[] actions = { T("Open without conversion", "Otwórz bez konwersji"), T("Use import options", "Użyj opcji importu") };
        List<string> rules = new List<string>(original.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        bool changed = false;
        string title = T("File opening rules", "Reguły otwierania plików");
        using (LbcDialog dlg = new LbcDialog(title, owner)) {
            dlg.addLabel(T("No rule for an extension means the usual behavior. The HTML choice in Settings can override these rules for Control+O.",
                "Bez reguły dla rozszerzenia obowiązuje zwykłe zachowanie. Ustawienie HTML może zastąpić te reguły dla Ctrl+O."));
            ListBox list = dlg.addPickBox(title, null, null, null);
            list.SelectionMode = SelectionMode.One;
            Button edit = null, remove = null;

            Action<int> refresh = index => {
                list.BeginUpdate();
                list.Items.Clear();
                foreach (string rule in rules) list.Items.Add(NazwaReguly(rule, actions));
                if (list.Items.Count > 0) list.SelectedIndex = Math.Min(Math.Max(0, index), list.Items.Count - 1);
                list.EndUpdate();
                edit.Enabled = remove.Enabled = list.Items.Count > 0;
            };
            Action<bool> modify = editing => {
                int index = editing ? list.SelectedIndex : -1;
                if (editing && index < 0) return;
                string ext = editing ? RozszerzenieReguly(rules[index]) : "";
                int mode = 1, oldMode;
                if (editing && ext.Length > 0 && Int32.TryParse(rules[index].Substring(ext.Length + 1).Split(':')[0], out oldMode) && oldMode == 0) mode = 0;
                while (true) {
                    using (LbcDialog form = new LbcDialog(editing ? T("Edit opening rule", "Zmień regułę otwierania") : T("Add opening rule", "Dodaj regułę otwierania"), dlg.form)) {
                        TextBox extBox = form.addInputBox(T("File extension", "Rozszerzenie pliku"), ext,
                            T("For example: rst or .rst.", "Na przykład: rst albo .rst."));
                        ComboBox modeBox = form.addComboPickBox(T("Opening action", "Sposób otwierania"), actions, actions[mode], null);
                        if (!form.runOkCancel()) return;
                        ext = extBox.Text.Trim().TrimStart('.'); mode = modeBox.SelectedIndex;
                    }
                    if (!PoprawneRozszerzenie(ext)) {
                        Blad(dlg.form, T("Use up to 64 letters A–Z, digits, underscores, plus signs or hyphens.", "Użyj do 64 liter A–Z, cyfr albo znaków: podkreślenie, plus i łącznik."));
                        continue;
                    }
                    int existing = rules.FindIndex(r => String.Equals(RozszerzenieReguly(r), ext, StringComparison.OrdinalIgnoreCase));
                    if (existing >= 0 && existing != index) {
                        Blad(dlg.form, T("This extension already has a rule. Select it from the list to change it.", "To rozszerzenie ma już regułę. Wybierz ją z listy, aby ją zmienić."));
                        continue;
                    }
                    string replacement = ext + ":" + mode;
                    if (editing && rules[index] == replacement) return;
                    if (editing) rules[index] = replacement;
                    else { index = rules.Count; rules.Add(replacement); }
                    changed = true; refresh(index); list.Focus(); return;
                }
            };
            Button add = dlg.addActionButton(T("Add rule…", "Dodaj regułę…"), null, delegate { modify(false); });
            edit = dlg.addActionButton(T("Edit rule…", "Zmień regułę…"), null, delegate { modify(true); });
            remove = dlg.addActionButton(T("Remove rule", "Usuń regułę"),
                T("Removes the selected rule. It is not saved until you confirm Settings.", "Usuwa wybraną regułę. Zmiana zapisze się dopiero po zatwierdzeniu Ustawień."), delegate {
                int index = list.SelectedIndex;
                if (index < 0) return;
                rules.RemoveAt(index); changed = true; refresh(index);
                if (list.Items.Count > 0) list.Focus(); else add.Focus();
            });
            refresh(0);
            if (list.Items.Count == 0) dlg.setInitialFocus(add);
            if (!dlg.runOkCancel() || !changed) return original;
            string result = String.Join(" ", rules.ToArray());
            if (result.Length <= 16000) return result;
            Blad(owner, T("There are too many opening rules. No rule was changed.", "Za dużo reguł otwierania. Żadna reguła nie została zmieniona."));
            return original;
        }
    }

    public static bool CzyHtml(string rozszerzenie)
    {
        return rozszerzenie == "html" || rozszerzenie == "htm" || rozszerzenie == "xhtml";
    }

    public static string TrybOtwieraniaHtml(string ustawienie, string stareReguly, string rozszerzenie)
    {
        string tryb = ustawienie.Trim().ToLowerInvariant();
        if (tryb == "source" || tryb == "ask") return tryb;
        // Brak nowego wyboru: respektuj pierwszy poprawny, dokładny wpis dla
        // rozszerzenia. Nie szukaj podciągu: xhtml:0 nie dotyczy html.
        foreach (string wpis in stareReguly.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)) {
            string[] czesci = wpis.Split(':');
            int poziom;
            if (czesci.Length == 2 && String.Equals(czesci[0], rozszerzenie, StringComparison.OrdinalIgnoreCase)
                && Int32.TryParse(czesci[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out poziom))
                return poziom == 0 ? "source" : "legacy-import";
        }
        return "ask";
    }

    public static string OdczytajWyborHtml(string ustawienie, string stareReguly)
    {
        string html = TrybOtwieraniaHtml(ustawienie, stareReguly, "html");
        return html != "legacy-import" && html == TrybOtwieraniaHtml(ustawienie, stareReguly, "htm") && html == TrybOtwieraniaHtml(ustawienie, stareReguly, "xhtml") ? html : "";
    }

    // ---------- czytanie wartosci z pliku, tolerancyjnie ----------

    // Wlaczone: "Y", "y", "yes", "Tak", "1", "on".  Cokolwiek innego (w tym
    // pusta wartosc i literowka) znaczy wylaczone -- tak samo jak czyta to
    // reszta programu, np. ReadOption("WordWrap", "Y") ... == "Y".
    public static bool CzyWlaczone(string sWartosc)
    {
        if (sWartosc == null) return false;
        string s = sWartosc.Trim().Trim('"').ToLower();
        if (s.Length == 0) return false;
        return s.StartsWith("y") || s.StartsWith("t") || s == "1" || s == "on";
    }

    public static string Kanoniczne(bool bWlaczone) { return bWlaczone ? "Y" : "N"; }

    // Ktora pozycja listy odpowiada wartosci z pliku.  Porownanie bez
    // wielkosci liter i bez cudzyslowow, bo plik bywa pisany recznie.
    // -1 = wartosc nieznana temu oknu (czlowiek wpisal cos wlasnego).
    public static int PozycjaDlaWartosci(Opcja o, string sWartosc)
    {
        if (o.Wartosci == null) return -1;
        string s = string.Equals(o.Klucz, "InterfaceLanguage", StringComparison.OrdinalIgnoreCase)
            ? (sWartosc ?? "").Trim().Trim('"').Trim() : (sWartosc ?? "");
        for (int i = 0; i < o.Wartosci.Length; i++)
            if (string.Equals(s, o.Wartosci[i], StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }

    // Nazwa klucza bez ampersandu klawisza dostepu (patrz DRUGA PULAPKA).
    public static string CzystyKlucz(string sKlucz)
    {
        return (sKlucz ?? "").Replace("&", "").Trim();
    }

    // ---------- spis ustawien ----------
    //
    // Kolejnosc w tej liscie to kolejnosc w oknie, a wiec i kolejnosc
    // tabulatora.  Rzeczy uzywane najczesciej ida na gore; ustawienia dla
    // programistow (kompilator, wyrazenia regularne) na dol, pod nagłowek.
    public static List<Opcja> Spis()
    {
        List<Opcja> l = new List<Opcja>();
        Opcja o;

        // Interfejs jest niezależny od treści dokumentów, pisowni i słownika
        // synonimów.  Wartości w pliku pozostają krótkim, stabilnym kontraktem.
        o = new Opcja("InterfaceLanguage", "Interface language", "lista",
            "Choose the language for the user interface. The choice is saved now and is used after the next start. It does not change document text, spelling or the synonym dictionary.");
        o.Nazwy = new string[] { "Match system language", "Polski", "English" };
        o.Wartosci = new string[] { "system", "pl", "en" };
        o.Domyslna = "system"; l.Add(o);

        // --- okno i pisanie ---
        o = new Opcja("WordWrap", "&Wrap long lines in new windows", "przelacznik",
            "A long line is shown broken across the screen instead of running off to the right.  Alt+W changes it for the window you are in.");
        o.Domyslna = "Y"; l.Add(o);

        // FABRYCZNIE WLACZONE od 16.09.2026 (docs/OPCJE-USTAWIEN.md: "MK. Lepiej,
        // zeby domyslnie bylo wlaczone chyba.").  Osoba czytajaca ekranem nie
        // ustawia okien mysza - male okno na starcie to tylko mniej tekstu na
        // raz.  Wartosc domyslna MUSI byc taka sama tutaj i w App.ReadOption
        // w EdSharp.cs, inaczej okno pokazuje inny stan niz program stosuje.
        o = new Opcja("MaximizeWindow", "Start with the window ma&ximized", "przelacznik",
            "The EdSharp window fills the screen when the program starts.");
        o.Domyslna = "Y"; l.Add(o);

        o = new Opcja("UseIndentModeDefault", "Turn &indent mode on in new windows", "przelacznik",
            "A new line keeps the indent of the line above it.  Alt+Shift+I changes it for the window you are in.");
        o.Domyslna = "N"; l.Add(o);

        o = new Opcja("IndentUnit", "One step of &indent is", "lista",
            "What one press of Tab adds, and what counts as one level when reading indent.");
        o.Nazwy = new string[] { "Tab character", "Two spaces", "Three spaces", "Four spaces", "Eight spaces" };
        o.Wartosci = new string[] { "\\t", "  ", "   ", "    ", "        " };
        o.WlasnyPrzycisk = "Custom indentation…"; o.WlasnePole = "Indentation (spaces or \\t)";
        o.Domyslna = "\\t"; l.Add(o);

        // --- lokalny tezaurus, niezaleznie od pisowni i jezyka interfejsu ---
        o = new Opcja("SynonymDictionary", "Słownik synonimów", "lista",
            "Słownik pod Shift+F7: polski, angielski albo oba. Wybór nie zmienia języka interfejsu ani sprawdzania pisowni. Działa bez Internetu.");
        o.Nazwy = new string[] { "Polski", "Angielski", "Oba" };
        o.Wartosci = new string[] { "pl", "en", "both" };
        o.Domyslna = "pl"; l.Add(o);

        o = new Opcja("SpellLanguage", "Spelling language", "lista",
            "Uses the Windows spell checker and its installed dictionaries. This choice applies after restarting EdSharp.");
        List<string> jezyki = Pisownia.DostepneJezyki();
        jezyki.Sort(StringComparer.OrdinalIgnoreCase);
        List<string> kody = new List<string> { "" };
        List<string> nazwy = new List<string> { "Match system language" };
        foreach (string kod in jezyki) {
            if (kody.Exists(s => string.Equals(s, kod, StringComparison.OrdinalIgnoreCase))) continue;
            kody.Add(kod);
            try { nazwy.Add(CultureInfo.GetCultureInfo(kod).DisplayName + " (" + kod + ")"); }
            catch (CultureNotFoundException) { nazwy.Add(kod); }
        }
        o.Nazwy = nazwy.ToArray(); o.Wartosci = kody.ToArray(); l.Add(o);

        // --- pliki ---
        o = new Opcja(KluczHtml, "When opening HTML with Control+O", "lista",
            "Applies to .htm, .html and .xhtml. Browser preview is a separate command.");
        o.Nazwy = new string[] { "Ask: HTML source or import to Markdown", "Open HTML source with tags", "Use older rules for each HTML extension" };
        o.Wartosci = new string[] { "ask", "source", "" };
        o.Domyslna = "ask"; l.Add(o);

        o = new Opcja("ExtensionDefault", "New files are saved as", "lista",
            "The extension added when you save a new document without typing one.");
        // RTF ZDJETY z listy (zgloszenie Michala 13.09.2026: "To RTF do
        // usuniecia").  Bogate formatowanie nie jest droga pracy w tym
        // edytorze - dokumenty ida do Markdowna.  Sam ODCZYT plikow .rtf
        // zostaje nietkniety, to tylko lista formatow dla NOWEGO pliku.
        o.Nazwy = new string[] { "Markdown (md)", "Plain text (txt)", "HTML (html)" };
        o.Wartosci = new string[] { "md", "txt", "html" };
        o.WlasnyPrzycisk = "Custom file extension…"; o.WlasnePole = "File extension";
        o.Domyslna = "md"; l.Add(o);

        o = new Opcja("SaveImportedOriginalFormat", "Control+S saves imported documents in their original format", "przelacznik",
            "Off: keep working and saving in Markdown. On: rebuild imported DOCX, EPUB, HTML or RTF documents from Markdown when saving. Typography and unsupported document features may be lost. Previous versions are kept in .edsharp-backups next to the original. External changes block the save.");
        o.Domyslna = "N"; l.Add(o);

        o = new Opcja("SnippetLibraryFolder", "&Snippet library folder", "folder",
            "Leave empty for the existing Snippets\\Default folder in your EdSharp data folder. Browse chooses an existing library folder. The folder is used for saving, inserting, editing, tokens and manual snippet expansion.");
        o.Domyslna = ""; l.Add(o);

        o = new Opcja("OpenPrevious", "Open the files from the &previous session on startup", "przelacznik",
            "Files that were open when you last left are opened again.  Work Continuity, in this same menu, also brings back the cursor positions.");
        o.Domyslna = "N"; l.Add(o);

        o = new Opcja("AutoInstallVerifiedUpdate", "Automatically install a verified update at the next normal start", "przelacznik",
            "Off by default. When on, EdSharp may download and verify a newer installer in the background. It starts that verified package only at a later normal start, before a document is opened. Recovery and files opened from the command line never start it automatically.");
        o.Domyslna = "N"; l.Add(o);

        o = new Opcja("CheckUpdateOnStartup", "Check for program updates on startup", "przelacznik",
            "Looks for a new EdSharp version. This is separate from automatic installation and from a manual update check.");
        o.Domyslna = "Y"; l.Add(o);

        o = new Opcja("CheckComponentsOnStartup", "Check for component updates on startup", "przelacznik",
            "Checks for updates to tools used by EdSharp. You can still update components manually.");
        o.Domyslna = "Y"; l.Add(o);

        o = new Opcja("RecentFiles", "How many files the &recent list keeps", "liczba",
            "The length of the list on Alt+R.  Older entries drop off the end.");
        o.Min = 5; o.Max = 500; o.Domyslna = "100"; l.Add(o);

        o = new Opcja("YieldEncoding", "Read files that have no byte order mark as", "lista",
            "Only files that do not say what they are.  Detect looks at the content: it is right for Unicode files and for Polish legacy text.  Choose a code page only if your old files are read wrongly.");
        o.Nazwy = new string[] { "Detect from content (recommended)", "UTF-8 with byte order mark", "UTF-8 without byte order mark",
            "UTF-16", "Windows-1250 Central European", "Latin 2 DOS (852)", "Mazovia (Polish DOS)", "Windows system default" };
        o.Wartosci = new string[] { "", "utf8b", "utf8n", "utf16", "cp1250", "latin2", "mazovia", "ansi" };
        o.WlasnyPrzycisk = "Other text encoding…"; o.WlasnePole = "Text encoding name or code page";
        o.Domyslna = ""; l.Add(o);

        // --- czytanie i mowa ---
        // Minimalna diagnostyka techniczna jest domyślnie włączona, ale zapisuje
        // wyłącznie bezpieczne zdarzenia strukturalne, nie mowę ani treść dokumentów.
        o = new Opcja("DiagnosticLogging", "&Dziennik diagnostyczny", "przelacznik",
            "Zapisuje ograniczony, bezpieczny dziennik techniczny bez nazw dokumentów, ścieżek, treści i Speech.log. Wyłączenie zatrzymuje wszystkie wpisy.");
        o.Domyslna = "Y"; l.Add(o);

        o = new Opcja("AttachDiagnosticLog", "Dołączaj bezpieczny dziennik do zgłoszenia problemu", "przelacznik",
            "Domyślnie wyłączone. Przy zgłoszeniu można dołączyć tylko zredagowany bezpieczny dziennik diagnostyczny, nigdy Speech.log.");
        o.Domyslna = "N"; l.Add(o);

        o = new Opcja("DateFormat", "Date is written as", "lista",
            "The form used by Insert Date and Time and by the %Date% token.");
        o.Nazwy = new string[] { "Long, as Windows writes it", "Short, as Windows writes it", "Year-month-day (2026-09-13)",
            "Day.month.year (13.09.2026)", "Do not insert a date" };
        o.Wartosci = new string[] { "", "d", "yyyy-MM-dd", "dd.MM.yyyy", "0" };
        o.WlasnyPrzycisk = "Custom date format…"; o.WlasnePole = "Date format";
        o.Domyslna = ""; l.Add(o);

        o = new Opcja("TimeFormat", "Time is written as", "lista",
            "The form used by Insert Date and Time and by the %Time% token.");
        o.Nazwy = new string[] { "Short, as Windows writes it", "With seconds (14:35:02)", "24-hour without seconds (14:35)",
            "12-hour with am or pm", "Do not insert a time" };
        o.Wartosci = new string[] { "", "HH:mm:ss", "HH:mm", "h:mm tt", "0" };
        o.WlasnyPrzycisk = "Custom time format…"; o.WlasnePole = "Time format";
        o.Domyslna = ""; l.Add(o);

        o = new Opcja("QuotePrefix", "Quoted lines start with", "lista",
            "What Quote Text puts in front of every line of a reply.");
        o.Nazwy = new string[] { "Greater-than and a space (> )", "Greater-than (>)", "Two greater-thans (>> )", "Vertical bar and a space (| )" };
        o.Wartosci = new string[] { "> ", ">", ">> ", "| " };
        o.WlasnyPrzycisk = "Custom quote prefix…"; o.WlasnePole = "Quote prefix";
        o.Domyslna = "> "; l.Add(o);

        // --- porownywanie i sortowanie list ---
        o = new Opcja("LimitItem", "When comparing or sorting, one item is", "lista",
            "What the item commands treat as a single item: a line, a paragraph, or a section.");
        // POZYCJA "One section (up to a page break)" ZDJETA 16.09.2026
        // (docs/OPCJE-USTAWIEN.md: "MK. Znak nowej strony nie ma u nas
        // znaczenia, wiec chyba ta opcja jedna musi zniknac.").  Znak wysuwu
        // strony nie wystepuje w Markdownie ani w zwyklym tekscie, ktore ten
        // edytor pisze - element "do wysuwu strony" znaczyl w praktyce "caly
        // plik jako jeden element".  Kto ma taka wartosc w pliku, temu ona
        // DZIALA dalej (Regex.Split w EdSharp.cs czyta klucz bez ograniczen);
        // znika tylko z listy do wyboru, wiec nikt jej nowo nie ustawi.
        o.Nazwy = new string[] { "One line", "One paragraph (blank line between)" };
        o.Wartosci = new string[] { "\\n", "\\n\\n" };
        o.WlasnyPrzycisk = "Custom item separator…"; o.WlasnePole = "Item separator (regular expression)";
        o.Domyslna = "\\n"; l.Add(o);

        o = new Opcja("AnnounceIndentChanges", "Announce indentation changes", "przelacznik",
            "Speaks the change in indentation when moving to another line.");
        o.Domyslna = "Y"; l.Add(o);

        o = new Opcja("DialogSpeechDelayMs", "Use EdSharp's accessible message dialogs", "przelacznik",
            "Puts focus on the message so it can be read before the buttons. When off, ordinary Windows message boxes are used.");
        o.Domyslna = "400"; o.Zaawansowana = true; l.Add(o);

        o = new Opcja("CaretMoveDelayMs", "Caret movement delay (ms)", "liczba",
            "A compatibility option for screen readers. Zero means no delay. Applies in new document windows.");
        o.Domyslna = "0"; o.Max = 1000; o.Zaawansowana = true; l.Add(o);

        o = new Opcja("SpellUseWord", "Use Microsoft Word for spell checking", "przelacznik",
            "Always use Word instead of trying the Windows spell checker first. Requires Microsoft Word.");
        o.Domyslna = "N"; o.Zaawansowana = true; l.Add(o);

        // --- zaawansowane: narzędzia i wzorce ---
        o = new Opcja("BraceMatch", "Matching brackets to jump between", "lista",
            "Which pair the Match Brace command jumps between.");
        o.Nazwy = new string[] { "Curly braces { }", "Round brackets ( )", "Square brackets [ ]", "Angle brackets < >" };
        o.Wartosci = new string[] { "{}", "()", "[]", "<>" };
        o.WlasnyPrzycisk = "Custom bracket pair…"; o.WlasnePole = "Bracket pair (two characters)";
        o.Domyslna = "{}"; o.Zaawansowana = true; l.Add(o);

        o = new Opcja("PromptCommand", "Command run by Pro&mpt Command", "tekst",
            "The non-interactive program started by Prompt Command. Standard input is closed; output opens in a readable, copyable result window.");
        o.Domyslna = ""; o.Zaawansowana = true; l.Add(o);

        o = new Opcja("GoToEnVironment", "Command for Run Configured &Tool", "tekst",
            "Command line run by Run Configured Tool.  Set it to the tool you use; it can include arguments and %Source%.");
        o.Domyslna = ""; o.Zaawansowana = true; l.Add(o);

        return LokalizujNazwyList(l);
    }

    // Dane konfiguracyjne (Wartosci) nie są tłumaczone.  Tłumaczymy wyłącznie
    // widoczne dane formularza po pełnym zbudowaniu listy opcji.
    static List<Opcja> LokalizujNazwyList(List<Opcja> l)
    {
        foreach (Opcja o in l) {
            if (o.Nazwy == null) continue;
            for (int i = 0; i < o.Nazwy.Length; i++) o.Nazwy[i] = JezykInterfejsu.Tekst(o.Nazwy[i]);
        }
        return l;
    }

    // Klucze, ktorych to okno swiadomie NIE pokazuje, z powodem.
    // Porownanie po CzystyKlucz, wiec E&xtraSpeech tez tu wpada.
    public static bool Pomijany(string sKlucz)
    {
        string s = CzystyKlucz(sKlucz);
        // ViewLevels ma własne okno z listą reguł, dostępne z Ustawień.
        if (string.Equals(s, KluczRegul, StringComparison.OrdinalIgnoreCase)) return true;
        // ExtraSpeech: przelacznik wycofany 03.09.2026, klucz schodzi z pliku.
        if (string.Equals(s, "ExtraSpeech", StringComparison.OrdinalIgnoreCase)) return true;
        // FontDefault is edited by a dedicated button, not a raw text field.
        if (string.Equals(s, KluczCzcionki, StringComparison.OrdinalIgnoreCase)) return true;
        // NavigatePart: podrecznik mowi wprost, ze zadna komenda EdSharpNG go
        // nie czyta -- zostaje w pliku dla zgodnosci z oryginalem.
        if (string.Equals(s, "NavigatePart", StringComparison.OrdinalIgnoreCase)) return true;
        // RestoreSession i AutoSaveSeconds maja wlasne okno Work Continuity,
        // gdzie stoja razem i gdzie liczba sekund ma granice.
        if (string.Equals(s, "RestoreSession", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(s, "AutoSaveSeconds", StringComparison.OrdinalIgnoreCase)) return true;
        // KLUCZE PO FUNKCJACH USUNIETYCH 16.09.2026 (docs/CO-USUWAMY.md 2.3,
        // docs/OPCJE-USTAWIEN.md).  Zostaja w starych plikach ustawien na
        // dyskach i MUSZA byc tu wymienione, inaczej sprawdzenie pokrycia
        // ("kluczy w pliku, ktorych okno NIE zna") zglasza je jako braki, a nie
        // jako swiadome pominiecia:
        //   CompileCommand, JumpPosition, AbbreviateOutput -- budowanie kodu,
        //     polecenia Compile, Pick Compiler i Review Output juz nie istnieja;
        //   SectionBreak -- podzial sekcji wstawial znak wysuwu strony;
        //   HardPageAddress -- numer strony liczony z wysuwow strony;
        //   KeepBackup -- kopia .bak nadpisywanego pliku.
        if (string.Equals(s, "CompileCommand", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(s, "JumpPosition", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(s, "AbbreviateOutput", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(s, "SectionBreak", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(s, "HardPageAddress", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(s, "KeepBackup", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
} // Ustawienia class
