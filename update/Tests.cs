using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
static partial class LocalUpdate {
 static void Assert(bool ok,string message){if(!ok)throw new Exception("FAIL "+message);}
 static void SelfTest(){
    Assert(Next(null)=="3.1"&&Next("3.1")=="3.2"&&Next("3.9")=="4.0"&&Next("4.0")=="4.1"&&Next("9.9")=="10.0","version increments");
    string cwd=Environment.CurrentDirectory;
    string dir=Path.Combine(cwd,"build","update-test-"+Guid.NewGuid().ToString("N"));
    testing=true;
    target=Path.Combine(dir,"installed");dist=Path.Combine(dir,"candidate");backups=Path.Combine(dir,"backups");
    Directory.CreateDirectory(Path.Combine(target,"extension"));Directory.CreateDirectory(Path.Combine(dist,"extension"));
    Environment.CurrentDirectory=dir;
    try{
      foreach(var f in files)File.WriteAllText(Path.Combine(dist,f),"fixture "+f);
      var a=new Release{version="3.1"};
      foreach(var f in files)a.files[f]=Hash(Path.Combine(dist,f));
      Write(Path.Combine(dist,Meta),json.Serialize(a));
      Publish(a);
      var b=json.Deserialize<Release>(json.Serialize(a));b.version=Next(a.version);
      foreach(var f in new[]{files[1],files[3]}){
        File.WriteAllText(Path.Combine(dist,f),"changed "+f);b.files[f]=Hash(Path.Combine(dist,f));
      }
      Write(Path.Combine(dist,Meta),json.Serialize(b));
      var probe=Snapshot(b);
      Assert(probe.ui&&!probe.engine,"UI-only restart scope");
      failTest=true;
      try{Publish(b);throw new Exception("Fault not caught");}catch(IOException){}finally{failTest=false;}
      Assert(Matches(target,a)&&Read(Installed(Meta)).version=="3.1"&&!File.Exists(Pending),"failure rollback");
      Publish(b);
      Assert(Matches(target,b)&&Read(Installed(Meta)).version=="3.2","promotion");
      Rollback();
      Assert(Matches(target,a)&&Read(Installed(Meta)).version=="3.1","manual rollback");
      Write(Pending,json.Serialize(probe));File.WriteAllText(Installed(files[1]),"interrupted");
      Recover();Assert(Matches(target,a),"interrupted deployment recovery");
      Console.WriteLine("PASS versions, UI-only update, promotion, rollback, recovery");
    }finally{Environment.CurrentDirectory=cwd;}
 }
}
