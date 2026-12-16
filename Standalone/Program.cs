using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

sealed class RadarPanel : Window {
    record Config(double X=50,double Y=72,double Size=270,double Opacity=92,int Lang=0,bool Key=true);
    readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PitWallRadar");
    string FileName=>Path.Combine(folder,"layout.json");
    Config config=new();
    readonly RadarEngine engine=new();
    readonly RadarTools options;
    readonly Stopwatch clock=Stopwatch.StartNew();
    long lastUpdate=-100;
    (double width,double opacity,double x,double y,Rect desktop)? placement;

    readonly DispatcherTimer timer=new(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(32)};
    RadarWindow hud;
    readonly RadarFace sample=new(){Extended=true,Height=168};
    readonly TextBlock status=new(),sizeLabel=new(),alphaLabel=new(),help=new(),note=new();
    readonly Button edit=new(),center=new();
    readonly CheckBox demo=new(),visible=new(){IsChecked=true},key=new();
    readonly ComboBox languages=new(){ItemsSource=new[]{"Українська","English","Русский"},Width=140,FontSize=14};
    readonly Slider size=new(){Minimum=160,Maximum=490},alpha=new(){Minimum=25,Maximum=100};
    bool editing,wasDown,testing;
    string L(string uk,string en,string ru)=>config.Lang switch{1=>en,2=>ru,_=>uk};
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    static Brush ColorOf(string s)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));
    static Border Card(UIElement child)=>new(){Child=child,Background=ColorOf("#122133"),CornerRadius=new(16),Padding=new(16),Margin=new(0,6,0,6)};
    static void Style(Button button,bool primary){
        button.Background=ColorOf(primary?"#54F2CE":"#223A51");
        button.Foreground=ColorOf(primary?"#081622":"#F4FAFF");
        button.BorderThickness=new(0);button.FontWeight=FontWeights.SemiBold;
        button.Padding=new(16,10,16,10);button.Margin=new(0,5,8,0);
    }
    public RadarPanel(bool check=false){
        testing=check;
        if(!testing)try{if(File.Exists(FileName))config=JsonSerializer.Deserialize<Config>(File.ReadAllText(FileName))??new();}catch{}
        config=config with{X=Math.Clamp(config.X,0,100),Y=Math.Clamp(config.Y,0,100),Lang=Math.Clamp(config.Lang,0,2)};
        Title="PitWall Radar 2.1";Width=492;Height=Math.Min(790,SystemParameters.WorkArea.Height);
        MinWidth=420;MinHeight=350;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Background=ColorOf("#091321");Foreground=Brushes.White;FontFamily=new("Segoe UI");FontSize=15;
        var layout=new StackPanel{Margin=new(22,18,22,16)};
        Content=new ScrollViewer{Content=layout,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var header=new DockPanel();
        DockPanel.SetDock(languages,Dock.Right);languages.VerticalAlignment=VerticalAlignment.Center;
        languages.SelectedIndex=config.Lang;header.Children.Add(languages);
        header.Children.Add(new TextBlock{Text="PitWall Radar 2.1",FontSize=27,FontWeight=FontWeights.Bold});
        layout.Children.Add(header);
        status.Margin=new(0,6,0,10);status.Foreground=ColorOf("#61EBD2");layout.Children.Add(status);
        var preview=new StackPanel();preview.Children.Add(sample);
        help.TextWrapping=note.TextWrapping=TextWrapping.Wrap;help.Foreground=note.Foreground=ColorOf("#BCCFE2");
        preview.Children.Add(help);layout.Children.Add(Card(preview));
        var settings=new StackPanel();
        key.IsChecked=config.Key;
        foreach(var c in new[]{visible,demo,key}){
            c.Foreground=Brushes.White;c.Margin=new(0,3,0,6);settings.Children.Add(c);
        }
        size.Value=config.Size;alpha.Value=config.Opacity;
        foreach(var (label,slider) in new[]{(sizeLabel,size),(alphaLabel,alpha)}){
            label.Margin=new(0,9,0,3);settings.Children.Add(label);settings.Children.Add(slider);
            slider.ValueChanged+=(_,_)=>{Labels();Tick();};
        }
        var tools=new WrapPanel{Margin=new(0,9,0,4)};
        Style(edit,true);Style(center,false);tools.Children.Add(edit);tools.Children.Add(center);settings.Children.Add(tools);
        layout.Children.Add(Card(settings));
        options=new RadarTools(engine,folder,()=>demo.IsChecked==true,true);
        options.Localize(config.Lang);engine.SideChanged+=options.Announce;
        layout.Children.Add(Card(options));
        note.FontSize=13;note.Margin=new(2,8,2,0);layout.Children.Add(note);
        edit.Click+=(_,_)=>Toggle();
        center.Click+=(_,_)=>{config=config with{X=50,Y=50};Save();Tick();};
        languages.SelectionChanged+=(_,_)=>{config=config with{Lang=languages.SelectedIndex};options.Localize(config.Lang);Labels();Tick();};
        visible.Unchecked+=(_,_)=>{editing=false;Labels();Tick();};
        visible.Checked+=(_,_)=>Tick();
        demo.Checked+=(_,_)=>Tick();;
        demo.Unchecked+=(_,_)=>Tick();;
        Labels();
        // Rendering follows the compositor. A timer wakes hidden windows when no frames are being produced.
        timer.Tick+=(_,_)=>{if(clock.ElapsedMilliseconds-lastUpdate>=30)Tick();};
        Loaded+=(_,_)=>{if(!testing)StartLoop();};
        Closed+=(_,_)=>{engine.Dispose();timer.Stop();hud?.Close();Save();};
    }
    void StartLoop(){
        engine.Frame+=Tick;Tick();timer.Start();
    }
    void Labels(){
        visible.Content=L("Показувати радар","Show radar","Показывать радар");
        demo.Content=L("Демо обгону без гри","Overtaking demo without the sim","Демо обгона без игры");
        key.Content=L("F12 для переміщення","F12 to edit position","F12 для перемещения");
        sizeLabel.Text=L("Розмір","Size","Размер")+$"   {size.Value:0}";
        alphaLabel.Text=L("Непрозорість","Opacity","Непрозрачность")+$"   {alpha.Value:0}%";
        edit.Content=editing?L("Зафіксувати","Lock position","Закрепить"):L("Перемістити","Move radar","Переместить");
        center.Content=L("По центру","Center","По центру");
        help.Text=L("Смужка вгорі — сусід попереду, внизу — позаду. Пунктир показує лише бік. Відстань приблизна.","Up means ahead, down means behind. Dashed bars indicate side only. Distance is approximate.","Полоска вверху — соперник впереди, внизу — позади. Пунктир показывает только сторону. Расстояние приблизительное.");
        note.Text=L("Лише читання SDK. Для гри вибери віконний режим без рамки. Перетягни радар і двічі клацни, щоб зафіксувати.","Read-only SDK. Use a borderless window. Drag the radar and double-click to lock it.","Только чтение SDK. Включи оконный режим без рамки. Перетащи радар и дважды щёлкни, чтобы закрепить.");
    }
    void Save(){
        if(testing)return;
        config=config with{Size=size.Value,Opacity=alpha.Value,Key=key.IsChecked==true};
        try{
            Directory.CreateDirectory(folder);
            string temp=FileName+".tmp";
            File.WriteAllText(temp,JsonSerializer.Serialize(config));
            File.Move(temp,FileName,true);
        }catch(Exception e){note.Text=e.Message;}
    }
    void Toggle(){editing=!editing;Labels();if(!editing)Save();Tick();}
    void Drop(){
        config=config with{
            X=Math.Clamp(100*(hud.Left-SystemParameters.VirtualScreenLeft)/Math.Max(1,SystemParameters.VirtualScreenWidth-hud.Width),0,100),
            Y=Math.Clamp(100*(hud.Top-SystemParameters.VirtualScreenTop)/Math.Max(1,SystemParameters.VirtualScreenHeight-hud.Height),0,100)};
        Save();Tick();
    }
    bool updating;
    void Tick(){
        if(updating)return;
        updating=true;
        try{UpdateRadar();}finally{updating=false;}
    }
    void UpdateRadar(){
        lastUpdate=clock.ElapsedMilliseconds;
        bool moving=hud?.Moving==true;
        bool down=!testing&&key.IsChecked==true&&GetAsyncKeyState(123)<0;
        if(!moving&&down&&!wasDown)Toggle();
        wasDown=down;
        bool simulation=demo.IsChecked==true;
        bool enabled=visible.IsChecked==true;
        options.ApplyFace(sample);
        var reading=engine.Read(enabled||simulation,simulation,!testing);
        var live=engine.Live;
        int interval=simulation||editing||live?.Active==true?32:key.IsChecked==true?60:200;
        if(timer.Interval.TotalMilliseconds!=interval)timer.Interval=TimeSpan.FromMilliseconds(interval);
        // A placement guide is only needed without an active pass. Never mask the demo.
        if(editing&&!simulation&&reading?.Occupied!=true)reading=Proximity.Side(4) with{First=0};
        string label=editing?L("ПЕРЕТЯГНИ","DRAG","ПЕРЕТАЩИ"):simulation?(engine.Tape.Playing?"REPLAY":"DEMO"):"";
        string message=editing?label:!enabled?L("Вимкнено","Off","Выключено"):simulation?"DEMO":live?.Active==true?"iRacing  ·  LIVE":live?.Connected==true?L("Очікую виїзду на трасу","Waiting for track","Ожидание выезда"):L("Очікую на iRacing","Waiting for iRacing","Ожидание iRacing");
        if(status.Text!=message)status.Text=message;
        if(WindowState!=WindowState.Minimized)sample.Set(reading,label);
        if(moving){hud.Face.Set(reading,label);return;}
        if(hud!=null&&hud.Editable!=editing){hud.Close();hud=null;}
        if(!editing&&(!enabled||reading?.Occupied!=true)){if(hud?.IsVisible==true)hud.Hide();return;}
        if(hud==null){hud=new RadarWindow(editing,Drop,Toggle);hud.Face.Extended=true;placement=null;}
        var desktop=new Rect(SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenTop,SystemParameters.VirtualScreenWidth,SystemParameters.VirtualScreenHeight);
        double opacity=editing?1:alpha.Value/100;
        if(placement!=(size.Value,opacity,config.X,config.Y,desktop)){
            placement=(size.Value,opacity,config.X,config.Y,desktop);
            hud.Width=size.Value;hud.Height=size.Value*190/300;hud.Opacity=opacity;
            hud.Left=desktop.Left+(desktop.Width-hud.Width)*config.X/100;
            hud.Top=desktop.Top+(desktop.Height-hud.Height)*config.Y/100;
        }
        options.ApplyFace(hud.Face);hud.Face.Set(reading,label);
        if(!hud.IsVisible)hud.Show();
    }
    void Check(){
        BarMotion.Check();
        var testTape=new RadarTape();
        testTape.Start(100);
        testTape.Add(100,Proximity.Side(3) with{First=-1.5});
        testTape.Add(140,Proximity.Side(4));testTape.Add(185,Proximity.Side(1));
        testTape.Load(testTape.Export(),500);
        if(testTape.At(510)?.First!=-1.5||testTape.At(540)?.Left!=1||testTape.At(600)?.Occupied!=false||testTape.At(990)!=null||testTape.Playing)throw new Exception("Replay mismatch");
        try{testTape.Load("[{},{}]"u8.ToArray(),10);throw new Exception("Invalid recording accepted");}catch(InvalidDataException){}
        foreach(var mode in new[]{0,2,1}){engine.Limit=new[]{30,60,144}[mode];engine.Response=mode;}
        options.Localize(1);options.Localize(2);options.Localize(0);
        Toggle();
        if(hud?.IsVisible!=true||!hud.Editable)throw new Exception("Edit mode");
        hud.Left=SystemParameters.VirtualScreenLeft+40;Drop();Toggle();
        if(hud!=null)throw new Exception("Hidden on clear");
        var face=new RadarFace{Extended=true};
        foreach(double gap in new[]{-6d,-4,0,4,6}){
            face.Set(Proximity.Side(3) with{First=gap},"");
            face.Measure(new Size(300,190));face.Arrange(new Rect(0,0,300,190));face.UpdateLayout();
            var bmp=new RenderTargetBitmap(300,190,96,96,PixelFormats.Pbgra32);bmp.Render(face);
            int[] Pixels(int x){
                var column=new byte[760];bmp.CopyPixels(new Int32Rect(x,0,1,190),column,4,0);
                return Enumerable.Range(0,190).Where(y=>column[4*y+3]>0).ToArray();
            }
            var own=Pixels(150);var other=Pixels(193);
            if(own.Length!=other.Length||own.Length!=46||Math.Abs(other.Average()-own.Average()+gap*10)>1||
                (Math.Abs(gap)>5&&own.Intersect(other).Any()))throw new Exception("Radar geometry "+gap);
        }
        if(face.DrawCount!=1)throw new Exception("Rebuilt static content during motion");
        Console.WriteLine("PASS placement, visibility, equal scales, motion and separation");
    }
    void CheckMotion(){
        // Exercise the actual WPF pump and both windows across the centre of an overtake.
        demo.IsChecked=true;
        StartLoop();
        var loop=new DispatcherFrame();
        var probe=new DispatcherTimer(DispatcherPriority.Normal){Interval=TimeSpan.FromMilliseconds(40)};
        var positions=new HashSet<int>();
        var pixels=new HashSet<int>();
        bool before=false,after=false,unlocked=false;
        int editFrames=0;
        probe.Tick+=(_,_)=>{
            long t=engine.DemoTime;
            if(t>=3650){loop.Continue=false;return;}
            var p=hud?.Face.Reading;
            if(p?.Right!=1||p!=sample.Reading||!double.IsFinite(p.First))throw new Exception("Lost demo marker");
            if(positions.Add((int)Math.Round(p.First*100))&&editing)editFrames++;
            var face=hud.Face;
            int width=(int)Math.Ceiling(face.ActualWidth),height=(int)Math.Ceiling(face.ActualHeight);
            if(width>0&&height>0){
                var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
                bmp.Render(face);
                var column=new byte[height*4];
                bmp.CopyPixels(new Int32Rect((int)(width*193.0/300),0,1,height),column,4,0);
                int top=Array.FindIndex(column,b=>b>0);
                if(top>=0)pixels.Add(top/4);
            }
            if(p.First< -2)before=true;
            if(p.First>2)after=true;
            if(t>=950&&!editing&&!unlocked)Toggle();
            if(t>=2650&&editing){Toggle();unlocked=true;}
        };
        probe.Start();Dispatcher.PushFrame(loop);probe.Stop();
        if(!before||!after||!unlocked||editFrames<10||positions.Count<25||pixels.Count<20)throw new Exception("Demo stalled");
        demo.IsChecked=false;
        if(hud?.IsVisible==true)throw new Exception("Demo left a stale car");
    }
    [STAThread] static int Main(string[] args){
        var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
        bool check=args.Contains("--check");
        var panel=new RadarPanel(check);
        if(check){panel.Show();panel.Check();panel.CheckMotion();panel.Close();return 0;}
        return app.Run(panel);
    }
}
