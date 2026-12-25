using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

static class Portable {
 [STAThread]
 static int Main(string[] args){
  string dir=Path.Combine(Path.GetTempPath(),"CatCursor-"+Guid.NewGuid().ToString("N"));
  bool test=Array.IndexOf(args,"--test")>=0;
  try{
   Directory.CreateDirectory(dir);
   foreach(string item in new[]{"CatCursor.exe","Microsoft.Web.WebView2.Core.dll","WebView2Loader.dll","LICENSE.txt","NOTICE.txt"}){
    using(var data=typeof(Portable).Assembly.GetManifestResourceStream(item))
    using(var dest=File.Open(Path.Combine(dir,item),FileMode.CreateNew,FileAccess.Write,FileShare.None))
     data.CopyTo(dest);
   }
   var info=new ProcessStartInfo(Path.Combine(dir,"CatCursor.exe"),test?"--test":"");
   info.UseShellExecute=false;
   info.WorkingDirectory=test?Environment.CurrentDirectory:dir;
   info.EnvironmentVariables["CATCURSOR_SETTINGS"]=Path.Combine(test?dir:AppDomain.CurrentDomain.BaseDirectory,"CatCursor.ini");
   // Optional unpacked Microsoft Fixed Version Runtime for PCs without Evergreen.
   string runtime=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"WebView2");
   if(File.Exists(Path.Combine(runtime,"msedgewebview2.exe")))
    info.EnvironmentVariables["WEBVIEW2_BROWSER_EXECUTABLE_FOLDER"]=runtime;
   using(var child=Process.Start(info)){
    child.WaitForExit();
    return child.ExitCode;
   }
  }catch(Exception e){
   if(!test)MessageBox.Show(e.Message,"Cat Cursor Portable");
   return 1;
  }finally{
   // The browser may keep its profile open briefly after the window closes.
   for(int i=0;i<50 && Directory.Exists(dir);i++){
    try{Directory.Delete(dir,true);break;}
    catch(IOException){}
    catch(UnauthorizedAccessException){}
    Thread.Sleep(150);
   }
  }
 }
}
