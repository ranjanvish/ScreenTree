using System;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Globalization;
using Brush=System.Windows.Media.Brush;
using UI=System.Windows.FrameworkElement;
namespace ScreenTree {
partial class Dashboard:Window {
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr h,int n);
 const string Caption="ScreenTree  •  Digital wellbeing";
 Data db;
 ScrollViewer scroll;
 StackPanel body;
 long selected=Data.Today,lastToday=Data.Today;
 int page=0,capacity=80;
 string app="";
 bool dark=false,testing=false,alive=true;
 string[] nav={"Overview","Applications","Timeline","Week report","Websites","Focus","Settings","PC Activity"};
 string[] glyph={"\uE80F","\uECA5","\uE823","\uE9D2","\uE774","\uE7C1","\uE713","\uE7F4"};
 string ink,muted,paper,bg,line,primary,tint;
 static readonly CultureInfo en=CultureInfo.GetCultureInfo("en-IN");
 Dictionary<string,ImageSource> icons=new Dictionary<string,ImageSource>();
 HashSet<string> checkedIcons=new HashSet<string>();
 ImageSource logo;
 Dictionary<string,Brush> colors=new Dictionary<string,Brush>();
 Brush B(string c){Brush b;if(!colors.TryGetValue(c,out b)){b=(Brush)new BrushConverter().ConvertFromString(c);b.Freeze();colors[c]=b;}return b;}

 T Add<T>(Panel p,T element) where T:UI{p.Children.Add(element);return element;}
 T Space<T>(T elem,double t=0,double b=0,double l=0,double r=0) where T:UI{elem.Margin=new Thickness(l,t,r,b);return elem;}
 TextBlock Txt(string text,double size=14,string color=null,bool bold=false){
   return new TextBlock{Text=text,FontFamily=size>=16||bold?DisplayFace:BodyFace,FontSize=size,Foreground=B(color??ink),FontWeight=bold?(size>=18?FontWeights.Bold:FontWeights.SemiBold):FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
 }
 TextBlock Desc(string text){var t=Txt(text,13,muted);t.TextWrapping=TextWrapping.Wrap;return t;}
 StackPanel Row(){return new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};}
 Grid GridOf(params double[] widths){
   var g=new Grid();foreach(var v in widths)g.ColumnDefinitions.Add(new ColumnDefinition{Width=v<0?new GridLength(-v):v==0?GridLength.Auto:new GridLength(v,GridUnitType.Star)});return g;
 }
 T Col<T>(Grid g,T element,int n)where T:UI{Grid.SetColumn(element,n);return Add(g,element);}
 Border Box(UI child,string color=null,double radius=15,double pad=0,bool edge=false){
    return new Border{Child=child,Background=B(color??paper),BorderBrush=B(line),BorderThickness=new Thickness(edge?1:0),CornerRadius=new CornerRadius(radius),Padding=new Thickness(pad)};
 }
 StackPanel Card(Panel parent,double pad=20){
    var content=new StackPanel();Add(parent,Space(Box(content,paper,22,pad),0,15));return content;
 }
 Border Dot(string color,int n=9){return new Border{Width=n,Height=n,Background=B(color),CornerRadius=new CornerRadius(n),VerticalAlignment=VerticalAlignment.Center};}
 TextBlock Symbol(string glyph,string color=null,int size=17){var s=Txt(glyph,size,color);s.FontFamily=IconFace;return s;}
 Border Click(Border box,Action action,string hover=null){
    Brush normal=box.Background;
    box.Cursor=Cursors.Hand;box.Focusable=true;
    box.MouseEnter+=(o,e)=>box.Background=B(hover??tint);box.MouseLeave+=(o,e)=>box.Background=normal;
    box.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;Safe(action);};
    box.KeyDown+=(o,e)=>{if(e.Key==Key.Enter||e.Key==Key.Space){e.Handled=true;Safe(action);}};
    return box;
 }
 Border Btn(string text,Action action,bool filled=false){
    var t=Txt(text,13,filled?activeInk:ink,true);t.HorizontalAlignment=HorizontalAlignment.Center;
    var p=Box(t,filled?button:subtle,20);Hint(p,text);p.Padding=new Thickness(16,10,16,10);
    return Click(p,action,filled?(dark?Hudson:"#3D3C40"):hover);
 }
 void Safe(Action action){try{action();}catch(Exception ex){if(testing)throw;MessageBox.Show(this,ex.Message,"ScreenTree",MessageBoxButton.OK,MessageBoxImage.Warning);}}
 Grid Pair(Panel p,UI left,UI right,double bottom=0){
   var g=Add(p,Space(GridOf(1,0),0,bottom));Col(g,left,0);Col(g,right,1);return g;
 }
 void Rule(Panel p){Add(p,new Border{Height=1,Background=B(line),Margin=new Thickness(0,8,0,8)});}
 void Go(int index,string exe=""){
    if(!testing&&exe!=""&&selected==Data.Today&&alive)Data.Signal(4);
    page=index;app=exe;capacity=80;Render();
 }
 void Day(long d){selected=Math.Max(Data.Today-6,Math.Min(Data.Today,d));if(page>2&&page!=7){page=0;app="";}capacity=80;Render();}
 string Label(long d,string fmt="ddd, d MMM"){return Data.Epoch.AddDays(d).ToString(fmt,en);}
 string H(long m){return m==Data.Day?"24:00:00":TimeSpan.FromMilliseconds(Math.Max(0,m)).ToString(@"hh\:mm\:ss");}
 string F(long m,bool precise=true){
   string h=m>=3600000?(m/3600000)+"h ":"";
   string n=m>=60000?(m/60000%60)+"m ":"";
   string s=precise||m<60000?(m>0&&m<1000?"<1s":(m/1000%60)+"s"):"";
   return (h+n+s).Trim();
 }
 string TitleOf(string id){
   switch(id){
    case "explorer.exe":return "File Explorer";
    case "code.exe":return "Visual Studio Code";
    case "chrome.exe":return "Google Chrome";
    case "whatsapp.exe":return "WhatsApp";
    case "chatgpt.exe":return "ChatGPT";
    case "adobe premiere pro.exe":return "Adobe Premiere Pro";
    case "msedge.exe":return "Microsoft Edge";
    case "screentree.dashboard.exe":return "ScreenTree";
    case "winword.exe":return "Microsoft Word";
    case "vlc.exe":return "VLC media player";
    case "applicationframehost.exe":return "Windows apps";
   }
   var v=id.EndsWith(".exe")?id.Substring(0,id.Length-4):id;
   return en.TextInfo.ToTitleCase(v);
 }
 void CacheIcons(){
   var needed=new HashSet<string>(db.all.Where(x=>x.kind==0).Select(x=>x.app).Where(id=>!checkedIcons.Contains(id)));
   if(needed.Count==0)return;
   checkedIcons.UnionWith(needed);
   foreach(var p in Process.GetProcesses()){
     using(p){try{
       string name=p.ProcessName.ToLowerInvariant()+".exe";
       if(!needed.Contains(name)||icons.ContainsKey(name)||p.MainWindowHandle==IntPtr.Zero)continue;
       var path=p.MainModule.FileName;
       if(path.StartsWith(@"\\"))continue;
       using(var i=System.Drawing.Icon.ExtractAssociatedIcon(path)){
          var image=Imaging.CreateBitmapSourceFromHIcon(i.Handle,Int32Rect.Empty,BitmapSizeOptions.FromWidthAndHeight(32,32));
          image.Freeze();icons[name]=image;
       }
     }catch{}}
   }
 }
 UI AppIcon(string id){
   ImageSource icon;
   if(icons.TryGetValue(id,out icon))return new Image{Source=icon,Width=29,Height=29,VerticalAlignment=VerticalAlignment.Center};
   string fill=CatColor(Category(id));
   string text=TitleOf(id);
   var letter=Txt((text+"?").Substring(0,1),15,Contrast(fill),true);letter.HorizontalAlignment=HorizontalAlignment.Center;
   var tile=Box(letter,fill,12);tile.Width=tile.Height=32;tile.VerticalAlignment=VerticalAlignment.Center;return tile;
 }
 public Dashboard(Data data,bool test){
    db=data;testing=test;
    Title=Caption;Width=1200;Height=838;MinWidth=920;MinHeight=620;
    if(!test){Width=Math.Min(Width,SystemParameters.WorkArea.Width);Height=Math.Min(Height,SystemParameters.WorkArea.Height);}
    WindowStartupLocation=WindowStartupLocation.CenterScreen;
    FontFamily=BodyFace;UseLayoutRounding=true;
    TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);
    using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("Mark.ico")){
        var frames=new IconBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames;
        logo=frames.OrderByDescending(f=>f.PixelWidth).First();
        logo.Freeze();
    }
    var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
    int ticks=0;
    timer.Tick+=(s,e)=>{
      if(WindowState==WindowState.Minimized)return;
      if(lastToday!=Data.Today){selected=lastToday=Data.Today;if(page<5||page==7)Safe(()=>Render());return;}
      if(liveUpdate!=null)liveUpdate();
      if(++ticks%6==0&&DateTime.UtcNow>=readingUntil&&(page<=4||page==7)&&(page>=3||selected==Data.Today)&&app==""&&IsActive&&!IsMouseCaptureWithin&&Mouse.LeftButton!=MouseButtonState.Pressed)Safe(()=>Render(true));
    };
    Activated+=(s,e)=>{if(!testing&&(page<5||page==7)&&app=="")Safe(()=>Render(true));};
    if(!test)timer.Start();
    Render();
 }
 void Render(bool keep=false){
   double y=keep&&scroll!=null?scroll.VerticalOffset:0;
   if(!testing){alive=Data.FindWindow("ScreenTree.Recorder.1",null)!=IntPtr.Zero;db.Load();TrimJitter(db.all);CacheIcons();}
   Palette();var root=GridOf(-221,1);root.Background=B(bg);Content=root;
   Navigation(root);
   bool paused=db.Number("pause")==1;
   scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
   Col(root,scroll,1);body=new StackPanel{Margin=new Thickness(24,23,23,6)};scroll.Content=body;
   liveUpdate=null;
   if(page==7)LoadPower();
   Heading();
   if(!alive)Add(body,Space(Desc("Recorder is offline. Start it to resume tracking."),0,12));
   else if(paused)Add(body,Space(Desc("Tracking is paused. App names and activity are not being saved."),0,12));
   switch(page){
    case 0: Overview();break;
    case 1: if(app=="")Apps();else Detail();break;
    case 2: Timeline();break;
    case 3: Week();break;
    case 4: Websites();break;
    case 5: FocusPage();break;
    case 6: Settings();break;
    case 7: PowerPage();break;
   }
   if(y>0)scroll.ScrollToVerticalOffset(y);
   if(!keep&&!testing&&SystemParameters.ClientAreaAnimation)body.BeginAnimation(OpacityProperty,new DoubleAnimation(.72,1,TimeSpan.FromMilliseconds(130)));
 }
 static Mutex mutex;
 [STAThread]public static int Main(string[] args){
    if(args.Length==1&&args[0]=="--migrate-startup"){
      try{if(!SignIn.Enabled)return 2;return SignIn.Configure(Data.Bin,true)?0:3;}catch{return 1;}
    }
    bool testing=args.Length==2&&args[0]=="--preview";
    try{
      if(!testing){
        bool owner;mutex=new Mutex(true,@"Local\ScreenTree.Dashboard.1",out owner);
        if(!owner){var h=Data.FindWindow(null,Caption);if(h!=IntPtr.Zero){if(IsIconic(h))ShowWindow(h,9);SetForegroundWindow(h);}return 0;}
        if(Data.FindWindow("ScreenTree.Recorder.1",null)==IntPtr.Zero){
           Process.Start(Path.Combine(Data.Bin,"ScreenTree.exe"),"--background");
           for(int i=0;i<60&&!Data.Signal(4);i++)Thread.Sleep(75);
        }else Data.Signal(4);
      }
      using(var db=new Data(testing?":memory:":Path.Combine(Data.Folder,"history.db"))){
         var app=new Application();
         app.DispatcherUnhandledException+=(o,e)=>{if(!testing){e.Handled=true;MessageBox.Show(e.Exception.Message,"ScreenTree");}};
         if(testing){Preview(db,args[1]);return 0;}
         var win=new Dashboard(db,false);app.Run(win);
      }return 0;
    }catch(Exception ex){
      if(testing)File.WriteAllText(Path.Combine(args[1],"error.txt"),ex.ToString());
      else MessageBox.Show(ex.Message,"ScreenTree",MessageBoxButton.OK,MessageBoxImage.Warning);return 1;
    }
 }
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
}
}
