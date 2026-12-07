using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;

namespace EdSharp {
// The portable file deliberately contains only UI preferences and shortcut overrides.
// It never reads or writes profile sections such as Data, Recent, Favorites or Tokens.
internal static class PortableSettings {
    const string Format = "EdSharpNG portable settings";
    const int Version = 1;
    const int MaxJsonBytes = 1024 * 1024;
    const int MaxOptionValue = 4096;
    const int MaxEntries = 2048;
    const string ShortcutSection = "ShortcutOverrides";

    [DataContract]
    sealed class PortableFile {
        [DataMember(Order = 1, IsRequired = true)] public string Format;
        [DataMember(Order = 2, IsRequired = true)] public int Version;
        [DataMember(Order = 3, IsRequired = true)] public List<StringEntry> Options;
        [DataMember(Order = 4, IsRequired = true)] public List<KeyEntry> Shortcuts;
    }
    [DataContract]
    sealed class StringEntry {
        [DataMember(Order = 1, IsRequired = true)] public string Key;
        [DataMember(Order = 2, IsRequired = true)] public string Value;
    }
    [DataContract]
    sealed class KeyEntry {
        [DataMember(Order = 1, IsRequired = true)] public string Key;
        [DataMember(Order = 2, IsRequired = true)] public int Value;
    }
    internal sealed class Snapshot {
        internal readonly Dictionary<string, string> Options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        internal readonly Dictionary<string, Keys> Shortcuts = new Dictionary<string, Keys>(StringComparer.OrdinalIgnoreCase);
    }
    sealed class TextFile {
        internal string Text;
        internal Encoding Encoding;
        internal byte[] Preamble;
    }

    static InvalidDataException Invalid(string en, string pl) {
        return new InvalidDataException(JezykInterfejsu.Wybierz(en, pl));
    }
    // Review each addition for portability. Session, diagnostics and automatic
    // installation choices stay local, regardless of their Settings control type.
    static readonly HashSet<string> PortableOptionKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
        "InterfaceLanguage", "WordWrap", "MaximizeWindow", "UseIndentModeDefault", "IndentUnit",
        "SynonymDictionary", "SpellLanguage", "HtmlOpenMode", "ExtensionDefault", "SaveImportedOriginalFormat",
        "CheckUpdateOnStartup", "CheckComponentsOnStartup", "RecentFiles", "YieldEncoding", "DateFormat",
        "TimeFormat", "QuotePrefix", "LimitItem", "AnnounceIndentChanges", "DialogSpeechDelayMs",
        "CaretMoveDelayMs", "SpellUseWord", "BraceMatch"
    };

    static Dictionary<string, Opcja> SafeOptions() {
        var result = new Dictionary<string, Opcja>(StringComparer.OrdinalIgnoreCase);
        foreach (Opcja option in Ustawienia.Spis()) {
            if (option == null || !PortableOptionKeys.Contains(option.Klucz)) continue;
            // This guard is for value validation, not for admitting new options.
            if (option.Rodzaj != "przelacznik" && option.Rodzaj != "lista" && option.Rodzaj != "liczba") continue;
            result.Add(option.Klucz, option);
        }
        return result;
    }
    static bool HasControl(string value) {
        if (value == null) return true;
        foreach (char c in value) if (c < ' ' || c == 127) return true;
        return false;
    }
    static bool ValidCommandId(string value) {
        if (String.IsNullOrWhiteSpace(value) || value.Length > 256 || HasControl(value)) return false;
        return value.IndexOfAny(new[] { '=', '[', ']' }) < 0;
    }
    static string NormalizeOptionValue(Opcja option, string value) {
        if (value == null || value.Length > MaxOptionValue || HasControl(value)) return null;
        if (option.Rodzaj == "przelacznik") {
            // This one is historically a delay in milliseconds despite being
            // shown as a switch in Settings; do not turn its 400 ms default
            // into a lossy Y.
            if (String.Equals(option.Klucz, "DialogSpeechDelayMs", StringComparison.OrdinalIgnoreCase)) {
                int delay;
                if (Int32.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out delay))
                    return delay >= 0 && delay <= 1000 ? delay.ToString(CultureInfo.InvariantCulture) : null;
                // Older profiles used a switch before this became a delay.
                return Ustawienia.StanPola(option, value) ? "400" : "0";
            }
            return Ustawienia.Kanoniczne(Ustawienia.StanPola(option, value));
        }
        if (option.Rodzaj == "liczba") {
            int number;
            if (!Int32.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number) || number < option.Min || number > option.Max) return null;
            return number.ToString(CultureInfo.InvariantCulture);
        }
        if (option.Wartosci != null) foreach (string known in option.Wartosci)
            if (String.Equals(value, known, StringComparison.OrdinalIgnoreCase)) return known;
        // The Settings dialog explicitly supports custom values for some lists.
        if (!String.IsNullOrEmpty(option.WlasnyPrzycisk) && Ustawienia.PoprawnaWartosc(option.Klucz, value)) return value;
        // Installed spelling dictionaries differ by Windows image. Culture
        // names are portable; an unavailable one follows the existing spelling
        // fallback after restart rather than breaking an import.
        if (String.Equals(option.Klucz, "SpellLanguage", StringComparison.OrdinalIgnoreCase)) {
            try { return value.Length == 0 ? "" : CultureInfo.GetCultureInfo(value).Name; }
            catch (CultureNotFoundException) { return null; }
        }
        return null;
    }
    static void ValidateSnapshot(Snapshot snapshot) {
        if (snapshot == null || snapshot.Options == null || snapshot.Shortcuts == null) throw Invalid("The settings file is incomplete.", "Plik ustawień jest niekompletny.");
        if (snapshot.Options.Count > MaxEntries || snapshot.Shortcuts.Count > MaxEntries) throw Invalid("The settings file has too many entries.", "Plik ustawień ma za dużo wpisów.");
        var safe = SafeOptions();
        foreach (var option in snapshot.Options) {
            Opcja definition;
            if (!safe.TryGetValue(option.Key, out definition) || NormalizeOptionValue(definition, option.Value) != option.Value)
                throw Invalid("The settings file contains an unsafe or invalid option.", "Plik ustawień zawiera niebezpieczną albo niepoprawną opcję.");
        }
        foreach (var shortcut in snapshot.Shortcuts)
            if (!ValidCommandId(shortcut.Key)) throw Invalid("The settings file contains an invalid command.", "Plik ustawień zawiera niepoprawne polecenie.");
    }

    internal static void Export(string path, Func<string, string> readOption, IDictionary<string, Keys> overrides) {
        if (String.IsNullOrEmpty(path) || readOption == null || overrides == null) throw new ArgumentNullException();
        var file = new PortableFile { Format = Format, Version = Version, Options = new List<StringEntry>(), Shortcuts = new List<KeyEntry>() };
        foreach (var pair in SafeOptions()) {
            string value = readOption(pair.Key);
            if (value == null) continue; // absent settings remain absent on import.
            string normalized = NormalizeOptionValue(pair.Value, value);
            if (normalized == null) throw Invalid("A setting cannot be exported safely: " + pair.Key + ".", "Nie można bezpiecznie wyeksportować ustawienia: " + pair.Key + ".");
            file.Options.Add(new StringEntry { Key = pair.Key, Value = normalized });
        }
        if (overrides.Count > MaxEntries) throw Invalid("There are too many shortcut overrides.", "Jest za dużo własnych skrótów.");
        foreach (var shortcut in overrides) {
            if (!ValidCommandId(shortcut.Key)) throw Invalid("A shortcut command is invalid.", "Polecenie skrótu jest niepoprawne.");
            file.Shortcuts.Add(new KeyEntry { Key = shortcut.Key, Value = (int)shortcut.Value });
        }
        AtomicWrite(path, Serialize(file), null);
    }

    internal static Snapshot Read(string path) {
        if (String.IsNullOrEmpty(path)) throw new ArgumentNullException("path");
        PortableFile file;
        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)) {
            if (stream.Length > MaxJsonBytes) throw Invalid("The settings file is too large.", "Plik ustawień jest za duży.");
            try { file = (PortableFile)new DataContractJsonSerializer(typeof(PortableFile)).ReadObject(stream); }
            catch (SerializationException) { throw Invalid("The settings file is not valid JSON.", "Plik ustawień nie jest poprawnym JSON-em."); }
        }
        if (file == null || file.Format != Format || file.Version != Version || file.Options == null || file.Shortcuts == null)
            throw Invalid("This is not a supported EdSharpNG settings file.", "To nie jest obsługiwany plik ustawień EdSharpNG.");
        var result = new Snapshot();
        if (file.Options.Count > MaxEntries || file.Shortcuts.Count > MaxEntries) throw Invalid("The settings file has too many entries.", "Plik ustawień ma za dużo wpisów.");
        var safe = SafeOptions();
        foreach (StringEntry option in file.Options) {
            Opcja definition;
            string normalized;
            if (option == null || option.Key == null || result.Options.ContainsKey(option.Key)
                || !safe.TryGetValue(option.Key, out definition)
                || (normalized = NormalizeOptionValue(definition, option.Value)) == null)
                throw Invalid("The settings file contains an unsafe or invalid option.", "Plik ustawień zawiera niebezpieczną albo niepoprawną opcję.");
            result.Options.Add(option.Key, normalized);
        }
        foreach (KeyEntry shortcut in file.Shortcuts) {
            if (shortcut == null || shortcut.Key == null || result.Shortcuts.ContainsKey(shortcut.Key)) throw Invalid("The settings file repeats a command.", "Plik ustawień powtarza polecenie.");
            result.Shortcuts.Add(shortcut.Key, (Keys)shortcut.Value);
        }
        ValidateSnapshot(result);
        return result;
    }

    internal static string Apply(string iniPath, Snapshot snapshot) {
        if (String.IsNullOrEmpty(iniPath)) throw new ArgumentNullException("iniPath");
        ValidateSnapshot(snapshot); // No disk staging before the complete payload is valid.
        TextFile original = ReadTextFile(iniPath);
        string staged = ReplaceOptions(original.Text, snapshot.Options);
        staged = ReplaceShortcutSection(staged, snapshot.Shortcuts);
        return AtomicWrite(iniPath, Encode(original, staged), UniqueBackupPath(iniPath));
    }
    internal static Dictionary<string, Keys> ReadShortcuts(string iniPath) {
        TextFile file = ReadTextFile(iniPath);
        var result = new Dictionary<string, Keys>(StringComparer.OrdinalIgnoreCase);
        foreach (string line in SectionLines(file.Text, ShortcutSection)) {
            string trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith(";")) continue;
            int equals = line.IndexOf('=');
            if (equals <= 0) throw Invalid("The shortcut section is invalid.", "Sekcja skrótów jest niepoprawna.");
            string key = line.Substring(0, equals).Trim();
            string value = line.Substring(equals + 1).Trim();
            int number;
            if (!ValidCommandId(key) || !Int32.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number) || result.ContainsKey(key))
                throw Invalid("The shortcut section is invalid.", "Sekcja skrótów jest niepoprawna.");
            result.Add(key, (Keys)number);
        }
        return result;
    }
    internal static void SaveShortcuts(string iniPath, IDictionary<string, Keys> overrides) {
        if (String.IsNullOrEmpty(iniPath) || overrides == null) throw new ArgumentNullException();
        var snapshot = new Snapshot();
        foreach (var shortcut in overrides) snapshot.Shortcuts.Add(shortcut.Key, shortcut.Value);
        ValidateSnapshot(snapshot);
        TextFile original = ReadTextFile(iniPath);
        AtomicWrite(iniPath, Encode(original, ReplaceShortcutSection(original.Text, snapshot.Shortcuts)), null);
    }

    static byte[] Serialize(PortableFile file) {
        try {
            using (var stream = new MemoryStream()) {
                new DataContractJsonSerializer(typeof(PortableFile)).WriteObject(stream, file);
                return stream.ToArray();
            }
        } catch (SerializationException e) { throw new InvalidDataException("Could not write settings.", e); }
    }
    static string AtomicWrite(string path, byte[] bytes, string backup) {
        string full = Path.GetFullPath(path), directory = Path.GetDirectoryName(full);
        if (!Directory.Exists(directory)) throw new DirectoryNotFoundException(directory);
        string temporary = Path.Combine(directory, ".edsharp-portable-" + Guid.NewGuid().ToString("N") + ".tmp");
        try {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough)) { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
            if (File.Exists(full)) {
                File.Replace(temporary, full, backup, true);
                return backup;
            }
            File.Move(temporary, full);
            return null;
        } finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
    static string UniqueBackupPath(string path) {
        if (!File.Exists(path)) return null;
        return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)), Path.GetFileName(path) + ".portable-backup-" + Guid.NewGuid().ToString("N") + ".ini");
    }
    static TextFile ReadTextFile(string path) {
        byte[] bytes;
        try { bytes = File.ReadAllBytes(path); }
        catch (FileNotFoundException) { bytes = new byte[0]; }
        var file = new TextFile { Preamble = new byte[0], Encoding = Encoding.Default };
        int offset = 0;
        if (StartsWith(bytes, Encoding.UTF8.GetPreamble())) { file.Encoding = new UTF8Encoding(false, true); file.Preamble = Encoding.UTF8.GetPreamble(); offset = 3; }
        else if (StartsWith(bytes, Encoding.Unicode.GetPreamble())) { file.Encoding = Encoding.Unicode; file.Preamble = Encoding.Unicode.GetPreamble(); offset = 2; }
        else if (StartsWith(bytes, Encoding.BigEndianUnicode.GetPreamble())) { file.Encoding = Encoding.BigEndianUnicode; file.Preamble = Encoding.BigEndianUnicode.GetPreamble(); offset = 2; }
        else {
            try { file.Encoding = new UTF8Encoding(false, true); file.Text = file.Encoding.GetString(bytes); return file; }
            catch (DecoderFallbackException) { file.Encoding = Encoding.Default; }
        }
        file.Text = file.Encoding.GetString(bytes, offset, bytes.Length - offset);
        return file;
    }
    static bool StartsWith(byte[] value, byte[] prefix) {
        if (value.Length < prefix.Length) return false;
        for (int i = 0; i < prefix.Length; ++i) if (value[i] != prefix[i]) return false;
        return true;
    }
    static byte[] Encode(TextFile file, string text) {
        byte[] body = file.Encoding.GetBytes(text);
        if (file.Preamble.Length == 0) return body;
        byte[] result = new byte[file.Preamble.Length + body.Length];
        Buffer.BlockCopy(file.Preamble, 0, result, 0, file.Preamble.Length);
        Buffer.BlockCopy(body, 0, result, file.Preamble.Length, body.Length);
        return result;
    }
    static string Eol(string text) { return text.Contains("\r\n") ? "\r\n" : "\n"; }
    static List<string> Lines(string text) { return new List<string>(text.Replace("\r\n", "\n").Split(new[] { '\n' })); }
    static bool Header(string line, string section) { return String.Equals(line.Trim(), "[" + section + "]", StringComparison.OrdinalIgnoreCase); }
    static bool AnyHeader(string line) { string trimmed = line.Trim(); return trimmed.Length >= 3 && trimmed[0] == '[' && trimmed[trimmed.Length - 1] == ']'; }
    static IEnumerable<string> SectionLines(string text, string section) {
        bool inside = false;
        foreach (string line in Lines(text)) {
            if (Header(line, section)) { inside = true; continue; }
            if (inside && AnyHeader(line)) yield break;
            if (inside) yield return line;
        }
    }
    static string IniValue(string value) {
        if (value != value.Trim()) {
            if (value.IndexOf('"') >= 0) throw Invalid("A setting cannot be written safely.", "Nie można bezpiecznie zapisać ustawienia.");
            return "\"" + value + "\"";
        }
        return value;
    }
    static string ReplaceOptions(string text, IDictionary<string, string> options) {
        if (options.Count == 0) return text;
        List<string> lines = Lines(text); int start = -1, end = lines.Count;
        for (int i = 0; i < lines.Count; ++i) if (Header(lines[i], "Options")) { start = i; break; }
        if (start >= 0) for (int i = start + 1; i < lines.Count; ++i) if (AnyHeader(lines[i])) { end = i; break; }
        if (start < 0) { if (lines.Count > 0 && lines[lines.Count - 1].Length == 0) lines.RemoveAt(lines.Count - 1); lines.Add("[Options]"); start = lines.Count - 1; end = lines.Count; }
        for (int i = end - 1; i > start; --i) {
            int equals = lines[i].IndexOf('=');
            if (equals <= 0) continue;
            string key = lines[i].Substring(0, equals).Trim();
            if (options.ContainsKey(key)) lines.RemoveAt(i);
        }
        int insert = start + 1;
        foreach (var pair in options) lines.Insert(insert++, pair.Key + "=" + IniValue(pair.Value));
        return String.Join(Eol(text), lines.ToArray());
    }
    static string ReplaceShortcutSection(string text, IDictionary<string, Keys> shortcuts) {
        List<string> lines = Lines(text);
        for (int i = lines.Count - 1; i >= 0; --i) if (Header(lines[i], ShortcutSection)) {
            int end = i + 1; while (end < lines.Count && !AnyHeader(lines[end])) ++end;
            lines.RemoveRange(i, end - i);
        }
        if (lines.Count > 0 && lines[lines.Count - 1].Length == 0) lines.RemoveAt(lines.Count - 1);
        lines.Add("[" + ShortcutSection + "]");
        foreach (var shortcut in shortcuts) lines.Add(shortcut.Key + "=" + ((int)shortcut.Value).ToString(CultureInfo.InvariantCulture));
        lines.Add("");
        return String.Join(Eol(text), lines.ToArray());
    }
}
}
