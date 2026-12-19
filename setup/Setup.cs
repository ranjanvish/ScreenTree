using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;
[assembly: AssemblyProduct("ScreenTree")]
[assembly: AssemblyTitle("ScreenTree Setup")]

class Setup {
 static string home=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static string path=Path.Combine(home,"Programs","ScreenTree");
 static string shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"ScreenTree.lnk");
 static string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string uninstall=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\ScreenTree";
 static string[] files={"ScreenTree.exe","ScreenTree.Dashboard.exe","ScreenTree.Bridge.exe",@"extension\manifest.json",@"extension\worker.js","ScreenTree.ico","ScreenTree.Engine.exe","version.json"};
 static string exe=Path.Combine(path,files[0]);
 static string self=Assembly.GetExecutingAssembly().Location;
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string name);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr w,out int pid);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr w,int m,IntPtr a,IntPtr b);
 static bool Ask(string text){return MessageBox.Show(text,"ScreenTree",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)==DialogResult.OK;}
 static void CloseOwn(string cls,string title,string expected){
    IntPtr w=FindWindow(cls,title);if(w==IntPtr.Zero)return;
    int pid;GetWindowThreadProcessId(w,out pid);
    using(var p=Process.GetProcessById(pid)){
      if(!string.Equals(p.MainModule.FileName,expected,StringComparison.OrdinalIgnoreCase))throw new Exception("Please exit the other copy of ScreenTree and try again.");
      PostMessage(w,16,IntPtr.Zero,IntPtr.Zero);if(!p.WaitForExit(7000))throw new Exception("Please close ScreenTree first.");
    }
 }
 static void Stop(){
    CloseOwn(null,"ScreenTree  •  Digital wellbeing",Path.Combine(path,files[1]));
    CloseOwn("ScreenTree.Recorder.1",null,File.Exists(Path.Combine(path,files[6]))?Path.Combine(path,files[6]):exe);
 }
 static void Remove(){
    if(!Ask("Remove ScreenTree and turn off automatic tracking? Your local history and manual exports will be kept. To erase history, choose Clear history in Settings before uninstalling."))return;
    Stop();
    SignIn.Configure(path,false);
    foreach(string b in new[]{@"Google\Chrome",@"Microsoft\Edge"}){
      Registry.CurrentUser.DeleteSubKey(@"Software\"+b+@"\NativeMessagingHosts\local.screentree.bridge",false);
    }
    File.Delete(Path.Combine(home,"ScreenTree","native-host.json"));
    File.Delete(shortcut);
    foreach(var name in files)File.Delete(Path.Combine(path,name));
    Registry.CurrentUser.DeleteSubKey(uninstall,false);
    MessageBox.Show("ScreenTree has been removed. You can also remove the optional browser extension. Saved history is in "+Path.Combine(home,"ScreenTree"),"ScreenTree");
 }
 static void Extract(string where){
   Directory.CreateDirectory(where);
   Directory.CreateDirectory(Path.Combine(where,"extension"));
   for(int i=0;i<files.Length;i++){
      using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream("item"+i))
      using(var dest=File.Create(Path.Combine(where,files[i])))src.CopyTo(dest);
   }
 }
 static void Install(bool quiet){
    if(!quiet&&!Ask("Install ScreenTree for this Windows account?\n\nIt will start at sign-in, show a tray icon and keep seven local dates of app usage. Website tracking is off by default. You can pause, disable startup or uninstall at any time.\n\n"+path))return;
    bool upgrading=File.Exists(exe);
    Stop();Extract(path);
    string removal=Path.Combine(path,"ScreenTree.Setup.exe");
    if(!string.Equals(removal,self,StringComparison.OrdinalIgnoreCase))File.Copy(self,removal,true);
    var shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
    dynamic lnk=shell.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{shortcut});
    lnk.TargetPath=exe;lnk.WorkingDirectory=path;lnk.Description="Open ScreenTree";lnk.IconLocation=Path.Combine(path,"ScreenTree.ico")+",0";lnk.Save();
    using(var key=Registry.CurrentUser.CreateSubKey(uninstall)){
       key.SetValue("DisplayName","ScreenTree");key.SetValue("DisplayVersion",Assembly.GetExecutingAssembly().GetName().Version.ToString(2));
       key.SetValue("InstallLocation",path);key.SetValue("DisplayIcon",exe);
       key.SetValue("UninstallString","\""+removal+"\" --uninstall");
       key.SetValue("NoModify",1);key.SetValue("NoRepair",1);
    }
    if(!upgrading)SignIn.Configure(path,true);
    var p=Process.Start(new ProcessStartInfo(exe,quiet?"--background":""){WorkingDirectory=path,UseShellExecute=true});
    if(p.WaitForExit(1500)&&p.ExitCode!=0)throw new Exception("Recorder failed to start.");
 }
 [STAThread]static int Main(string[] args){
    bool quiet=args.Contains("--install");
    try{
      if(args.Length==1&&args[0]=="--uninstall")Remove();
#if REMOVE_ONLY
      else return 2;
#else
      else if(args.Length==1&&args[0]=="--test-package"){
        var test=Path.Combine(Path.GetDirectoryName(self),"build","payload");
        Extract(test);
        foreach(var name in files)if(!File.ReadAllBytes(Path.Combine(test,name)).SequenceEqual(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(self),"dist",name))))throw new Exception("Package mismatch");
      }else Install(quiet);
#endif
      return 0;
    }catch(Exception e){
       if(!quiet)MessageBox.Show(e.Message,"ScreenTree setup",MessageBoxButtons.OK,MessageBoxIcon.Warning);
       else Console.Error.WriteLine(e.ToString());
       return 1;
    }
 }
}
