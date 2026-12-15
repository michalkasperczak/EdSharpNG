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
static void Key(Keys key) {
Message m=Message.Create(frame.Handle,256,(IntPtr)(int)key,IntPtr.Zero);
Check(frame.ProcessCmdKey_Helper(ref m,key),"key "+key);
}
static int errors;
[DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int msg,IntPtr wp,IntPtr lp);
[DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr mode,int flags,uint access,IntPtr sa);
[DllImport("user32.dll",SetLastError=true)] static extern bool SetThreadDesktop(IntPtr desk);
static Control FindPicker(Control root) {
 if(root is ListBox || root is TreeView || root is ComboBox)return root;
 foreach(Control c in root.Controls){var x=FindPicker(c);if(x!=null)return x;}return null;
}
static void DialogKey(Keys key,params int[] steps){
 int step=0;
 var sw=Stopwatch.StartNew();
 using(var t=new Timer()){
 t.Interval=20;
 t.Tick+=delegate{
 Form dlg=null;
 foreach(Form f in Application.OpenForms)if(f.Modal && f.Visible)dlg=f;
 if(dlg==null)return;
 t.Stop();
 try{
 var picker=FindPicker(dlg);
 Console.WriteLine("DIALOG "+dlg.Text+" "+(picker==null?"?":picker.GetType().Name)+" "+sw.ElapsedMilliseconds+"ms");
 if(picker==null||step>=steps.Length)throw new Exception("unexpected dialog");
 var tree=picker as TreeView;
 int pick=steps[step++];
 if(tree!=null && pick>=0) tree.SelectedNode=tree.Nodes[pick];
 if(key==Keys.F7){
   var errorsList=picker as ListBox;
   if(errorsList==null || errorsList.Items.Count<2)throw new Exception("expected spelling list");
   Check(errorsList.Focused,"spelling list focused");
   errorsList.SelectedIndex=1;
 }else if(tree==null)throw new Exception("expected tree");
 Console.WriteLine("focus "+picker.Focused);
 var code=(IntPtr)(pick<0?Keys.Escape:Keys.Enter);
 if(!PostMessage(picker.Handle,256,code,(IntPtr)1))throw new Exception("post");
 PostMessage(picker.Handle,257,code,(IntPtr)0xC0000001L);
 }catch(Exception ex){Console.WriteLine(ex);errors++;dlg.DialogResult=DialogResult.Cancel;}
 if(step<steps.Length)t.Start();
 };
 t.Start();Key(key);t.Stop();Application.DoEvents();Console.WriteLine("after Enter "+sw.ElapsedMilliseconds);Console.WriteLine("index "+frame.Child.RTB.Index);Check(step==steps.Length,"dialogs "+key);
 }
}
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



frame.Text="Probe-"+Guid.NewGuid().ToString("N");frame.Width=940;frame.Height=640;frame.Show();Win32.ShowWindow(frame.Handle,1);child.Show();Win32.ShowWindow(child.Handle,3);Application.DoEvents();
var b=new StringBuilder();
int heads=0;
while(b.Length<1000000){
 b.Append("# Program "+heads++ +"\n\n");
 for(int j=0;j<8;j++) b.Append("12:30 Wiadomości i prognoza pogody. "+new string('a',130)+"\nDrugi wiersz opisu programu.\n\n");
}
r.Text="pierwszy\nzakładka\nkoniec";r.Select(9,0);
Key(Keys.Control|Keys.B);r.Select(0,0);r.SelectedText="Dodano\n";r.Select(0,0);Key(Keys.Shift|Keys.PageDown);
Check(r.Index==16,"new bookmark follows insertion");
Check(App.ReadValue("Bookmarks",path,"")=="9","unsaved relocation stays in memory");
r.Select(r.TextLength,0);Key(Keys.Shift|Keys.PageUp);Check(r.Index==16,"reverse bookmark follows insertion");
r.Select(0,0);Key(Keys.Alt|Keys.B);Check(r.Index==16,"Alt+B follows insertion");
Check(child.SaveTextOrRtfFile(path),"save moved mark");
Check(App.ReadValue("Bookmarks",path,"")=="16","persist moved bookmark at save");
r.Text="zmiana\nzakładka\nzakładka\n";r.Select(0,0);Key(Keys.Shift|Keys.PageDown);
Check(r.Index==0,"ambiguous relocation does not jump");
App.WriteValue("Bookmarks",path,"999999");
r.Select(0,0);Key(Keys.Shift|Keys.PageDown);Check(r.Index==0,"stale mark is not EOF");
var longList=new StringBuilder("0");
for(int k=1;k<=90;k++)longList.Append("|"+(k*1234));
App.WriteValue("Bookmarks",path,longList.ToString());
Check(App.ReadValue("Bookmarks",path,"")==longList.ToString(),"long bookmark list survives");
var queue=typeof(Homer.Say).GetMethod("QueueTreeHeading",BindingFlags.Static|BindingFlags.NonPublic);
foreach(bool stale in new[]{true,false}){
 using(var entered=new System.Threading.ManualResetEvent(false))
 using(var release=new System.Threading.ManualResetEvent(false))
 using(var done=new System.Threading.ManualResetEvent(false)){
 int valid=1,calls=0,staleCount=0;
 Func<bool> current=delegate{bool good=System.Threading.Volatile.Read(ref valid)==1;if(!good&&System.Threading.Interlocked.Increment(ref staleCount)==2)done.Set();return good;};
 Func<int> probe=delegate{entered.Set();release.WaitOne(3000);return 0;};
 Func<string,int> speak=delegate(string text){System.Threading.Interlocked.Increment(ref calls);done.Set();return 0;};
 bool pumped=false;
 queue.Invoke(null,new object[]{frame,"Listopad",current,probe,speak});
 Check(entered.WaitOne(2000),"speech probe started");
 frame.BeginInvoke((MethodInvoker)delegate{pumped=true;});Application.DoEvents();
 Check(pumped && calls==0,"message pump active while speech blocked");
 if(stale)System.Threading.Interlocked.Exchange(ref valid,0);
 release.Set();Check(done.WaitOne(2000),"speech worker released");
 Check(calls==(stale?0:1),"obsolete speech suppressed or delivered once");
 }
}
App.DeleteKey("Bookmarks",path);
r.WordWrap=true;r.Text=b.ToString();r.Select(0,0);Application.DoEvents();
Console.WriteLine("length "+r.TextLength+" heads "+heads+" wrap "+r.WordWrap+" visible "+r.Visible+" can "+r.CanFocus);
Action<Keys> move=delegate(Keys k){Message m=new Message();if(!frame.ProcessCmdKey_Helper(ref m,k))throw new Exception(k.ToString());Application.DoEvents();};

Action<string> inspect=delegate(string which){Console.WriteLine("CHECK "+which+" fg "+(Win32.GetForegroundWindow()==frame.Handle)+" active "+(Win32.GetActiveWindow()==frame.Handle)+" contains "+frame.ContainsFocus+" child "+child.ContainsFocus+" edit "+r.Focused+" preview "+(child.MarkdownReviewView!=null && child.MarkdownReviewView.Focused)+" visible "+r.Visible+" can "+r.CanFocus);};
if(args.Length>2 && args[2]=="spelling"){
 // Explicit opt-in. Never fall back to automating Microsoft Word.
 if(!Pisownia.Dostepne())throw new Exception("Windows spelling service unavailable");
 string bad="zzzzxxyyttrrqqww zzzvvppttkkffrr zzzxxyyqqkkmm";
 if(Pisownia.Sprawdz(bad).Count<2)throw new Exception("expected at least two spelling errors");
 int position=b.Length;
 r.AppendText(bad);
 for(int cycle=0;cycle<2;cycle++){
   r.Select(position,cycle==0?bad.Length:0);
   int originalStart=r.SelectionStart, originalLength=r.SelectionLength;
   DialogKey(Keys.F7,-1);
   Check(r.Focused && r.SelectionStart==originalStart && r.SelectionLength==originalLength,"cancel spelling restores selection and focus");
   DialogKey(Keys.F6,heads-4);
   Check(r.Focused && r.Index==b.ToString().IndexOf("# Program "+(heads-4)+"\n",StringComparison.Ordinal),"headings after spelling");
   DialogKey(Keys.F6,-1);
   Check(r.Focused,"focus after reopening and cancelling tree");
 }
 Check(r.Text==b.ToString()+bad,"spelling cancellation preserves text");
 r.Text=b.ToString();r.Select(0,0);
}
for(int trial=0;trial<2;trial++){
 if(trial!=0){r.AppendText("x");r.Select(0,0);}
 Time("Escape",1,delegate {move(Keys.Escape);});
 Check(child.MarkdownReviewMode,"preview");inspect("initial");
 inspect("before");DialogKey(Keys.F6,heads-4);inspect("after");
 int target=r.Text.IndexOf("# Program "+(heads-4)+"\n");
 Check(child.MarkdownReviewView.SelectionStart==child.MarkdownReviewSourceToView[target],"target view");
 Check(child.MarkdownReviewView.Focused,"view focus returned");
 move(Keys.Escape);
 Check(!child.MarkdownReviewMode && r.Index==target,"Escape retains exact source");
 r.Select(0,0);
 DialogKey(Keys.F6,heads-4);
 inspect("edit"); Check(r.Index==target,"target edit");
 Check(r.Focused,"edit focus returned");
 DialogKey(Keys.F6,-1);Check(r.Index==target && r.Focused,"cancel preserves target and focus");
}
}
return errors;
} catch(Exception e){Console.WriteLine(e);return 1;}
}
}