using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Input;
using System.Runtime.InteropServices;
using System.Globalization;
using System.IO;
using System.Text.Json;

class RadarFace:FrameworkElement {
 public Proximity Reading;
 public string Label="";
 static SolidColorBrush Paint(string color)=>new((Color)ColorConverter.ConvertFromString(color));
 public void Set(Proximity p,string label){
    if(Reading==p&&Label==label)return;
    Reading=p;Label=label;InvalidateVisual();
 }
 protected override void OnRender(DrawingContext g){
    double scale=Math.Min(ActualWidth/300,ActualHeight/144);
    if(scale<=0)return;
    g.PushTransform(new TranslateTransform(ActualWidth/2,ActualHeight/2));
    g.PushTransform(new ScaleTransform(scale,scale));
    void Box(double x,double y,double w,double h,string c,double r=4)=>g.DrawRoundedRectangle(Paint(c),null,new Rect(x-w/2,y-h/2,w,h),r,r);
    void Car(double x,bool self){
        string color=self?"#54F2CE":"#FF934B";
        Box(x,0,44,86,"#FF06101B",13);
        Box(x,0,40,82,color,12);
        Box(x,-10,32,16,"#102332",6);
        Box(x,20,30,10,"#172E3E",4);
        Box(x,4,26,15,self?"#B8FFEC":"#FFD197",5);
        foreach(int s in new[]{-1,1}){
            Box(x+s*11,-33,9,4,"#FFFFFF",2);
            Box(x+s*12,33,10,4,"#AF2634",2);
            Box(x+s*16,5,3,17,"#193044",1);
            Box(x+s*21,-6,5,4,color,2);
        }
    }
    Box(0,0,298,142,Label==""?"#BF091321":"#F0091321",20);
    if(Label!=""){
        var text=new FormattedText(Label,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Bold"),14,Paint("#A7C9DD"),VisualTreeHelper.GetDpi(this).PixelsPerDip);
        g.DrawText(text,new Point(-text.Width/2,-68));
    }
    Car(0,true);
    for(int sign=-1;sign<=1;sign+=2){
        int cars=(sign<0?Reading?.Left:Reading?.Right)??0;
        if(cars==0)continue;
        Box(sign*139,0,6,88,"#FF934B",3);
        for(int i=0;i<cars;i++)Car(sign*(54+52*i),false);
    }
    g.Pop();g.Pop();
 }
}
class RadarWindow:Window {
 public readonly RadarFace Face=new();
 public readonly bool Editable;
 public bool Moving;
 [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr hwnd,int index);
 [DllImport("user32.dll")] static extern int SetWindowLongW(IntPtr hwnd,int index,int value);
 public RadarWindow(bool edit,Action dropped,Action done){
    Editable=edit;
    WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
    ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;ShowActivated=false;Topmost=true;Content=Face;
    SourceInitialized+=(_,_)=>{
        var hwnd=new WindowInteropHelper(this).Handle;
        SetWindowLongW(hwnd,-20,GetWindowLongW(hwnd,-20)|0x80|(edit?0:0x08000020));
    };
    if(!edit)return;
    Cursor=Cursors.SizeAll;
    MouseLeftButtonDown+=(_,e)=>{
        e.Handled=true;
        if(e.ClickCount==2){done();return;}
        if(e.ButtonState!=MouseButtonState.Pressed)return;
        Moving=true;
        try{DragMove();}finally{Moving=false;}
        if(IsVisible)dropped();
    };
    KeyDown+=(_,e)=>{if(e.Key==Key.Escape)done();};
 }
}
public partial class PitWindow {
 RadarWindow radar;
 RadarFace preview=new();
 double radarX=50,radarY=72;
 bool Editing=>EditRadar.IsChecked==true;
 record OverlayPrefs(double X,double Y,double Size,double Alpha);
 string overlayFile=>Path.Combine(Voice.Folder,"radar.json");
 void InitModules(){
    PreviewHost.Child=preview;
    try{
        if(File.Exists(overlayFile)&&JsonSerializer.Deserialize<OverlayPrefs>(File.ReadAllText(overlayFile)) is {} p){
            radarX=Math.Clamp(p.X,0,100);radarY=Math.Clamp(p.Y,0,100);RadarSize.Value=p.Size;RadarAlpha.Value=p.Alpha;
        }
    }catch(Exception ex){Status.Text=ex.Message;}
    foreach(var slider in new[]{RadarSize,RadarAlpha})slider.ValueChanged+=(_,_)=>UpdateModules();
    RadarOn.Checked+=(_,_)=>UpdateModules();
    RadarOn.Unchecked+=(_,_)=>{EditRadar.IsChecked=false;UpdateModules();};
    EditRadar.Checked+=(_,_)=>UpdateModules();
    EditRadar.Unchecked+=(_,_)=>{StorePosition();UpdateModules();};
    OverlayPage.IsVisibleChanged+=(_,_)=>{if(!OverlayPage.IsVisible)EditRadar.IsChecked=false;};
    UpdateModules();
 }
 void SaveOverlay(){
    Directory.CreateDirectory(Voice.Folder);
    LocalSettings.Write(overlayFile,JsonSerializer.Serialize(new OverlayPrefs(radarX,radarY,RadarSize.Value,RadarAlpha.Value)));
 }
 void StorePosition(){
    try{SaveOverlay();}catch(Exception ex){Status.Text=ex.Message;}
 }
 void DropRadar(){
    radarX=Math.Clamp(100*(radar.Left-SystemParameters.VirtualScreenLeft)/Math.Max(1,SystemParameters.VirtualScreenWidth-radar.Width),0,100);
    radarY=Math.Clamp(100*(radar.Top-SystemParameters.VirtualScreenTop)/Math.Max(1,SystemParameters.VirtualScreenHeight-radar.Height),0,100);
    StorePosition();UpdateModules();
 }
 void CenterRadar(object sender,RoutedEventArgs e){
    radarX=radarY=50;StorePosition();UpdateModules();
 }
 static readonly Proximity example=Proximity.Side(4);
 void DisplayRadar(Proximity state){
    if(radar?.Moving==true)return;
    if(radar!=null&&radar.Editable!=Editing){radar.Close();radar=null;}
    if(!Editing&&(RadarOn.IsChecked!=true||state?.Occupied!=true)){
        if(radar?.IsVisible==true)radar.Hide();
        return;
    }
    radar??=new RadarWindow(Editing,DropRadar,()=>EditRadar.IsChecked=false);
    double size=RadarSize.Value;
    radar.Width=size;radar.Height=size*.48;radar.Opacity=Editing?Math.Max(.75,RadarAlpha.Value/100):RadarAlpha.Value/100;
    radar.Left=SystemParameters.VirtualScreenLeft+(SystemParameters.VirtualScreenWidth-size)*radarX/100;
    radar.Top=SystemParameters.VirtualScreenTop+(SystemParameters.VirtualScreenHeight-radar.Height)*radarY/100;
    radar.Face.Set(Editing?example:state,Editing?U("ПЕРЕТЯГНИ","DRAG TO MOVE","ПЕРЕТАЩИ"):demo?"DEMO":"");
    if(!radar.IsVisible)radar.Show();
 }
 void FastRadar(){
    if(Editing)return;
    Proximity sample;
    try{sample=sim.RadarSample();}catch{sample=null;}
    DisplayRadar(sample);
 }
 void UpdateModules(){
    if(PreviewHost.Child==null)return;
    var state=demo?Proximity.Side((Now/2500%6) switch{0=>2,1=>1,2=>3,3=>4,4=>5,_=>1}):
        connected&&D("IsOnTrack")==1&&D("IsReplayPlaying")==0&&D("OnPitRoad")==0?Proximity.Side(D("CarLeftRight")):null;
    preview.Set(Editing?example:state,Editing?U("ПРИКЛАД","PREVIEW","ПРИМЕР"):demo?"DEMO":"");
    RadarValues.Text=$"{RadarSize.Value:0} px   ·   {RadarAlpha.Value:0}%";
    DisplayRadar(state);
    var pit=PitMenu.Read(d);
    if(pit==null){PitReadback.Text="—";return;}
    var list=Enumerable.Range(0,4).Where(i=>(pit.Flags&(1<<i))!=0).Select(i=>PitPlan.Keys[i].Substring(5,2));
    PitReadback.Text=string.Join("   ",list.DefaultIfEmpty("—"))+"     •     "+((pit.Flags&16)>0?F(pit.Fuel)+" L":"0 L")+"     •     "+T("Fast repair")+((pit.Flags&64)>0?" ✓":" —")+"     •     "+T("Windshield")+((pit.Flags&32)>0?" ✓":" —");
 }
 void PitPreset(object sender,RoutedEventArgs e)=>Run(((Button)sender).CommandParameter.ToString());
}
