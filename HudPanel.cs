using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;

public partial class PitWindow {
    HudOptions hud;
    Process hudProcess;
    string hudToken;
    TextBlock hudInfo;
    bool hudEditing;
    void StopHud(){
        hudEditing=false;
        var token=hudToken;
        hudToken=null;
        var p=hudProcess;hudProcess=null;
        if(token!=null)try{File.Delete(HudOptions.PathFor(token));}catch{}
        if(p!=null)_=Task.Run(async ()=>{
            try{if(!await Task.Run(()=>p.WaitForExit(1800)))p.Kill();}catch{}finally{p.Dispose();}
        });
    }
    void SyncHud(){
        if(hudToken==null)return;
        try{
            HudOptions.Save(hudToken,hud with{Demo=demo,Lang=hud.ResolveLanguage(UiLanguage.SelectedIndex),Edit=hudEditing});
            if(hudInfo!=null)hudInfo.Text=hudEditing?U("Редагування · зразок","Editing · sample data","Редактор · пример"):
                demo?"DEMO":U("iRacing · очікування або показ даних SDK","iRacing · waiting for or showing SDK data","iRacing · ожидание или показ данных SDK");
        }catch(Exception ex){StopHud();if(hudInfo!=null)hudInfo.Text=ex.Message;}
    }
    void StartHud(){
        if(hudToken!=null)return;
        hudToken=Guid.NewGuid().ToString("N");
        SyncHud();
        if(hudToken==null)return;
        try{
            var p=Process.Start(new ProcessStartInfo(Environment.ProcessPath,$"--pitwall-hud {Environment.ProcessId} {hudToken}"){UseShellExecute=false});
            hudProcess=p;
            p.Exited+=(_,_)=>Dispatcher.BeginInvoke(new Action(()=>{
                if(p!=hudProcess)return;
                StopHud();BuildHud();hudInfo.Text=U("Оверлей завершив роботу","Overlay stopped","Оверлей остановлен");
            }));
            p.EnableRaisingEvents=true;
        }catch(Exception ex){StopHud();hudInfo.Text=ex.Message;}
    }
    void HudSave(){
        try{HudOptions.Save("preferences",hud with{Reset=0,Demo=false,Edit=false});}
        catch(Exception ex){hudInfo.Text=ex.Message;return;}
        SyncHud();
    }
    void BuildHud(){
        hud??=HudOptions.Load<HudOptions>("preferences").Clean();
        hud.Lang=UiLanguage.SelectedIndex;
        HudPage.Children.Clear();
        StackPanel Card(string name){
            var col=new StackPanel();
            HudPage.Children.Add(new Border{Style=(Style)FindResource("card"),Child=col});
            col.Children.Add(new TextBlock{Text=name,FontSize=17,FontWeight=FontWeights.SemiBold,Foreground=Brushes.Turquoise,Margin=new(0,0,0,9)});
            return col;
        }
        TextBlock Note(Panel host,string text){
            var line=new TextBlock{Text=text,Foreground=Brushes.LightSteelBlue,TextWrapping=TextWrapping.Wrap,Margin=new(4,5,4,6)};
            host.Children.Add(line);return line;
        }
        WrapPanel Row(Panel host){var row=new WrapPanel();host.Children.Add(row);return row;}
        CheckBox Toggle(Panel host,string label,bool value,Action<bool> set){
            var box=new CheckBox{Content=label,IsChecked=value,Margin=new(4,9,17,9)};
            box.Click+=(_,_)=>set(box.IsChecked==true);
            host.Children.Add(box);return box;
        }
        Button Btn(Panel host,string name,Action press){
            var b=new Button{Content=name};host.Children.Add(b);b.Click+=(_,_)=>press();return b;
        }
        void ListBoxOf(Panel host,string label,string[] items,int index,Action<int> set){
            var stack=new StackPanel{Width=192,Margin=new(0,0,4,5)};
            host.Children.Add(stack);Note(stack,label);
            var box=new ComboBox{ItemsSource=items,SelectedIndex=index};
            box.SelectionChanged+=(_,_)=>{if(box.SelectedIndex>=0){set(box.SelectedIndex);HudSave();}};
            stack.Children.Add(box);
        }
        var home=Card(U("Оверлеї гонки","Race overlays","Оверлеи гонки"));
        var bar=Row(home);
        Toggle(bar,U("Увімкнути","Enable","Включить"),hudToken!=null,on=>{
            if(on)StartHud();else StopHud();
            string error=hudInfo.Text;BuildHud();if(on&&hudToken==null)hudInfo.Text=error;
        });
        Btn(bar,hudEditing?U("Зафіксувати","Lock layout","Зафиксировать"):U("Редагувати","Edit layout","Редактировать"),()=>{
            hudEditing=!hudEditing;SyncHud();BuildHud();
        }).IsEnabled=hudToken!=null;
        Btn(bar,U("Скинути позиції","Reset positions","Сбросить позиции"),()=>{hud.Reset++;SyncHud();}).IsEnabled=hudToken!=null;
        hudInfo=Note(home,U("Вимкнено","Off","Выключено"));
        if(hudToken!=null)SyncHud();
        Note(home,U("У режимі редагування перетягуй віджети за будь-яке місце. Зафіксуй перед стартом. Для гри обери віконний режим без рамок і підключись до iRacing.",
            "Drag anywhere on a widget in edit mode. Lock before driving. Run borderless and connect to iRacing for live data.",
            "В редакторе перетаскивай виджеты за любое место. Зафиксируй перед стартом. Выбери окно без рамок и подключись к iRacing."));
        ListBoxOf(home,U("Мова віджетів","Widget language","Язык виджетов"),
            [U("Як в інтерфейсі","Follow interface","Как в интерфейсе"),"Українська","English","Русский"],
            hud.WidgetLanguage+1,x=>hud.WidgetLanguage=x-1);
        var widgets=Row(home);
        for(int i=1;i<=4;i++){
            int bit=1<<i;
            Toggle(widgets,hud.Title(i),(hud.Widgets&bit)!=0,on=>{hud.Widgets=on?hud.Widgets|bit:hud.Widgets&~bit;HudSave();});
        }
        var data=Card(U("Час і таблиці","Timing & tables","Время и таблицы"));
        var timing=Row(data);
        ListBoxOf(timing,U("Дельта","Delta","Дельта"),["Live · ~60 Hz","10 Hz","2 Hz","1 Hz",U("Раз на коло","Once per lap","Раз за круг")],hud.Rate,x=>hud.Rate=x);
        ListBoxOf(timing,U("Таблиці","Tables","Таблицы"),["2 Hz","5 Hz","10 Hz"],hud.Hz==2?0:hud.Hz==5?1:2,x=>hud.Hz=new[]{2,5,10}[x]);
        ListBoxOf(timing,U("Рядки","Rows","Строки"),Enumerable.Range(1,10).Select(x=>(x*2+1).ToString()).ToArray(),(hud.Rows-3)/2,x=>hud.Rows=x*2+3);
        ListBoxOf(timing,U("Класи","Classes","Классы"),[U("Усі","All","Все"),U("Мій клас","My class","Мой класс")],hud.Own?1:0,x=>hud.Own=x==1);
        var columns=Row(data);
        Toggle(columns,U("Емблеми","Car logos","Эмблемы"),hud.Logos,on=>{hud.Logos=on;HudSave();});
        Toggle(columns,U("GAP · Позиції","GAP · Standings","GAP · Позиции"),hud.ShowGap,on=>{hud.ShowGap=on;HudSave();});
        string[] labels=["iRating","SR",U("Останнє","Last","Последний"),U("Найкраще","Best","Лучший")];
        for(int i=0;i<labels.Length;i++){
            int bit=1<<i;
            Toggle(columns,labels[i],(hud.Columns&bit)!=0,on=>{hud.Columns=on?hud.Columns|bit:hud.Columns&~bit;HudSave();});
        }
        Note(data,U("Δ до найкращого кола сесії. Раз на коло — останнє мінус найкраще. Інтервали та SoF приблизні.",
            "Delta to session best. Once per lap shows last minus best. Relative gaps and SoF are estimates.",
            "Δ к лучшему кругу сессии. Раз за круг — последний минус лучший. Интервалы и SoF приблизительные."));
        Note(data,U("Фіолетовий — рекорд класу в сесії. Зелений — особисте найкраще коло. Колір SR позначає ліцензію.",
            "Purple marks the fastest lap in class this session. Green marks a personal best. SR colour identifies the licence.",
            "Фиолетовый — лучшее время класса в сессии. Зелёный — личное лучшее время. Цвет SR обозначает лицензию."));
        var style=Card(U("Вигляд і розміщення","Appearance & layout","Вид и расположение"));
        var choices=Row(style);
        ListBoxOf(choices,U("Позиції","Positions","Позиции"),[U("Гонка","Race","Гонка"),U("Практика","Practice","Практика"),U("Трансляція","Stream","Трансляция")],hud.Layout,x=>hud.Layout=x);
        void SliderOf(string label,int min,int max,int val,Action<int> set){
            var stack=new StackPanel{Width=190,Margin=new(3,0,15,0)};choices.Children.Add(stack);
            var readout=Note(stack,label+"  "+val+"%");
            var slider=new Slider{Minimum=min,Maximum=max,Value=val,TickFrequency=1,IsSnapToTickEnabled=true,Margin=new(2,9,2,0)};
            slider.ValueChanged+=(_,_)=>{set((int)slider.Value);readout.Text=label+"  "+slider.Value+"%";HudSave();};
            stack.Children.Add(slider);
        }
        SliderOf(U("Масштаб","Scale","Масштаб"),65,155,hud.Size,x=>hud.Size=x);
        SliderOf(U("Непрозорість фону","Background opacity","Плотность фона"),10,100,hud.Opacity,x=>hud.Opacity=x);
        var paints=Row(style);
        void Paint(string title,string hex,Action<string> set){
            var stack=new StackPanel{Width=149,Margin=new(4,5,12,4)};paints.Children.Add(stack);Note(stack,title);
            var input=new TextBox{Text=hex,MaxLength=7,Foreground=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)),Background=Brushes.White};
            input.Background=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            void Contrast(){
                var c=((SolidColorBrush)input.Background).Color;
                input.Foreground=c.R*.3+c.G*.59+c.B*.11>140?Brushes.Black:Brushes.White;
            }
            Contrast();
            input.TextChanged+=(_,_)=>{
                if(!HudOptions.Hex(input.Text)){input.Background=Brushes.DarkRed;Contrast();return;}
                input.Background=new SolidColorBrush((Color)ColorConverter.ConvertFromString(input.Text));Contrast();set(input.Text);HudSave();
            };
            stack.Children.Add(input);
        }
        Paint(U("Акцент","Accent","Акцент"),hud.Accent,x=>hud.Accent=x);
        Paint(U("Фон","Background","Фон"),hud.Back,x=>hud.Back=x);
        Paint(U("Виграш","Gain","Выигрыш"),hud.Gain,x=>hud.Gain=x);
        Paint(U("Втрата","Loss","Потеря"),hud.Loss,x=>hud.Loss=x);
        var palette=Row(style);
        void Theme(string label,string accent,string bg,string plus,string minus)=>Btn(palette,label,()=>{
            hud.Accent=accent;hud.Back=bg;hud.Gain=plus;hud.Loss=minus;HudSave();BuildHud();
        });
        Theme("Grid","#FFD239","#101115","#50ED93","#FF515B");
        Theme("PitWall","#55E6C5","#0A1220","#64EBAD","#FF7481");
        Theme("Ice","#79CBFF","#07101B","#64DEFF","#FFB450");
        Theme("Team Popyk","#D2FF31","#141819","#BCFA6A","#FF9060");
    }
}
