using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Diagnostics;

public partial class PitWindow {
    record PreferencesV2(int Coach=1,int Mask=255,int Threads=0,bool Journal=false,Dictionary<string,string> Aliases=null,bool Adaptive=true);
    PreferencesV2 tune=new(Aliases:new());
    string TuneFile=>Path.Combine(Voice.Folder,"engineer-v2.json");
    string MissFile=>Path.Combine(Voice.Folder,"unmatched.json");
    readonly RadioContext conversation=new();
    RaceCoach coach=new();
    readonly List<string> missedPhrases=[];
    TextBlock monitor;
    ComboBox performanceSelector;
    long uiDue,statsDue,cpuTime,statsTime,pttEnd,lastSpeech,voiceIdle;
    double cpuUsage;
    int performance=1;
    readonly Process self=Process.GetCurrentProcess();
    long UiPeriod=>performance switch{0=>1000,1=>333,_=>200};
    void StartEngineer(){
        try{
            if(File.Exists(TuneFile))tune=JsonSerializer.Deserialize<PreferencesV2>(File.ReadAllText(TuneFile))??tune;
            tune=tune with{Coach=Math.Clamp(tune.Coach,0,3),Threads=Math.Clamp(tune.Threads,0,Math.Min(12,Environment.ProcessorCount)),Aliases=tune.Aliases??new()};
            if(tune.Journal&&File.Exists(MissFile))missedPhrases.AddRange((JsonSerializer.Deserialize<string[]>(File.ReadAllText(MissFile))??[]).TakeLast(80));
        }catch{tune=new(Aliases:new());}
        SetPerformance(radarTools.Profile);
        Driver.SelectionChanged+=(_,_)=>conversation.Reset();
        Playback.Started+=OnSound;
        Closed+=(_,_)=>{Playback.Started-=OnSound;self.Dispose();};
    }
    void OnSound(){
        if(pttEnd>0&&Now-pttEnd<20000)lastSpeech=Now-pttEnd;
        pttEnd=0;
    }
    void SaveTune(){
        try{Directory.CreateDirectory(Voice.Folder);LocalSettings.Write(TuneFile,JsonSerializer.Serialize(tune));}
        catch(Exception e){Status.Text=e.Message;}
    }
    void Miss(string text,bool passive){
        MatchInfo.Text=U("Немає збігу","No match","Нет совпадения");
        if(tune.Journal&&!passive&&text.Length is >0 and <=240){
            missedPhrases.Remove(text);missedPhrases.Add(text);if(missedPhrases.Count>80)missedPhrases.RemoveAt(0);
            try{Directory.CreateDirectory(Voice.Folder);LocalSettings.Write(MissFile,JsonSerializer.Serialize(missedPhrases));}catch(Exception ex){Status.Text=ex.Message;}
        }
        Say(L("Не зрозумів. Змін немає.","Unrecognized. No changes.","Не понял. Без изменений."));
    }
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
    long cpuPrevIdle,cpuPrevTotal;
    int machineLoad=-1;
    bool pressure;
    static int WorkerLimit(int configured,bool adapt,bool loaded,int cores)=>
        adapt?Math.Min(configured,loaded||cores<=4?1:cores<=8?2:3):configured;
    void UpdateBudget(){
        int cap=tune.Threads>0?tune.Threads:Math.Clamp(Environment.ProcessorCount/2,1,performance switch{0=>2,1=>4,_=>6});
        voice.Threads=WorkerLimit(cap,tune.Adaptive,pressure,Environment.ProcessorCount);
    }
    void SampleLoad(){
        if(!GetSystemTimes(out long idle,out long kernel,out long user))return;
        long total=kernel+user;
        if(cpuPrevTotal>0&&total>cpuPrevTotal){
            machineLoad=(int)Math.Clamp(100-100*(idle-cpuPrevIdle)/(total-cpuPrevTotal),0,100);
            if(machineLoad>=80)pressure=true;
            else if(machineLoad<65)pressure=false;
            UpdateBudget();
        }
        cpuPrevIdle=idle;cpuPrevTotal=total;
    }
    void SetPerformance(int mode){
        performance=Math.Clamp(mode,0,2);
        if(performanceSelector!=null&&performanceSelector.SelectedIndex!=performance)performanceSelector.SelectedIndex=performance;
        UpdateBudget();
        Playback.CacheLimit=performance switch{0=>2,1=>8,_=>16};
        if(performance>0&&IsLoaded)WarmVoice();
    }
    void Diagnostics(){
        if(Now<statsDue)return;
        statsDue=Now+1000;
        if(master||EngineerPage.IsVisible)SampleLoad();
        if(!busy&&!recording&&Now-voiceIdle>60000&&(!master||performance==0)){
            voiceIdle=Now;voice.UnloadIdle();SpeechPack.UnloadIdle();Lada.UnloadIdle();Playback.ClearCache();
        }
        if(!EngineerPage.IsVisible||monitor==null)return;
        self.Refresh();
        long total=(long)self.TotalProcessorTime.TotalMilliseconds;
        if(statsTime>0&&Now>statsTime)cpuUsage=100d*(total-cpuTime)/(Now-statsTime)/Environment.ProcessorCount;
        cpuTime=total;statsTime=Now;
        monitor.Text=$"PitWall   ·   CPU {cpuUsage:F1}%   ·   RAM {self.WorkingSet64/1048576} MB   ·   {voice.Threads} threads  ·  PC {machineLoad}%\n{lastTiming}   ·   PTT → { (lastSpeech>0?lastSpeech+" ms":"—")}   ·   WAV {Playback.Hits} ✓";
    }
    void BuildEngineer(){
        if(radarTools==null)return;
        EngineerPage.Children.Clear();
        int ui=Math.Max(0,UiLanguage.SelectedIndex);
        StackPanel Section(string title){
            var col=new StackPanel();
            col.Children.Add(new TextBlock{Text=title,Foreground=Brushes.Aquamarine,FontSize=17,FontWeight=FontWeights.SemiBold,Margin=new(0,0,0,8)});
            EngineerPage.Children.Add(new Border{Style=(Style)FindResource("card"),Child=col});
            return col;
        }
        void Hint(StackPanel col,string text)=>col.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Foreground=Brushes.LightSteelBlue,Margin=new(0,5,0,6)});
        ComboBox Select(StackPanel col,string[] choices,int index,Action<int> pick){
            var box=new ComboBox{ItemsSource=choices,SelectedIndex=index,Margin=new(0,4,0,6)};
            box.SelectionChanged+=(_,_)=>{if(box.SelectedIndex>=0)pick(box.SelectedIndex);};col.Children.Add(box);return box;
        }
        void ButtonFor(Panel parent,string text,Action fn){
            var b=new Button{Content=text};b.Click+=(_,_)=>fn();parent.Children.Add(b);
        }
        var perf=Section(U("Продуктивність","Performance","Производительность"));
        var power=new CheckBox{Content=U("Голосовий асистент","Voice assistant","Голосовой ассистент")};
        power.SetBinding(CheckBox.IsCheckedProperty,new System.Windows.Data.Binding("IsChecked"){Source=EnabledVoice,Mode=System.Windows.Data.BindingMode.TwoWay});
        perf.Children.Add(power);
        var adaptive=new CheckBox{Content=U("Адаптивне навантаження CPU","Adaptive CPU usage","Адаптивная нагрузка CPU"),IsChecked=tune.Adaptive,Margin=new(0,8,0,5)};
        adaptive.Click+=(_,_)=>{tune=tune with{Adaptive=adaptive.IsChecked==true};UpdateBudget();SaveTune();};
        perf.Children.Add(adaptive);
        Hint(perf,U("За високого навантаження наступна команда використовує один потік. Голос можна вимкнути кнопкою керма у вкладці керування.",
            "High CPU use limits the next recognition to one thread. Bind Assistant to a wheel button in Controls.",
            "При высокой нагрузке следующая команда использует один поток. Назначь ассистент на кнопку руля в управлении."));
        performanceSelector=Select(perf,["Eco   ·   30 FPS / 1 Hz","Balanced   ·   60 FPS / 3 Hz","Performance   ·   144 FPS / 5 Hz"],performance,n=>{radarTools.SetProfile(n);SetPerformance(n);});
        Hint(perf,U("Ліміт радара / частота панелі. Eco завантажує Whisper за запитом. Потоки розпізнавання","Radar cap / panel refresh rate. Eco loads Whisper on demand. Recognition threads","Лимит радара / частота панели. Eco загружает Whisper по запросу. Потоки распознавания"));
        Select(perf,Enumerable.Range(0,Math.Min(12,Environment.ProcessorCount)+1).Select(i=>i==0?"Auto":i.ToString()).ToArray(),tune.Threads,n=>{tune=tune with{Threads=n};SetPerformance(performance);SaveTune();});
        monitor=new TextBlock{TextWrapping=TextWrapping.Wrap,Foreground=Brushes.White,Margin=new(0,7,0,4)};perf.Children.Add(monitor);
        var alerts=Section(U("Повідомлення інженера","Engineer updates","Сообщения инженера"));
        var checks=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        var boxes=new List<CheckBox>();
        void Update(){
            for(int i=0;i<boxes.Count;i++){boxes[i].IsEnabled=tune.Coach==3;boxes[i].IsChecked=RaceCoach.Enabled(tune.Coach,tune.Mask,i);}
        }
        Select(alerts,[U("Тихий","Quiet","Тихий"),"Balanced","Race Engineer",U("Власний","Custom","Свой")],tune.Coach,n=>{tune=tune with{Coach=n};Update();SaveTune();});
        string[] titles=[U("Мало пального","Low fuel","Мало топлива"),U("Час до зближення","Catch prediction","Время до сближения"),U("Темп позаду","Rival pace","Темп сзади"),U("Особистий рекорд","Personal best","Личный рекорд"),U("Ріст витрати","Consumption rise","Рост расхода"),U("Температура траси","Track temperature","Температура трассы"),U("Кінець стінту","Stint ending","Конец стинта"),U("Економія для фінішу","Saving to finish","Экономия до финиша")];
        for(int i=0;i<titles.Length;i++){
            int k=i;var c=new CheckBox{Content=titles[i],Foreground=Brushes.White,Margin=new(3,6,0,6)};
            c.Click+=(_,_)=>{tune=tune with{Mask=tune.Mask^(1<<k)};SaveTune();};boxes.Add(c);checks.Children.Add(c);
        }
        alerts.Children.Add(checks);Update();
        Hint(alerts,U("Для звуку ввімкни асистента та голос. Також діють перемикачі пального й оголошень у профілі. Попередження збоку налаштовуються в Оверлеях.","Enable the assistant and speech. Profile switches for fuel and announcements still apply. Configure side calls in Overlays.","Включи ассистента и голос. Действуют переключатели топлива и объявлений профиля. Боковые предупреждения в Оверлеях."));
        var contextHelp=Section(U("Уточнення протягом 30 секунд","Follow up within 30 seconds","Уточнения в течение 30 секунд"));
        Hint(contextHelp,U("Скільки пального? → А до фінішу вистачить? → Тоді заправ із запасом на два кола.","Fuel → Can we make it? → Then refuel with two extra laps.","Сколько топлива? → А до финиша хватит? → Тогда заправь с запасом на два круга."));
        Hint(contextHelp,U("Резерв 1–5 кіл. Нечіткий збіг використовується лише для запитань.","Reserve 1–5 laps. Fuzzy matches can only answer questions.","Запас 1–5 кругов. Неточное совпадение только для вопросов."));
        var phrases=Section(U("Власні фрази","Personal phrases","Свои фразы"));
        Hint(phrases,U("Окрема коротка фраза для запиту. Піт-команди зі словника завжди потребують підтвердження. Для мікрофона використовуй PTT.","Choose a unique shortcut. Personal pit shortcuts always require confirmation. Use push to talk for voice.","Выбери уникальную фразу. Свои пит-команды всегда требуют подтверждения. Для голоса используй PTT."));
        var field=new TextBox{MaxLength=64};phrases.Children.Add(field);
        var choices=CommandGuide.Entries.Where(e=>e.Key[0]!='@'&&(!e.Action||e.Key.StartsWith("!change ")||e.Key=="!no tires")).ToArray();
        var choice=Select(phrases,choices.Select(e=>e.Examples[ui][0]).ToArray(),0,_=>{});
        var help=new TextBlock{Foreground=Brushes.Wheat,TextWrapping=TextWrapping.Wrap};phrases.Children.Add(help);
        ButtonFor(phrases,U("Додати фразу","Add shortcut","Добавить фразу"),()=>{
            var key=Radio.Clean(field.Text);
            if(!RadioContext.CanAlias(field.Text)||RadioCheck(key)||IsNameQuery(key)||IntroducedName(key)!=null||tune.Aliases.ContainsKey(key)||tune.Aliases.Count>=150){
                help.Text=U("Обери іншу фразу без цифр та заперечень, від 4 літер.","Choose another phrase of at least four letters without numbers or negatives.","Выбери другую фразу от 4 букв без цифр и отрицаний.");return;
            }
            tune.Aliases[key]=choices[choice.SelectedIndex].Key;SaveTune();BuildEngineer();
        });
        foreach(var pair in tune.Aliases){
            var target=choices.FirstOrDefault(e=>e.Key==pair.Value);
            if(target==null)continue;
            var row=new DockPanel();phrases.Children.Add(row);
            ButtonFor(row,"×",()=>{tune.Aliases.Remove(pair.Key);SaveTune();BuildEngineer();});
            row.Children.Add(new TextBlock{Text=pair.Key+"   →   "+target.Examples[ui][0],TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center});
        }
        var journal=Section(U("Нерозпізнані фрази","Unmatched phrases","Нераспознанные фразы"));
        var logSwitch=new CheckBox{Content=U("Зберігати 80 останніх фраз локально без аудіо","Keep 80 typed or PTT transcripts locally, no audio","Сохранять 80 последних фраз локально без аудио"),Foreground=Brushes.White,IsChecked=tune.Journal};
        logSwitch.Click+=(_,_)=>{tune=tune with{Journal=logSwitch.IsChecked==true};SaveTune();};journal.Children.Add(logSwitch);
        var list=Select(journal,missedPhrases.AsEnumerable().Reverse().ToArray(),-1,_=>{});
        list.SelectionChanged+=(_,_)=>{field.Text=list.SelectedItem as string??"";field.BringIntoView();field.Focus();};
        ButtonFor(journal,U("Очистити журнал","Clear history","Очистить журнал"),()=>{try{File.Delete(MissFile);missedPhrases.Clear();BuildEngineer();}catch(Exception e){Status.Text=e.Message;}});
    }
}
