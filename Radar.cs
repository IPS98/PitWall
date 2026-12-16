using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Input;
using System.Runtime.InteropServices;
using System.Globalization;
using System.IO;
using System.Text.Json;

public partial class PitWindow {
 RadarWindow radar;
 RadarFace preview=new(){Extended=true};
 readonly RadarEngine radarEngine=new();
 RadarTools radarTools;
 (double size,double opacity,double x,double y,Rect desktop)? placement;
 double radarX=50,radarY=72;
 bool Editing=>EditRadar.IsChecked==true;
 record OverlayPrefs(double X,double Y,double Size,double Alpha);
 string overlayFile=>Path.Combine(Voice.Folder,"radar.json");
 void InitModules(){
    radarTools=new RadarTools(radarEngine,Voice.Folder,()=>demo,false);
    radarTools.Localize(UiLanguage.SelectedIndex);
    OverlayPage.Children.Add(radarTools);radarEngine.SideChanged+=Spot;
    radarTools.ProfileChanged+=SetPerformance;
    radarEngine.Frame+=FastRadar;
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
    if(radar?.Moving==true){radar.Face.Set(state??example,radar.Face.Label);return;}
    if(radar!=null&&radar.Editable!=Editing){radar.Close();radar=null;}
    if(!Editing&&(RadarOn.IsChecked!=true||state?.Occupied!=true)){
        if(radar?.IsVisible==true)radar.Hide();
        return;
    }
    if(radar==null){radar=new RadarWindow(Editing,DropRadar,()=>EditRadar.IsChecked=false);radar.Face.Extended=true;placement=null;}
    radarTools.ApplyFace(radar.Face);
    double size=RadarSize.Value;
    double opacity=Editing?Math.Max(.75,RadarAlpha.Value/100):RadarAlpha.Value/100;
    var desktop=new Rect(SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenTop,SystemParameters.VirtualScreenWidth,SystemParameters.VirtualScreenHeight);
    if(placement!=(size,opacity,radarX,radarY,desktop)){
        placement=(size,opacity,radarX,radarY,desktop);
        radar.Width=size;radar.Height=size*190/300;radar.Opacity=opacity;
        radar.Left=desktop.Left+(desktop.Width-size)*radarX/100;
        radar.Top=desktop.Top+(desktop.Height-radar.Height)*radarY/100;
    }
    radar.Face.Set(Editing&&!demo&&state?.Occupied!=true?example:state,Editing?U("ПЕРЕТЯГНИ","DRAG TO MOVE","ПЕРЕТАЩИ"):demo?(radarEngine.Tape.Playing?"REPLAY":"DEMO"):"");
    if(!radar.IsVisible)radar.Show();
 }
 void FastRadar(){
    bool showing=RadarOn.IsChecked==true||OverlayPage.IsVisible||Editing||radarEngine.Tape.Recording||radarEngine.Tape.Playing;
    var sample=radarEngine.Read(showing,demo,connected);
    DisplayRadar(sample);
    if(OverlayPage.IsVisible)radarTools.ApplyFace(preview);
    if(OverlayPage.IsVisible)preview.Set(Editing&&!demo&&sample?.Occupied!=true?example:sample,demo?(radarEngine.Tape.Playing?"REPLAY":"DEMO"):"");
 }
 void UpdateModules(){
    if(PreviewHost.Child==null)return;
    FastRadar();
    RadarValues.Text=$"{RadarSize.Value:0} px   ·   {RadarAlpha.Value:0}%";
    var pit=PitMenu.Read(d);
    if(pit==null){PitReadback.Text="—";return;}
    var list=Enumerable.Range(0,4).Where(i=>(pit.Flags&(1<<i))!=0).Select(i=>PitPlan.Keys[i].Substring(5,2));
    PitReadback.Text=string.Join("   ",list.DefaultIfEmpty("—"))+"     •     "+((pit.Flags&16)>0?F(pit.Fuel)+" L":"0 L")+"     •     "+T("Fast repair")+((pit.Flags&64)>0?" ✓":" —")+"     •     "+T("Windshield")+((pit.Flags&32)>0?" ✓":" —");
 }
 void PitPreset(object sender,RoutedEventArgs e)=>Run(((Button)sender).CommandParameter.ToString());
}
