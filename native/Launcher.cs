using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
[assembly:System.Reflection.AssemblyProduct("ScreenTree")]
[assembly:System.Reflection.AssemblyTitle("ScreenTree")]
static class Launcher {
 [STAThread] static int Main(string[] args){
   string dir=AppDomain.CurrentDomain.BaseDirectory;
   try{
     var exe=Path.Combine(dir,"ScreenTree.Engine.exe");
     var p=Process.Start(new ProcessStartInfo(exe,args.Length==1 && args[0]=="--background"?"--background":""){WorkingDirectory=dir,UseShellExecute=false});
     p.Dispose();return 0;
   }catch(Exception e){MessageBox.Show(e.Message,"ScreenTree");return 1;}
 }
}
