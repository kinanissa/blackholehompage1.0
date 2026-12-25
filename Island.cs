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
 if(audio==null||retry++>=25){
 retry=0;if(devices==null)devices=(Devices)new AudioDevices();
 Device d;devices.Default(0,1,out d);object obj;Guid id=typeof(Endpoint).GUID;
 try{d.Activate(ref id,23,IntPtr.Zero,out obj);}finally{Marshal.ReleaseComObject(d);}
 var next=(Endpoint)obj;if(audio!=null)Marshal.ReleaseComObject(audio);audio=next;
 }
 float level;bool muted;audio.Level(out level);audio.Muted(out muted);
 return muted?-1:(int)Math.Round(level*100);
 }catch{audio=null;return -2;}
 }
 public static string Clock(){
 if(!ClockWindow())return "";
 return ClockDetails();
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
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
 static string ClockDetails(){
 foreach(string name in new[]{"Time","WindowsAlarms","Microsoft.WindowsAlarms"}){
 foreach(Process p in Process.GetProcessesByName(name))using(p){
 if(p.MainWindowHandle==IntPtr.Zero)continue;
 var root=AutomationElement.FromHandle(p.MainWindowHandle);
 var buttons=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
 bool running=false;
 foreach(AutomationElement b in buttons)if((b.Current.Name+" "+b.Current.AutomationId).ToLowerInvariant().Contains("pause"))running=true;
 if(!running)continue;
 var texts=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text));
 foreach(AutomationElement el in texts){
 string text=el.Current.Name.Trim();
 if(System.Text.RegularExpressions.Regex.IsMatch(text,@"^\d{1,2}:\d{2}:\d{2}$"))return text;
 }
 }}return "";
 }
}

class Horizon : Form {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] static extern void keybd_event(byte key,byte scan,int flags,UIntPtr extra);
 public static void Key(byte k){keybd_event(k,0,0,UIntPtr.Zero); keybd_event(k,0,2,UIntPtr.Zero);}
 [STAThread] static void Main(string[] args){
 SetProcessDPIAware();Application.EnableVisualStyles();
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
class Island:Form,IMessageFilter {
 bool settings,video,busy;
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
 using(var dialog=new Form{Text=from==""?"Choose an app":("Open with — "+from),ClientSize=new Size(436,430),StartPosition=FormStartPosition.CenterScreen,TopMost=true,FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,Font=Font}){
 var input=new TextBox{Left=16,Top=40,Width=404};
 var list=new ListBox{Left=16,Top=76,Width=404,Height=250};
 var save=new CheckBox{Left=16,Top=333,Width=405,Text=byTitle?"Remember for this notification title":"Remember for this sender",Enabled=from!=""};
 var open=new Button{Text="Open",Left=310,Top=375,Width=110,Height=38,DialogResult=DialogResult.OK,Enabled=false};
 var cancel=new Button{Text="Cancel",Left=185,Top=375,Width=110,Height=38,DialogResult=DialogResult.Cancel};
 dialog.Controls.AddRange(new Control[]{new Label{Left=16,Top=12,Width=400,Text="Search apps or enter a website domain"},input,list,save,open,cancel});
 list.SelectedIndexChanged+=delegate{open.Enabled=list.SelectedItem!=null;};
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
 protected override void OnFormClosed(FormClosedEventArgs e){StopLight();KeysOff();base.OnFormClosed(e);}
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
 try{countdown=await System.Threading.Tasks.Task.Run(()=>Activity.Clock());}catch{countdown="";}finally{reading=false;}
 }
 void ReadVolume(){
 int next=system.Volume();
 if(next==-2)return;
 if(volume!=-2&&volume!=next)showUntil=DateTime.UtcNow.AddSeconds(2);
 volume=next;
 }
 string status="";
 public Island(bool preview){
  if(!preview)try{var lines=File.ReadAllLines(file); for(int i=0;i<Math.Min(6,lines.Length);i++){int n;if(int.TryParse(lines[i],out n)&&n>=0&&n<options[i].Length)pref[i]=n;}}catch(IOException){}
  ApplyPrefs();FormBorderStyle=FormBorderStyle.None;BackColor=Color.FromArgb(14,15,21);DoubleBuffered=true;
  Text="Blackhole Island";StartPosition=FormStartPosition.Manual;
  Font=new Font("Segoe UI",15,GraphicsUnit.Pixel);ForeColor=Color.White;Cursor=Cursors.Hand;
  Size=new Size(260,42);LayoutPill();
  if(!preview)Shown+=delegate{RestoreKeys();RestoreLight();try{var saved=File.ReadAllLines(file);privateMode=saved.Length>7&&saved[7]=="private";enabled=saved.Length>6&&saved[6]=="on"&&UserNotificationListener.Current.GetAccessStatus()==UserNotificationListenerAccessStatus.Allowed;}catch{};};
  tick.Interval=120;tick.Tick+=delegate{
   long now=uptime.ElapsedMilliseconds;
   if(brightMode&&now>=lightDue){lightDue=now+(brightFailed?30000:lightWatcher==null?700:20000);UpdateLight(0);} if(now>=volDue){volDue=now+110;ReadVolume();}
   if(now>=clockDue){clockDue=now+(countdown==""?4500:950);ReadClock();}
   if(now>=bannerDue){bannerDue=now+900;ReadBanner();}
   if(now>=videoDue){videoDue=now+(video?550:1200);CheckVideo();}
   int target=banner&&!privateMode?108:expanded?(settings?302:video?171:93):42;
   if(Height!=target){int delta=target-Height;Height+=Math.Sign(delta)*Math.Min(Math.Abs(delta),Math.Abs(delta)/4+2);Width=260+Math.Min(146,(Height-42)*3);LayoutPill();}
   tick.Interval=Height==target?120:24;
   string next=Header();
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
   Region old=Region;Region=new Region(path);if(old!=null)old.Dispose();
  }Invalidate();
 }
 string Header(){
  PowerStatus power=SystemInformation.PowerStatus;
  float b=power.BatteryLifePercent;
  string battery=(power.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery)!=0 || b>1 || b<0?"PC":Math.Round(100*b)+"%";
  if(DateTime.UtcNow<lightUntil&&lightUntil>showUntil)return brightFailed?"Light unavailable":"Brightness   "+bright+"%"; if(DateTime.UtcNow<showUntil)return volume==-1?"Sound muted":"Volume   "+volume+"%";
  if(banner)return "New notification";
  string time=DateTime.Now.ToString(pref[3]==0?"HH:mm":"h:mm tt");
  if(countdown!="")return time+"   "+countdown;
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
   g.DrawString(settings&&!banner&&DateTime.UtcNow>=lightUntil?"Personalize":status,bold,Brushes.White,19,11);
   g.DrawString(expanded?"Collapse  −":"Open  +",small,accent,Width-86,13);
   if(Width<400)return;
   for(int i=offset;i<9;i++){
    int x=13+i%3*128,y=43+(i-offset)/3*39;
    bool primary=i==(settings?8:offset+1);
    using(GraphicsPath path=new GraphicsPath()){
     path.AddArc(x,y,20,20,180,90);path.AddArc(x+103,y,20,20,270,90);path.AddArc(x+103,y+14,20,20,0,90);path.AddArc(x,y+14,20,20,90,90);path.CloseFigure();
     using(Brush fill=new SolidBrush(hover==i?Color.FromArgb(63,65,83):Color.FromArgb(34,36,47)))g.FillPath(primary?accent:fill,path);
    }
    g.DrawString(buttons[i],settings?small:Font,primary?Brushes.Black:i==8?Brushes.LightSalmon:i==9||i==7?accent:Brushes.White,new Rectangle(x,y,123,34),fmt);
   }
   if(settings)g.DrawString(privateMode?"Notification text: hidden   ·   Click to show":"Notification text: visible   ·   Click to hide",small,accent,new Rectangle(4,197,398,34),fmt);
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
  if(settings&&expanded&&e.Y>=231){if(e.Y<259)SwitchLight();return;}if(settings&&expanded&&e.Y>=197){privateMode=!privateMode;Save();return;}
  if(e.Y<42&&banner&&e.X<165&&!settings&&DateTime.UtcNow>=showUntil){OpenSender();return;}
  if(e.Y<42){tick.Interval=16;expanded=!expanded;settings=false;Invalidate();return;}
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


