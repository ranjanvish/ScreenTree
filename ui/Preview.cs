using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace ScreenTree {
partial class Dashboard{
 static System.Windows.Controls.TextBlock FindHint(DependencyObject root,string name){
    var el=root as FrameworkElement;
    var tip=el==null?null:el.ToolTip as System.Windows.Controls.TextBlock;
    if(tip!=null&&tip.Text.StartsWith(name+"  ·  "))return tip;
    for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){
       var child=FindHint(VisualTreeHelper.GetChild(root,i),name);
       if(child!=null)return child;
    }
    return null;
 }
 static void Preview(Data db,string destination){
   Directory.CreateDirectory(destination);
   db.prefs["theme"]="Light";
   var apps=new[]{"code.exe","chrome.exe","figma.exe","explorer.exe","vlc.exe","winword.exe"};
   for(int j=0;j<7;j++){
      long d=Data.Today-j;
      db.events.Add(new Marker{day=d,t=30300000,name="Started"});
      long a=30300000;
      for(int n=0;n<17-j;n++){
         long b=a+((n*11+j*7)%33+8)*60000;
         db.all.Add(new Span{day=d,a=a,b=b,app=apps[n%apps.Length],kind=0});
         a=b;
         if(n%3==0){db.all.Add(new Span{day=d,a=a,b=a+420000,kind=1});a+=420000;}
      }
   }
   var w=new Dashboard(db,true);
   var legacy=new System.Collections.Generic.List<Span>{
       new Span{day=9,a=0,b=1020,app="chrome.exe"},new Span{day=9,a=1000,b=2000,app="brave.exe"},
       new Span{day=9,a=2000,b=3000,app="brave.exe",site="example.test"}};
   TrimJitter(legacy);
   if(w.Usage(legacy)!=3000||w.Switches(legacy)!=1||w.Sessions(legacy).Count!=2)
      throw new Exception("Foreground overlap or incorrect session count");
   long today=Data.Today*Data.Day,hour=3600000;
   var log=w.power;
   log.events.Add(new PowerEvent(today-hour,1));
   log.events.Add(new PowerEvent(today-hour+1000,0,true));
   log.CorrectClock(today-hour+11000,today+8*hour+10000);
   log.events.Add(new PowerEvent(today+12*hour,2));
   log.events.Add(new PowerEvent(today+12*hour+1000,0));
   log.CorrectClock(today+12*hour+5000,today+13*hour+4000);
   var daily=log.Day(Data.Today,today+19*hour,db.all);
   if(daily.Sum(x=>x.Time)!=19*hour||daily.Where(x=>x.kind==0).Sum(x=>x.Time)!=10*hour||
      daily.Single(x=>x.kind==1).Time!=8*hour||daily.Single(x=>x.kind==2).Time!=hour)
      throw new Exception("Power split, RTC sync and overlap");
   var interrupted=new PowerHistory();
   interrupted.events.Add(new PowerEvent(today,0,true));
   interrupted.events.Add(new PowerEvent(today+5*hour,0,true){unexpected=true});
   var sample=new[]{new Span{day=Data.Today,a=hour,b=2*hour,kind=2},new Span{day=Data.Today,a=hour,b=2*hour,kind=0}};
   var gaps=interrupted.Day(Data.Today,today+6*hour,sample);
   if(gaps.Single(x=>x.kind==3).Time!=3*hour||gaps.Sum(x=>x.Time)!=6*hour)throw new Exception("Outage guessed");
   if(new PowerHistory().Day(Data.Today,today+6*hour,sample).Where(x=>x.kind==0).Sum(x=>x.Time)!=hour)
      throw new Exception("Recorder fallback double counting");
   int renders=0; double width=1180,height=795;
   Action<string> snap=name=>{
       renders++;
       var root=(FrameworkElement)w.Content;var size=new Size(width,height);
       root.Measure(size);root.Arrange(new Rect(size));root.UpdateLayout();
       var image=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);image.Render(root);
       var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(image));
       using(var file=File.Create(Path.Combine(destination,name+".png")))enc.Save(file);
   };
   snap("home");
   var examples=new System.Windows.Controls.StackPanel{Margin=new Thickness(14)};
   foreach(var label in new[]{"App time","Screen on","Inactive Time","PC Locked"}){
      var tip=FindHint((FrameworkElement)w.Content,label);
      if(tip==null||!tip.Text.Any(c=>c>='\u0900'&&c<='\u097F'))throw new Exception("Missing Hindi explanation for "+label);
      examples.Children.Add(w.Space(w.Box(tip,w.paper,12,12,true),0,8));
   }
   w.Content=w.Box(examples,w.bg,0);width=400;height=495;snap("hover-help");
   width=1180;height=795;w.expandedApps=true;w.Go(0);snap("live");w.expandedApps=false;
   for(int i=1;i<=7;i++){w.Go(i);snap("page"+i);}
   w.Go(1,"code.exe");snap("detail");
   w.Go(0);
   w.ChangeView("helpLanguage","en");
   snap("english");
   var english=FindHint((FrameworkElement)w.Content,"Inactive Time");
   if(english==null||!english.Text.Contains("5 minutes"))throw new Exception("English tooltip");
   w.ChangeView("showTips","0");
   snap("tips-off");
   if(FindHint((FrameworkElement)w.Content,"Inactive Time")!=null)throw new Exception("Tooltips still visible");
   w.ChangeView("showTips","1");
   w.ChangeView("theme","Dark");snap("dark");
   for(int i=1;i<=7;i++){w.Go(i);snap("dark"+i);}
   w.Go(1,"code.exe");snap("dark-detail");
   w.Go(6);
   w.Inputs(w.body).OfType<System.Windows.Controls.TextBox>().First().Text="17";
   w.ChangeView("helpLanguage","hi");
   w.ChangeView("theme","Light");
   if(w.Inputs(w.body).OfType<System.Windows.Controls.TextBox>().First().Text!="17")throw new Exception("Lost pending edits");
   db.prefs["theme"]="Light";db.prefs["goal"]="360";
   width=901;height=579;
   for(int i=0;i<=7;i++){w.Go(i);snap("small"+i);}
   w.Go(1,"code.exe");snap("small-detail");
   width=1180;height=795;
   db.prefs.Remove("goal");db.all.Clear();db.events.Clear();db.prefs["theme"]="Light";w.Go(0);snap("empty");
   db.Exec("CREATE TABLE spans(id INTEGER PRIMARY KEY,day INTEGER,a INTEGER,b INTEGER,kind INTEGER,app TEXT,site TEXT,media TEXT)");
   db.Exec("CREATE TABLE settings(k TEXT PRIMARY KEY,v TEXT)");db.Exec("CREATE TABLE events(day INTEGER,t INTEGER,name TEXT)");
   db.Exec("INSERT INTO spans(day,a,b,kind,app,site,media) VALUES(?,0,18000,0,?,'','')",null,Data.Today,"sample.exe");db.Load();
   if(db.all.Count!=1||db.all[0].Time!=18000)throw new Exception("SQLite dashboard read");
   db.Write("idle","10");db.Load();if(db.Number("idle")!=10)throw new Exception("Settings round trip");
   File.WriteAllText(Path.Combine(destination,"result.txt"),"PASS "+renders+" dashboard renders + SQLite checks");
 }
}
}
