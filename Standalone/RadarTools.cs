using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Text.Json;
using System.Diagnostics;

record TracePoint(int Ms,int Signal,double? First,double? Second){
    public Proximity Value()=>Signal==0?null:Proximity.Side(Signal) with{First=First??double.NaN,Second=Second??double.NaN};
}
sealed class RadarTape {
    readonly List<TracePoint> captured=[];
    TracePoint[] replay=[];
    long origin;
    int index;
    public bool Recording {get;private set;}
    public bool Playing=>replay.Length>0;
    public int Count=>captured.Count;
    public void Start(long now){Stop();captured.Clear();origin=now;Recording=true;}
    public void Stop(){Recording=false;replay=[];index=0;}
    public void Add(long now,Proximity p){
        if(!Recording)return;
        if(now-origin>600000||captured.Count>=50000){Recording=false;return;}
        int ms=(int)(now-origin);
        if(captured.Count>0&&ms-captured[^1].Ms<10)return;
        int signal=p?.Available!=true?0:(p.Left,p.Right) switch{(1,0)=>2,(0,1)=>3,(1,1)=>4,(2,0)=>5,(0,2)=>6,_=>1};
        double? Gap(double? d)=>d is >=-7 and <=7?d:null;
        captured.Add(new(ms,signal,Gap(p?.First),Gap(p?.Second)));
    }
    public byte[] Export()=>JsonSerializer.SerializeToUtf8Bytes(captured);
    public void Load(byte[] data,long now){
        if(data.Length>5000000)throw new InvalidDataException();
        var list=JsonSerializer.Deserialize<TracePoint[]>(data);
        if(list==null||list.Length is <2 or >50000)throw new InvalidDataException();
        int last=-1;
        foreach(var f in list){
            if(f==null||f.Ms<=last||f.Ms>600000||f.Signal is <0 or >6||
                f.First is <-7 or >7||f.Second is <-7 or >7||
                f.Signal is 0 or 1 or 4&&f.First!=null||f.Signal<5&&f.Second!=null)throw new InvalidDataException();
            last=f.Ms;
        }
        Stop();replay=list;origin=now;
    }
    public Proximity At(long now){
        if(!Playing)return null;
        long ms=now-origin;
        if(ms>replay[^1].Ms+200){Stop();return null;}
        while(index+1<replay.Length&&replay[index+1].Ms<=ms)index++;
        return ms-replay[index].Ms>250||ms<replay[index].Ms?null:replay[index].Value();
    }
}
sealed class RadarTools:StackPanel{
    record Prefs(int Rate=1,int Colour=0,int Scale=1,int Response=1,bool Fade=true,bool Voice=false);
    readonly RadarEngine engine;
    readonly Func<bool> demo;
    readonly string file;
    readonly bool standalone;
    readonly TextBlock diag=new(){Foreground=Brushes.Aquamarine,TextWrapping=TextWrapping.Wrap,Margin=new(0,7,0,5)};
    readonly TextBlock info=new(){Foreground=Brushes.Wheat,TextWrapping=TextWrapping.Wrap};
    readonly System.Windows.Threading.DispatcherTimer poll=new(){Interval=TimeSpan.FromSeconds(1)};
    Prefs prefs=new();
    int language;
    public bool Callouts=>prefs.Voice;
    public int Profile=>prefs.Rate;
    public event Action<int> ProfileChanged;
    public RadarTools(RadarEngine e,string directory,Func<bool> demoMode,bool separate){
        engine=e;demo=demoMode;standalone=separate;file=Path.Combine(directory,"radar-v2.json");
        try{if(File.Exists(file))prefs=JsonSerializer.Deserialize<Prefs>(File.ReadAllText(file))??new();}catch{}
        prefs=prefs with{Rate=Math.Clamp(prefs.Rate,0,2),Colour=Math.Clamp(prefs.Colour,0,3),Scale=Math.Clamp(prefs.Scale,0,2),Response=Math.Clamp(prefs.Response,0,2)};
        Apply();poll.Tick+=(_,_)=>Stats();
        IsVisibleChanged+=(_,_)=>{if(IsVisible){Stats();poll.Start();}else poll.Stop();};
        Unloaded+=(_,_)=>poll.Stop();
    }
    public void SetProfile(int n){if(n!=prefs.Rate){prefs=prefs with{Rate=n};Save();Localize(language);}}
    void Apply(){
        engine.Limit=new[]{30,60,144}[prefs.Rate];
        engine.Response=prefs.Response;
    }
    public void ApplyFace(RadarFace face)=>face.Theme(prefs.Colour,prefs.Scale,prefs.Fade);
    void Save(){
        Apply();
        try{Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file,JsonSerializer.Serialize(prefs));}
        catch(Exception ex){info.Text=ex.Message;}
    }
    string L(string a,string b,string c)=>language switch{1=>b,2=>c,_=>a};
    void Stats(){
        var tape=engine.Tape;
        diag.Text=$"SDK {engine.Hz} Hz   ·   HUD {engine.Fps} / {engine.Limit} FPS   ·   Δ SDK {engine.Missed}   ·   {engine.Age} ms"+
            (tape.Playing?"   ▶ REPLAY":tape.Recording?"   ● REC "+tape.Count:tape.Count>0?"   ■ "+tape.Count:"");
    }
    public void Localize(int lang){
        language=lang;Children.Clear();
        var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        void List(string title,string options,int selected,Action<int> change){
            var stack=new StackPanel{Margin=new(3,3,6,6)};
            stack.Children.Add(new TextBlock{Text=title,Foreground=Brushes.White,Margin=new(0,3,0,4)});
            var combo=new ComboBox{ItemsSource=options.Split('|'),SelectedIndex=selected};
            combo.SelectionChanged+=(_,_)=>{if(combo.SelectedIndex<0)return;change(combo.SelectedIndex);Save();};
            stack.Children.Add(combo);grid.Children.Add(stack);
        }
        List(L("Профіль","Profile","Профиль"),"Eco · 30|Balanced · 60|Performance · 144",prefs.Rate,n=>{prefs=prefs with{Rate=n};ProfileChanged?.Invoke(n);});
        List(L("Чутливість","Response","Чувствительность"),L("Пряма|Адаптивна|Плавна","Direct|Adaptive|Smooth","Прямая|Адаптивная|Плавная"),prefs.Response,n=>prefs=prefs with{Response=n});
        List(L("Масштаб авто","Car scale","Масштаб авто"),"85%|100%|110%",prefs.Scale,n=>prefs=prefs with{Scale=n});
        List(L("Смужки","Bars","Полоски"),L("Помаранчеві|Жовті|Білі|Рожеві","Orange|Yellow|White|Pink","Оранжевые|Жёлтые|Белые|Розовые"),prefs.Colour,n=>prefs=prefs with{Colour=n});
        Children.Add(grid);
        void Option(string name,bool value,Action<bool> set){
            var c=new CheckBox{Content=name,IsChecked=value,Foreground=Brushes.White,Margin=new(3,4,0,4)};
            c.Click+=(_,_)=>{set(c.IsChecked==true);Save();};Children.Add(c);
        }
        Option(L("Плавна поява","Fade in","Плавное появление"),prefs.Fade,v=>prefs=prefs with{Fade=v});
        Option(L("Голосове попередження збоку","Spoken side warnings","Голосовые предупреждения сбоку"),prefs.Voice,v=>prefs=prefs with{Voice=v});
        Children.Add(diag);
        Children.Add(new TextBlock{Text=L("Запис до 10 хв. Зберігаються час, бік і відступи. Відтворення лише в демо. Δ SDK — пропущені відліки від підключення.","Up to 10 min of timing, side and offsets. Replay in Demo only. Δ SDK counts skipped ticks since connection.","До 10 мин. Запись времени, стороны и смещений. Просмотр только в демо. Δ SDK — пропущенные отсчёты с подключения."),Foreground=Brushes.LightSteelBlue,TextWrapping=TextWrapping.Wrap,FontSize=12});
        var row=new WrapPanel();Children.Add(row);Children.Add(info);
        if(standalone)Children.Add(new TextBlock{Text=L("Для голосу потрібна відповідна мова Windows SAPI.","Side calls require a matching Windows SAPI voice.","Для голоса нужен соответствующий язык Windows SAPI."),TextWrapping=TextWrapping.Wrap,Foreground=Brushes.LightSteelBlue,FontSize=12});
        var tape=engine.Tape;
        void Tool(string title,Action action){
            var b=new Button{Content=title,Margin=new(2,6,2,5),Padding=new(8,5,8,5)};
            b.Click+=(_,_)=>{try{info.Text="";action();Stats();}catch(Exception ex){info.Text=ex.Message;}};
            row.Children.Add(b);
        }
        Tool(L("Запис","Record","Запись"),()=>{if(!tape.Recording)tape.Start(engine.Now);});
        Tool(L("Стоп","Stop","Стоп"),tape.Stop);
        Tool(L("Зберегти","Save","Сохранить"),()=>{
            if(tape.Count<2){info.Text=L("Запис порожній","Empty recording","Запись пуста");return;}
            tape.Stop();var dialog=new Microsoft.Win32.SaveFileDialog{Filter="PitWall Radar|*.pwr",FileName="Radar-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".pwr"};
            if(dialog.ShowDialog()==true)File.WriteAllBytes(dialog.FileName,tape.Export());
        });
        Tool(L("Відтворити","Replay","Повтор"),()=>{
            if(!demo()){info.Text=L("Спочатку увімкни демо","Enable Demo first","Сначала включи демо");return;}
            var dialog=new Microsoft.Win32.OpenFileDialog{Filter="PitWall Radar|*.pwr"};
            if(dialog.ShowDialog()==true&&demo()){
                if(new FileInfo(dialog.FileName).Length>5000000)throw new InvalidDataException();
                tape.Load(File.ReadAllBytes(dialog.FileName),engine.Now);
            }
        });
    }
    bool talking;
    public async void Announce(int side){
        if(!standalone||talking||!Callouts||side==0||demo())return;
        talking=true;
        int lang=language;
        string words=side==3?L("З обох боків","Both sides","С двух сторон"):side==1?L("Ліворуч","Left","Слева"):L("Праворуч","Right","Справа");
        try{await Task.Run(()=>{
            dynamic v=Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice"));
            dynamic voices=v.GetVoices("Language="+new[]{"422","409","419"}[lang],"");
            if(voices.Count==0)throw new InvalidOperationException("Windows SAPI voice unavailable");
            v.Voice=voices.Item(0);v.Rate=3;v.Speak(words,16);
        });}catch(Exception ex){info.Text=ex.Message;}finally{talking=false;}
    }
}
