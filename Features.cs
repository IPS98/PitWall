using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using NAudio.Wave;
using Microsoft.Win32;

public partial class PitWindow {
 record Options(string Driver,string Team,string Event,string Limit,string Roster,string Sync,int Device,int Style,bool Name,bool Announce,bool Ai,string Model,bool Smart=false);
 string config=>Path.Combine(Voice.Folder,"options.json");
 string sync="",logName="pitwall-"+Guid.NewGuid().ToString("N")+".jsonl";
 string PathLog=>string.IsNullOrEmpty(sync)?Path.Combine(Voice.Folder,"laps"):sync;
 Race race=new();
 Engineer engineer=new();
 long mutedUntil,announceAfter;
 bool ambient,asking;
 int revision;
 
 string NamePrefix=>UseName.IsChecked==true&&!string.IsNullOrWhiteSpace(Driver.Text)?Driver.Text.Trim()+", ":"";
 SpeechPack SelectedPack=>SpeechPack.All.FirstOrDefault(x=>x.Name==Voices.SelectedItem?.ToString());
 bool downloadingVoice;
 void VoiceButton(){
    if(downloadingVoice)return;
    var pack=SelectedPack;
    bool uk=OutputLang.SelectedIndex==0&&Voices.SelectedIndex is >=0 and <=2;
    bool ready=pack?.Ready??(uk&&Lada.Ready);
    LadaButton.IsEnabled=!ready&&(uk||pack!=null);
    LadaButton.Content=ready?U("✓ Голос готовий","✓ Voice ready","✓ Голос готов"):uk?U("Завантажити голоси","Get voices","Скачать голоса")+" • 77 MB":pack!=null?U("Завантажити голос","Get voice","Скачать голос")+$" • {pack.Size} MB":"Windows SAPI";
 }
 async void InstallLada(object sender,RoutedEventArgs e){
    downloadingVoice=true;LadaButton.IsEnabled=false;LadaButton.Content="Downloading…";
    try{if(SelectedPack is SpeechPack pack)await pack.Install();else await Lada.Install();Status.Text="Voice ready";}
    catch(Exception ex){Status.Text=ex.Message;}finally{downloadingVoice=false;VoiceButton();}
 }
 void TryVoice(object sender,RoutedEventArgs e){
    Status.Text=master&&Speak.IsChecked==true?U("Перевірка голосу","Voice check","Проверка голоса"):U("Увімкни асистента й озвучення.","Enable assistant and voice replies.","Включи ассистента и озвучку.");
    Say(NamePrefix+L("перевірка зв’язку. Як мене чути?","radio check. Do you copy?","проверка связи. Как слышно?"));
 }
 void InitOptions(){

    Listening.ItemsSource=new[]{"Push to talk","Wake phrase • queries only","Always listening • queries only"};
    Personality.ItemsSource=new[]{"Concise","Encouraging","Technical"};
    Listening.SelectedIndex=Personality.SelectedIndex=0;
    Devices.Items.Add("Windows default");
    try{for(int i=0;i<WaveIn.DeviceCount;i++)Devices.Items.Add(WaveIn.GetCapabilities(i).ProductName);}catch{}
    Devices.SelectedIndex=0;
    try{
        if(File.Exists(config)){
            var o=JsonSerializer.Deserialize<Options>(File.ReadAllText(config));
            if(!string.IsNullOrWhiteSpace(o.Driver)){if(profiles.ContainsKey(o.Driver))Driver.SelectedItem=o.Driver;Driver.Text=o.Driver;Identity.Text=o.Driver;}
            Team.Text=o.Team;EventName.Text=o.Event;Limit.Text=o.Limit;Roster.Text=o.Roster;
            sync=o.Sync??"";Devices.SelectedIndex=Math.Clamp(o.Device,0,Devices.Items.Count-1);
            Personality.SelectedIndex=Math.Clamp(o.Style,0,2);
            UseName.IsChecked=o.Name;Updates.IsChecked=o.Announce;AI.IsChecked=o.Ai;SmartPit.IsChecked=o.Smart;Model.Text=o.Model;
        }
    }catch(Exception ex){Say(ex.Message,false);}
    Driver.SelectionChanged+=(_,_)=>{engineer=new();revision++;pending=null;};
    Listening.SelectionChanged+=(_,_)=>{if(ambient&&recording)voice.Stop();revision++;UpdateGuide();};
    SmartPit.Unchecked+=(_,_)=>StopIntent();
    AI.Unchecked+=(_,_)=>StopIntent();
    Model.TextChanged+=(_,_)=>StopIntent();
    Garage();SetupControls();ReadArchive(null,null);
    if(master&&Driver.Text.Length>0)Say(NamePrefix+L("радіо готове","radio ready","радио готово"));
 }
 bool Persist(){
    try{
        Directory.CreateDirectory(Voice.Folder);
        LocalSettings.Write(config,JsonSerializer.Serialize(new Options(Driver.Text.Trim(),Team.Text.Trim(),EventName.Text.Trim(),Limit.Text,Roster.Text,sync,Devices.SelectedIndex,Personality.SelectedIndex,UseName.IsChecked==true,Updates.IsChecked==true,AI.IsChecked==true,Model.Text.Trim(),SmartPit.IsChecked==true)));
        SaveOverlay();
        RememberSpeaker();
        LocalSettings.Write(prefs,JsonSerializer.Serialize(new Preferences(Outputs.SelectedIndex,voice.Threshold,RadioEffect.IsChecked==true,Voices.Text,Loss.Text,Capacity.Text,FollowDriver.IsChecked==true,Voice.Choice==1,Voice.Choice,PttSound.IsChecked==true,ShortCommands.IsChecked==true,CpuOnly.IsChecked==true,speakers,InputLang.SelectedIndex,OutputLang.SelectedIndex)));
        Status.Text=U("Збережено. Після перезапуску мікрофон працює за кнопкою.","Saved. Listening resets to push-to-talk on restart.","Сохранено. После перезапуска микрофон работает по кнопке.");
        return true;
    }catch(Exception ex){Status.Text=ex.Message;Say(ex.Message,false);return false;}
 }
 void Page(object sender,RoutedEventArgs e){
    EndBind("");
    var index=Array.IndexOf(Navs(),sender);
    var pages=new[]{RadioPage,TeamPage,OptionsPage,HistoryPage,KeysPage,PitPage,OverlayPage};
    for(int i=0;i<pages.Length;i++)pages[i].Visibility=i==index?Visibility.Visible:Visibility.Collapsed;
    Heading.Text=Navs()[index].Content.ToString();Scroll.ScrollToTop();
    if(index==2&&download==null)Models(null,null);
    if(index==3)ReadArchive(null,null);if(index==1)Reload(null,null);
 }
 void Apply(object sender,RoutedEventArgs e){
    if(Driver.Text.Trim().Length is >0 and <=40)Save(null,null);else Persist();
    if(TeamPage.Visibility==Visibility.Visible)Reload(null,null);
 }
 int ToGo()=>string.IsNullOrWhiteSpace(Laps.Text)?Race.Remaining(D("SessionLapsRemainEx"),D("SessionTimeRemain"),D("LapLastLapTime")):int.TryParse(Laps.Text,out int n)?n:0;
 int Cap()=>int.TryParse(Limit.Text,out int n)&&n is >0 and <=999?n:0;
 string[] Names()=>Roster.Text.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
 string NextName()=>Names().Skip(1).FirstOrDefault()??"—";
 void Handover(object sender,RoutedEventArgs e){
    var names=Names();if(names.Length<2||pending!=null||checking!=null||busy)return;
    Roster.Text=string.Join(", ",names.Skip(1).Append(names[0]));
    Driver.Text=names[1];if(profiles.ContainsKey(names[1]))Driver.SelectedItem=names[1];
    race.DriverLaps=0;engineer=new();revision++;Apply(null,null);
    Say(NamePrefix+L("твоя зміна","your stint","твоя смена"));
 }
 void Choose(object sender,RoutedEventArgs e){
    var picker=new OpenFolderDialog{Title="Share new lap records in this folder"};
    if(picker.ShowDialog()==true){sync=picker.FolderName;Persist();Reload(null,null);}
 }
 void Local(object sender,RoutedEventArgs e){sync="";Persist();Reload(null,null);}
 int readId;
 async void Reload(object sender,RoutedEventArgs e){
    var cap=Cap();int rem=ToGo();

    Rotation.Text=StrategyMath.Rotation(Roster.Text,rem,cap,race.DriverLaps,Range,Tank/stint.Avg(5));
    string dir=PathLog;Folder.Text=dir;
    int id=++readId;
    try{
        var all=await Task.Run(()=>History.Load(dir).Concat(History.Load(Path.Combine(Voice.Folder,"laps"))).DistinctBy(x=>x.Id).ToList());
        if(id!=readId)return;
        var laps=all.Where(r=>r.Team==Team.Text.Trim()&&r.Event==EventName.Text.Trim()).OrderByDescending(r=>r.Utc).ToList();
        Results.Text="Driver                Laps     Avg (s)     Best (s)\n"+string.Join("\n",laps.GroupBy(x=>x.Driver).Select(g=>$"{g.Key,-22}{g.Count(),4} {g.Average(x=>x.Seconds),11:F3} {g.Min(x=>x.Seconds),11:F3}"))+"\n\nRecent laps • UTC\n"+string.Join("\n",laps.Take(40).Select(r=>$"{r.Utc:MM-dd HH:mm}   {r.Driver}   #{r.Lap}   {r.Seconds:F3} s"));
    }catch(Exception ex){Results.Text=ex.Message;}
 }
 void SaveLap(){
    if(RecordHistory.IsChecked!=true||demo||string.IsNullOrWhiteSpace(Driver.Text)||D("LapLastLapTime")<=0||!double.IsFinite(D("LapLastLapTime")))return;
    var row=new LapRow(DateTime.UtcNow,Team.Text.Trim(),Driver.Text.Trim(),EventName.Text.Trim(),(int)D("LapCompleted"),D("LapLastLapTime"),Guid.NewGuid().ToString("N")){
        Session=sim.Info.Session is "" or "0"?raceId:sim.Info.Session+"-"+D("SessionNum"),
        Track=sim.Info.Track,Position=(int)D("PlayerCarClassPosition"),Fuel=D("FuelLevel"),
        Full=throttle/Math.Max(1,samples),Braking=brake/Math.Max(1,samples),Splits=sectorClock.Times.ToArray()};
    samples=0;throttle=brake=0;
    recent.Add(row);known.Add(row.Id);if(recent.Count>500)recent.RemoveAt(0);
    var path=Path.Combine(PathLog,logName);
    _=Task.Run(()=>{try{History.Append(path,row);}catch(Exception ex){Dispatcher.InvokeAsync(()=>Say(ex.Message,false));}});
 }
 string RivalInfo(Rival r,bool ahead){
    if(r==null)return L("Немає даних","No data","Нет данных");
    string text=(ahead?L("Попереду ","Ahead ","Впереди "):L("Позаду ","Behind ","Позади "))+F(r.Gap)+L(" секунд"," seconds"," секунд");
    if(r.InPit)return text+L(", у боксах",", in pit lane",", в боксах");
    if(double.IsFinite(r.Pace))text+=L(". Зближення ",". Closing rate ",". Сближение ")+F(r.Pace,"0.00")+L(" за коло"," per lap"," за круг");
    if(r.Catch<100)text+=L(". Орієнтовно кіл до зближення ",". Estimated laps to catch ",". Примерно кругов до сближения ")+F(r.Catch);
    return text;
 }
 string Sectors()=>sectorClock.Times.Length>0?L("Сектори ","Sectors ","Секторы ")+string.Join(", ",sectorClock.Times.Select(x=>x>0?F(x,"0.00"):"—")):L("Третини кола ","Lap thirds ","Трети круга ")+string.Join(", ",race.Splits.Select(v=>v>0?F(v):"—"));
 void RaceTick(){
    if(D("IsOnTrack")!=1||D("IsReplayPlaying")!=0){race=new();return;}
    if(!race.Update(d))return;
    SaveLap();
    if(!master||Updates.IsChecked!=true||(busy&&!ambient)||pending!=null||checking!=null)return;
    if(Names().Length>1&&race.DriverLaps==Cap()-1)Say(NamePrefix+L("наступний пілот ","next driver ","следующий пилот ")+NextName());
    else if(race.Behind?.Catch<=3&&Now>announceAfter){announceAfter=Now+90000;Say(NamePrefix+RivalInfo(race.Behind,false));}
 }
 async void Ask(string question){
    if(asking||AI.IsChecked!=true){Say("Enable Ollama in Voice & AI or wait for a reply.",false);return;}
    long request=questionId;int rev=revision;asking=true;Say("Ollama …",false);
    try{
        string context=$"Demo={demo}. Position={Pos("PlayerCarPosition")}. Fuel remaining in liters={F(D("FuelLevel"))}. Estimated fuel endurance in laps={F(Range)}. Race laps to finish={ToGo()}. Average liters per lap={F(stint.Avg(5))}. Air Celsius={F(D("AirTemp"))}. Track Celsius={F(Track)}. Gap ahead seconds={F(race.Ahead?.Gap??double.NaN)}. Gap behind seconds={F(race.Behind?.Gap??double.NaN)}.";
        var result=await engineer.Ask(Model.Text.Trim(),question,context,OutputLang.Text,Personality.Text);
        if(request==questionId&&master&&rev==revision&&pending==null&&checking==null&&AI.IsChecked==true){
            if(Spoken.SafeAdvice(result))Say(NamePrefix+result);
            else Say(L("Нечітка відповідь ШІ. Перевір показники.","Unclear AI reply. Check telemetry.","Неясный ответ ИИ. Проверь показатели."),false);
        }
    }catch(Exception ex){Say("Ollama • "+ex.Message,false);}finally{asking=false;}
 }
}
