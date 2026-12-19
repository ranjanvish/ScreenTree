using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Web.Script.Serialization;
using System.Threading;
using Microsoft.Win32;

public class Entry {
 public string version,date,note;
}
public class Release {
 public string version;
 public List<Entry> history=new List<Entry>();
 public Dictionary<string,string> inputs=new Dictionary<string,string>(),files=new Dictionary<string,string>();
}
static partial class LocalUpdate {
 const string Meta="version.json", Cache=@"build\cache.json";
 static string dist=Path.GetFullPath("dist");
 static JavaScriptSerializer json=new JavaScriptSerializer();
 static readonly string[] parts={"Engine","Dashboard","Bridge","Launcher","Removal","Icon","Extension"};
 static readonly string[] files={"ScreenTree.Engine.exe","ScreenTree.Dashboard.exe","ScreenTree.Bridge.exe","ScreenTree.exe","ScreenTree.Setup.exe","ScreenTree.ico",@"extension\manifest.json",@"extension\worker.js"};
 static string Hash(string file){
    if(!File.Exists(file))return "";
    using(var stream=File.OpenRead(file))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
 }
 static string Digest(string label,params string[] patterns){
    var data=new StringBuilder(label);
    foreach(var pattern in patterns){
       var dir=Path.GetDirectoryName(pattern);
       var names=Directory.GetFiles(string.IsNullOrEmpty(dir)?".":dir,Path.GetFileName(pattern));
       if(names.Length==0)throw new IOException("Missing "+pattern);
       foreach(var name in names.OrderBy(n=>n,StringComparer.Ordinal))data.Append(name).Append(Hash(name));
    }
    using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(data.ToString()))).Replace("-","");
 }
 static Dictionary<string,string> Inputs(){
    return new Dictionary<string,string>{
     {"Engine",Digest("engine",@"native\main.cpp",@"native\*.h",@"native\app.*",@"native\ScreenTree.ico","compile.cmd")},
     {"Dashboard",Digest("ui",@"ui\*.cs",@"ui\*.xaml",@"ui\build.cmd",@"native\ScreenTree.ico","compile.cmd")},
     {"Bridge",Digest("bridge",@"native\bridge.cpp",@"native\bridge.rc",@"native\ScreenTree.ico","compile.cmd")},
     {"Launcher",Digest("launcher",@"native\Launcher.cs",@"native\ScreenTree.ico","compile.cmd")},
     {"Removal",Digest("uninstall",@"setup\Setup.cs",@"ui\SignIn.cs",@"native\ScreenTree.ico","compile.cmd")},
     {"Icon",Hash(@"native\ScreenTree.ico")},
     {"Extension",Digest("sites",@"extension\manifest.json",@"extension\worker.js")}
    };
 }
 static bool Same(Dictionary<string,string> a,Dictionary<string,string> b){
   return a.Count==b.Count&&a.All(k=>b.ContainsKey(k.Key)&&b[k.Key]==k.Value);
 }
 static string Next(string old){
    if(old==null)return "3.1";
    var v=Version.Parse(old);if(v.Minor>9||v.Build!=-1)throw new FormatException("Expected major.minor");
    return v.Minor==9?(v.Major+1)+".0":v.Major+"."+(v.Minor+1);
 }
 static void Write(string path,string content){
    string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
    File.WriteAllText(temp,content,new UTF8Encoding(false));
    if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
 }
 static Release Read(string file){
    return File.Exists(file)?json.Deserialize<Release>(File.ReadAllText(file)):new Release();
 }
 static void Run(string tool,string args){
    using(var p=Process.Start(new ProcessStartInfo(tool,args){UseShellExecute=false,CreateNoWindow=true})){
       if(!p.WaitForExit(180000)){p.Kill();throw new Exception("Timeout: "+tool);}
       if(p.ExitCode!=0)throw new Exception("Failed: "+tool+" "+args);
    }
 }
 static void Compile(string part){Console.WriteLine("Building "+part);Run("cmd.exe","/d /c compile.cmd "+part);}
 static void Generate(string v){
    string nums=v.Replace('.',',')+",0,0";
    Write(@"build\app.rc",File.ReadAllText(@"native\app.rc").Replace("@NUMBERS@",nums).Replace("@VERSION@",v+".0.0"));
    Write(@"build\Version.cs","[assembly:System.Reflection.AssemblyVersion(\""+v+".0.0\")]\n[assembly:System.Reflection.AssemblyInformationalVersion(\""+v+"\")]");
 }
 static Release Build(Release last,string note,bool testAll){
    var inputs=Inputs();var cache=Read(Cache);
    bool changed=last.version==null||!Same(last.inputs,inputs);
    string version=changed?Next(last.version):last.version;
    Console.WriteLine("Build target "+version);
    Generate(version);
    var delta=parts.Where(k=>!last.inputs.ContainsKey(k)||last.inputs[k]!=inputs[k]).ToList();
    var output=new Release{version=version,inputs=inputs,history=new List<Entry>(last.history)};
    bool rebuilt=false;
    Directory.CreateDirectory(Path.Combine(dist,"extension"));
    for(int n=0;n<files.Length;n++){
       string file=files[n], part=parts[Math.Min(n,6)], path=Path.Combine(dist,file);
       bool fresh=cache.inputs.ContainsKey(part)&&cache.inputs[part]==inputs[part]&&cache.files.ContainsKey(file)&&Hash(path)==cache.files[file];
       if(part=="Launcher"&&cache.version!=version)fresh=false;
       // A cold workspace or an abandoned preview must not restart a working engine.
       if(last.inputs.ContainsKey(part)&&last.inputs[part]==inputs[part]&&last.files.ContainsKey(file)
          &&(part!="Launcher"||version==last.version)){
          string wanted=last.files[file];
          if(Hash(path)==wanted){output.files[file]=wanted;continue;}
          if(Hash(Installed(file))==wanted){
             File.Copy(Installed(file),path,true);
             output.files[file]=wanted;continue;
          }
       }
       if(fresh){output.files[file]=cache.files[file];continue;}
       rebuilt=true;
       if(n<=4)Compile(part);
       else File.Copy(n==5?@"native\ScreenTree.ico":file,path,true);
       output.files[file]=Hash(path);if(output.files[file]=="")throw new IOException("No output: "+path);
    }
    if(testAll||rebuilt||changed){
      Compile("test");
      Run(Path.Combine(dist,files[1]),"--preview build");
      if(!Same(inputs,Inputs()))throw new Exception("Sources changed while building. Retry.");
    }
    if(changed)output.history.Add(new Entry{version=version,date=DateTime.Now.ToString("yyyy-MM-dd"),note=note.Length>0?note:last.version==null?"Local updates, automatic versioning and rollback.":"Updated "+string.Join(", ",delta)});
    string data=json.Serialize(output);
    Write(Cache,data);Write(Path.Combine(dist,Meta),data);
    return output;
 }
 static int Main(string[] args){
   try{
     bool owner;
     using(var mutex=new Mutex(true,@"Local\ScreenTree.Update",out owner)){
      if(!owner)throw new Exception("An update is already running.");
      string verb=args.FirstOrDefault()??"build";
      if(verb=="test"){Compile("test");SelfTest();return 0;}
      if(verb=="rollback"){Rollback();return 0;}
      if(!new[]{"build","core","package","update"}.Contains(verb))throw new Exception("Use build, test, update, rollback or package.");
      bool apply=verb=="update";
      if(apply)Recover();
      var last=Read(apply?Path.Combine(target,Meta):Meta);
      if(apply&&last.version==null&&!File.Exists(Path.Combine(target,"ScreenTree.exe")))throw new Exception("ScreenTree is not installed.");
      var candidate=Build(last,string.Join(" ",args.Skip(1)),verb=="package");
      if(verb=="package"){
         Run("cmd.exe","/d /c setup\\build.cmd");
         Run(Path.GetFullPath("ScreenTree-Setup.exe"),"--test-package");
      }else if(apply){
         if(last.version==candidate.version&&Matches(target,last)){
            Console.WriteLine("Already up to date. No restart or version bump.");
         }else Publish(candidate);
         Write(Meta,File.ReadAllText(Path.Combine(target,Meta)));
      }
      Console.WriteLine((apply?"Installed v":"Build only v")+candidate.version);
     }
     return 0;
   }catch(Exception error){Console.Error.WriteLine(error.ToString());return 1;}
 }
}
