using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

// Run against the released EXE (RED), then the candidate (GREEN). No App.Main, UI or user files.
class ShortcutBindingTest {
    static int checks;
    static void Check(bool ok, string name) {
        if (!ok) throw new Exception(name);
        ++checks;
    }
    [STAThread] static int Main(string[] args) {
        try {
            var product = Assembly.LoadFrom(Path.GetFullPath(args[0]));
            var type = product.GetType("EdSharp.ShortcutBindings");
            Check(type != null, "Cannot change command shortcuts in the published application");
            var resolve = type.GetMethod("Validate", BindingFlags.NonPublic | BindingFlags.Static);
            var all = new Dictionary<string, Keys>(StringComparer.OrdinalIgnoreCase) {
                {"Open", Keys.Control | Keys.O}, {"Find", Keys.Control | Keys.F},
                {"Key Describer", Keys.Control | Keys.F1}, {"Menu only", Keys.None}
            };
            var fixedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Key Describer" };
            var custom = new Dictionary<string, Keys>(StringComparer.OrdinalIgnoreCase);
            Func<string> validate = () => (string)resolve.Invoke(null, new object[] { all, fixedIds, custom, (Func<string, string>)(id => "caption:" + id) });
            custom["Open"] = Keys.Control | Keys.F;
            Check(validate().Contains("caption:Find"), "conflict names the other command");
            custom["Find"] = Keys.Control | Keys.O;
            Check(validate() == "", "atomic swap");
            custom["Open"] = Keys.None;
            Check(validate() == "", "unbind one command");
            custom["Menu only"] = Keys.Control | Keys.F12;
            Check(validate() == "", "bind menu-only command");
            custom["Menu only"] = Keys.Control | Keys.Alt | Keys.A;
            Check(validate() != "", "AltGr protected");
            custom["Menu only"] = Keys.Alt | Keys.Shift | Keys.P;
            Check(validate() != "", "contextual copy protected");
            custom["Menu only"] = Keys.Control | Keys.C;
            Check(validate() != "", "native copy protected");
            custom["Menu only"] = Keys.Control | Keys.Shift | Keys.D1;
            Check(validate() != "", "Markdown heading shortcut protected");
            custom.Remove("Menu only"); custom["Key Describer"] = Keys.None;
            Check(validate() != "", "preserve keyboard help");
            custom.Remove("Key Describer"); custom["nonexistent"] = Keys.None;
            Check(validate() != "", "reject unknown imported ID");
            Console.WriteLine("PASS: " + checks); return 0;
        } catch (Exception e) { Console.Error.WriteLine(e.GetBaseException().Message); return 1; }
    }
}
