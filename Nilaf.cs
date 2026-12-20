using System.Drawing.Drawing2D;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Text;
using System.Text.RegularExpressions;
using Windows.Media.Ocr;
using Windows.Data.Pdf;
using Windows.Storage;
using Windows.Storage.Streams;
using Windows.Graphics.Imaging;
class Nilaf:Form {
 TextBox input=new TextBox(), output=new TextBox();
 ListBox list=new ListBox();
 Label state=new Label();
 Button go,scan,open,browse,stop,scope;
 string root="";
 volatile bool cancel; bool busy;
 static string[] roots={Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads")};
 static string types=" .docx .xlsx .pptx .pdf .txt .jpg .jpeg .png .csv .doc .xls .ppt .rtf .bmp .tif .tiff ";
 static bool Allowed(string p){return types.Contains(" "+Path.GetExtension(p).ToLowerInvariant()+" ") && Path.GetExtension(p)!="";}
 static bool IsScan(string s){return Regex.IsMatch(s,@"(?i)\b(scan|read|extract|prices?|amounts?|numbers?|totals?)\b");}
 static string Query(string s){
 var m=Regex.Match(s,"\"([^\"]+)\""); if(m.Success)return m.Groups[1].Value;
 return Regex.Replace(s,@"(?i)\b(please|can|you|my|me|open|find|show|search|the|for|a|in|from|folder|files?|scan|read|extract|all|prices?|amounts?|numbers?|totals?|and|take|get|of|this|pdf(?!\w))\b(?<!\.pdf)"," ").Trim();
 }
 static List<string> Find(string s,string custom,Func<bool> stopped,out bool partial){
 partial=false;
 var found=new List<string>(); var q=Query(s);
 bool pdf=IsScan(s)||Regex.IsMatch(s,@"(?i)\bpdf\b"), folders=Regex.IsMatch(s,@"(?i)\bfolder\b")&&!pdf;
 if(q=="")return found;
 if(custom==""&&!pdf)foreach(var r in roots)if(Directory.Exists(r)&&string.Equals(Path.GetFileName(r),q,StringComparison.OrdinalIgnoreCase))return new List<string>{r};
 var words=Regex.Split(q.ToLowerInvariant(),@"\s+");
 var queue=new Queue<string>(custom==""?roots:new[]{custom});
 var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 int count=0;
 while(queue.Count>0){
 string d=queue.Dequeue(); if(!seen.Add(d)||!Directory.Exists(d))continue;
 if(!pdf&&!found.Contains(d)&&string.Equals(Path.GetFileName(d),q,StringComparison.OrdinalIgnoreCase))found.Add(d);
 try{
 foreach(var p in Directory.EnumerateFileSystemEntries(d)){
 if(stopped()||++count>80000||found.Count>=200){partial=true;return found;}
 try{
 var a=File.GetAttributes(p);if((a&(System.IO.FileAttributes.Hidden|System.IO.FileAttributes.System))!=0)continue;
 bool dir=(a&System.IO.FileAttributes.Directory)!=0;
 if(dir&&(a&System.IO.FileAttributes.ReparsePoint)==0)queue.Enqueue(p);
 if(dir?pdf:(folders||!Allowed(p)||(pdf&&Path.GetExtension(p).ToLowerInvariant()!=".pdf")))continue;
 string n=Path.GetFileName(p).ToLowerInvariant();if(words.All(w=>n.Contains(w))&&!found.Contains(p))found.Add(p);
 }catch{partial=true;}
 }
 }catch{partial=true;}
 }
 return found;
 }
 static async Task<T> WaitFor<T>(Windows.Foundation.IAsyncOperation<T> op){while(op.Status==Windows.Foundation.AsyncStatus.Started)await Task.Delay(30);return op.GetResults();}
 static async Task WaitFor(Windows.Foundation.IAsyncAction op){while(op.Status==Windows.Foundation.AsyncStatus.Started)await Task.Delay(30);op.GetResults();}
 static async Task<string> ReadPdf(string path,Action<string> progress,Func<bool> stopped){
 var engine=OcrEngine.TryCreateFromUserProfileLanguages();if(engine==null)throw new Exception("Install Windows OCR for your language.");
 using(var pdfStream=new InMemoryRandomAccessStream()){
 using(var writer=new DataWriter(pdfStream)){
 var data=await Task.Run(()=>File.ReadAllBytes(path));writer.WriteBytes(data);await WaitFor(writer.StoreAsync());writer.DetachStream();}
 pdfStream.Seek(0);
 var doc=await WaitFor(PdfDocument.LoadFromStreamAsync(pdfStream));
 var all=new StringBuilder(); var nums=new StringBuilder();
 for(uint i=0;i<doc.PageCount;i++){
 if(stopped())return "Stopped. Results discarded.";
 progress("Reading page "+(i+1)+" of "+doc.PageCount);
 using(var page=doc.GetPage(i))using(var mem=new InMemoryRandomAccessStream()){
 double scale=Math.Min(2.6,Math.Min(3000,OcrEngine.MaxImageDimension)/Math.Max(page.Size.Width,page.Size.Height));
 await WaitFor(page.RenderToStreamAsync(mem,new PdfPageRenderOptions{DestinationWidth=(uint)(page.Size.Width*scale),DestinationHeight=(uint)(page.Size.Height*scale)}));
 mem.Seek(0);var dec=await WaitFor(BitmapDecoder.CreateAsync(mem));
 using(var bmp=await WaitFor(dec.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Premultiplied))){
 var result=await WaitFor(engine.RecognizeAsync(bmp));all.AppendLine("PAGE "+(i+1));
 var words=result.Lines.SelectMany(l=>l.Words).OrderBy(w=>w.BoundingRect.Y+w.BoundingRect.Height/2).ToList();
 while(words.Count>0){
 var a=words[0].BoundingRect;
 var row=words.Where(w=>Math.Abs(w.BoundingRect.Y+w.BoundingRect.Height/2-a.Y-a.Height/2)<Math.Max(2,a.Height*.55)).OrderBy(w=>w.BoundingRect.X).ToList();
 string line="";double right=0;
 foreach(var w in row){
 words.Remove(w);var box=w.BoundingRect;double gap=box.X-right;
 if(line.Length>0&&!(gap<box.Height*(Regex.IsMatch(line,@"(?i)\b(ref(erence)?|invoice|order|PO)\b")?.48:.22)&&Regex.IsMatch(line,@"\d$")&&Regex.IsMatch(w.Text,@"^\d")))line+=gap>box.Height*1.6?"      ":" ";
 line+=w.Text;right=box.X+box.Width;
 }
 all.AppendLine(line);if(Regex.IsMatch(line,@"\d"))nums.AppendLine("p. "+(i+1)+"    "+line);
 }
 all.AppendLine();
 }
 }
 }
 return "LINES WITH NUMBERS   /   Check against the PDF before use\r\n\r\n"+(nums.Length==0?"No digits recognized.\r\n":nums.ToString())+"\r\nFULL TEXT   /   "+engine.RecognizerLanguage.LanguageTag+"\r\n\r\n"+all;
 }
 }
 T Place<T>(T c,int x,int y,int w,int h,string t) where T:Control{c.SetBounds(x,y,w,h);c.Text=t;Controls.Add(c);return c;}

 static Color C(int hex){return Color.FromArgb(255,Color.FromArgb(hex));}
 static Color dark=C(0x10141d),card=C(0x1c2632),pale=C(0xbdc8d6),white=C(0xf8f6ff);
 static Font F(float size,bool bold=false){return new Font(bold?"Segoe UI Semibold":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel);}
 static GraphicsPath Round(Rectangle r,int radius){
 var p=new GraphicsPath();int d=radius*2;
 p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
 static void Box(Graphics g,Rectangle r,int radius,Color fill,Color edge){
 using(var p=Round(r,radius))using(var br=new SolidBrush(fill))using(var pen=new Pen(edge)){g.FillPath(br,p);g.DrawPath(pen,p);}}
 class Pill:Button{
 public bool hot,accent,pressed;
 public Pill(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;DoubleBuffered=true;Font=F(14,true);BackColor=dark;ForeColor=white;}
 protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hot=false;pressed=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnMouseDown(MouseEventArgs e){pressed=true;Invalidate();base.OnMouseDown(e);}
 protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
 int offset=pressed?3:0;int height=Height-7;
 var shadow=new Rectangle(2,5,Width-5,Height-7);
 using(var path=Round(shadow,13))using(var br=new SolidBrush(accent?C(0x064a40):C(0x181024)))g.FillPath(br,path);
 var face=new Rectangle(2,1+offset,Width-5,height);
 Color top=!Enabled?C(0x292b35):accent?C(hot?0x25c6a1:0x149b7b):C(hot?0x70549a:0x503d74);
 Color bottom=!Enabled?C(0x1a1d26):accent?C(hot?0x0b8168:0x096b59):C(hot?0x38264f:0x2a2040);
 using(var path=Round(face,13)){
 using(var br=new LinearGradientBrush(face,top,bottom,90f))g.FillPath(br,path);
 using(var pen=new Pen(!Enabled?C(0x343743):accent?C(0x3dbfa4):C(0x826ba9),1.1f))g.DrawPath(pen,path);
 }
 using(var pen=new Pen(Color.FromArgb(70,Color.White),1f))g.DrawLine(pen,face.Left+15,face.Top+2,face.Right-15,face.Top+2);
 if(Focused&&Enabled){using(var path=Round(new Rectangle(5,4+offset,Width-11,height-6),10))using(var pen=new Pen(Color.FromArgb(105,white)))g.DrawPath(pen,path);}
 TextRenderer.DrawText(g,Text,Font,new Rectangle(6,offset,Width-12,height),Enabled?white:C(0x747887),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
 }
 }
 Button Btn(string t,int x,int y,int w,Action f,bool accent=false){
 var b=Place(new Pill{accent=accent},x,y,w,44,t);b.Click+=(o,e)=>f();return b;}
 Label Say(string s,int x,int y,int w,int h,int size,bool bold=false){
 var l=Place(new Label{BackColor=Color.Transparent,ForeColor=pale,Font=F(size,bold),TextAlign=ContentAlignment.MiddleCenter,AutoEllipsis=true},x,y,w,h,s);return l;}
 Button voice,home,copy,preview,quick,quick2,quick3;
 Label title,sub,hint,placeholder;
 bool results,waiting,speaking,agentActivity; NotifyIcon tray;
 double phase;
 Timer pulse=new Timer{Interval=55},timeout=new Timer{Interval=14000};
 SpeechRecognitionEngine ear; SpeechSynthesizer mouth;
 Grammar wake,commands,free,wakeCommand;
 string greeting="Tell me. How can I help you?";
 static string[] wakeWords={"Hi Nilav","Hi Nilaf","Hi Nee Lav","Hey Nee Lav","Hi Knee Love","Hey Nilaf"};
 static string[] common={"Open Downloads","Open Documents","Open Desktop","Open Calculator","Open Notepad","Open Paint","Open File Explorer","Open File Manager","Close File Explorer","Close File Manager","Close the File Manager","Close Windows Explorer","Open Settings","Open Edge","Open Word","Open Excel","Open PowerPoint","Open Outlook","Open Task Manager","Scan PDF","Find toner","Cancel","Nilav stop","Nilaf stop"};
 void View(bool show){
 agentActivity=false;hint.Visible=true;home.Top=308;home.Left=35;output.SetBounds(51,370,776,154);results=show;
 foreach(Control b in new Control[]{list,output,open,scan,copy,home})b.Visible=show;
 foreach(Control b in new Control[]{title,sub,preview,quick,quick2,quick3})b.Visible=!show;
 int y=show?83:316;input.SetBounds(54,y+13,574,60);if(placeholder!=null)placeholder.SetBounds(54,y+13,574,30);go.Top=y+21;stop.Top=y+21;state.Top=y+88;hint.Top=556;
 Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
 using(var pen=new Pen(C(0x302544)))g.DrawLine(pen,30,67,848,67);
 if(!results){
 var save=g.Save();g.TranslateTransform(440,157);
 using(var path=new GraphicsPath()){path.AddEllipse(-210,-86,420,172);using(var glow=new PathGradientBrush(path)){glow.CenterColor=C(0x5e2dae);glow.SurroundColors=new[]{dark};g.FillPath(glow,path);}}
 using(var orb=new GraphicsPath()){
 orb.AddEllipse(-58,-58,116,116);
 using(var br=new PathGradientBrush(orb)){br.CenterPoint=new PointF(-20,-24);br.CenterColor=C(0x9a5ff0);br.SurroundColors=new[]{C(0x24214a)};g.FillPath(br,orb);}
 using(var pen=new Pen(Color.FromArgb(165,C(0x9e84d6)),1.2f))g.DrawPath(pen,orb);
 }
 using(var halo=new GraphicsPath()){halo.AddEllipse(-48,-51,76,43);using(var br=new PathGradientBrush(halo)){br.CenterColor=Color.FromArgb(60,Color.White);br.SurroundColors=new[]{Color.FromArgb(0,Color.White)};g.FillPath(br,halo);}}
 for(int k=0;k<24;k++){
 var pts=new PointF[141];
 for(int j=0;j<pts.Length;j++){
 double a=j*Math.PI/70, u=k/23.0;
 double r=49+9*Math.Sin(3*a+phase+u*3)+6*Math.Sin(2*a-phase*.7+u*4)+6*u;
 pts[j]=new PointF((float)(r*Math.Cos(a)*1.14),(float)(r*Math.Sin(a)));}
 using(var pen=new Pen(Color.FromArgb(125,75+5*k,185+2*k,170+3*k),1.15f))g.DrawLines(pen,pts);}
 for(int i=-4;i<=4;i++){
 float h=(float)(3+(waiting||speaking?16:9)*(1-Math.Abs(i)/5.0)*(1+Math.Sin(i*1.7+phase*3))*.65);
 using(var pen=new Pen(white,3){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawLine(pen,i*5,-h,i*5,h);}
 g.Restore(save);
 }else{
 if(agentActivity){Box(g,new Rectangle(35,211,808,326),14,card,C(0x3d5960));}else{Box(g,new Rectangle(35,211,808,88),14,card,C(0x433658));Box(g,new Rectangle(35,357,808,180),14,card,C(0x433658));}}
 Box(g,new Rectangle(35,results?83:316,808,85),18,card,C(0x796699));
 }
 void Status(string msg){state.Text=msg;state.ForeColor=msg.StartsWith("Stopped")||msg.StartsWith("AI task failed")?C(0xf3a9b1):msg.StartsWith("Task finished")?C(0x7ce7c0):pale;}
 void WakeUp(bool listen){
 if(busy||speaking)return;
 if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
 Show();Activate();View(false);title.Text=greeting;input.Clear();input.Focus();
 Status(listen?"Wait for the greeting to finish, then speak.":"Voice preview • Type a command below.");
 speaking=true;
 try{
 if(mouth==null){mouth=new SpeechSynthesizer();
 foreach(var v in mouth.GetInstalledVoices())if(v.Enabled&&v.VoiceInfo.Name.Contains("Zira")){mouth.SelectVoice(v.VoiceInfo.Name);break;}
 mouth.SetOutputToDefaultAudioDevice();mouth.SpeakCompleted+=(sender,e)=>{if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)(()=>{speaking=false;if(e.Error!=null)Status("Speech playback unavailable.");if(arm&&ear!=null)Listen();}));};}
 arm=listen;mouth.SpeakAsync(greeting);
 }catch{speaking=false;Status("Windows voice unavailable. Check speech and speaker settings.");if(listen)Listen();}
 }
 bool arm;
 void Listen(){if(ear==null)return;waiting=true;wake.Enabled=false;if(wakeCommand!=null)wakeCommand.Enabled=false;commands.Enabled=true;if(free!=null)free.Enabled=true;voice.Text="Listening...";Status("Listening for one command • Say “Open Downloads”");timeout.Stop();timeout.Start();}
 void Idle(){timeout.Stop();waiting=false;arm=false;if(ear!=null){commands.Enabled=false;if(free!=null)free.Enabled=false;wake.Enabled=true;if(wakeCommand!=null)wakeCommand.Enabled=true;voice.Text="Mic on  •  Hi Nilav";}}
 void Off(){
 timeout.Stop();arm=waiting=false;var old=ear;ear=null;free=null;wakeCommand=null;
 if(old!=null)try{old.RecognizeAsyncCancel();old.Dispose();}catch{}
 voice.Text="Enable voice";sub.Text="Enable voice to wake me with “Hi Nilav”, or type a command.";
 Status("Microphone off.");}
 void ToggleVoice(){
 if(ear!=null){Off();return;}
 try{
 var info=SpeechRecognitionEngine.InstalledRecognizers().FirstOrDefault(r=>r.Culture.TwoLetterISOLanguageName=="en");
 if(info==null)throw new Exception("Install English speech recognition in Windows language settings.");
 ear=new SpeechRecognitionEngine(info);
 var w=new GrammarBuilder{Culture=info.Culture};w.Append(new Choices(wakeWords.Concat(new[]{"Nilav stop","Nilaf stop"}).ToArray()));wake=new Grammar(w);ear.LoadGrammar(wake);
 var c=new GrammarBuilder{Culture=info.Culture};c.Append(new Choices(common));commands=new Grammar(c);ear.LoadGrammar(commands);
 var wc=new GrammarBuilder{Culture=info.Culture};wc.Append(new Choices(wakeWords));wc.Append(new Choices(common.Where(x=>!x.Equals("Cancel",StringComparison.OrdinalIgnoreCase)&&!x.EndsWith("stop",StringComparison.OrdinalIgnoreCase)).ToArray()));wakeCommand=new Grammar(wc);ear.LoadGrammar(wakeCommand);
 try{free=new DictationGrammar();ear.LoadGrammar(free);}catch{free=null;}
 ear.SpeechRecognized+=(sender,e)=>{if(sender!=ear||speaking||IsDisposed)return;
 var result=e.Result;
 BeginInvoke((Action)(()=>{
 if(sender!=ear)return;
 if(result.Text.ToLowerInvariant().Contains("nilav stop")||result.Text.ToLowerInvariant().Contains("nilaf stop")){StopAgent();return;} if(busy||speaking)return;
 if(!waiting&&result.Grammar==wakeCommand&&result.Confidence>=.55){var prefix=wakeWords.OrderByDescending(x=>x.Length).FirstOrDefault(x=>result.Text.StartsWith(x+" ",StringComparison.OrdinalIgnoreCase));if(prefix!=null){Idle();Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;Activate();input.Text=result.Text.Substring(prefix.Length).Trim();Run();}return;}
 if(!waiting&&result.Grammar==wake&&result.Confidence>=.62){WakeUp(true);return;}
 if(!waiting||result.Grammar==wake)return;
 if(result.Confidence<.53){Status("Please repeat your command.");return;}
 Idle();input.Text=result.Text.Trim().TrimEnd('.',',','?');
 if(input.Text.Equals("cancel",StringComparison.OrdinalIgnoreCase)){Status("Cancelled.");return;}
 Run();
 }));};
 ear.RecognizeCompleted+=(sender,e)=>{if(sender==ear&&IsHandleCreated&&!IsDisposed)BeginInvoke((Action)(()=>{if(sender==ear){Off();Status("Voice stopped. Check microphone access and try again.");}}));};
 ear.SetInputToDefaultAudioDevice();Idle();ear.RecognizeAsync(RecognizeMode.Multiple);
 sub.Text="Say “Hi Nilav” even when this window is minimized.";
 Status("Listening locally for “Hi Nilav” • Click Mic on to turn off.");
 }catch(Exception ex){Off();Status("Voice unavailable • "+ex.Message);sub.Text="Check Windows microphone permissions and English speech recognition.";}
 }
 static string AppPath(string command){
 string s=Regex.Replace(command.Trim().ToLowerInvariant(),@"^(?:(?:please|can you|could you|would you|open|launch|start|run|the|my|microsoft|windows)\s+)+","").TrimEnd('.','?',' ');
 string sys=Environment.SystemDirectory;
 switch(s){
 case "calculator":case "calc":return Path.Combine(sys,"calc.exe");
 case "notepad":return Path.Combine(sys,"notepad.exe");
 case "task manager":return Path.Combine(sys,"Taskmgr.exe");
 case "file explorer":case "explorer":return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
 case "settings":return "ms-settings:";
 case "paint":return "ms-paint:";
 case "word":s="WINWORD";break;
 case "powerpoint":s="POWERPNT";break;
 case "edge":s="msedge";break;
 case "outlook":case "excel":case "chrome":break;
 default:return null;}
 string key=@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\"+s+".exe";
 foreach(var hive in new[]{Microsoft.Win32.Registry.LocalMachine,Microsoft.Win32.Registry.CurrentUser})
 using(var k=hive.OpenSubKey(key)){if(k!=null){var path=Convert.ToString(k.GetValue("")).Trim('"');if(File.Exists(path))return path;}}
 throw new Exception("That desktop app was not found in Windows App Paths.");}
 void Lock(bool on){busy=on;foreach(Control c in new Control[]{go,input,list,browse,scope,open,scan,ai,quick,quick2,quick3,preview})c.Enabled=!on;stop.Enabled=on;if(on)cancel=false;}
 string Selected(){return list.SelectedItem as string;}
 void Launch(){try{var p=Selected();if(p==null){state.Text="Select a match first.";return;}
 if(Directory.Exists(p)||File.Exists(p)&&Allowed(p))System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(p){UseShellExecute=true});else throw new Exception("File unavailable.");state.Text="Sent to Windows to open.";}catch(Exception e){state.Text=e.Message;}}
 async void Scan(){
 if(busy)return;string p=Selected();if(p==null||!p.EndsWith(".pdf",StringComparison.OrdinalIgnoreCase)){state.Text="Choose a PDF first.";return;}
 View(true);Lock(true);output.Clear();try{var result=await ReadPdf(p,s=>state.Text=s,()=>cancel);output.Text=cancel?"Stopped.":result;state.Text=cancel?"Stopped.":"Scan complete. Verify digits and decimal points against the original.";}catch(Exception e){state.Text="Could not scan PDF.";output.Text=e.Message;}finally{Lock(false);}
 }
 void Pick(){using(var dlg=new OpenFileDialog{Filter="PDF documents|*.pdf"})if(dlg.ShowDialog()==DialogResult.OK){list.Items.Clear();list.Items.Add(dlg.FileName);list.SelectedIndex=0;Scan();}}
 void Run(){
 if(busy)return;string request=input.Text.Trim();if(request=="")return;
 if(waiting)Idle();
 if(wakeWords.Contains(request,StringComparer.OrdinalIgnoreCase)){WakeUp(ear!=null);return;}
 if(Regex.IsMatch(request,@"(?i)^scan (?:a |this |the |selected )?pdf$")){if(Selected()!=null)Scan();else Pick();return;}
 // File tools and app workflows share one engine.
 Agent();
 }
 void AgentView(){
 View(true);agentActivity=true;
 list.Items.Clear();list.Visible=false;open.Visible=false;scan.Visible=false;copy.Visible=false;
 home.Top=548;home.Left=35;home.Visible=true;hint.Visible=false;
 output.SetBounds(51,224,776,298);output.Visible=true;Invalidate();
 }
 System.Diagnostics.Process worker;
 void StopAgent(){cancel=true;try{if(worker!=null&&!worker.HasExited)worker.Kill();}catch{} }
 async void Agent(){
 if(busy||string.IsNullOrWhiteSpace(input.Text))return;
 string goal=input.Text; if(waiting)Idle();AgentView();output.Clear();Lock(true);
 try{var dir=AppDomain.CurrentDomain.BaseDirectory;var arg=Convert.ToBase64String(Encoding.UTF8.GetBytes(goal));
 var py=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","Local","Programs","Python","Python312","python.exe");if(!File.Exists(py))py="python.exe";
 var psi=new System.Diagnostics.ProcessStartInfo(py, "\""+Path.Combine(dir,"agent.py")+"\" "+arg){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=dir};
 psi.EnvironmentVariables["NILAF_SEARCH_SCOPE"]=root;psi.EnvironmentVariables["PYTHONIOENCODING"]="utf-8";psi.StandardOutputEncoding=Encoding.UTF8;psi.StandardErrorEncoding=Encoding.UTF8;worker=new System.Diagnostics.Process{StartInfo=psi};worker.OutputDataReceived+=(o,e)=>{if(e.Data!=null&&!IsDisposed)BeginInvoke((Action)(()=>{Status(e.Data);output.AppendText(e.Data+Environment.NewLine);output.SelectionStart=output.TextLength;output.ScrollToCaret();}));};worker.ErrorDataReceived+=(o,e)=>{if(e.Data!=null&&!IsDisposed)BeginInvoke((Action)(()=>{Status(e.Data);output.AppendText(e.Data+Environment.NewLine);output.SelectionStart=output.TextLength;output.ScrollToCaret();}));};
 Status("Running locally • Stop or Ctrl+Alt+F12 cancels.");await Task.Delay(100);if(cancel)return;worker.Start();worker.BeginOutputReadLine();worker.BeginErrorReadLine();await Task.Run(()=>worker.WaitForExit());
 if(cancel)Status("Stopped.");else if(worker.ExitCode!=0)Status("AI task failed. See activity log.");else Status("Task finished • Review the activity log.");
 }catch(Exception ex){Status(ex.Message);}finally{if(worker!=null)worker.Dispose();worker=null;if(!IsDisposed)Lock(false);}
 }
 Button ai; System.Net.WebClient active;
 async void Suggest(){
 if(busy)return;var q=input.Text.Trim();if(q==""){Status("Type a request first, such as “I need to do some maths”.");input.Focus();return;}
 if(waiting)Idle();Lock(true);Status("Asking local Qwen for one command…");
 try{
 var json=new System.Web.Script.Serialization.JavaScriptSerializer();
 var data=json.Serialize(new {model="qwen2.5:3b",stream=false,options=new {temperature=0,num_predict=50},prompt="Translate the request into ONE command. Output only a command from this list: "+string.Join(", ",common)+", Find <filename words>, Scan <filename words> for numbers. Never invent filenames. Otherwise output UNSUPPORTED. Request: "+q});
 using(var client=new LocalClient()){
 active=client;client.Proxy=null;client.Encoding=Encoding.UTF8;client.Headers["Content-Type"]="application/json";
 var result=await client.UploadStringTaskAsync("http://127.0.0.1:11434/api/generate",data);
 string cmd=Convert.ToString(json.Deserialize<Dictionary<string,object>>(result)["response"]).Trim().Trim('"');
 if(cancel){Status("Stopped.");return;}
 if(!common.Take(common.Length-1).Contains(cmd,StringComparer.OrdinalIgnoreCase)&&!Regex.IsMatch(cmd,@"(?i)^(find|scan) [\p{L}\p{N} ._()\-]{1,100}$")){Status("No supported action found. Try opening an app or finding a file.");return;}
 input.Text=cmd;Status("Qwen suggestion • Review the command, then press Run to approve.");}
 }catch{Status(cancel?"Stopped.":"Local AI unavailable. Start Ollama with qwen2.5:3b, or use Run directly.");}finally{active=null;Lock(false);}
 }
 class LocalClient:System.Net.WebClient{protected override System.Net.WebRequest GetWebRequest(Uri u){var r=(System.Net.HttpWebRequest)base.GetWebRequest(u);r.AllowAutoRedirect=false;return r;}}
 string StartupLink(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Nilaf Desktop.lnk");}
 void ToggleStartup(){
 try{
 string path=StartupLink();
 if(File.Exists(path)){File.Delete(path);Status("Startup disabled.");ai.Text="Startup off";return;}
 Type t=Type.GetTypeFromProgID("WScript.Shell");dynamic shell=Activator.CreateInstance(t);
 dynamic link=shell.CreateShortcut(path);link.TargetPath=Application.ExecutablePath;link.Arguments="--background";link.WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory;link.Save();
 ai.Text="Startup on";Status("Nilaf will start when you sign in.");
 }catch(Exception ex){Status("Startup: "+ex.Message);}
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 protected override void WndProc(ref Message m){
 if(m.Msg==0x312&&m.WParam.ToInt32()==602){StopAgent();Status("Emergency stop requested.");return;}
 base.WndProc(ref m);
 }
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int value,int size);
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);try{int v=1;DwmSetWindowAttribute(Handle,20,ref v,4);v=0x200d10;DwmSetWindowAttribute(Handle,35,ref v,4);}catch{}}
 Nilaf(){
 Text="Nilaf  •  Desktop assistant v0.7.2";BackColor=dark;ForeColor=white;Font=F(15);DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;ClientSize=new Size(880,612);StartPosition=FormStartPosition.CenterScreen;
 Say("✦",25,9,44,46,31).ForeColor=C(0xc198ff);Say("Nilaf",71,10,68,46,25,true).ForeColor=white;
 Say("DESKTOP ASSISTANT",146,18,142,34,11,true);
 Say("●  Local",393,14,104,40,14).ForeColor=C(0x9ce9db);ai=Btn("Startup",508,14,155,ToggleStartup);ai.Text=File.Exists(StartupLink())?"Startup on":"Startup off";
 voice=Btn("Enable voice",673,14,170,ToggleVoice,true);
 title=Say(greeting,20,228,840,51,32,true);title.ForeColor=white;
 sub=Say("Enable voice to wake me with “Hi Nilav”, or type a command.",25,273,830,28,16);
 input.Multiline=true;input.WordWrap=true;input.ScrollBars=ScrollBars.None;input.AcceptsReturn=true;input.MaxLength=6000;
 Place(input,54,329,574,60,"");input.Font=F(16);input.BackColor=card;input.ForeColor=white;input.BorderStyle=BorderStyle.None;
 input.KeyDown+=(o,e)=>{if(e.Control&&e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Run();}};
 placeholder=Place(new Label{Font=F(16),ForeColor=C(0x8895a8),BackColor=card,TextAlign=ContentAlignment.TopLeft},54,329,574,30,"Ask Nilaf to do something...");
 placeholder.Click+=(o,e)=>{placeholder.Visible=false;input.Focus();};
 input.TextChanged+=(o,e)=>placeholder.Visible=input.TextLength==0&&!input.Focused;
 input.Enter+=(o,e)=>placeholder.Visible=false;input.Leave+=(o,e)=>placeholder.Visible=input.TextLength==0;
 go=Btn("Run   →",731,337,100,Run,true);go.BackColor=card;AcceptButton=go;
 stop=Btn("Stop",650,337,75,()=>{StopAgent();cancel=true;if(active!=null)active.CancelAsync();Status("Stopping after the current step...");});stop.BackColor=card;stop.Enabled=false;
 Place(state,30,404,820,29,"Try “Open Downloads”, “Open Calculator” or “Find toner”.");state.TextAlign=ContentAlignment.MiddleCenter;state.ForeColor=pale;state.AutoEllipsis=true;
 preview=Btn("Preview greeting",81,450,173,()=>{if(!speaking){if(waiting)Idle();WakeUp(false);};});
 quick=Btn("Open Downloads",263,450,173,()=>{input.Text="Open Downloads";Run();});
 quick2=Btn("Open Calculator",445,450,173,()=>{input.Text="Open Calculator";Run();});
 quick3=Btn("Open Settings",627,450,173,()=>{input.Text="Open Settings";Run();});
 hint=Say("Local processing  •  Ctrl+Enter to run",35,556,420,40,13);hint.TextAlign=ContentAlignment.MiddleLeft;
 scope=Btn("Search folder",468,556,174,()=>{if(root!=""){root="";scope.Text="Search folder";hint.Text="Local processing  •  Ctrl+Enter to run";return;}using(var d=new FolderBrowserDialog()){d.ShowNewFolderButton=false;if(d.ShowDialog()==DialogResult.OK){root=d.SelectedPath;scope.Text="Reset scope";hint.Text=root;}}});
 browse=Btn("Choose PDF",650,556,193,Pick,true);
 Place(list,51,224,776,64,"");list.BorderStyle=BorderStyle.None;list.IntegralHeight=false;list.HorizontalScrollbar=true;list.BackColor=card;list.ForeColor=white;list.DoubleClick+=(o,e)=>Launch();list.SelectedIndexChanged+=(o,e)=>output.Clear();
 home=Btn("‹   Home",35,308,115,()=>{if(!busy){View(false);Status("Ready.");}});
 open=Btn("Open",450,308,100,Launch);scan=Btn("Scan PDF",556,308,124,Scan);
 copy=Btn("Copy results",686,308,157,()=>{if(output.TextLength>0)try{Clipboard.SetText(output.Text);Status("Copied to the Windows clipboard.");}catch{Status("Clipboard busy. Try again.");}});
 output.Multiline=true;output.ReadOnly=true;output.ScrollBars=ScrollBars.Vertical;output.BackColor=card;output.ForeColor=white;output.BorderStyle=BorderStyle.None;output.MaxLength=0;
 Place(output,51,370,776,154,"");View(false);
 tray=new NotifyIcon{Icon=SystemIcons.Application,Text="Nilaf • Local desktop assistant",Visible=true};
 var menu=new ContextMenuStrip();menu.Items.Add("Show Nilaf",null,(o,e)=>{Show();WindowState=FormWindowState.Normal;Activate();});menu.Items.Add("Emergency stop",null,(o,e)=>{StopAgent();Status("Emergency stop requested.");});menu.Items.Add("Exit",null,(o,e)=>Close());tray.ContextMenuStrip=menu;
 tray.DoubleClick+=(o,e)=>{Show();WindowState=FormWindowState.Normal;Activate();};
 Shown+=(o,e)=>{RegisterHotKey(Handle,602,0x4003,0x7B);};
 pulse.Tick+=(o,e)=>{if(!results&&WindowState!=FormWindowState.Minimized){phase+=speaking||waiting?.14:.04;Invalidate(new Rectangle(225,70,430,150));}};pulse.Start();
 timeout.Tick+=(o,e)=>{Idle();Status("No command heard. Say “Hi Nilav” to try again.");};
 FormClosing+=(o,e)=>{UnregisterHotKey(Handle,602);if(tray!=null){tray.Visible=false;tray.Dispose();}StopAgent();cancel=true;pulse.Stop();Off();if(mouth!=null)try{mouth.SpeakAsyncCancelAll();mouth.Dispose();}catch{}};
 AllowDrop=true;DragEnter+=(o,e)=>{if(!busy&&e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
 DragDrop+=(o,e)=>{var paths=(string[])e.Data.GetData(DataFormats.FileDrop);if(!busy&&paths.Length==1&&paths[0].EndsWith(".pdf",StringComparison.OrdinalIgnoreCase)&&File.Exists(paths[0])){list.Items.Clear();list.Items.Add(paths[0]);list.SelectedIndex=0;Scan();}};
 }
 [STAThread] static void Main(string[] args){
 if(args.Length==3&&args[0]=="--ocr"){
 try{File.WriteAllText(args[2],ReadPdf(Path.GetFullPath(args[1]),x=>{},()=>false).GetAwaiter().GetResult(),Encoding.UTF8);}
 catch(Exception ex){File.WriteAllText(args[2],ex.Message,Encoding.UTF8);Environment.ExitCode=1;}return;}
 Application.EnableVisualStyles();
#if TEST
 if(args.Length==1&&args[0]=="--test"){try{bool part;string d=Path.GetFullPath("work");var f=Find("Scan \"Quotation 119.pdf\" for numbers",d,()=>false,out part);var r=ReadPdf(f.Single(),x=>{},()=>false).GetAwaiter().GetResult();using(var form=new Nilaf()){form.ShowInTaskbar=false;form.StartPosition=FormStartPosition.Manual;form.Location=new Point(-4000,-4000);form.Show();Application.DoEvents();using(var pic=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(pic,new Rectangle(0,0,form.Width,form.Height));pic.Save("work/home.png");}form.input.Text="Open Microsoft Edge, search Bing for FortiGate 70G, inspect the visible results and scroll down twice.";form.AgentView();form.output.Text="[1/3] Browse website\r\n[2/3] Inspect visible controls\r\n[3/3] Scroll down\r\nTask finished.";form.Status("Task finished");Application.DoEvents();using(var pic2=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(pic2,new Rectangle(0,0,form.Width,form.Height));pic2.Save("work/activity.png");}r+=AppPath("Open calculator")+" "+AppPath("Open Notepad");}File.WriteAllText("work/voice.log",Query("open my Downloads folder")+" "+Find("open invoices folder",d,()=>false,out part).Count+" "+Find("find quotation pdf",d,()=>false,out part).Count+"\r\n"+r);}catch(Exception e){File.WriteAllText("work/voice.log",e.ToString());}return;}
#endif
 bool boolDummy; using(var mutex=new System.Threading.Mutex(true,"NilafDesktopV3",out boolDummy)){if(!boolDummy)return;var form=new Nilaf();if(args.Contains("--background"))form.Shown+=(o,e)=>{form.WindowState=FormWindowState.Minimized;form.ToggleVoice();};Application.Run(form);}
 }
}

