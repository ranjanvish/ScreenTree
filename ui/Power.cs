using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ScreenTree {
partial class Dashboard {
 PowerHistory power=new PowerHistory();
 DateTime nextPowerRead=DateTime.MinValue;
 bool readingPower;
 long powerNow;
 Dictionary<long,List<Span>> powerDays=new Dictionary<long,List<Span>>();
 readonly string[] modes={"PC on","PC off","Sleep","Unknown"};
 readonly string[] powerColors={"#819BC2","#B49786",Olive,"#98949F"};
 void LoadPower(){
    powerNow=testing?Data.Today*Data.Day+19*3600000:Data.Now;
    powerDays.Clear();
    if(testing||readingPower||DateTime.UtcNow<nextPowerRead)return;
    RefreshPower();
 }
 async void RefreshPower(){
    readingPower=true;
    try{power=await Task.Run(()=>PowerHistory.Read());}
    catch{power=new PowerHistory{unavailable=true};}
    finally{readingPower=false;nextPowerRead=DateTime.UtcNow.AddSeconds(45);}
    if(page==7&&IsLoaded)Safe(()=>Render(true));
 }
 List<Span> PowerRows(long day){
    List<Span> rows;
    if(!powerDays.TryGetValue(day,out rows))
       powerDays.Add(day,rows=power.Day(day,powerNow,DayRows(day)));
    return rows;
 }
 void PowerPage(){
    var rows=PowerRows(selected);
    long start=selected*Data.Day;
    var logs=power.events.Where(x=>x.t>=start&&x.t<start+Data.Day&&x.t<=powerNow).OrderBy(x=>x.t).ToList();
    Func<int,string> total=k=>F(rows.Where(x=>x.kind==k).Sum(x=>x.Time));
    Stats(Stat("PC on",total(0),"Includes locked time"),Stat("PC off",total(1),"Between power events"),
          Stat("Sleep",total(2),"Sleep or hibernate"),Stat("Unknown",total(3),"Unverified gaps"));
    Rail(rows,true);
    var grid=Add(body,GridOf(1,1));
    var left=Col(grid,Space(new StackPanel(),0,0,0,8),0);
    var right=Col(grid,Space(new StackPanel(),0,0,8,0),1);
    var times=Card(left);
    Pair(times,Txt("Power timeline",17,ink,true),Txt("Local time",12,muted),15);
    foreach(var x in rows.Take(capacity)){
       var r=Add(times,Space(GridOf(-17,1,0),5,5));
       Hint(r,modes[x.kind],F(x.Time));Col(r,Dot(powerColors[x.kind]),0);
       var desc=Col(r,new StackPanel(),1);
       Add(desc,Txt(modes[x.kind],14,ink,true));
       Add(desc,Txt(H(x.a)+" – "+H(x.b),12,muted));
       Col(r,Txt(F(x.Time),13,ink,true),2);
    }
    More(times,rows.Count);
    var events=Card(right);
    Pair(events,Txt("Windows events",17,ink,true),Btn("Refresh",()=>{nextPowerRead=DateTime.MinValue;Render(true);}),12);
    var boots=logs.Where(x=>x.boot).ToList();var stops=logs.Where(x=>x.state==1).ToList();
    Info(events,"Boots  /  shutdowns  /  restarts",boots.Count+"  /  "+stops.Count(x=>!x.restart)+"  /  "+stops.Count(x=>x.restart));
    Info(events,"First boot  /  last shutdown",(boots.Count>0?H(boots.First().t-start):"—")+"  /  "+(stops.Count>0?H(stops.Last().t-start):"—"));
    Rule(events);
    if(readingPower)Add(events,Desc("Reading Windows power events…"));
    else if(power.unavailable)Add(events,Desc("Windows events unavailable. Showing recorder evidence only."));
    else if(logs.Count==0)Add(events,Desc("No power changes logged on this date."));
    foreach(var x in logs.Take(capacity))Info(events,x.Name,H(x.t-start));
    More(events,logs.Count);
    Add(events,Space(Desc("Times are estimated from Windows events and recorder history. Unverified gaps stay unknown. A clock adjustment can shift boot or wake times."),6));
 }
}
}
