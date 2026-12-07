// Executable backend tests. Compile only this file plus PrzenoszenieUstawien.cs;
// the stubs model the active safe option contract without booting App.Main.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using EdSharp;

public class Opcja {
    public string Klucz, Rodzaj, WlasnyPrzycisk;
    public string[] Wartosci;
    public int Min = 0, Max = 1000;
    public Opcja(string key, string kind, params string[] values) { Klucz = key; Rodzaj = kind; Wartosci = values; }
}
public static class Ustawienia {
    internal static bool PoprawnaWartosc(string key, string value) { throw new Exception("These fixture options do not define custom controls"); }
    public static string Kanoniczne(bool enabled) { return enabled ? "Y" : "N"; }
    public static bool StanPola(Opcja option, string value) { return value != null && (value.StartsWith("y", StringComparison.OrdinalIgnoreCase) || value == "1" || value == "on"); }
    public static List<Opcja> Spis() {
        return new List<Opcja> {
            new Opcja("InterfaceLanguage", "lista", "system", "pl", "en"), new Opcja("WordWrap", "przelacznik"),
            new Opcja("RecentFiles", "liczba"), new Opcja("DateFormat", "lista", "", "d", "yyyy-MM-dd", "dd.MM.yyyy", "0"),
            new Opcja("QuotePrefix", "lista", "> ", ">", ">> ", "| "),
            new Opcja("DialogSpeechDelayMs", "przelacznik"), new Opcja("SpellLanguage", "lista", ""), new Opcja("AutoInstallVerifiedUpdate", "przelacznik"),
            new Opcja("SnippetLibraryFolder", "folder"), new Opcja("PromptCommand", "tekst"),
            new Opcja("GoToEnVironment", "tekst")
        };
    }
}
public static class JezykInterfejsu {
    public static string Wybierz(string en, string pl) { return en; }
}

class PortableSettingsTests {
    static int checks;
    static void Check(bool value, string name) { if (!value) throw new Exception(name); ++checks; }
    static void Reject(Action action, string name) {
        try { action(); throw new Exception(name + " accepted"); }
        catch (InvalidDataException) { ++checks; }
    }
    static string Root() {
        string root = @"C:\EdSharp141PortableQA\portable-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(root); return root;
    }
    static string ReadUtf8(string file) { return File.ReadAllText(file, new UTF8Encoding(false, true)); }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern int GetPrivateProfileString(string section, string key, string fallback, StringBuilder value, int capacity, string file);
    static string NativeIni(string file, string key) {
        var value = new StringBuilder(1024);
        GetPrivateProfileString("Options", key, "", value, value.Capacity, file);
        return value.ToString();
    }
    static bool StartsWith(byte[] value, byte[] prefix) {
        if (value.Length < prefix.Length) return false;
        for (int i = 0; i < prefix.Length; ++i) if (value[i] != prefix[i]) return false;
        return true;
    }
    static void MainTest() {
        string root = Root();
        try {
            string ini = Path.Combine(root, "EdSharp.ini"), json = Path.Combine(root, "portable.json");
            string original = "; zachowaj\r\n[Data]\r\nHistory=żółć\r\n[Tokens]\r\nSignature=sekret\r\n[Options]\r\nWordWrap=N\r\nRecentFiles=10\r\n[ShortcutOverrides]\r\nOld command=123\r\n";
            byte[] originalBytes = new UTF8Encoding(false).GetBytes(original);
            File.WriteAllBytes(ini, originalBytes);
            var source = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                { "InterfaceLanguage", "pl" }, { "WordWrap", "yes" }, { "RecentFiles", "250" },
                { "DateFormat", "yyyy-MM-dd" }, { "QuotePrefix", "> " }, { "DialogSpeechDelayMs", "yes" }, { "SpellLanguage", "pl-PL" },
                { "AutoInstallVerifiedUpdate", "Y" }, { "PromptCommand", "cmd /c bad" }, { "SnippetLibraryFolder", @"C:\private" }
            };
            var exported = new List<string>();
            PortableSettings.Export(json, key => { exported.Add(key); string value; return source.TryGetValue(key, out value) ? value : null; },
                new Dictionary<string, Keys>(StringComparer.OrdinalIgnoreCase) { { "Open", Keys.Control | Keys.O }, { "No shortcut", Keys.None } });
            string text = ReadUtf8(json);
            Check(text.Contains("EdSharpNG portable settings") && text.Contains("InterfaceLanguage") && text.Contains("No shortcut"), "versioned human-readable JSON");
            Check(!text.Contains("PromptCommand") && !text.Contains("SnippetLibraryFolder") && !text.Contains("AutoInstallVerifiedUpdate"), "commands, paths and automatic install excluded from export");
            var snapshot = PortableSettings.Read(json);
            Check(snapshot.Options.Count == 7 && snapshot.Options["WordWrap"] == "Y" && snapshot.Options["DialogSpeechDelayMs"] == "400" && snapshot.Options["SpellLanguage"] == "pl-PL", "read and normalize portable options");
            Check(snapshot.Shortcuts.Count == 2 && snapshot.Shortcuts["No shortcut"] == Keys.None, "zero shortcut is explicit");
            string fresh = Path.Combine(root, "fresh.ini");
            Check(PortableSettings.ReadShortcuts(fresh).Count == 0 && !File.Exists(fresh), "no profile uses defaults without creating an INI");
            Check(PortableSettings.Apply(fresh, snapshot) == null && PortableSettings.ReadShortcuts(fresh).Count == snapshot.Shortcuts.Count, "can import on a new profile without an INI");
            string backup = PortableSettings.Apply(ini, snapshot);
            Check(backup != null && File.Exists(backup) && File.ReadAllBytes(backup).Length == originalBytes.Length, "unique backup made beside profile");
            string changed = ReadUtf8(ini);
            byte[] protectedPrefix = new UTF8Encoding(false).GetBytes("; zachowaj\r\n[Data]\r\nHistory=żółć\r\n[Tokens]\r\nSignature=sekret\r\n");
            Check(StartsWith(File.ReadAllBytes(ini), protectedPrefix), "unrelated UTF-8 CRLF bytes and Unicode are preserved exactly");
            Check(changed.Contains("WordWrap=Y") && changed.Contains("InterfaceLanguage=pl") && changed.Contains("RecentFiles=250"), "present options merge only");
            Check(changed.Contains("QuotePrefix=\"> \"") && NativeIni(ini, "QuotePrefix") == "> ", "whitespace list value is quoted and survives native INI read");
            Check(!changed.Contains("Old command=123") && changed.Contains("Open=" + ((int)(Keys.Control | Keys.O)).ToString()) && changed.Contains("No shortcut=0"), "shortcut section replaced completely");
            var shortcuts = PortableSettings.ReadShortcuts(ini);
            Check(shortcuts.Count == 2 && shortcuts["No shortcut"] == Keys.None, "shortcuts read from independent section");
            PortableSettings.SaveShortcuts(ini, new Dictionary<string, Keys>(StringComparer.OrdinalIgnoreCase) { { "Find", Keys.Control | Keys.F } });
            Check(PortableSettings.ReadShortcuts(ini).Count == 1 && ReadUtf8(ini).Contains("Find=" + ((int)(Keys.Control | Keys.F)).ToString()), "shortcut save replaces only its section");

            string old = File.ReadAllText(ini, Encoding.UTF8);
            File.WriteAllText(json, "{\"Format\":\"EdSharpNG portable settings\",\"Version\":999,\"Options\":[],\"Shortcuts\":[]}", new UTF8Encoding(false));
            Reject(() => PortableSettings.Read(json), "unsupported version");
            File.WriteAllText(json, "{\"Format\":\"EdSharpNG portable settings\",\"Version\":1,\"Options\":[{\"Key\":\"PromptCommand\",\"Value\":\"cmd\"}],\"Shortcuts\":[]}", new UTF8Encoding(false));
            Reject(() => PortableSettings.Read(json), "command option");
            File.WriteAllText(json, "{\"Format\":\"EdSharpNG portable settings\",\"Version\":1,\"Options\":[{\"Key\":\"WordWrap\",\"Value\":\"Y\"},{\"Key\":\"wordwrap\",\"Value\":\"N\"}],\"Shortcuts\":[]}", new UTF8Encoding(false));
            Reject(() => PortableSettings.Read(json), "duplicate option");
            File.WriteAllText(json, "{\"Format\":\"EdSharpNG portable settings\",\"Version\":1,\"Options\":[],\"Shortcuts\":[{\"Key\":\"Open\",\"Value\":0},{\"Key\":\"open\",\"Value\":1}]}", new UTF8Encoding(false));
            Reject(() => PortableSettings.Read(json), "duplicate command");
            File.WriteAllText(json, "{\"Format\":\"EdSharpNG portable settings\",\"Version\":1,\"Options\":[{\"Key\":\"InterfaceLanguage\",\"Value\":\"pirate\"}],\"Shortcuts\":[]}", new UTF8Encoding(false));
            Reject(() => PortableSettings.Read(json), "unknown list value");
            File.WriteAllText(json, "{\"Format\":\"EdSharpNG portable settings\",\"Version\":1,\"Options\":[{\"Key\":\"AutoInstallVerifiedUpdate\",\"Value\":\"Y\"}],\"Shortcuts\":[]}", new UTF8Encoding(false));
            Reject(() => PortableSettings.Read(json), "automatic install import");
            File.WriteAllText(json, "{\"Format\":\"EdSharpNG portable settings\",\"Version\":1,\"Options\":[{\"Key\":\"WordWrap\",\"Value\":\"Y\\nInjected=x\"}],\"Shortcuts\":[]}", new UTF8Encoding(false));
            Reject(() => PortableSettings.Read(json), "control line injection");
            Check(ReadUtf8(ini) == old, "invalid input never activates or stages a change");

            var invalid = new PortableSettings.Snapshot(); invalid.Options["PromptCommand"] = "cmd";
            Reject(() => PortableSettings.Apply(ini, invalid), "apply revalidates snapshot");
            Check(ReadUtf8(ini) == old, "invalid staged snapshot leaves original untouched");
            bool noPath = false;
            try { PortableSettings.Export(Path.Combine(root, "missing", "portable.json"), key => key == "RecentFiles" ? "100" : key == "InterfaceLanguage" ? "system" : key == "WordWrap" ? "Y" : null, new Dictionary<string, Keys>()); }
            catch (DirectoryNotFoundException) { noPath = true; }
            Check(noPath, "export does not create payload-selected directories");

            File.SetAttributes(ini, FileAttributes.ReadOnly);
            try {
                bool denied = false;
                try { PortableSettings.Apply(ini, snapshot); } catch (UnauthorizedAccessException) { denied = true; } catch (IOException) { denied = true; }
                Check(denied && ReadUtf8(ini) == old, "read-only profile refuses atomic import");
            } finally { File.SetAttributes(ini, FileAttributes.Normal); }
        } finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
    [STAThread] static int Main() {
        try { MainTest(); Console.WriteLine("PASS: " + checks); return 0; }
        catch (Exception e) { Console.Error.WriteLine(e.GetBaseException().Message); return 1; }
    }
}
