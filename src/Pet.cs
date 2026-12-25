using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;
using System.Diagnostics;
using System.Collections.Generic;


// Only the yarn receives input. The cat stays click-through.
sealed class YarnWindow : Form {
 public Point Center;
 public int Radius;
 public bool Held, Dragging;
 public Action Tap;
 Point anchor;
 public YarnWindow(){
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
  StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(-500,-500,1,1);
  Cursor=Cursors.Hand;
 }
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x8080080;return p;}}
 public bool Hit(Point p){
  long dx=p.X-Center.X,dy=p.Y-Center.Y;
  return Visible&&dx*dx+dy*dy<=Radius*Radius;
 }
 protected override void WndProc(ref Message msg){
  if(msg.Msg==0x84&&!Capture&&!Hit(System.Windows.Forms.Cursor.Position)){
   msg.Result=new IntPtr(-1);return;
  }
  if(msg.Msg==0x21){msg.Result=new IntPtr(3);return;}
  base.WndProc(ref msg);
 }
 public void BeginGrab(Point at){
  if(!Hit(at))return;
  anchor=at;Held=true;Dragging=false;
 }
 public void Track(Point point){
  if(Held&&(Math.Abs(point.X-anchor.X)>5||Math.Abs(point.Y-anchor.Y)>5))Dragging=true;
 }
 public void ReleaseBall(){
  Held=Dragging=false;
  if(Capture)Capture=false;
 }
 protected override void OnMouseDown(MouseEventArgs e){
  base.OnMouseDown(e);
  if(e.Button!=MouseButtons.Left)return;
  BeginGrab(PointToScreen(e.Location));Capture=Held;
 }
 protected override void OnMouseUp(MouseEventArgs e){
  bool tap=Held&&!Dragging&&e.Button==MouseButtons.Left;
  if(e.Button==MouseButtons.Left)ReleaseBall();
  base.OnMouseUp(e);
  if(tap&&Tap!=null)Tap();
 }
 protected override void OnMouseCaptureChanged(EventArgs e){
  if(!Capture)Held=Dragging=false;
  base.OnMouseCaptureChanged(e);
 }
}

class Pet : Form {
 readonly YarnWindow yarn=new YarnWindow();
 bool showYarn=true, muted,settingsDirty,audioReady,audioSignal;
 int resetId,volumePercent=40,sounds=63;
 readonly string settingsFile=Environment.GetEnvironmentVariable("CATCURSOR_SETTINGS");
 readonly ToolStripMenuItem soundMenu=new ToolStripMenuItem("Sound effects");
 readonly ToolStripMenuItem audioStatus=new ToolStripMenuItem("Loading sounds…"){Enabled=false};
 readonly ToolStripMenuItem showItem=new ToolStripMenuItem("Show yarn ball"){CheckOnClick=true};
 readonly HashSet<string> soundEvents=new HashSet<string>();
 ContextMenuStrip menu;
 void ReadSettings(){
  try{
   if(!File.Exists(settingsFile))return;
   var lines=File.ReadAllLines(settingsFile);
   if(lines.Length!=5||lines[0]!="[CatCursor]")return;
   int n;
   if(int.TryParse(lines[1],out n)&&n>=0&&n<=100)volumePercent=n;
   if(int.TryParse(lines[2],out n)&&n>=0&&n<=63)sounds=n;
   muted=lines[3]=="muted";showYarn=lines[4]!="hidden";
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void SaveSettings(){
  if(!settingsDirty||string.IsNullOrEmpty(settingsFile))return;
  try{
   if(File.Exists(settingsFile)){
    using(var reader=File.OpenText(settingsFile))if(reader.ReadLine()!="[CatCursor]")throw new IOException();
   }
   File.WriteAllLines(settingsFile,new[]{"[CatCursor]",volumePercent.ToString(),sounds.ToString(),muted?"muted":"enabled",showYarn?"visible":"hidden"});
   settingsDirty=false;
  }catch(Exception){if(!test)tray.ShowBalloonTip(3000,"Cat Cursor","Could not save CatCursor.ini. Changes apply for this session.",ToolTipIcon.Info);}
 }
 void AddOptions(){
  ReadSettings();
  yarn.Tap=delegate{Act("pawLeft");};
  showItem.Checked=showYarn;
  showItem.CheckedChanged+=delegate{
   showYarn=showItem.Checked;settingsDirty=true;
   if(!showYarn){yarn.ReleaseBall();yarn.Hide();}
  };
  menu.Items.Add(showItem);
  menu.Items.Add("Reset yarn position",null,delegate{
   yarn.ReleaseBall();showItem.Checked=true;resetId++;yarn.Hide();
  });
  menu.Items.Add(soundMenu);
  soundMenu.DropDownItems.Add(audioStatus);
  var mute=new ToolStripMenuItem("Mute all"){Checked=muted,CheckOnClick=true};
  mute.CheckedChanged+=delegate{muted=mute.Checked;settingsDirty=true;if(web!=null)web.IsMuted=muted||paused||test;};
  soundMenu.DropDownItems.Add(mute);
  var label=new ToolStripMenuItem("Volume: "+volumePercent+"%"){Enabled=false};
  var slider=new TrackBar{Minimum=0,Maximum=100,Value=volumePercent,TickFrequency=10,Width=190,Height=34,AutoSize=false};
  slider.ValueChanged+=delegate{volumePercent=slider.Value;label.Text="Volume: "+volumePercent+"%";settingsDirty=true;};
  soundMenu.DropDownItems.Add(label);
  soundMenu.DropDownItems.Add(new ToolStripControlHost(slider));
  soundMenu.DropDownItems.Add(new ToolStripSeparator());
  int index=0;
  foreach(string name in new[]{"Meows","Purring","Paw taps","Yarn and stretch","Rolls and falls","Sleeping"}){
   int flag=1<<index++;
   var item=new ToolStripMenuItem(name){Checked=(sounds&flag)!=0,CheckOnClick=true};
   item.CheckedChanged+=delegate{if(item.Checked)sounds|=flag;else sounds&=~flag;settingsDirty=true;};
   soundMenu.DropDownItems.Add(item);
  }
  soundMenu.DropDownItems.Add(new ToolStripSeparator());
  soundMenu.DropDownItems.Add("Preview meow",null,delegate{Act("meow");});
  menu.Closed+=delegate{SaveSettings();};
 }

 [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr mode);
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr wnd,IntPtr dst,ref Point pos,ref Size size,IntPtr src,ref Point origin,int key,ref int blend,int flags);
 [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
 [StructLayout(LayoutKind.Sequential)] struct Device{public ushort page,usage;public int flags;public IntPtr window;}
 [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(ref Device device,int count,int size);
 [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr h,uint command,byte[] buf,ref uint size,uint header);
 readonly byte[] mouse=new byte[64];
 Point pressPoint;
 bool desktopPressed,desktopDrag;
 void StartDesktopPress(Point at){
  desktopPressed=!yarn.Held&&!yarn.Hit(at);
  desktopDrag=false;
  pressPoint=at;
  if(desktopPressed)Act("pawLeft");
 }
 void TrackDesktopPress(Point at,bool leftDown){
  if(!leftDown||yarn.Held||paused||menu.Visible){
   desktopPressed=desktopDrag=false;
   return;
  }
  if(desktopPressed&&(Math.Abs(at.X-pressPoint.X)>5||Math.Abs(at.Y-pressPoint.Y)>5))desktopDrag=true;
 }
 [DllImport("user32.dll",SetLastError=true)]
 static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window,uint command);
 static bool IsAbove(IntPtr upper,IntPtr lower){
  // Other windows may sit between these two in the desktop's z-order.
  for(int n=0;n<128&&lower!=IntPtr.Zero;n++){
   lower=GetWindow(lower,3);
   if(lower==upper)return true;
  }
  return false;
 }
 bool? lastFront;
 void ArrangeBall(bool front){
  if(!yarn.Visible||paused){lastFront=null;return;}
  if(lastFront==front&&!yarn.Held)return;
  IntPtr upper=front?yarn.Handle:Handle,lower=front?Handle:yarn.Handle;
  if(!IsAbove(upper,lower)){
   SetWindowPos(lower,upper,0,0,0,0,0x0013);
   if(!IsAbove(upper,lower))SetWindowPos(upper,new IntPtr(-1),0,0,0,0,0x0013);
  }
  bool ordered=IsAbove(upper,lower);
  if(test&&lastFront!=front)Log("Yarn "+(front?"in front":"behind")+" order verified: "+ordered);
  lastFront=ordered?(bool?)front:null;
  if(test&&!ordered)failed=true;
 }
 protected override void WndProc(ref Message msg){
  if(msg.Msg==0xff&&!paused&&!test&&menu!=null&&!menu.Visible){
   uint n=64;
   // RAWINPUTHEADER = 24 bytes on x64, followed by RAWMOUSE.
   if(GetRawInputData(msg.LParam,0x10000003,mouse,ref n,24)==48 && BitConverter.ToInt32(mouse,0)==0){
    int f=BitConverter.ToUInt16(mouse,28);
    if((f&1)!=0)StartDesktopPress(Cursor.Position);
    if((f&2)!=0)desktopPressed=desktopDrag=false;
    if((f&4)!=0)Act("pawRight");
    if((f&16)!=0)Act("pawBoth");
    if((f&0xc00)!=0)wheel-=BitConverter.ToInt16(mouse,30);
   }
  }
  base.WndProc(ref msg);
 }
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x80800A0;return p;}}
 readonly NotifyIcon tray=new NotifyIcon();
 readonly Timer timer=new Timer{Interval=10};
 readonly Queue<string> actions=new Queue<string>();
 readonly Stopwatch watch=Stopwatch.StartNew();
 readonly bool test;
 readonly string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"BrowserData");
 CoreWebView2Controller host;
 CoreWebView2 web;
 bool ready,busy,paused,loading,orange;
 readonly HashSet<string> states=new HashSet<string>();
 bool failed;
 int wheel,frames;

 readonly Volume volume=new Volume();
 long poll,sent;
 string state="";
 ToolStripMenuItem status;
 string zoom="1.16";
 void Log(string message){if(test)File.AppendAllText("test.log",watch.ElapsedMilliseconds+" "+message+Environment.NewLine);}
 void Act(string action){if(actions.Count<6)actions.Enqueue(action);}
 Pet(bool check){
  test=check;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
  StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(-500,-500,256,256);
  menu=new ContextMenuStrip();
  status=new ToolStripMenuItem("Starting…"){Enabled=false};menu.Items.Add(status);
  menu.Items.Add("Switch coat color",null,delegate{orange=!orange;});
  var sizes=new ToolStripMenuItem("Size");
  foreach(string pair in new[]{"75%|0.87","100%|1.16","125%|1.45","150%|1.74"}){
   string[] p=pair.Split('|');sizes.DropDownItems.Add(p[0],null,delegate{zoom=p[1];});
  }
  menu.Items.Add(sizes);
  var moves=new ToolStripMenuItem("Animations");
  foreach(string pair in new[]{"Idle|idle","Walk|walk","Run|run","Sit|sit","Loading|loading","Lie down|lieDown","Sleep|sleep","Wake up|wake","Left paw|pawLeft","Right paw|pawRight","Both paws|pawBoth","Spin and fall|spinFall","Purr and turn|purr360","Stretch|stretch","Meow|meow","Roll|roll"}){
   string[] p=pair.Split('|');moves.DropDownItems.Add(p[0],null,delegate{Act(p[1]);});
  }
  menu.Items.Add(moves);
  AddOptions();
  var load=new ToolStripMenuItem("Show loading animation"){CheckOnClick=true};
  load.CheckedChanged+=delegate{loading=load.Checked;};menu.Items.Add(load);
  var pause=new ToolStripMenuItem("Hide and pause"){CheckOnClick=true};
  pause.CheckedChanged+=delegate{desktopPressed=desktopDrag=false;yarn.ReleaseBall();paused=pause.Checked;Visible=!paused;
   if(paused)yarn.Hide();
   if(web!=null){web.IsMuted=paused||muted||test;if(paused)web.PostWebMessageAsString("pause");}
   if(!paused)resetId++;};menu.Items.Add(pause);
  menu.Items.Add("Reload",null,delegate{if(web!=null){yarn.ReleaseBall();yarn.Hide();ready=busy=false;web.Reload();}});
  menu.Items.Add("Cat Cursor · Bitan Paul",null,delegate{Process.Start("https://cat-cursor-xi.vercel.app/");});
  menu.Items.Add("Creator · @bitan_builds",null,delegate{Process.Start("https://x.com/bitan_builds");});
  menu.Items.Add("WebView2 licenses",null,delegate{
   MessageBox.Show(File.ReadAllText(Path.Combine(Application.StartupPath,"LICENSE.txt")),"WebView2 SDK");
   Process.Start("notepad.exe","\""+Path.Combine(Application.StartupPath,"NOTICE.txt")+"\"");
  });
  menu.Items.Add("Exit",null,delegate{Close();});
  tray.ContextMenuStrip=menu;tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);tray.Text="Cat Cursor";tray.Visible=!test;
  timer.Tick+=Tick;
  Shown+=Start;
  FormClosed+=delegate{timer.Stop();SaveSettings();yarn.Dispose();tray.Dispose();if(host!=null)host.Close();};
 }
 async void Start(object sender,EventArgs args){
  try{
   var options=new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");
   var env=await CoreWebView2Environment.CreateAsync(null,folder,options);
   if(IsDisposed)return;
   host=await env.CreateCoreWebView2ControllerAsync(Handle);
   host.IsVisible=false;host.Bounds=new Rectangle(0,0,320,320);
   web=host.CoreWebView2;web.IsMuted=muted||test||paused;
   web.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
   web.WebResourceRequested+=(s,e)=>{
    var uri=new Uri(e.Request.Uri);
    if(uri.Scheme=="http"||uri.Scheme=="https"){
     Log("Blocked external request: "+uri.Host);
     failed=true;
     e.Response=env.CreateWebResourceResponse(null,403,"Offline","");
    }
   };
   if(test){
    await web.CallDevToolsProtocolMethodAsync("Network.enable","{}");
    await web.CallDevToolsProtocolMethodAsync("Network.emulateNetworkConditions",
      "{\"offline\":true,\"latency\":0,\"downloadThroughput\":0,\"uploadThroughput\":0}");
    Log("WebView2 offline");
   }
   web.Settings.AreHostObjectsAllowed=false;
   web.NewWindowRequested+=(s,e)=>e.Handled=true;
   web.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
   web.NavigationStarting+=(s,e)=>{if(e.Uri!="about:blank"&&!e.Uri.StartsWith("data:text/html"))e.Cancel=true;};
   web.WebMessageReceived+=(s,e)=>Receive(e.TryGetWebMessageAsString());
   using(var reader=new StreamReader(typeof(Pet).Assembly.GetManifestResourceStream("view.html")))
    web.NavigateToString(reader.ReadToEnd());
   var d=new Device{page=1,usage=2,flags=256,window=Handle};
   if(!test&&!RegisterRawInputDevices(ref d,1,16))MessageBox.Show("Cat Cursor could not register mouse button input.");
   timer.Start();
  }catch(Exception ex){Log(ex.ToString());if(!test)MessageBox.Show("Check that Microsoft Edge WebView2 Runtime is installed.\n"+ex.Message);Environment.ExitCode=1;Close();}
 }
 void Tick(object source,EventArgs args){
  if(paused||!ready||busy)return;
  Point m=Cursor.Position;
  Rectangle v=SystemInformation.VirtualScreen;
  int x=m.X-v.Left+500,y=m.Y-v.Top+500;
  if(!test){
   yarn.Track(m);
   TrackDesktopPress(m,(Control.MouseButtons&MouseButtons.Left)!=0);
  }
  if(watch.ElapsedMilliseconds>=poll){
   poll=watch.ElapsedMilliseconds+250;
   if(volume.Changed()&&!test)Act("meow");
  }
  if(test){
   x=800;y=800;
   if(frames>25)x+=Math.Min(450,(frames-25)*12);
   if(frames==84)Act("pawLeft");
   if(frames==114)Act("meow");
   if(frames==48){
    yarn.BeginGrab(new Point(yarn.Center.X+yarn.Radius+60,yarn.Center.Y));
    yarn.Track(yarn.Center);if(yarn.Dragging)failed=true;
    Log("Drag outside yarn: "+yarn.Dragging);
   }
   if(frames==151){
    yarn.BeginGrab(yarn.Center);yarn.Track(new Point(yarn.Center.X+20,yarn.Center.Y));
    if(!yarn.Dragging)failed=true;Log("Drag from yarn: "+yarn.Dragging);
   }
   if(frames==185)yarn.ReleaseBall();
   if(frames==200&&(!yarn.Visible||yarn.Dragging))failed=true;
   if(frames==205)wheel=360;
   if(frames==260)Act("pawRight");
   if(frames==300)Act("pawBoth");
   if(frames==350)Act("purr360");
   if(frames==510)Act("spinFall");
   loading=frames>=740&&frames<810;
   if(frames==815)Act("sit");
   if(frames==845)Act("lieDown");
   if(frames==880)Act("sleep");
   if(frames==930)Act("wake");
   if(frames>=1020&&frames<1070){
    Point start=new Point(yarn.Center.X+yarn.Radius+80,yarn.Center.Y);
    if(frames==1020)StartDesktopPress(start);
    int delta=Math.Max(0,frames-1024)*4;
    x+=delta;
    TrackDesktopPress(new Point(start.X+delta,start.Y),frames<1060);
   }
   if(frames>=1070){
    foreach(string id in "idle walk run sit loading lieDown sleep wake pawLeft pawRight pawBoth spinFall purr360 stretch meow roll".Split(' ')){
     if(!states.Contains(id)){Log("missing "+id);failed=true;}
    }
    Log((orange?"orange":"black")+" states "+states.Count);
    if(!orange){
     orange=true;frames=0;states.Clear();state="";
     web.Reload();ready=false;return;
    }
    if(!audioReady||!audioSignal||soundEvents.Count<7)failed=true;
    Log("Audio events: "+string.Join(", ",soundEvents));
    Log("done");Environment.ExitCode=failed?2:0;Close();return;
   }
  }
  string act=actions.Count>0?actions.Dequeue():"";
  busy=true;sent=watch.ElapsedMilliseconds;
  var area=Screen.FromPoint(yarn.Visible&&!yarn.Dragging?yarn.Center:m).WorkingArea;
  web.PostWebMessageAsString(string.Join("|",x,y,zoom,orange?"orange":"black",act,wheel,loading?1:0,
   yarn.Dragging?1:desktopDrag?2:0,showYarn?1:0,resetId,area.Left-v.Left+500,area.Top-v.Top+500,area.Width,area.Height,
   muted?0:volumePercent,sounds,yarn.Hit(m)||yarn.Held?1:0,test?1:0));
  wheel=0;
 }
 void Receive(string value){
  if(value.StartsWith("info|")){
   string message=value.Substring(5);Log(message);
   if(message.StartsWith("Original samples decoded")){
    audioReady=message=="Original samples decoded 14 / running";
    audioStatus.Text=audioReady?"Original effects · Offline":"Audio paused";
   }
   if(message.StartsWith("Sound unavailable"))audioStatus.Text="Sound unavailable";
   if(message.StartsWith("Sound "))soundEvents.Add(message.Substring(6));
   if(message=="Audio signal verified")audioSignal=true;
   return;
  }
  busy=false;
  if(value=="ready"){ready=true;Log(value);return;}
  if(value.StartsWith("error|")){failed=true;Log(value);status.Text="Animation error";if(test){Environment.ExitCode=2;Close();}return;}
  var p=value.Split('|');if(p.Length!=7&&p.Length!=10)return;
  if(test){
   if(frames==168||frames==1040){
    bool ballDrag=frames==168;
    bool valid=p[5]==(ballDrag?"1":"2")&&p[0]=="stretch"&&(!ballDrag||p[4]=="0");
    Log((ballDrag?"Yarn":"Desktop")+" grip verified: "+valid);
    if(!valid)failed=true;
   }
   if((frames==1023||frames==1065)&&p[5]!="0")failed=true;
  }
  if(state!=p[0]){
   state=p[0];Log(state+" "+frames+" "+p[1]+" "+p[2]);
   if(test)states.Add(state);
   status.Text="Cat Cursor · Offline";
  }
  frames++;
  int x=int.Parse(p[1])-500+SystemInformation.VirtualScreen.Left;
  int y=int.Parse(p[2])-500+SystemInformation.VirtualScreen.Top;
  var area=Screen.FromPoint(new Point(x,y)).Bounds;
  x=Math.Max(area.Left+32,Math.Min(area.Right-32,x));
  y=Math.Max(area.Top+52,Math.Min(area.Bottom-28,y));
  using(var stream=new MemoryStream(Convert.FromBase64String(p[3])))
  using(var bitmap=new Bitmap(stream)){
   if(test && (frames%30==0||frames==169||frames==1041))bitmap.Save((orange?"orange":"black")+"-frame"+frames+".png",System.Drawing.Imaging.ImageFormat.Png);
   Draw(Handle,bitmap,new Point(x-bitmap.Width/2,y-bitmap.Height*5/8));
  }
  if(p.Length==10&&showYarn&&!paused){
   var v=SystemInformation.VirtualScreen;
   yarn.Center=new Point(int.Parse(p[6])-500+v.Left,int.Parse(p[7])-500+v.Top);
   yarn.Radius=int.Parse(p[8]);
   using(var stream=new MemoryStream(Convert.FromBase64String(p[9])))
   using(var ball=new Bitmap(stream)){
    if(test&&frames==1)ball.Save("yarn.png",System.Drawing.Imaging.ImageFormat.Png);
    if(!yarn.Visible){yarn.Show();lastFront=null;}
    Draw(yarn.Handle,ball,new Point(yarn.Center.X-ball.Width/2,yarn.Center.Y-ball.Height/2));
   }
  }
  ArrangeBall(p[4]=="1");
  if(watch.ElapsedMilliseconds-sent>=16)BeginInvoke(new Action(delegate{Tick(null,EventArgs.Empty);}));
 }
 void Draw(IntPtr target,Bitmap bitmap,Point pos){
  var zero=IntPtr.Zero;var dc=CreateCompatibleDC(zero);
  var img=bitmap.GetHbitmap(Color.FromArgb(0));var prev=SelectObject(dc,img);
  var origin=Point.Empty;var size=bitmap.Size;int blend=0x01ff0000;
  if(!UpdateLayeredWindow(target,zero,ref pos,ref size,dc,ref origin,0,ref blend,2))Log("Draw failed "+Marshal.GetLastWin32Error());
  SelectObject(dc,prev);DeleteObject(img);DeleteDC(dc);
 }
 [STAThread] static void Main(string[] args){
  try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{SetProcessDPIAware();}
  Application.EnableVisualStyles();
  bool test=Array.IndexOf(args,"--test")>=0;
  using(var mutex=new System.Threading.Mutex(false,"Local\\CatCursorXiWin"+test)){
   try{
    if(!mutex.WaitOne(0)){if(!test)MessageBox.Show("Cat Cursor is already running. To switch versions, right-click the cat in the system tray and select Exit.");return;}
   }catch(System.Threading.AbandonedMutexException){}
   Application.Run(new Pet(test));
  }
 }
}
