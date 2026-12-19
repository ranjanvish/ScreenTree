using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ScreenTree {
partial class Dashboard {
 bool English { get {return db.Get("helpLanguage","hi")=="en";} }
 bool ShowTips { get {return db.Number("showTips",1)!=0;} }
 string transition;
 // Keep edits on the current form when rebuilding it with the new palette.
 IEnumerable<Control> Inputs(FrameworkElement root){
    if(root is TextBox||root is CheckBox||root is ComboBox){yield return (Control)root;yield break;}
    foreach(var child in LogicalTreeHelper.GetChildren(root).OfType<FrameworkElement>())
       foreach(var input in Inputs(child))yield return input;
 }
 void ChangeView(string key,string value){
    if(db.Get(key)==value)return;
    bool editing=page==5||page==6||app!="";
    var old=editing?Inputs(body).ToList():new List<Control>();
    if(testing)db.prefs[key]=value;else db.Write(key,value);
    readingUntil=DateTime.MinValue;
    transition=testing||!SystemParameters.ClientAreaAnimation?null:key;
    try{
       Render(true);
       if(editing){
          var fresh=Inputs(body).ToList();
          if(old.Count==fresh.Count)for(int i=0;i<old.Count;i++){
             if(old[i] is TextBox a && fresh[i] is TextBox b)b.Text=a.Text;
             if(old[i] is CheckBox c && fresh[i] is CheckBox d)d.IsChecked=c.IsChecked;
             if(key!="theme"&&old[i] is ComboBox e&&fresh[i] is ComboBox f)f.SelectedItem=e.SelectedItem;
          }
       }
       if(transition=="theme")((Grid)Content).BeginAnimation(OpacityProperty,Motion(.73,1));
    }finally{transition=null;}
 }

 DoubleAnimation Motion(double start,double finish){
    return new DoubleAnimation(start,finish,TimeSpan.FromMilliseconds(280)){
      EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};
 }
 void Slide(FrameworkElement knob,string key,double distance,bool right){
    knob.HorizontalAlignment=HorizontalAlignment.Left;
    var shift=new TranslateTransform(right?distance:0,0);
    knob.RenderTransform=shift;
    if(transition==key)shift.BeginAnimation(TranslateTransform.XProperty,Motion(right?0:distance,shift.X));
 }
 Border ActionBox(FrameworkElement content,Action action,string name){
    var hit=Click(Box(content,"Transparent",18),action,"Transparent");
    AutomationProperties.SetName(hit,name);
    return hit;
 }
 Border SkySwitch(){
    // Draw at device resolution, without image files or a continuous timer.
    var scene=new Grid{Width=72,Height=34};
    var sky=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(dark?"#242B46":"#91B6DD"),
        (Color)ColorConverter.ConvertFromString(dark?"#56658B":"#C7E1F4"),90);
    var track=Box(scene,null,17);track.Background=sky;
    var art=new DrawingGroup();
    using(var dc=art.Open()){
       dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,72,34));
       if(dark){
          foreach(var star in new[]{new Point(12,18),new Point(23,9),new Point(32,22),new Point(38,12),new Point(20,25)}){
             double radius=star.X==23||star.X==12?1.7:1;
             dc.DrawEllipse(B("#F5F4F7"),null,star,radius,radius);
          }
       }else{
          dc.DrawGeometry(B("#F2FFFFFF"),null,Geometry.Parse("M37,24 C32,24 32,17 38,17 C39,10 49,10 51,17 C59,15 61,24 55,24 Z"));
          dc.DrawEllipse(B("#CFFFFFFF"),null,new Point(57,10),4,1.5);
       }
    }
    art.Freeze();
    Add(scene,new Image{Source=new DrawingImage(art),Width=72,Height=34});
    var disk=new DrawingGroup();
    using(var dc=disk.Open()){
       dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,34,34));
       if(dark){
          var moon=Geometry.Combine(new EllipseGeometry(new Point(17,17),11.8,11.8),
             new EllipseGeometry(new Point(22,12),9.8,9.8),GeometryCombineMode.Exclude,null);
          dc.DrawGeometry(B("#FFF2CF"),null,moon);
          dc.DrawEllipse(Brushes.White,null,new Point(24,12),1.6,1.6);
       }else{
          dc.DrawEllipse(B("#80FFF6DC"),null,new Point(17,17),14,14);
          dc.DrawEllipse(B("#FFD46E"),new Pen(B("#FFF9E5"),1.6),new Point(17,17),10.5,10.5);
       }
    }
    disk.Freeze();
    var knob=Add(scene,new Image{Source=new DrawingImage(disk),Width=34,Height=34});
    Slide(knob,"theme",38,dark);
    var hit=ActionBox(track,()=>ChangeView("theme",dark?"Light":"Dark"),dark?"Switch to day theme":"Switch to night theme");
    if(ShowTips)hit.ToolTip=English?(dark?"Switch to day theme":"Switch to night theme"):(dark?"दिन की थीम लगाएँ":"रात की थीम लगाएँ");
    return hit;
 }
 Border HelpControls(){
    var panel=new StackPanel();
    var top=GridOf(1,0);
    Col(top,Txt("Tooltips",13,ink,true),0);
    var rail=new Grid{Width=36,Height=20};
    var knob=Add(rail,Space(Dot("#FFFFFF",16),0,0,2));
    Slide(knob,"showTips",16,ShowTips);
    Col(top,Box(rail,ShowTips?(dark?"#647DA6":"#536885"):"#929297",10),1);
    var toggle=ActionBox(top,()=>ChangeView("showTips",ShowTips?"0":"1"),ShowTips?"Turn off tooltips":"Turn on tooltips");
    Add(panel,Space(toggle,0,7,4,4));
    var choices=new Grid{Height=28,Width=154};
    var selected=Add(choices,Box(null,activeBg,14));selected.Width=77;
    Slide(selected,"helpLanguage",77,!English);
    var pair=Add(choices,GridOf(1,1));
    foreach(bool en in new[]{true,false}){
       var label=Txt(en?"English":"हिंदी",12,en==English?activeInk:ink,true);
       label.HorizontalAlignment=HorizontalAlignment.Center;
       label.FontFamily=new FontFamily("Segoe UI, Nirmala UI");
       var choice=ActionBox(label,()=>{if(en!=English)ChangeView("helpLanguage",en?"en":"hi");},en?"English tooltips":"Hindi tooltips");
       Col(pair,choice,en?0:1);
    }
    Add(panel,Box(choices,paper,16,2));
    return Box(panel,subtle,17,10);
 }
}
}
