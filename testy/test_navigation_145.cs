using EdSharp;
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Globalization;
class DocumentTests {
static void Check(bool ok,string label) { if (!ok) throw new Exception(label);Console.WriteLine("PASS "+label); }
static void Time(string name,int n,Action act) {
var sw=Stopwatch.StartNew();
for(int i=0;i<n;i++) act();
Console.WriteLine("{0}: {1:F3} ms/op ({2})",name,sw.Elapsed.TotalMilliseconds/n,n);
}
static MdiFrame frame;
static void Key(Keys key) {
Message m=Message.Create(frame.Handle,256,(IntPtr)(int)key,IntPtr.Zero);
Check(frame.ProcessCmdKey_Helper(ref m,key),"key "+key);
}
[STAThread] static int Main(string[] args) {
try {
string dir=Path.GetFullPath(args[0]);
if(Directory.Exists(dir))throw new Exception("Use fresh scratch directory");
Directory.CreateDirectory(dir);
App.DataDir=dir;App.ProgramDir=Path.GetDirectoryName(typeof(App).Assembly.Location);
App.ProgramName="EdSharpNG";App.NetDir=RuntimeEnvironment.GetRuntimeDirectory();
App.IniFile=App.DefaultIniFile=Path.Combine(dir,"test.ini");
File.WriteAllText(App.IniFile,"[Options]\r\nMaximizeWindow=N\r\nWordWrap=N\r\n");
App.SpeechLog=Path.Combine(dir,"speech.log");App.ErrorLog=Path.Combine(dir,"error.log");
App.IndentModeFile=Path.Combine(dir,"indent");App.TempFile=Path.Combine(dir,"temp");
App.HotkeyIniFile=Path.Combine(App.ProgramDir,"Hotkeys.ini");
App.BomDictionary=Util.GetBomDictionary();App.SetConfigurationValues();App.ExtraSpeech=false;
JezykInterfejsu.Initialize(args[1],CultureInfo.GetCultureInfo(args[1]=="pl"?"pl-PL":"en-US"));
Sesja.Przygotuj(dir);
using(frame=App.Frame=new MdiFrame()){
var handle=frame.Handle;
string path=Path.Combine(dir,"Test.md");
var child=new MdiChild(frame,path);
var r=child.RTB;handle=r.Handle;


r.Text="# A\n\n \t\nPierwszy\nDrugi\n\n~~~\n# Kod\n~~~\n\n## B\n\nOstatni";
r.Select(0,0);
Key(Keys.Control|Keys.PageDown);
Check(r.Index==r.Text.IndexOf("## B"),"skip fenced heading");
Key(Keys.Control|Keys.PageUp);Check(r.Index==0,"previous heading");
Key(Keys.Escape);
var v=child.MarkdownReviewView;handle=v.Handle;
Key(Keys.Control|Keys.Down);Check(v.SelectionStart==v.Text.IndexOf("Pierwszy"),"skip blank and whitespace");
Key(Keys.Control|Keys.Down);Check(v.SelectionStart==v.Text.IndexOf("Drugi"),"hard break");
Key(Keys.Control|Keys.Up);Check(v.SelectionStart==v.Text.IndexOf("Pierwszy"),"back");
Key(Keys.Escape);Check(r.Index==r.Text.IndexOf("Pierwszy"),"return to source");
r.Select(0,0);
Key(Keys.Shift|Keys.Escape);Key(Keys.Control|Keys.Down);
Check(v.SelectionStart==v.Text.IndexOf("Pierwszy"),"detached navigation");
Key(Keys.Escape);Check(r.Index==0,"detached preserves caret");
r.Text="Start\n\n# Added\n\nEnd";r.Select(0,0);
Key(Keys.Control|Keys.PageDown);Check(r.Index==7,"invalidate headings");
var b=new StringBuilder();
for(int i=0;i<100;i++) b.Append("# Żółć 🐢 "+i+"\n\n**tekst** {\\rtf1}\tA\n\n");
r.Text=b.ToString();r.Select(0,0);Key(Keys.Escape);
Check(v.Text.Contains("Żółć 🐢 99")&&v.Text.Contains("tekst {\\rtf1}\tA"),"unicode and literal RTF");
v.Select(0,1);Check(v.SelectionFont.Bold && v.SelectionFont.Size>v.Font.Size,"heading format");
v.Select(v.Text.IndexOf("tekst"),1);Check(v.SelectionFont.Bold,"inline bold");
v.Select(v.Text.IndexOf("rtf1"),1);Check(!v.SelectionFont.Bold,"regular");
v.Select(0,0);Key(Keys.Control|Keys.PageDown);Check(v.SelectionStart==v.Text.IndexOf("Żółć 🐢 1"),"next preview heading");
Key(Keys.Control|Keys.PageUp);Check(v.SelectionStart==0,"previous preview heading");
Key(Keys.Escape);
}
return 0;
} catch(Exception e){Console.WriteLine(e);return 1;}
}
}
