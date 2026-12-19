using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Runtime.InteropServices;

namespace ScreenTree {
partial class Dashboard {
 Action liveUpdate;
 bool expandedApps;
 delegate bool WindowVisitor(IntPtr handle,IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumWindows(WindowVisitor visit,IntPtr data);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern int GetWindowTextLengthW(IntPtr h);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,int cmd);
 [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int value,int size);

 string ProcessIdName(int pid){
    try{using(var proc=Process.GetProcessById(pid))return proc.ProcessName.ToLowerInvariant()+".exe";}
    catch{return "";}
 }
 // Snapshot only while expanded. Never persist open windows, titles or process lists.
 IEnumerable<string> OpenApps(){
    var ids=new HashSet<int>();var shell=GetShellWindow();
    EnumWindows((h,d)=>{
       if(h==shell||!IsWindowVisible(h)||GetWindow(h,4)!=IntPtr.Zero||GetWindowTextLengthW(h)==0)return true;
       int cloaked,pid;
       if(DwmGetWindowAttribute(h,14,out cloaked,4)==0&&cloaked!=0)return true;
       GetWindowThreadProcessId(h,out pid);if(pid!=0)ids.Add(pid);
       return true;
    },IntPtr.Zero);
    return ids.Select(ProcessIdName).Where(n=>n!=""&&n!="screentree.engine.exe"&&db.Number("hide:"+n)==0)
              .Distinct().OrderBy(n=>TitleOf(n)).ToList();
 }
 void LiveBar(){
    if(selected!=Data.Today||!alive||db.Number("pause")!=0)return;
    var p=Card(body,14);
    var row=Add(p,GridOf(-33,1,0,0));Hint(row,"In focus");
    Col(row,Symbol("\uE7F4",primary,18),0);
    var focus=Col(row,new StackPanel{VerticalAlignment=VerticalAlignment.Center},1);
    var name=Add(focus,Txt("",14,ink,true));
    var prior=Add(focus,Txt("",12,muted));
    var recent=DayRows(selected).LastOrDefault(x=>x.kind==0&&x.app!="screentree.dashboard.exe"&&db.Number("hide:"+x.app)==0);
    var duration=Col(row,Space(Txt("",13,muted,true),0,0,8,14),2);
    Col(row,Btn(expandedApps?"Hide open apps":"Open apps",()=>{expandedApps=!expandedApps;Render(true);}),3);
    var list=Add(p,new StackPanel());
    int lastPid=-1,refresh=0;string current="";
    long lastState=0,lastHelp=0;
    liveUpdate=()=>{
       long value=testing?(2459001L<<32)|1L:Data.Live();
       int pid=value>0?unchecked((int)value):-1;
       bool changed=pid!=lastPid||Math.Sign(value)!=Math.Sign(lastState);
       if(changed||refresh++%6==0){
          current=testing?"chrome.exe":pid<0?"":pid==0?"windows desktop":ProcessIdName(pid);
          lastPid=pid;
       }
       lastState=value;
       int kind=value<0&&value>=-8?(int)(-value-1):7;
       if(Math.Min(0L,value)!=lastHelp){Hint(row,value<0?Data.States[kind]:"In focus");lastHelp=Math.Min(0L,value);}
       name.Text=value==0?"Waiting for recorder":value<0?Data.States[kind]:"In focus   ·   "+(current==""?"Switching…":TitleOf(current));
       prior.Visibility=current=="screentree.dashboard.exe"&&recent!=null?Visibility.Visible:Visibility.Collapsed;
       if(prior.Visibility==Visibility.Visible)prior.Text="Last recorded app   ·   "+TitleOf(recent.app);
       duration.Text=value>0&&current!=""?F((value>>32)-1)+" today":"";
       if(!expandedApps)return;
       bool privateState=value<=0&&kind!=1;
       if(privateState){list.Children.Clear();refresh=0;return;}
       if(refresh%6!=1&&!changed)return;
       list.Children.Clear();Rule(list);
       Add(list,Space(Desc("Other open apps  ·  Only the focused app earns app time."),2,9));
       var wrap=Add(list,new WrapPanel());
       var windows=testing?new[]{"explorer.exe","brave.exe","whatsapp.exe"}:OpenApps();
       foreach(var id in windows.Where(x=>x!=current)){
          var chip=Btn(TitleOf(id),()=>Go(1,id));if(ShowTips)chip.ToolTip=id;
          Add(wrap,Space(chip,0,5,0,6));
       }
       if(wrap.Children.Count==0)Add(list,Desc("No other visible apps."));
    };
    liveUpdate();
 }
 int Switches(List<Span> rows){
    var s=Sessions(rows);int count=0;
    for(int i=1;i<s.Count;i++)if(s[i].day==s[i-1].day&&s[i].a==s[i-1].b&&s[i].app!=s[i-1].app)count++;
    return count;
 }
 string Exact(long t){return H(t)+"."+(t%1000).ToString("000");}
}
}
