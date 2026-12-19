using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Markup;
using System.Reflection;
using Microsoft.Win32;
namespace ScreenTree {
partial class Dashboard{
 const string Porcelain="#F5F4F7",Hudson="#EBDBD3",Penna="#BAC8E0",Sand="#D0BEA3",Olive="#8F917C",Umbra="#1F1F1F";
 string side,activeBg,activeInk,subtle,hover,button,quiet;
 static readonly FontFamily DisplayFace=new FontFamily("Plus Jakarta Sans, Segoe UI Variable Display, Segoe UI");
 static readonly FontFamily BodyFace=new FontFamily("Inter, Segoe UI Variable Text, Segoe UI");
 static readonly FontFamily IconFace=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
 static string Mix(string a,string b,double t){
    var x=(Color)ColorConverter.ConvertFromString(a);
    var y=(Color)ColorConverter.ConvertFromString(b);
    Func<byte,byte,int> blend=(u,v)=>(int)Math.Round(u*(1-t)+v*t);
    return string.Format("#{0:X2}{1:X2}{2:X2}",blend(x.R,y.R),blend(x.G,y.G),blend(x.B,y.B));
 }
 bool ready;
 void Palette(){
   int light=(int)(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1)??1);
   bool next=db.Get("theme")=="Dark"||(db.Get("theme","System")=="System"&&light==0);
   if(ready&&dark==next)return;
   dark=next;
   ink=dark?Porcelain:Umbra;
   bg=dark?"#191919":Porcelain;
   muted=dark?"#C5C4C1":"#605E61";
   line=dark?"#424242":"#E7E5E9";
   paper=dark?"#292929":"#FFFFFF";
   side=dark?Umbra:paper;
   primary=ink;
   activeInk=dark?Umbra:Porcelain;
   activeBg=ink;
   button=dark?Penna:Umbra;
   tint=dark?"#3C3F45":"#EEEDF1";
   subtle=dark?"#333333":Porcelain;
   hover=dark?"#474B54":"#E1E6F0";
   quiet=dark?"#ACABA8":"#656366";
   Background=B(bg);
   Resources["TextInk"]=B(ink);
   Resources["Field"]=B(subtle);
   Resources["Panel"]=B(paper);
   Resources["Inset"]=B(line);
   Resources["Accent"]=B(dark?Penna:Umbra);
   Resources["Knob"]=B(dark?Umbra:Porcelain);
   Resources["Over"]=B(hover);
   Resources["Rail"]=B(dark?"#565656":"#DAD9DD");
   Resources["ShadowInk"]=B(muted);
   if(!ready){
     using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Theme.xaml"))
        Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(stream));
     ready=true;
   }
 }
 void Navigation(Grid root){
   var sidebar=new DockPanel{Margin=new Thickness(14,23,14,16)};
   var outer=Col(root,Box(sidebar,side,25),0);outer.Margin=new Thickness(14,14,0,14);
   var status=new StackPanel();DockPanel.SetDock(status,Dock.Bottom);Add(sidebar,status);
   var stack=Add(sidebar,new StackPanel());
   var brand=Add(stack,Space(Row(),0,34,7));
   var mark=Add(brand,new Image{Source=logo,Width=36,Height=36});
   RenderOptions.SetBitmapScalingMode(mark,BitmapScalingMode.HighQuality);
   Add(brand,Space(Txt("ScreenTree",19,ink,true),0,0,9));
   var activity=Add(stack,Space(Txt("Activity",12,quiet,true),0,10,14));
   var controls=Space(Txt("Controls",12,quiet,true),0,10,14);
   var divider=Space(new Border{Height=1,Background=B(line)},13,16,13,13);
   var tabs=new Border[nav.Length];
   foreach(int i in new[]{0,1,2,7,3,4,5,6}){
     int j=i;
     if(i==5){Add(stack,divider);Add(stack,controls);}
     bool on=page==i;string c=on?activeInk:ink;
     var r=GridOf(-32,1);
     var icon=Col(r,Symbol(glyph[i],c,17),0);icon.HorizontalAlignment=HorizontalAlignment.Left;
     Col(r,Txt(nav[i],14,c,on),1);
     var box=Box(r,on?activeBg:side,23);box.Padding=new Thickness(15,0,12,0);box.Height=43;
     tabs[i]=Add(stack,Space(Click(box,()=>Go(j),on?activeBg:subtle),0,4));
   }
   bool paused=db.Number("pause")==1;
   Add(status,Space(HelpControls(),0,9));
   var foot=new StackPanel();
   var stat=Add(foot,Row());var dot=Dot(!alive||paused?Sand:Olive,10);
   dot.BorderBrush=B(dark?Porcelain:Umbra);dot.BorderThickness=new Thickness(1);
   Add(stat,dot);Add(stat,Space(Txt(!alive?"Recorder offline":paused?"Tracking paused":"Tracking is on",13,ink,true),0,0,8));
   var retention=Add(foot,Space(Txt("7 days on this PC",12,muted),6,15));
   var label=(!alive?"Start recorder":paused?"Resume":"Pause");
   var toggle=Row();toggle.HorizontalAlignment=HorizontalAlignment.Center;
   Add(toggle,Symbol(!alive||paused?"\uE768":"\uE769",ink,13));
   Add(toggle,Space(Txt(label,13,ink,true),0,0,8));
   var control=Box(toggle,paper,19,9);
   Add(foot,Click(control,()=>{if(!alive)Process.Start(System.IO.Path.Combine(Data.Bin,"ScreenTree.exe"),"--background");else Data.Signal(8);Render(true);},hover));
   Add(status,Box(foot,subtle,19,14));
   root.SizeChanged+=(s,e)=>{
     bool compact=e.NewSize.Height<764;
     bool small=e.NewSize.Height<656;
     retention.Visibility=small?Visibility.Collapsed:Visibility.Visible;
     stat.Margin=new Thickness(0,0,0,small?9:0);
     activity.Visibility=controls.Visibility=compact?Visibility.Collapsed:Visibility.Visible;
     brand.Margin=new Thickness(7,0,0,small?8:compact?16:24);
     divider.Margin=new Thickness(13,small?3:compact?6:9,13,small?4:compact?10:12);
     foreach(var tab in tabs)tab.Height=small?27:compact?32:41;
   };
 }
 StackPanel Section(string title,string glyph,string color){
    var r=Row();var icon=Symbol(glyph,Umbra,17);icon.HorizontalAlignment=HorizontalAlignment.Center;
    var circle=Add(r,Box(icon,color,20));circle.Width=circle.Height=36;
    Add(r,Space(Txt(title,17,ink,true),0,0,11));return r;
 }
 void Heading(){
   var header=Add(body,Space(GridOf(1,0),0,17));
   var heading=Col(header,Txt(app!=""?TitleOf(app):nav[page],29,ink,true),0);
   if(ShowTips)heading.ToolTip=heading.Text;
   var r=Col(header,Row(),1);
   if(app!="")Add(r,Space(Btn("All apps",()=>Go(1)),0,0,0,12));
   Add(r,Space(SkySwitch(),0,0,0,page<=4||page==7?18:0));
   if(page<=4||page==7){
     Add(r,Symbol("\uE787",ink,16));
     Add(r,Space(Txt(page<=2||page==7?Label(selected,"dddd, d MMM yyyy"):Label(Data.Today-6,"d MMM")+"  –  "+Label(Data.Today,"d MMM yyyy"),13,ink,true),0,0,9));
     if(page<=2||page==7)WeekStrip();
   }
 }
 // A small, frozen ink illustration. It only needs to be drawn once per window.
 DrawingImage garden;
 Image Botanical(){
    if(garden==null){
      var drawing=new DrawingGroup();
      using(var dc=drawing.Open()){
        dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,175,142));
        dc.PushClip(new RectangleGeometry(new Rect(-50,0,225,142),23,23));
        Action<string,string> fill=(c,d)=>dc.DrawGeometry(B(c),null,Geometry.Parse(d));
        var pen=new Pen(B(Umbra),1.65){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        Action<string> trace=d=>dc.DrawGeometry(null,pen,Geometry.Parse(d));
        dc.DrawEllipse(B(Porcelain),null,new Point(132,44),26,26);
        fill(Hudson,"M16 142 C66 134 95 70 175 80 L175 142Z");
        fill(Olive,"M0 142 C31 111 62 105 98 115 Q138 128 175 100 L175 142Z");
        fill(Sand,"M81 142 C127 113 148 126 175 100 L175 142Z");
        trace("M71 146 Q59 76 107 29 M68 111 Q62 94 38 81 M77 73 Q72 54 56 40 M76 77 Q89 65 114 66 M69 106 Q84 88 106 88");
        trace("M88 54 C83 34 94 25 113 19 C111 37 107 49 88 54Z");
        trace("M76 70 C56 70 48 53 46 31 C68 38 80 50 76 70Z");
        trace("M81 72 C98 51 117 55 132 64 C114 78 99 82 81 72Z");
        trace("M64 103 C35 106 30 92 24 71 C46 76 61 77 64 103Z");
        trace("M76 99 C86 78 105 76 122 85 C110 98 94 104 76 99Z");
        fill(Umbra,"M151 69 Q152 77 159 78 Q152 79 151 86 Q150 79 143 78 Q150 77 151 69 Z");
        dc.Pop();
      }
      garden=new DrawingImage(drawing);garden.Freeze();
    }
    return new Image{Source=garden,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom,IsHitTestVisible=false};
 }
}
}
