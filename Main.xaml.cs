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
 PitChange lastChange;
 PitMenu sentMenu,restoreTarget;
 long questionId;
 void ClearChanges(){conversation.Reset();coach=new();lastChange=null;sentMenu=restoreTarget=null;questionId++;}
 void Remember(PitMenu before,PitMenu after,Order order){
    if(before!=null&&before.Apply(order).Matches(after)&&!before.Matches(after))
        lastChange=new(before,after,Now+60000);
 }
 string Restored()=>L("Попередні налаштування відновлено.","Previous settings restored.","Прежние настройки восстановлены.");
 void UndoPit(){
    if(pending!=null){Cancel(null,null);return;}
    Refresh();
    var menu=PitMenu.Read(d);
    var change=lastChange;
    if(!connected||change==null||!change.Valid(menu,Now)||(!demo&&(D("IsOnTrack")!=1||D("IsReplayPlaying")!=0||D("OnPitRoad")!=0))){
        Say(L("Немає доступної зміни для скасування.","No change available to undo.","Нет доступного изменения для отмены."));return;
    }
    var steps=change.Before.RestoreFrom(menu);
    lastChange=null;
    if(steps.Count==0){Say(L("Перевір піт-меню.","Check pit menu.","Проверь пит-меню."));return;}
    if(demo){
        foreach(var step in steps)menu=menu.Apply(step);
        menu.Write(d);Render();Say(Restored());return;
    }
    sentTick=D("_tick");
    foreach(var step in steps)if(!sim.Send(step.Mode,step.Liters)){
        Say(L("Перевір піт-меню.","Check pit menu.","Проверь пит-меню."));return;
    }
    restoreTarget=change.Before;checking=steps[0];deadline=Now+3000;
    Reply.Text=L("Перевіряю піт-меню…","Checking pit menu…","Проверяю пит-меню…");
 }
 double sentTick;
 long deadline,start,next;
 bool manualQueued,pttOpened;
 long pttReply=-1;

 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 public PitWindow(){
    InitializeComponent();
    MinWidth=Math.Min(MinWidth,SystemParameters.WorkArea.Width);
    MinHeight=Math.Min(MinHeight,SystemParameters.WorkArea.Height);
    SizeChanged+=(_,args)=>{
        double scale=Math.Min(1,Math.Max(.5,(args.NewSize.Width-18)/980));
        if(Math.Abs(MainLayout.LayoutTransform.Value.M11-scale)>.001)
            MainLayout.LayoutTransform=new System.Windows.Media.ScaleTransform(scale,scale);
    };
    Height=Math.Min(Height,SystemParameters.WorkArea.Height);Width=Math.Min(Width,SystemParameters.WorkArea.Width);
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
    Driver.LostKeyboardFocus+=(_,_)=>{
        if(!Driver.IsKeyboardFocusWithin&&!Driver.IsDropDownOpen&&Driver.Text.Trim() is {Length:>0 and <=40} name&&Driver.SelectedItem as string!=name)SaveDriver(name);
    };
    // Keep hot multilingual patterns resident across commands.
    System.Text.RegularExpressions.Regex.CacheSize=Math.Max(256,System.Text.RegularExpressions.Regex.CacheSize);
    ModelState();Demo();InitOptions();InitModules();StartEngineer();
    Voice.Configure(CpuOnly.IsChecked==true);Loaded+=(_,_)=>WarmVoice();
    Status.Text=U("Демо • iRacing можна не запускати","Demo • iRacing can stay closed","Демо • iRacing можно не запускать");
    var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(45)};
    timer.Tick+=(_,_)=>Tick();timer.Start();
    Closed+=(_,_)=>{activeDecode?.Cancel();StopHud();radarEngine.Dispose();radar?.Close();timer.Stop();voice.Stop();sim.Dispose();};
 }
 string lastTiming="";
 async void WarmVoice(){
    lastTiming="";
    if(!master||!Voice.Ready||!IsLoaded||performance==0)return;
    try{await voice.Preload();}
    catch(Exception ex){Status.Text="Whisper • "+ex.GetBaseException().Message;}
 }
 bool installing;
 void ModelState(){
    if(installing)return;
    InstallBtn.Content=Voice.Ready?"✓ "+Voice.Names[Voice.Choice]:T("Get Whisper")+$" • {Voice.Sizes[Voice.Choice]} MB";
    InstallBtn.IsEnabled=!Voice.Ready;UpdateGuide();
 }
 void Save(object sender,RoutedEventArgs e){
    SaveDriver(Driver.Text.Trim());
 }
 bool SaveDriver(string n){
    if(n.Length is <1 or >40){Say("Enter a profile name (1–40 characters)",false);return false;}
    profiles[n]=new(InputLang.SelectedIndex,OutputLang.SelectedIndex,Speak.IsChecked==true,Alerts.IsChecked==true);
    try{Directory.CreateDirectory(Voice.Folder);LocalSettings.Write(settings,JsonSerializer.Serialize(profiles));
    if(!Driver.Items.Contains(n))Driver.ItemsSource=profiles.Keys.ToList();
    Driver.SelectedItem=n;Driver.Text=n;Identity.Text=n;
    if(!Persist())return false;
    Say(T("Saved")+" • "+n,false);return true;}catch(Exception ex){Say(ex.Message,false);return false;}
 }
 async void Download(object sender,RoutedEventArgs e){
    installing=true;Recognition.IsEnabled=false;InstallBtn.IsEnabled=false;InstallBtn.Content=T("Downloading…");
    try{await Voice.Install();WarmVoice();}catch(Exception ex){Say(ex.Message,false);}finally{installing=false;Recognition.IsEnabled=true;ModelState();}
 }
 async void Say(string s,bool talk=true,string spoken=null){
    Log.AppendText($"{DateTime.Now:HH:mm:ss}  {s}\n");
    if(Log.Text.Length>16000)Log.Text=Log.Text[4000..];
    Log.ScrollToEnd();
    if(talk)Reply.Text=s;
    else if(!s.StartsWith("› "))Status.Text=s;
    if(!master||!talk||Speak.IsChecked!=true||(recording&&!ambient))return;
    try{
        voiceIdle=Now;
        s=Spoken.Clean(spoken??s,OutputLang.SelectedIndex);if(s.Length==0)return;
        if(ambient&&recording){revision++;voice.Stop();}
        if((SelectedPack is {Ready:false}||OutputLang.SelectedIndex==0&&!Lada.Ready&&Voices.SelectedIndex<=2)&&!downloadingVoice)
            Status.Text=U("Голос → завантаж вибраний голос. Спробую голос Windows.","Voice → download the selected voice. Trying Windows.","Голос → скачай выбранный голос. Пробую голос Windows.");
        Playback.SkipIntro=pttReply==questionId;pttReply=-1;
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
    ClearChanges();
    connected=true;stint=new();stint.Burns.AddRange(new[]{2.4,2.5,2.6,2.5,2.5});
    d=new(){["Precipitation"]=0,["FuelLevel"]=18.5,["PitSvFlags"]=31,["PitSvFuel"]=12,["PlayerCarPosition"]=7,["PlayerCarClassPosition"]=4,["AirTemp"]=24,["TrackTempCrew"]=36,["LapBestLapTime"]=107.325};
    foreach(var key in PitPlan.Keys)d[key]=175;d["PitSvTireCompound"]=0;
    d["Lap"]=9;d["LapCompleted"]=8;d["LapLastLapTime"]=109.482;d["LapCurrentLapTime"]=43.21;
    d["PitsOpen"]=1;d["PitRepairLeft"]=0;d["PitOptRepairLeft"]=0;
    services=1;lastService=24.65;
    int index=0;
    foreach(var corner in new[]{"LF","RF","LR","RR"}){
        foreach(char zone in "LMR"){
            d[corner+"wear"+zone]=.91-.02*index-(zone=='M'?.02:0);
            d[corner+"tempC"+zone]=84+index+(zone=='L'?2:zone=='R'?-2:0);
        }
        index++;
    }
    race.Ahead=new(1,4.2,.31,false);race.Behind=new(2,1.8,.3,false);race.Splits=[32.6,38.1,36.625];
    Laps.Text="12";Render();
 }
 void Switch(object sender,RoutedEventArgs e){
    demo=!demo;hudEditing=false;SyncHud();if(HudNav.IsChecked==true)BuildHud();Mode.Content=T(demo?"Connect to iRacing":"Back to demo");UpdateGuide();
    Reset();sim.Dispose();if(demo)Demo();else Refresh();
 }
 void Reset(){
    ClearServices();ClearChanges();epoch++;revision++;raceId=Guid.NewGuid().ToString("N");activeDriver="";weather=new();sectorClock=new();samples=0;brake=throttle=0;oldRain=double.NaN;race=new();connected=false;d.Clear();pending=checking=null;warning=false;stint=new();Laps.Clear();Render();
 }
 void Refresh(){
    if(demo){Render();return;}
    Dictionary<string,double> fresh;
    try{fresh=sim.Read();}catch{sim.Dispose();if(connected)Reset();return;}
    if(connected && (fresh.GetValueOrDefault("SessionNum",double.NaN).Equals(D("SessionNum"))==false || fresh.GetValueOrDefault("SessionTime")<D("SessionTime")-1))Reset();
    d=fresh;connected=true;TrackService();Analytics();RaceTick();
    if(D("IsOnTrack")==1 && D("IsReplayPlaying")==0)
        stint.Track((int)D("LapCompleted"),D("FuelLevel"),D("OnPitRoad")==1);
    else stint=new();
    if(checking==null)ReportLap();
    if(WindowState!=WindowState.Minimized&&(Now>=uiDue||checking!=null)){Render();uiDue=Now+UiPeriod;}
    else if(RadarOn.IsChecked==true||radarEngine.Tape.Recording||radarEngine.Tape.Playing)FastRadar();
    var menu=PitMenu.Read(d);
    if(D("OnPitRoad")!=0||D("IsReplayPlaying")!=0||D("IsOnTrack")!=1){
        lastChange=null;
        if(checking!=null){checking=null;restoreTarget=null;Say(L("Перевір піт-меню","Check pit menu","Проверь пит-меню"));}
    }
    if(lastChange!=null&&!lastChange.Valid(menu,Now))lastChange=null;
    if(checking!=null&&Now<deadline&&D("_tick")!=sentTick&&menu!=null){
        if(restoreTarget!=null){
            if(restoreTarget.Matches(menu)){restoreTarget=null;checking=null;Say(Restored());}
        }else if(checking.Plan!=null){
            if(advancedTarget?.Matches(menu)==true){
                var completed=checking;checking=null;lastChange=new(sentMenu,menu,Now+60000);Say(Applied(completed));
            }
        }else if(Radio.Verified(checking,menu.Flags,menu.Fuel)){
            var o=checking;checking=null;Remember(sentMenu,menu,o);Say(Applied(o));
        }
    }
    if(Range>3)warning=false;
    if(Allowed(0)&&D("IsOnTrack")==1&&D("IsReplayPlaying")==0&&D("OnPitRoad")==0&&master&&Range<=2.5&&!warning&&Alerts.IsChecked==true&&pending==null&&checking==null&&(!busy||ambient)){
        warning=true;Say(NamePrefix+L("Мало пального. ","Low fuel. ","Мало топлива. ")+Fuel());
    }
 }
 double Range=>D("FuelLevel")/stint.Avg(5);
 double Track=>double.IsFinite(D("TrackTempCrew"))?D("TrackTempCrew"):D("TrackTemp");
 string F(double x,string format="0.0")=>double.IsFinite(x)?x.ToString(format):"—";
 string Pos(string k)=>D(k)>0?F(D(k),"0"):"—";
 void Render(){
    UpdatePanels();
    UpdateModules();Identity.Text=Driver.Text;
    Traffic.Text=U("Розрив у класі","Class gap","Разрыв в классе")+$" ≈   ↑ {F(race.Ahead?.Gap??double.NaN)} s    ↓ {F(race.Behind?.Gap??double.NaN)} s      •      {U("До фінішу","Laps to go","До финиша")}   {(ToGo()>0?ToGo().ToString():"—")}     •     {U("Кола пілота","Driver laps","Круги пилота")}   {race.DriverLaps}";
    State.Text="●  "+T(demo?"DEMO":connected?"LIVE":"Waiting");
    V0.Text=Pos("PlayerCarPosition")+" / "+Pos("PlayerCarClassPosition");
    V1.Text=F(D("FuelLevel"));V2.Text=F(Range)+" / "+F(stint.Avg(5),"0.00");V3.Text=F(D("AirTemp"))+" / "+F(Track);
    int f=(int)D("PitSvFlags");
    Pit.Text=f<0?U("Піт-меню недоступне","Pit service unavailable","Пит-меню недоступно"):$"PIT    •    {T("Fuel")}  {((f&16)>0?F(D("PitSvFuel"))+" L":"off")}     /     {U("Шини","Tires","Шины")}  {System.Numerics.BitOperations.PopCount((uint)f&15)} / 4";
    Strategy.Text=U("Середнє","Avg","Среднее")+$" 3 / 5 / 10    {F(stint.Avg(3))}   /   {F(stint.Avg(5))}   /   {F(stint.Avg(10))} L     •     "+(connected?Plan():"Waiting for live data");
 }
 string Plan(){
    int n=ToGo();if(n<1||n>999)return L("Вкажи кількість кіл до фінішу","Enter laps to go","Укажи число кругов до финиша");
    if(stint.Burns.Count==0||!double.IsFinite(D("FuelLevel"))||D("FuelLevel")<0||!(stint.Avg(5)>0))return L("Потрібне повне коло","Waiting for a full lap","Нужен полный круг");
    var a=stint.Need(n,D("FuelLevel"));
    var p=FuelPlan.Create(n,D("FuelLevel"),Tank,stint.Avg(5));
    if(p?.Stops>1)return L($"Загалом {p.Total} л. Зупинок {p.Stops}, перша до {p.First} л",$"Total {p.Total} L. {p.Stops} stops, first up to {p.First} L",$"Всего {p.Total} л. Остановок {p.Stops}, первая до {p.First} л");
    return L($"Додати {a} л із запасом на коло",$"Add {a} L including one spare lap",$"Добавить {a} л с запасом на круг");
 }
 string Fuel()=>F(D("FuelLevel"))+L(" літрів"," liters"," литров")+(double.IsFinite(Range)?L($". Запас у колах: {Range:0.0}.",$", about {Range:0.0} laps",$". Запас в кругах: {Range:0.0}."):"");
 string Describe(Order o)=>o.Mode switch{
    -1=>DescribePlan(o.Plan),
    7=>L("Без заміни гуми","No tire change","Без замены шин"),
    11=>L("Без заправки","No refueling","Без заправки"),
    0=>L("Скасувати всі роботи","Clear all services","Отменить все работы"),
    _=>L($"Додати {o.Liters} літрів",$"Add {o.Liters} liters",$"Добавить {o.Liters} литров")};
 string Applied(Order o){
    if(o.Plan!=null)return L("Прийнято. ","Copy. ","Принято. ")+DescribePlan(o.Plan);
    if(o.Mode==7)return L("Добре, гуму не міняємо.","Copy, no tires.","Хорошо, резину не меняем.");
    if(o.Mode==11)return L("Без дозаправки.","No refueling.","Без дозаправки.");
    if(o.Mode==0)return L("Усі роботи скасовано.","All services cleared.","Все работы отменены.");
    var n=o.Liters;
    int form=n%100 is >=11 and <=14?2:(n%10) switch{1=>0,2 or 3 or 4=>1,_=>2};
    string unit=L(new[]{"літр","літри","літрів"}[form],n==1?"liter":"liters",new[]{"литр","литра","литров"}[form]);
    return L($"Добре, заправлю {n} {unit}.",$"Copy, adding {n} {unit}.",$"Хорошо, заправлю {n} {unit}.");
 }
 void Submit(object sender,RoutedEventArgs e){Run(Command.Text);Command.Clear();}
 void Key(object sender,KeyEventArgs e){if(e.Key==System.Windows.Input.Key.Enter)Submit(sender,e);}
 void Example(object sender,RoutedEventArgs e){
    string tag=((Button)sender).Tag.ToString();
    if(tag=="Who am I"&&Command.Text.Trim().Length>0){
        var typed=Command.Text.Trim();
        if(IsNameQuery(typed)){Command.Clear();Run(tag);return;}
        var name=IntroducedName(typed)??typed;
        if(!ValidName(name)||Radio.Parse(name)!=null||PitChange.Requested(name)||Radio.Savings(name)){
            Say(L("Введи лише ім’я в профілі.","Enter just your name in the profile.","Введи только имя в профиле."),false);return;
        }
        if(!SaveDriver(name))return;
        Command.Clear();Say(name);return;
    }
    Run(tag);
 }
 static bool ValidName(string n)=>n.Length is >0 and <=40&&System.Text.RegularExpressions.Regex.IsMatch(n,@"^\p{L}[\p{L}\p{M}’'-]*(?: +\p{L}[\p{L}\p{M}’'-]*){0,2}$");
 bool NameRequest(string text,bool passive,bool microphone){
    if(RadioCheck(text)||(microphone&&RaceLexicon.ClippedCheck(text))){
        Say(NamePrefix+L("Чую тебе, прийом.","I hear you. Over.","Слышу тебя, приём."));return true;
    }
    if((microphone?VoiceName(text):IntroducedName(text)) is string introduced){
        if(passive){
            Say(L("Щоб змінити ім’я, затисни кнопку розмови й повтори.","Hold push to talk and repeat to change your name.","Чтобы изменить имя, зажми кнопку разговора и повтори."));return true;
        }
        if(SaveDriver(introduced))Say(L("Запам’ятав, ","Got it, ","Запомнил, ")+introduced+".");
        return true;
    }
    if(!IsNameQuery(text))return false;
    string n=Driver.Text.Trim();
    if(n.Length==0){
        Say(L("Введи ім’я в профілі або скажи, мене звати.","Enter your name or say my name is.","Введи имя или скажи, меня зовут."));
        if(!passive&&RadioPage.IsVisible){ProfileSection.IsExpanded=true;Driver.BringIntoView();Driver.Focus();}
    }else if(passive||SaveDriver(n))Say(n);
    return true;
 }
 void SubmitOrder(Order o,bool passive,bool microphone,string text){
    if(AllowPit.IsChecked!=true){Reply.Text=T("Pit requests disabled");Say(Reply.Text,false);return;}
    if(passive&&Listening.SelectedIndex!=1&&AmbientPit.IsChecked!=true){
        Say(L("Для піт-команди затисни кнопку.","Hold to talk for pit service.","Для пит-команды зажми кнопку."));return;
    }
    if(microphone&&o.Mode==2&&!Radio.HasLitres(text)){
        Say(L("Повтори кількість зі словом літрів.","Repeat the amount with the word liters.","Повтори количество со словом литров."));return;
    }
    if(Direct.IsChecked==true){ExecuteOrder(o);return;}
    pending=o;deadline=Now+12000;
    Say((demo?L("Демо. ","Demo. ","Демо. "):"")+Describe(o)+L(". Підтвердь",". Confirm",". Подтверди"));
 }
 void Run(string text,bool passive=false,bool microphone=false){
    if(checking!=null)return;
    if(!microphone&&busy)revision++;
    if(!passive&&ambient&&recording){revision++;voice.Stop();recording=false;}
    MatchInfo.Text="";questionId++;Heard.Text=text;Say("› "+text,false);
    if(string.IsNullOrWhiteSpace(text)||text.Length>400){Say(L("Повтори коротше.","Please repeat briefly.","Повтори короче."));return;}
    if(NameRequest(text,passive,microphone)){conversation.Reset();return;}
    if(!connected){Say(T("Waiting")+" • iRacing",false);return;}
    if(PitChange.Requested(text)){
        if(AllowPit.IsChecked==true&&(!passive||Listening.SelectedIndex==1||AmbientPit.IsChecked==true))UndoPit();
        return;
    }
    pending=null;
    var clean=Radio.Clean(text);
    var follow=conversation.Follow(clean,Now);
    if(follow.Length>0)MatchInfo.Text=U("Уточнення","Follow-up","Уточнение");
    int extra=RadioContext.Reserve(text,conversation.Fuel(Now));
    if(extra>0&&(!RaceIntent.Planned(text)||extra>1)){
        MatchInfo.Text=U("Резерв у колах","Reserve laps","Запас в кругах")+" · "+extra;
        conversation.Reset();CalculatedFuel(extra,passive);return;
    }
    conversation.Reset();
    if(!passive&&tune.Aliases.TryGetValue(clean,out var alias)){
        MatchInfo.Text=U("Власна фраза","Personal shortcut","Своя фраза");
        if(alias.StartsWith("!")){
            if(!text.Contains('?')&&AllowPit.IsChecked==true&&(alias.StartsWith("!change ")||alias=="!no tires")&&PitPlan.Parse(alias[1..]) is Order proposal){
                pending=proposal;deadline=Now+12000;Say(Describe(proposal)+L(". Підтвердь",". Confirm",". Подтверди"));return;
            }
        }else follow=alias;
    }
    bool question=RaceLexicon.IsQuestion(text.Trim());
    string topic=follow.Length>0?follow:CommandGuide.Topic(clean);
    if(topic.Length>0){
        question=true;
        if(follow.Length==0)MatchInfo.Text=U("Точний збіг","Exact match","Точное совпадение");
    }
    else if(question)topic=RaceLexicon.Ask(clean);
    if(microphone&&!question&&RaceLexicon.UnclearUnit(text)){
        Say(L("Не розчув одиницю. Повтори кількість і слово літрів. Змін немає.","Unit unclear. Repeat the amount and say liters. No changes.","Не расслышал единицу. Повтори количество и слово литров. Без изменений."));return;
    }
    if(!question&&PitPlan.Parse(text) is Order o){
        MatchInfo.Text=U("Перевірена команда","Complete instruction","Проверенная команда");
        SubmitOrder(o,passive,microphone,text);return;
    }
    if(topic.Length==0&&!RegexPitIntent(clean)&&!RaceIntent.Planned(text)&&PhraseBook.ExtendedOrder(text)==null){
        topic=RadioContext.Approximate(clean);
        if(topic.Length>0)MatchInfo.Text=U("Близький збіг · лише відповідь","Close match · read only","Близкое совпадение · только ответ");
    }
    if(topic.Length>0&&MatchInfo.Text.Length==0)MatchInfo.Text=U("За змістом · лише відповідь","By meaning · read only","По смыслу · только ответ");
    if(topic.Length>0)conversation.Set(topic,Now);
    if(topic=="radio check"){Say(NamePrefix+L("Чую тебе, прийом.","I hear you. Over.","Слышу тебя, приём."));return;}
    if(topic=="needed"){Say(Plan());return;}
    if(topic=="damage"&&StrategyRequest("які пошкодження?",passive))return;
    if(topic=="loss"&&StrategyRequest("скільки втратимо на піті?",passive))return;
    if(topic=="rejoin"){Say(Rejoin());return;}
    if(topic==""&&StrategyRequest(question?clean+"?":text,passive)){
        if(RaceIntent.Topic(clean)=="needed")conversation.Set("needed",Now);
        return;
    }
    if(!question&&PhraseBook.ExtendedOrder(text) is Order extended){
        if(passive){Say(L("Затисни кнопку розмови.","Hold push to talk.","Зажми кнопку разговора."));return;}
        SubmitOrder(extended,false,microphone,text);return;
    }
    var s=topic.Length>0?topic:clean;
    bool Has(params string[] words)=>words.Any(w=>s.Contains(w));
    if(Radio.Savings(s)){
        int remaining=ToGo();
        double burn=stint.Avg(5),fuel=D("FuelLevel");
        if(remaining is <1 or >999||!double.IsFinite(burn)||burn<=0||!double.IsFinite(fuel)||fuel<0){
            Say(L("Потрібні витрата пального й кількість кіл до фінішу.","Need consumption and laps remaining.","Нужны расход и число кругов до финиша."));return;
        }
        var plan=FuelPlan.Create(remaining,fuel,Tank,burn);
        if(Has("зупин","останов","one less stop","fewer stop")&&plan!=null){
            Say(plan.Stops==0?L("Запас достатній","Enough fuel","Запаса достаточно"):L("Щоб уникнути однієї зупинки, економ на колі ","To remove a stop save per lap ","Для сокращения остановок экономь на круге ")+F(plan.SavePerLap,"0.00")+" L");return;
        }
        double maxUse=Math.Floor(fuel/remaining*100)/100;
        if(burn<=fuel/remaining){Say(L("За цього темпу економити не потрібно.","No saving needed at this pace.","В таком темпе экономить не нужно."));return;}
        var saving=F(Math.Ceiling((burn-maxUse)*100-1e-8)/100,"0.00");
        var goal=F(maxUse,"0.00");
        Say(L($"До фінішу без дозаправки економ {saving} л на колі. Ціль до {goal} л без запасу.",
            $"To finish without refuelling save {saving} liters per lap. Target {goal} liters with no reserve.",
            $"До финиша без дозаправки экономь {saving} л на круге. Цель до {goal} л без запаса."));return;
    }
    if(topic.Length==0){s=Natural.Query(s);conversation.Set(s,Now);}
    if(s=="fuel consumption"){
        double average=stint.Avg(5);
        Say(double.IsFinite(average)&&average>0?F(average,"0.00")+L(" літра на коло."," liters per lap."," литра на круг."):UnknownRadio());return;
    }
    if(Has("вистачить палива до фінішу","вистачить пального до фінішу","хватит топлива до финиша","хватит ли топлива до финиша","enough fuel to finish","make it on fuel")){
        int laps=ToGo();double use=stint.Avg(5);
        if(laps<=0||!double.IsFinite(Range)||use<=0)Say(L("Потрібні дані про кола й витрату.","Need lap and consumption data.","Нужны данные о кругах и расходе."));
        else if(Range>=laps)Say(L("За поточною витратою вистачить.","Enough at current consumption.","При текущем расходе хватит."));
        else Say(L("Не вистачить. ","Not enough. ","Не хватит. ")+Plan());
        return;
    }
    if(Has("кіл до фінішу","кола до фінішу","кругов до финиша","круга до финиша","laps to go","laps left in the race")){
        int left=ToGo();
        Say(left>0?L($"До фінішу залишилось кіл: {left}.",$"Laps to go: {left}.",$"До финиша осталось кругов: {left}."):L("Немає даних","No data","Нет данных"));return;
    }
    if(Has("на скільки кіл","на сколько кругов","fuel range","laps of fuel")){Say(Fuel());return;}
    if(topic.Length>0&&RaceQuestion(s))return;
    if(RegexPitIntent(s)){
        Say(L("Не розібрав план. Нічого не змінено.","Unclear pit request. Nothing changed.","Не разобрал план. Без изменений."));return;
    }
    if(RaceQuestion(s))return;
    if(Has("rejoin","після піт","после пит","pit exit","after pit"))Say(Rejoin());
    else if(Has("driving style","стиль водіння","стиль езды"))Say(DriverMemory());
    else if(Has("next driver","наступний пілот","следующий пилот"))Say(NextName());
    else if(Has("сектор","sector"))Say(Sectors());
    else if(Has("позаду","наздоганяє","сзади","догоняет","behind"))Say(NamePrefix+RivalInfo(race.Behind,false));
    else if(Has("попереду","впереди","ahead"))Say(NamePrefix+RivalInfo(race.Ahead,true));
    else if(Has("місце","место","позіці","позиці","позиц","position","place","який я","какой я"))Say(NamePrefix+L("Позиція ","Position ","Позиция ")+Pos("PlayerCarPosition")+L(", у класі ",", in class ",", в классе ")+Pos("PlayerCarClassPosition"));
    else if(Has("погод","дощ","дожд","rain","weather","температур","temperature"))Say(L("Повітря ","Air ","Воздух ")+F(D("AirTemp"))+L(", траса ",", track ",", трасса ")+F(Track)+L(" градусів"," degrees Celsius"," градусов")+Rain());
    else if(Has("strategy","стратег","фініш","финиш","finish"))Say(Plan());
    else if(Has("скільки полива залишилось","скільки лишилось","сколько горючего","на сколько кругов","пальн","палив","палива","топлива","скільки бензину","бензин","топлив","скільки кіл","сколько круг","fuel left","how much fuel","how much gas","how many laps")||s=="fuel")Say(Fuel());
    else if(Has("додай","заправ","долий","літр","литр","гума","гуму","резину","add ","liter","litre","tyres","tires"))Say(L("Змін немає. Уточни одну команду.","No changes. Repeat one command.","Без изменений. Уточни одну команду."));
    else Miss(text,passive);
 }
 void Cancel(object sender,RoutedEventArgs e){if(pending!=null){pending=null;Say(L("Скасовано","Cancelled","Отменено"));}}
 void Confirm(object sender,RoutedEventArgs e){
    if(pending==null||Now>=deadline||busy||AllowPit.IsChecked!=true)return;
    var o=pending;pending=null;
    ExecuteOrder(o);
 }
 void ExecuteOrder(Order o){
    if(AllowPit.IsChecked!=true||checking!=null||!connected)return;
    int before=epoch;
    Refresh();
    if(before!=epoch||!connected)return;
    if(o.Plan!=null){ApplyAdvanced(o);return;}
    if(demo){
        var previous=PitMenu.Read(d);
        int f=(int)D("PitSvFlags");
        d["PitSvFlags"]=o.Mode switch{7=>f&~15,11=>f&~16,0=>0,_=>f|16};
        if(o.Mode==2)d["PitSvFuel"]=o.Liters;
        Remember(previous,PitMenu.Read(d),o);Render();Say(Applied(o));return;
    }
    if(PitMenu.Read(d) is not PitMenu snapshot||D("IsOnTrack")!=1||D("IsReplayPlaying")!=0||D("OnPitRoad")!=0){
        Say(L("Піт-меню недоступне.","Pit menu unavailable.","Пит-меню недоступно."));return;
    }
    if(snapshot.Apply(o).Matches(snapshot)){Say(L("Вже налаштовано.","Already set.","Уже настроено."));return;}
    if(o.Mode==2&&((Tank>0&&o.Liters>Tank)||(sim.Info.Tank>0&&o.Liters>sim.Info.Tank))){Say(L("Це більше за об’єм бака.","Above tank capacity.","Это больше объёма бака."));return;}
    if(!sim.Send(o.Mode,o.Liters)){
        Say(L("Не виконано. Потрібно бути на трасі поза піт-лейном.","Not applied. Drive outside pit lane.","Не выполнено. Нужно быть на трассе вне пит-лейна."));return;
    }
    lastChange=null;sentMenu=PitMenu.Read(d);restoreTarget=null;sentTick=D("_tick");checking=o;deadline=Now+3000;
    Reply.Text=L("Перевіряю піт-меню…","Checking pit menu…","Проверяю пит-меню…");
 }
 void Tick(){
    Diagnostics();
    if(Now>=next){
        next=Now+(demo?UiPeriod:connected?200:750);
        if(!demo||WindowState!=WindowState.Minimized)Refresh();
        else if(RadarOn.IsChecked==true||radarEngine.Tape.Recording||radarEngine.Tape.Playing)FastRadar();
    }
    else if(RadarOn.IsChecked==true||OverlayPage.IsVisible||radarEngine.Tape.Recording||radarEngine.Tape.Playing)FastRadar();
    if(Now>=deadline){
        if(pending!=null)Cancel(null,null);
        if(checking!=null){restoreTarget=null;checking=null;advancedTarget=null;
            Say(L("Гра не підтвердила всі зміни. Перевір піт-меню.","Not fully confirmed. Check the pit menu.","Игра не подтвердила все изменения. Проверь пит-меню."));}
    }
    ReadControls();
 }
 async void KeySound(bool open){
    if(!master||PttSound.IsChecked!=true)return;
    try{await Playback.Cue(open,Outputs.SelectedIndex-1);}
    catch(Exception ex){Status.Text="PTT • "+ex.GetBaseException().Message;}
 }
 CancellationTokenSource activeDecode;
 async void Listen(bool passive=false){
    if(!master)return;
    if(!passive){pttEnd=0;Playback.Interrupt();}
    ambient=passive;int rev=revision,listen=Listening.SelectedIndex;
    long initialQuestion=questionId;var awaiting=pending;busy=recording=true;start=Now;int generation=epoch;
    try{
        MicState.Text=T("● Listening");
        var lang=new[]{"uk","en","ru","auto"}[InputLang.SelectedIndex];
        var captureTask=voice.Start(Devices.SelectedIndex-1,passive);
        pttOpened=!passive&&PttSound.IsChecked==true;
        if(pttOpened)KeySound(true);
        var bytes=await captureTask.WaitAsync(TimeSpan.FromSeconds(13));
        recording=false;voiceIdle=Now;
        if(!passive&&pttEnd<start)pttEnd=Now;
        if(!master||rev!=revision||passive&&(Now<mutedUntil||pending!=null||checking!=null))return;
        MicState.Text=T("Recognizing…");
        voice.ShortCommands=ShortCommands.IsChecked==true;
        var watch=System.Diagnostics.Stopwatch.StartNew();
        using var cancel=new CancellationTokenSource();
        activeDecode=cancel;
        string s;
        try{s=await Task.Run(()=>voice.Decode(bytes,lang,cancel.Token));}
        catch(OperationCanceledException) when(cancel.IsCancellationRequested){return;}
        finally{activeDecode=null;}
        if(s.Length>0)lastTiming=$"Whisper {voice.Backend} · {watch.ElapsedMilliseconds} ms";
        if(generation!=epoch||rev!=revision||!master||awaiting!=pending||checking!=null||initialQuestion!=questionId)return;
        if(string.IsNullOrWhiteSpace(s)){if(!passive)Heard.Text=T("No speech detected");return;}
        if(passive&&listen==1){
            var match=System.Text.RegularExpressions.Regex.Match(s.Trim().ToLowerInvariant(),@"^(?:pit ?wall|піт ?волл?|пит ?волл?)[, .!]+(.+)$");
            if(!match.Success)return;
            s=match.Groups[1].Value;
        }
        if(!passive&&PttSound.IsChecked==true)pttReply=questionId+1;
        if(watch.ElapsedMilliseconds>12000&&(RadioContext.Reserve(s,true)>0||tune.Aliases.ContainsKey(Radio.Clean(s))||PitPlan.Parse(s)!=null||RaceIntent.Planned(s)||PhraseBook.ExtendedOrder(s)!=null||PitChange.Requested(s))){
            Heard.Text=s;Say(L("Команда застаріла. Повтори.","Command expired. Please repeat.","Команда устарела. Повтори."));return;
        }
        Run(s,passive,true);
    }catch(Exception ex){Listening.SelectedIndex=0;Say(ex.GetBaseException().Message,false);}
    finally{voice.Release();ambient=busy=recording=false;ModelState();}
 }
}
