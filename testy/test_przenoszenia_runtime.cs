// Compile as a console EXE and pass the candidate EdSharpNG.exe and a private QA directory.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

class PortableRuntimeTest {
    const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
    static object Call(Type t, string n, params object[] a) { return t.GetMethod(n, Static).Invoke(null, a); }
    static void Check(bool good, string description) { if (!good) throw new Exception(description); Console.WriteLine("PASS: " + description); }
    [STAThread] static int Main(string[] args) {
        try {
            var product = Assembly.LoadFrom(Path.GetFullPath(args[0]));
            var portable = product.GetType("EdSharp.PortableSettings", true);
            var app = product.GetType("EdSharp.App", true);
            string root = Path.Combine(Path.GetFullPath(args[1]), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try {
                string target = Path.Combine(root, "EdSharp.ini"), json = Path.Combine(root, "settings.json");
                app.GetField("IniFile", Static).SetValue(null, target);
                app.GetField("DefaultIniFile", Static).SetValue(null, target);
                app.GetField("DataDir", Static).SetValue(null, root);
                string[] localKeys = { "OpenPrevious", "DiagnosticLogging", "AttachDiagnosticLog", "AutoInstallVerifiedUpdate" };
                string localIni = String.Concat(localKeys.Select(key => key + "=N\r\n"));
                byte[] original = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes("[Options]\r\nWordWrap=N\r\n" + localIni + "[Tokens]\r\nQA=próba łódź\r\n")).ToArray();
                File.WriteAllBytes(target, original);
                var preferences = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                    {"ExtensionDefault", "log"}, {"DateFormat", "dd/MM/yyyy"}, {"QuotePrefix", "» "}, {"IndentUnit", "      "},
                    {"InterfaceLanguage", "pl"}, {"WordWrap", "Y"}
                };
                foreach (string key in localKeys) preferences.Add(key, "Y");
                var queried = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                Func<string, string> option = key => { queried.Add(key); return preferences.ContainsKey(key) ? preferences[key] : null; };
                Call(portable, "Export", json, option, new Dictionary<string, Keys>());
                string exported = File.ReadAllText(json);
                var leaked = localKeys.Where(k => queried.Contains(k) || exported.Contains(k)).ToArray();
                Check(leaked.Length == 0 && !exported.Contains("Tokens"), "export excludes local settings; unexpected keys: " + String.Join(", ", leaked));
                object snapshot = Call(portable, "Read", json);
                string backup = (string)Call(portable, "Apply", target, snapshot);
                Check(File.ReadAllBytes(backup).SequenceEqual(original), "the backup is the exact original INI");
                foreach (var pair in preferences.Where(x => !localKeys.Contains(x.Key)))
                    Check((string)Call(app, "ReadOption", pair.Key, null) == pair.Value, "runtime reads " + pair.Key);
                foreach (string key in localKeys) {
                    Check((string)Call(app, "ReadOption", key, null) == "N", "round-trip leaves " + key + " unchanged");
                    byte[] beforeRejectedImport = File.ReadAllBytes(target);
                    File.WriteAllText(json, "{\"Format\":\"EdSharpNG portable settings\",\"Version\":1,\"Options\":[{\"Key\":\"" + key + "\",\"Value\":\"Y\"}],\"Shortcuts\":[]}");
                    bool rejected = false;
                    try { Call(portable, "Apply", target, Call(portable, "Read", json)); }
                    catch (TargetInvocationException e) { if (!(e.GetBaseException() is InvalidDataException)) throw; rejected = true; }
                    Check(rejected && beforeRejectedImport.SequenceEqual(File.ReadAllBytes(target)), "manual JSON cannot change " + key);
                }
                Check(File.ReadAllText(target).Contains("QA=próba łódź"), "existing Unicode non-option data is unchanged");
            } finally { Directory.Delete(root, true); }
            return 0;
        } catch (Exception e) { Console.Error.WriteLine(e.GetBaseException()); return 1; }
    }
}
