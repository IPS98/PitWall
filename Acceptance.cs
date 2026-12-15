using System.Windows;
using System.IO;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
public partial class PitWindow {
 async Task Acceptance(){
    string report=Path.GetFullPath("acceptance.log");
    void LogStep(string s)=>File.AppendAllText(report,s+Environment.NewLine);
    void Require(bool ok,string label){if(!ok)throw new Exception(label);LogStep("PASS "+label);}
    try{
        Width=1180;Height=900;Speak.IsChecked=false;
        Run("Скільки палива?");
        Require(Reply.Text.Contains("18,5")||Reply.Text.Contains("18.5"),"Fuel demo in Ukrainian");
        Run("Яка моя позиція?");
        Require(Reply.Text.Contains("7")&&Reply.Text.Contains("4"),"Position demo");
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
        EnabledVoice.IsChecked=false;Require(!master&&!Talk.IsEnabled,"Voice switch");
        EnabledVoice.IsChecked=true;
        BeginBind(1,true);Assign(0,"demo/65");
        Require(slots[1].Pad=="demo/65","Wheel binding");
        BeginBind(2,true);Assign(0,"demo/65");Require(slots[2].Pad=="","Reject duplicate");
        BeginBind(0,false);Assign(118,"");Require(K(0)=="F7","Keyboard remap");
        Defaults(null,null);
        Require(Direct.IsChecked==true,"Direct default");
        OutputLang.SelectedIndex=2;busy=true;Run("Заправь 20 литров");busy=false;
        Require(pending==null&&D("PitSvFuel")==20&&Reply.Text=="Хорошо, заправлю 20 литров.","Direct Russian refuel");
        OutputLang.SelectedIndex=0;Run("Не міняй гуму");Require(D("PitSvFlags")==16,"Direct tires");
        Demo();Run("Заправь 20 литров",true);Require(D("PitSvFuel")==12,"Ambient blocked");
        AmbientPit.IsChecked=true;Run("Заправь 20 литров",true);Require(D("PitSvFuel")==20,"Ambient opt-in");
        AmbientPit.IsChecked=false;Demo();Direct.IsChecked=false;
        Run("заправ двісті літрів");Require(pending==new Order(2,200),"Fuel above 150 in demo");Cancel(null,null);
        AllowPit.IsChecked=false;Run("add 20 liters");Require(pending==null,"Disabled pit control");AllowPit.IsChecked=true;
        
        foreach(var nav in Navs()){nav.IsChecked=true;Page(nav,null);UpdateLayout();Require(Heading.Text==nav.Content.ToString(),"Page "+Heading.Text);}
        RadioNav.IsChecked=true;Page(RadioNav,null);
        foreach(var lang in new[]{1,2,0}){VoiceLanguage.SelectedIndex=lang;Require(OutputLang.SelectedIndex==lang&&Voices.Items.Count>=3,"Voice selection "+lang);}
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
        Run("Яка погода?");Require(Log.Text.Contains("24")&&Log.Text.Contains("36"),"Weather");
        Run("Скільки кіл до фінішу?");Require(Reply.Text.Contains("12"),"Race laps separate");
        Run("На скільки кіл вистачить палива?");Require(Reply.Text.Contains("7,4")||Reply.Text.Contains("7.4"),"Fuel endurance separate");
        await Voice.Install();LogStep("PASS Whisper checksum");
        await Lada.Install();LogStep("PASS Ukrainian voice checksums");
        Direct.IsChecked=true;Rate.Value=1;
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
            string transcript=await Task.Run(()=>voice.Decode(audio.ToArray(),"uk"));
            LogStep($"Whisper {i} = {transcript} / match {Radio.Parse(transcript)==new Order(2,20)}");
            Require(transcript.Length>0,"Voice decode "+i);
            d["PitSvFuel"]=0;busy=true;Run(transcript);busy=false;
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
            await pack.Install();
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
            }
            if(pack.Code.StartsWith("ru")){
                Rate.Value=1;
                var normal=Path.GetFullPath("normal-"+pack.Code+pack.Tier+".wav");
                await pack.Synthesize("Позиция семь, в классе четыре.",normal);
                using var standard=new AudioFileReader(normal);
                Require(sound.TotalTime<standard.TotalTime,"Accelerated "+pack.Name);
                LogStep($"{pack.Name} {standard.TotalTime.TotalSeconds:F2}s to {sound.TotalTime.TotalSeconds:F2}s");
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
