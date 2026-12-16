using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
public partial class PitWindow {
 record Slot(int Key,string Pad);
 record Layout(int Locale,Slot[] Slots,bool Enabled,bool Pit,bool Record,bool Details,bool Quick,bool Immediate=true,double Speed=1.25,bool Ambient=false,bool VoiceOptIn=false);
 string layoutPath=>Path.Combine(Voice.Folder,"controls.json");
 static readonly string[] Actions={"Push to talk","Confirm","Cancel","Assistant","Voice reply","Fuel","Position","Weather","Strategy","Ahead","Behind","No tires","No fuel","Best lap","Sectors","Rejoin","Next driver","Fuel saving","Clear all","Who am I","Radar edit mode"};
 const int RadarSlot=20;
 static Slot[] Standard()=>Actions.Select((_,i)=>new Slot(i<3?119+i:i==RadarSlot?123:0,"")).ToArray();
 static Slot[] RestoreSlots(Slot[] saved){
    var result=Standard();
    if(saved==null)return result;
    for(int i=0;i<Math.Min(saved.Length,result.Length);i++)
        if(saved[i]?.Pad!=null)result[i]=saved[i];
    if(saved.Length<=RadarSlot&&result.Take(RadarSlot).Any(x=>x.Key==123))result[RadarSlot]=new(0,"");
    return result;
 }
 Slot[] slots=Standard();
 bool[] pressed=new bool[Actions.Length];
 bool mouseTalk;
 int capture=-1;
 bool padMode;
 long until;
 Controllers pads=new();
 HashSet<string> previous=new();
 Button[,] controls=new Button[Actions.Length,2];
 bool master=>EnabledVoice.IsChecked==true;
 bool started;
 void SaveLayout(){
    if(!started)return;
    try{
        Directory.CreateDirectory(Voice.Folder);
        LocalSettings.Write(layoutPath,JsonSerializer.Serialize(new Layout(UiLanguage.SelectedIndex,slots,master,AllowPit.IsChecked==true,RecordHistory.IsChecked==true,ShowDetails.IsChecked==true,Quick.IsChecked==true,Direct.IsChecked==true,Rate.Value,AmbientPit.IsChecked==true,true)));
    }catch(Exception ex){Status.Text=ex.Message;}
 }
 void SetupControls(){
    UiLanguage.ItemsSource=new[]{"Українська","English","Русский"};UiLanguage.SelectedIndex=0;
    VoiceLanguage.ItemsSource=OutputLang.ItemsSource;
    VoiceLanguage.SelectedIndex=OutputLang.SelectedIndex;
    VoiceLanguage.SelectionChanged+=(_,_)=>{if(VoiceLanguage.SelectedIndex>=0)OutputLang.SelectedIndex=VoiceLanguage.SelectedIndex;};
    OutputLang.SelectionChanged+=(_,_)=>VoiceLanguage.SelectedIndex=OutputLang.SelectedIndex;
    try{
        if(File.Exists(layoutPath)){
            var data=JsonSerializer.Deserialize<Layout>(File.ReadAllText(layoutPath));
            slots=RestoreSlots(data.Slots);
            UiLanguage.SelectedIndex=Math.Clamp(data.Locale,0,2);
            EnabledVoice.IsChecked=data.VoiceOptIn&&data.Enabled;AllowPit.IsChecked=data.Pit;RecordHistory.IsChecked=data.Record;
            Direct.IsChecked=data.Immediate;Rate.Value=data.Speed>0?Math.Clamp(data.Speed,.9,1.6):1.25;AmbientPit.IsChecked=data.Ambient;
            ShowDetails.IsChecked=data.Details;Quick.IsChecked=data.Quick;
        }
    }catch(Exception ex){Status.Text=ex.Message;}
    for(int i=0;i<Actions.Length;i++){
        var line=new DockPanel{Margin=new Thickness(0,1,0,1)};
        for(int j=1;j>=0;j--){
            int a=i,b=j;
            var btn=controls[i,j]=new Button{Width=j==0?135:255,Padding=new Thickness(7,6,7,6)};
            btn.Click+=(_,_)=>BeginBind(a,b==1);DockPanel.SetDock(btn,Dock.Right);line.Children.Add(btn);
        }
        line.Children.Add(new TextBlock{Text=Actions[i],VerticalAlignment=VerticalAlignment.Center});
        BindingsPanel.Children.Add(line);
    }
    PreviewKeyDown+=CaptureKey;
    Loaded+=(_,_)=>ScanPads(null,null);Closed+=(_,_)=>pads.Dispose();
    UiLanguage.SelectionChanged+=(_,_)=>{Localize();SaveLayout();};
    foreach(var box in new[]{EnabledVoice,AllowPit,RecordHistory,ShowDetails,Quick,Direct,AmbientPit}){
        box.Checked+=Toggle;box.Unchecked+=Toggle;
    }
    InputLang.SelectionChanged+=(_,_)=>{revision++;UpdateGuide();};
    Rate.ValueChanged+=(_,_)=>{SetSpeed();SaveLayout();};
    SetSpeed();started=true;Localize();Toggle(null,null);
 }
 void SetSpeed(){Playback.Rate=(float)Rate.Value;RateLabel.Text=$"{Rate.Value:0.00}×";}
 void Toggle(object sender,RoutedEventArgs e){
    if(sender==Direct||sender==AmbientPit||sender==AllowPit){pending=null;revision++;}
    ConfirmOrder.Visibility=CancelOrder.Visibility=Direct.IsChecked==true||AllowPit.IsChecked!=true?Visibility.Collapsed:Visibility.Visible;
    AmbientPit.IsEnabled=Direct.IsEnabled=AllowPit.IsChecked==true;
    RefreshSlots();
    if(!master||AllowPit.IsChecked!=true)pending=null;
    if(sender==EnabledVoice&&master)WarmVoice();
    if(!master){
        revision++;mouseTalk=manualQueued=false;
        activeDecode?.Cancel();
        pttOpened=false;pttEnd=0;
        if(recording){recording=false;voice.Stop();}
        Playback.Interrupt();
    }
    Details.Visibility=ShowDetails.IsChecked==true?Visibility.Visible:Visibility.Collapsed;
    Shortcuts.Visibility=Quick.IsChecked==true?Visibility.Visible:Visibility.Collapsed;
    Talk.IsEnabled=master&&Voice.Ready;
    if(!busy||!master)ModelState();
    SaveLayout();
 }
 void ScanPads(object sender,RoutedEventArgs e){
    pads.Scan(new WindowInteropHelper(this).Handle);
    previous=pads.Read();
    WheelInfo.Text=pads.Labels.Count==0?T("No controller detected"):string.Join("  •  ",pads.Labels.Values);
    RefreshSlots();
 }
 void Defaults(object sender,RoutedEventArgs e){slots=Standard();EndBind("");}
 void BeginBind(int index,bool wheel){
    if(busy&&recording){revision++;voice.Stop();}
    pending=null;capture=index;padMode=wheel;until=Now+12000;previous=pads.Read();
    RefreshSlots();controls[index,wheel?1:0].Content=T("Press now…");
    WheelInfo.Text=T(Actions[index])+"   /   "+T(wheel?"Wheel button":"Keyboard");
 }
 void EndBind(string message){
    capture=-1;RefreshSlots();WheelInfo.Text=message;SaveLayout();
 }
 void Assign(int key,string pad){
    if(capture<0)return;
    if(slots.Where((_,i)=>i!=capture).Any(x=>key>0&&x.Key==key||pad!=""&&x.Pad==pad)){
        EndBind(T("Already in use"));return;
    }
    var old=slots[capture];
    slots[capture]=padMode?old with{Pad=pad}:old with{Key=key};
    pressed[capture]=true;
    EndBind(T("Saved"));
 }
 void CaptureKey(object sender,KeyEventArgs e){
    if(capture<0)return;
    e.Handled=true;
    var key=e.Key==System.Windows.Input.Key.System?e.SystemKey:e.Key;
    if(key==System.Windows.Input.Key.Escape){EndBind("");return;}
    if(key==System.Windows.Input.Key.Delete){Assign(0,"");return;}
    if(padMode||e.IsRepeat)return;
    int vk=KeyInterop.VirtualKeyFromKey(key);
    if(vk is >=1 and <=254 && vk is not (91 or 92))Assign(vk,"");
 }
 string K(int i)=>slots[i].Key>0?KeyInterop.KeyFromVirtualKey(slots[i].Key).ToString():"—";
 void RefreshSlots(){
    if(!started)return;
    for(int i=0;i<slots.Length;i++){
        controls[i,0].Content=slots[i].Key>0?K(i):"+ "+T("Keyboard");
        var parts=slots[i].Pad.Split('/');
        string name=parts.Length==2?pads.Labels.GetValueOrDefault(parts[0],T("Controller")):"";
        controls[i,1].Content=parts.Length!=2?"+ "+T("Wheel button"):name[..Math.Min(20,name.Length)]+"  ·  "+parts[1];
    }
    RadarKey.Text=T(Actions[RadarSlot])+"   ·   "+K(RadarSlot)+(slots[RadarSlot].Pad.Length>0?"   /   "+controls[RadarSlot,1].Content:"");
    BindingHint.Text=AllowPit.IsChecked!=true?T("Pit requests disabled"):Direct.IsChecked==true?T("Direct pit commands"):$"{K(0)}  {T("Talk")}     {K(1)}  {T("Confirm")}     {K(2)}  {T("Cancel")}";
    Talk.Content=T("Hold to talk")+"  "+K(0);
 }
 void HoldStart(object s,MouseButtonEventArgs e){mouseTalk=true;Talk.CaptureMouse();e.Handled=true;}
 void HoldEnd(object s,MouseButtonEventArgs e){mouseTalk=false;Talk.ReleaseMouseCapture();e.Handled=true;}
 void ReleaseTalk(object s,MouseEventArgs e)=>mouseTalk=false;
 void ReadControls(){
    var down=pads.Read();
    if(capture>=0){
        if(Now>=until)EndBind(T("Timed out"));
        else if(padMode&&down.Except(previous).FirstOrDefault() is string hit)Assign(0,hit);
        previous=down;return;
    }
    previous=down;
    for(int i=0;i<slots.Length;i++){
        var s=slots[i];
        bool keyboard=s.Key>0&&GetAsyncKeyState(s.Key)<0;
        if(IsActive&&Keyboard.FocusedElement is System.Windows.Controls.Primitives.TextBoxBase or PasswordBox && s.Key is not (>=112 and <=135))keyboard=false;
        bool active=keyboard||down.Contains(s.Pad)||(i==0&&mouseTalk);
        bool edge=active&&!pressed[i];pressed[i]=active;
        if(!edge)continue;
        if(i==RadarSlot){EditRadar.IsChecked=!Editing;continue;}
        if(i==3){EnabledVoice.IsChecked=!master;continue;}
        if(!master)continue;
        switch(i){
            case 0: if(calibrating)break;manualQueued=true;if(ambient&&recording){revision++;voice.Stop();recording=false;}break;
            case 1:Confirm(null,null);break;
            case 2:
                if(busy){revision++;activeDecode?.Cancel();if(recording){recording=false;voice.Stop();}MicState.Text=T("Cancel");}
                Cancel(null,null);break;
            case 4:Speak.IsChecked=Speak.IsChecked!=true;if(Speak.IsChecked!=true)Playback.Interrupt();break;
            default:if(pending==null&&(!busy||ambient))Run(Actions[i]);break;
        }
    }
    if(!master)return;
    if(!pressed[0])manualQueued=false;
    if(pressed[0]&&manualQueued&&!busy&&!calibrating&&Voice.Ready&&checking==null){manualQueued=false;Listen();}
    if((!tune.Adaptive||!pressure||Now-voiceIdle>=1500)&&!calibrating&&!busy&&Voice.Ready&&Listening.SelectedIndex>0&&Now>mutedUntil&&pending==null&&checking==null&&!pressed[0])Listen(true);
    if(recording&&((!ambient&&!pressed[0])||Now-start>9000)){recording=false;if(!ambient)pttEnd=Now;voice.Stop();if(!ambient&&pttOpened){pttOpened=false;KeySound(false);}MicState.Text=T("Recognizing…");}
 }
}
