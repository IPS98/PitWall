using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Globalization;
using System.IO;
using System.Text.Json;
class RadarFace:FrameworkElement {
 public Proximity Reading;
 public bool Demo;
 public int Range=30;
 static SolidColorBrush Paint(string color)=>new((Color)ColorConverter.ConvertFromString(color));
 protected override void OnRender(DrawingContext g){
    double scale=Math.Min(ActualWidth,ActualHeight)/260;
    if(scale<=0)return;
    g.PushTransform(new TranslateTransform(ActualWidth/2,ActualHeight/2));g.PushTransform(new ScaleTransform(scale,scale));
    void Box(double x,double y,double w,double h,string c,double radius=4)=>g.DrawRoundedRectangle(Paint(c),null,new Rect(x-w/2,y-h/2,w,h),radius,radius);
    void Text(string t,double x,double y,string c){
        var f=new FormattedText(t,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),13,Paint(c),1);
        g.DrawText(f,new Point(x-f.Width/2,y-f.Height/2));
    }
    g.DrawEllipse(Paint("#DA091321"),new Pen(Paint("#577A94AA"),1),new Point(),120,120);
    foreach(int radius in new[]{49,85,113})g.DrawEllipse(null,new Pen(Paint("#374F7795"),1),new Point(),radius,radius);
    Box(0,0,1,215,"#476085A5");Box(0,0,216,1,"#476085A5");
    Box(0,0,22,42,"#5DE7C4",6);Box(0,-6,17,9,"#10293B");Box(0,9,16,6,"#21515A");
    if(Demo)Text("DEMO",0,-106,"#FFCA78");
    if(Reading is {} p){
        if(!p.Available)Text("SIDE  ?",0,105,"#FFCA78");
        for(int sign=-1;sign<=1;sign+=2){
            int cars=sign<0?p.Left:p.Right;
            for(int i=0;i<cars;i++)Box(sign*(51+i*24),0,15,69,"#FFFF744E",7);
            double dist=sign<0?p.Ahead:p.Behind;
            if(dist<=Range){
                double y=sign*(34+dist/Range*53);
                Box(0,y,43,19,"#FF294860",7);Text($"≈{dist:0} m",0,y,"#FFFFFF");
            }
        }
    }else Text("—",0,65,"#ABCDEF");
    g.Pop();g.Pop();
 }
}
class RadarWindow:Window {
 public RadarFace Face=new();
 [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr hwnd,int index);
 [DllImport("user32.dll")] static extern int SetWindowLongW(IntPtr hwnd,int index,int value);
 public RadarWindow(){
    WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
    ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;ShowActivated=false;Topmost=true;Content=Face;
    SourceInitialized+=(_,_)=>{
        var hwnd=new WindowInteropHelper(this).Handle;
        SetWindowLongW(hwnd,-20,GetWindowLongW(hwnd,-20)|0x20|0x08000000|0x80);
    };
 }
}
public partial class PitWindow {
 RadarWindow radar;
 RadarFace preview=new();
 record OverlayPrefs(double X,double Y,double Size,double Alpha,double Range);
 string overlayFile=>Path.Combine(Voice.Folder,"radar.json");
 void InitModules(){
    PreviewHost.Child=preview;
    try{
        if(File.Exists(overlayFile)&&JsonSerializer.Deserialize<OverlayPrefs>(File.ReadAllText(overlayFile)) is {} p){
            RadarX.Value=p.X;RadarY.Value=p.Y;RadarSize.Value=p.Size;RadarAlpha.Value=p.Alpha;RadarRange.Value=p.Range;
        }
    }catch(Exception ex){Status.Text=ex.Message;}
    foreach(var slider in new[]{RadarX,RadarY,RadarSize,RadarAlpha,RadarRange})slider.ValueChanged+=(_,_)=>UpdateModules();
    RadarOn.Checked+=(_,_)=>UpdateModules();RadarOn.Unchecked+=(_,_)=>UpdateModules();
    UpdateModules();
 }
 void SaveOverlay(){
    LocalSettings.Write(overlayFile,JsonSerializer.Serialize(new OverlayPrefs(RadarX.Value,RadarY.Value,RadarSize.Value,RadarAlpha.Value,RadarRange.Value)));
 }
 void FastRadar(){
    if(radar?.IsVisible!=true)return;
    Proximity sample;
    try{sample=sim.RadarSample();}catch{sample=null;}
    if(sample==null){radar.Hide();return;}
    if(radar.Face.Reading!=sample){radar.Face.Reading=sample;radar.Face.InvalidateVisual();}
 }
 void UpdateModules(){
    if(PreviewHost.Child==null)return;
    double phase=(Now%12000)/12000.0;
    var state=demo?new Proximity(phase<.5?1:0,phase>=.5?1:0,Math.Round(14+9*Math.Sin(phase*2*Math.PI),1),Math.Round(15+10*Math.Cos(phase*2*Math.PI),1),true):connected&&D("IsOnTrack")==1&&D("IsReplayPlaying")==0&&D("OnPitRoad")==0?Proximity.Read(d,sim.Info.Metres):null;
    void Draw(RadarFace face){
        int range=(int)RadarRange.Value;
        if(face.Reading==state&&face.Range==range&&face.Demo==demo)return;
        face.Reading=state;face.Demo=demo;face.Range=range;face.InvalidateVisual();
    }
    Draw(preview);
    RadarValues.Text=$"{RadarSize.Value:0} px   ·   {RadarAlpha.Value:0}%   ·   {RadarRange.Value:0} m";
    if(RadarOn.IsChecked==true&&state!=null){
        radar??=new RadarWindow();
        var size=RadarSize.Value;
        radar.Width=radar.Height=size;radar.Opacity=RadarAlpha.Value/100;
        radar.Left=SystemParameters.VirtualScreenLeft+(SystemParameters.VirtualScreenWidth-size)*RadarX.Value/100;
        radar.Top=SystemParameters.VirtualScreenTop+(SystemParameters.VirtualScreenHeight-size)*RadarY.Value/100;
        Draw(radar.Face);if(!radar.IsVisible)radar.Show();
    }else radar?.Hide();
    var pit=PitMenu.Read(d);
    if(pit==null){PitReadback.Text="—";return;}
    var list=Enumerable.Range(0,4).Where(i=>(pit.Flags&(1<<i))!=0).Select(i=>PitPlan.Keys[i].Substring(5,2));
    PitReadback.Text=string.Join("   ",list.DefaultIfEmpty("—"))+"     •     "+((pit.Flags&16)>0?F(pit.Fuel)+" L":"0 L")+"     •     "+T("Fast repair")+((pit.Flags&64)>0?" ✓":" —")+"     •     "+T("Windshield")+((pit.Flags&32)>0?" ✓":" —");
 }
 void PitPreset(object sender,RoutedEventArgs e)=>Run(((Button)sender).CommandParameter.ToString());
}
