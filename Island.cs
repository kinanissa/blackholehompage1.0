using System.Management;
using System.Collections.Generic;
using Windows.UI.Notifications.Management;
using Windows.UI.Notifications;
using System.Windows.Automation;
using Windows.Media.Control;
using Windows.Media;
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;



[ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class AudioDevices{}
[ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Devices{void Skip();void Default(int flow,int role,out Device d);}
[ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Device{void Activate(ref Guid id,int context,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object obj);}
[ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Endpoint{
 void Register(IntPtr callback);void Unregister(IntPtr callback);void ChannelCount(out uint n);void SetDb(float db,ref Guid id);void SetLevel(float v,ref Guid g);void GetDb(out float db);void Level(out float v);
 void H();void I();void J();void K();void Mute(bool m,ref Guid g);void Muted(out bool mute);
}
class Activity{
 Devices devices;Endpoint audio;int retry;
 public bool Adjust(int key){
 for(int attempt=0;attempt<2;attempt++){
 retry=25;
 if(Volume()==-2)continue;
 try{
 Guid g=Guid.Empty;bool muted;audio.Muted(out muted);
 if(key==173){audio.Mute(!muted,ref g);bool actual;audio.Muted(out actual);if(actual!=muted)return true;continue;}
 float level;audio.Level(out level);
 float target=Math.Max(0f,Math.Min(1f,level+(key==175 ? 0.02f : -0.02f)));
 audio.SetLevel(target,ref g);
 if(muted && key==175)audio.Mute(false,ref g);
 float after;audio.Level(out after);
 if(Math.Abs(after-target)<.011f || (key==175 ? after>level : after<level))return true;
 }catch{retry=25;}
 }
 return false;
 }
 public int Volume(){
 try{
 if(audio==null||retry++>=12){
 retry=0;if(devices==null)devices=(Devices)new AudioDevices();
 Device d;devices.Default(0,1,out d);object obj;Guid id=typeof(Endpoint).GUID;
 try{d.Activate(ref id,23,IntPtr.Zero,out obj);}finally{Marshal.ReleaseComObject(d);}
 var next=(Endpoint)obj;if(audio!=null)Marshal.ReleaseComObject(audio);audio=next;
 }
 float level;bool muted;audio.Level(out level);audio.Muted(out muted);
 return muted?-1:(int)Math.Round(level*100);
 }catch{audio=null;return -2;}
 }
  [DllImport("user32.dll",EntryPoint="IsIconic")]static extern bool ClockMinimized(IntPtr h);
 [DllImport("user32.dll",EntryPoint="GetForegroundWindow")]static extern IntPtr ClockFront();
 static IntPtr observedClock;
 public static bool ClockFocused(){return observedClock!=IntPtr.Zero&&ClockFront()==observedClock;}
 class TimerReading{
 public string prefix;public int seconds;public bool paused;
 public string Display(int elapsed){
 int n=paused?seconds:seconds-elapsed;
 if(n<=0)return "";
 return prefix+(n>=3600?(n/3600).ToString("00")+":":"")+(n/60%60).ToString("00")+":"+(n%60).ToString("00");
 }
 }
 static TimerReading[] savedTimers=new TimerReading[0];
 static long sampled;
 static TimerReading Reading(string label,string time,bool paused){
 int n=0;foreach(string part in time.Split(':'))n=checked(n*60+int.Parse(part));
 return new TimerReading{prefix=(label==""?"Timer":label)+(paused?" Ⅱ ":" "),seconds=n,paused=paused};
 }
 static string FromSnapshot(long now){
 var values=new List<string>();int elapsed=(int)Math.Max(0,(now-sampled)/TimeSpan.TicksPerSecond);
 foreach(var r in savedTimers){string text=r.Display(elapsed);if(text!="")values.Add(text);}
 return string.Join("   ·   ",values);
 }
 static string Snapshot(){return FromSnapshot(DateTime.UtcNow.Ticks);}
 public static string Clock(){
 try{
 if(observedClock!=IntPtr.Zero&&ClockMinimized(observedClock)&&savedTimers.Length>0)return Snapshot();if(!ClockWindow()){observedClock=IntPtr.Zero;savedTimers=new TimerReading[0];return "";}
 return ClockDetails();
 }catch{return Snapshot();}
 }[StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Entry{public uint size,usage,pid;public UIntPtr heap;public uint module,threads,parent;public int priority;public uint flags;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string exe;}
 [DllImport("kernel32.dll")]static extern IntPtr CreateToolhelp32Snapshot(uint flags,uint pid);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool Process32First(IntPtr snap,ref Entry e);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool Process32Next(IntPtr snap,ref Entry e);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
 static bool ClockWindow(){
 IntPtr snap=CreateToolhelp32Snapshot(2,0);if(snap==(IntPtr)(-1))return true;
 try{Entry e=new Entry();e.size=(uint)Marshal.SizeOf(typeof(Entry));
 for(bool more=Process32First(snap,ref e);more;more=Process32Next(snap,ref e)){
 if(e.exe=="Time.exe"||e.exe=="WindowsAlarms.exe"||e.exe=="Microsoft.WindowsAlarms.exe")return true;}
 return false;}finally{CloseHandle(snap);}
 }
 
 public static string FormatClock(string value){
 var colon=System.Text.RegularExpressions.Regex.Match(value,@"(?<!\d)(?:\d{1,3}:)?\d{1,2}:\d{2}(?!\d)");
 if(colon.Success)return colon.Value;
 var fields=System.Text.RegularExpressions.Regex.Matches(value.ToLowerInvariant(),@"(\d+)\s*(hours?|minutes?|seconds?|milliseconds?)\b");
 if(fields.Count==0)return "";
 int seconds=0;
 foreach(System.Text.RegularExpressions.Match m in fields){
 int n;if(!int.TryParse(m.Groups[1].Value,out n)||n>99999)return "";
 string unit=m.Groups[2].Value;
 if(unit.StartsWith("mill"))continue;
 seconds+=n*(unit.StartsWith("hour")?3600:unit.StartsWith("min")?60:1);
 }
 return (seconds>=3600?(seconds/3600).ToString("00")+":":"")+(seconds/60%60).ToString("00")+":"+(seconds%60).ToString("00");
 }
 static string ClockDetails(){
 AutomationElement root=null;
 foreach(string name in new[]{"Time","WindowsAlarms","Microsoft.WindowsAlarms"}){
 foreach(Process p in Process.GetProcessesByName(name))using(p){
 if(p.MainWindowHandle!=IntPtr.Zero){root=AutomationElement.FromHandle(p.MainWindowHandle);break;}
 }}
 if(root==null)root=AutomationElement.RootElement.FindFirst(TreeScope.Children,new AndCondition(new PropertyCondition(AutomationElement.NameProperty,"Clock"),new PropertyCondition(AutomationElement.ClassNameProperty,"ApplicationFrameWindow")));
 if(root==null)return Snapshot();observedClock=new IntPtr(root.Current.NativeWindowHandle);if(ClockMinimized(observedClock)&&savedTimers.Length>0)return Snapshot();var readings=new List<TimerReading>();bool complete=false;var result=new List<string>();
 var cache=new CacheRequest();
 cache.Add(AutomationElement.AutomationIdProperty);cache.Add(AutomationElement.NameProperty);cache.Add(AutomationElement.ClassNameProperty);
 bool timer=false,watch=false,focus=false,paused=false,started=false;
 string t="",v="",label="",parts="";
 using(cache.Activate()){
 var all=root.FindAll(TreeScope.Descendants,System.Windows.Automation.Condition.TrueCondition);
 foreach(AutomationElement el in all){
 var info=el.Cached;string id=(info.AutomationId??"").ToLowerInvariant(),name=(info.Name??"").Trim(),low=name.ToLowerInvariant();
 if(id=="timerviewgrid"){
 timer=true;t="";label="";paused=low.Contains("paused");started=low.Contains("running");continue;}
 if(id=="timervaluetext"){t=FormatClock(name);continue;}
 if(id=="timerplaypausebutton"){started=started||low.Contains("pause")&&!low.Contains("paused");paused=paused||low.Contains("paused");continue;}
 if(id=="timernametext"){label=name;if(label.Length>18)label=label.Substring(0,17)+"…";
 complete=true;if((paused||started)&&t!="")readings.Add(Reading(label,t,paused));continue;}
 if(timer)continue;
 if(id.Contains("stopwatch")||id.Contains("lapbutton")||low.Contains("stopwatch running"))watch=true;
 if(id.Contains("focus")||low.Contains("focus session"))focus=true;
 if(low.Contains("paused")||low=="resume"||low=="continue")paused=true;
 if(low=="pause"||low.StartsWith("pause ")||low.EndsWith(", pause")||low=="stop"||low.StartsWith("stop stopwatch"))started=true;
 if(info.ClassName=="TextBlock"||info.ClassName=="TimeTextBlock"||id.Contains("time")||id.Contains("duration")||id.Contains("stopwatch")){
 string parsed=FormatClock(name);
 if(parsed!=""&&(v==""||parsed.Length>v.Length))v=parsed;
 if(System.Text.RegularExpressions.Regex.IsMatch(name,@"^\d{2}$")&&parts.Length<6)parts+=name;
 }
 }
 }
 if(timer&&complete&&!ClockMinimized(observedClock)){savedTimers=readings.ToArray();sampled=DateTime.UtcNow.Ticks;}string pending=Snapshot();if(pending!="")result.Add(pending);if(!timer&&(started||paused)){
 if(v==""&&parts.Length==6)v=parts.Substring(0,2)+":"+parts.Substring(2,2)+":"+parts.Substring(4);
 result.Add((watch?"Stopwatch":focus?"Focus":"Clock")+(paused?" Ⅱ":"")+(v==""?"":" "+v));}
 return string.Join("   ·   ",result);
 }

 }
 class Horizon : Form {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();[DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
 [DllImport("user32.dll")] static extern void keybd_event(byte key,byte scan,int flags,UIntPtr extra);
 public static void Key(byte k){keybd_event(k,0,0,UIntPtr.Zero); keybd_event(k,0,2,UIntPtr.Zero);}
 [STAThread] static void Main(string[] args){
 if(args.Length==3&&args[0]=="--watch-tray"){Island.WatchTray(args[1],args[2]);return;}SetProcessDPIAware();Application.EnableVisualStyles();SetThreadDpiAwarenessContext(new IntPtr(-4));if(args.Length==1&&args[0]=="--dock-preview"){try{Island.DockPreview();}catch(Exception ex){File.WriteAllText("work/docktest.txt",ex.ToString());Environment.Exit(1);}return;}
 if(args.Length==1 && args[0]=="--test"){
 try{BrowserTabs.Test();Island.TestCatalog();}catch(Exception ex){File.WriteAllText("work/catalog.txt",ex.ToString());}var sys=new Activity();int level=sys.Volume();
 File.WriteAllText("work/monitor.txt","Audio endpoint readable: "+(level>=-1)+" Clock read completed: "+(Activity.Clock()!=null));return;}
 if(args.Length==1 && args[0]=="--render"){using(Island i=new Island(true))i.Preview();return;}
 if(System.Threading.Mutex.TryOpenExisting("BlackholeHompage1_0",out previous)){previous.Dispose();MessageBox.Show("Exit the running island first, then try again.");return;}
 bool first;using(var mutex=new System.Threading.Mutex(true,"BlackholeHompage1_0",out first)){
   if(!first)return;
   Application.Run(new Island(false));
  }
 }
 static System.Threading.Mutex previous;
}
partial class Island:Form,IMessageFilter {
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
 [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr handle,int cmd);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr handle);
 System.Threading.EventWaitHandle stopTray;
 Process trayGuard;
 static IntPtr Tray(){return FindWindow("Shell_TrayWnd",null);}
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
 static IEnumerable<IntPtr> Trays(){
 var first=Tray();if(first!=IntPtr.Zero)yield return first;
 var h=IntPtr.Zero;
 for(int i=0;i<64;i++){
 h=FindWindowEx(IntPtr.Zero,h,"Shell_SecondaryTrayWnd",null);
 if(h==IntPtr.Zero)break;
 yield return h;
 }}
 void ResumeTray(){
 try{
 var marker=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Packages","BlackholeHompage.IslandPreview_fzhaaz55e7cp2","LocalState","resume134.txt");
 if(!File.Exists(marker))return;
 var age=DateTime.UtcNow-File.GetLastWriteTimeUtc(marker);File.Delete(marker);
 if(age.TotalSeconds>=0&&age.TotalSeconds<90&&dock!=null&&dock.Visible)ToggleTray();
 }catch{}
 } public static void WatchTray(string parent,string token){
 int pid;Guid id;
 if(!int.TryParse(parent,out pid)||!Guid.TryParseExact(token,"N",out id))return;
 try{using(var host=Process.GetProcessById(pid))
 using(var stop=System.Threading.EventWaitHandle.OpenExisting("IslandTray"+token)){
 if(host.ProcessName!=Process.GetCurrentProcess().ProcessName||host.SessionId!=Process.GetCurrentProcess().SessionId)return;
 var hidden=new HashSet<IntPtr>();
 try{
 while(!host.HasExited&&!stop.WaitOne(0)){
 foreach(var h in Trays())if(IsWindowVisible(h)&&ShowWindowAsync(h,0))hidden.Add(h);
 if(stop.WaitOne(250))break;
 }
 }finally{foreach(var h in Trays())if(hidden.Contains(h))ShowWindowAsync(h,8);}
 }}catch{}
 }
 void RestoreTray(){
 if(stopTray==null)return;
 stopTray.Set();
 if(trayGuard!=null){try{trayGuard.WaitForExit(900);}catch{}trayGuard.Dispose();trayGuard=null;}
 stopTray.Dispose();stopTray=null;
 Invalidate();
 }
 void ToggleTray(){
 if(stopTray!=null){RestoreTray();return;}
 if(dock==null||!dock.Visible){MessageBox.Show("Turn on Blackhole Dock first.");return;}
 try{
 if(Tray()==IntPtr.Zero)throw new Exception();
 string token=Guid.NewGuid().ToString("N");
 stopTray=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.ManualReset,"IslandTray"+token);
 trayGuard=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--watch-tray "+Process.GetCurrentProcess().Id+" "+token){UseShellExecute=false,CreateNoWindow=true});
 if(trayGuard==null)throw new Exception();
 Invalidate();
 }catch{RestoreTray();MessageBox.Show("Could not start taskbar control. Windows taskbar settings were left unchanged.");}
 } bool settings,video,busy;
 int offset {get{return settings||video?0:6;}}
 GlobalSystemMediaTransportControlsSessionManager manager;
 GlobalSystemMediaTransportControlsSession session;
 async System.Threading.Tasks.Task<T> Finish<T>(Windows.Foundation.IAsyncOperation<T> op){
 for(int i=0;i<2400 && op.Status==Windows.Foundation.AsyncStatus.Started;i++)await System.Threading.Tasks.Task.Delay(25);
 if(op.Status==Windows.Foundation.AsyncStatus.Started){op.Cancel();throw new TimeoutException();}
 try{return op.GetResults();}finally{op.Close();}
 }
 async void CheckVideo(){
  if(busy)return;
  busy=true;
  bool active=false;
  try{
   if(manager==null)manager=await Finish(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
   session=manager.GetCurrentSession();
   if(session!=null){
    var info=session.GetPlaybackInfo();
    if(info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing){
     var type=info.PlaybackType;
     if(!type.HasValue)type=(await Finish(session.TryGetMediaPropertiesAsync())).PlaybackType;
     active=type==MediaPlaybackType.Video;
    }
   }
  }catch{manager=null;}
  busy=false;
  if(active!=video){video=active;hover=-1;Invalidate();}
 }
 async void ControlVideo(int index){
  try{var player=session;if(player==null)return;
   if(index==0)await Finish(player.TrySkipPreviousAsync());
   if(index==1)await Finish(player.TryPauseAsync());
   if(index==2)await Finish(player.TrySkipNextAsync());
   CheckVideo();
  }catch{CheckVideo();}
 }
 long volDue,clockDue,bannerDue,videoDue;
 Stopwatch uptime=Stopwatch.StartNew();

 int[] pref=new int[6];
 string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BlackholeHompage1.0","preferences.txt");
 Color[] accents={Color.FromArgb(122,231,205),Color.FromArgb(190,164,255),Color.FromArgb(255,176,119),Color.FromArgb(124,196,255)};
 string[][] options={new[]{"Mint","Lilac","Peach","Sky"},new[]{"Center","Left","Right"},new[]{"100%","90%","80%"},new[]{"24 hour","12 hour"},new[]{"Shown","Hidden"},new[]{"Always on top","Normal"}};
 string[] labels={"Accent","Position","Opacity","Clock","Battery","Window"};
 Timer tick=new Timer();
 
 
 bool expanded,reading,banner;
 bool checking,enabled,keys;
 [ComImport,Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")]class ActivationManager{}
 [ComImport,Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IActivation{
 [PreserveSig]int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)]string id,[MarshalAs(UnmanagedType.LPWStr)]string arguments,uint options,out uint pid);
 }
 class Choice {
 public string name,id,alias;public object item;
 public override string ToString(){return name;}
 }
 static bool Same(string a,string b){return !string.IsNullOrWhiteSpace(a)&&string.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
 static List<Choice> Catalog(){
 var list=new List<Choice>();
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
 dynamic folder=shell.NameSpace("shell:AppsFolder");
 dynamic items=folder.Items();
 for(int i=0;i<items.Count;i++){
 try{dynamic app=items.Item(i);
 string name=app.Name,id=app.Path,alias="";
 try{alias=Convert.ToString(app.ExtendedProperty("System.AppUserModel.ID"));}catch{}
 if(!string.IsNullOrWhiteSpace(name)&&!string.IsNullOrWhiteSpace(id)&&!id.ToLowerInvariant().Contains("blackholehompage"))list.Add(new Choice{name=name,id=id,alias=alias,item=app});
 }catch{}
 }
 list.Sort((a,b)=>string.Compare(a.name,b.name,StringComparison.CurrentCultureIgnoreCase));
 return list;
 }
 static Choice Match(List<Choice> list,string id,string name){
 for(int rank=0;rank<3;rank++){
 Choice found=null;
 foreach(var app in list){
 string family=app.id.Split('!')[0];
 bool match=rank==0?Same(id,app.id)||Same(id,app.alias):rank==1?app.id.Contains("!")&&(Same(id,family)||Same(id,family.Split('_')[0])):Same(name,app.name);
 if(!match)continue;
 if(found!=null&&!Same(found.id,app.id))return null;
 found=app;
 }
 if(found!=null)return found;
 }return null;
 }
 public static void TestCatalog(){
 if(TitleKey("A")==TitleKey("B")||TitleKey("A")!=TitleKey(" A ")||TitleKey("")!=""||WebSource("via www.example.org")!="https://www.example.org"||WebSource("example.org@evil.net")!="")throw new Exception("Routing test");
 if(Website("web.whatsapp.com").id!="web:https://web.whatsapp.com"||Website("file:///fake")!=null)throw new Exception("Web picker");var sample=new List<Choice>{new Choice{name="Notes",id="Demo_123!App"},new Choice{name="Notes",id="Other_123!App"}};
 if(Match(sample,"","Notes")!=null||Match(sample,"Demo","")!=sample[0]||Match(sample,"Other_123!App","")!=sample[1]||Match(sample,"","")!=null)throw new Exception("Match test");
 var apps=Catalog();var chat=Match(apps,"","ChatGPT");
 File.WriteAllText("work/catalog.txt","Apps: "+apps.Count+" ChatGPT resolved: "+(chat!=null)+" matched by ID: "+(chat!=null&&Match(apps,chat.id,"")==chat));
 }
 string appName="";
 static bool LaunchChoice(Choice c){
 try{dynamic app=c.item;app.InvokeVerb();return true;}catch{return false;}
 }
 static Choice Website(string text){
 string u=Origin(text);if(u=="")return null;
 return new Choice{id="web:"+u,name=u=="https://web.whatsapp.com"?"WhatsApp Web   ·   web.whatsapp.com":"Open website   ·   "+new Uri(u).Host};
 }
 static bool Visit(string value){
 if(value==null||!value.StartsWith("web:"))return false;
 string url=Origin(value.Substring(4));if(url=="")return false;
 try{BrowserTabs.Open(url);return true;}catch{return false;}
 }
 Choice PickApp(List<Choice> apps,string from,bool byTitle,out bool remember){
 remember=false;
 using(var dialog=new Form{Text=from=="Pin to dock"||from=="All apps"?from:from==""?"Choose an app":("Open with — "+from),ClientSize=new Size(436,430),StartPosition=FormStartPosition.CenterScreen,TopMost=true,FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,Font=Font}){
 var input=new TextBox{Left=16,Top=40,Width=404};
 var list=new ListBox{Left=16,Top=76,Width=404,Height=250};
 var save=new CheckBox{Left=16,Top=333,Width=405,Text=byTitle?"Remember for this notification title":"Remember for this sender",Enabled=from!=""};
 var open=new Button{Text="Open",Left=310,Top=375,Width=110,Height=38,DialogResult=DialogResult.OK,Enabled=false};
 var cancel=new Button{Text="Cancel",Left=185,Top=375,Width=110,Height=38,DialogResult=DialogResult.Cancel};
 dialog.Controls.AddRange(new Control[]{new Label{Left=16,Top=12,Width=400,Text="Search apps or enter a website domain"},input,list,save,open,cancel});
 if(from=="Pin to dock"||from=="All apps"){save.Visible=false;if(from=="Pin to dock")open.Text="Pin";}list.SelectedIndexChanged+=delegate{open.Enabled=list.SelectedItem!=null;};
 Action filter=delegate{list.BeginUpdate();list.Items.Clear();open.Enabled=false;var web=Website(input.Text);if(web!=null)list.Items.Add(web);else if("WhatsApp Web web.whatsapp.com".IndexOf(input.Text,StringComparison.OrdinalIgnoreCase)>=0)list.Items.Add(Website("web.whatsapp.com"));foreach(var a in apps)if(a.name.IndexOf(input.Text,StringComparison.CurrentCultureIgnoreCase)>=0)list.Items.Add(a);list.EndUpdate();};
 input.TextChanged+=delegate{filter();};filter();dialog.AcceptButton=open;dialog.CancelButton=cancel;
 if(dialog.ShowDialog(this)!=DialogResult.OK)return null;
 remember=save.Checked;return list.SelectedItem as Choice;
 }}
 static bool LaunchRegistered(string id){
 if(!Direct(id))return false;
 if(id.Contains("!")){
 try{var manager=(IActivation)new ActivationManager();uint pid;
 try{if(manager.ActivateApplication(id,null,0,out pid)>=0)return true;}
 finally{Marshal.ReleaseComObject(manager);}}catch{}
 }
 try{
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
 dynamic folder=shell.NameSpace("shell:AppsFolder");
 dynamic app=folder.ParseName(id);
 if(app!=null&&string.Equals((string)app.Path,id,StringComparison.OrdinalIgnoreCase)){app.InvokeVerb();return true;}
 }catch{}
 return false;
 }
 string sourceId="";
 uint noticeId,pressedId;
 bool pressedNotice;
 static bool Direct(string id){
 if(string.IsNullOrEmpty(id)||id.Length>128||!System.Text.RegularExpressions.Regex.IsMatch(id,@"\A[A-Za-z0-9][A-Za-z0-9._! -]*\z")||id.Contains(".."))return false;
 return !System.Text.RegularExpressions.Regex.IsMatch(id,@"(shellExperienceHost|windows\.systemtoast|blackholehompage)",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
 }
 string site="";
 static bool Browser(string id){return Direct(id)&&System.Text.RegularExpressions.Regex.IsMatch(id,@"(msedge|microsoftedge|chrome|chromium|firefox|brave|opera|vivaldi|browser|waterfox)",System.Text.RegularExpressions.RegexOptions.IgnoreCase);}
 static string Origin(string value){
 string v=Clean(value);
 if(!System.Text.RegularExpressions.Regex.IsMatch(v,@"\A(?:https://)?(?:[a-zA-Z0-9-]+\.)+[A-Za-z]{2,63}/?\z"))return "";
 Uri uri;
 if(!Uri.TryCreate(v.StartsWith("https://")?v:"https://"+v,UriKind.Absolute,out uri)||uri.HostNameType!=UriHostNameType.Dns||uri.IsLoopback)return "";
 return uri.GetLeftPart(UriPartial.Authority);
 }
 static string TitleKey(string value){
 if(string.IsNullOrWhiteSpace(value))return "";
 using(var hash=System.Security.Cryptography.SHA256.Create())return "title:"+Convert.ToBase64String(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(Clean(value))));
 }
 static string WebSource(string text){
 string v=Clean(text);
 if(v.StartsWith("via ",StringComparison.OrdinalIgnoreCase))v=v.Substring(4);
 return Origin(v);
 }
 const string ChatApp="OpenAI.Codex_2p2nqsd0c76g0!App";
 static bool ChatSource(string id,string name){
 return Same(id,ChatApp)||Same(id,"OpenAI.Codex")||Same(id,"OpenAI.Codex_2p2nqsd0c76g0")||Same(name,"ChatGPT")||Same(name,"OpenAI Codex");
 }
 static string KeyFor(string value){return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(value))+"|";}
 static string SavedApp(List<string> lines,string key,string id,string name,string title,string url){
 string line=lines.FindLast(x=>x.StartsWith(key,StringComparison.Ordinal));
 if(line!=null)return line.Substring(key.Length);
 if(url!=""||Browser(id)||Browser(name))return "";
 if(ChatSource(id,name))return ChatApp;
 if(title!=""&&(name==""||Same(name,"Windows")||Same(name,"Unknown"))){
 string normalized=System.Text.RegularExpressions.Regex.Replace(title,@"\p{Cf}","").Trim();
 normalized=System.Text.RegularExpressions.Regex.Replace(normalized,@"\s+"," ");
 string alt=KeyFor(TitleKey(normalized));
 if(lines.Exists(x=>x==alt+ChatApp))return ChatApp;
 }
 return "";
 }
 void OpenSender(){
 string id=sourceId??"",url=site,name=appName??"",title=privateMode?"":headline;
 if(title=="New notification")title="";
 bool choose=(ModifierKeys&Keys.Shift)!=0;
 ClearAlert();
 bool byTitle=id==""&&name==""&&url=="";
 string from=url!=""?url:byTitle?TitleKey(title):id==""?name:id;
 string label=url!=""?new Uri(url).Host:byTitle?title:name!=""?name:id;
 if(ChatSource(id,name)&&url=="")from=ChatApp;
 string key=KeyFor(from);
 string path=Path.Combine(Path.GetDirectoryName(file),"senders.txt");
 var lines=new List<string>();
 try{if(File.Exists(path))lines.AddRange(File.ReadAllLines(path));}catch{}
 string target=SavedApp(lines,key,id,name,title,url);
 if(!choose&&Same(target,ChatApp)&&LaunchRegistered(ChatApp))return;
 string saved=target==""?null:key+target;
 if(!choose&&saved!=null&&Visit(saved.Substring(key.Length)))return;
 if(!choose&&saved==null&&byTitle&&title!=""){
 try{var presets=File.ReadAllLines(Path.Combine(Path.GetDirectoryName(file),"websites.txt"));
 foreach(string line in presets)if(line==key+"web:https://web.whatsapp.com"&&Visit("web:https://web.whatsapp.com"))return;}catch{}
 }
 if(!choose&&saved==null&&url!=""){
 try{BrowserTabs.Open(url);return;}catch{}
 }
 try{
 var apps=Catalog();
 if(!choose){
 var best=saved==null?Match(apps,id,name):Match(apps,target,"");
 if(best!=null){
 if(LaunchChoice(best)||LaunchRegistered(best.id))return;
 MessageBox.Show("Windows could not start "+best.name+". Shift-click the next alert to change the saved app.");return;
 }
 if(saved==null&&LaunchRegistered(id))return;
 }
 bool remember;var picked=PickApp(apps,label,byTitle,out remember);if(picked==null)return;
 if(!(picked.item==null?Visit(picked.id):LaunchChoice(picked))){MessageBox.Show("Windows could not start that app.");return;}
 if(remember&&from!=""){
 lines.RemoveAll(line=>line.StartsWith(key,StringComparison.Ordinal));lines.Add(key+picked.id);
 Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllLines(path,lines);
 }
 }catch(Exception ex){MessageBox.Show("Windows app lookup failed. "+ex.Message);}
 }

 protected override void OnMouseDown(MouseEventArgs e){
 pressedNotice=banner;pressedId=noticeId;base.OnMouseDown(e);
 }
 string senderName="",headline="",body="";
 bool privateMode;
 void ClearAlert(){noticeEnd=DateTime.MinValue;banner=false;appName=sourceId=site="";senderName=headline=body="";Invalidate();}
 static string Clean(string s){return (s??"").Replace("\r"," ").Replace("\n"," ").Trim();}
 void ShowAlert(UserNotification item){
 ClearAlert();noticeId=item.Id;
 try{sourceId=Clean(item.AppInfo.AppUserModelId);}catch{}
 try{appName=Clean(item.AppInfo.DisplayInfo.DisplayName);}catch{}
 if(string.IsNullOrEmpty(sourceId)&&string.IsNullOrEmpty(appName)){
 try{var info=UserNotificationListener.Current.GetNotification(item.Id).AppInfo;sourceId=Clean(info.AppUserModelId);appName=Clean(info.DisplayInfo.DisplayName);}catch{}
 }
 if(!privateMode){
 senderName=appName;
 if(Browser(sourceId))site=Origin(appName);
 try{
 var binding=item.Notification.Visual.GetBinding("ToastGeneric");
 if(binding==null)foreach(var entry in item.Notification.Visual.Bindings){binding=entry;break;}
 if(binding!=null)foreach(var t in binding.GetTextElements()){
 string line=Clean(t.Text);if(line=="")continue;
 if(headline!=""&&WebSource(line)=="https://web.whatsapp.com"){site="https://web.whatsapp.com";continue;}
 bool attribution=false;
 try{attribution=t.Hints.ContainsKey("placement")&&Same(t.Hints["placement"],"attribution");}catch{}
 if(attribution||((Browser(sourceId)||Browser(appName))&&headline!=""&&body!="")){
 string domain=WebSource(line);if(domain!=""){site=domain;senderName=new Uri(site).Host;continue;}
 }
 if(headline=="")headline=line;else body=(body+" "+line).Trim();
 }
 }catch{}
 }
 if(site!="")senderName=new Uri(site).Host;
 if(senderName=="")senderName="Windows";
 if(headline=="")headline="New notification";
 noticeEnd=DateTime.UtcNow.AddSeconds(12);banner=true;Invalidate();
 }
 DateTime noticeEnd;
 DateTimeOffset since=DateTimeOffset.Now;
 async void ToggleAlerts(){
 if(enabled){enabled=false;banner=false;Save();Invalidate();return;}
 try{
 var result=await Finish(UserNotificationListener.Current.RequestAccessAsync());
 enabled=result==UserNotificationListenerAccessStatus.Allowed;
 since=DateTimeOffset.Now;Save();
 if(!enabled)MessageBox.Show("Allow notification access in Windows Settings > Privacy & security > Notifications.");
 Invalidate();
 }catch(Exception ex){MessageBox.Show("Launch the installed MSIX from Start to enable alerts. "+ex.Message);}
 }
 async void ReadBanner(){
 if(banner&&(!enabled||DateTime.UtcNow>=noticeEnd)){if(enabled&&ClientRectangle.Contains(PointToClient(Cursor.Position)))noticeEnd=DateTime.UtcNow.AddSeconds(2);else ClearAlert();}
 if(!enabled||checking)return;checking=true;
 try{
 var listener=UserNotificationListener.Current;
 var all=await Finish(listener.GetNotificationsAsync(NotificationKinds.Toast));
 UserNotification newest=null;
 foreach(var item in all)if(item.CreationTime>since&&(newest==null||item.CreationTime>newest.CreationTime))newest=item;
 if(enabled&&newest!=null){since=newest.CreationTime;ShowAlert(newest);}
 }catch{enabled=false;banner=false;Invalidate();}finally{checking=false;}
 }
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr hwnd,int id);
 void KeysOff(){if(!keys)return;keys=false;for(int k=173;k<=175;k++)UnregisterHotKey(IntPtr.Zero,k);Application.RemoveMessageFilter(this);}
 bool brightMode=true,brightBusy,brightKeys,brightFailed;
 int bright=-1,pendingLight;
 long lightDue;
 DateTime lightUntil;
 ManagementEventWatcher lightWatcher;
 string LightPath{get{return Path.Combine(Path.GetDirectoryName(file),"brightness-mode.txt");}}
 static int ReadLight(){
 using(var q=new ManagementObjectSearcher(@"root\WMI","SELECT CurrentBrightness FROM WmiMonitorBrightness WHERE Active=TRUE"))
 using(var rows=q.Get())foreach(ManagementObject row in rows)using(row)return Convert.ToInt32(row["CurrentBrightness"]);
 return -1;
 }
 static int ChangeLight(int delta){
 int current=ReadLight();if(current<0||delta==0)return current;
 int target=Math.Max(0,Math.Min(100,current+delta));if(current==target)return current;
 using(var q=new ManagementObjectSearcher(@"root\WMI","SELECT * FROM WmiMonitorBrightnessMethods WHERE Active=TRUE"))
 using(var rows=q.Get())foreach(ManagementObject row in rows)using(row){
 object result=row.InvokeMethod("WmiSetBrightness",new object[]{(uint)0,(byte)target});
 if(Convert.ToUInt32(result)!=0)return -1;
 return target;
 }
 return -1;
 }
 void LightValue(int value,bool manual){
 if(!brightMode||IsDisposed)return;
 if(manual||(bright>=0&&value>=0&&value!=bright)){
 lightUntil=DateTime.UtcNow.AddSeconds(2);showUntil=DateTime.MinValue;
 }
 bright=value;brightFailed=value<0;status=Header();Invalidate();
 }
 async void UpdateLight(int step){
 if(!brightMode||IsDisposed)return;
 pendingLight=Math.Max(-100,Math.Min(100,pendingLight+step));
 if(brightBusy)return;
 brightBusy=true;
 try{
 do{
 int delta=pendingLight;pendingLight=0;
 int val=await System.Threading.Tasks.Task.Run(()=>ChangeLight(delta));
 LightValue(val,delta!=0);
 }while(pendingLight!=0&&brightMode&&!IsDisposed);
 }catch{LightValue(-1,step!=0);}
 finally{brightBusy=false;}
 }
 void StopLight(){
 if(brightKeys){UnregisterHotKey(Handle,721);UnregisterHotKey(Handle,722);brightKeys=false;}
 if(lightWatcher!=null){try{lightWatcher.Stop();lightWatcher.Dispose();}catch{}lightWatcher=null;}
 lightUntil=DateTime.MinValue;pendingLight=0;bright=-1;
 }
 void StartLight(){
 if(!brightMode)return;
 if(RegisterHotKey(Handle,721,3,0x21)){
 brightKeys=RegisterHotKey(Handle,722,3,0x22);
 if(!brightKeys)UnregisterHotKey(Handle,721);
 }
 try{
 lightWatcher=new ManagementEventWatcher(@"root\WMI","SELECT * FROM WmiMonitorBrightnessEvent");
 lightWatcher.EventArrived+=delegate(object sender,EventArrivedEventArgs args){
 try{int v=Convert.ToInt32(args.NewEvent["Brightness"]);BeginInvoke((Action)(()=>LightValue(v,false)));}catch{}
 };
 lightWatcher.Start();
 }catch{if(lightWatcher!=null)lightWatcher.Dispose();lightWatcher=null;}
 lightDue=0;Invalidate();
 }
 void RestoreLight(){
 try{brightMode=!File.Exists(LightPath)||File.ReadAllText(LightPath).Trim()!="Windows";}catch{brightMode=true;}
 StartLight();
 }
 void SwitchLight(){
 brightMode=!brightMode;
 if(brightMode)StartLight();else StopLight();
 try{Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(LightPath,brightMode?"Island":"Windows");}
 catch(Exception ex){MessageBox.Show("Could not save brightness mode. "+ex.Message);}
 status=Header();Invalidate();
 }
 protected override void WndProc(ref Message m){
 if(m.Msg==0x312&&brightKeys&&(m.WParam.ToInt32()==721||m.WParam.ToInt32()==722)){
 UpdateLight(m.WParam.ToInt32()==721?5:-5);return;
 }
 base.WndProc(ref m);
 }

 string VolumePath { get { return Path.Combine(Path.GetDirectoryName(file),"volume-keys.txt"); } }
 bool preferIsland;
 void RestoreKeys(){
  try{preferIsland=File.Exists(VolumePath)&&File.ReadAllText(VolumePath).Trim()=="Island";}
  catch(IOException){return;}catch(UnauthorizedAccessException){return;}
  if(preferIsland)EnableKeys();
 }
 bool EnableKeys(){
  if(keys)return true;
  for(int k=173;k<=175;k++)if(!RegisterHotKey(IntPtr.Zero,k,0,(uint)k)){
   for(int j=173;j<k;j++)UnregisterHotKey(IntPtr.Zero,j);
   return false;
  }
  Application.AddMessageFilter(this);keys=true;return true;
 }
 void ToggleKeys(){
  preferIsland=!preferIsland;
  if(!preferIsland)KeysOff();
  else if(!EnableKeys())MessageBox.Show("Volume keys unavailable. Windows will handle them until the next launch. You can still scroll over the island.");
  try{Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(VolumePath,preferIsland?"Island":"Windows");}
  catch(Exception ex){MessageBox.Show("Could not save volume key preference. "+ex.Message);}
  Invalidate();
 }
 protected override void OnFormClosed(FormClosedEventArgs e){foreach(var a in extras)a.Dispose();extras.Clear();RestoreTray();if(dock!=null)dock.Dispose();StopLight();KeysOff();base.OnFormClosed(e);}
 public bool PreFilterMessage(ref Message m){
 if(m.Msg!=0x312||!keys)return false;
 int k=m.WParam.ToInt32();if(k<173||k>175)return false;
 Adjust(k);return true;
 }
 void Adjust(int k){
 if(!system.Adjust(k)){KeysOff();Horizon.Key((byte)k);Invalidate();return;}
 ReadVolume();showUntil=DateTime.UtcNow.AddSeconds(2);status=Header();Invalidate();
 }
 protected override void OnMouseWheel(MouseEventArgs e){if((ModifierKeys&Keys.Shift)!=0){if(brightMode)UpdateLight(e.Delta>0?5:-5);return;}Adjust(e.Delta>0?175:174);}
 
 Activity system=new Activity();
 int volume=-2;
 string countdown="";
 DateTime showUntil;
 async void ReadClock(){
 if(reading)return;reading=true;
 try{var value=await System.Threading.Tasks.Task.Run(()=>Activity.Clock());if(countdown!=value){countdown=value;Invalidate();}}catch{}finally{reading=false;}
 }
 void ReadVolume(){
 int next=system.Volume();
 if(next==-2)return;
 if(volume!=-2&&volume!=next)showUntil=DateTime.UtcNow.AddSeconds(2);
 volume=next;
 }
  bool ShowWifi{get{return !banner&&!settings&&status.Contains(":")&&DateTime.UtcNow>=showUntil&&DateTime.UtcNow>=lightUntil;}}
 void Wifi(Graphics g){
 using(var pen=new Pen(accents[pref[0]],2)){
 for(int r=6;r<=14;r+=4)g.DrawArc(pen,27-r,28-r,r*2,r*2,225,90);
 using(var b=new SolidBrush(pen.Color))g.FillEllipse(b,25,26,4,4);}
 } string status="";
 public Island(bool preview){
  if(!preview)try{var lines=File.ReadAllLines(file); for(int i=0;i<Math.Min(6,lines.Length);i++){int n;if(int.TryParse(lines[i],out n)&&n>=0&&n<options[i].Length)pref[i]=n;}}catch(IOException){}
  ApplyPrefs();FormBorderStyle=FormBorderStyle.None;BackColor=Color.FromArgb(14,15,21);DoubleBuffered=true;
  Text="Blackhole Island";StartPosition=FormStartPosition.Manual;
  Font=new Font("Segoe UI",15,GraphicsUnit.Pixel);ForeColor=Color.White;Cursor=Cursors.Hand;
  Size=new Size(260,42);LayoutPill();
  if(!preview)Shown+=delegate{RestoreKeys();RestoreLight();RestoreDock();CheckDisplays();ResumeTray();try{var saved=File.ReadAllLines(file);privateMode=saved.Length>7&&saved[7]=="private";enabled=saved.Length>6&&saved[6]=="on"&&UserNotificationListener.Current.GetAccessStatus()==UserNotificationListenerAccessStatus.Allowed;}catch{};};
  tick.Interval=120;tick.Tick+=delegate{
   if(trayGuard!=null&&trayGuard.HasExited){RestoreTray();foreach(var h in Trays())ShowWindowAsync(h,8);}long now=uptime.ElapsedMilliseconds;if(!preview&&now>=screenDue){screenDue=now+1800;CheckDisplays();}
   if(brightMode&&now>=lightDue){lightDue=now+(brightFailed?30000:lightWatcher==null?700:20000);UpdateLight(0);} if(now>=volDue){volDue=now+(keys?430:180);ReadVolume();}
   if(now>=clockDue){clockDue=now+(Activity.ClockFocused()?390:countdown==""?1000:720);ReadClock();}
   if(now>=bannerDue){bannerDue=now+900;ReadBanner();}
   if(expanded&&!settings&&!banner&&now>=videoDue){videoDue=now+(video?550:1200);CheckVideo();}
   int target=banner&&!privateMode?108:expanded?(settings?374:video?171:93):42;
    int wanted=target==42?260:406;
 if(countdown!=""&&!settings&&!banner)wanted=Math.Max(wanted,Math.Min(880,264+countdown.Length*9));
 if(Height!=target||Width!=wanted){
 int delta=target-Height;Height+=Math.Sign(delta)*Math.Min(Math.Abs(delta),Math.Abs(delta)/4+2);
 int dx=wanted-Width;Width+=Math.Sign(dx)*Math.Min(Math.Abs(dx),Math.Abs(dx)/4+3);LayoutPill();}
 tick.Interval=Height==target&&Width==wanted?(keys?220:165):24;string next=Header();
   if(status!=next){status=next;Invalidate();}
  };tick.Start();
 }

 void ApplyPrefs(){TopMost=pref[5]==0;Opacity=1-.1*pref[2];}
 public void Preview(){
  if(!Direct("DemoCalendar_123!App")||!Browser("MSEdge")||!Browser("Google.Chrome")||Direct("")||Direct("https://example.org")||Direct(@"..\bad"))throw new Exception("Routing");
  if(Origin("example.org")!="https://example.org"||Origin("file:///bad")!=""||Origin("a.com@b.com")!=""||Origin("visit example.com")!=""||Origin("javascript:example.com")!="")throw new Exception("Origin");
  using(Bitmap b=new Bitmap(452,152))using(Graphics g=Graphics.FromImage(b)){
   g.Clear(Color.FromArgb(44,47,62));expanded=true;Size=new Size(406,210);LayoutPill();status="10:24     82%";
   {
    banner=true;sourceId="DemoCalendar_123!App";senderName="Calendar";headline="Design review in 10 minutes";body="Bring your latest ideas for the Windows island.";Height=108;LayoutPill();g.TranslateTransform(23,22);g.SetClip(Region,CombineMode.Replace);
    using(Brush bg=new SolidBrush(BackColor))g.FillRectangle(bg,ClientRectangle);
    OnPaint(new PaintEventArgs(g,ClientRectangle));g.ResetClip();g.ResetTransform();
   }b.Save("work/Click117.png",System.Drawing.Imaging.ImageFormat.Png);
  }
 }
 void LayoutPill(){
  Rectangle b=Screen.PrimaryScreen.WorkingArea;Location=new Point(pref[1]==1?b.Left+12:pref[1]==2?b.Right-Width-12:b.Left+(b.Width-Width)/2,b.Top+10);
  using(GraphicsPath path=new GraphicsPath()){
   path.AddArc(0,0,42,42,180,90);path.AddArc(Width-42,0,42,42,270,90);
   path.AddArc(Width-42,Height-42,42,42,0,90);path.AddArc(0,Height-42,42,42,90,90);path.CloseFigure();
   Region old=Region;Region=new Region(path);if(old!=null)old.Dispose();foreach(var a in extras)a.Align();
  }Invalidate();
 }
 long batteryDue;string battery="PC";string Header(){if(uptime.ElapsedMilliseconds>=batteryDue){batteryDue=uptime.ElapsedMilliseconds+15000;
  PowerStatus power=SystemInformation.PowerStatus;
  float b=power.BatteryLifePercent;
  battery=(power.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery)!=0 || b>1 || b<0?"PC":Math.Round(100*b)+"%";}
  if(DateTime.UtcNow<lightUntil&&lightUntil>showUntil)return brightFailed?"Light unavailable":"Brightness   "+bright+"%"; if(DateTime.UtcNow<showUntil)return volume==-1?"Sound muted":"Volume   "+volume+"%";
  if(banner)return "New notification";
  string time=DateTime.Now.ToString(pref[3]==0?"HH:mm":"h:mm tt");
  
  return time+(pref[4]==0&&battery!="PC"?"     "+battery:"");
 }

 int hover=-1;
 int Hit(int x,int y){if(Width<400||x<13||x>=397||y<43||y>=199||(x-13)%128>=123||(y-43)%39>=34)return -1;int n=(y-43)/39*3+(x-13)/128+offset;return n>=9?-1:n;}
 protected override void OnMouseMove(MouseEventArgs e){int n=banner&&!privateMode?-1:Hit(e.X,e.Y);if(n!=hover){hover=n;Invalidate();}}
 protected override void OnMouseLeave(EventArgs e){hover=-1;Invalidate();}
 void Save(){
  try{Directory.CreateDirectory(Path.GetDirectoryName(file));var lines=new System.Collections.Generic.List<string>(Array.ConvertAll(pref,n=>n.ToString()));lines.Add(enabled?"on":"off");lines.Add(privateMode?"private":"preview");File.WriteAllLines(file,lines);}catch(Exception e){MessageBox.Show(e.Message);}
  ApplyPrefs();LayoutPill();
 }
 protected override void OnPaint(PaintEventArgs e){
  Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  if(banner&&!privateMode){
   using(var boldTitle=new Font("Segoe UI",16,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var label=new Font("Segoe UI",13,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var color=new SolidBrush(accents[pref[0]]))
   using(var one=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap}){
    g.DrawString(senderName,label,color,new Rectangle(19,10,Width-70,21),one);
    g.DrawString("×",boldTitle,Brushes.LightGray,Width-36,7);
    g.DrawString(headline,boldTitle,Brushes.White,new Rectangle(18,32,Width-36,25),one);
    using(var two=new StringFormat{Trimming=StringTrimming.EllipsisWord,FormatFlags=StringFormatFlags.LineLimit})
     g.DrawString(body,Font,Brushes.Gainsboro,new Rectangle(18,57,Width-36,42),two);

   }return;
  }
  string[] buttons={"Previous","Pause video","Next","Volume −","Mute","Volume +","Settings","Clock","Exit"};
  if(settings){for(int i=0;i<6;i++)buttons[i]=labels[i]+"\n"+options[i][pref[i]];
   buttons[6]="Wallpaper";buttons[7]=enabled?"Alerts: on":"Enable alerts";buttons[8]="Back";}
  using(Brush accent=new SolidBrush(accents[pref[0]]))
  using(Font bold=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel))
  using(Font small=new Font("Segoe UI",12,GraphicsUnit.Pixel))
  using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
    if(ShowWifi)Wifi(g);
 if(ShowWifi&&countdown!=""){
 string clockText=DateTime.Now.ToString(pref[3]==0?"HH:mm":"h:mm tt");
 g.DrawString(clockText,bold,Brushes.White,43,11);
 int left=46+(int)g.MeasureString(clockText,bold).Width;
 int right=Width-92;
 if(pref[4]==0&&battery!="PC"){right-=(int)g.MeasureString(battery,bold).Width;g.DrawString(battery,bold,Brushes.White,right,11);}
 if(right-left>34)using(var single=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
 g.DrawString(countdown,bold,accent,new Rectangle(left,0,right-left,42),single);
 }else g.DrawString(settings&&!banner&&DateTime.UtcNow>=lightUntil?"Personalize":status,bold,Brushes.White,ShowWifi?43:19,11);
   g.DrawString(expanded?"Collapse  −":"Open  +",small,accent,Width-86,13);
   if(Width<400||Height<=42)return;
   for(int i=offset;i<9;i++){
    int x=13+i%3*128,y=43+(i-offset)/3*39;
    bool primary=i==(settings?8:offset+1);
    using(GraphicsPath path=new GraphicsPath()){
     path.AddArc(x,y,20,20,180,90);path.AddArc(x+103,y,20,20,270,90);path.AddArc(x+103,y+14,20,20,0,90);path.AddArc(x,y+14,20,20,90,90);path.CloseFigure();
     using(Brush fill=new SolidBrush(hover==i?Color.FromArgb(63,65,83):Color.FromArgb(34,36,47)))g.FillPath(primary?accent:fill,path);
    }
    g.DrawString(buttons[i],settings?small:Font,primary?Brushes.Black:i==8?Brushes.LightSalmon:i==9||i==7?accent:Brushes.White,new Rectangle(x,y,123,34),fmt);
   }
   if(settings)g.DrawString("Hide taskbars on all screens   ·   "+(stopTray==null?"Off":"On")+"   ·   This session",small,accent,new Rectangle(4,326,398,34),fmt);if(settings)g.DrawString("Blackhole Dock: "+(dock!=null&&dock.Visible?"On":"Off")+"   ·   Click to switch",small,accent,new Rectangle(4,290,398,34),fmt);if(settings)g.DrawString(privateMode?"Notification text: hidden   ·   Click to show":"Notification text: visible   ·   Click to hide",small,accent,new Rectangle(4,197,398,34),fmt);
   if(settings){
    g.DrawString("Brightness: "+(brightMode?(brightFailed?"Unavailable":"Island"):"Windows")+"   ·   Click to switch",small,accent,new Rectangle(4,231,398,28),fmt);
    g.DrawString(brightMode?(brightKeys?"Shift + scroll   or   Ctrl + Alt + PgUp / PgDn":"Shift + scroll over the island"):"Use your regular Windows controls",small,Brushes.LightGray,new Rectangle(4,259,398,27),fmt);
   }
   if(settings)g.DrawString("Volume keys: "+(keys?"Island":preferIsland?"Island unavailable":"Windows")+"   ·   Click here to switch",small,Brushes.LightGray,new Rectangle(4,163,398,34),fmt);
  }
 }
 protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Escape&&banner){ClearAlert();return;}if(e.KeyCode==Keys.Escape)expanded=false;if(e.KeyCode==Keys.Space)expanded=!expanded;}
 protected override void OnMouseClick(MouseEventArgs e){
  if(e.Button!=MouseButtons.Left||pressedNotice!=banner||(banner&&noticeId!=pressedId))return;
  if(banner&&!privateMode){
   if(e.X>=Width-49&&e.Y<32)ClearAlert();
   else OpenSender();
   return;
  }
  if(settings&&expanded&&e.Y>=326){ToggleTray();return;}if(settings&&expanded&&e.Y>=290){ToggleDock();return;}if(settings&&expanded&&e.Y>=231){if(e.Y<259)SwitchLight();return;}if(settings&&expanded&&e.Y>=197){privateMode=!privateMode;Save();return;}
  if(e.Y<42&&banner&&e.X<165&&!settings&&DateTime.UtcNow>=showUntil){OpenSender();return;}
  if(e.Y<42&&e.X<43&&ShowWifi){if(dock==null||dock.IsDisposed)dock=new DockBar(this);dock.Networks();return;}if(e.Y<42){tick.Interval=16;expanded=!expanded;settings=false;videoDue=0;Invalidate();return;}
  if(settings&&expanded&&e.Y>=163){ToggleKeys();return;}
  if(!expanded||Width<400||e.X<13||e.X>=397||e.Y<43||e.Y>=199||(e.X-13)%128>=123||(e.Y-43)%39>=34)return;
  int index=Hit(e.X,e.Y);if(index<0)return;
  if(settings){
   if(index<6){pref[index]=(pref[index]+1)%options[index].Length;Save();}
   if(index==6)try{Process.Start("ms-settings:personalization-background");}catch{MessageBox.Show("Open Windows Settings > Personalization > Background.");}
   if(index==7)ToggleAlerts();
   if(index==8)settings=false;
   Invalidate();return;
  }
  if(index<3)ControlVideo(index);else if(index<6)Adjust(new int[]{174,173,175}[index-3]);
  else switch(index){
   case 6:settings=true;break;
   case 7:try{Process.Start("ms-clock:");}catch{MessageBox.Show("Windows Clock is unavailable.");}break;
   case 8:Close();return;
  }Invalidate();
 }
}







class BrowserTabs{
 [DllImport("user32.dll")]static extern bool EnumWindows(Callback callback,IntPtr data);
 delegate bool Callback(IntPtr hwnd,IntPtr data);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr h,int cmd);
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,System.Text.StringBuilder b,int size);
 static bool Host(string value,string host){
 if(string.IsNullOrWhiteSpace(value))return false;
 Uri u;string v=value.Trim();
 if(!v.Contains("://"))v="https://"+v;
 return Uri.TryCreate(v,UriKind.Absolute,out u)&&u.Scheme=="https"&&u.UserInfo==""&&u.IsDefaultPort&&String.Equals(u.Host,host,StringComparison.OrdinalIgnoreCase);
 }
 static bool Label(string name,string host){
 string n=System.Text.RegularExpressions.Regex.Replace(name??"", @"^\s*[(]\d+[)]\s*","").Trim().ToLowerInvariant();
 n=System.Text.RegularExpressions.Regex.Replace(n,@"\s*[-–—,]\s*(sleeping|memory saver|tab is sleeping|muted|playing audio|inactive tab).*","").Trim();
 if(n==host)return true;
 string[] pieces=host.Split('.');
 string brand=pieces.Length>=2?pieces[pieces.Length-2]:"";
 if(brand.Length>=4&&(n==brand||n.EndsWith(" - "+brand)||n.EndsWith(" | "+brand)||n.StartsWith(brand+" - ")))return true;
 switch(host){
 case "web.whatsapp.com":return n=="whatsapp"||n=="whatsapp web"||n=="whatsapp business";
 case "www.youtube.com":return n=="youtube"||n.EndsWith(" - youtube");
 case "mail.google.com":return n=="gmail"||n.EndsWith(" - gmail");
 case "www.instagram.com":return n=="instagram"||n.EndsWith(" • instagram");
 case "discord.com":return n=="discord"||n.EndsWith(" | discord");
 case "web.telegram.org":return n=="telegram"||n=="telegram web";
 default:return false;}
 }
 static List<IntPtr> Windows(){
 var handles=new List<IntPtr>();
 EnumWindows(delegate(IntPtr h,IntPtr unused){
 try{if(!IsWindowVisible(h))return true;
 var b=new System.Text.StringBuilder(100);GetClassName(h,b,100);
 if(b.ToString()!="Chrome_WidgetWin_1")return true;
 int pid;GetWindowThreadProcessId(h,out pid);
 using(var proc=Process.GetProcessById(pid)){if(proc.ProcessName=="msedge")handles.Add(h);}
 }catch{}return true;
 },IntPtr.Zero);return handles;
 }
 static bool BrowserUI(AutomationElement tab,AutomationElement root){
 var parent=TreeWalker.RawViewWalker.GetParent(tab);
 for(int i=0;i<35&&parent!=null;i++){
 if(parent.Equals(root))return true;
 if(parent.Current.ControlType==ControlType.Document)return false;
 parent=TreeWalker.RawViewWalker.GetParent(parent);
 }return false;
 }
 static string Address(AutomationElement root){
 var bar=root.FindFirst(TreeScope.Descendants,new OrCondition(new PropertyCondition(AutomationElement.AutomationIdProperty,"view_1020"),new PropertyCondition(AutomationElement.ClassNameProperty,"OmniboxViewViews")));
 object p;if(bar!=null&&bar.TryGetCurrentPattern(ValuePattern.Pattern,out p))return ((ValuePattern)p).Current.Value;
 return "";
 }
 static bool Focus(IntPtr h,AutomationElement tab){
 if(IsIconic(h)){ShowWindowAsync(h,9);System.Threading.Thread.Sleep(120);}
 if(tab!=null){
 object p;if(tab.TryGetCurrentPattern(SelectionItemPattern.Pattern,out p))((SelectionItemPattern)p).Select();
 else if(tab.TryGetCurrentPattern(InvokePattern.Pattern,out p))((InvokePattern)p).Invoke();
 else return false;
 }
 SetForegroundWindow(h);return true;
 }
 public static bool Find(string host,bool check){
 int count=0,addresses=0,hints=0,windows=0,matches=0;
 foreach(IntPtr h in Windows()){
 try{
 var root=AutomationElement.FromHandle(h);if(root==null)continue;
 windows++;
 string active=Address(root);if(active!="")addresses++;
 if(Host(active,host)){matches++;if(!check)return Focus(h,null);}
 var tabs=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.TabItem));
 foreach(AutomationElement tab in tabs){
 try{if(!BrowserUI(tab,root))continue;
 count++;string hint=tab.Current.HelpText??"";bool matched=false;
 foreach(string line in hint.Split('\n')){
 if(Host(line,host))matched=true;
 Uri uri;if(Uri.TryCreate(line,UriKind.Absolute,out uri)&&uri.Scheme=="https")hints++;
 }
 bool byLabel=Label(tab.Current.Name,host);
 if(!matched&&!byLabel)continue;
 if(!matched&&active=="")continue;
 matches++;
 if(check)continue;
 object pattern;
 if(tab.TryGetCurrentPattern(SelectionItemPattern.Pattern,out pattern)&&((SelectionItemPattern)pattern).Current.IsSelected&&active!=""&&!Host(active,host))continue;
 if(!Focus(h,tab))continue;
 if(matched)return true;
 for(int attempt=0;attempt<5;attempt++){
 System.Threading.Thread.Sleep(80);
 string current=Address(root);
 if(Host(current,host))return true;
 }
 if(Host(Address(root),host))return true;
 }catch{}
 }
 }catch{}
 }
 if(check)File.WriteAllText("work/edge-check.txt","Windows "+windows+" Tabs "+count+" URLs in hints "+hints+" Address bars "+addresses+" WhatsApp matches "+matches);
 return false;
 }
 public static void Test(){
 if(!Label("Inbox - Example","app.example.com")||!Host("https://web.whatsapp.com/abc","web.whatsapp.com")||Host("web.whatsapp.com.evil.test","web.whatsapp.com")||!Label("(4) WhatsApp","web.whatsapp.com")||Label("WhatsApp tips","web.whatsapp.com"))throw new Exception("Tab test");
 Find("web.whatsapp.com",true);
 }
 static bool searching;
 public static async void Open(string url){
 if(searching)return;searching=true;
 try{
 string host=new Uri(url).Host;
 if(!await System.Threading.Tasks.Task.Run(()=>Find(host,false)))Process.Start(new ProcessStartInfo(url){UseShellExecute=true,ErrorDialog=false});
 }catch{MessageBox.Show("Unable to open the website.");}finally{searching=false;}
 }
}



partial class Island {
 
 class Extra:Form{
 public Island host;public DockBar bar;public Screen screen;
 protected override bool ShowWithoutActivation{get{return true;}}
 public Extra(Island h,Screen s){
 host=h;screen=s;ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
 BackColor=h.BackColor;Cursor=Cursors.Hand;DoubleBuffered=true;Text="Blackhole Island "+s.DeviceName;
 MouseMove+=delegate(object a,MouseEventArgs e){h.OnMouseMove(e);};
 MouseLeave+=delegate{h.OnMouseLeave(EventArgs.Empty);};
 MouseWheel+=delegate(object a,MouseEventArgs e){h.OnMouseWheel(e);};
 MouseDown+=delegate(object a,MouseEventArgs e){h.OnMouseDown(e);};
 MouseClick+=delegate(object a,MouseEventArgs e){h.OnMouseClick(e);};
 }
 protected override void OnPaint(PaintEventArgs e){host.OnPaint(e);}
 public void Align(){
 var r=screen.WorkingArea;var h=host;
 Bounds=new Rectangle(h.pref[1]==1?r.Left+12:h.pref[1]==2?r.Right-h.Width-12:r.Left+(r.Width-h.Width)/2,r.Top+10,h.Width,h.Height);
 TopMost=h.TopMost;Opacity=h.Opacity;Region=h.Region==null?null:h.Region.Clone();
 }
 protected override void Dispose(bool disposing){if(disposing&&bar!=null)bar.Dispose();base.Dispose(disposing);}
 }
 List<Extra> extras=new List<Extra>();
 long screenDue;string topology="";
 void CheckDisplays(){
 var screens=Screen.AllScreens;string key="";
 foreach(var s in screens)key+=s.DeviceName+s.WorkingArea.ToString()+s.Primary;
 if(key==topology)return;
 topology=key;foreach(var e in extras)e.Dispose();extras.Clear();LayoutPill();
 foreach(var s in screens)if(!s.Primary){var e=new Extra(this,s);extras.Add(e);e.Align();e.Show();}
 SyncBars();
 }
 void SyncBars(){
 foreach(var e in extras){
 if(dock==null||!dock.Visible){if(e.bar!=null)e.bar.Hide();continue;}
 if(e.bar==null)e.bar=new DockBar(this,false,e.screen);
 if(!e.bar.Visible){e.bar.Show();e.bar.CopyLayout(dock);}
 }}
 void Share(DockBar source){
 if(dock==null||!dock.Visible)return;
 if(source!=dock)dock.CopyLayout(source);
 foreach(var e in extras)if(e.bar!=null&&e.bar!=source)e.bar.CopyLayout(source);
 }
 protected override void OnInvalidated(InvalidateEventArgs e){
 base.OnInvalidated(e);if(extras!=null)foreach(var a in extras)if(!a.IsDisposed)a.Invalidate();
 }
 DockBar dock;
 string DockFile{get{return Path.Combine(Path.GetDirectoryName(file),"dock.txt");}}
 void OpenDock(){
  if(dock==null||dock.IsDisposed)dock=new DockBar(this);
  dock.Show();SyncBars();dock.UpdateBar();Invalidate();
 }
 void ToggleDock(){if(dock!=null&&dock.Visible){RestoreTray();dock.Hide();SyncBars();dock.SavePins();Invalidate();}else{OpenDock();dock.SavePins();}}
 void RestoreDock(){try{dock=new DockBar(this);if(!dock.disabled)OpenDock();}catch{if(dock!=null)dock.Dispose();dock=null;}}
 public static void DockPreview(){
 using(var host=new Island(true))using(var bar=new DockBar(host,true)){
 bar.Example();
 }}
 class DockBar:Form{
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr h,int cmd);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern IntPtr GetShellWindow();
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern int GetApplicationUserModelId(IntPtr h,ref uint n,System.Text.StringBuilder s);
 List<Choice> recent=new List<Choice>();
 Dictionary<string,IntPtr> windows=new Dictionary<string,IntPtr>();
 Dictionary<string,Choice> targets=new Dictionary<string,Choice>(StringComparer.OrdinalIgnoreCase);
 IntPtr lastWindow;bool showRecent=true;
 Choice At(int i){return i<=pins.Count?pins[i-1]:recent[i-pins.Count-1];}
 bool Pinned(Choice c){return pins.Exists(a=>Same(a.id,c.id)||Same(a.name,c.name)||Same(a.id,c.alias));}
 
 int preferred=66,initialY,initialSize;bool resizing,netDown;
 RectangleF grip,network;
 static string Connection(){
 try{var p=Windows.Networking.Connectivity.NetworkInformation.GetInternetConnectionProfile();
 if(p==null)return "Offline";
 return (p.IsWlanConnectionProfile?"Wi-Fi   ":"Network   ")+p.ProfileName+(p.GetNetworkConnectivityLevel()==Windows.Networking.Connectivity.NetworkConnectivityLevel.InternetAccess?"":"  (limited)");}catch{return "Status unavailable";}
 }
 class AccessPoint{
 public Windows.Devices.WiFi.WiFiAvailableNetwork ap;
 public override string ToString(){return ap.Ssid;}
 }
 async System.Threading.Tasks.Task ScanWifi(Windows.Foundation.IAsyncAction op){
 while(op.Status==Windows.Foundation.AsyncStatus.Started)await System.Threading.Tasks.Task.Delay(50);
 try{op.GetResults();}finally{op.Close();}
 }
 public void Networks(){
 menuOpen=true;
  Color panel=Hex("1C1D25"),muted=Hex("ACAFBE"),accent=owner.accents[owner.pref[0]];
 try{using(var title=new Font("Segoe UI",19,FontStyle.Bold,GraphicsUnit.Pixel))
 using(var small=new Font("Segoe UI",13,GraphicsUnit.Pixel))
 using(var f=new Form{Text="Internet",ShowInTaskbar=false,TopMost=true,FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,ClientSize=new Size(364,450),BackColor=owner.BackColor,ForeColor=Color.White,Font=owner.Font,KeyPreview=true}){
 var area=Screen.FromPoint(Cursor.Position).WorkingArea;var anchor=area.Contains(owner.Location)?owner.Bounds:new Rectangle(area.Left+(area.Width-owner.Width)/2,area.Top+10,owner.Width,owner.Height);
 f.Location=new Point(Math.Max(area.Left,Math.Min(area.Right-f.Width,anchor.Left+anchor.Width/2-f.Width/2)),Math.Max(area.Top,Math.Min(area.Bottom-f.Height,anchor.Bottom+6)));
 using(var path=Round(0,0,f.Width,f.Height,25))f.Region=new Region(path);
 f.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape)f.Close();};
 Func<string,int,int,int,int,Button> button=(text,x,y,w,h)=>{
 var btn=new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=panel,ForeColor=Color.White,Cursor=Cursors.Hand,UseVisualStyleBackColor=false};
 btn.SetBounds(x,y,w,h);btn.FlatAppearance.BorderSize=0;btn.FlatAppearance.MouseOverBackColor=Hex("373844");
 using(var p=Round(0,0,w,h,h/2))btn.Region=new Region(p);return btn;};
 var close=button("×",312,16,32,32);close.AccessibleName="Close";close.Click+=delegate{f.Close();};
 var heading=new Label{Text="Wi-Fi",Font=title};heading.SetBounds(22,16,230,28);
 var current=new Label{Text=Connection(),AutoEllipsis=true,UseMnemonic=false,ForeColor=muted,Font=small};current.SetBounds(23,46,318,21);
 var status=new Label{UseMnemonic=false,Font=small,ForeColor=muted};status.SetBounds(23,278,320,38);
 var list=new ListBox{BackColor=panel,ForeColor=Color.White,BorderStyle=BorderStyle.None,IntegralHeight=false,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=46,Cursor=Cursors.Hand};list.SetBounds(18,78,328,184);
 using(var p=Round(0,0,328,184,16))list.Region=new Region(p);
 list.DrawItem+=delegate(object sender,DrawItemEventArgs e){
 if(e.Index<0)return;
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
 var item=list.Items[e.Index] as AccessPoint;bool active=(e.State&DrawItemState.Selected)!=0;
 var r=e.Bounds;int cy=r.Y+23;
 using(var fill=new SolidBrush(active?Hex("333541"):panel))g.FillRectangle(fill,r);
 int strength=item==null?4-e.Index:(int)item.ap.SignalBars;
 for(int i=0;i<4;i++)using(var bar=new SolidBrush(i<strength?(active?accent:Color.White):Hex("50515F")))g.FillRectangle(bar,15+i*5,cy+7-(5+i*3),3,5+i*3);
 TextRenderer.DrawText(g,item==null?list.Items[e.Index].ToString():item.ap.Ssid,owner.Font,new Rectangle(47,r.Y,r.Width-91,46),Color.White,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
 if(active)using(var pen=new Pen(accent,2))g.DrawLines(pen,new[]{new Point(r.Width-31,cy),new Point(r.Width-26,cy+5),new Point(r.Width-17,cy-5)});
 };
 var password=new TextBox{UseSystemPasswordChar=true,Enabled=false,BorderStyle=BorderStyle.None,BackColor=panel,ForeColor=Color.White,AccessibleName="Wi-Fi password"};password.SetBounds(33,331,296,24);
 var field=new Panel{BackColor=panel};field.SetBounds(18,319,328,44);
 using(var p=Round(0,0,328,44,14))field.Region=new Region(p);
 var hint=new Label{Text="Password",ForeColor=muted,Font=small,BackColor=panel};hint.SetBounds(33,332,288,21);
 hint.Click+=delegate{password.Focus();};
 password.GotFocus+=delegate{hint.Visible=false;};password.LostFocus+=delegate{hint.Visible=password.TextLength==0;};password.TextChanged+=delegate{hint.Visible=!password.Focused&&password.TextLength==0;};
 var scan=button("Refresh",18,383,116,45);
 var join=button("Connect",144,383,202,45);join.Enabled=false;join.BackColor=Hex("444550");join.FlatAppearance.MouseOverBackColor=Hex("D8D9E4");
 join.EnabledChanged+=delegate{join.BackColor=join.Enabled?Color.White:Hex("444550");join.ForeColor=Color.Black;};
 f.AcceptButton=join;
 f.Controls.AddRange(new Control[]{close,heading,current,status,list,hint,password,field,scan,join});Windows.Devices.WiFi.WiFiAdapter adapter=null;
 list.SelectedIndexChanged+=delegate{
 password.Clear();var item=list.SelectedItem as AccessPoint;join.Enabled=item!=null;
 password.Enabled=item!=null&&item.ap.SecuritySettings.NetworkAuthenticationType!=Windows.Networking.Connectivity.NetworkAuthenticationType.Open80211;
 if(item!=null)status.Text=password.Enabled?"Enter password or leave blank for a saved network.":"Open network. Select Connect to join.";
 };
 scan.Click+=async delegate{
 scan.Enabled=false;join.Enabled=false;password.Clear();list.Items.Clear();status.Text="Looking for nearby Wi-Fi…";current.Text=Connection();
 try{
 if(await owner.Finish(Windows.Devices.WiFi.WiFiAdapter.RequestAccessAsync())!=Windows.Devices.WiFi.WiFiAccessStatus.Allowed){if(!f.IsDisposed)status.Text="Wi-Fi access denied. Check location permission.";return;}
 var all=await owner.Finish(Windows.Devices.WiFi.WiFiAdapter.FindAllAdaptersAsync());if(f.IsDisposed)return;
 if(all.Count==0){status.Text="No Wi-Fi adapter available.";return;}
 adapter=all[0];await ScanWifi(adapter.ScanAsync());if(f.IsDisposed)return;
 var seen=new HashSet<string>();foreach(var ap in adapter.NetworkReport.AvailableNetworks)if(!string.IsNullOrEmpty(ap.Ssid)&&seen.Add(ap.Ssid))list.Items.Add(new AccessPoint{ap=ap});
 status.Text=list.Items.Count==0?"No nearby networks found.":"Choose a Wi-Fi network";
 }catch(Exception ex){if(!f.IsDisposed)status.Text=ex is UnauthorizedAccessException?"Allow location access to scan Wi-Fi.":"Scan failed. Check Wi-Fi and retry.";}
 finally{if(!f.IsDisposed)scan.Enabled=true;}
 };
 join.Click+=async delegate{
 var item=list.SelectedItem as AccessPoint;if(item==null||adapter==null)return;
 join.Enabled=scan.Enabled=list.Enabled=password.Enabled=false;status.Text="Connecting…";
 try{
 var mode=Windows.Devices.WiFi.WiFiReconnectionKind.Manual;
 var result=password.TextLength==0?await owner.Finish(adapter.ConnectAsync(item.ap,mode)):await owner.Finish(adapter.ConnectAsync(item.ap,mode,new Windows.Security.Credentials.PasswordCredential{Password=password.Text}));
 if(f.IsDisposed)return;
 status.Text=result.ConnectionStatus==Windows.Devices.WiFi.WiFiConnectionStatus.Success?"Connected to "+item.ap.Ssid:"Connection failed: "+result.ConnectionStatus;
 current.Text=Connection();
 }catch{if(!f.IsDisposed)status.Text="Could not connect. Check the password and retry.";}
 finally{if(!f.IsDisposed){password.Clear();join.Enabled=scan.Enabled=list.Enabled=true;password.Enabled=item.ap.SecuritySettings.NetworkAuthenticationType!=Windows.Networking.Connectivity.NetworkAuthenticationType.Open80211;}}
 };
 f.Shown+=delegate{scan.PerformClick();};f.ShowDialog(owner);
 }}finally{menuOpen=false;pressed=-1;}
 }
 void Divider(Graphics g,float x,float y){
 grip=new RectangleF(x,y,18,pitch+14);
 using(var pen=new Pen(resizing?Color.Aquamarine:Color.FromArgb(155,203,198,230),2))g.DrawLine(pen,x+9,y+10,x+9,Height-18);
 }
 void InternetIcon(Graphics g,float x,float y){
 network=new RectangleF(x,y,48,pitch+14);
 float cx=x+25,cy=y+pitch/2+16;
 using(var p=new Pen(Color.Aquamarine,2.6f)){
 for(int r=8;r<=20;r+=6)g.DrawArc(p,cx-r,cy-r,2*r,2*r,225,90);
 g.FillEllipse(Brushes.Aquamarine,cx-2,cy-2,4,4);}
 }
  bool demoMode;
 string HistoryPath{get{return Path.Combine(Path.GetDirectoryName(owner.DockFile),"recent-apps.txt");}}
 void StoreRecent(){
 if(demoMode)return;
 try{Directory.CreateDirectory(Path.GetDirectoryName(HistoryPath));File.WriteAllLines(HistoryPath,recent.ConvertAll(a=>a.id));}catch{}
 }
 void LoadRecent(){
 try{if(showRecent&&File.Exists(HistoryPath))foreach(string id in File.ReadAllLines(HistoryPath)){
 var c=apps.Find(a=>Same(a.id,id))??pins.Find(a=>Same(a.id,id));
 if(c!=null&&!recent.Exists(a=>Same(a.id,id)))recent.Add(c);if(recent.Count==5)break;
 }}catch{}
 }
 bool ImportWindows=true;
 void MergePins(List<Choice> next){
 pins.RemoveAll(a=>a.item is byte[]&&!next.Exists(b=>Same(a.id,b.id)));
 foreach(var c in next)if(!Pinned(c)&&!c.name.StartsWith("Blackhole Island",StringComparison.OrdinalIgnoreCase))pins.Add(c);
 } void TrimRecent(){while(recent.Count>5)recent.RemoveAt(5);}
 void Remember(Choice c){
 if(c==null||!showRecent||recent.Count>0&&Same(recent[0].id,c.id))return;
 recent.RemoveAll(a=>Same(a.id,c.id));recent.Insert(0,c);TrimRecent();StoreRecent();if(Visible)UpdateBar();
 }
 void Track(){
 var h=GetForegroundWindow();if(h==lastWindow)return;lastWindow=h;
 if(h==IntPtr.Zero||h==GetShellWindow()||!IsWindowVisible(h))return;
 try{
 int pid;GetWindowThreadProcessId(h,out pid);
 using(var proc=Process.GetProcessById(pid)){
 string exe=proc.ProcessName;
 if(exe=="Island"||exe=="ShellExperienceHost"||exe=="StartMenuExperienceHost"||exe=="SearchHost")return;
 if(exe=="explorer"){
 var cls=new System.Text.StringBuilder(128);GetClassName(h,cls,128);if(cls.ToString()!="CabinetWClass")return;}
 uint n=512;var id=new System.Text.StringBuilder(512);
 Choice c=null;
 if(GetApplicationUserModelId(proc.Handle,ref n,id)==0)c=apps.Find(a=>Same(a.id,id.ToString())||Same(a.alias,id.ToString()));
 if(c==null){
 if(targets.Count==0)foreach(var a in apps){
 try{dynamic item=a.item;string path=Convert.ToString(item.ExtendedProperty("System.Link.TargetParsingPath"));
 if(!string.IsNullOrEmpty(path)&&path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&!targets.ContainsKey(path))targets[path]=a;}catch{}}
 try{targets.TryGetValue(proc.MainModule.FileName,out c);}catch{}
 if(c==null){string label=exe=="msedge"?"Microsoft Edge":exe=="explorer"?"File Explorer":exe=="chrome"?"Google Chrome":exe=="Code"?"Visual Studio Code":exe;
 c=apps.Find(a=>Same(a.name,label)||Same(a.name,"Microsoft "+label));}
 }
 if(c!=null){windows[c.id]=h;Remember(c);}
 }}catch{}
 }
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,System.Text.StringBuilder s,int n);
 bool FocusApp(Choice c){
 IntPtr h;if(!windows.TryGetValue(c.id,out h)||!IsWindowVisible(h))return false;
 if(IsIconic(h))ShowWindowAsync(h,9);return SetForegroundWindow(h);
 }
  class Ghost:Form{
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x80800A0;return p;}}
 public Ghost(){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;Size=new Size(116,116);}
 }
 Ghost ghost;bool outside;float lift;
 void FloatIcon(){
 Point pt=Cursor.Position;
 if(ghost==null){ghost=new Ghost();ghost.Location=new Point(pt.X-58,pt.Y-58);ghost.Show(this);}
 ghost.Location=new Point(pt.X-58,pt.Y-58);
 using(var b=new Bitmap(116,116))using(var g=Graphics.FromImage(b)){
 g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
 float size=pitch*(.95f+lift*.28f),x=58-size/2;
 using(var shadow=new SolidBrush(Color.FromArgb(80,0,0,0)))g.FillEllipse(shadow,x-3,x+3,size+6,size+6);
 g.DrawImage(DockImage(At(pressed)),x,x,size,size);
 if(outside){g.FillEllipse(Brushes.Crimson,79,12,24,24);using(var pen=new Pen(Color.White,3))g.DrawLine(pen,85,24,97,24);}
 PresentOn(ghost,b);}
 }
 void EndFloat(){dragging=false;if(ghost!=null){ghost.Dispose();ghost=null;}lift=0;outside=false;}
 protected override void OnMouseCaptureChanged(EventArgs e){
 base.OnMouseCaptureChanged(e);
 if(resizing&&!Capture){resizing=false;SavePins();Render();}if(dragging&&!Capture){EndFloat();pressed=drop=-1;Render();}
 } Point start;int drop=-1;bool dragging;
 void Keep(Choice c,int position){
 if(follow||Pinned(c)||pins.Count>=18)return;
 pins.Insert(Math.Max(0,Math.Min(position,pins.Count)),c);TrimRecent();SavePins();UpdateBar();
 }

 [ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface FactoryIcon{[PreserveSig]int GetImage(Size size,int flags,out IntPtr bitmap);}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHCreateItemFromParsingName(string path,IntPtr ctx,ref Guid iid,out FactoryIcon item);
 [DllImport("shell32.dll")]static extern int SHGetNameFromIDList(IntPtr pidl,uint mode,out IntPtr name);
 [DllImport("gdi32.dll")]static extern int GetDIBits(IntPtr dc,IntPtr h,uint start,uint rows,IntPtr bits,int[] info,uint use);
 static Bitmap Original(string path,int size){
 FactoryIcon item=null;IntPtr h=IntPtr.Zero;
 try{
 Guid id=typeof(FactoryIcon).GUID;
 if(SHCreateItemFromParsingName(path,IntPtr.Zero,ref id,out item)!=0||item.GetImage(new Size(size,size),0,out h)!=0)return null;
 using(var src=Image.FromHbitmap(h)){
 int w=src.Width,t=src.Height;
 var b=new Bitmap(w,t,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
 var data=b.LockBits(new Rectangle(0,0,w,t),System.Drawing.Imaging.ImageLockMode.WriteOnly,b.PixelFormat);
 var dc=CreateCompatibleDC(IntPtr.Zero);
 int[] info=new int[12];info[0]=40;info[1]=w;info[2]=-t;info[3]=0x200001;
 int rows=GetDIBits(dc,h,0,(uint)t,data.Scan0,info,0);DeleteDC(dc);b.UnlockBits(data);
 if(rows==t)return b;b.Dispose();
 }}catch{}finally{if(h!=IntPtr.Zero)DeleteObject(h);if(item!=null)Marshal.ReleaseComObject(item);}return null;
 }
 static string IconPath(Choice c){return Path.IsPathRooted(c.id)||c.id.StartsWith("::")?c.id:@"shell:AppsFolder\"+c.id;}
 static string FileNameFor(string name){foreach(char ch in Path.GetInvalidFileNameChars())name=name.Replace(ch,'_');return name.TrimEnd(' ','.')+".png";}
 Bitmap DockImage(Choice c){
 Bitmap b;if(art.TryGetValue("app:"+c.id,out b))return b;
 try{string p=Path.Combine(Path.GetDirectoryName(owner.DockFile),"Icons",FileNameFor(c.name));
 if(File.Exists(p))using(var img=Image.FromFile(p)){if(img.Width<=2048&&img.Height<=2048)b=new Bitmap(img);}
 }catch{}
 if(b==null){
 string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),FileNameFor(c.name).Replace(".png",".lnk"));
 if((c.id.StartsWith("web:")||c.id.Contains("._pin_"))&&File.Exists(path))b=Original(path,96);
 if(b==null&&!c.id.StartsWith("web:"))b=Original(IconPath(c),96);
 }
 if(b==null)b=IconFor(c.name);art["app:"+c.id]=b;return b;
 }
 
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct ExecInfo{
 public int size,mask;public IntPtr hwnd,verb,file,args,dir;public int show;public IntPtr instance,pidl,cls,key;public uint hotkey;public IntPtr icon,process;
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern bool ShellExecuteEx(ref ExecInfo info);
 static void OpenPin(Choice c){
 var bytes=(byte[])c.item;
 var handle=GCHandle.Alloc(bytes,GCHandleType.Pinned);
 try{var info=new ExecInfo{size=Marshal.SizeOf(typeof(ExecInfo)),mask=0x10c,show=1,pidl=handle.AddrOfPinnedObject()};
 if(!ShellExecuteEx(ref info))MessageBox.Show("Windows could not open "+c.name);}
 finally{handle.Free();}
 }
 bool follow;List<Choice> manual;byte[] signature;int ticks;
 static string ShellName(IntPtr ptr,uint mode){IntPtr s;if(SHGetNameFromIDList(ptr,mode,out s)!=0)return "";try{return Marshal.PtrToStringUni(s);}finally{Marshal.FreeCoTaskMem(s);}}
 static List<Choice> ReadPins(byte[] data){
 var list=new List<Choice>();
 for(int i=0;i<data.Length;){
 if(data[i]==255&&i==data.Length-1)return list;
 if(i+5>data.Length)return null;
 int n=BitConverter.ToInt32(data,i+1);i+=5;
 if(n<4||n>data.Length-i)return null;
 int end=i+n,j=i;
 while(j<end-2){int len=BitConverter.ToUInt16(data,j);if(len<2||len>end-j-2)return null;j+=len;}
 if(j!=end-2||BitConverter.ToUInt16(data,j)!=0)return null;
 IntPtr ptr=Marshal.AllocCoTaskMem(n);
 try{Marshal.Copy(data,i,ptr,n);
 string path=ShellName(ptr,0x80028000),name=ShellName(ptr,0);
 if(string.IsNullOrEmpty(path))return null;
 byte[] bytes=new byte[n];Array.Copy(data,i,bytes,0,n);list.Add(new Choice{name=name,id=path,item=bytes});
 }finally{Marshal.FreeCoTaskMem(ptr);}i=end;
 }return list;
 }
 bool SyncPins(bool forceMirror=false){
 try{using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Taskband")){
 var data=(byte[])k.GetValue("Favorites");var key=data;if(data==null)return false;
 if(!forceMirror&&signature!=null&&key.Length==signature.Length){int j=0;while(j<key.Length&&key[j]==signature[j])j++;if(j==key.Length)return true;}
 var next=ReadPins(data);if(next==null)return false;
 signature=key;if(follow||forceMirror)pins=next;else MergePins(next);TrimRecent();z=new float[Math.Max(40,Count)];
 foreach(var img in art.Values)img.Dispose();art.Clear();
 if(Visible)UpdateBar();return true;}}catch{return false;}
 }
 void SwitchPins(){
 if(follow){follow=false;signature=null;pins=manual;UpdateBar();}
 else if(!(follow=SyncPins(true))){MessageBox.Show("Windows pins are unavailable. Your manual layout is still active.");return;}
 SavePins();
 }

 Island owner;
 List<Choice> apps=new List<Choice>(),pins=new List<Choice>();
 Dictionary<string,Bitmap> art=new Dictionary<string,Bitmap>();
 List<RectangleF> slots=new List<RectangleF>();
 Timer animation=new Timer(),monitor=new Timer();
 int pitch=66,over=-1,pressed=-1,bouncing=-1;
 float[] z=new float[40];
 double bounce;
 bool menuOpen,smart=true;
 public bool disabled;
 const string BH="Blackhole",Add="Pin an app";
 [StructLayout(LayoutKind.Sequential,Pack=1)]struct Blend{public byte op,flags,alpha,format;}
 [DllImport("user32.dll")]static extern bool UpdateLayeredWindow(IntPtr w,IntPtr dc,ref Point dest,ref Size size,IntPtr mem,ref Point src,uint key,ref Blend blend,uint flags);
 [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr w);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr w,out NativeRect r);
 struct NativeRect{public int x,y,right,bottom;}
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.ExStyle|=0x80000|0x80|0x08000000;return cp;}}
 protected override bool ShowWithoutActivation{get{return true;}}
 Screen display;public void CopyLayout(DockBar a){if(IsDisposed)return;preferred=a.preferred;smart=a.smart;follow=a.follow;ImportWindows=a.ImportWindows;showRecent=a.showRecent;signature=a.signature;manual=a.manual;pins=a.pins;recent=a.recent;windows=a.windows;apps=a.apps;running=a.running;UpdateBar(false);} public DockBar(Island parent,bool demo=false,Screen screen=null){display=screen;
 owner=parent;Text="Blackhole Dock";ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
 FormBorderStyle=FormBorderStyle.None;TopMost=true;Cursor=Cursors.Hand;
 apps=Catalog();
 Defaults();
 if(!demo&&File.Exists(owner.DockFile)){
 string[] entries=File.ReadAllLines(owner.DockFile);
 if(entries.Length>0&&entries[0].StartsWith("dock1 ")){
 foreach(string token in entries[0].Split(' ')){int size;if(token.StartsWith("size=")&&int.TryParse(token.Substring(5),out size))preferred=Math.Max(32,Math.Min(82,size));}ImportWindows=!entries[0].Contains("noimport");showRecent=!entries[0].Contains("norecent");follow=entries[0].Contains("follow");disabled=entries[0].Contains("hidden");smart=!entries[0].Contains("always");pins.Clear();
 for(int i=1;i<entries.Length&&pins.Count<18;i++){
 var c=apps.Find(a=>a.id==entries[i]);if(c==null&&entries[i].StartsWith("web:"))c=Web(entries[i].Substring(4));
 if(c!=null&&!pins.Exists(a=>a.id==c.id))pins.Add(c);
 }}}
 demoMode=demo;manual=pins;if(!demo){if((follow||ImportWindows)&&!SyncPins())signature=null;LoadRecent();}animation.Interval=16;animation.Tick+=delegate{Step();};
 monitor.Interval=300;monitor.Tick+=delegate{if(Visible){if(display==null&&++poll>=4){poll=0;RefreshRunning();}if(paintAccent!=owner.pref[0]){paintAccent=owner.pref[0];if(tucked)HideLayer();else Render();}if(display==null&&!resizing&&!menuOpen&&pressed<0&&showRecent)Track();if(display==null&&!resizing&&(follow||ImportWindows)&&!menuOpen&&pressed<0&&++ticks>=6){ticks=0;SyncPins();}Place();}};
 VisibleChanged+=delegate{monitor.Enabled=Visible;if(!Visible){animation.Stop();FreeFrame();}};
 }
 static Choice Web(string site){
 Choice c=Website(site);if(c==null)return null;
 string h=new Uri(c.id.Substring(4)).Host;
 c.name=h=="web.whatsapp.com"?"WhatsApp":h=="www.youtube.com"?"YouTube":h=="www.instagram.com"?"Instagram":h=="www.netflix.com"?"Netflix":h;return c;
 }
 void Defaults(){
 pins.Clear();
 foreach(string name in new[]{"File Explorer","Microsoft Edge","ChatGPT","Outlook","web.whatsapp.com","www.youtube.com","www.instagram.com","www.netflix.com","Notepad","Microsoft Store","Settings"}){
 var c=apps.Find(a=>a.name==name);if(c==null&&name.Contains("."))c=Web(name);if(c!=null)pins.Add(c);
 }}
 public void SavePins(){owner.Share(this);
 try{Directory.CreateDirectory(Path.GetDirectoryName(owner.DockFile));var lines=new List<string>{"dock1 "+(Visible?"shown":"hidden")+(smart?" smart":" always")};
 lines[0]+=" size="+preferred;if(!showRecent)lines[0]+=" norecent";if(follow)lines[0]+=" follow";if(!ImportWindows)lines[0]+=" noimport";foreach(var a in manual)if(!(a.item is byte[]))lines.Add(a.id);
 File.WriteAllLines(owner.DockFile,lines);}catch(Exception e){MessageBox.Show(e.Message);}
 }
 static GraphicsPath Round(float x,float y,float w,float h,float r){
 var p=new GraphicsPath();float d=r*2;
 p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
 }
 static Color Hex(string code){return ColorTranslator.FromHtml("#"+code);}
 static string KeyName(string name){
 string n=name.ToLowerInvariant().Replace("microsoft ","").Replace("windows ","").Replace("www.","").Replace("google ","");
 if(n.EndsWith(".com"))n=n.Substring(0,n.Length-4);
 if(n.Contains("whatsapp"))return "whatsapp";
 if(n.Contains("youtube"))return "youtube";
 if(n.Contains("instagram"))return "instagram";
 if(n.Contains("netflix"))return "netflix";
 if(n.Contains("spotify"))return "spotify";
 if(n.Contains("telegram"))return "telegram";
 if(n.Contains("discord"))return "discord";
 if(n.Contains("outlook"))return "outlook";
 if(n.Contains("gmail"))return "gmail";
 if(n.Contains("tiktok"))return "tiktok";
 return n.Length==0?"app":n;
 }
 static string Tone(string k){
 switch(k){
 case "file explorer":case "sticky notes":case "snapchat":case "firefox":case "blackhole":return "FFAC4C";
 case "word":case "facebook":case "outlook":case "onedrive":case "telegram":case "zoom":case "linkedin":return "509DFF";
 case "edge":case "store":case "skype":case "visual studio code":case "weather":return "36DFFF";
 case "chatgpt":case "copilot":case "notepad":case "to do":return "65F1D2";
 case "excel":case "whatsapp":case "spotify":case "xbox":case "android studio":return "47EA87";
 case "youtube":case "netflix":case "gmail":case "powerpoint":case "anydesk":return "FF524F";
 case "instagram":case "tiktok":case "onenote":case "photos":case "paint":return "FF62BB";
 case "teams":case "discord":case "twitch":case "clipchamp":return "A490FF";
 case "settings":case "camera":case "clock":case "calculator":case "terminal":case "github desktop":return "C8D6FA";
 default:return "B798FF";
 }}
 static Bitmap IconFor(string name){
 var b=new Bitmap(192,192,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
 string k=KeyName(name);Color hue=Hex(Tone(k));
 using(Graphics g=Graphics.FromImage(b)){
 g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(1.92f,1.92f);
 using(var tile=Round(3,3,94,94,25))
 using(var gradient=new LinearGradientBrush(new Point(20,0),new Point(68,100),Hex("27253B"),Hex("070812")))
 using(var rim=new Pen(Color.FromArgb(160,hue),1.7f)){
 g.FillPath(gradient,tile);g.SetClip(tile);
 for(int r=62;r>0;r-=2)using(var glow=new SolidBrush(Color.FromArgb(5,hue)))g.FillEllipse(glow,51-r,88-r,r*2,r*2);
 var rand=new Random(49);for(int i=0;i<30;i++){
 int x=rand.Next(6,95),y=rand.Next(7,93);if(x<19||x>81||y<17||y>83)g.FillEllipse(Brushes.LightGray,x,y,1.4f,1.4f);}
 g.ResetClip();g.DrawPath(rim,tile);
 }
 using(var a=new SolidBrush(hue))using(var p=new Pen(hue,5))using(var white=new Pen(Color.White,4))using(var dark=new Pen(Hex("121220"),4)){
 p.StartCap=p.EndCap=white.StartCap=white.EndCap=LineCap.Round;
 string glyph="",initial="";
 switch(k){
 case "blackhole":
 g.TranslateTransform(50,50);g.RotateTransform(-17);
 for(int r=40;r>=20;r--)using(var pen=new Pen(Color.FromArgb((40-r)*7,hue),2))g.DrawEllipse(pen,-r,-r,r*2,r*2);
 g.FillEllipse(Brushes.Black,-24,-24,48,48);g.DrawEllipse(white,-24,-24,48,48);g.DrawArc(p,-45,-8,90,16,170,200);g.DrawArc(white,-44,-7,88,14,0,180);break;
 case "file explorer":
 using(var f=Round(17,30,66,45,7))g.FillPath(a,f);
 using(var f=Round(17,24,30,19,5))g.FillPath(a,f);
 using(var f=Round(18,38,64,37,6))using(var gold=new LinearGradientBrush(new Point(0,38),new Point(0,75),Hex("FFF1B9"),hue))g.FillPath(gold,f);
 g.DrawArc(dark,37,43,26,19,15,150);break;
 case "edge":case "chrome":case "firefox":
 if(k=="chrome"){g.DrawArc(Pens.White,19,19,62,62,0,360);using(var cp=new Pen(Color.Coral,12)) {g.DrawArc(cp,23,23,54,54,193,120);cp.Color=Color.Gold;g.DrawArc(cp,23,23,54,54,313,120);cp.Color=Color.MediumSpringGreen;g.DrawArc(cp,23,23,54,54,73,120);}g.FillEllipse(a,35,35,30,30);break;}
 using(var wave=new Pen(hue,11))g.DrawArc(wave,22,22,56,56,32,300);
 g.DrawBezier(white,19,53,34,17,67,34,58,50);g.DrawBezier(p,58,50,37,69,68,76,78,58);break;
 case "chatgpt":
 g.TranslateTransform(50,50);for(int i=0;i<6;i++){g.RotateTransform(60);g.DrawArc(p,-14,-32,32,39,155,237);g.DrawLine(white,14,-20,14,7);}break;
 case "youtube":
 using(var f=Round(15,27,70,46,13))g.FillPath(a,f);
 g.FillPolygon(Brushes.White,new[]{new Point(43,37),new Point(65,50),new Point(43,63)});break;
 case "whatsapp":
 g.DrawArc(p,20,19,60,60,140,331);g.DrawLines(p,new[]{new Point(27,68),new Point(21,80),new Point(38,76)});
 using(var phone=new Pen(Color.White,8)){phone.StartCap=phone.EndCap=LineCap.Round;g.DrawBezier(phone,37,37,30,42,55,68,62,60);g.DrawLine(phone,37,37,41,43);g.DrawLine(phone,56,56,62,60);}break;
 case "instagram":
 using(var f=Round(21,21,58,58,17))using(var gr=new LinearGradientBrush(new Point(26,78),new Point(76,19),Hex("FFB83B"),Hex("D856FF")))using(var pen=new Pen(gr,7))g.DrawPath(pen,f);
 g.DrawEllipse(white,36,36,28,28);g.FillEllipse(Brushes.White,64,29,7,7);break;
 case "store":
 using(var f=Round(22,34,56,45,7))g.FillPath(a,f);
 g.DrawArc(white,37,20,26,28,180,180);
 for(int i=0;i<4;i++)g.FillRectangle(Brushes.MidnightBlue,38+13*(i%2),44+13*(i/2),11,11);break;
 case "outlook":case "gmail":case "mail":
 using(var f=Round(18,28,64,45,7))g.FillPath(a,f);g.DrawLines(white,new[]{new Point(21,34),new Point(50,55),new Point(79,34)});break;
 case "notepad":case "sticky notes":
 using(var f=Round(27,20,46,61,6))g.FillPath(Brushes.WhiteSmoke,f);
 for(int i=0;i<3;i++)g.DrawLine(dark,36,41+11*i,i==2?53:64,41+11*i);
 for(int i=0;i<4;i++)g.DrawLine(p,34+10*i,18,34+10*i,27);break;
 case "spotify":for(int i=0;i<3;i++)g.DrawArc(p,19+i*3,30+i*12,64-i*6,32,215,117);break;
 case "zoom":using(var cam=Round(16,32,44,36,10))g.FillPath(a,cam);g.FillPolygon(Brushes.White,new[]{new Point(65,42),new Point(82,32),new Point(82,68),new Point(65,58)});break;
 case "twitch":g.DrawPolygon(p,new[]{new Point(23,22),new Point(79,22),new Point(79,55),new Point(64,69),new Point(49,69),new Point(36,80),new Point(36,69),new Point(23,69)});g.DrawLine(white,45,36,45,52);g.DrawLine(white,62,36,62,52);break;
 case "snapchat":using(var ghost=new GraphicsPath()){ghost.AddBezier(32,47,26,9,74,9,68,47);ghost.AddBezier(68,47,67,59,82,64,82,65);ghost.AddLines(new[]{new Point(82,65),new Point(69,70),new Point(67,75),new Point(60,74),new Point(50,79),new Point(40,74),new Point(33,75),new Point(31,70),new Point(18,65)});ghost.AddBezier(18,65,27,61,33,53,32,47);g.FillPath(Brushes.White,ghost);g.DrawPath(p,ghost);}break;
 case "xbox":g.FillEllipse(a,18,18,64,64);using(var cross=new Pen(Brushes.Black,7)){g.DrawBezier(cross,24,72,34,48,56,27,69,23);g.DrawBezier(cross,31,23,47,27,66,48,76,72);}break;
 case "telegram":g.FillPolygon(a,new[]{new Point(14,46),new Point(82,20),new Point(69,79),new Point(43,60),new Point(68,32),new Point(36,54)});break;
 case "discord":g.FillEllipse(a,18,28,64,44);g.FillEllipse(Brushes.Black,33,44,10,13);g.FillEllipse(Brushes.Black,57,44,10,13);g.DrawArc(white,30,55,40,22,40,100);break;
 case "settings":glyph="\uE713";break;case "calculator":glyph="\uE8EF";break;case "camera":glyph="\uE722";break;case "clock":g.DrawEllipse(p,20,20,60,60);g.DrawLines(white,new[]{new Point(50,30),new Point(50,50),new Point(66,59)});break;
 case "photos":glyph="\uEB9F";break;case "paint":glyph="\uE790";break;case "snipping tool":glyph="\uE8C6";break;case "weather":glyph="\uE706";break;
 case "media player":glyph="\uE768";break;case "terminal":case "command prompt":case "powershell":initial=">_";break;
 case "onedrive":glyph="\uE753";break;case "to do":glyph="\uE73E";break;case "phone link":glyph="\uE8EA";break;
 case "pin an app":glyph="\uE710";break;case "tiktok":using(var music=new Pen(Color.Cyan,8)){g.DrawLine(music,52,22,52,63);g.DrawArc(music,50,2,48,42,96,74);g.DrawEllipse(music,29,50,23,23);g.TranslateTransform(4,3);music.Color=hue;g.DrawLine(music,52,22,52,63);g.DrawArc(music,50,2,48,42,96,74);g.DrawEllipse(music,29,50,23,23);}break;
 case "facebook":initial="f";break;case "linkedin":initial="in";break;case "visual studio code":initial="<>";break;case "netflix":initial="N";break;
 default:initial=name.Length==0?"?":k.Substring(0,Math.Min(k.Length,1)).ToUpperInvariant();break;
 }
 if(glyph!=""||initial!=""){
 using(var font=new Font(glyph!=""?"Segoe MDL2 Assets":"Segoe UI",glyph!=""?53:initial.Length>1?35:54,glyph!=""?FontStyle.Regular:FontStyle.Bold,GraphicsUnit.Pixel))
 using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
 g.DrawString(glyph!=""?glyph:initial,font,a,new RectangleF(0,0,100,98),fmt);}
 }}
 return b;
 }
Bitmap Art(string name){Bitmap icon;if(!art.TryGetValue(name,out icon)){icon=IconFor(name);art[name]=icon;}return icon;}
 int Count{get{return pins.Count+recent.Count+1;}}
 string Label(int i){return At(i).name;}
 int Index(Point pt){for(int i=0;i<slots.Count;i++)if(slots[i].Contains(pt))return i;return -1;}
 Bitmap DrawBar(Bitmap reuse=null){
 var b=reuse??new Bitmap(Width,Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
 using(Graphics g=Graphics.FromImage(b)){
 g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
 if(reuse!=null)g.Clear(Color.Transparent);float total=38;
 for(int i=1;i<Count;i++)total+=pitch*(1+.44f*z[i]);
 float x=(Width-total)/2,y=Height-pitch-22;
 using(var back=Round(x,y,total,pitch+14,Math.Min(26,pitch/2)))
 using(var fill=new LinearGradientBrush(new Point(0,(int)y),new Point(0,Height),Color.FromArgb(240,36,32,53),Color.FromArgb(246,10,10,18)))
 using(var line=new Pen(Color.FromArgb(145,181,157,208),1.4f)){
 g.FillPath(fill,back);g.DrawPath(line,back);}
 slots.Clear();x+=10;slots.Add(new RectangleF(x-4,y,0,0));
 for(int i=1;i<Count;i++){
 if(i==pins.Count+1){Divider(g,x,y);x+=18;}
 float size=pitch*(.9f+.44f*z[i]),left=x+pitch*.05f;
 float top=Height-16-size-9*z[i]-(i==bouncing?(float)(13*Math.Sin(bounce*Math.PI)):0);
 if(!dragging||i!=pressed)g.DrawImage(DockImage(At(i)),left,top,size,size);if((!dragging||i!=pressed)&&running.Contains(At(i).id)){float len=Math.Max(10,pitch*.28f);using(var mark=Round(left+(size-len)/2,Height-13,len,3,1.5f))using(var ink=new SolidBrush(Selected))g.FillPath(ink,mark);}
 slots.Add(new RectangleF(x,top,size+.1f*pitch,Height-top-9));x+=size+.1f*pitch;
 }
 if(recent.Count==0){Divider(g,x,y);x+=18;}if(dragging&&!outside&&drop>=0&&drop<=pins.Count){var r=slots[drop];g.FillRectangle(Brushes.Aquamarine,r.Right+2,y+12,3,pitch-10);}if(over>0&&over<Count){
 var slot=slots[over];string name=Label(over)+(over>pins.Count?"  ·  Recent":"");
 using(var font=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel)){
 float w=Math.Min(Width-12,g.MeasureString(name,font).Width+22),l=Math.Min(Width-w-4,Math.Max(4,slot.Left+slot.Width/2-w/2)),t=slot.Top-36;
 using(var bg=Round(l,t,w,29,12))using(var color=new SolidBrush(Color.FromArgb(247,25,23,37)))
 using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter}){
 g.FillPath(color,bg);g.DrawString(name,font,Brushes.White,new RectangleF(l+6,t,w-12,29),fmt);}
 }}
 }
 return b;
 }
 public void Example(){
 pitch=64;Size=new Size(Count*pitch+170,184);over=3;z[3]=1;z[2]=z[4]=.36f;
 using(var frame=DrawBar())using(var pic=new Bitmap(Width,Height+340))using(var g=Graphics.FromImage(pic)){
 g.Clear(Hex("0E0D18"));g.DrawImageUnscaled(frame,0,0);
 string[] examples={"Calculator","Clock","Camera","Paint","Photos","Snipping Tool","Terminal","OneDrive","Microsoft To Do","Weather","Media Player","Phone Link","Word","Excel","PowerPoint","Microsoft Teams","OneNote","Google Chrome","Firefox","Spotify","Discord","Telegram","Gmail","TikTok","LinkedIn","Visual Studio Code","Facebook","Snapchat","Zoom","Twitch"};
 using(var font=new Font("Segoe UI",12,GraphicsUnit.Pixel))using(var fmt=new StringFormat{Alignment=StringAlignment.Center}){
 for(int i=0;i<examples.Length;i++){int x=Width/2-465+(i%10)*93,y=Height+22+(i/10)*104;
 g.DrawImage(Art(examples[i]),x+15,y,64,64);g.DrawString(examples[i].Replace("Microsoft ","").Replace("Visual Studio Code","VS Code"),font,Brushes.White,new RectangleF(x-2,y+66,97,34),fmt);}
 }
 pic.Save("outputs/DockPreview.png",System.Drawing.Imaging.ImageFormat.Png);
 File.WriteAllText("work/docktest.txt","Pins: "+pins.Count+" / icons: "+art.Count+" / installed apps: "+apps.Count);
 }}
 
 delegate bool EachWindow(IntPtr h,IntPtr data);
 [DllImport("user32.dll")]static extern bool EnumWindows(EachWindow fn,IntPtr data);
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,System.Text.StringBuilder s,int n);
 [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(uint access,bool inherit,int pid);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageName(IntPtr h,uint flags,System.Text.StringBuilder path,ref int size);
 HashSet<string> running=new HashSet<string>();
 int poll,paintAccent=-1;
 Color Selected{get{return owner.accents[owner.pref[0]];}}
 void RefreshRunning(){
 var found=new HashSet<string>();
 var buf=new System.Text.StringBuilder(1024);
 EnumWindows(delegate(IntPtr h,IntPtr data){
 try{
 if(!IsWindowVisible(h)||h==GetShellWindow()||(GetWindowLong(h,-20)&128)!=0)return true;
 buf.Clear();if(GetWindowText(h,buf,1024)==0)return true;string title=buf.ToString();
 int pid;GetWindowThreadProcessId(h,out pid);
 IntPtr proc=OpenProcess(0x1000,false,pid);if(proc==IntPtr.Zero)return true;
 string path="",app="";
 try{int length=1024;buf.Clear();if(QueryFullProcessImageName(proc,0,buf,ref length))path=buf.ToString();
 uint n=1024;buf.Clear();if(GetApplicationUserModelId(proc,ref n,buf)==0)app=buf.ToString();}
 finally{CloseHandle(proc);}
 string exe=Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
 if(exe=="explorer"){buf.Clear();GetClassName(h,buf,1024);if(buf.ToString()!="CabinetWClass")return true;exe="file explorer";}
 if(exe=="msedge")exe="edge";if(exe=="code")exe="visual studio code";
 if(exe=="winword")exe="word";if(exe=="powerpnt")exe="powerpoint";if(exe=="olk")exe="outlook";
 Choice match;targets.TryGetValue(path,out match);
 for(int i=1;i<Count;i++){
 var c=At(i);string key=KeyName(c.name);
 if(Same(c.id,app)||Same(c.alias,app)||Same(path,c.id)||Same(exe,key)||(match!=null&&Same(match.id,c.id))||
 ((exe=="applicationframehost"||exe=="edge"||exe=="chrome"||exe=="firefox")&&(Same(title,c.name)||title.StartsWith(c.name+" - ",StringComparison.OrdinalIgnoreCase)||title.EndsWith(" - "+c.name,StringComparison.OrdinalIgnoreCase)))||
 (windows.ContainsKey(c.id)&&windows[c.id]==h))found.Add(c.id);
 }
 }catch{}return true;},IntPtr.Zero);
 if(!found.SetEquals(running)){running=found;RefreshMarks();foreach(var a in owner.extras)if(a.bar!=null){a.bar.running=running;a.bar.RefreshMarks();}}
 }
 void RefreshMarks(){if(Visible&&!tucked)Render();}
 void Place(){
 var bounds=(display??Screen.PrimaryScreen).WorkingArea;
 pitch=Math.Max(30,Math.Min(preferred,(bounds.Width-252)/Math.Max(1,Count-1)));
 var sz=new Size(Math.Max(1,Count-1)*pitch+252,210);
 IntPtr active=GetForegroundWindow();NativeRect rect;
 bool maximized=active!=Handle&&active!=owner.Handle&&GetWindowRect(active,out rect)&&rect.x<=bounds.Left&&rect.right>=bounds.Right&&(IsZoomed(active)||(rect.y<=bounds.Top&&rect.bottom>=bounds.Bottom&&active!=GetShellWindow()));
 Point cur=Cursor.Position;
 bool near=Math.Abs(cur.X-(bounds.Left+bounds.Width/2))<sz.Width/2&&cur.Y>=bounds.Bottom-(Top>=bounds.Bottom-12?12:pitch+88)&&cur.Y<=bounds.Bottom+2;
 bool shrink=smart&&maximized&&!near&&!menuOpen&&!dragging&&!resizing;
 int top=shrink?bounds.Bottom-6:bounds.Bottom-sz.Height;
 if(shrink){if(Top!=top){Location=new Point(bounds.Left+(bounds.Width-sz.Width)/2,top);HideLayer();}return;}
 if(Top!=top||Size!=sz||Left!=bounds.Left+(bounds.Width-sz.Width)/2){
 Bounds=new Rectangle(bounds.Left+(bounds.Width-sz.Width)/2,top,sz.Width,sz.Height);Render();}
 }
 bool tucked;
 void HideLayer(){FreeFrame();tucked=true;animation.Stop();over=-1;Array.Clear(z,0,z.Length);
 using(var b=new Bitmap(Width,Height))using(var g=Graphics.FromImage(b)){using(var tint=new SolidBrush(Selected))g.FillRectangle(tint,Width/2-24,1,48,3);Present(b);}}
 void Present(Bitmap b){PresentOn(this,b);} static void PresentOn(Form target,Bitmap b){
 IntPtr dc=CreateCompatibleDC(IntPtr.Zero),bitmap=b.GetHbitmap(Color.FromArgb(0)),old=SelectObject(dc,bitmap);
 try{Point p=target.Location,o=Point.Empty;Size size=b.Size;var blend=new Blend{alpha=255,format=1};
 UpdateLayeredWindow(target.Handle,IntPtr.Zero,ref p,ref size,dc,ref o,0,ref blend,2);}
 finally{SelectObject(dc,old);DeleteObject(bitmap);DeleteDC(dc);}
 }
 Bitmap frameBuffer;void FreeFrame(){if(frameBuffer!=null){frameBuffer.Dispose();frameBuffer=null;}}void Render(){if(!Visible)return;tucked=false;if(frameBuffer!=null&&frameBuffer.Size!=Size)FreeFrame();frameBuffer=DrawBar(frameBuffer);Present(frameBuffer);if(!animation.Enabled)FreeFrame();}
 public void UpdateBar(bool share=true){TrimRecent();if(share)owner.Share(this);if(art.Count>Count+6){var keep=new HashSet<string>();for(int i=1;i<Count;i++)keep.Add("app:"+At(i).id);foreach(var k in new List<string>(art.Keys))if(!keep.Contains(k)){art[k].Dispose();art.Remove(k);}}if(z.Length<Count)Array.Resize(ref z,Count+4);over=pressed=bouncing=-1;Array.Clear(z,0,z.Length);Place();if(!tucked)Render();}
 void Step(){
 if(tucked||!Visible){animation.Stop();return;}
 bool moving=false;
 for(int i=1;i<Count;i++){int d=Math.Abs(i-over);float target=over<0?0:d==0?1:d==1?.36f:d==2?.06f:0;
 if(Math.Abs(target-z[i])<.01f)z[i]=target;else{z[i]+=(target-z[i])*.32f;moving=true;}}
 if(bouncing>=0){bounce+=.07;if(bounce>=1)bouncing=-1;else moving=true;}
 if(dragging&&lift<1){lift=Math.Min(1f,lift+.14f);FloatIcon();moving=true;}Render();if(!moving){animation.Stop();FreeFrame();}
 }
 protected override void OnMouseMove(MouseEventArgs e){
 if(tucked){Place();return;}if(resizing){preferred=Math.Max(32,Math.Min(82,initialSize+(initialY-Cursor.Position.Y)/2));Place();Render();return;}Cursor=grip.Contains(e.Location)?Cursors.SizeNS:Cursors.Hand;
 if(!follow&&pressed>0&&e.Button==MouseButtons.Left&&(dragging||Math.Abs(e.X-start.X)>5||Math.Abs(e.Y-start.Y)>5)){
 dragging=true;Capture=true;outside=e.Y<Height-pitch-85;FloatIcon();animation.Start();drop=0;
 for(int j=1;j<=pins.Count;j++)if(e.X>slots[j].Left+slots[j].Width/2)drop=j;
 over=-1;Render();return;}
 int i=Index(e.Location);if(i!=over){over=i;animation.Start();}}
 protected override void OnMouseLeave(EventArgs e){over=-1;if(!tucked)animation.Start();}
 protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left&&grip.Contains(e.Location)){resizing=true;initialY=Cursor.Position.Y;initialSize=pitch;Capture=true;over=-1;Render();return;}netDown=false;pressed=Index(e.Location);start=e.Location;}
 protected override void OnMouseUp(MouseEventArgs e){
 if(resizing){resizing=false;SavePins();Render();return;}if(netDown&&e.Button==MouseButtons.Left){netDown=false;if(network.Contains(e.Location))Networks();return;}int i=Index(e.Location),from=pressed;pressed=-1;
 if(tucked)return;
 if(dragging){
 EndFloat();int pos=drop;drop=-1;
 if(from>0&&from<Count&&!follow){
 if(e.Y<Height-pitch-85){if(from<=pins.Count){pins.RemoveAt(from-1);SavePins();}else {recent.RemoveAt(from-pins.Count-1);StoreRecent();}}
 else if(from>pins.Count){if(e.X<slots[pins.Count+1].Left+pitch/2)Keep(At(from),pos);}
 else MovePin(from-1,pos>=from?pos-1:pos);
 }UpdateBar();return;}
 if(e.Button==MouseButtons.Right){MenuFor(i,e.Location);return;}
 if(e.Button!=MouseButtons.Left||from!=i||i<0)return;
 bouncing=i;bounce=0;animation.Start();
 
 Launch(At(i));
 }
 void Launch(Choice c){if(!(c.item is byte[])&&!c.id.StartsWith("web:"))Remember(c);if(FocusApp(c))return;if(c.item is byte[]){OpenPin(c);return;}
 if(c.item==null){Visit(c.id);return;}
 if(!LaunchChoice(c)&&!LaunchRegistered(c.id))MessageBox.Show("Could not open "+c.name+". Try unpinning and adding it again.");
 }
 void Choose(bool pin){
 menuOpen=true;try{
 apps=Catalog();bool unused;
 var chosen=owner.PickApp(apps,pin?"Pin to dock":"All apps",false,out unused);
 if(chosen==null)return;
 if(!pin){Launch(chosen);return;}
 if(pins.Exists(a=>a.id==chosen.id))return;
 if(pins.Count>=18){MessageBox.Show("Unpin an app to make room for another.");return;}
 pins.Add(chosen.item==null?Web(chosen.id.Substring(4)):chosen);SavePins();UpdateBar();
 }finally{menuOpen=false;}
 }
 void MovePin(int i,int j){var c=pins[i];pins.RemoveAt(i);pins.Insert(j,c);SavePins();UpdateBar();}
 void MenuFor(int i,Point pt){
 var menu=new ContextMenuStrip();menuOpen=true;
 if(i>0&&i<Count){
 menu.Items.Add("Open "+Label(i),null,delegate{Launch(At(i));});
 if(i>pins.Count){if(!follow&&!Pinned(At(i)))menu.Items.Add("Keep in Dock",null,delegate{Keep(At(i),pins.Count);});menu.Items.Add("Remove from Recents",null,delegate{recent.RemoveAt(i-pins.Count-1);StoreRecent();UpdateBar();});}else if(!follow){if(i>1)menu.Items.Add("Move left",null,delegate{MovePin(i-1,i-2);});
 if(i<pins.Count)menu.Items.Add("Move right",null,delegate{MovePin(i-1,i);});
 menu.Items.Add("Unpin",null,delegate{pins.RemoveAt(i-1);SavePins();UpdateBar();});}
 menu.Items.Add(new ToolStripSeparator());}
 menu.Items.Add("All apps",null,delegate{Choose(false);});menu.Items.Add(new ToolStripMenuItem("Show recent apps",null,delegate{showRecent=!showRecent;recent.Clear();StoreRecent();lastWindow=IntPtr.Zero;SavePins();UpdateBar();}){Checked=showRecent});if(!follow)menu.Items.Add(new ToolStripMenuItem("Include Windows pins",null,delegate{ImportWindows=!ImportWindows;signature=null;if(ImportWindows)SyncPins();else pins.RemoveAll(a=>a.item is byte[]);SavePins();UpdateBar();}){Checked=ImportWindows});menu.Items.Add(new ToolStripMenuItem("Follow Windows taskbar",null,delegate{SwitchPins();}){Checked=follow});if(!follow)menu.Items.Add("Pin an app or website",null,delegate{Choose(true);});
 menu.Items.Add((smart?"✓ ":"")+"Hide under maximized apps",null,delegate{smart=!smart;SavePins();Place();});
 menu.Items.Add("Windows taskbar settings",null,delegate{Process.Start("ms-settings:taskbar");});
 menu.Items.Add("Hide dock",null,delegate{owner.ToggleDock();});
 menu.Closed+=delegate{menuOpen=false;BeginInvoke((Action)(()=>menu.Dispose()));};
 menu.Show(this,pt,ToolStripDropDownDirection.AboveRight);
 }
 protected override void Dispose(bool disposing){if(disposing){FreeFrame();EndFloat();monitor.Dispose();animation.Dispose();foreach(var img in art.Values)img.Dispose();art.Clear();}base.Dispose(disposing);}
 }
}
















