using System;
using System.IO;
using Microsoft.Win32;
using System.Security.Principal;
using System.Runtime.InteropServices;

// Only the current interactive user. No stored credentials or elevated run level.
internal static class SignIn {
 const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string Sid {get{using(var id=WindowsIdentity.GetCurrent())return id.User.Value;}}
 static string Name {get{return "ScreenTree - sign-in "+Sid;}}
 static dynamic Service(){
    dynamic s=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
    s.Connect();return s;
 }
 static dynamic Existing(dynamic root){
    try{return root.GetTask(Name);}
    catch(Exception e) when(e is FileNotFoundException||e is DirectoryNotFoundException||e.HResult==unchecked((int)0x80070002)){return null;}
 }
 public static bool Enabled {
    get{
       if(Registry.GetValue(@"HKEY_CURRENT_USER\"+Run,"ScreenTree",null)!=null)return true;
       try{dynamic task=Existing(Service().GetFolder(@"\"));return task!=null&&task.Enabled;}
       catch{return false;}
    }
 }
 public static bool Configure(string dir,bool enable){
   using(var key=Registry.CurrentUser.CreateSubKey(Run)){
     if(!enable){
       dynamic folder=Service().GetFolder(@"\");
       if(Existing(folder)!=null)folder.DeleteTask(Name,0);
       key.DeleteValue("ScreenTree",false);return true;
     }
     try{
       dynamic service=Service(),root=service.GetFolder(@"\"),task=service.NewTask(0);
       task.RegistrationInfo.Description="Start ScreenTree at sign-in for this account. Disable in ScreenTree Settings.";
       task.Principal.UserId=Sid;task.Principal.LogonType=3;task.Principal.RunLevel=0;
       dynamic trigger=task.Triggers.Create(9);trigger.UserId=Sid;trigger.Enabled=true;
       dynamic settings=task.Settings;
       settings.DisallowStartIfOnBatteries=false;settings.StopIfGoingOnBatteries=false;
       settings.ExecutionTimeLimit="PT0S";settings.MultipleInstances=2;
       settings.RestartInterval="PT1M";settings.RestartCount=3;
       dynamic action=task.Actions.Create(0);
       action.Path=Path.Combine(dir,"ScreenTree.Engine.exe");
       action.Arguments="--background";action.WorkingDirectory=dir.TrimEnd('\\');
       dynamic saved=root.RegisterTaskDefinition(Name,task,6,Sid,null,3,null);
       if(!saved.Enabled)throw new IOException("Sign-in trigger unavailable");
       key.DeleteValue("ScreenTree",false);
       return true;
     }catch{
       key.SetValue("ScreenTree","\""+Path.Combine(dir,"ScreenTree.exe")+"\" --background");
       return false;
     }
   }
 }
}
