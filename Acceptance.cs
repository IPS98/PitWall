using System.Windows;
using System.IO;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
public partial class PitWindow {
 // CI-only telemetry source. Commands and readback are deliberately asynchronous.
 sealed class SimSession:Sim {
    public Dictionary<string,double> Frame=new(){
        ["_tick"]=1,["IsOnTrack"]=1,["IsReplayPlaying"]=0,["OnPitRoad"]=0,
        ["PitSvFlags"]=127,["PitSvFuel"]=12,["FuelLevel"]=18.5,["SessionTime"]=15,
        ["SessionNum"]=1,["LapDistPct"]=.3,["LapCompleted"]=1,["PlayerCarIdx"]=0
    };
    public List<Order> Sent=[];
    public bool Lost,Reject;
    public override Dictionary<string,double> Read()=>Lost?throw new IOException():new(Frame);
    public override bool Send(int mode,int liters){
        if(Reject)return false;
        Sent.Add(new(mode,liters));return true;
    }
    public void Next(int flags,int fuel){
        Frame["_tick"]++;Frame["SessionTime"]+=.2;Frame["PitSvFlags"]=flags;Frame["PitSvFuel"]=fuel;
    }
 }
 async Task Acceptance(){
    string report=Path.GetFullPath("acceptance.log");
    void LogStep(string s)=>File.AppendAllText(report,s+Environment.NewLine);
    void Require(bool ok,string label){if(!ok)throw new Exception(label);LogStep("PASS "+label);}
    try{
        Width=1180;Height=900;Speak.IsChecked=false;
        Require(Icon!=null&&Icon.Width>0,"Window icon loaded");
        Require(hudToken==null&&hudProcess==null,"HUD dormant on launch");
        HudNav.IsChecked=true;Page(HudNav,null);
        Require(hudProcess==null,"HUD page does not start telemetry");
        hud=new HudOptions{Demo=true,Lang=0};
        foreach(var mark in HudDriver.Makes)Require(HudArt.Badge(mark)?.Width>0,"HUD badge "+mark);
        foreach(int langHud in new[]{0,1,2}){
        hud.Lang=langHud;
        var sheet=new System.Windows.Media.DrawingVisual();
        using(var draw=sheet.RenderOpen()){
        draw.DrawRectangle(new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(31,45,64)),null,new Rect(0,0,1400,575));
        foreach(int id in new[]{1,2,3,4}){
            var win=new HudGlass(id,hud,null,_=>{});
            win.Face.F=HudFrame.Demo(1);win.Face.Delta=-.218;
            win.Show();win.UpdateLayout();
            Require(win.Locked&&win.ActualWidth>150,"HUD click through "+id);
            var image=new System.Windows.Media.Imaging.RenderTargetBitmap((int)win.ActualWidth,(int)win.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
            image.Render(win);
            (int x,int y)=id switch{1=>(715,422),2=>(715,23),3=>(21,23),_=>(21,473)};
            draw.DrawImage(image,new Rect(x,y,image.Width,image.Height));
            var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));
            using(var dest=File.Create("Widget"+langHud+"-"+id+".png"))enc.Save(dest);
            win.Close();
        }
        }
        var board=new System.Windows.Media.Imaging.RenderTargetBitmap(1400,575,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        board.Render(sheet);
        var boardEncoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
        boardEncoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(board));
        using(var outputHud=File.Create(langHud==0?"WidgetPreview.png":"WidgetPreview"+langHud+".png"))boardEncoder.Save(outputHud);
        }
        hud.Lang=0;
        var editWin=new HudGlass(1,hud with{Edit=true},null,_=>{});
        editWin.Face.F=HudFrame.Demo(3);editWin.Show();Require(!editWin.Locked,"HUD unlocked in edit mode");editWin.Close();
        StartHud();
        var child=hudProcess;
        await Task.Delay(2500);
        Require(child!=null&&!child.HasExited&&child.MainWindowTitle!="PitWall  /  Race Engineer","Independent HUD process");
        var childId=child.Id;
        StopHud();
        await Task.Delay(2200);
        Require(!System.Diagnostics.Process.GetProcesses().Any(x=>x.Id==childId),"HUD shut down independently");
        RadioNav.IsChecked=true;Page(RadioNav,null);
        Run("Скільки палива?");
        Require(Reply.Text.Contains("18,5")||Reply.Text.Contains("18.5"),"Fuel demo in Ukrainian");
        Run("Яка моя позиція?");
        Require(Reply.Text.Contains("7")&&Reply.Text.Contains("4"),"Position demo");
        foreach(var test in new (string phrase,string value)[]{
            ("Час останнього кола?","1:49.482"),("Последний круг","1:49.482"),("Best lap","1:47.325"),
            ("Яке зараз коло?","9"),("Скільки кіл проїхав?","8"),("Current lap time","0:43.210"),
            ("Стан гуми","89%"),("Температура шин","84°C"),("Останній піт-стоп","0:24.650"),
            ("Скільки піт-стопів потрібно?","1"),("Піт-меню","12"),("Delta to best","2.157")}){
            Run(test.phrase);Require(Reply.Text.Replace(',','.').Contains(test.value)&&pending==null,"Race question "+test.phrase);
        }
        async Task Snap(string file){
        await Dispatcher.InvokeAsync(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        UpdateLayout();
        var preview=new System.Windows.Media.Imaging.RenderTargetBitmap((int)ActualWidth,(int)ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        preview.Render(this);
        var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(preview));
        using(var png=File.Create(file))encoder.Save(png);
        }
        UiLanguage.SelectedIndex=1;Require(Heading.Text=="Race radio","English navigation");
        UiLanguage.SelectedIndex=2;Require(Heading.Text=="Радиосвязь","Russian navigation");
        UiLanguage.SelectedIndex=0;Require(Heading.Text=="Радіозв’язок","Ukrainian navigation");
        Require(!master,"Voice models off by default");
        EnabledVoice.IsChecked=false;Require(!master&&!Talk.IsEnabled,"Voice switch");
        Require(WorkerLimit(6,true,true,6)==1&&WorkerLimit(4,true,false,6)==2&&WorkerLimit(4,false,true,6)==4,"Adaptive CPU budgets");
        EnabledVoice.IsChecked=true;
        activeDecode=new CancellationTokenSource();
        EnabledVoice.IsChecked=false;
        Require(activeDecode.IsCancellationRequested&&!master,"Switch cancels active speech");
        activeDecode.Dispose();activeDecode=null;
        EnabledVoice.IsChecked=true;
        BeginBind(1,true);Assign(0,"demo/65");
        Require(slots[1].Pad=="demo/65","Wheel binding");
        BeginBind(2,true);Assign(0,"demo/65");Require(slots[2].Pad=="","Reject duplicate");
        BeginBind(0,false);Assign(118,"");Require(K(0)=="F7","Keyboard remap");
        Defaults(null,null);
        Require(Direct.IsChecked==true,"Direct default");
        foreach(var triple in new[]{
            ("Скільки пального?","А до фінішу вистачить?","Тоді заправ із запасом на два кола"),
            ("Сколько топлива?","А до финиша хватит?","Тогда заправь с запасом на два круга"),
            ("Fuel","Can we make it?","Then refuel with two extra laps")}){
            Run(triple.Item1);Run(triple.Item2);
            Require(Reply.Text.Contains("14")&&D("PitSvFuel")==12,"Follow-up fuel question "+triple.Item2);
            Run(triple.Item3,false,true);Require(D("PitSvFuel")==17,"Two-lap reserve "+triple.Item3);
            Run("undo");Require(D("PitSvFuel")==12,"Undo reserve");
            Run(triple.Item3,false,true);Require(D("PitSvFuel")==12,"Reject missing context");
        }
        Run("Fuel");Run("Then refuel with two extra laps",true,true);Require(D("PitSvFuel")==12,"No passive context write");
        tune.Aliases["мій маячок"]="!change front";
        Run("Мій маячок");Require(pending?.Plan?.Mask==3&&D("PitSvFlags")==31,"Personal command awaits confirmation");
        Run("undo");tune.Aliases.Remove("мій маячок");
        Run("Заміни front right шину");Require(D("PitSvFlags")==18,"Mixed language command");Run("undo");
        Demo();
        BarMotion.Check();
        foreach(var (phrase,value) in new[]{("Підкажи, скільки в баку?","18.5"),("Сколько жрёт на круг?","2.50"),("How hot are my tyres?","84"),("Что выбрано на пите?","12"),("Скільки ще кіл до кінця?","12"),("Where are we running?","7")}){
            Run(phrase,false,true);
            Require(Reply.Text.Replace(',','.').Contains(value)&&D("PitSvFlags")==31&&D("PitSvFuel")==12,"Conversational read "+phrase+" "+Reply.Text);
        }
        const string complexRequest="Коли заїду в бокси, заміни тільки передні шини";
        OutputLang.SelectedIndex=2;
        foreach(string phrase in new[]{"Замена передней и правой шины.","Замена передней правой шины."}){
            Run(phrase,false,true);Require(D("PitSvFlags")==18&&D("PitSvFuel")==12,"Screenshot corner "+phrase);
            Run("Замена всех шин.",false,true);Require(D("PitSvFlags")==31&&D("PitSvFuel")==12,"Screenshot all tires");
        }
        Run("Поменяй левое заднее",false,true);Require(D("PitSvFlags")==20,"Russian rear left");
        Run("Поменяй всю резину",false,true);Require(D("PitSvFlags")==31,"Russian full set");
        Run("Долей 20 литров",false,true);Require(D("PitSvFuel")==20,"Russian spoken liters");
        foreach(var (words,answer) in new[]{("Сколько надо дозаправить?","14"),("Какие мы выедем после пита?","8"),("Какое время пита?","0:24.650"),("Какие повреждения?","неизвестны")}){
            Run(words,false,true);Require(Reply.Text.Contains(answer)&&D("PitSvFuel")==20&&D("PitSvFlags")==31,"Russian read-only "+words);
        }
        Run("Дозправь по плану плюс круг",false,true);Require(D("PitSvFuel")==14&&D("PitSvFlags")==31,"Calculated one spare lap");
        Run("undo");Require(D("PitSvFuel")==20,"Calculated fuel undo");
        Run("Дозаправь по плану плюс круг?",false,true);Require(D("PitSvFuel")==20,"Question cannot refuel");
        Run("Дозаправь по плану плюс круг",true,true);Require(D("PitSvFuel")==20,"No ambient planned refuel");
        d["PitRepairLeft"]=48;d["PitOptRepairLeft"]=13;Run("Какие повреждения?");
        Require(Reply.Text.Contains("48")&&Reply.Text.Contains("13"),"Damage timers");
        Demo();
        OutputLang.SelectedIndex=0;
        Run(complexRequest,false,true);
        Require(D("PitSvFlags")==19,"Local grammar selects only front");
        Run("undo");Require(D("PitSvFlags")==31,"Dictionary undo");
        Run("Де я у пелотоні?");Require(Reply.Text.Contains("7"),"Local position synonyms");
        Run("Я хочу, чтобы ты заменил переднюю правую шину",false,true);
        Require(D("PitSvFlags")==18,"Russian conversational tire selection");
        Run("undo");Run("When I pit, add twenty liters for me",false,true);
        Require(D("PitSvFuel")==20,"English conversational fuel");
        Run("undo");Run("Якщо піде дощ, заправ 45 літрів",false,true);
        Require(D("PitSvFlags")==31&&D("PitSvFuel")==12,"No action on a conditional request");
        Run("Заправ 23.",false,true);Require(D("PitSvFuel")==12&&pending==null&&Reply.Text.Contains("Повтори"),"Unitless speech blocked");
        OutputLang.SelectedIndex=2;busy=true;Run("Заправь 20 литров");busy=false;
        Require(pending==null&&D("PitSvFuel")==20&&Reply.Text=="Хорошо, заправлю 20 литров.","Direct Russian refuel");
        OutputLang.SelectedIndex=0;Run("Не міняй гуму");Require(D("PitSvFlags")==16,"Direct tires");
        Run("Скасуй останню зміну");Require(D("PitSvFlags")==31&&D("PitSvFuel")==20,"Demo undo tires");
        Run("Заправ 35 літрів");Run("Отмени последнюю команду");Require(D("PitSvFuel")==20,"Demo undo fuel");
        Demo();Run("На наступному піт-стопі заправ 30 літрів, заміни тільки передні колеса і не роби ремонт");
        Require(D("PitSvFlags")==19&&D("PitSvFuel")==30,"Combined plan");
        Run("undo");Require(D("PitSvFlags")==31&&D("PitSvFuel")==12,"Combined undo");
        Run("Шини на заміну тільки передні",false,true);
        Require(D("PitSvFlags")==19&&D("PitSvFuel")==12,"Natural front-only request keeps fuel");
        Run("undo");Require(D("PitSvFlags")==31,"Natural tire undo");
        Run("Постав дощові шини");Require(D("PitSvTireCompound")==1,"Wet tires");
        Run("Тиск переднє праве 185 кПа");Require(D("PitSvRFP")==185,"Pressure selection");
        Run("undo");Require(D("PitSvRFP")==175,"Restore pressure");
        Run("Fast repair and clean windshield");Require(D("PitSvFlags")==127,"Repair and glass");
        Require(K(RadarSlot)=="F12","Radar key default");
        var legacy=slots.Take(RadarSlot).ToArray();
        legacy[0]=new Slot(123,"wheel/4");
        Require(RestoreSlots(legacy)[0]==legacy[0]&&RestoreSlots(legacy)[RadarSlot].Key==0,"Preserve legacy F12");
        BeginBind(RadarSlot,true);Assign(0,"demo/42");
        Require(slots[RadarSlot].Pad=="demo/42","Wheel edit binding");
        Defaults(null,null);
        foreach(int side in new[]{2,3,4,5,6}){
            var face=new RadarFace();
            face.Set(Proximity.Side(side),"");
            face.Measure(new Size(300,144));face.Arrange(new Rect(0,0,300,144));face.UpdateLayout();
            var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(300,144,96,96,System.Windows.Media.PixelFormats.Pbgra32);
            bmp.Render(face);
            var row=new byte[1200];bmp.CopyPixels(new Int32Rect(0,72,300,1),row,1200,0);
            bool Lit(int x)=>row[4*(150+x)+3]>0;
            Require(Lit(0)&&!Lit(25)&&!Lit(100)&&Lit(-43)==(side is 2 or 4 or 5)&&Lit(43)==(side is 3 or 4 or 6)&&Lit(-60)==(side==5)&&Lit(60)==(side==6),"Overlay pixels "+side);
        }
        foreach(double gap in new[]{-4.0,0,4.0}){
            var face=new RadarFace();
            face.Set(Proximity.Side(3) with{First=gap},"");
            face.Measure(new Size(300,144));face.Arrange(new Rect(0,0,300,144));face.UpdateLayout();
            var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(300,144,96,96,System.Windows.Media.PixelFormats.Pbgra32);
            bmp.Render(face);
            var column=new byte[144*4];bmp.CopyPixels(new Int32Rect(193,0,1,144),column,4,0);
            double center=Enumerable.Range(0,144).Where(y=>column[4*y+3]>0).Average();
            Require(Math.Abs(center-(72-gap*10))<1,"Moving radar pixels "+gap);
        }
        RadarOn.IsChecked=true;
        foreach(int code in new[]{1,2,1,3,4,0,5,6,1,7}){
            DisplayRadar(Proximity.Side(code));
            Require((radar?.IsVisible==true)==(code is >=2 and <=6),"Overlay signal "+code);
        }
        DisplayRadar(Proximity.Side(4));DisplayRadar(null);Require(!radar.IsVisible,"Overlay missing data");
        RadarOn.IsChecked=false;
        EditRadar.IsChecked=true;
        Require(radar.IsVisible&&radar.Editable,"Edit without traffic");
        radar.Left=SystemParameters.VirtualScreenLeft+40;radar.Top=SystemParameters.VirtualScreenTop+50;
        DropRadar();
        Require(Math.Abs(radar.Left-SystemParameters.VirtualScreenLeft-40)<2&&Math.Abs(radar.Top-SystemParameters.VirtualScreenTop-50)<2,"Drag position");
        var savedX=radarX;var savedY=radarY;
        EditRadar.IsChecked=false;Require(radar==null,"Editor closes");
        RadarOn.IsChecked=true;DisplayRadar(Proximity.Side(3));Require(radar.IsVisible&&!radar.Editable,"Locked radar");
        RadarOn.IsChecked=false;Require(!radar.IsVisible,"Overlay off");
        var live=new SimSession();var original=sim;sim=live;demo=false;Reset();Refresh();
        foreach(string unclear in new[]{"Заправ 20 ітрів.","Заправ 20 ліплі."}){
            Run(unclear,false,true);Require(Reply.Text.Contains("Повтори")&&live.Sent.Count==0,"Unclear unit safely rejected "+unclear);
        }
        Run("Йок, манечу, ти!",false,true);
        Require(Reply.Text.Contains("Чую тебе")&&live.Sent.Count==0,"Clipped check is read-only");
        foreach(string q in new[]{"Долейте 20 литров?","Чи можна замінити обидва передні","Should I add 25 liters","якщо дощ замініть усі шини","undo that?"})Run(q,false,true);
        Require(live.Sent.Count==0&&checking==null,"Read-only question barrier");
        ShowMicResult("Заправ 35 літрів",125);
        Require(live.Sent.Count==0&&MicReport.Text.Contains("35")&&MicReport.Text.Contains("125"),"Microphone preview isolated from simulator");
        Run("Заміни передні й відключи невідоме");Require(live.Sent.Count==0&&Reply.Text.Contains("Нічого"),"Unclear mixed instruction");
        Run("Заправ 12 літрів");Require(live.Sent.Count==0&&checking==null,"Already applied fuel not repeated");
        Run("Стан шин");Require(Reply.Text==UnknownRadio(),"No invented tire data");
        live.Frame["PitstopActive"]=0;Refresh();live.Frame["PitstopActive"]=1;Refresh();
        live.Frame["SessionTime"]+=26.5;live.Frame["PitstopActive"]=0;Refresh();
        Run("Last pit stop");Require(Reply.Text.Contains("0:26.500")&&services==1,"Service clock");
        Run("Заправь 20 литров");
        Require(live.Sent.SequenceEqual(new[]{new Order(2,20)})&&checking!=null,"SDK dispatch");
        live.Frame["PitSvFuel"]=20;Refresh();Require(checking!=null,"No acknowledgement on stale frame");
        live.Next(127,20);Refresh();Require(checking==null&&lastChange!=null,"New frame confirms fuel");
        Run("Скасуй останню команду");Require(live.Sent.Last()==new Order(2,12),"Restore prior litres");
        live.Next(127,12);Refresh();Require(Reply.Text==Restored()&&lastChange==null,"Undo confirmed");
        Run("undo");Require(live.Sent.Count==2,"No double undo");
        Run("Не міняй гуму");live.Next(112,12);Refresh();Run("Верни как было");
        Require(live.Sent.TakeLast(4).Select(x=>x.Mode).SequenceEqual(new[]{3,4,5,6}),"Restore four tire selections");
        live.Next(113,12);Refresh();Require(checking!=null,"Partial restore not confirmed");
        live.Next(127,12);Refresh();Require(checking==null&&Reply.Text==Restored(),"Full tire restore");
        Run("add 20 liters");live.Next(127,20);Refresh();live.Next(127,25);Refresh();
        var count=live.Sent.Count;Run("undo");Require(live.Sent.Count==count,"Manual change protected");
        live.Frame["IsReplayPlaying"]=1;Run("add 10 liters");live.Frame["IsReplayPlaying"]=0;
        live.Frame["OnPitRoad"]=1;Run("add 10 liters");live.Frame["OnPitRoad"]=0;
        Require(live.Sent.Count==count,"Replay and pit lane blocked");
        Run("Заміни тільки задні");Require(checking!=null&&live.Sent.TakeLast(3).Select(x=>x.Mode).SequenceEqual(new[]{7,5,6}),"Rear only SDK");
        live.Next(116,25);Refresh();Require(checking!=null,"Partial plan rejected");
        live.Next(124,25);Refresh();Require(checking==null&&lastChange!=null,"Rear only verified");
        Run("undo");live.Next(127,25);Refresh();Require(checking==null&&Reply.Text==Restored(),"Restore live selection");
        OutputLang.SelectedIndex=2;
        Run("Замени переднюю правую шину",false,true);
        Require(checking?.Plan?.Mask==2&&live.Sent.TakeLast(2).Select(x=>x.Mode).SequenceEqual(new[]{7,4}),"Russian front right dispatch");
        live.Next(114,25);Refresh();
        Require(checking==null&&D("PitSvFuel")==25&&Reply.Text.Contains("Только переднее правое колесо"),"Russian front right readback");
        Run("undo");live.Next(127,25);Refresh();
        Require(checking==null&&Reply.Text==Restored(),"Russian front right undo");
        OutputLang.SelectedIndex=0;
        Run("fit wets");Require(checking==null,"Refuse unidentified compound");
        live.Reject=true;Run("add 10 liters");Require(checking==null,"Rejected broadcast");
        live.Reject=false;Run("add 10 liters");deadline=Now-1;Tick();
        Require(checking==null&&lastChange==null,"Timeout clears pending operation");
        Run("add 20 liters");live.Next(127,20);Refresh();live.Frame["SessionNum"]=2;Refresh();
        Require(lastChange==null,"Session change invalidates undo");
        Run("add 10 liters");live.Lost=true;Refresh();Require(!connected&&checking==null&&lastChange==null,"Disconnect clears pending operation");
        sim=original;demo=true;Reset();Demo();
        Run("Заправь 20 литров",true);Require(D("PitSvFuel")==12,"Ambient blocked");
        AmbientPit.IsChecked=true;Run("Заправь 20 литров",true);Require(D("PitSvFuel")==20,"Ambient opt-in");
        AmbientPit.IsChecked=false;Demo();Direct.IsChecked=false;
        Run("заправ двісті літрів");Require(pending==new Order(2,200),"Fuel above 150 in demo");Run("скасуй");Require(pending==null&&D("PitSvFuel")==12,"Cancel pending only");
        AllowPit.IsChecked=false;Run("add 20 liters");Require(pending==null,"Disabled pit control");AllowPit.IsChecked=true;
        
        foreach(var nav in Navs()){nav.IsChecked=true;Page(nav,null);UpdateLayout();Require(Heading.Text==nav.Content.ToString(),"Page "+Heading.Text);}
        GuideNav.IsChecked=true;Page(GuideNav,null);
        Require(guideResults==CommandGuide.Entries.Count,"All guide topics visible");
        foreach(var item in CommandGuide.Entries.Where(e=>e.Key is "@intro" or "@name"))
            foreach(string phrase in item.Examples.SelectMany(l=>l))
                Require(item.Key=="@intro"?IntroducedName(phrase)!=null:IsNameQuery(phrase),"Guide profile "+phrase);
        guideGroups.SelectedIndex=1;guideLang.SelectedIndex=3;guideSearch.Text="переднюю правую";
        Require(guideResults==1,"Russian tyre search");
        guideSearch.Text="nonexistent phrase";Require(guideResults==0,"Empty guide results");
        guideSearch.Clear();guideGroups.SelectedIndex=0;guideLang.SelectedIndex=0;
        foreach(int langId in new[]{1,2,0}){
            UiLanguage.SelectedIndex=langId;UpdateLayout();
            Require(guideResults==CommandGuide.Entries.Count&&Heading.Text==GuideNav.Content.ToString(),"Guide locale "+langId);
        }
        RadioNav.IsChecked=true;Page(RadioNav,null);
        foreach(var lang in new[]{1,2,0}){VoiceLanguage.SelectedIndex=lang;Require(OutputLang.SelectedIndex==lang&&Voices.Items.Count>=3,"Voice selection "+lang);}
        Voices.SelectedIndex=1;
        VoiceLanguage.SelectedIndex=1;Voices.SelectedIndex=1;
        VoiceLanguage.SelectedIndex=2;Voices.SelectedIndex=2;
        VoiceLanguage.SelectedIndex=0;
        Require(Voices.SelectedIndex==1,"Remember Ukrainian speaker after switching languages");
        Require(demo&&ToGo()==12&&Predicted==8,"Demo initial state");
        Run("Не міняй гуму");Require(pending?.Mode==7,"Ukrainian tire request");
        Cancel(null,null);Require(D("PitSvFlags")==31,"Cancel leaves pit state unchanged");
        Run("Add 20 liters",true);Require(pending==null,"Hands free cannot change pit settings");
        Run("Дозаправка 20 літрів");Confirm(null,null);Require(D("PitSvFuel")==20,"Confirmed refuel");
        Run("Не міняй гуму");Confirm(null,null);Require(D("PitSvFlags")==16,"Clear tires keeps fuel");
        Roster.Text="Driver A, Driver B";Driver.Text="Driver A";Handover(null,null);
        Require(Driver.Text=="Driver B","Driver rotation");
        Driver.Text="Driver A";Speak.IsChecked=false;Save(null,null);
        Require(File.Exists(settings)&&File.Exists(config),"Profile persistence");
        Run("Яка позиція?");Require(Log.Text.Contains("Driver A, Позиція 7"),"Driver greeting");
        Command.Text="Ваня";Example(NameButton,null);
        Require(Driver.Text=="Ваня"&&Reply.Text=="Ваня"&&Command.Text=="","Name button saves typed name");
        foreach(var phrase in new[]{"моє імя вано","Моє імʼя — Вано.","Пітвол, моє ім’я, Вано!","Моє ім я Вано","Моє ім'я це Вано","Мене зовуть Вано","Моё имя Вано","Call me Вано"})
            Require(IntroducedName(phrase)=="Вано","Introduction "+phrase);
        Require(VoiceName("Мує ім’я воно.")=="Вано"&&VoiceName("Моє ім’я Воно.")=="Вано"&&IntroducedName("Моє ім’я Воно.")=="Воно","Speech-only homophone correction");
        Run("моє імя вано",false,true);
        Require(Driver.Text=="Вано"&&Reply.Text.Contains("Вано"),"Voice nickname");
        Run("Яке моє ім’я?");Require(Reply.Text=="Вано","Recall nickname");
        ShowMicResult("Моє ім’я Олег",100);
        Require(MicReport.Text.Contains("· Олег")&&Driver.Text=="Вано","Preview does not change name");
        connected=false;
        foreach(var phrase in new[]{"Як мене чути?","Йок мане чути.","Йокмонечути.","А зараз мене нормально чути?","Пітвол, ти мене чуєш?","Алло, як мене чутно?","Перевірка зв’язку","Как меня слышно?","Ты меня слышишь?","Radio check","Can you hear me?"}){
            Run(phrase,false,true);Require(Reply.Text.Contains("Чую тебе")&&Driver.Text=="Вано","Radio check "+phrase);
        }
        connected=true;
        Require(IntroducedName("Моє ім’я не Вано")==null&&IntroducedName("Моє ім’я Вано?")==null&&IntroducedName("Моє ім’я Вано і заправ")==null,"Reject ambiguous names");
        Run("Мене звати Олег.");Require(Driver.Text=="Олег","Spoken introduction");
        Run("Мене звати Андрій",true);Require(Driver.Text=="Олег","Ambient cannot overwrite profile");
        Driver.Text="Ваня";Example(NameButton,null);
        Require(Reply.Text=="Ваня","Profile name button");
        var reopened=new PitWindow();
        reopened.Run("Як мене звати?");
        Require(reopened.Driver.Text=="Ваня"&&reopened.Reply.Text=="Ваня","Active name survives reopening");
        foreach(int language in new[]{0,1,2}){
            reopened.VoiceLanguage.SelectedIndex=language;
            Require(reopened.Voices.SelectedIndex==(language==2?2:1),"Saved speaker for language "+language);
        }
        Require(reopened.radarX==savedX&&reopened.radarY==savedY&&!reopened.Editing,"Radar position survives reopening");
        reopened.Close();
        Voices.SelectedIndex=0;
        Driver.Text="Driver A";Save(null,null);
        foreach(var (phrase,expected) in new[]{("На якому я зараз місці?","7"),("Скільки ще в мене залишилось кіл у гонці?","12"),("А за скільки я проїхав минуле коло?","1:49.482"),("Як там моя гума?","89%"),("Скільки я в середньому витрачаю пального на коло?","2.50"),("Какое у меня было самое быстрое время круга?","1:47.325"),("What's my fastest lap so far?","1:47.325")}){
            Run(phrase);Require(Reply.Text.Replace(',','.').Contains(expected),"Natural question "+phrase);
        }
        Run("Яка погода?");Require(Log.Text.Contains("24")&&Log.Text.Contains("36"),"Weather");
        Run("Скільки кіл до фінішу?");Require(Reply.Text.Contains("12"),"Race laps separate");
        Run("На скільки кіл вистачить палива?");Require(Reply.Text.Contains("7,4")||Reply.Text.Contains("7.4"),"Fuel endurance separate");
        Run("Чи вистачить палива до фінішу?");Require(Reply.Text.Contains("Не вистачить"),"Fuel decision from telemetry");
        foreach(var q in new[]{"економія","Кономія.","Щоб доїхати в такому темпі, яка в мене має бути єкономія?","Яка економія потрібна до фінішу?","Какая нужна экономия топлива?","How much fuel should I save?"}){
            Run(q);Require(Reply.Text.Replace(',','.').Contains("0.96")&&Reply.Text.Replace(',','.').Contains("1.54")&&pending==null,"Savings: "+q);
        }
        Require(PttSound.IsChecked==true,"PTT sounds default");
        foreach(var open in new[]{true,false}){
            var cue=Playback.CuePcm(open);
            for(int i=0;i<cue.Length-48*60;i+=48*10){
                double rms=Math.Sqrt(Enumerable.Range(0,240).Average(j=>Math.Pow(BitConverter.ToInt16(cue,i+j*2)/32768.0,2)));
                Require(rms>.003,"Continuous PTT "+open+" "+i);
            }
            Require(cue.Length==(open?180:240)*48&&cue.Any(v=>v!=0)&&BitConverter.ToInt16(cue,cue.Length-2)==0,"PTT PCM "+(open?"press":"release"));
        }
        foreach(int hz in new[]{16000,22050,44100,48000}){
            var silence=new RawSourceWaveStream(new MemoryStream(new byte[hz*2]),new WaveFormat(hz,16,1));
            using(silence){
                var withoutIntro=new RadioFilter(silence.ToSampleProvider(),false);
                var first=new float[hz/20];withoutIntro.Read(first,0,first.Length);
                Require(first.Max(x=>Math.Abs(x))<.01,"No second opening after PTT "+hz);
                silence.Position=0;
                var radio=new RadioFilter(silence.ToSampleProvider());
                var block=new float[317];var samples=new List<float>();int read;
                while((read=radio.Read(block,0,block.Length))>0)samples.AddRange(block.Take(read));
                Require(samples.Count==hz+hz/40+hz*240/1000,"Radio release 240 ms "+hz);
                Require(samples.TakeLast(hz/5).Any(x=>Math.Abs(x)>.01f)&&samples.TakeLast(hz/100).Max(x=>Math.Abs(x))<.01f,"Squelch fades "+hz);
            }
        }
        await Voice.Install();LogStep("PASS Whisper checksum");
        await voice.Preload();LogStep("Preloaded Whisper "+voice.Backend);
        await Lada.Install();LogStep("PASS Ukrainian voice checksums");
        Direct.IsChecked=true;Rate.Value=1;
        foreach(string phrase in new[]{"Як мене чути?","Моє ім’я Вано.","Шини на заміну тільки передні."}){
            await Lada.Synthesize(phrase,"conversation.wav",0);
            using var input=new AudioFileReader("conversation.wav");
            var pcm=new SampleToWaveProvider16(new WdlResamplingSampleProvider(input,16000));
            using var speech=new MemoryStream();var block=new byte[4096];int read;
            while((read=pcm.Read(block,0,block.Length))>0)speech.Write(block,0,read);
            var heard=await Task.Run(()=>voice.Decode(speech.ToArray(),"uk"));
            LogStep($"Conversation {phrase} heard: {heard} / check={RadioCheck(heard)||RaceLexicon.ClippedCheck(heard)} / name={VoiceName(heard)} / tires={PitPlan.Parse(heard)?.Plan?.Mask}");
        }
        for(int i=0;i<3;i++){
            var path=Path.GetFullPath($"speech{i}.wav");
            await Lada.Synthesize("Заправ двадцять літрів.",path,i);
            using var source=new AudioFileReader(path);
            Require(source.TotalTime.TotalSeconds>.4,"Piper voice "+i);
            var filter=new RadioFilter(source);var resample=new WdlResamplingSampleProvider(filter,16000);
            var pcm=new SampleToWaveProvider16(resample);using var audio=new MemoryStream();
            var buffer=new byte[4096];int size;
            while((size=pcm.Read(buffer,0,buffer.Length))>0)audio.Write(buffer,0,size);
            audio.Write(new byte[16000]);
            var watch=System.Diagnostics.Stopwatch.StartNew();
            string transcript=await Task.Run(()=>voice.Decode(audio.ToArray(),"uk"));
            var fullMs=watch.ElapsedMilliseconds;
            voice.ShortCommands=true;watch.Restart();
            var quick=await Task.Run(()=>voice.Decode(audio.ToArray(),"uk"));
            LogStep($"Timing {i}: full {fullMs} ms fast {watch.ElapsedMilliseconds} ms: {quick}");
            voice.ShortCommands=false;
            LogStep($"Whisper {i} = {transcript} / match {Radio.Parse(transcript)==new Order(2,20)}");
            Require(transcript.Length>0,"Voice decode "+i);
            d["PitSvFuel"]=0;busy=true;Run(transcript,false,true);busy=false;
            Require(pending==null&&D("PitSvFuel")==20,"Captured refuel amount "+i);
            if(i==0){
                Rate.Value=1.25;
                await Lada.Synthesize("Заправ двадцять літрів.","fast.wav",i);
                using var fast=new AudioFileReader("fast.wav");
                Require(fast.TotalTime<source.TotalTime,"Accelerated Ukrainian speech");
                Rate.Value=1;
            }
        }
        Rate.Value=1.25;
        foreach(var pack in SpeechPack.All){
            LogStep("Fetching "+pack.Name);
            for(int attempt=1;;attempt++){
                try{await pack.Install();break;}
                catch(System.Net.Http.HttpRequestException e) when(attempt<3&&e.StatusCode is
                    System.Net.HttpStatusCode.BadGateway or System.Net.HttpStatusCode.GatewayTimeout or System.Net.HttpStatusCode.ServiceUnavailable){
                    LogStep($"Temporary voice host error {e.StatusCode}, retrying {pack.Name}");
                    await Task.Delay(attempt*2000);
                }
            }
            var path=Path.GetFullPath(pack.Code+pack.Tier+".wav");
            await pack.Synthesize(pack.Code.StartsWith("uk")?"Заправ двадцять літрів.":pack.Code.StartsWith("ru")?"Позиция семь, в классе четыре.":"Position seven, fourth in class.",path);
            using var sound=new AudioFileReader(path);
            Require(sound.TotalTime.TotalSeconds>.75,"Voice "+pack.Name);
            if(pack.Code.StartsWith("uk")){
                var pcm=new SampleToWaveProvider16(new WdlResamplingSampleProvider(new RadioFilter(sound),16000));
                using var audio=new MemoryStream();var buf=new byte[4096];int n;
                while((n=pcm.Read(buf,0,buf.Length))>0)audio.Write(buf,0,n);
                var decoded=await Task.Run(()=>voice.Decode(audio.ToArray(),"uk"));
                LogStep($"High {pack.Name} heard: {decoded}");
                Require(decoded.Length>0,"High decode "+pack.Name);
                var heardOrder=PitPlan.Parse(decoded);
                Require(heardOrder==null||heardOrder==new Order(2,20),"No wrong service from "+pack.Name);
                LogStep("Fuel result "+pack.Name+" "+(heardOrder!=null&&Radio.HasLitres(decoded)?"matched":"repeat required"));
            }
            if(pack.Code.StartsWith("ru")){
                Rate.Value=1;
                var normal=Path.GetFullPath("normal-"+pack.Code+pack.Tier+".wav");
                await pack.Synthesize("Позиция семь, в классе четыре.",normal);
                using var standard=new AudioFileReader(normal);
                // Piper varies pauses between renders. Compare total duration across three paired phrases.
                double normalSeconds=standard.TotalTime.TotalSeconds,fastSeconds=sound.TotalTime.TotalSeconds;
                int pair=0;
                foreach(var phrase in new[]{"До финиша двенадцать кругов.","Впереди машина в двух секундах."}){
                    var trial=path+"-"+pair++;
                    Rate.Value=1;
                    await pack.Synthesize(phrase,trial+"-normal.wav");
                    Rate.Value=1.25;
                    await pack.Synthesize(phrase,trial+"-fast.wav");
                    using var slowAudio=new AudioFileReader(trial+"-normal.wav");
                    using var fastAudio=new AudioFileReader(trial+"-fast.wav");
                    Require(slowAudio.TotalTime.TotalSeconds>.75&&fastAudio.TotalTime.TotalSeconds>.75,"Complete pair "+pack.Name);
                    normalSeconds+=slowAudio.TotalTime.TotalSeconds;
                    fastSeconds+=fastAudio.TotalTime.TotalSeconds;
                }
                LogStep($"{pack.Name} {normalSeconds:F2}s to {fastSeconds:F2}s");
                Require(fastSeconds<normalSeconds,"Accelerated "+pack.Name);
                Rate.Value=1.25;
            }
        }
        ModelState();
        Require(Voice.Ready&&Talk.IsEnabled&&!InstallBtn.IsEnabled,"Whisper cached and ready");
        Driver.Text="Demo";Speak.IsChecked=false;
        Run("Скільки палива залишилось?");
        Speak.IsChecked=true;
        Status.Text="Демо • iRacing можна не запускати";
        await Snap("Preview.png");
        Application.Current.Shutdown(0);
    }catch(Exception ex){LogStep(ex.ToString());Application.Current.Shutdown(1);}
 }
}
