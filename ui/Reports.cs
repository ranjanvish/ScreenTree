using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;
using UI=System.Windows.FrameworkElement;
namespace ScreenTree {
partial class Dashboard{
 string[] cats={"Development","Design","Video editing","Browsing","Communication","Entertainment","Gaming","Productivity","System","Other"};
 // Darker ink mixtures keep app categories distinct from the device states.
 readonly string[] hues={Olive,Penna,"#B08773","#677991","#A49498","#C8987B","#A5ACA1","#AC9682","#777479","#838B97"};
 readonly string[] stateHues={Penna,Sand,Olive,"#555359","#828AA0","#AA9389","#BCADA2","#A2A1A6"};
 string Contrast(string color){
    var c=(Color)ColorConverter.ConvertFromString(color);
    Func<byte,double> y=v=>v<11?v/3294.6:Math.Pow((v/255d+.055)/1.055,2.4);
    double light=.2126*y(c.R)+.7152*y(c.G)+.0722*y(c.B);
    return light>.25?Umbra:Porcelain;
 }
 string Category(string id){
    string cat=db.Get("cat:"+id);if(cats.Contains(cat))return cat;
    string[] keys={"code|devenv|studio64|idea64|terminal|pycharm|codex|powershell|cmd.exe","figma|photoshop|illustrator|blender|canva","premiere|afterfx|resolve|capcut|vegas","chrome|firefox|msedge|brave|opera|vivaldi","whatsapp|slack|teams|telegram|discord|zoom","vlc|spotify|netflix|wmplayer|music","steam|xbox|epicgames|valorant|minecraft","winword|excel|powerpnt|notepad|onenote|acrobat","explorer|settings|taskmgr|searchhost|screentree|shellexperience"};
    for(int i=0;i<keys.Length;i++)if(keys[i].Split('|').Any(id.Contains))return cats[i];
    return cats.Last();
 }
 string CatColor(string category){int i=Array.IndexOf(cats,category);return hues[i<0?9:i];}
 string ColorOf(Span s){return s.kind==0?CatColor(Category(s.app)):stateHues[s.kind];}
 List<Span> DayRows(long d){return db.all.Where(x=>x.day==d).ToList();}
 // Pre-3.3 builds could reopen a few milliseconds on a queued focus
 // event. Trim those edges in the dashboard only, never in stored history.
 static void TrimJitter(List<Span> rows){
    long day=-1,end=0;
    foreach(var s in rows){
       if(s.day!=day){day=s.day;end=0;}
       if(s.a<end&&end-s.a<=1500)s.a=Math.Min(s.b,end);
       end=Math.Max(end,s.b);
    }
    rows.RemoveAll(x=>x.b<=x.a);
 }
 long Usage(IEnumerable<Span> rows){return rows.Where(x=>x.kind==0).Sum(x=>x.Time);}
 long Screen(IEnumerable<Span> rows){return rows.Where(x=>x.kind!=3&&x.kind!=4&&x.kind!=5&&x.kind!=7).Sum(x=>x.Time);}
 List<Span> Sessions(IEnumerable<Span> rows){
   var r=new List<Span>();
   foreach(var s in rows.Where(x=>x.kind==0)){
     var p=r.LastOrDefault();
     if(p!=null&&p.day==s.day&&p.b==s.a&&s.app==p.app)p.b=s.b;
     else r.Add(new Span{day=s.day,a=s.a,b=s.b,app=s.app});
   }return r;
 }
 void WeekStrip(){
   var g=GridOf(1,1,1,1,1,1,1);
   Add(body,Space(Box(g,paper,22,5),0,15));
   for(int i=0;i<7;i++){
     long d=Data.Today-6+i;bool on=d==selected;
     var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
     var n=Txt((d==Data.Today?"Today":Label(d,"ddd"))+"  "+Label(d,"dd"),13,on?activeInk:ink,true);
     n.HorizontalAlignment=HorizontalAlignment.Center;Add(stack,n);
     var records=DayRows(d);
     long total=page==7?PowerRows(d).Where(x=>x.kind==0).Sum(x=>x.Time):
       app!=""?Usage(records.Where(x=>x.app==app)):Usage(records);
     bool empty=page==7?PowerRows(d).All(x=>x.kind==3):records.Count==0;
     var hint=Txt(empty?"—":F(total,false),12,on?activeInk:muted);
     hint.HorizontalAlignment=HorizontalAlignment.Center;Add(stack,Space(hint,4));
     var tile=Box(stack,on?activeBg:paper,18,0);tile.Height=57;
     if(ShowTips)tile.ToolTip=Label(d,"dddd, d MMMM")+"  •  "+(empty?(English?"No records":"कोई रिकॉर्ड नहीं"):(page==7?"PC on":app!=""?TitleOf(app):"App time")+"  "+F(total));
     Col(g,Space(Click(tile,()=>Day(d),on?activeBg:subtle),0,0,1,1),i);
   }
 }
 UI Meter(double ratio,string color,int h=6){
   var track=new Grid{Height=h};ratio=Math.Min(1,Math.Max(0,ratio));
   Add(track,new Border{Background=B(subtle),CornerRadius=new CornerRadius(h/2.0)});
   if(ratio>0){var g=Add(track,GridOf(Math.Max(.001,ratio),Math.Max(.00001,1-ratio)));
   Col(g,new Border{Background=B(color),CornerRadius=new CornerRadius(h/2.0)},0);}
   return track;
 }
 Viewbox Adaptive(UI child){
   return new Viewbox{Child=child,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,
       HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};
 }
 class StatTile {
   public string label,value,hint;
 }
 StatTile Stat(string name,string value,string extra=null,bool lead=false){
    return new StatTile{label=name,value=value,hint=extra};
 }
 string TileGlyph(string name){
   switch(name){
     case "App time":case "Selected day":case "7-day app time":return "\uE917";
     case "Inactive Time":return "\uE823";
     case "PC on":case "Screen on":return "\uE7F4";
     case "PC off":return "\uE7E8";
     case "Sleep":return "\uE708";
     case "Unknown":return "\uE9CE";
     case "PC Locked":return "\uE72E";
     case "Past 7 days":case "Daily average":return "\uE787";
     case "Longest session":return "\uE916";
     case "First / last":return "\uE8AB";
     default:return "\uECA5";
   }
 }
 void Stats(params StatTile[] stats){
   bool main=page==0;
   var fills=new[]{Penna,Hudson,Sand,Olive};
   var row=Add(body,Space(main?GridOf(1.91,1.1,1,1):GridOf(1,1,1,1),0,15));
   for(int i=0;i<stats.Length;i++){
      var item=stats[i];bool hero=i==0&&main;
      string fill=dark&&!hero?Mix(Umbra,fills[i],.23):fills[i];
      string text=dark&&!hero?Porcelain:Umbra;
      var wrap=new Grid{Height=139};
      if(hero){
         var art=Col(wrap,Botanical(),0);
         art.Width=156;art.MaxHeight=133;
         wrap.SizeChanged+=(s,e)=>art.Width=Math.Min(180,e.NewSize.Width*.46);
      }
      var inner=Add(wrap,new StackPanel{Margin=new Thickness(hero?19:15,hero?16:18,hero?9:14,0),VerticalAlignment=VerticalAlignment.Top});
      var head=Row();Add(inner,Adaptive(head));
      var sym=Symbol(TileGlyph(item.label),text,15);sym.HorizontalAlignment=HorizontalAlignment.Center;
      var pill=Box(sym,hero||!dark?"#50FFFFFF":"#20FFFFFF",15);
      pill.Width=pill.Height=29;
      Add(head,pill);var caption=Add(head,Space(Txt(item.label,13,text,true),0,0,8));
      if(!hero)wrap.SizeChanged+=(s,e)=>{
         bool narrow=e.NewSize.Width<148;
         pill.Visibility=narrow?Visibility.Collapsed:Visibility.Visible;
         caption.Margin=new Thickness(narrow?0:8,0,0,0);
         head.Height=29;
      };
      var v=Txt(item.value,hero?35:24,text,true);
      if(hero){
        var t=item.value.Split(' ');
        if(t.Length>1&&t.Last().EndsWith("s")){
           v.Text=string.Join(" ",t.Take(t.Length-1));
           v.Inlines.Add(new System.Windows.Documents.Run("  "+t.Last()){FontSize=17,FontWeight=FontWeights.Medium});
        }
      }
      var number=Adaptive(v);
      if(hero)wrap.SizeChanged+=(s,e)=>number.MaxWidth=Math.Max(80,e.NewSize.Width*.60-16);
      var numSlot=Add(inner,Space(new Grid{Height=hero?51:43},hero?4:7,hero?4:7));
      Add(numSlot,number);
      if(!string.IsNullOrEmpty(item.hint)){
        var hint=Txt(item.hint,12,text);
        if(hero)wrap.SizeChanged+=(s,e)=>hint.MaxWidth=Math.Max(64,e.NewSize.Width*.55);
        hint.HorizontalAlignment=HorizontalAlignment.Left;
        Add(inner,Adaptive(hint));
      }
      if(hero&&db.Number("goal")>0){
        var progress=Meter((double)Usage(DayRows(selected))/(db.Number("goal")*60000L),Umbra,4);
        progress.Width=102;progress.HorizontalAlignment=HorizontalAlignment.Left;
        Add(inner,Space(progress,5));
      }
      var tile=Box(wrap,fill,23);if(testing&&Meaning(item.label)=="")throw new Exception("Missing tooltip for "+item.label);
      Hint(tile,item.label,item.value);
      Col(row,Space(tile,0,0,i==0?0:6,i==stats.Length-1?0:6),i);
   }
 }
 void Overview(){
    var rows=DayRows(selected);
    long active=Usage(rows),on=Screen(rows);
    int goal=db.Number("goal");
    var lead=Stat("App time",F(active),goal>0?"Goal  "+F(goal*60000L,false):Sessions(rows).Count+" sessions",true);
    Stats(lead,Stat("Screen on",F(on),"Includes inactive time"),Stat(Data.States[1],F(rows.Where(s=>s.kind==1).Sum(s=>s.Time)),"No interaction"),Stat(Data.States[2],F(rows.Where(s=>s.kind==2).Sum(s=>s.Time)),db.events.Count(m=>m.day==selected&&m.name=="Unlock")+" unlocks"));
    LiveBar();
    Rail(rows);
    var g=Add(body,GridOf(1.37,1));var left=new StackPanel();var right=new StackPanel();
    Col(g,Space(left,0,0,0,8),0);Col(g,Space(right,0,0,8,0),1);
    var apps=Card(left);Pair(apps,Txt("Most used apps",18,ink,true),Btn("View all",()=>Go(1)),10);
    AppList(apps,rows,5);
    var details=Card(right);
    Add(details,Space(Txt("Day at a glance",18,ink,true),5,14));
    var times=rows.Where(s=>s.kind==0).ToList();
    Info(details,"First activity",times.Count>0?H(times.First().a):"—");
    Info(details,"Last activity",times.Count>0?H(times.Last().b):"—");
    Info(details,"App switches",Switches(rows).ToString());
    Info(details,"Longest session",F(Sessions(rows).Select(x=>x.Time).DefaultIfEmpty().Max(),false));
    Info(details,"Display off",F(rows.Where(s=>s.kind==3).Sum(s=>s.Time)));
    Info(details,"Sleep",F(rows.Where(s=>s.kind==4).Sum(s=>s.Time)));
    Info(details,"Recording starts",db.events.Count(m=>m.day==selected&&m.name=="Started").ToString());
    Info(details,"Excluded / paused",F(rows.Where(s=>s.kind==5||s.kind==6).Sum(s=>s.Time),false));
    Add(details,Space(Btn("PC on, off & gaps   ↗",()=>Go(7)),4));
    var media=rows.Where(x=>x.media!="").GroupBy(x=>x.media).OrderByDescending(gp=>gp.Sum(x=>x.Time)).ToList();
    if(media.Count>0){var audio=Card(body);Add(audio,Space(Txt("Background playback  ·  separate from app time",15,ink,true),0,14));foreach(var m in media)Info(audio,m.Key,F(m.Sum(x=>x.Time)));}
 }
 void Info(Panel parent,string key,string value){
    var row=Pair(parent,Txt(key,13,muted),Txt(value,13,ink,true),11);
    Hint(row,key,value);
 }
 void Rail(List<Span> rows,bool pc=false){
    var p=Card(body,18);
    Func<Span,string> hue=x=>pc?powerColors[x.kind]:ColorOf(x);
    Func<Span,string> label=x=>pc?modes[x.kind]:x.kind==0?Category(x.app):Data.States[x.kind];
    Pair(p,Txt(pc?"24-hour power activity":"24-hour activity",18,ink,true),pc?(UI)Txt(selected==Data.Today?"Through "+H(powerNow%Data.Day):"Full day",13,muted):page==2?(UI)Txt("Local time",13,muted):Btn("Timeline   ↗",()=>Go(2)),12);
    var plot=new Grid{Height=30,ClipToBounds=true,Background=B(line)};
    Add(p,plot);
    plot.SizeChanged+=(s,e)=>{
       plot.Children.Clear();var draw=new DrawingVisual();double w=plot.ActualWidth;
       plot.Clip=new RectangleGeometry(new Rect(0,0,w,30),10,10);
       using(var dc=draw.RenderOpen()){
          foreach(var x in rows)dc.DrawRectangle(B(hue(x)),null,new Rect(w*x.a/Data.Day,0,Math.Max(1,w*x.Time/Data.Day),30));
          for(int i=1;i<24;i++)dc.DrawRectangle(B(paper),null,new Rect(w*i/24,0,1.5,30));
       }
       var holder=new DrawingBrush(draw.Drawing){Viewbox=new Rect(0,0,w,30),ViewboxUnits=BrushMappingMode.Absolute,Stretch=Stretch.Fill};
       Add(plot,new Border{Background=holder,IsHitTestVisible=false});
    };
    if(ShowTips)plot.MouseMove+=(s,e)=>{var t=e.GetPosition(plot).X/Math.Max(plot.ActualWidth,1)*Data.Day;
      var found=rows.FirstOrDefault(x=>x.a<=t&&x.b>t);
      plot.ToolTip=found==null?H((long)t)+(pc?(English?"   •   Later today":"   •   आज का बाकी समय"):(English?"   •   No record":"   •   कोई रिकॉर्ड नहीं")):H(found.a)+" – "+H(found.b)+"   "+(!pc&&found.kind==0?TitleOf(found.app):label(found))+
        (pc||found.kind!=0?"\n"+Meaning(label(found)).Replace("। ","।\n"):"");};
    var hours=Add(p,Space(new Canvas{Height=15},6,10));
    var stamps=Enumerable.Range(0,7).Select(i=>Add(hours,Txt((i*4).ToString("00")+":00",11,muted))).ToArray();
    hours.SizeChanged+=(s,e)=>{for(int i=0;i<=6;i++)Canvas.SetLeft(stamps[i],Math.Min(hours.ActualWidth-stamps[i].DesiredSize.Width,Math.Max(0,hours.ActualWidth*i/6-stamps[i].DesiredSize.Width/2)));};
    var labels=Add(p,new WrapPanel());
    foreach(var cat in rows.GroupBy(label).OrderByDescending(g=>g.Sum(s=>s.Time))){
       var r=Add(labels,Space(Row(),2,2,0,14));Hint(r,cat.Key,F(cat.Sum(s=>s.Time)));Add(r,Dot(hue(cat.First())));Add(r,Space(Txt(cat.Key+(pc?"":"  "+F(cat.Sum(s=>s.Time),false)),12,muted),0,0,6));
    }
    if(rows.Count==0)Add(p,Desc("No activity recorded for this date."));
 }
 void AppList(StackPanel parent,List<Span> rows,int limit,bool detail=false){
    var sessions=Sessions(rows);
    var list=sessions.GroupBy(s=>s.app).OrderByDescending(g=>g.Sum(x=>x.Time)).ToList();
    long total=Usage(rows);
    if(list.Count==0)Add(parent,Space(Desc("No app sessions yet. Recorded usage will appear here."),12,10));
    foreach(var group in list.Take(limit)){
      var id=group.Key;var category=Category(id);var n=group.Sum(x=>x.Time);
      var grid=GridOf(-47,1,0);var icon=Col(grid,AppIcon(id),0);icon.HorizontalAlignment=HorizontalAlignment.Left;
      var mid=Col(grid,Space(new StackPanel(),0,0,0,15),1);
      Add(mid,Txt(TitleOf(id),14,ink,true));
      if(detail)Add(mid,Space(Txt(category+"   •   "+group.Count()+" sessions   •   "+id,12,muted),3));
      Add(mid,Space(Meter((double)n/total,CatColor(category),6),7));
      var t=Col(grid,Txt(F(n),14,ink,true),2);t.VerticalAlignment=VerticalAlignment.Center;
      var row=Box(grid,paper,13,7);Hint(row,id,group.Count()+" sessions   •   "+n.ToString("N0")+" ms",English?"A session is one uninterrupted visit. Click to see time by day and each session.":"एक सेशन यानी इस ऐप का लगातार इस्तेमाल। दिनवार समय और सेशन देखने के लिए क्लिक करें।");
      Add(parent,Click(row,()=>Go(1,id)));
    }
 }
 void Apps(){
    LiveBar();
    var p=Card(body);var rows=DayRows(selected);
    Pair(p,Section("Time by application","\uECA5",Penna),Txt(F(Usage(rows))+" total",14,primary,true),12);
    AppList(p,rows,99999,true);
    var other=db.all.Where(x=>x.kind==0).Select(x=>x.app).Concat(db.prefs.Keys.Where(k=>k.StartsWith("hide:")||k.StartsWith("limit:")||k.StartsWith("focus:")||k.StartsWith("keep:")).Select(k=>k.Substring(k.IndexOf(':')+1))).Distinct().Except(rows.Select(x=>x.app)).ToArray();
    if(other.Length>0){var edit=Card(body);Add(edit,Space(Txt("Other apps & saved rules",16,ink,true),0,12));var r=Add(edit,new WrapPanel());foreach(var id in other)Add(r,Space(Btn(TitleOf(id),()=>Go(1,id)),0,8,0,8));}
 }
 void Timeline(){
   var rows=DayRows(selected);Rail(rows);
   var list=new List<Tuple<long,long,string,string,string>>();
   var stops=db.events.Where(x=>x.day==selected&&
      (x.name=="Recorder update"||x.name=="Exited from tray"||x.name.StartsWith("Windows ")||x.name=="Stopped")).ToList();
   Func<long,string> gap=at=>{
      var reason=stops.LastOrDefault(x=>Math.Abs(x.t-at)<1000);
      if(reason==null)return "No recording";
      return reason.name=="Stopped"?"Recorder stopped":reason.name;
   };
   long last=0;
   foreach(var s in rows){
     if(s.a>last+1000)list.Add(Tuple.Create(last,s.a,gap(last),"",line));
     list.Add(Tuple.Create(s.a,s.b,s.kind==0?TitleOf(s.app):Data.States[s.kind],s.site,ColorOf(s)));
     last=Math.Max(last,s.b);
   }
   var end=selected<Data.Today?Data.Day:DateTime.Now.TimeOfDay.Ticks/10000;
   if(end-last>10000)list.Add(Tuple.Create(last,end,gap(last),"",line));
   foreach(var m in db.events.Where(x=>x.day==selected))list.Add(Tuple.Create(m.t,m.t,m.name,"",primary));
   var p=Card(body);
   Pair(p,Section("Sessions & device events","\uE823",Hudson),Txt("Newest first",12,muted),12);
   foreach(var s in list.OrderByDescending(x=>x.Item1).Take(capacity)){
     var r=Add(p,Space(GridOf(-20,-175,1,0),8,8));
     Hint(r,s.Item3,s.Item2>s.Item1?F(s.Item2-s.Item1):H(s.Item1));
     Col(r,Dot(s.Item5),0);Col(r,Txt(H(s.Item1)+(s.Item2==s.Item1?"":"   –   "+H(s.Item2)),13,muted),1);
     Col(r,Txt(s.Item3+(s.Item4==""?"":"    /    "+s.Item4),14,ink,s.Item1!=s.Item2),2);
     Col(r,Txt(s.Item1==s.Item2?"Event":F(s.Item2-s.Item1),13,muted),3);
   }
   More(p,list.Count);
 }
 void More(Panel p,int count){if(count>capacity)Add(p,Space(Btn("Show more  ·  "+(count-capacity)+" left",()=>{capacity+=100;Render(true);}),10));}
 void Week(){
    var all=db.all;long total=Usage(all);var days=Enumerable.Range(0,7).Select(i=>Data.Today-6+i).ToList();
    var amounts=days.Select(d=>Usage(DayRows(d))).ToArray();
    int measured=all.Select(x=>x.day).Distinct().Count();
    Stats(Stat("7-day app time",F(total,false),measured+" dates recorded",true),Stat("Daily average",F(total/Math.Max(1,measured),false),"Recorded days"),Stat("Screen on",F(Screen(all),false)),Stat("Apps used",all.Where(x=>x.kind==0).Select(x=>x.app).Distinct().Count().ToString()));
    var chart=Card(body);
    var peak=all.Where(x=>x.kind==0).SelectMany(s=>Enumerable.Range((int)(s.a/3600000),(int)((s.b-1)/3600000-s.a/3600000+1)).Select(i=>new {hour=i,time=Math.Min(s.b,(i+1)*3600000L)-Math.Max(s.a,i*3600000L)})).GroupBy(x=>x.hour).OrderByDescending(g=>g.Sum(x=>x.time)).FirstOrDefault();
    Pair(chart,Txt("Daily app time",17,ink,true),Txt(peak==null?"":"Busiest hour   "+peak.Key.ToString("00")+":00 – "+(peak.Key+1).ToString("00")+":00",13,muted),15);
    var columns=Add(chart,GridOf(1,1,1,1,1,1,1));int k=0;
    foreach(var d in days){
       long n=amounts[k];var col=new StackPanel{VerticalAlignment=VerticalAlignment.Bottom};
       var value=Txt(DayRows(d).Count==0?"—":F(n,false),13,ink,true);value.HorizontalAlignment=HorizontalAlignment.Center;Add(col,value);
       Add(col,Space(new Border{Height=3+110d*n/Math.Max(1,amounts.Max()),Width=40,CornerRadius=new CornerRadius(21),Background=B(n==0?line:d==Data.Today?activeBg:Penna)},7,7));
       var day=Txt(Label(d,"ddd  dd"),13,muted);day.HorizontalAlignment=HorizontalAlignment.Center;Add(col,day);
       var bar=Click(Box(col,paper,17,6),()=>Day(d));
       Hint(bar,Label(d),value.Text,English?"Total app time for this date. Click to open the daily report.":"इस दिन सभी ऐप का कुल इस्तेमाल। दिन की पूरी रिपोर्ट देखने के लिए क्लिक करें।");
       Col(columns,bar,k++);
    }
    var grid=Add(body,GridOf(1,1));var a=Col(grid,Space(new StackPanel(),0,0,0,8),0);var b=Col(grid,Space(new StackPanel(),0,0,8,0),1);
    var popular=Card(a);Add(popular,Space(Txt("Top 10 apps",18,ink,true),0,12));AppList(popular,all,10);
    var cats=Card(b);Add(cats,Space(Txt("Time by category",18,ink,true),0,17));
    foreach(var g in all.Where(x=>x.kind==0).GroupBy(x=>Category(x.app)).OrderByDescending(x=>x.Sum(z=>z.Time))){
      var n=g.Sum(x=>x.Time);Info(cats,g.Key,F(n,false));Add(cats,Space(Meter((double)n/total,CatColor(g.Key)),0,14));
    }
    if(!all.Any(x=>x.kind==0))Add(cats,Desc("Waiting for your first session."));
 }
}
}
