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

 long Now=>Environment.TickCount64;
 int epoch;
 Order pending,checking;
 long deadline,start,next;
 bool manualQueued;
 bool[] pressed=new bool[3];
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 public PitWindow(){
    InitializeComponent();
    if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true"&&Environment.GetCommandLineArgs().Contains("--ci-test"))Loaded+=async (_,_)=>await Acceptance();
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
    ModelState();Demo();InitOptions();
    Say(L("Демо. Спробуй «Яка позиція?» або «Дозаправка 20 літрів».","Demo. Try position or add 20 liters.","Демо. Спроси позицию или скажи «Заправь 20 литров»."),false);
    var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(45)};
    timer.Tick+=(_,_)=>Tick();timer.Start();
    Closed+=(_,_)=>{timer.Stop();voice.Stop();sim.Dispose();};
 }
 bool installing;
 void ModelState(){
    if(installing)return;
    InstallBtn.Content=Voice.Ready?(Voice.Quality?"Small ready":"Base ready"):(Voice.Quality?"Get Whisper • 190 MB":"Get Whisper • 148 MB");
    InstallBtn.IsEnabled=!Voice.Ready;MicState.Text=Voice.Ready?Listening.SelectedIndex>0?"Hands free":"Hold F8":"Text mode";
 }
 void Save(object sender,RoutedEventArgs e){
    string n=Driver.Text.Trim();
    if(n.Length is <1 or >40){Say("Enter a profile name (1–40 characters)",false);return;}
    profiles[n]=new(InputLang.SelectedIndex,OutputLang.SelectedIndex,Speak.IsChecked==true,Alerts.IsChecked==true);
    try{Directory.CreateDirectory(Voice.Folder);File.WriteAllText(settings,JsonSerializer.Serialize(profiles));
    Driver.ItemsSource=profiles.Keys.ToList();Driver.SelectedItem=n;Persist();Say("Profile saved • "+n,false);}catch(Exception ex){Say(ex.Message,false);}
 }
 async void Download(object sender,RoutedEventArgs e){
    installing=true;Recognition.IsEnabled=false;InstallBtn.IsEnabled=false;InstallBtn.Content="Downloading…";
    try{await Voice.Install();}catch(Exception ex){Say(ex.Message,false);}finally{installing=false;Recognition.IsEnabled=true;ModelState();}
 }
 async void Say(string s,bool talk=true){
    Log.AppendText($"{DateTime.Now:HH:mm:ss}  {s}\n");
    if(Log.Text.Length>16000)Log.Text=Log.Text[4000..];
    Log.ScrollToEnd();
    if(!talk||Speak.IsChecked!=true||(recording&&!ambient))return;
    try{
        if(ambient&&recording){revision++;voice.Stop();}
        Playback.Device=Outputs.SelectedIndex-1;Playback.Filter=RadioEffect.IsChecked==true;
        mutedUntil=Now+45000;
        int seq=++speechId;
        try{
            if(SelectedPack is SpeechPack pack&&pack.Ready)await pack.Speak(s);
            else if(OutputLang.SelectedIndex==0 && Lada.Ready && Voices.SelectedIndex<=2){
                await Lada.Speak(s,Math.Max(0,Voices.SelectedIndex));
            }else await Playback.Sapi(s,new[]{"422","409","419"}[OutputLang.SelectedIndex],Voices.Text);
        }finally{if(seq==speechId)mutedUntil=Now+350;}
    }catch(Exception ex){Say("Voice • "+ex.GetBaseException().Message,false);}
 }
 int speechId;
 void Demo(){
    connected=true;stint=new();stint.Burns.AddRange(new[]{2.4,2.5,2.6,2.5,2.5});
    d=new(){["Precipitation"]=0,["FuelLevel"]=18.5,["PitSvFlags"]=31,["PitSvFuel"]=12,["PlayerCarPosition"]=7,["PlayerCarClassPosition"]=4,["AirTemp"]=24,["TrackTempCrew"]=36,["LapBestLapTime"]=107.325};
    race.Ahead=new(1,4.2,.31,false);race.Behind=new(2,1.8,.3,false);race.Splits=[32.6,38.1,36.625];
    Laps.Text="12";Render();
 }
 void Switch(object sender,RoutedEventArgs e){
    demo=!demo;Mode.Content=demo?"Connect to iRacing":"Back to demo";
    Reset();sim.Dispose();if(demo)Demo();else Refresh();
 }
 void Reset(){
    epoch++;revision++;raceId=Guid.NewGuid().ToString("N");activeDriver="";weather=new();sectorClock=new();samples=0;brake=throttle=0;oldRain=double.NaN;engineer=new();race=new();connected=false;d.Clear();pending=checking=null;warning=false;stint=new();Laps.Clear();Render();
 }
 void Refresh(){
    if(demo){Render();return;}
    Dictionary<string,double> fresh;
    try{fresh=sim.Read();}catch{sim.Dispose();if(connected)Reset();return;}
    if(connected && (fresh.GetValueOrDefault("SessionNum")!=D("SessionNum") || fresh.GetValueOrDefault("SessionTime")<D("SessionTime")-1))Reset();
    d=fresh;connected=true;Analytics();RaceTick();
    if(D("IsOnTrack")==1 && D("IsReplayPlaying")==0)
        stint.Track((int)D("LapCompleted"),D("FuelLevel"),D("OnPitRoad")==1);
    else stint=new();
    Render();
    if(checking!=null && Radio.Verified(checking,(int)D("PitSvFlags"),D("PitSvFuel"))){
        var o=checking;checking=null;Say(L("Перевірено. ","Verified. ","Проверено. ")+Describe(o));
    }
    if(Range>3)warning=false;
    if(Range<=2.5&&!warning&&Alerts.IsChecked==true&&pending==null&&checking==null&&(!busy||ambient)){
        warning=true;Say(NamePrefix+L("Мало пального. ","Low fuel. ","Мало топлива. ")+Fuel());
    }
 }
 double Range=>D("FuelLevel")/stint.Avg(5);
 double Track=>double.IsFinite(D("TrackTempCrew"))?D("TrackTempCrew"):D("TrackTemp");
 string F(double x,string format="0.0")=>double.IsFinite(x)?x.ToString(format):"—";
 string Pos(string k)=>D(k)>0?F(D(k),"0"):"—";
 void Render(){
    UpdatePanels();
    Identity.Text=Driver.Text;
    Traffic.Text=$"Class gap ≈   ↑ {F(race.Ahead?.Gap??double.NaN)} s    ↓ {F(race.Behind?.Gap??double.NaN)} s      •      Laps to go   {(ToGo()>0?ToGo().ToString():"—")}     •     Driver laps   {race.DriverLaps}";
    State.Text=demo?"●  DEMO":connected?"●  LIVE":"○  WAITING FOR SIM";
    V0.Text=Pos("PlayerCarPosition")+" / "+Pos("PlayerCarClassPosition");
    V1.Text=F(D("FuelLevel"));V2.Text=F(Range)+" / "+F(stint.Avg(5),"0.00");V3.Text=F(D("AirTemp"))+" / "+F(Track);
    int f=(int)D("PitSvFlags");
    Pit.Text=f<0?"Pit service unavailable":$"PIT    •    Fuel  {((f&16)>0?F(D("PitSvFuel"))+" L":"off")}     /     Tires  {System.Numerics.BitOperations.PopCount((uint)f&15)} of 4";
    Strategy.Text=$"Avg 3 / 5 / 10    {F(stint.Avg(3))}   /   {F(stint.Avg(5))}   /   {F(stint.Avg(10))} L     •     "+(connected?Plan():"Waiting for live data");
 }
 string Plan(){
    int n=ToGo();if(n<1||n>999)return L("Вкажи кількість кіл до фінішу","Enter laps to go","Укажи число кругов до финиша");
    if(stint.Burns.Count==0)return L("Потрібне повне коло","Waiting for a full lap","Нужен полный круг");
    var a=stint.Need(n,D("FuelLevel"));
    var p=FuelPlan.Create(n,D("FuelLevel"),Tank,stint.Avg(5));
    if(p?.Stops>1)return L($"Загалом {p.Total} л. Зупинок {p.Stops}, перша до {p.First} л",$"Total {p.Total} L. {p.Stops} stops, first up to {p.First} L",$"Всего {p.Total} л. Остановок {p.Stops}, первая до {p.First} л");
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
 void Run(string text,bool passive=false){
    if(checking!=null)return;
    if(!passive&&ambient&&recording){revision++;voice.Stop();recording=false;}
    pending=null;Say("› "+text,false);
    if(!connected){Say("Waiting for iRacing",false);return;}
    if(Radio.Parse(text) is Order o){
        if(passive){Say("PTT required for pit requests",false);return;}pending=o;deadline=Now+12000;
        Say((demo?L("Демо. ","Demo. ","Демо. "):"")+Describe(o)+L(". Підтвердь F9",". Confirm F9",". Подтверди F9"));return;
    }
    var s=Radio.Clean(text);
    bool Has(params string[] words)=>words.Any(w=>s.Contains(w));
    if(s.StartsWith("ai ")||s.StartsWith("ші ")||s.StartsWith("ии ")){Ask(text);return;}
    if(Has("економ","сэконом","fuel saving","save fuel")){
        var p=FuelPlan.Create(ToGo(),D("FuelLevel"),Tank,stint.Avg(5));
        Say(p==null?Plan():p.Stops==0?L("Запас достатній","Enough fuel","Запаса достаточно"):L("Для мінус однієї зупинки економ на колі ","To remove a stop save per lap ","Для сокращения остановок экономь на круге ")+F(p.SavePerLap,"0.00")+" L");
    }
    else if(Has("rejoin","після піт","после пит","pit exit","after pit"))Say(Rejoin());
    else if(Has("driving style","стиль водіння","стиль езды"))Say(DriverMemory());
    else if(Has("who am i","як мене звати","хто я","как меня зовут"))Say(Driver.Text.Length>0?Driver.Text:L("Введи ім’я","Enter a name","Введи имя"));
    else if(Has("next driver","наступний пілот","следующий пилот"))Say(NextName());
    else if(Has("сектор","sector"))Say(Sectors());
    else if(Has("позаду","наздоганяє","сзади","догоняет","behind"))Say(NamePrefix+RivalInfo(race.Behind,false));
    else if(Has("попереду","впереди","ahead"))Say(NamePrefix+RivalInfo(race.Ahead,true));
    else if(Has("позиці","позиц","position","place","який я","какой я"))Say(NamePrefix+L("Позиція ","Position ","Позиция ")+V0.Text.Split('/')[0]+L(", у класі ",", in class ",", в классе ")+Pos("PlayerCarClassPosition"));
    else if(Has("погод","дощ","дожд","rain","weather","температур","temperature"))Say(L("Повітря ","Air ","Воздух ")+F(D("AirTemp"))+L(", траса ",", track ",", трасса ")+F(Track)+L(" градусів"," degrees Celsius"," градусов")+Rain());
    else if(Has("strategy","стратег","фініш","финиш","finish"))Say(Plan());
    else if(Has("найкращ","best lap","лучш"))Say(D("LapBestLapTime")>0?F(D("LapBestLapTime"),"0.000")+L(" секунд"," seconds"," секунд"):"—");
    else if(Has("пальн","топлив","скільки кіл","сколько круг","fuel left","how much fuel","how many laps")||s=="fuel")Say(Fuel());
    else if(Has("додай","заправ","долий","літр","литр","гума","гуму","резину","add ","liter","litre","tyres","tires"))Say(L("Змін немає. Уточни одну команду.","No changes. Repeat one command.","Без изменений. Уточни одну команду."));
    else if(AI.IsChecked==true)Ask(text);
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
    if(o.Mode==2&&Tank>0&&o.Liters>Tank){Say("Fuel request exceeds tank capacity");return;}
    if(D("IsOnTrack")!=1||D("IsReplayPlaying")!=0||D("OnPitRoad")!=0||!double.IsFinite(D("PitSvFlags"))||!Sim.Send(o.Mode,o.Liters)){
        Say("Blocked. Drive on track, outside pit road.");return;
    }
    checking=o;deadline=Now+3000;
 }
 void Tick(){
    if(Now>=next){next=Now+200;Refresh();}
    if(Now>=deadline){
        if(pending!=null)Cancel(null,null);
        if(checking!=null){checking=null;Say(L("Перевір піт-меню","Check pit menu","Проверь пит-меню"));}
    }
    bool wheel=PollWheel();
    bool hold=GetAsyncKeyState(119)<0||wheel;
    if(hold&&ambient&&recording){revision++;recording=false;voice.Stop();manualQueued=true;}
    if(!hold)manualQueued=false;
    if(hold&&manualQueued&&!busy&&!calibrating&&Voice.Ready&&checking==null){manualQueued=false;Listen();}
    for(int i=0;i<3;i++){
        bool down=GetAsyncKeyState(119+i)<0||(i==0&&wheel);
        if(down&&!pressed[i]){
            if(i==0&&!calibrating&&!busy&&Voice.Ready&&checking==null)Listen();
            if(i==1)Confirm(null,null);
            if(i==2)Cancel(null,null);
        }
        pressed[i]=down;
    }
    if(!calibrating && !busy && Voice.Ready && Listening.SelectedIndex>0 && Now>mutedUntil && pending==null && checking==null && !pressed[0] && bindEnd==0)Listen(true);
    if(recording&&((!ambient&&!pressed[0])||Now-start>9000)){recording=false;voice.Stop();MicState.Text="Decoding…";}
 }
 async void Listen(bool passive=false){
    if(!passive)Playback.Interrupt();
    ambient=passive;int rev=revision,listen=Listening.SelectedIndex;
    busy=recording=true;pending=null;start=Now;int generation=epoch;
    try{
        MicState.Text="● Recording";
        var lang=new[]{"uk","en","ru","auto"}[InputLang.SelectedIndex];
        var bytes=await voice.Start(Devices.SelectedIndex-1,passive).WaitAsync(TimeSpan.FromSeconds(13));
        recording=false;
        if(rev!=revision||passive&&(Now<mutedUntil||pending!=null||checking!=null))return;
        var s=await Task.Run(()=>voice.Decode(bytes,lang));
        if(generation!=epoch||rev!=revision||string.IsNullOrWhiteSpace(s)||pending!=null||checking!=null)return;
        if(passive&&listen==1){
            var match=System.Text.RegularExpressions.Regex.Match(Radio.Clean(s),@"^(?:pit ?wall|піт ?волл?|пит ?волл?)[, .!]+(.+)$");
            if(!match.Success)return;
            s=match.Groups[1].Value;
        }
        Run(s,passive);
    }catch(Exception ex){Listening.SelectedIndex=0;Say(ex.GetBaseException().Message,false);}
    finally{voice.Release();ambient=busy=recording=false;ModelState();}
 }
}
