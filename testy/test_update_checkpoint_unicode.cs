// Compile against the built EdSharpNG.exe, System.Windows.Forms, System.Drawing.
// This harness uses an isolated profile, never calls App.Main or launches Setup.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows.Forms;
using EdSharp;

class UpdateCheckpointUnicodeTest {
 [STAThread] static int Main(string[] args) {
  try {
   if (args.Length != 1) throw new ArgumentException("Supply a new profile directory under the test program directory.");
   string root = AppDomain.CurrentDomain.BaseDirectory;
   App.DataDir = Path.GetFullPath(args[0]);
   if (!String.Equals(Path.GetDirectoryName(App.DataDir), root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) || Directory.Exists(App.DataDir))
    throw new ArgumentException("Profile must be a new direct child of the test program directory.");
   Directory.CreateDirectory(App.DataDir);
   App.ProgramName = "EdSharpNG";
   App.ProgramDir = root;
   App.NetDir = RuntimeEnvironment.GetRuntimeDirectory();
   App.DefaultIniFile = Path.Combine(root, "EdSharp.ini");
   App.IniFile = Path.Combine(App.DataDir, "test.ini");
   App.HotkeyIniFile = Path.Combine(root, "Hotkeys.ini");
   App.TempFile = Path.Combine(App.DataDir, "test.tmp");
   App.IndentModeFile = Path.Combine(App.DataDir, "indent.tmp");
   App.SpeechLog = Path.Combine(App.DataDir, "speech.log");
   App.ErrorLog = Path.Combine(App.DataDir, "errors.log");
   App.BomDictionary = Util.GetBomDictionary();
   App.SetConfigurationValues();
   App.ExtraSpeech = false;
   App.WriteOption("RestoreSession", "N");
   App.WriteOption("AutoSaveSeconds", "0");
   App.Frame = new MdiFrame();
   const string plain = "A\u00a0B\u2011C\n\u017b\u00f3\u0142\u0107 \U0001f600";
   const string rich = "Red\u00a0text";
   MdiChild a = new MdiChild(App.Frame, "NoName");
   a.RTB.Text = plain;
   a.RTB.Select(1, 3);
   a.RTB.Modified = true;
   string file = Path.Combine(App.DataDir, "unicode.rtf");
   System.IO.File.WriteAllText(file, @"{\rtf1 Original}");
   MdiChild b = new MdiChild(App.Frame, file);
   b.RTB.Text = rich;
   b.RTB.Select(0, 3);
   b.RTB.SelectionColor = Color.DarkRed;
   b.RTB.Modified = true;
   Require(a.RTB.Text == plain && b.RTB.Text == rich, "fixture keeps NBSP and nonbreaking hyphen in real editor controls");
   string inert = Path.Combine(App.DataDir, "inert.txt");
   System.IO.File.WriteAllText(inert, "not executable");
   string hash;
   using (SHA256 sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(System.IO.File.ReadAllBytes(inert))).Replace("-", "");
   UpdateSession session = App.Frame.CaptureUpdateSession(inert, hash, "99.0.0");
   Require(session.Documents.Count == 2 && session.Documents[0].Text == plain && session.Documents[1].Text == rich, "all open buffers captured with exact Unicode");
   Require(a.RTB.Modified && b.RTB.Modified && App.Frame.MdiChildren.Length == 2, "checkpoint does not close or save documents");
   string folder = UpdateStore.Create(App.DataDir, session);
   UpdateStore.SetState(folder, "committed");
   Require(App.Frame.RestoreUpdateSession(Path.GetFileName(folder)), "own checkpoint restores successfully with session option off");
   var restored = new List<MdiChild>();
   foreach (MdiChild child in App.Frame.MdiChildren) if (child != a && child != b) restored.Add(child);
   restored.Sort(delegate(MdiChild x, MdiChild y) { return x.OpenSequence.CompareTo(y.OpenSequence); });
   Require(restored.Count == 2 && restored[0].RTB.Text == plain && restored[1].RTB.Text == rich, "restored buffers match exactly");
   Require(restored[0].RTB.Modified && restored[1].RTB.Modified && restored[1].File == file, "restored unsaved markers and original path");
   Require(restored[0].RTB.SelectionStart == 1 && restored[0].RTB.SelectionLength == 3 && restored[1].RTB.SelectionColor == Color.DarkRed, "selection and RTF formatting survive");
   Require(System.IO.File.ReadAllText(file) == @"{\rtf1 Original}", "document on disk is unchanged");
   session.Documents[0].Rtf = @"{\rtf1 Other text}";
   string bad = UpdateStore.Create(App.DataDir, session);
   UpdateStore.SetState(bad, "committed");
   Require(!App.Frame.RestoreUpdateSession(Path.GetFileName(bad)) && App.Frame.MdiChildren.Length == 4 && UpdateStore.ReadState(bad) == "committed", "mismatching checkpoint is rejected without consuming it or modifying open windows");
   return 0;
  } catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
  finally {
   if (App.Frame != null) {
    foreach (Form f in App.Frame.MdiChildren) f.Dispose();
    App.Frame.Dispose();
   }
  }
 }

 static void Require(bool ok, string detail) {
  if (!ok) throw new InvalidOperationException(detail);
  Console.WriteLine("PASS: " + detail);
 }
}
