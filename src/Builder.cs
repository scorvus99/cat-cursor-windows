using System;
using System.IO;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;

// Creates a portable app from a local copy of the exact supported engine.
// No network access, package restore, installation or administrator privileges.
static class Builder {
 const string EngineHash="3305BF0F2995F1D3FEE572DC7F1DFE07731255032FF63A42FE1A642073837DCF";
 static void Compile(string dir, string args) {
  string compiler=Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(),"csc.exe");
  var start=new ProcessStartInfo(compiler,"/nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:cat.ico "+args);
  start.WorkingDirectory=dir;
  start.UseShellExecute=false;
  start.CreateNoWindow=true;
  start.RedirectStandardOutput=true;
  using(var p=Process.Start(start)){
   string output=p.StandardOutput.ReadToEnd();
   p.WaitForExit();
   if(p.ExitCode!=0)throw new InvalidOperationException(output);
  }
 }
 [STAThread] static int Main(string[] args){
  Application.EnableVisualStyles();
  bool batch=args.Length==2;
  string dir=Path.Combine(Path.GetTempPath(),"CatBuilder-"+Guid.NewGuid().ToString("N"));
  try{
   string file,output;
   if(batch){file=args[0];output=args[1];}
   else{
    using(var open=new OpenFileDialog{Title="Select a local app.js file · Cat Cursor by Bitan Paul",Filter="Cat Cursor (app.js)|app.js|JavaScript (*.js)|*.js"}){
     if(open.ShowDialog()!=DialogResult.OK)return 0;
     file=open.FileName;
    }
    using(var save=new SaveFileDialog{Title="Save the offline app",FileName="CatCursor-Offline.exe",Filter="Windows (*.exe)|*.exe"}){
     if(save.ShowDialog()!=DialogResult.OK)return 0;
     output=save.FileName;
    }
   }
   if(!output.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))throw new IOException("Choose a file name ending in .exe.");
   byte[] data=File.ReadAllBytes(file);
   using(var sha=SHA256.Create()){
    if(BitConverter.ToString(sha.ComputeHash(data)).Replace("-","")!=EngineHash)
     throw new InvalidDataException("This version of app.js does not match the supported SHA-256 hash. Check the README for the required version.");
   }
   Directory.CreateDirectory(dir);
   foreach(string item in new[]{"Pet.cs","Volume.cs","Portable.cs","cat.ico","view.html","Microsoft.Web.WebView2.Core.dll","WebView2Loader.dll","LICENSE.txt","NOTICE.txt"}){
    using(var input=typeof(Builder).Assembly.GetManifestResourceStream(item))
    using(var dest=File.Open(Path.Combine(dir,item),FileMode.CreateNew,FileAccess.Write,FileShare.None))
     input.CopyTo(dest);
   }
   string html=Path.Combine(dir,"view.html");
   // Only the pinned local script supplies the rig, clips, sound samples and
   // yarn simulation. Leave out the browser playground and its DOM handlers.
   string engine=Encoding.UTF8.GetString(data);
   int end=engine.IndexOf("{let $A=function(A,e,a,c,h)",StringComparison.Ordinal);
   int ball=engine.IndexOf("const oA=(()=>",StringComparison.Ordinal);
   int stop=engine.IndexOf(",GA=[];cA.on(",ball,StringComparison.Ordinal);
   if(end<0||ball<=end||stop<=ball)throw new InvalidDataException("Local engine layout mismatch.");
   string runtime=engine.Substring(0,end)+
    "{const VA=Math.sin(CatRig.ELEVATION),z=Math.cos(CatRig.ELEVATION),B=2*Math.PI,aq=(x,a,b)=>Math.max(a,Math.min(x,b));"+
    engine.Substring(ball,stop-ball)+";window.petAssets={ball:oA,audio:JV,depth:VA,lift:z};}})();";
   string page=File.ReadAllText(html).Replace("<!-- ENGINE -->","<script>"+runtime+"</script>");
   File.WriteAllText(html,page,new UTF8Encoding(false));
   Compile(dir,"/out:CatCursor.exe /r:Microsoft.Web.WebView2.Core.dll /resource:view.html,view.html Pet.cs Volume.cs");
   Compile(dir,"/out:CatCursor-Offline.exe /resource:CatCursor.exe /resource:Microsoft.Web.WebView2.Core.dll /resource:WebView2Loader.dll /resource:LICENSE.txt /resource:NOTICE.txt Portable.cs");
   File.Copy(Path.Combine(dir,"CatCursor-Offline.exe"),output,!batch);
   if(!batch)MessageBox.Show("Your offline app is ready.\n"+output,"Cat Cursor");
   return 0;
  }catch(Exception e){
   if(!batch)MessageBox.Show(e.Message,"Cat Cursor",MessageBoxButtons.OK,MessageBoxIcon.Error);
   return 1;
  }finally{
   try{if(Directory.Exists(dir))Directory.Delete(dir,true);}catch(IOException){}catch(UnauthorizedAccessException){}
  }
 }
}
