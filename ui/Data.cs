using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Globalization;
using Microsoft.Win32;
namespace ScreenTree {
public class Span {
 public long day,a,b;
 public int kind;
 public string app="",site="",media="";
 public long Time {get{return b-a;}}
}
public class Marker {
 public long day,t; public string name;
}
public class Backup {
 public int ScreenTree=1;
 public List<Span> spans;
 public List<Marker> events;
}
class Data:IDisposable {
 const string Lib="winsqlite3.dll";
 [DllImport(Lib,CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int sqlite3_open16(string file,out IntPtr db);
 [DllImport(Lib)]static extern int sqlite3_close(IntPtr db);
 [DllImport(Lib)]static extern int sqlite3_busy_timeout(IntPtr db,int ms);
 [DllImport(Lib,CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int sqlite3_prepare16_v2(IntPtr db,string sql,int size,out IntPtr q,IntPtr tail);
 [DllImport(Lib)]static extern int sqlite3_step(IntPtr q);
 [DllImport(Lib)]static extern int sqlite3_finalize(IntPtr q);
 [DllImport(Lib)]static extern IntPtr sqlite3_column_text16(IntPtr q,int c);
 [DllImport(Lib)]static extern long sqlite3_column_int64(IntPtr q,int c);
 [DllImport(Lib,CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int sqlite3_bind_text16(IntPtr q,int ix,string val,int size,IntPtr destroy);
 [DllImport(Lib)]static extern IntPtr sqlite3_errmsg16(IntPtr db);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string cls,string text);
 [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr w,int msg,IntPtr wp,IntPtr lp,int flags,int timeout,out IntPtr result);
 public static long Live(){
    IntPtr w=FindWindow("ScreenTree.Recorder.1",null),res;
    return w!=IntPtr.Zero&&SendMessageTimeout(w,0x800A,IntPtr.Zero,IntPtr.Zero,2,100,out res)!=IntPtr.Zero?res.ToInt64():0;
 }
 public static bool Signal(int n){
    IntPtr w=FindWindow("ScreenTree.Recorder.1",null),res;
    return w!=IntPtr.Zero&&SendMessageTimeout(w,0x8000+n,IntPtr.Zero,IntPtr.Zero,2,3250,out res)!=IntPtr.Zero&&res!=IntPtr.Zero;
 }
 public static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ScreenTree");
 public static DateTime Epoch=new DateTime(1970,1,1);
 public static long Today {get{return (DateTime.Today-Epoch).Days;}}
 public static long Now {get{return (DateTime.Now-Epoch).Ticks/10000;}}
 public const long Day=86400000;
 IntPtr db;
 public List<Span> all=new List<Span>();
 public List<Marker> events=new List<Marker>();
 public Dictionary<string,string> prefs=new Dictionary<string,string>();
 public string Get(string k,string def=""){string v;return prefs.TryGetValue(k,out v)?v:def;}
 public int Number(string k,int def=0){int n;return int.TryParse(Get(k),out n)?n:def;}
 public static string Text(IntPtr q,int i){return Marshal.PtrToStringUni(sqlite3_column_text16(q,i))??"";}
 public static long N(IntPtr q,int i){return sqlite3_column_int64(q,i);}
 void Check(int ret){if(ret!=0)throw new IOException(Marshal.PtrToStringUni(sqlite3_errmsg16(db)));}
 public Data(string file){Check(sqlite3_open16(file,out db));sqlite3_busy_timeout(db,2000);Exec("PRAGMA secure_delete=ON");}
 public void Dispose(){if(db!=IntPtr.Zero)sqlite3_close(db);db=IntPtr.Zero;}
 public void Exec(string sql,Action<IntPtr> callback=null,params object[] parameters){
    IntPtr q;
    Check(sqlite3_prepare16_v2(db,sql,-1,out q,IntPtr.Zero));
    try{
        int i=1;foreach(var p in parameters)Check(sqlite3_bind_text16(q,i++,Convert.ToString(p,CultureInfo.InvariantCulture),-1,new IntPtr(-1)));
        int r;while((r=sqlite3_step(q))==100){if(callback!=null)callback(q);}if(r!=101)Check(r);
    }finally{sqlite3_finalize(q);}
 }
 public void Load(){
    long d=Today;
    var a=new List<Span>();var b=new List<Marker>();var p=new Dictionary<string,string>();
    Exec("BEGIN");
    try{
      Exec("SELECT day,a,b,kind,app,site,media FROM spans WHERE day BETWEEN ? AND ? ORDER BY day,a,id",q=>a.Add(new Span{day=N(q,0),a=N(q,1),b=N(q,2),kind=(int)N(q,3),app=Text(q,4),site=Text(q,5),media=Text(q,6)}),d-6,d);
      Exec("SELECT day,t,name FROM events WHERE day BETWEEN ? AND ? ORDER BY day,t",q=>b.Add(new Marker{day=N(q,0),t=N(q,1),name=Text(q,2)}),d-6,d);
      Exec("SELECT k,v FROM settings",q=>p[Text(q,0)]=Text(q,1));
      Exec("COMMIT");all=a;events=b;prefs=p;
    }catch{Exec("ROLLBACK");throw;}
 }
 public void Write(string k,string v){
   Exec("INSERT OR REPLACE INTO settings VALUES(?,?)",null,k,v);prefs[k]=v;
 }
 public void Save(params string[] pairs){
    Exec("BEGIN IMMEDIATE");
    try{for(int n=0;n<pairs.Length;n+=2)Write(pairs[n],pairs[n+1]);Exec("COMMIT");}
    catch{Exec("ROLLBACK");throw;}
    Signal(3);
 }
 public void Export(string file,bool csv){
    Signal(4);Load();
    if(!csv){File.WriteAllText(file,Json().Serialize(new Backup{spans=all,events=events}),new UTF8Encoding(false));return;}
    using(var w=new StreamWriter(file,false,new UTF8Encoding(true))){
      w.WriteLine("LocalDate,Start,End,DurationMilliseconds,State,Application,Domain,BackgroundMedia,Event");
      foreach(var s in all)w.WriteLine(string.Join(",",Date(s.day),Time(s.a),Time(s.b),s.Time,States[s.kind],Field(s.app),Field(s.site),Field(s.media),""));
      foreach(var m in events)w.WriteLine(Date(m.day)+","+Time(m.t)+",,,,,,,"+Field(m.name));
    }
 }
 static string Field(string text){
    if(!string.IsNullOrEmpty(text)&&"=+-@\t\r\n".Contains(text[0]))text="'"+text;
    return "\""+text.Replace("\"","\"\"")+"\"";
 }
 static string Time(long t){return t==Day?"24:00:00.000":TimeSpan.FromMilliseconds(t).ToString(@"hh\:mm\:ss\.fff");}
 static string Date(long d){return Epoch.AddDays(d).ToString("yyyy-MM-dd");}
 public static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=128*1024*1024,RecursionLimit=12};}
 public void Replace(string path){
    Backup copy=path==null?new Backup{spans=new List<Span>(),events=new List<Marker>()}:Json().Deserialize<Backup>(File.ReadAllText(path));
    if(copy==null||copy.ScreenTree!=1||copy.spans==null||copy.events==null)throw new InvalidDataException("Invalid ScreenTree backup.");
    long now=Today;
    var kept=copy.spans.Where(s=>s.day>=now-6&&s.day<=now).ToList();
    if(path!=null&&kept.Count==0)throw new InvalidDataException("No records within the current seven days.");
    if(kept.Any(s=>s.a<0||s.b>Day||s.a>=s.b||s.kind<0||s.kind>7||s.app.Length>512||s.site.Length>253||s.media.Length>256))throw new InvalidDataException("Invalid record.");
    if(!Signal(4))throw new IOException("Start ScreenTree before changing history.");
    Exec("BEGIN IMMEDIATE");
    try{
      Exec("DELETE FROM spans");Exec("DELETE FROM events");
      foreach(var s in kept)Exec("INSERT INTO spans(day,a,b,kind,app,site,media) VALUES(?,?,?,?,?,?,?)",null,s.day,s.a,s.b,s.kind,s.app,s.site,s.media);
      foreach(var m in copy.events.Where(e=>e.day>=now-6&&e.day<=now&&e.t>=0&&e.t<Day&&e.name.Length<=48))Exec("INSERT INTO events VALUES(?,?,?)",null,m.day,m.t,m.name);
      Exec("COMMIT");
    }catch{Exec("ROLLBACK");throw;}
    Signal(6);Exec("PRAGMA wal_checkpoint(TRUNCATE)");Load();
 }
 public static string[] States={"App use","Inactive Time","PC Locked","Display off","Sleep","Paused","Excluded","Unknown"};
 public static string Bin=AppDomain.CurrentDomain.BaseDirectory;
 public static bool AutoStart {get{return SignIn.Enabled;} set{SignIn.Configure(Bin,value);}}
 public void Sites(bool enabled){
    string file=Path.Combine(Folder,"native-host.json");
    if(enabled){
       string host=Path.Combine(Bin,"ScreenTree.Bridge.exe");
       if(!File.Exists(host))throw new FileNotFoundException(host);
       File.WriteAllText(file,Json().Serialize(new {name="local.screentree.bridge",description="ScreenTree local domain bridge",path=host,type="stdio",allowed_origins=new[]{"chrome-extension://onigfhfligoedaepbagmakaihmdlcede/"}}),new UTF8Encoding(false));
    }
    foreach(var b in new[]{@"Google\Chrome",@"Microsoft\Edge"}){
       string key=@"Software\"+b+@"\NativeMessagingHosts\local.screentree.bridge";
       if(enabled){using(var reg=Registry.CurrentUser.CreateSubKey(key))reg.SetValue("",file);}
       else Registry.CurrentUser.DeleteSubKey(key,false);
    }
    Save("sites",enabled?"1":"0");
 }
}
}
