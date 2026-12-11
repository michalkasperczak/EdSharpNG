// Compile with csc /r:System.Windows.Forms.dll /r:System.Drawing.dll.
// Run each language in a separate process: test_window_number.exe <EdSharpNG.exe> <new scratch dir> <pl|en> [live]
using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

static class TestWindowNumber {
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic;
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, StringBuilder name, int size);
    static Assembly product;
    static Type app;
    static Form frame;
    static string root, capture, first, second;
    static int failures;

    static void Set(string name, object value) { app.GetField(name, Any | BindingFlags.Static).SetValue(null, value); }
    static object Static(Type type, string name, params object[] args) {
        return type.InvokeMember(name, Any | BindingFlags.Static | BindingFlags.InvokeMethod, null, null, args);
    }
    static Form Open(string path) {
        File.WriteAllText(path, "Private test fixture.");
        Form child = (Form)Activator.CreateInstance(product.GetType("EdSharp.MdiChild", true), frame, path);
        child.Show(); return child;
    }
    static string Active() { return frame.ActiveMdiChild == null ? "" : frame.ActiveMdiChild.Text; }
    static void Check(bool success, string label) {
        Console.WriteLine((success ? "PASS: " : "FAIL: ") + label);
        if (!success) failures++;
    }
    static void Key(Keys digit, bool? handled, string active, string message) {
        File.WriteAllText(capture, "");
        var method = frame.GetType().GetMethod("ProcessCmdKey_Helper");
        Message msg = Message.Create(frame.Handle, 0x100, (IntPtr)(int)digit, IntPtr.Zero);
        bool dispatched = (bool)method.Invoke(frame, new object[] {msg, Keys.Control | digit});
        string text = File.ReadAllText(capture).Trim();
        Check((!handled.HasValue || dispatched == handled.Value) && Active() == active && text == message,
            digit + ": handled=" + dispatched + "; active=" + Active() + "; message=" + (text.Length == 0 ? "<none>" : text));
    }
    static void Run() {
        Key(Keys.D1, true, "", "");
        Form a = Open(first), b = Open(second);
        b.Activate();
        Key(Keys.D1, true, a.Text, a.Text);
        Key(Keys.D2, true, b.Text, b.Text);
        for (Keys digit=Keys.D3; digit<=Keys.D9; digit++) Key(digit, true, b.Text, "");
        Key(Keys.D0, null, b.Text, ""); // Also permit WinForms base handling; no EdSharp tab action.
        Key(Keys.NumPad3, true, b.Text, "");
        Key(Keys.NumPad1, true, a.Text, a.Text);
        Key(Keys.D1, true, a.Text, a.Text); // Already-selected tab still announces its file.
        frame.GetType().GetField("KeyDescriber", Any | BindingFlags.Instance).SetValue(frame, true);
        Key(Keys.D3, true, a.Text, CultureInfo.CurrentCulture.Name=="pl-PL" ? "Przejdź do okna 3" : "Go to window 3");
        frame.GetType().GetField("KeyDescriber", Any | BindingFlags.Instance).SetValue(frame, false);
        b.Close();
        Key(Keys.D2, true, a.Text, "");
        a.Close();
        Key(Keys.D9, true, "", "");
    }
    static string ClassName(IntPtr hwnd) { var b=new StringBuilder(256); GetClassName(hwnd,b,b.Capacity); return b.ToString(); }
    static void Live() {
        Form a = Open(first), b = Open(second);
        a.Activate();
        a.Controls[0].Focus();
        frame.Activate(); SetForegroundWindow(frame.Handle);
        var timer = new Timer { Interval=125 };
        var clock=Stopwatch.StartNew();
        timer.Tick += delegate {
            IntPtr fg=GetForegroundWindow();
            // Atomically replaced so a reader cannot pick up a partly written state.
            string path=Path.Combine(root,"state.txt"), tmp=path+".tmp";
            Form c=frame.ActiveMdiChild;
            File.WriteAllLines(tmp, new [] {Process.GetCurrentProcess().Id.ToString(), frame.Handle.ToInt64().ToString(), ClassName(frame.Handle), fg.ToInt64().ToString(), Active(), c==null ? "" : c.Controls[0].Handle.ToInt64().ToString(), c==null ? "" : c.Controls[0].Focused.ToString()});
            if (File.Exists(path)) File.Replace(tmp,path,null); else File.Move(tmp,path);
            if (File.Exists(Path.Combine(root,"stop")) || clock.Elapsed.TotalMinutes>12) { timer.Stop(); frame.Close(); }
        };
        timer.Start();
    }
    [STAThread] static int Main(string[] args) {
        try {
            string exe = Path.GetFullPath(args[0]); root=Path.GetFullPath(args[1]);
            bool live = args.Length==4 && args[3]=="live";
            if (Directory.Exists(root)) throw new IOException("Scratch directory must not exist");
            Directory.CreateDirectory(root); Directory.SetCurrentDirectory(root);
            capture=Path.Combine(root,"capture.txt");
            first=Path.Combine(root,"Atlas QA.txt"); second=Path.Combine(root,"Umbra QA.txt");
            product=Assembly.LoadFrom(exe);
            if (product.Location != exe) throw new InvalidOperationException("Wrong product binary");
            app=product.GetType("EdSharp.App",true);
            string ini=Path.Combine(root,"test.ini");
            File.WriteAllText(ini,"[Options]\r\nMaximizeWindow=N\r\nWordWrap=Y\r\n");
            Set("DataDir",root); Set("ProgramDir",Path.GetDirectoryName(exe)); Set("NetDir",RuntimeEnvironment.GetRuntimeDirectory());
            Set("ProgramName","EdSharpNG"); Set("IniFile",ini); Set("DefaultIniFile",ini);
            Set("TempFile",capture); Set("HotkeyIniFile",Path.Combine(Path.GetDirectoryName(exe),"Hotkeys.ini"));
            foreach(string name in new[]{"SpeechLog","ErrorLog","IndentModeFile"}) Set(name,Path.Combine(root,name));
            Set("BomDictionary",Static(product.GetType("EdSharp.Util",true),"GetBomDictionary"));
            Static(app,"SetConfigurationValues");
            Set("ExtraSpeech",live); Set("CaptureOutput",!live);
            var culture=CultureInfo.GetCultureInfo(args[2]=="pl"?"pl-PL":"en-US");
            System.Threading.Thread.CurrentThread.CurrentCulture=culture;
            Static(product.GetType("JezykInterfejsu",true),"Initialize",args[2],culture);
            frame=(Form)Activator.CreateInstance(product.GetType("EdSharp.MdiFrame",true)); Set("Frame",frame);
            using(frame) {
                frame.Text="EdSharp QA 143 - Windows"; frame.StartPosition=FormStartPosition.CenterScreen;
                frame.WindowState=FormWindowState.Normal; frame.Size=new Size(740,480);
                if (live) Static(product.GetType("Homer.Say",true),"attach",frame);
                frame.Shown += delegate {frame.BeginInvoke((Action)delegate {
                    try {if (live) Live(); else Run();}
                    catch (Exception e) {File.WriteAllText(Path.Combine(root,"fatal.txt"),e.ToString()); failures++; frame.Close();}
                    finally {if (!live && !frame.IsDisposed) frame.Close();}
                });};
                Application.Run(frame);
            }
            File.WriteAllText(Path.Combine(root,"closed.txt"),failures.ToString());
            return failures==0 ? 0 : 1;
        } catch(Exception e) { Console.Error.WriteLine(e); return 2; }
    }
}
