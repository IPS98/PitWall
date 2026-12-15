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
    // Leave the track visible around the indicators. Only the preview gets a label.
    if(Label!=""){
        Box(0,-58,Label=="DEMO"?65:138,24,"#DF091321",7);
        var text=new FormattedText(Label,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Bold"),14,Paint("#A7C9DD"),VisualTreeHelper.GetDpi(this).PixelsPerDip);
        g.DrawText(text,new Point(-text.Width/2,-68));
    }
    // A contrasting keyline keeps the compact silhouette visible over kerbs.
    Box(0,0,29,74,"#F0091321",10);
    Box(0,0,25,70,"#54F2CE",9);
    Box(0,-10,19,11,"#092332",4);
    Box(0,16,18,7,"#092332",3);
    for(int sign=-1;sign<=1;sign+=2){
        int cars=(sign<0?Reading?.Left:Reading?.Right)??0;
        for(int i=0;i<cars;i++){
            double x=sign*(43+17*i);
            double gap=i==0?Reading.First:Reading.Second;
            if(double.IsFinite(gap)){
                // Above the driver means ahead. Keep the marker within the HUD.
                double y=-Math.Clamp(gap*10,-48,48);
                Box(x,y,15,46,"#F0091321",7);
                Box(x,y,11,42,"#FF812B",5);
            }else{
                // A broken line is a side warning without a position estimate.
                for(int j=-1;j<=1;j++){
                    Box(x,j*28,13,25,"#F0091321",5);
                    Box(x,j*28,9,21,"#FFAD47",4);
                }
            }
        }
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
 static readonly Proximity example=Proximity.Side(4) with{First=0};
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
    try{sample=demo?Proximity.Demo(Now):sim.RadarSample();}catch{sample=null;}
    DisplayRadar(sample);
    if(OverlayPage.IsVisible)preview.Set(sample,demo?"DEMO":"");
 }
 void UpdateModules(){
    if(PreviewHost.Child==null)return;
    var state=demo?Proximity.Demo(Now):
        connected&&D("IsOnTrack")==1&&D("IsReplayPlaying")==0&&D("OnPitRoad")==0?Proximity.Read(d,sim.Info.Metres):null;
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
