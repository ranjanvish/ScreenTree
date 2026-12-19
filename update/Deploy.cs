using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading;
using Microsoft.Win32;

public class Transaction {
 public string id,previous,display;
 public bool engine,ui,engineLive,uiLive;
 public List<string> changed=new List<string>();
 public Dictionary<string,string> old=new Dictionary<string,string>();
}
static partial class LocalUpdate {
 static string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static string target=Path.Combine(local,"Programs","ScreenTree");
 static string backups=Path.Combine(local,"ScreenTree","Updates");
 const string uninstall=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\ScreenTree";
 static string Pending {get{return Path.Combine(backups,"pending.json");}}
 static string Previous {get{return Path.Combine(backups,"previous.txt");}}
 static string Backup(string id){return Path.Combine(backups,Guid.ParseExact(id,"N").ToString("N"));}
 static string Installed(string name){return Path.Combine(target,name);}
 static bool testing,failTest;
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string cls,string title);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr handle,out int pid);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr w,int m,IntPtr a,IntPtr b);
 [DllImport("user32.dll")]static extern IntPtr SendMessageTimeout(IntPtr w,int m,IntPtr a,IntPtr b,int flags,int ms,out IntPtr result);
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern void SHChangeNotify(int e,uint flags,string path,IntPtr unused);
 static IntPtr Window(bool ui){
   if(testing)return IntPtr.Zero;
   IntPtr w=ui?FindWindow(null,"ScreenTree  •  Digital wellbeing"):FindWindow("ScreenTree.Recorder.1",null);
   if(w!=IntPtr.Zero){
     int id;GetWindowThreadProcessId(w,out id);
     using(var p=Process.GetProcessById(id)){
       var full=p.MainModule.FileName;
       if(!string.Equals(full,Installed(ui?files[1]:files[0]),StringComparison.OrdinalIgnoreCase)
          &&(ui||!string.Equals(full,Installed(files[3]),StringComparison.OrdinalIgnoreCase)))
          throw new IOException("A different ScreenTree copy is open. Close that copy first.");
     }
   }
   return w;
 }
 static bool Healthy(IntPtr w,bool ui){
    IntPtr result;
    return w!=IntPtr.Zero&&SendMessageTimeout(w,ui?0:0x8004,IntPtr.Zero,IntPtr.Zero,2,3000,out result)!=IntPtr.Zero&&(ui||result!=IntPtr.Zero);
 }
 static void Stop(bool ui){
    var w=Window(ui);if(w==IntPtr.Zero)return;
    if(!Healthy(w,ui))throw new IOException("Cannot confirm a safe shutdown.");
    int pid;GetWindowThreadProcessId(w,out pid);
    using(var p=Process.GetProcessById(pid)){
      bool knowsUpdate=!ui&&FileVersionInfo.GetVersionInfo(p.MainModule.FileName).FileMajorPart>=3&&
        new Version(FileVersionInfo.GetVersionInfo(p.MainModule.FileName).FileVersion)>=new Version(3,3);
      if(!PostMessage(w,knowsUpdate?0x8009:16,IntPtr.Zero,IntPtr.Zero)||!p.WaitForExit(8000))throw new IOException("ScreenTree is busy.");
    }
 }
 static void Start(bool ui){
    if(testing)return;
    if(Window(ui)==IntPtr.Zero){
      using(var p=Process.Start(new ProcessStartInfo(Installed(ui?files[1]:files[3]),ui?"":"--background"){WorkingDirectory=target,UseShellExecute=false})){
        for(int i=0;i<100&&Window(ui)==IntPtr.Zero;i++)Thread.Sleep(100);
      }
    }
    if(!Healthy(Window(ui),ui))throw new IOException("The new "+(ui?"dashboard":"recorder")+" did not respond.");
 }
 static string Display(){
    if(testing)return "test";
    using(var key=Registry.CurrentUser.OpenSubKey(uninstall))return (string)key.GetValue("DisplayVersion");
 }
 static void Display(string value){
    if(testing)return;
    using(var key=Registry.CurrentUser.OpenSubKey(uninstall,true))key.SetValue("DisplayVersion",value);
    SHChangeNotify(0x2000,5,Installed(files[3]),IntPtr.Zero);
 }
 static bool Matches(string dir,Release r){
    return files.All(f=>r.files.ContainsKey(f)&&r.files[f]!=""&&Hash(Path.Combine(dir,f))==r.files[f]);
 }
 static void SetFile(string source,string file,string hash){
    var dest=Installed(file);
    if(Hash(dest)==hash)return;
    if(hash==""){File.Delete(dest);return;}
    Directory.CreateDirectory(Path.GetDirectoryName(dest));
    string temp=dest+"."+Guid.NewGuid().ToString("N")+".new";
    try{
      File.Copy(source,temp);
      if(Hash(temp)!=hash)throw new IOException("Checksum mismatch: "+file);
      if(File.Exists(dest))File.Replace(temp,dest,null);else File.Move(temp,dest);
    }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 static Transaction Snapshot(Release r){
    if(!Matches(dist,r))throw new IOException("Invalid build.");
    var tx=new Transaction{id=Guid.NewGuid().ToString("N"),display=Display(),previous=File.Exists(Previous)?File.ReadAllText(Previous):""};
    var folder=Backup(tx.id);Directory.CreateDirectory(Path.Combine(folder,"extension"));
    foreach(var file in files.Concat(new[]{Meta})){
      string before=Hash(Installed(file));tx.old[file]=before;
      if(before!="")File.Copy(Installed(file),Path.Combine(folder,file));
      if(file==Meta||before!=r.files[file])tx.changed.Add(file);
    }
    tx.engine=tx.changed.Contains(files[0]);
    tx.ui=tx.changed.Contains(files[1]);
    tx.engineLive=Window(false)!=IntPtr.Zero;tx.uiLive=Window(true)!=IntPtr.Zero;
    Write(Path.Combine(folder,"snapshot.json"),json.Serialize(tx));
    return tx;
 }
 static void Restore(Transaction t){
    string dir=Backup(t.id);
    foreach(string f in files.Concat(new[]{Meta}))if(Hash(Path.Combine(dir,f))!=t.old[f])throw new IOException("Backup validation failed: "+f);
    bool ui=t.ui&&Hash(Installed(files[1]))!=t.old[files[1]];
    bool engine=t.engine&&Hash(Installed(files[0]))!=t.old[files[0]];
    if(ui)Stop(true);
    if(engine)Stop(false);
    foreach(string f in files.Concat(new[]{Meta}))if(t.changed.Contains(f))SetFile(Path.Combine(dir,f),f,t.old[f]);
    Display(t.display);
    if(t.engineLive)Start(false);if(t.uiLive)Start(true);
    Write(Previous,t.previous);File.Delete(Pending);
 }
 static void Recover(){
    if(!File.Exists(Pending))return;
    Console.WriteLine("Restoring interrupted update");
    Restore(json.Deserialize<Transaction>(File.ReadAllText(Pending)));
 }
 static void Rollback(){
    Recover();
    if(!File.Exists(Previous)||File.ReadAllText(Previous)=="")throw new Exception("No previous release.");
    string folder=Backup(File.ReadAllText(Previous));
    var t=json.Deserialize<Transaction>(File.ReadAllText(Path.Combine(folder,"snapshot.json")));
    t.engineLive=Window(false)!=IntPtr.Zero;t.uiLive=Window(true)!=IntPtr.Zero;
    Write(Pending,json.Serialize(t));Restore(t);
    Write(Meta,File.Exists(Installed(Meta))?File.ReadAllText(Installed(Meta)):json.Serialize(new Release()));
    Console.WriteLine("Restored v"+t.display);
 }
 static void Publish(Release r){
    var tx=Snapshot(r);
    Console.WriteLine("Changed: "+string.Join(", ",tx.changed));
    Write(Pending,json.Serialize(tx));
    try{
       if(tx.ui)Stop(true);
       if(tx.engine)Stop(false);
       foreach(var file in files)if(tx.changed.Contains(file))SetFile(Path.Combine(dist,file),file,r.files[file]);
       if(!Matches(target,r)||failTest)throw new IOException("Release validation failed.");
       SetFile(Path.Combine(dist,Meta),Meta,Hash(Path.Combine(dist,Meta)));
       Display(r.version);
       if(tx.engineLive||tx.engine)Start(false);
       if(tx.uiLive&&tx.ui)Start(true);
       Write(Previous,tx.id);File.Delete(Pending);
    }catch{Console.Error.WriteLine("Update failed. Restoring previous files.");Restore(tx);throw;}
 }
}
