// Regression: isolated WinForms with either a private desktop or opt-in visible live NVDA.
using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;
using System.Drawing;

class HtmlOpenProbe {
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr devmode,uint flags,uint access,IntPtr security);
 static Assembly assembly; static Type app,frameType,childType,util; static Form frame;
 static void Set(string name,object value){FieldInfo f=app.GetField(name);if(f==null)throw new Exception("Missing App field "+name);f.SetValue(null,value);}
 static object Static(Type type,string name,params object[] args){return type.InvokeMember(name,BindingFlags.InvokeMethod|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic,null,null,args);}
 static object Call(object target,string name,params object[] args){return target.GetType().InvokeMember(name,BindingFlags.InvokeMethod|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,target,args);}
 static object Child(){return frameType.GetProperty("Child").GetValue(frame,null);}
 static RichTextBox Box(object child){return (RichTextBox)childType.GetField("RTB").GetValue(child);}
 static string Recent(string path){return (string)Static(app,"ReadValue","Recent",path,"");}
 static void Step(string s){Console.WriteLine(s);Console.Out.Flush();}
 // Process startup selects the private desktop before .NET creates STA windows.
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct STARTUPINFO { public int cb; public string reserved; public string desktop; public string title; public int x,y,xSize,ySize,xChars,yChars,fill,flags; public short show,cbReserved; public IntPtr reserved2,hIn,hOut,hErr; }
 [StructLayout(LayoutKind.Sequential)] struct PROCESSINFO { public IntPtr process,thread; public int pid,tid; }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool CreateProcess(string appName,System.Text.StringBuilder command,IntPtr pa,IntPtr ta,bool inherit,uint flags,IntPtr env,string cwd,ref STARTUPINFO startup,out PROCESSINFO process);
 [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h,uint ms);
 [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr h,out uint code);
 [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr h,uint code);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
 [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr h);
 static int LaunchPrivate(string[] args){
  string name="EdSharpProbe_"+Guid.NewGuid().ToString("N");
  IntPtr desk=CreateDesktop(name,IntPtr.Zero,IntPtr.Zero,0,0x1ff,IntPtr.Zero);
  if(desk==IntPtr.Zero)throw new Exception("CreateDesktop failed: "+Marshal.GetLastWin32Error());
  var command=new System.Text.StringBuilder("\""+Assembly.GetExecutingAssembly().Location+"\"");
  foreach(string arg in args)command.Append(" \""+arg+"\"");command.Append(" --private");
  STARTUPINFO si=new STARTUPINFO();si.cb=Marshal.SizeOf(si);si.desktop=name;PROCESSINFO pi;
  if(!CreateProcess(null,command,IntPtr.Zero,IntPtr.Zero,false,0x08000000,IntPtr.Zero,null,ref si,out pi))throw new Exception("Private process failed: "+Marshal.GetLastWin32Error());
  uint code; if(WaitForSingleObject(pi.process,30000)!=0){TerminateProcess(pi.process,124);WaitForSingleObject(pi.process,5000);}
  GetExitCodeProcess(pi.process,out code);CloseHandle(pi.thread);CloseHandle(pi.process);CloseDesktop(desk);
  Console.WriteLine("PRIVATE_CHILD_EXIT="+code);return (int)code;
 }
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,uint msg,IntPtr wp,IntPtr lp);
 [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
 [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint id);
 [DllImport("user32.dll", CharSet=CharSet.Unicode,SetLastError=true)] static extern bool GetUserObjectInformation(IntPtr handle,int index,System.Text.StringBuilder info,uint size,out uint needed);
 static bool PrivateDesktop(){var name=new System.Text.StringBuilder(256); uint needed; return GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,name,512,out needed) && name.ToString().StartsWith("EdSharpProbe_",StringComparison.Ordinal);}
 static IEnumerable<Control> Walk(Control root){foreach(Control c in root.Controls){yield return c; foreach(Control n in Walk(c))yield return n;}}
 [STAThread] static int Main(string[] args){try{
  if(args.Length==4 && args[3]!="live")return LaunchPrivate(args);
  bool live=args.Length==4 && args[3]=="live";
  if(!live && (args.Length!=5 || args[4]!="--private" || !PrivateDesktop())) throw new Exception("Private desktop required");
  // No SwitchDesktop, no user clipboard access, no user configuration writes.
  Step("PRIVATE_DESKTOP_PROCESS_OK_NO_CLIPBOARD_ACCESS");
  string exe=Path.GetFullPath(args[0]),dir=Path.GetFullPath(args[1]);Directory.CreateDirectory(dir);
  Environment.SetEnvironmentVariable("TEMP",dir);Environment.SetEnvironmentVariable("TMP",dir);Directory.SetCurrentDirectory(dir);
  string program=Path.GetDirectoryName(exe),ini=Path.Combine(dir,"probe.ini");File.Copy(Path.Combine(program,"EdSharp.ini"),ini,false);
  assembly=Assembly.LoadFrom(exe);app=assembly.GetType("EdSharp.App");frameType=assembly.GetType("EdSharp.MdiFrame");childType=assembly.GetType("EdSharp.MdiChild");util=assembly.GetType("EdSharp.Util");
  Set("ProgramDir",program);Set("DataDir",dir);Set("ProgramName","EdSharpNG");Set("NetDir",RuntimeEnvironment.GetRuntimeDirectory());
  Set("TempFile",Path.Combine(dir,"temp.txt"));Set("DefaultIniFile",ini);Set("IniFile",ini);Set("HotkeyIniFile",Path.Combine(program,"Hotkeys.ini"));Set("SpeechLog",Path.Combine(dir,"speech.log"));Set("ErrorLog",Path.Combine(dir,"error.log"));Set("IndentModeFile",Path.Combine(dir,"indent.flag"));
  Set("BomDictionary",Static(util,"GetBomDictionary"));Static(app,"SetConfigurationValues");Static(app,"WriteOption","OpenPrevious","N");Static(app,"WriteOption","RestoreSession","N");Static(app,"WriteOption","SaveImportedOriginalFormat","N");
  Static(app,"WriteOption","AutoInstallVerifiedUpdate","N");
  Set("ExtraSpeech",false);Type say=assembly.GetType("Homer.Say");if(say!=null)say.GetField("bExtraSpeechEnabled").SetValue(null,false);
  Static(assembly.GetType("EdSharp.Sesja"),"Przygotuj",dir);
  Static(assembly.GetType("JezykInterfejsu"),"Initialize",args[2],System.Globalization.CultureInfo.GetCultureInfo(args[2]=="pl" ? "pl-PL" : "en-US"));
  frame=(Form)Activator.CreateInstance(frameType);Set("Frame",frame);frame.Show();Application.DoEvents();

  if((string)app.GetField("DataDir").GetValue(null)!=dir || (string)app.GetField("IniFile").GetValue(null)!=ini || !Path.GetTempPath().StartsWith(dir+"\\",StringComparison.OrdinalIgnoreCase)) throw new Exception("Profile/temp not isolated");
  if(live){
   File.WriteAllText(Path.Combine(dir,"qa.html"),Sample);
   Write("ViewLevels","html:0 htm:0 xhtml:0");
   Activator.CreateInstance(childType,new object[]{frame,"NoName.md"});
   frame.Text="EdSharp HTML QA " + Process.GetCurrentProcess().Id;
   File.WriteAllText(Path.Combine(dir,"ready.txt"),Process.GetCurrentProcess().Id+" "+frame.Handle.ToInt64()+" "+frame.Text);
   Application.Run(frame);return 0;
  }
  string ask=args[2]=="pl" ? "Zapytaj: źródło HTML czy import do Markdown" : "Ask: HTML source or import to Markdown";
  string source=args[2]=="pl" ? "Otwórz źródło HTML ze znacznikami" : "Open HTML source with tags";
  Write("ViewLevels","html:0 htm:0 xhtml:0 rst:1 docx:0");
  if(args[3]=="settings-controls" || args[3]=="settings-rules"){
   SettingsAudit(args[2]=="pl", args[3]=="settings-rules", dir);
   File.WriteAllText(Path.Combine(dir,"passed.txt"),"Accessible settings audit passed");return 0;
  }
  if(args[3]=="settings-font" || args[3]=="settings-tokens"){
   ExtraSettings(args[2]=="pl", args[3]=="settings-font", dir);
   File.WriteAllText(Path.Combine(dir,"passed.txt"),"Extra settings audit passed");return 0;
  }
  if(args[3]=="api"){
   var s=typeof(string);var i=typeof(int).MakeByRefType();
   Check(assembly.GetType("EdSharp.COM").GetMethod("ConvertFile2String",new[]{s,i,s.MakeByRefType(),typeof(bool),s})!=null,"Missing legacy five-argument ConvertFile2String");
   File.WriteAllText(Path.Combine(dir,"passed.txt"),"Original converter signature preserved");return 0;
  }
  if(args[3]=="legacy"){
   Write("HtmlOpenMode","");
   Write("ViewLevels","html:1 htm:1 xhtml:0");
   foreach(string ext in new[]{"html","htm"}) Open(dir,ext,"legacy-md","md",true);
   Open(dir,"xhtml","","source",false);
   File.WriteAllText(Path.Combine(dir,"passed.txt"),"Legacy HTML import choices preserved");return 0;
  }
  if(args[3]=="missing"){
   Write("HtmlOpenMode","ask");Write("DialogSpeechDelayMs","400");
   var components=assembly.GetType("EdSharp.Skladniki");
   components.GetField("KatalogUzytkownikaDlaTestow",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,Path.Combine(dir,"Convert"));
   Check(!File.Exists(Path.Combine(program,"Convert","Pandoc","pandoc.exe")),"Missing-tool test requires a program directory without Pandoc");
   int prompts=0;
   using(var answer=new Timer{Interval=25}){
    answer.Tick+=delegate{
     var box=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f!=frame && f.Modal && f.Visible && (f.Text=="Missing Conversion Tool" || f.Text=="Brakuje narzędzia do konwersji"));
     if(box==null)return;
     answer.Stop(); prompts++;
     Press(box,Walk(box).OfType<Button>().Single(b=>(b.Tag as string)=="No"));
    };
    answer.Start();Open(dir,"html","md","cancel",true);
   }
   Check(prompts==1,"Expected one offer to download Pandoc");
   File.WriteAllText(Path.Combine(dir,"passed.txt"),"Download offered and refusal leaves HTML unopened");return 0;
  }
  if(args[3]=="restore"){
   Write("DialogSpeechDelayMs","400");
   bool confirmed=false;
   using(var confirm=new Timer{Interval=25}){
    confirm.Tick+=delegate{
     var box=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f!=frame && f.Modal && f.Visible && Walk(f).OfType<Button>().Any(b=>(b.Tag as string)=="Yes"));
     if(box==null)return;
     confirm.Stop();
     confirmed=true;
     Press(box,Walk(box).OfType<Button>().Single(b=>(b.Tag as string)=="Yes"));
    };
    confirm.Start();
    Modal(()=>Call(frame,"PokazUstawienia",new object[0]),modal=>{
     Button reset=Walk(modal).OfType<Button>().Single(b=>b.Text.Replace("&","")== (args[2]=="pl"?"Przywróć domyślne":"Restore defaults"));
     Press(modal,reset);
    },true);
   }
   Check(confirmed,"Missing confirmed default restore");
   Check(Read("HtmlOpenMode")=="ask" && Read("ViewLevels")=="html:0 htm:0 xhtml:0 rst:1 docx:0","Restore defaults must explicitly restore asking without erasing legacy options");
   File.WriteAllText(Path.Combine(dir,"passed.txt"),"Restore defaults passed");return 0;
  }
  Settings(source,ask,false);
  Check(Read("HtmlOpenMode")=="" && Read("ViewLevels")=="html:0 htm:0 xhtml:0 rst:1 docx:0","Cancel preserves options");
  Settings(source,ask,true);
  Check(Read("HtmlOpenMode")=="ask" && Read("ViewLevels")=="html:0 htm:0 xhtml:0 rst:1 docx:0","OK saves only new option");
  Write("HtmlOpenMode","");
  foreach(string ext in new[]{"html","htm","xhtml"}) Open(dir,ext,"","source",false);
  Write("ViewLevels","xhtml:0 docx:0 rst:1");
  Open(dir,"html","md","md",true);
  Open(dir,"htm","source","source",true);
  Open(dir,"xhtml","","source",false);
  Write("ViewLevels","xhtml:0 html:invalid");
  Open(dir,"html","cancel","cancel",true);
  Write("HtmlOpenMode","ask");
  foreach(string ext in new[]{"html","HTM","xhtml"}) Open(dir,ext,"md","md",true);
  Write("HtmlOpenMode","source");
  Open(dir,"html","","source",false);
  Open(dir,"md","","source",false);
  Write("HtmlOpenMode","ask");
  Write("ViewLevels","rst:1 docx:0");
  Check((bool)Call(frame,"OfferConversionOnOpen","x.rst") && !(bool)Call(frame,"OfferConversionOnOpen","x.docx"),"Other file types preserved");
  File.WriteAllText(Path.Combine(dir,"passed.txt"),"HTML open regression passed: " + args[2]);
  return 0;
 }catch(Exception e){Console.Error.WriteLine(e.ToString());if(args.Length>1 && Directory.Exists(args[1]))File.WriteAllText(Path.Combine(args[1],"probe-error.txt"),e.ToString());return 2;}}
 const string Sample="<!DOCTYPE html><html><body><h1>HTML QA heading</h1><p>HTML QA body</p></body></html>";
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
 static void Write(string key,string value){Check((bool)Static(app,"WriteOption",key,value),"Could not set "+key);}
 static string Read(string key){return (string)Static(app,"ReadOption",key,"");}
 static T Named<T>(Form form, string name) where T:Control {
  T control=Walk(form).OfType<T>().SingleOrDefault(c=>c.AccessibleName==name);
  Check(control!=null && control.TabStop,"Missing keyboard control: "+name);return control;
 }
 static void SettingsAudit(bool pl,bool rules,string dir){
  string rulesName=pl?"Reguły otwierania według rozszerzenia…":"Opening rules by extension…";
  string updateName=pl?"Sprawdzaj aktualizacje programu po uruchomieniu":"Check for program updates on startup";
  string dateName=pl?"Własny format daty…":"Custom date format…";
  Write("CheckUpdateOnStartup","No");Write("DialogSpeechDelayMs","750");Write("DateFormat","dddd");
  string original=Read("ViewLevels")+" custom:0 legacy-entry  " + string.Join(" ", Enumerable.Range(1,45).Select(i=>"sample"+i+":0"));
  if(rules)Write("ViewLevels",original);
  string ini=Path.Combine(dir,"probe.ini");byte[] before=File.ReadAllBytes(ini);
  foreach(bool save in new[]{false,true}){
   Modal(()=>Call(frame,"PokazUstawienia",new object[0]),settings=>{
    if(rules){
     var button=Named<Button>(settings,rulesName);
     Modal(()=>Press(settings,button),dialog=>{
      var list=Named<ListBox>(dialog,pl?"Reguły otwierania plików":"File opening rules");
      Check(list.Items.Cast<object>().Any(item=>item.ToString().Contains(".sample45")),"Rules truncated past legacy INI buffer");
      var add=Named<Button>(dialog,pl?"Dodaj regułę…":"Add rule…");
      Modal(()=>Press(dialog,add),edit=>{
       var ext=Named<TextBox>(edit,pl?"Rozszerzenie pliku":"File extension");
       var action=Named<ComboBox>(edit,pl?"Sposób otwierania":"Opening action");
       Check(action.DropDownStyle==ComboBoxStyle.DropDownList,"Rule action must have a fixed choice list");
       ext.Text=".qa138";action.SelectedIndex=1;Press(edit,edit.AcceptButton);
      },true,dialog);
      Check(list.Items.Cast<object>().Any(item=>item.ToString().Contains(".qa138")),"New rule not visible");
      Press(dialog,dialog.AcceptButton);
     },true,settings);
    }else{
     var update=Named<CheckBox>(settings,updateName);Check(!update.Checked,"Existing No must be read as off");update.Checked=true;
     var components=Named<CheckBox>(settings,pl?"Sprawdzaj aktualizacje składników po uruchomieniu":"Check for component updates on startup");
     Check(components.Checked,"Missing component check preference defaults to on");
     var dialogs=Named<CheckBox>(settings,pl?"Używaj dostępnych okien komunikatów EdSharpa":"Use EdSharp's accessible message dialogs");
     Check(dialogs.Checked,"Legacy nonzero speech delay must keep accessible dialogs on");
     Named<CheckBox>(settings,pl?"Odczytuj zmiany wcięcia":"Announce indentation changes");
     Named<CheckBox>(settings,pl?"Sprawdzaj pisownię przez Microsoft Word":"Use Microsoft Word for spell checking");
     Named<ComboBox>(settings,pl?"Język sprawdzania pisowni":"Spelling language");
     Named<NumericUpDown>(settings,pl?"Opóźnienie przesunięcia kursora (ms)":"Caret movement delay (ms)");
     Modal(()=>Press(settings,Named<Button>(settings,dateName)),edit=>{
      var input=Named<TextBox>(edit,pl?"Format daty":"Date format");
      Check(input.Text=="dddd","Custom format was not brought into the editor");
      input.Text="yyyy/MM/dd";Press(edit,edit.AcceptButton);
     },true,settings);
    }
    Press(settings,save?settings.AcceptButton:settings.CancelButton);
   },true);
   if(!save)Check(before.SequenceEqual(File.ReadAllBytes(ini)),"Cancelling Settings must not write the INI");
  }
  if(rules){
   Check(Read("ViewLevels").Contains("legacy-entry") && Read("ViewLevels").Contains("sample45:0"),"Existing rules lost on save");
   Check((int)Call(frame,"GetViewLevel","file.qa138")==1 && (int)Call(frame,"GetViewLevel","file.docx")==0,"Opening rules not consumed by real open policy");
  }else{
   Check(Read("CheckUpdateOnStartup")=="Y" && Read("DateFormat")=="yyyy/MM/dd","Check and format should persist on OK");
   Check(Read("DialogSpeechDelayMs")=="750","Unchanged legacy value should stay byte-for-byte");
  }
 }
 static void ExtraSettings(bool pl,bool font,string dir){
  string ini=Path.Combine(dir,"probe.ini");
  if(font){
   using(var legacy=new Font("Arial",15f)) Write("FontDefault",(string)Static(util,"Font2String",legacy)+",Color=Red");
   var original=(Form)Activator.CreateInstance(childType,new object[]{frame,"NoName.md"});
   Check(Box(original).Font.SizeInPoints==15 && Box(original).ForeColor.ToArgb()==Color.Red.ToArgb(),"Legacy font was not applied to the editor: " + Read("FontDefault") + " => " + Box(original).Font + " / " + Box(original).ForeColor);
   using(var selected=new Font("Arial",16.5f,FontStyle.Bold)) {
    string serialized=(string)Static(assembly.GetType("Ustawienia"),"ZapisCzcionki",selected,Color.FromArgb(0x10,0x24,0x83));
    var culture=System.Threading.Thread.CurrentThread.CurrentCulture;
    try {
     System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.GetCultureInfo("pl-PL");
     Write("FontDefault",serialized);
     var converted=(Form)Activator.CreateInstance(childType,new object[]{frame,"NoName2.md"});
     Check(Box(converted).Font.SizeInPoints==16.5f && Box(converted).Font.Bold && Box(converted).ForeColor.ToArgb()==Color.FromArgb(0x10,0x24,0x83).ToArgb(),"Invariant font and custom colour did not reach a new editor: " + serialized + " => " + Box(converted).Font + " / " + Box(converted).ForeColor);
    } finally { System.Threading.Thread.CurrentThread.CurrentCulture=culture; }
   }
  }
  else {
   Check((bool)Static(app,"WriteValue","Tokens","Legacy","old value"),"Legacy fixture");
   Check((bool)Static(app,"WriteValue","Tokens","Keep","kept"),"Keep fixture");
   Check((bool)Static(app,"WriteValue","Tokens","OldEscapes","left\\nright"),"Legacy escape fixture");
   Check((string)Call(frame,"ReplaceTokens","%OldEscapes%") == "left\nright","Legacy expansion changed");
  }
  string title=font?(pl?"Wygląd tekstu w edytorze…":"Text appearance in the editor…"):(pl?"Znaczniki tekstowe…":"Text tokens…");
  byte[] before=File.ReadAllBytes(ini);
  foreach(bool save in new[]{false,true}){
   Modal(()=>Call(frame,"PokazUstawienia",new object[0]),settings=>{
    Modal(()=>Press(settings,Named<Button>(settings,title)),dialog=>{
     if(font){
      var change=Named<Button>(dialog,pl?"Wybierz czcionkę i kolor…":"Choose font and colour…");
      var reset=Named<Button>(dialog,pl?"Użyj czcionki i koloru systemu":"Use system font and colour");
      Check(reset.Enabled && change.Enabled,"Legacy font present and editable");
      Press(dialog,reset);
     }else{
      var list=Named<ListBox>(dialog,pl?"Znaczniki tekstowe":"Text tokens");
      list.SelectedItem="%Legacy%";Check(list.SelectedIndex>=0,"Missing legacy token");
      Modal(()=>Press(dialog,Named<Button>(dialog,pl?"Zmień treść…":"Edit text…")),edit=>{
       var text=Named<TextBox>(edit,pl?"Tekst zastępczy":"Replacement text");
       Check(text.Multiline && text.Text=="old value","Existing value not loaded");
       Named<CheckBox>(edit,pl?"Zachowaj starszą składnię":"Keep legacy syntax").Checked=false;
       text.Text="  Zażółć 😀\r\nQ=\"value\" ";Press(edit,Named<Button>(edit,"OK"));
      },true,dialog);
      Modal(()=>Press(dialog,Named<Button>(dialog,pl?"Dodaj znacznik…":"Add token…")),edit=>{
       Named<TextBox>(edit,pl?"Nazwa znacznika":"Token name").Text="Sample";
       Named<TextBox>(edit,pl?"Tekst zastępczy":"Replacement text").Text="new";
       Press(edit,Named<Button>(edit,"OK"));
      },true,dialog);
      Check(list.Items.Contains("%Sample%"),"Missing added token");
      list.SelectedItem="%Keep%";Press(dialog,Named<Button>(dialog,pl?"Usuń znacznik":"Remove token"));
      Check(!list.Items.Contains("%Keep%"),"Token not removed from draft");
     }
     Press(dialog,dialog.AcceptButton);
    },true,settings);
    Press(settings,save?settings.AcceptButton:settings.CancelButton);
   },true);
   if(!save)Check(before.SequenceEqual(File.ReadAllBytes(ini)),"Cancelling Settings must not write the INI");
  }
  if(font){
   Check(Read("FontDefault")=="","System font reset did not persist");
   var reset=(Form)Activator.CreateInstance(childType,new object[]{frame,"NoName3.md"});
   using(var defaults=new RichTextBox()) Check(Box(reset).Font.Equals(defaults.Font) && Box(reset).ForeColor==defaults.ForeColor,"Reset did not reach a new editor");
  }
  else Check((string)Call(frame,"ReplaceTokens","%Legacy%|%Sample%|%Keep%") == "  Zażółć 😀\r\nQ=\"value\" |new|%Keep%","Saved tokens not consumed by real replacement");
 }
 static void Modal(Action action, Action<Form> respond, bool expected){
  Modal(action,respond,expected,frame);
 }
 static void Modal(Action action, Action<Form> respond, bool expected, Form owner){
  Exception error=null;int count=0;
  using(var timer=new Timer {Interval=25}){
   timer.Tick+=delegate{
    Form modal=Application.OpenForms.Cast<Form>().LastOrDefault(f=>f!=frame && f!=owner && f.Modal && f.Visible && (owner==frame || f.Owner==owner));
    if(modal==null)return;
    count++;timer.Stop();
    try{respond(modal);}catch(Exception ex){error=ex;modal.DialogResult=DialogResult.Cancel;}
   };
   timer.Start();action();timer.Stop();
  }
  if(error!=null)throw error;
  Check(count==(expected?1:0),"Unexpected number of dialogs: "+count);
 }
 static void Press(Form modal,IButtonControl target){
  Button button=target as Button;
  Check(button!=null && button.FindForm()==modal && button.IsHandleCreated,"Missing own dialog button");
  modal.Activate();SendMessage(button.Handle,0xF5,IntPtr.Zero,IntPtr.Zero);
 }
 static void Settings(string expected,string select,bool save){
  Modal(()=>Call(frame,"PokazUstawienia",new object[0]),modal=>{
   ComboBox combo=Walk(modal).OfType<ComboBox>().SingleOrDefault(c=>c.Items.Contains(expected));
   Check(combo!=null,"Missing HTML policy combo box in Settings");
   Check(combo.Text==expected && combo.DropDownStyle==ComboBoxStyle.DropDownList,"Wrong initial HTML policy or editable control");
   Check(combo.Items.Contains(select),"Missing ask choice");
   combo.SelectedItem=select;
   Press(modal,save?modal.AcceptButton:modal.CancelButton);
  },true);
 }
 static void Open(string dir,string ext,string select,string expected,bool expectDialog){
  string path=Path.Combine(dir,Guid.NewGuid().ToString("N")+"."+ext);
  File.WriteAllText(path,ext=="md" ? "# HTML QA heading\r\n" : Sample);
  if(Child()==null)Activator.CreateInstance(childType,new object[]{frame,"NoName.md"});
  Application.DoEvents();object previous=Child();string old=Box(previous).Text;
  Modal(()=>{
    if(frameType.GetMethod("OpenSelectedFile")!=null) Call(frame,"OpenSelectedFile",path);
    else Call(frame,"OpenOrActivateWindow",path,(bool)Call(frame,"OfferConversionOnOpen",path)?2:0);
  },modal=>{
    bool legacy=select=="legacy-md";
    Check(legacy ? modal.Text.Trim()=="Importuj "+ext+" do" || modal.Text.Trim()=="Import "+ext+" to" : modal.Text=="Otwórz plik HTML" || modal.Text=="Open HTML File","Wrong open dialog: "+modal.Text);
    if(select=="cancel"){Press(modal,modal.CancelButton);return;}
    ListBox box=Walk(modal).OfType<ListBox>().Single();
    string label=legacy ? "md" : select=="md" ? (modal.Text.StartsWith("Open")?"Import to Markdown":"Importuj do Markdown") : (modal.Text.StartsWith("Open")?"Open HTML source with tags":"Otwórz źródło HTML ze znacznikami");
    int idx=box.Items.IndexOf(label);Check(idx>=0,"Missing choice: "+label);
    Static(assembly.GetType("Homer.LbcDialog"),"selectOnly",box,idx);
    Check(box.SelectedIndices.Count==1 && box.SelectedIndex==idx,"Wrong selection");
    Press(modal,modal.AcceptButton);
  },expectDialog);
  var child=Child();string text=Box(child).Text;string file=(string)childType.GetProperty("File").GetValue(child,null);
  Check(expected=="cancel" ? child==previous && text==old && !file.Equals(path,StringComparison.OrdinalIgnoreCase) : expected=="md" ? text.Contains("HTML QA body") && text.Contains("HTML QA heading") && !text.Contains("<h1>") && file==Path.GetFileNameWithoutExtension(path)+".md" : file.Equals(path,StringComparison.OrdinalIgnoreCase) && (ext=="md" ? text.Contains("# HTML QA heading") : text.Contains("<h1>HTML QA heading</h1>")),"Wrong document for "+ext+" / "+expected+"; got "+text);
  Box(child).Modified=false;((Form)child).Close();Application.DoEvents();
 }
}
