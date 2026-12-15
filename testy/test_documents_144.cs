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
string txt="# Test\n\nAla i żółw 🐢\n\n[Link](https://example.org)\n";
File.WriteAllText(path,txt,new UTF8Encoding(true));
child.LoadTextOrRtfFile(path,true);
Check(r.Text==txt && r.TextLength==txt.Length,"load Unicode");
string damaged=Path.Combine(dir,"embedded-NUL.txt");
File.WriteAllText(damaged,"abc\0END",new UTF8Encoding(true));
Check(!child.LoadTextOrRtfFile(damaged,true) && child.File==path && r.Text==txt && File.ReadAllText(damaged)=="abc\0END","NUL rejected without replacing editor or file");
r.Modified=true;
using (FileStream held = File.Open(path,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
Check(!child.SaveTextOrRtfFile(path) && r.Modified,"locked document keeps modified flag");
Check(File.ReadAllText(path)==txt,"locked file unchanged");
r.Modified=false;
r.Select(3,2);
for(int i=0;i<=txt.Length;i++) for(int j=i;j<=txt.Length;j++)
if(r.GetRange(i,j)!=txt.Substring(i,j-i)) throw new Exception("range "+i+".."+j+" expected "+(int)txt[i]+" got "+(int)r.GetRange(i,j)[0]+" text "+(int)r.Text[i]);
Check(r.SelectionStart==3 && r.SelectionLength==2,"all UTF16 ranges incl. LF, surrogate, no selection change");
r.Select(10,0);
Key(Keys.Escape);Check(child.MarkdownReviewMode && r.ReadOnly && child.MarkdownReviewView.ReadOnly,"preview");
handle=child.MarkdownReviewView.Handle;
var focusTarget=typeof(MdiFrame).GetMethod("DocumentFocusTarget",BindingFlags.NonPublic|BindingFlags.Static);
Check(focusTarget.Invoke(null,new object[]{child})==child.MarkdownReviewView,"activation target preview");
frame.FocusChildEditControl();frame.FocusChildEditControl();Application.DoEvents();
Check(child.MarkdownReviewMode && r.ReadOnly,"background focus request preserves mode");
var map=child.MarkdownReviewSourceToView;
Key(Keys.Escape);Check(!child.MarkdownReviewMode && !r.ReadOnly,"edit");
Check(focusTarget.Invoke(null,new object[]{child})==r,"activation target edit");
Key(Keys.Escape);Check(Object.ReferenceEquals(map,child.MarkdownReviewSourceToView),"reuse maps");
Key(Keys.Escape);
r.Select(9,3);
Key(Keys.Shift|Keys.Escape);child.MarkdownReviewView.Select(1,0);Key(Keys.Escape);
Check(r.SelectionStart==9 && r.SelectionLength==3,"detached selection");
r.Text="## Nowy\n\nDruga linia";Key(Keys.Escape);
Check(!Object.ReferenceEquals(map,child.MarkdownReviewSourceToView),"rebuild after edit");
Key(Keys.Escape);
r.Text="a\tę\nA😀😄Z\nżółć\n\n🐢X\n👩‍💻\n";
string reference=r.Text;
for(int m=0;m<reference.Length;m++) for(int n=m;n<=reference.Length;n++)
if(r.GetRange(m,n)!=reference.Substring(m,n-m)) throw new Exception("mixed range "+m+".."+n);
Check(child.MarkdownReviewSourceToView==null,"mixed Unicode ranges and map release");
r.Text="abc abc";r.Select(0,0);
var find=typeof(MdiFrame).GetMethod("FindPattern",BindingFlags.NonPublic|BindingFlags.Instance);
foreach(bool reverse in new[]{false,true}){
r.Select(reverse?7:0,0);
for(int i=0;i<2;i++){
find.Invoke(frame,new object[]{child,"(?=b)",reverse?0:r.Index,reverse?r.Index:7,reverse,i>0});
var wait=Stopwatch.StartNew();
while(r.Index!=(reverse?5-4*i:1+4*i) && wait.ElapsedMilliseconds<2000) {Application.DoEvents();System.Threading.Thread.Sleep(1);}
Check(r.Index==(reverse?5-4*i:1+4*i),"empty match "+reverse+" "+i);
}}
bool timedOut=false;
try {Util.RegExpContainsCase(new string('a',32)+"!","^(a+)+$");}
catch(System.Text.RegularExpressions.RegexMatchTimeoutException){timedOut=true;}
Check(timedOut,"regex timeout");
var para=typeof(MdiFrame).GetMethod("ParagraphRange",BindingFlags.NonPublic|BindingFlags.Static);
string sample="Żółw 🐢\nwiersz\n \t\n   Drugi\n\n\n Trzeci\n\nCzwarty\n\n";
r.Text=sample;
var fwd=new System.Text.RegularExpressions.Regex(App.MatchParagraph);
var back=new System.Text.RegularExpressions.Regex(App.MatchParagraph,System.Text.RegularExpressions.RegexOptions.RightToLeft);
foreach(bool rev in new[]{false,true}) for(int pos=0;pos<=sample.Length;pos++){
r.Select(pos,0);
int caret=r.Index;
var match=rev?back.Match(sample.Substring(0,caret)):fwd.Match(sample.Substring(caret));
int left=rev?0:sample.Length,right=left;
if(match.Success){
if(rev){
right=match.Index;
var prev=back.Match(sample.Substring(0,right));
if(prev.Success)left=prev.Index+prev.Length;
}else{
left=caret+match.Index+match.Length;
var next=fwd.Match(sample.Substring(left));
if(next.Success)right=left+next.Index+next.Length;
}}
object[] vals={r,rev,0,0,false};para.Invoke(null,vals);
if((int)vals[2]!=left || (int)vals[3]!=right || (bool)vals[4]==match.Success)
throw new Exception("paragraph mismatch "+pos+" "+rev+" "+left+" "+right+" vs "+vals[2]+" "+vals[3]);
}
Check(true,"all paragraph positions match legacy regex in both directions");
r.Text="Start\n"+new string(' ',9000)+"\nDrugi\n\nTrzeci";r.Select(0,0);
Key(Keys.Control|Keys.Down);Check(r.Index==9007,"paragraph separator across chunks");
Key(Keys.Control|Keys.Up);Check(r.Index==0,"previous across chunks");
string seed=new string('x',65535)+"🐢żółw\n";
r.Text=seed;r.Modified=true;
Check(child.SaveTextOrRtfFile(path)&&File.ReadAllText(path)==seed && !r.Modified,"atomic LF save split surrogate");
r.Modified=true;
var windows=frame.ZbierzSesje(true);
string copy=windows[0].Odzysk;
Check(File.ReadAllText(copy)==seed && Sesja.Zapisz(windows),"session");
File.SetLastWriteTimeUtc(copy,DateTime.UtcNow.AddMinutes(-10));
DateTime saved=File.GetLastWriteTimeUtc(copy);
Check(Sesja.Zapisz(frame.ZbierzSesje(true)) && saved==File.GetLastWriteTimeUtc(copy),"skip unchanged copy");
r.AppendText("A");r.Modified=true;
Check(frame.ZbierzSesje(true)[0].Odzysk==copy && File.ReadAllText(copy)==seed+"A","refresh changed copy");
Check(r.FindLiteral("🐢żółw",0,-1,false)==65535 && r.FindLiteral("🐢żółw",0,r.TextLength,true)==65535,"literal boundary both directions");
var b=new StringBuilder();while(b.Length<8388608)b.Append(new string('a',79)+"\n");b.Append("END");
Time("load 8M",1,delegate { r.Text=b.ToString(); });
int k=0;
Time("cursor + status",50,delegate { r.Select(++k,0); });
Time("edit + status",30,delegate {r.SelectedText="z";});
Time("row",20,delegate {string line=r.RowText;});
Time("literal 8M",1,delegate { k=r.FindLiteral("END",0,-1,false);});
Check(k==r.TextLength-3,"end match");
var search=typeof(MdiFrame).GetMethod("FindDocument",BindingFlags.NonPublic|BindingFlags.Instance);
r.Select(0,0);
search.Invoke(frame,new object[]{child,"END",0,-1,false,false,false});
Check(r.Index==0,"large search yields");
r.Select(23,0);
for(int n=0;n<40;n++){Application.DoEvents();System.Threading.Thread.Sleep(2);}
Check(r.Index==23,"discard outdated search");
var elapsed=Stopwatch.StartNew();
search.Invoke(frame,new object[]{child,"END",0,-1,false,false,false});
int pulses=0;
while(r.Index!=r.TextLength && elapsed.ElapsedMilliseconds<10000){Application.DoEvents();System.Threading.Thread.Sleep(2);pulses++;}
Check(r.Index==r.TextLength && pulses>1,"responsive search pulses="+pulses);

Time("save 8M",1,delegate {Check(child.SaveTextOrRtfFile(path),"save");});
Check(File.ReadAllText(path)==r.Text,"8M round trip");
var paragraphs=new StringBuilder();
while(paragraphs.Length<8388608)paragraphs.Append("Pierwszy wiersz.\nDrugi wiersz.\n\n");
r.Text=paragraphs.ToString();r.Select(0,0);
Time("range 4K",5,delegate { r.GetRange(0,4096); });
Time("set index",5,delegate {r.Index=3;});
Time("WinForms ScrollToCaret",2,delegate {r.ScrollToCaret();});
r.Select(0,0);
Time("Ctrl+Down 8M",30,delegate {Message msg=new Message();frame.ProcessCmdKey_Helper(ref msg,Keys.Control|Keys.Down);});
Check(r.Index==30*"Pierwszy wiersz.\nDrugi wiersz.\n\n".Length,"30 paragraphs forward");
Time("Ctrl+Up 8M",30,delegate {Message msg=new Message();frame.ProcessCmdKey_Helper(ref msg,Keys.Control|Keys.Up);});
Check(r.Index==0,"30 paragraphs back");
Application.DoEvents();
string dos=Path.Combine(dir,"windows.txt");
File.WriteAllText(dos,"Żółw\r\nŁódź\r\n",new UTF8Encoding(false));
Check(child.LoadTextOrRtfFile(dos,true) && r.Text=="Żółw\nŁódź\n","UTF8 without BOM CRLF");
r.AppendText("A");
Check(child.SaveTextOrRtfFile(dos) && File.ReadAllText(dos)=="Żółw\r\nŁódź\r\nA","CRLF save");
r.Text="A\nB";child.IsRichTextDocument=true;
string rich=Path.Combine(dir,"Rich.rtf");
Check(child.SaveTextOrRtfFile(rich) && File.ReadAllText(rich).StartsWith(@"{\rtf"),"RTF first save");
r.AppendText("z");Check(child.SaveTextOrRtfFile(rich),"RTF overwrite");
child.LoadTextOrRtfFile(rich,false);Check(r.Text=="A\nBz","RTF round trip");
}
Check(!File.Exists(App.ErrorLog) || new FileInfo(App.ErrorLog).Length==0,"no unexpected diagnostics");
return 0;
} catch(Exception e){Console.WriteLine(e);return 1;}
}
}
