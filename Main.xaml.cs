using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.IO;
using System.Text.Json;
using System.Runtime.InteropServices;

public partial class PitWindow:Window {
 record Profile(int Mic,int Reply,bool Speech,bool Warn);
 Dictionary<string,Profile> profiles=new();
 string settings=Path.Combine(Voice.Folder,"profiles.json");
 Voice voice=new();
 Sim sim=new();
 Stint stint=new();
 bool demo=true,connected,warning,busy,recording;
 Dictionary<string,double> d=new();
 double D(string k)=>d.GetValueOrDefault(k,double.NaN);
 string L(string uk,string en,string ru)=>OutputLang.SelectedIndex switch{1=>en,2=>ru,_=>uk};
 dynamic speaker;
 int voiceLang=-1;
 long Now=>Environment.TickCount64;
 int epoch;
 Order pending,checking;
 long deadline,start,next;
 bool[] pressed=new bool[3];
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 public PitWindow(){
    InitializeComponent();
    InputLang.ItemsSource=new[]{"Українська","English","Русский","Auto"};
    OutputLang.ItemsSource=new[]{"Українська","English","Русский"};
    InputLang.SelectedIndex=OutputLang.SelectedIndex=0;
    try{if(File.Exists(settings))profiles=JsonSerializer.Deserialize<Dictionary<string,Profile>>(File.ReadAllText(settings))??new();}catch{}
    Driver.SelectionChanged+=(_,_)=>{
        if(Driver.SelectedItem is string name && profiles.TryGetValue(name,out var p)){
            InputLang.SelectedIndex=p.Mic;OutputLang.SelectedIndex=p.Reply;Speak.IsChecked=p.Speech;Alerts.IsChecked=p.Warn;
        }
    };
    Driver.ItemsSource=profiles.Keys.ToList();
    if(profiles.Count>0)Driver.SelectedIndex=0;
    ModelState();Demo();
    Say(L("Демо. Спробуй «Яка позиція?» або «Дозаправка 20 літрів».","Demo. Try position or add 20 liters.","Демо. Спроси позицию или скажи «Заправь 20 литров»."),false);
    var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(45)};
    timer.Tick+=(_,_)=>Tick();timer.Start();
    Closed+=(_,_)=>{timer.Stop();voice.Stop();sim.Dispose();};
 }
 void ModelState(){
    InstallBtn.Content=Voice.Ready?"Whisper ready":"Get Whisper • 148 MB";
    InstallBtn.IsEnabled=!Voice.Ready;MicState.Text=Voice.Ready?"Hold F8":"Text mode";
 }
 void Save(object sender,RoutedEventArgs e){
    string n=Driver.Text.Trim();
    if(n.Length is <1 or >40){Say("Enter a profile name (1–40 characters)",false);return;}
    profiles[n]=new(InputLang.SelectedIndex,OutputLang.SelectedIndex,Speak.IsChecked==true,Alerts.IsChecked==true);
    try{Directory.CreateDirectory(Voice.Folder);File.WriteAllText(settings,JsonSerializer.Serialize(profiles));
    Driver.ItemsSource=profiles.Keys.ToList();Driver.SelectedItem=n;Say("Profile saved • "+n,false);}catch(Exception ex){Say(ex.Message,false);}
 }
 async void Download(object sender,RoutedEventArgs e){
    InstallBtn.IsEnabled=false;InstallBtn.Content="Downloading…";
    try{await Voice.Install();}catch(Exception ex){Say(ex.Message,false);}finally{ModelState();}
 }
 void Say(string s,bool talk=true){
    Log.AppendText($"{DateTime.Now:HH:mm:ss}  {s}\n");
    if(Log.Text.Length>16000)Log.Text=Log.Text[4000..];
    Log.ScrollToEnd();
    if(!talk||Speak.IsChecked!=true||recording)return;
    try{
        speaker??=Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice"));
        int lang=OutputLang.SelectedIndex;
        if(voiceLang!=lang){
            voiceLang=-1;
            dynamic list=speaker.GetVoices("Language="+new[]{"422","409","419"}[lang],"");
            if(list.Count==0){Say("No matching Windows SAPI voice. Text only.",false);return;}
            speaker.Voice=list.Item(0);voiceLang=lang;
        }
        speaker.Speak(s,19);
    }catch{Say("Windows speech unavailable",false);}
 }
 void Demo(){
    connected=true;stint=new();stint.Burns.AddRange(new[]{2.4,2.5,2.6,2.5,2.5});
    d=new(){["FuelLevel"]=18.5,["PitSvFlags"]=31,["PitSvFuel"]=12,["PlayerCarPosition"]=7,["PlayerCarClassPosition"]=4,["AirTemp"]=24,["TrackTempCrew"]=36,["LapBestLapTime"]=107.325};
    Laps.Text="12";Render();
 }
 void Switch(object sender,RoutedEventArgs e){
    demo=!demo;Mode.Content=demo?"Connect to iRacing":"Back to demo";
    Reset();sim.Dispose();if(demo)Demo();else Refresh();
 }
 void Reset(){
    epoch++;connected=false;d.Clear();pending=checking=null;warning=false;stint=new();Laps.Clear();Render();
 }
 void Refresh(){
    if(demo){Render();return;}
    Dictionary<string,double> fresh;
    try{fresh=sim.Read();}catch{sim.Dispose();if(connected)Reset();return;}
    if(connected && (fresh.GetValueOrDefault("SessionNum")!=D("SessionNum") || fresh.GetValueOrDefault("SessionTime")<D("SessionTime")-1))Reset();
    d=fresh;connected=true;
    if(D("IsOnTrack")==1 && D("IsReplayPlaying")==0)
        stint.Track((int)D("LapCompleted"),D("FuelLevel"),D("OnPitRoad")==1);
    else stint=new();
    Render();
    if(checking!=null && Radio.Verified(checking,(int)D("PitSvFlags"),D("PitSvFuel"))){
        var o=checking;checking=null;Say(L("Перевірено. ","Verified. ","Проверено. ")+Describe(o));
    }
    if(Range>3)warning=false;
    if(Range<=2.5&&!warning&&Alerts.IsChecked==true&&pending==null&&checking==null&&!busy){
        warning=true;Say((Driver.Text.Length>0?Driver.Text+", ":"")+L("Мало пального. ","Low fuel. ","Мало топлива. ")+Fuel());
    }
 }
 double Range=>D("FuelLevel")/stint.Avg(5);
 double Track=>double.IsFinite(D("TrackTempCrew"))?D("TrackTempCrew"):D("TrackTemp");
 string F(double x,string format="0.0")=>double.IsFinite(x)?x.ToString(format):"—";
 string Pos(string k)=>D(k)>0?F(D(k),"0"):"—";
 void Render(){
    State.Text=demo?"●  DEMO":connected?"●  LIVE":"○  WAITING FOR SIM";
    V0.Text=Pos("PlayerCarPosition")+" / "+Pos("PlayerCarClassPosition");
    V1.Text=F(D("FuelLevel"));V2.Text=F(Range)+" / "+F(stint.Avg(5),"0.00");V3.Text=F(D("AirTemp"))+" / "+F(Track);
    int f=(int)D("PitSvFlags");
    Pit.Text=f<0?"Pit service unavailable":$"PIT    •    Fuel  {((f&16)>0?F(D("PitSvFuel"))+" L":"off")}     /     Tires  {System.Numerics.BitOperations.PopCount((uint)f&15)} of 4";
    Strategy.Text=$"Avg 3 / 5 / 10    {F(stint.Avg(3))}   /   {F(stint.Avg(5))}   /   {F(stint.Avg(10))} L     •     "+(connected?Plan():"Waiting for live data");
 }
 string Plan(){
    if(!int.TryParse(Laps.Text,out int n)||n<1||n>999)return L("Вкажи кількість кіл до фінішу","Enter laps to go","Укажи число кругов до финиша");
    if(stint.Burns.Count==0)return L("Потрібне повне коло","Waiting for a full lap","Нужен полный круг");
    var a=stint.Need(n,D("FuelLevel"));
    return L($"Додати {a} л із запасом на коло",$"Add {a} L including one spare lap",$"Добавить {a} л с запасом на круг");
 }
 string Fuel()=>F(D("FuelLevel"))+L(" літрів"," liters"," литров")+(double.IsFinite(Range)?L($", приблизно {Range:0.0} кіл",$", about {Range:0.0} laps",$", около {Range:0.0} кругов"):"");
 string Describe(Order o)=>o.Mode switch{
    7=>L("Без заміни гуми","No tire change","Без замены шин"),
    11=>L("Без заправки","No refueling","Без заправки"),
    0=>L("Скасувати всі роботи","Clear all services","Отменить все работы"),
    _=>L($"Додати {o.Liters} літрів",$"Add {o.Liters} liters",$"Добавить {o.Liters} литров")};
 void Submit(object sender,RoutedEventArgs e){Run(Command.Text);Command.Clear();}
 void Key(object sender,KeyEventArgs e){if(e.Key==System.Windows.Input.Key.Enter)Submit(sender,e);}
 void Example(object sender,RoutedEventArgs e)=>Run(((Button)sender).Content.ToString());
 void Run(string text){
    if(checking!=null)return;
    pending=null;Say("› "+text,false);
    if(!connected){Say("Waiting for iRacing",false);return;}
    if(Radio.Parse(text) is Order o){
        pending=o;deadline=Now+12000;
        Say((demo?L("Демо. ","Demo. ","Демо. "):"")+Describe(o)+L(". Підтвердь F9",". Confirm F9",". Подтверди F9"));return;
    }
    var s=Radio.Clean(text);
    bool Has(params string[] words)=>words.Any(w=>s.Contains(w));
    if(Has("позиці","позиц","position","place","який я","какой я"))Say(L("Позиція ","Position ","Позиция ")+V0.Text.Split('/')[0]+L(", у класі ",", in class ",", в классе ")+Pos("PlayerCarClassPosition"));
    else if(Has("погод","weather","температур","temperature"))Say(L("Повітря ","Air ","Воздух ")+F(D("AirTemp"))+L(", траса ",", track ",", трасса ")+F(Track)+L(" градусів"," degrees Celsius"," градусов"));
    else if(Has("strategy","стратег","фініш","финиш","finish"))Say(Plan());
    else if(Has("найкращ","best lap","лучш"))Say(D("LapBestLapTime")>0?F(D("LapBestLapTime"),"0.000")+L(" секунд"," seconds"," секунд"):"—");
    else if(Has("пальн","топлив","скільки кіл","сколько круг","fuel left","how much fuel","how many laps")||s=="fuel")Say(Fuel());
    else Say(L("Не зрозумів. Змін немає.","Unrecognized. No changes.","Не понял. Без изменений."));
 }
 void Cancel(object sender,RoutedEventArgs e){if(pending!=null){pending=null;Say(L("Скасовано","Cancelled","Отменено"));}}
 void Confirm(object sender,RoutedEventArgs e){
    if(pending==null||Now>=deadline||busy)return;
    Refresh();if(pending==null)return;
    var o=pending;pending=null;
    if(demo){
        int f=(int)D("PitSvFlags");
        d["PitSvFlags"]=o.Mode switch{7=>f&~15,11=>f&~16,0=>0,_=>f|16};
        if(o.Mode==2)d["PitSvFuel"]=o.Liters;
        Render();Say("Demo. "+Describe(o));return;
    }
    if(D("IsOnTrack")!=1||D("IsReplayPlaying")!=0||D("OnPitRoad")!=0||!double.IsFinite(D("PitSvFlags"))||!Sim.Send(o.Mode,o.Liters)){
        Say("Blocked. Drive on track, outside pit road.");return;
    }
    checking=o;deadline=Now+3000;
 }
 void Tick(){
    if(Now>=next){next=Now+350;Refresh();}
    if(Now>=deadline){
        if(pending!=null)Cancel(null,null);
        if(checking!=null){checking=null;Say(L("Перевір піт-меню","Check pit menu","Проверь пит-меню"));}
    }
    for(int i=0;i<3;i++){
        bool down=GetAsyncKeyState(119+i)<0;
        if(down&&!pressed[i]){
            if(i==0&&!busy&&Voice.Ready&&checking==null)Listen();
            if(i==1)Confirm(null,null);
            if(i==2)Cancel(null,null);
        }
        pressed[i]=down;
    }
    if(recording&&(!pressed[0]||Now-start>9000)){recording=false;voice.Stop();MicState.Text="Decoding…";}
 }
 async void Listen(){
    busy=recording=true;pending=null;start=Now;int generation=epoch;
    try{
        MicState.Text="● Recording";
        var lang=new[]{"uk","en","ru","auto"}[InputLang.SelectedIndex];
        var bytes=await voice.Start().WaitAsync(TimeSpan.FromSeconds(13));
        var s=await Task.Run(()=>voice.Decode(bytes,lang));
        if(generation==epoch)Run(s);
    }catch(Exception ex){Say(ex.GetBaseException().Message,false);}
    finally{voice.Release();busy=recording=false;ModelState();}
 }
}
