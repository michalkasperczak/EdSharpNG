// Windows/.NET Framework: compile with System.Windows.Forms.dll, then pass the
// full path to EdSharpNG.exe. Exercises the real Lbc picker and native list HWND.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

internal static class ListPrefixTest
{
    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);
    private const int CharMessage = 0x0102;
    private const int KeyDownMessage = 0x0100;
    private const int GetCaretIndex = 0x019f;
    private static int failures;

    private static void Send(ListBox list, int message, int value)
    {
        SendMessage(list.Handle, message, (IntPtr)value, (IntPtr)1);
    }

    private static void Type(ListBox list, string text)
    {
        foreach (char c in text) Send(list, CharMessage, c);
    }

    private static void Check(bool success, string label, ListBox list)
    {
        Console.WriteLine("{0}: {1} (selected={2})", success ? "PASS" : "FAIL", label, list.SelectedIndex);
        if (!success) failures++;
    }

    [STAThread]
    private static int Main(string[] args)
    {
        var assembly = Assembly.LoadFrom(args[0]);
        var type = assembly.GetType("Homer.LbcDialog", true);
        var entries = new List<string> { "Zero", "Atlas.txt", "Audio.mp3", "Umbra.txt", "Łasica.txt", "Łódź.wav", "AA notes.txt", "Atlas two.txt" };
        using (var dialog = (IDisposable)Activator.CreateInstance(type, "Isolated list QA", null))
        {
            var add = type.GetMethod("addListBox", new[] { typeof(IList<string>), typeof(string), typeof(string) });
            var list = (ListBox)add.Invoke(dialog, new object[] { entries, "", "" });
            var other = (ListBox)add.Invoke(dialog, new object[] { entries, "", "" });
            list.SelectedIndex = 0;
            Type(list, "A");
            Check(list.SelectedIndex == 1, "A first selects Atlas", list);
            Type(list, "u");
            Check(list.SelectedIndex == 2, "A then u selects Audio, not Umbra", list);
            Check(list.SelectedIndices.Count == 1 && SendMessage(list.Handle, GetCaretIndex, IntPtr.Zero, IntPtr.Zero).ToInt32() == 2,
                "selection and native caret both on Audio", list);
            Send(list, KeyDownMessage, (int)Keys.Down);
            Check(list.SelectedIndex == 3, "Down moves from Audio to Umbra", list);
            Type(list, "AA");
            Check(list.SelectedIndex == 6, "literal repeated letters can match a filename", list);
            Send(list, KeyDownMessage, (int)Keys.Home);
            Type(list, "aaa");
            Check(list.SelectedIndex == 7, "repeat cycles to next A when longer prefix is absent", list);
            Type(list, "a");
            Check(list.SelectedIndex == 1, "repeat wraps", list);
            Type(list, "x");
            Check(list.SelectedIndex == 1, "unmatched prefix leaves selection as it was", list);
            Thread.Sleep(1250);
            Type(list, "u");
            Check(list.SelectedIndex == 3, "pause starts independent U search", list);
            Send(list, KeyDownMessage, (int)Keys.Home);
            Type(list, "Łó");
            Check(list.SelectedIndex == 5, "Unicode Polish prefix", list);
            other.SelectedIndex = 0;
            Type(other, "u");
            Check(other.SelectedIndex == 3, "typing state belongs to one list", other);
            Send(list, KeyDownMessage, (int)Keys.Home);
            Type(list, "atlas t");
            Check(list.SelectedIndex == 7, "space inside a prefix", list);
        }
        return failures == 0 ? 0 : 1;
    }
}
