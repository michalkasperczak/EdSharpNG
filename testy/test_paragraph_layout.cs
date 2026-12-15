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
static void Check(bool ok,string label) { if (!ok) {Console.WriteLine("FAIL "+label);errors++;}else Console.WriteLine("PASS "+label); }
static void Time(string name,int n,Action act) {
var sw=Stopwatch.StartNew();
for(int i=0;i<n;i++) act();
Console.WriteLine("{0}: {1:F3} ms/op ({2})",name,sw.Elapsed.TotalMilliseconds/n,n);
}
static MdiFrame frame;
static int errors;
[DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr mode,int flags,uint access,IntPtr sa);
[DllImport("user32.dll",SetLastError=true)] static extern bool SetThreadDesktop(IntPtr desk);
static int Main(string[] args) {
try {
var desk=CreateDesktop("EdSharpTest"+Guid.NewGuid().ToString("N"),IntPtr.Zero,IntPtr.Zero,0,0x1ff,IntPtr.Zero);
if(desk==IntPtr.Zero||!SetThreadDesktop(desk))throw new Exception("isolated desktop unavailable");
int status=1;
var thread=new System.Threading.Thread(delegate(){status=Run(args);});
thread.SetApartmentState(System.Threading.ApartmentState.STA);
thread.Start();thread.Join();return status;}catch(Exception e){Console.WriteLine(e);return 1;}}
static int Run(string[] args){try{
string dir=Path.GetFullPath(args[0]);
if(Directory.Exists(dir))throw new Exception("Use fresh scratch directory");
Directory.CreateDirectory(dir);
App.DataDir=dir;App.ProgramDir=Path.GetDirectoryName(typeof(App).Assembly.Location);
App.ProgramName="EdSharpNG";App.NetDir=RuntimeEnvironment.GetRuntimeDirectory();
App.IniFile=App.DefaultIniFile=Path.Combine(dir,"test.ini");
File.WriteAllText(App.IniFile,"[Options]\r\nMaximizeWindow=N\r\nWordWrap=Y\r\n");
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



frame.Text="Probe-"+Guid.NewGuid().ToString("N");frame.Width=940;frame.Height=640;frame.Show();child.Show();Application.DoEvents();
var b=new StringBuilder();
int heads=0;
while(b.Length<1000000){
 b.Append("# Program "+heads++ +"\n\n");
 for(int j=0;j<8;j++) b.Append("12:30 Wiadomości i prognoza pogody. "+new string('a',130)+"\nDrugi wiersz opisu programu.\n\n");
}
r.WordWrap=true;r.Text=b.ToString();r.Select(0,0);Application.DoEvents();
Console.WriteLine("length "+r.TextLength+" heads "+heads+" wrap "+r.WordWrap+" visible "+r.Visible);
Action<Keys> move=delegate(Keys k){Message m=new Message();if(!frame.ProcessCmdKey_Helper(ref m,k))throw new Exception(k.ToString());Application.DoEvents();};


var targets=new System.Collections.Generic.List<int>();
string input=b.ToString();
for(int i=0;i>=0 && i<input.Length;){
 targets.Add(i);
 int split=input.IndexOf("\n\n",i,StringComparison.Ordinal);
 i=split<0?-1:split+2;
}
int resize=0;
r.SizeChanged+=delegate{resize++;};
int initial=targets.Count-80;
foreach(bool wrap in new[]{true,false}){
 r.WordWrap=wrap;r.Index=targets[initial];Application.DoEvents();
 Console.WriteLine("wrap "+wrap);
 int at=initial;
 foreach(Keys key in new[]{Keys.Up,Keys.Down}){
  resize=0;
  Time("Ctrl+"+key,20,delegate {
   move(Keys.Control|key);
   at+=key==Keys.Up?-1:1;
   if(r.Index!=targets[at])throw new Exception("unexpected caret "+r.Index+" expected "+targets[at]);
  });
  Console.WriteLine("resize "+resize+" position "+r.Index);
  Check(resize==0,"stable editor size");
 }
 Check(r.Text==input,"document unchanged");
}
var rest=typeof(MdiFrame).GetMethod("GetTextAfterReaderUnit",BindingFlags.Static|BindingFlags.NonPublic);
Check((string)rest.Invoke(null,new object[]{"Pierwszy\nDrugi\nTrzeci\n\n"})=="Drugi\nTrzeci","speech supplement preserves hard breaks");
}
return errors;
} catch(Exception e){Console.WriteLine(e);return 1;}
}
}