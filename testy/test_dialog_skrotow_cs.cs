using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public static class JezykInterfejsu {
    public static string Wybierz(string en, string pl) { return en; }
}

public static class Util {
    public static string KeyToSpoken(Keys key) {
        if (key == Keys.None) return "";
        Keys code = key & Keys.KeyCode;
        string text = code == Keys.Return ? "Enter" : code.ToString();
        string modifiers = "";
        if ((key & Keys.Control) == Keys.Control) modifiers += "Control+";
        if ((key & Keys.Alt) == Keys.Alt) modifiers += "Alt+";
        if ((key & Keys.Shift) == Keys.Shift) modifiers += "Shift+";
        return modifiers + text;
    }
}

class TestDialogSkrotow {
    static int failed;
    const uint DesktopAllAccess = 0x000F01FF;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr deviceMode, int flags, uint desiredAccess, IntPtr securityAttributes);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SetThreadDesktop(IntPtr desktop);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool CloseDesktop(IntPtr desktop);

    static void Check(bool condition, string name) {
        if (condition) Console.WriteLine("OK   " + name);
        else { failed++; Console.WriteLine("FAIL " + name); }
    }

    static bool SendProcessCmdKey(Form form, Keys key) {
        MethodInfo method = typeof(Form).GetMethod("ProcessCmdKey", BindingFlags.Instance | BindingFlags.NonPublic);
        Message message = Message.Create(IntPtr.Zero, 0, IntPtr.Zero, IntPtr.Zero);
        object[] args = new object[] { message, key };
        return (bool)method.Invoke(form, args);
    }

    static void CreatePrivateControlHandles(Control control) {
        control.CreateControl();
        IntPtr ignored = control.Handle;
        foreach (Control child in control.Controls) CreatePrivateControlHandles(child);
    }

    // Button.PerformClick deliberately refuses an invisible owner. This invokes
    // the real Button's registered Click event after every control has a handle,
    // while the fallback window remains hidden and never receives live focus.
    static void Click(Button button) {
        MethodInfo method = typeof(Button).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic);
        method.Invoke(button, new object[] { EventArgs.Empty });
    }

    static bool HasUniqueActionMnemonics(Control editor) {
        string[] names = { "change", "remove", "restoreSelected", "restoreAll", "save", "cancel" };
        var seen = new HashSet<char>();
        foreach (string name in names) {
            Button button = (Button)editor.Controls.Find(name, true)[0];
            int marker = button.Text.IndexOf('&');
            if (marker < 0 || marker + 1 >= button.Text.Length) continue;
            if (!seen.Add(Char.ToUpperInvariant(button.Text[marker + 1]))) return false;
        }
        return true;
    }

    [STAThread]
    static int Main() {
        IntPtr desktop = CreateDesktop("EdSharpShortcutTest_" + Environment.TickCount.ToString(), IntPtr.Zero, IntPtr.Zero, 0, DesktopAllAccess, IntPtr.Zero);
        bool isolated = desktop != IntPtr.Zero && SetThreadDesktop(desktop);
        if (!isolated) {
            Console.WriteLine("NOTE isolated desktop unavailable; controls stay hidden and are never activated on the live desktop");
            if (desktop != IntPtr.Zero) CloseDesktop(desktop);
            desktop = IntPtr.Zero;
        }
        try {
        var commands = new List<EdSharp.ShortcutEditor.Command> {
            new EdSharp.ShortcutEditor.Command("open", "Open document", Keys.Control | Keys.O),
            new EdSharp.ShortcutEditor.Command("save", "Save document", Keys.Control | Keys.S)
        };
        var original = new Dictionary<string, Keys> { { "open", Keys.None } };
        int saved = 0;
        IDictionary<string, Keys> received = null;
        Func<IDictionary<string, Keys>, string> valid = delegate(IDictionary<string, Keys> values) {
            string owner = null;
            foreach (var pair in values) {
                if (pair.Value == Keys.None) continue;
                if (owner != null && values[owner] == pair.Value)
                    return Util.KeyToSpoken(pair.Value) + " is already assigned: " + owner + " and " + pair.Key;
                owner = pair.Key;
            }
            return "";
        };
        Func<IDictionary<string, Keys>, string> save = delegate(IDictionary<string, Keys> values) {
            saved++; received = new Dictionary<string, Keys>(values); return "";
        };

        using (EdSharp.ShortcutEditor editor = new EdSharp.ShortcutEditor(commands, original, valid, save)) {
            CreatePrivateControlHandles(editor);
            if (isolated) { editor.Show(); Application.DoEvents(); }
            Check(editor.IsHandleCreated, "editor has a real native handle without taking live-desktop focus");
            Check(editor.Text == "Keyboard shortcuts", "editor has a localized title");
            Check(editor.Controls.Find("filter", true).Length == 1, "editor has a named filter field");
            Check(editor.Controls.Find("commands", true).Length == 1, "editor has a named command list");
            Check(HasUniqueActionMnemonics(editor), "editor action mnemonics are unique");
            Check(editor.AcceptButton == null, "Enter outside the Save button is not a default save action");

            ListView list = (ListView)editor.Controls.Find("commands", true)[0];
            Check(list.Items.Count == 2, "editor lists every named command");
            Check(list.Items[0].SubItems[1].Text == "No shortcut", "explicit None is shown as no shortcut");

            TextBox filter = (TextBox)editor.Controls.Find("filter", true)[0];
            filter.Text = "save";
            Check(list.Items.Count == 1 && (string)list.Items[0].Tag == "save", "filter keeps matching command by caption");
            filter.Text = "";
            list.Items[1].Selected = true;
            list.FocusedItem = list.Items[1];

            Button remove = (Button)editor.Controls.Find("remove", true)[0];
            Click(remove);
            Check(list.Items[1].SubItems[1].Text == "No shortcut", "remove creates an explicit unbind");

            Button restore = (Button)editor.Controls.Find("restoreSelected", true)[0];
            Click(restore);
            Check(list.Items[1].SubItems[1].Text == "Control+S", "restore selected returns to the default shortcut");

            Button saveButton = (Button)editor.Controls.Find("save", true)[0];
            Click(saveButton);
            Check(saved == 1, "save invokes the supplied persistence delegate once");
            Check(received != null && received.ContainsKey("open") && received["open"] == Keys.None && !received.ContainsKey("save"),
                "save retains explicit unbind and omits restored defaults");
            Check(original.ContainsKey("open") && original["open"] == Keys.None && original.Count == 1,
                "editor never mutates caller overrides");
        }

        using (EdSharp.ShortcutCaptureDialog capture = new EdSharp.ShortcutCaptureDialog("Save document", Keys.Control | Keys.S)) {
            CreatePrivateControlHandles(capture);
            if (isolated) { capture.Show(); Application.DoEvents(); }
            Check(!SendProcessCmdKey(capture, Keys.ControlKey), "modifier alone is not captured");
            Check(!SendProcessCmdKey(capture, Keys.Tab), "Tab remains available for dialog navigation");
            Check(!SendProcessCmdKey(capture, Keys.Escape), "Escape remains available for cancellation");
            Check(SendProcessCmdKey(capture, Keys.Control | Keys.Shift | Keys.P), "real ProcessCmdKey captures one chord");
            Check(capture.CapturedShortcut == (Keys.Control | Keys.Shift | Keys.P), "captured chord preserves modifiers and key");
            Check(capture.DialogResult == DialogResult.OK, "capturing a chord accepts the capture dialog");
        }

        Console.WriteLine("RESULT failed=" + failed);
        return failed == 0 ? 0 : 1;
        }
        finally {
            if (desktop != IntPtr.Zero) CloseDesktop(desktop);
        }
    }
}
