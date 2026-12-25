using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;
using System.Diagnostics;
using System.Collections.Generic;

class Pet : Form {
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
 protected override void WndProc(ref Message msg){
  if(msg.Msg==0xff&&!paused&&!test){
   uint n=64;
   // RAWINPUTHEADER = 24 bytes on x64, followed by RAWMOUSE.
   if(GetRawInputData(msg.LParam,0x10000003,mouse,ref n,24)==48 && BitConverter.ToInt32(mouse,0)==0){
    int f=BitConverter.ToUInt16(mouse,28);
    if((f&1)!=0){startDrag=Cursor.Position;down=true;Act("pawLeft");}
    if((f&2)!=0)drag=down=false;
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
 Point startDrag;
 bool down,drag;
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
  var menu=new ContextMenuStrip();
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
  var load=new ToolStripMenuItem("Show loading animation"){CheckOnClick=true};
  load.CheckedChanged+=delegate{loading=load.Checked;};menu.Items.Add(load);
  var pause=new ToolStripMenuItem("Hide and pause"){CheckOnClick=true};
  pause.CheckedChanged+=delegate{down=drag=false;paused=pause.Checked;Visible=!paused;};menu.Items.Add(pause);
  menu.Items.Add("Reload",null,delegate{if(web!=null){ready=busy=false;web.Reload();}});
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
  FormClosed+=delegate{timer.Stop();tray.Dispose();if(host!=null)host.Close();};
 }
 async void Start(object sender,EventArgs args){
  try{
   var env=await CoreWebView2Environment.CreateAsync(null,folder);
   if(IsDisposed)return;
   host=await env.CreateCoreWebView2ControllerAsync(Handle);
   host.IsVisible=false;host.Bounds=new Rectangle(0,0,320,320);
   web=host.CoreWebView2;web.IsMuted=true;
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
  if(down && (Math.Abs(m.X-startDrag.X)>9||Math.Abs(m.Y-startDrag.Y)>9))drag=true;
  if(watch.ElapsedMilliseconds>=poll){
   poll=watch.ElapsedMilliseconds+250;
   if(volume.Changed()&&!test)Act("meow");
  }
  if(test){
   x=800;y=800;
   if(frames>25)x+=Math.Min(450,(frames-25)*12);
   if(frames==84)Act("pawLeft");
   if(frames==114)Act("meow");
   drag=frames>=151&&frames<185;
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
   if(frames>=1020){
    foreach(string id in "idle walk run sit loading lieDown sleep wake pawLeft pawRight pawBoth spinFall purr360 stretch meow roll".Split(' ')){
     if(!states.Contains(id)){Log("missing "+id);failed=true;}
    }
    Log((orange?"orange":"black")+" states "+states.Count);
    if(!orange){
     orange=true;frames=0;states.Clear();state="";
     web.Reload();ready=false;return;
    }
    Log("done");Environment.ExitCode=failed?2:0;Close();return;
   }
  }
  string act=actions.Count>0?actions.Dequeue():"";
  busy=true;sent=watch.ElapsedMilliseconds;
  web.PostWebMessageAsString(string.Join("|",x,y,zoom,orange?"orange":"black",act,wheel,loading?1:0,drag?1:0));
  wheel=0;
 }
 void Receive(string value){
  busy=false;
  if(value=="ready"){ready=true;Log(value);return;}
  if(value.StartsWith("error|")){failed=true;Log(value);status.Text="Animation error";if(test){Environment.ExitCode=2;Close();}return;}
  var p=value.Split('|');if(p.Length!=4)return;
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
   if(test && (frames%30==0||frames==168))bitmap.Save((orange?"orange":"black")+"-frame"+frames+".png",System.Drawing.Imaging.ImageFormat.Png);
   Draw(bitmap,new Point(x-bitmap.Width/2,y-bitmap.Height*5/8));
  }
  if(watch.ElapsedMilliseconds-sent>=16)BeginInvoke(new Action(delegate{Tick(null,EventArgs.Empty);}));
 }
 void Draw(Bitmap bitmap,Point pos){
  var zero=IntPtr.Zero;var dc=CreateCompatibleDC(zero);
  var img=bitmap.GetHbitmap(Color.FromArgb(0));var prev=SelectObject(dc,img);
  var origin=Point.Empty;var size=bitmap.Size;int blend=0x01ff0000;
  if(!UpdateLayeredWindow(Handle,zero,ref pos,ref size,dc,ref origin,0,ref blend,2))Log("Draw failed "+Marshal.GetLastWin32Error());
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
