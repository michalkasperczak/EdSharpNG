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
static void ListFind(ListBox lb) {
 var keyDown=typeof(Control).GetMethod("OnKeyDown",BindingFlags.Instance|BindingFlags.NonPublic);
 Action<Keys> key=delegate(Keys k){keyDown.Invoke(lb,new object[]{new KeyEventArgs(k)});};
 Check(lb.ContainsFocus,"list initial focus");
 typeof(Control).GetMethod("OnKeyPress",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(lb,new object[]{new KeyPressEventArgs('t')});
 Check(lb.SelectedIndex==1,"type prefix");
 foreach(bool cancel in new[]{false,true}){
 using(var promptTimer=new Timer()){
 promptTimer.Interval=40;
 bool opened=false;
 promptTimer.Tick+=delegate{
 foreach(Form f in Application.OpenForms){
 if(!f.Modal || f==lb.FindForm())continue;
 TextBox box=f.ActiveControl as TextBox;
 if(box==null)continue;
 promptTimer.Stop();opened=true;
 Console.WriteLine("search "+f.Text+" / "+box.AccessibleName);
 Check(box.ContainsFocus,"search prompt initial focus");
 box.Text=cancel?"not present":"O";
 if(cancel)f.CancelButton.PerformClick();else f.AcceptButton.PerformClick();
 break;
 }
 };
 promptTimer.Start();key(Keys.Control|Keys.J);promptTimer.Stop();
 Check(opened&&lb.ContainsFocus,"Ctrl+J return focus");
 Check(lb.SelectedIndex==0,"Ctrl+J case insensitive or cancel");
 }
 }
 key(Keys.F3);Check(lb.SelectedIndex==1,"F3 list");
 key(Keys.Shift|Keys.F3);Check(lb.SelectedIndex==0,"Shift+F3 list");
 key(Keys.Shift|Keys.F3);Check(lb.SelectedIndex==1,"wrap list");
}
static int errors;
[DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr mode,int flags,uint access,IntPtr sa);
[DllImport("user32.dll",SetLastError=true)] static extern bool SetThreadDesktop(IntPtr desk);
static Control FindPicker(Control root) {
 if(root is ListBox || root is TreeView || root is ComboBox)return root;
 foreach(Control c in root.Controls){var x=FindPicker(c);if(x!=null)return x;}return null;
}
static void DialogKey(Keys key,params int[] steps){
 int step=0, focusWait=0;
 var sw=Stopwatch.StartNew();
 using(var t=new Timer()){
 t.Interval=20;
 t.Tick+=delegate{
 Form dlg=null;
 foreach(Form f in Application.OpenForms)if(f.Modal && f.Visible)dlg=f;
 if(dlg==null)return;
 if(!dlg.ContainsFocus && ++focusWait<50)return;
 focusWait=0;
 t.Stop();
 try{
 var picker=FindPicker(dlg);
 Console.WriteLine("DIALOG "+dlg.Text+" "+(picker==null?"?":picker.GetType().Name)+" "+sw.ElapsedMilliseconds+"ms");
 if(picker==null||step>=steps.Length)throw new Exception("unexpected dialog");
 var tree=picker as TreeView;
 var list=picker as ListControl;
 int pick=steps[step++];
 Check(picker.ContainsFocus,"dialog initial focus");
 Check(!String.IsNullOrEmpty(picker.AccessibleName),"accessible picker label");
 if(key==(Keys.Control|Keys.F6)&&pick==1)ListFind((ListBox)picker);
 if(tree!=null){
 Console.WriteLine("tree "+tree.GetNodeCount(true)+" selected "+tree.SelectedNode.Text);
 if(pick>=0)tree.SelectedNode=tree.Nodes[pick];
 }else{
 Console.WriteLine("list "+list.Text);
 if(pick>=0){((ListBox)list).ClearSelected();list.SelectedIndex=pick;}
 Console.WriteLine("chosen "+list.SelectedIndex+" "+list.Text+" count "+((ListBox)list).Items.Count+" focus "+picker.ContainsFocus);
 }
 if(pick<0)dlg.CancelButton.PerformClick();
 else if(tree!=null)typeof(Control).GetMethod("OnKeyDown",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(tree,new object[]{new KeyEventArgs(Keys.Enter)});
 else dlg.AcceptButton.PerformClick();
 }catch(Exception ex){Console.WriteLine(ex);errors++;dlg.DialogResult=DialogResult.Cancel;}
 if(step<steps.Length)t.Start();
 };
 t.Start();Key(key);t.Stop();Console.WriteLine("index "+frame.Child.RTB.Index);Check(step==steps.Length,"dialogs "+key);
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

string doc="# A\n\n## Sub\n\ntekst\n\n# B\n\n[one](https://one.pl)\n\n[two](https://two.pl)\n\n- abc\n- def\n\ntekst\n\n- ghi\n";
r.Text=doc;r.Select(0,0);
int second=doc.IndexOf("# B");
Key(Keys.Control|Keys.Shift|Keys.PageDown);Check(r.Index==second,"same level forward");
Key(Keys.Control|Keys.Shift|Keys.PageUp);Check(r.Index==0,"same level reverse");
DialogKey(Keys.F6,1);Check(r.Index==second,"F6 select B");
r.Select(0,0);DialogKey(Keys.F6,-1);Check(r.Index==0 && child.DocumentNavigationLastOffset==second,"F6 cancel remembers B");
DialogKey(Keys.Control|Keys.F6,1);Check(r.Index==doc.IndexOf("two"),"links second");
int back=r.Index;DialogKey(Keys.Control|Keys.F6,-1);Check(r.Index==back,"links cancel");
Key(Keys.Alt|Keys.PageUp);Check(r.Index==doc.IndexOf("one"),"previous link");
Key(Keys.Alt|Keys.PageDown);Check(r.Index==back,"next link");
r.Select(0,0);Key(Keys.Control|Keys.B);r.Select(second,0);Key(Keys.Control|Keys.B);
Key(Keys.Shift|Keys.PageUp);Check(r.Index==0,"prior bookmark");
Key(Keys.Shift|Keys.PageDown);Check(r.Index==second,"next bookmark");
DialogKey(Keys.Alt|Keys.B,0);Check(r.Index==0,"choose bookmark");
DialogKey(Keys.Alt|Keys.B,-1);Check(r.Index==0,"cancel bookmark");
App.WriteValue("NamedBookmarks",MdiFrame.NamedBookmarkKey(path,2),"Sub");
App.WriteValue("NamedBookmarks",MdiFrame.NamedBookmarkKey(path,6),"B");
DialogKey(Keys.Alt|Keys.Shift|Keys.B,1);Check(r.Index==second,"named bookmark");
DialogKey(Keys.Alt|Keys.Shift|Keys.B,-1);Check(r.Index==second,"named cancel");
r.Select(0,0);
foreach(var mode in new[]{Keys.Escape,Keys.Shift|Keys.Escape}){
r.Select(0,0);Key(mode);
var v=child.MarkdownReviewView;handle=v.Handle;
Key(Keys.Control|Keys.Shift|Keys.PageDown);Check(v.SelectionStart==v.Text.IndexOf("B"),"preview same level");
Key(Keys.Control|Keys.Shift|Keys.PageUp);Check(v.SelectionStart==0,"preview same level reverse");
Key(Keys.H);Check(v.SelectionStart==v.Text.IndexOf("Sub"),"H");
Key(Keys.Shift|Keys.H);Check(v.SelectionStart==0,"shift H");
Key(Keys.Shift|Keys.PageDown);Check(v.SelectionStart==v.Text.IndexOf("B"),"preview bookmark");
DialogKey(Keys.F6,0);Check(v.SelectionStart==0,"preview tree");
DialogKey(Keys.F7,1,2);Check(v.SelectionStart==v.Text.IndexOf("B"),"F7 headings");
DialogKey(Keys.F7,2,1);Check(v.SelectionStart==v.Text.IndexOf("two"),"F7 links");
DialogKey(Keys.F7,-1);Check(v.SelectionStart==v.Text.IndexOf("two"),"F7 cancel");
Key(Keys.L);Check(v.SelectionStart==v.Text.IndexOf("abc"),"L");
Key(Keys.I);Check(v.SelectionStart==v.Text.IndexOf("def"),"I");
Key(Keys.Shift|Keys.I);Check(v.SelectionStart==v.Text.IndexOf("abc"),"shift I");
Key(Keys.Shift|Keys.K);Check(v.SelectionStart==v.Text.IndexOf("two"),"shift K");
Key(Keys.Escape);if(mode!=Keys.Escape)Check(r.Index==0,"restore detached");
}
r.Text="- [A](#a)\n- [B](#b)\n\n# A\n\n# B\n";r.Select(10,0);
Key(Keys.Shift|Keys.F6);Check(r.Index==r.Text.IndexOf("# B"),"contents to B");
Key(Keys.Shift|Keys.F6);Check(r.Index==10,"back to contents");
r.Select(0,0);Key(Keys.Escape);Key(Keys.Shift|Keys.F6);
Check(r.Index==r.Text.IndexOf("# A"),"preview contents");Key(Keys.Escape);
r.Text="Start\n\n- aaa\n- bbb\n\ntext\n\n- ccc\n\n**bold** and *italics*\n\nX[^1] Y[^2]\n\n[^1]: first\n[^2]: second\n\n<!-- note1 -->\n<!-- note2 -->\n\n| Kolumna | B |\n| --- | --- |\n| C | D |\n";
r.Select(0,0);
Key(Keys.Alt|Keys.OemMinus);Check(r.Index==r.Text.IndexOf("- aaa"),"next list");
Key(Keys.Alt|Keys.OemMinus);Check(r.Index==r.Text.IndexOf("- ccc"),"next list group");
Key(Keys.Alt|Keys.Shift|Keys.OemMinus);Check(r.Index==r.Text.IndexOf("- aaa"),"previous list");
Key(Keys.Control|Keys.OemQuestion);Check(r.Index==r.Text.IndexOf("bold"),"bold");
Key(Keys.Control|Keys.OemQuestion);Check(r.Index==r.Text.IndexOf("italics"),"italic");
Key(Keys.Control|Keys.Shift|Keys.OemQuestion);Check(r.Index==r.Text.IndexOf("bold"),"previous emphasis");
Key(Keys.Control|Keys.Alt|Keys.PageDown);Check(r.Index==r.Text.IndexOf("[^1]"),"footnote 1");
Key(Keys.Control|Keys.Alt|Keys.PageDown);Check(r.Index==r.Text.IndexOf("[^2]"),"footnote 2");
Key(Keys.Control|Keys.Alt|Keys.PageUp);Check(r.Index==r.Text.IndexOf("[^1]"),"previous footnote");
DialogKey(Keys.Alt|Keys.K,1);Check(r.Index==r.Text.IndexOf("[^2]"),"footnote list");
Key(Keys.Alt|Keys.Shift|Keys.PageDown);Check(r.Index==r.Text.IndexOf("<!-- note1"),"next comment");
Key(Keys.Alt|Keys.Shift|Keys.PageDown);Check(r.Index==r.Text.IndexOf("<!-- note2"),"next comment 2");
Key(Keys.Alt|Keys.Shift|Keys.PageUp);Check(r.Index==r.Text.IndexOf("<!-- note1"),"previous comment");
r.Select(0,0);Key(Keys.Escape);Key(Keys.T);
Check(r.Index==r.Text.IndexOf("| Kolumna"),"table T");Key(Keys.Escape);
r.Text="abc xxx abc yyy abc";r.Select(0,3);
Key(Keys.Alt|Keys.F3);Check(r.Index==11,"find selected");
Key(Keys.F3);Check(r.Index==19,"find again");
Key(Keys.Shift|Keys.F3);Check(r.Index==16,"find reverse");
Key(Keys.Shift|Keys.F3);Check(r.Index==8,"find reverse again");
r.Text="nowy [cel](https://a.pl)";r.Select(0,0);Key(Keys.Alt|Keys.PageDown);Check(r.Index==6,"invalidate link index");
}
return errors;
} catch(Exception e){Console.WriteLine(e);return 1;}
}
}