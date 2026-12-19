using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics.Eventing.Reader;

namespace ScreenTree {
class PowerEvent {
 public long t;
 public int state;
 public bool boot,unexpected,adjusted,restart;
 public PowerEvent(long time,int mode,bool start=false){t=time;state=mode;boot=start;}
 public string Name {get{
    var name=boot?(unexpected?"Boot after unexpected shutdown":"Boot"):
       state==1?(restart?"Restart":"Shutdown"):state==2?"Sleep":"Wake";
    return name+(adjusted?"  ·  clock adjusted":"");
 }}
}
class PowerHistory {
 public List<PowerEvent> events=new List<PowerEvent>();
 public bool unavailable;
 // Record order matters. On some PCs the clock still shows yesterday at
 // boot or wake, and is synchronized a few seconds later.
 public void CorrectClock(long oldTime,long newTime){
    var last=events.LastOrDefault();
    if(last==null||last.state!=0||oldTime<last.t||oldTime-last.t>180000||Math.Abs(newTime-oldTime)<1500)return;
    long candidate=last.t+(newTime-oldTime);
    if(events.Count>1&&candidate<events[events.Count-2].t)return;
    last.t=candidate;last.adjusted=true;
 }
 static long Stamp(DateTime dt){return (dt.ToLocalTime()-Data.Epoch).Ticks/10000;}
 public static PowerHistory Read(){
    const string xpath="*[System[TimeCreated[timediff(@SystemTime) <= 864000000] and ("+
       "(Provider[@Name='Microsoft-Windows-Kernel-General'] and (EventID=12 or EventID=13 or EventID=1)) or "+
       "(Provider[@Name='Microsoft-Windows-Kernel-Power'] and (EventID=41 or EventID=42 or EventID=107)) or "+
       "(Provider[@Name='User32'] and EventID=1074))]]";
    var result=new PowerHistory();
    var raw=new List<Tuple<int,long,long>>();
    try{
       var query=new EventLogQuery("System",PathType.LogName,xpath){ReverseDirection=true};
       using(var reader=new EventLogReader(query)){
          while(raw.Count<2048){
             using(var e=reader.ReadEvent()){
                if(e==null)break;
                if(!e.TimeCreated.HasValue)continue;
                long at=Stamp(e.TimeCreated.Value),extra=0;
                if(e.Id==1){
                    var values=e.Properties;
                    if(values.Count<2||!(values[0].Value is DateTime)||!(values[1].Value is DateTime))continue;
                    at=Stamp((DateTime)values[0].Value);extra=Stamp((DateTime)values[1].Value);
                }else if(e.Id==1074){
                    var values=e.Properties;
                    if(values.Count>4&&string.Equals(values[4].Value as string,"restart",StringComparison.OrdinalIgnoreCase))extra=1;
                }
                raw.Add(Tuple.Create(e.Id,at,extra));
             }
          }
       }
    }catch(Exception){result.unavailable=true;return result;}
    raw.Reverse();
    long restartAt=0;
    foreach(var entry in raw){
       long t=entry.Item2;var last=result.events.LastOrDefault();
       switch(entry.Item1){
          case 1: result.CorrectClock(entry.Item3,t);break;
          case 12: result.events.Add(new PowerEvent(t,0,true));restartAt=0;break;
          case 41: if(last!=null&&last.boot)last.unexpected=true;break;
          case 1074: restartAt=entry.Item3==1?t:0;break;
          case 13: result.events.Add(new PowerEvent(t,1){restart=t>=restartAt&&t-restartAt<600000});break;
          case 42: result.events.Add(new PowerEvent(t,2));break;
          case 107: result.events.Add(new PowerEvent(t,0));break;
       }
    }
    result.unavailable=result.events.Count==0;
    return result;
 }

 // Partition the elapsed part of a local day. Confirmed power transitions
 // take precedence over recorder snapshots taken before the clock was set.
 public List<Span> Day(long d,long now,IEnumerable<Span> records){
    long start=d*Data.Day,end=Math.Min(Data.Day,now-start);
    var output=new List<Span>();
    if(end<=0)return output;
    var changes=new SortedDictionary<long,int[]>();
    Action<long,int,int> mark=(at,k,n)=>{
       int[] delta;
       if(!changes.TryGetValue(at,out delta))changes.Add(at,delta=new int[5]);
       delta[k]+=n;
    };
    Action<long,long,int> range=(a,b,k)=>{
       a=Math.Max(0,a);b=Math.Min(end,b);
       if(a>=b)return;
       mark(a,k,1);mark(b,k,-1);
    };
    mark(0,0,0);mark(end,0,0);
    for(int i=0;i<events.Count;i++){
       var a=events[i];var b=i+1<events.Count?events[i+1]:null;
       if(a.t>=start+end||(b!=null&&b.t<=start))continue;
       if(a.state==1&&b!=null&&b.boot&&!b.unexpected)range(a.t-start,b.t-start,1);
       if(a.state==2&&b!=null&&b.state==0&&!b.boot)range(a.t-start,b.t-start,2);
       if(a.state==0){
          if(b==null)range(a.t-start,now-start,0);
          else if(!b.boot&&b.state!=0)range(a.t-start,b.t-start,0);
          else if(b.boot){
             // A second boot without a shutdown only proves uptime as
             // far as the last recorded interval in the preceding run.
             var stop=records.Where(x=>x.day==d&&x.kind!=7&&x.b+start<=b.t&&x.b+start>=a.t)
                             .Select(x=>x.b).DefaultIfEmpty(0).Max();
             range(a.t-start,stop,0);
          }
       }
    }
    foreach(var s in records.Where(x=>x.day==d&&x.kind!=7))
       range(s.a,s.b,s.kind==4?4:3);
    var counts=new int[5];long prev=0;
    foreach(var item in changes){
       if(item.Key>prev){
          int k=counts[1]>0?1:counts[2]>0?2:counts[0]>0?0:counts[4]>0?2:counts[3]>0?0:3;
          var tail=output.LastOrDefault();
          if(tail!=null&&tail.kind==k)tail.b=item.Key;
          else output.Add(new Span{day=d,a=prev,b=item.Key,kind=k});
       }
       for(int i=0;i<counts.Length;i++)counts[i]+=item.Value[i];
       prev=item.Key;
    }
    return output;
 }
}
}
