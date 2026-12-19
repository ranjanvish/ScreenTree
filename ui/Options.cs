using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using Microsoft.Win32;
namespace ScreenTree {
public class ReleaseInfo {
 public string version {get;set;}
 public ReleaseEntry[] history {get;set;}
}
public class ReleaseEntry {
 public string version {get;set;}
 public string date {get;set;}
 public string note {get;set;}
}
partial class Dashboard{
 TextBox Field(string value,int width=88){
   return new TextBox{Text=value,FontSize=14,Width=width,Height=37,CaretBrush=B(ink),Foreground=B(ink),Padding=new Thickness(11,6,8,6),VerticalContentAlignment=VerticalAlignment.Center};
 }
 int Minutes(TextBox t,int max=1440,int min=0){
   int n;if(!int.TryParse(t.Text,out n)||n<min||n>max)throw new ArgumentException("Enter whole minutes between "+min+" and "+max+".");return n;
 }
 CheckBox Check(string label,bool check){
   var box=new CheckBox{Content=label,Foreground=B(ink),FontSize=14,IsChecked=check,VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(0,7,0,8)};
   Hint(box,label);return box;
 }
 ComboBox Select(string[] values,string val){
   return new ComboBox{ItemsSource=values,SelectedItem=val,FontSize=14,MinWidth=150,Padding=new Thickness(8,6,8,6)};
 }
 void Setting(Panel parent,string label,FrameworkElement el,string note=""){
   var col=new StackPanel();Add(col,Txt(label,14,ink,true));if(note!="")Add(col,Space(Desc(note),4,0,0,15));
   Hint(Pair(parent,col,el,15),label);
 }
 bool Confirm(string text){return MessageBox.Show(this,text,"ScreenTree",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;}
 void Detail(){
   var all=db.all.Where(x=>x.kind==0&&x.app==app).ToList();var sessions=Sessions(all.Where(x=>x.day==selected));
   int used=all.Select(s=>s.day).Distinct().Count();
   Stats(Stat("Selected day",F(Usage(sessions)),sessions.Count+" sessions",true),
         Stat("Past 7 days",F(Usage(all)),"Used on "+used+" of 7 days"),
         Stat("Longest session",F(sessions.Select(x=>x.Time).DefaultIfEmpty().Max()),"Avg session  "+F(Usage(sessions)/Math.Max(1,sessions.Count))),
         Stat("First / last",sessions.Count>0?H(sessions.First().a).Substring(0,5)+" – "+H(sessions.Last().b).Substring(0,5):"—","Selected day"));
   var summary=Card(body,14);
   Pair(summary,Txt("Average per day used   ·   "+F(Usage(all)/Math.Max(1,used)),14,ink,true),Txt(Sessions(all).Count+" sessions in 7 days",13,muted));
   var p=Card(body);var cap=Row();Add(cap,AppIcon(app));Add(cap,Space(Txt(app,16,ink,true),0,0,10));
   var cat=Select(cats,Category(app));var limit=Field(db.Get("limit:"+app,"0"));
   var focus=Check("Minimize this app during focus sessions",db.Number("focus:"+app)!=0);
   var hide=Check("Exclude this app from future reports",db.Number("hide:"+app)!=0);
   var keep=Check("Keep counting without input while in focus (reading or games)",db.Number("keep:"+app)!=0);
   Pair(p,cap,Btn("Save app rules",()=>{
       db.Save("cat:"+app,cat.SelectedItem.ToString(),"limit:"+app,Minutes(limit).ToString(),"focus:"+app,focus.IsChecked==true?"1":"0","hide:"+app,hide.IsChecked==true?"1":"0","keep:"+app,keep.IsChecked==true?"1":"0");Go(1);
   },true),18);
   Setting(p,"Category",cat);Setting(p,"Daily limit in minutes",limit,"0 disables the limit. Set the action under Focus.");
   Add(p,keep);Add(p,focus);Add(p,hide);
   var list=Card(body);Add(list,Space(Txt("Sessions  /  "+Label(selected),17,ink,true),0,15));
   if(sessions.Count==0)Add(list,Desc("No usage recorded for this app on this date."));
   foreach(var s in sessions.AsEnumerable().Reverse().Take(capacity))
     Pair(list,Txt(Exact(s.a)+"  –  "+Exact(s.b),13,muted),Txt(F(s.Time)+"   ·   "+s.Time.ToString("N0")+" ms",13,ink,true),11);
   More(list,sessions.Count);
 }
 void FocusPage(){
   var p=Card(body);
   long end;long.TryParse(db.Get("focusUntil"),out end);bool running=end>Data.Now;
   var length=Field(db.Get("focusMinutes","25"));
   Pair(p,Section(running?"Focus until "+H(end%Data.Day).Substring(0,5):"Focus session","\uE7C1",Penna),Btn(running?"End focus":"Start focus",()=>{
      int n=Minutes(length,720,1);db.Save("focusMinutes",n.ToString(),"focusUntil",running?"0":(Data.Now+n*60000L).ToString());Render();
   },true),15);
   Setting(p,"Session length in minutes",length);
   Add(p,Desc("During focus, selected apps are minimized when they come to the front. No process is closed."));
   var apps=db.prefs.Where(x=>x.Key.StartsWith("focus:")&&x.Value=="1").Select(x=>TitleOf(x.Key.Substring(6))).ToArray();
   Pair(p,Txt(apps.Length>0?string.Join("   •   ",apps):"No focus apps selected",14,primary,true),Btn("Choose an app",()=>Go(1))).Margin=new Thickness(0,12,0,0);
   var f=Card(body);
   var goal=Field(db.Get("goal","0"));var rest=Field(db.Get("break","0"));var eyes=Field(db.Get("eyes","0"));
   int bed=db.Number("bed",-1);var time=Field(bed<0?"":(bed/60).ToString("00")+":"+(bed%60).ToString("00"));
   var minimize=Check("Minimize apps after reaching their daily limits",db.Number("block")!=0);
   Pair(f,Section("Reminders & limits","\uEA8F",Hudson),Btn("Save reminders",()=>{
       DateTime dt;int minute=-1;
       if(time.Text.Trim()!=""){if(!DateTime.TryParseExact(time.Text.Trim(),"HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out dt))throw new ArgumentException("Use HH:mm or leave bedtime empty.");minute=dt.Hour*60+dt.Minute;}
       db.Save("goal",Minutes(goal).ToString(),"break",Minutes(rest).ToString(),"eyes",Minutes(eyes).ToString(),"bed",minute.ToString(),"block",minimize.IsChecked==true?"1":"0");
       Render(true);
   },true),12);
   Add(f,Space(Desc("All durations are in minutes. Set a duration to 0 to disable it."),0,16));
   Setting(f,"Daily screen time goal",goal);Setting(f,"Break reminder",rest);Setting(f,"Eye rest reminder",eyes);
   Setting(f,"Bedtime reminder",time,"24-hour time, e.g. 22:30. Leave blank to disable.");
   Add(f,minimize);Add(f,Desc("Choose daily limits from an application's detail page. Reminders use Windows notifications."));
 }
 void Websites(){
   bool enabled=db.Number("sites")==1;var panel=Card(body);
   Pair(panel,Section("Chrome & Edge","\uE774",Penna),Btn(enabled?"Disable website tracking":"Enable website tracking",()=>{
      db.Sites(!enabled);Render();
   },!enabled),12);
   Add(panel,Desc("Optional. Only the hostname of a focused tab is saved. Website time is part of browser time. Private windows, page titles and full URLs are excluded."));
   if(enabled){
     Add(panel,Space(Desc("In chrome://extensions or edge://extensions, turn on Developer mode, choose Load unpacked and select the extension folder. Reload the extension after moving ScreenTree."),12,12));
     Add(panel,Btn("Open extension folder",()=>Process.Start("explorer.exe","\""+Path.Combine(Data.Bin,"extension")+"\"")));
   }
   var web=Card(body);
   Add(web,Space(Section("Sites in the last 7 days","\uE787",Sand),0,14));
   var sites=db.all.Where(x=>x.site!=""&&x.kind==0).GroupBy(x=>x.site).OrderByDescending(x=>x.Sum(y=>y.Time)).ToList();
   if(sites.Count==0)Add(web,Desc("No website time recorded."));
   foreach(var g in sites.Take(capacity))Info(web,g.Key,F(g.Sum(x=>x.Time)));
   More(web,sites.Count);
 }
 void Export(bool csv){
   var dlg=new SaveFileDialog{FileName="ScreenTree-"+DateTime.Today.ToString("yyyy-MM-dd")+(csv?".csv":".json"),Filter=csv?"CSV report|*.csv":"JSON history|*.json"};
   if(dlg.ShowDialog(this)==true)db.Export(dlg.FileName,csv);
 }
 void Settings(){
   var c=Card(body);
   var startup=Check("Start recording at Windows sign-in",!testing&&Data.AutoStart);
   var media=Check("Count supported media playback while the player is in front",db.Number("media",1)!=0);
   var idle=Field(db.Get("idle","5"));var theme=Select(new[]{"System","Light","Dark"},db.Get("theme","System"));
   Pair(c,Section("Recording & appearance","\uE790",Penna),Btn("Save settings",()=>{
      int n=Minutes(idle,120,1);Data.AutoStart=startup.IsChecked==true;
      db.Save("idle",n.ToString(),"theme",theme.SelectedItem.ToString(),"media",media.IsChecked==true?"1":"0");Render(true);
   },true),14);
   Setting(c,"Mark inactive after (minutes)",idle,"After this delay, Inactive Time starts from your last input. Set exceptions under Applications.");
   Setting(c,"Theme",theme);
   Add(c,startup);Add(c,media);
   Add(c,Space(Desc("Tracking continues in the system tray when this window closes. Use the tray menu for reading mode or to exit."),8));
   var p=Card(body);Add(p,Space(Section("Local history","\uE81C",Hudson),0,10));
   Add(p,Desc("Today and six previous local dates. At midnight the oldest date expires. Manual exports remain until you remove them. App rules and preferences persist."));
   var files=Add(p,Space(new WrapPanel(),16,10));
   Add(files,Space(Btn("Export CSV",()=>Export(true)),0,8,0,8));
   Add(files,Space(Btn("Back up JSON",()=>Export(false)),0,8,0,8));
   Add(files,Space(Btn("Restore JSON",()=>{
     var dlg=new OpenFileDialog{Filter="ScreenTree history|*.json"};
     if(dlg.ShowDialog(this)==true&&Confirm("Replace current history with the last seven dates from this backup?")){db.Replace(dlg.FileName);Render(true);}
   }),0,8,0,8));
   Add(files,Space(Btn("Open data folder",()=>Process.Start("explorer.exe","\""+Data.Folder+"\"")),0,8));
   Rule(p);
   Setting(p,"Delete all history",Btn("Clear history",()=>{
     if(Confirm("Permanently delete all recorded sessions and device events? This keeps your preferences.")){db.Replace(null);Render(true);}
   }),"Tracking continues unless paused.");
   Add(p,Desc("No screenshots, typed content or window titles. Data is stored in your Windows user profile."));
   var about=Card(body);
   string version=System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(2);
   ReleaseInfo info=null;
   try{
     var path=Path.Combine(Data.Bin,"version.json");
     if(File.Exists(path)) info=Data.Json().Deserialize<ReleaseInfo>(File.ReadAllText(path));
   }catch(IOException){}catch(ArgumentException){}
   if(info!=null&&!string.IsNullOrEmpty(info.version))version=info.version;
   Pair(about,Section("About ScreenTree","\uE946",Penna),Txt("v"+version+"  •  x64",16,ink,true),12);
   if(info!=null&&info.history!=null){
      Rule(about);Add(about,Space(Txt("Update history",14,ink,true),5,10));
      foreach(var item in info.history.Reverse()){
         Add(about,Txt("v"+item.version+"   /   "+item.date,13,ink,true));
         Add(about,Space(Desc(item.note??""),4,12));
      }
   }
 }
}
}
