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
        Speak.IsChecked=false;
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
        await Voice.Install();LogStep("PASS Whisper checksum");
        await Lada.Install();LogStep("PASS Ukrainian voice checksums");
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
            Run(transcript);
            Require(pending==new Order(2,20),"Captured refuel amount "+i);
            Cancel(null,null);
        }
        foreach(var pack in SpeechPack.All){
            LogStep("Fetching "+pack.Name);
            await pack.Install();
            var path=Path.GetFullPath(pack.Code+".wav");
            await pack.Synthesize(pack.Code.StartsWith("ru")?"Позиция семь, в классе четыре.":"Position seven, fourth in class.",path);
            using var sound=new AudioFileReader(path);
            Require(sound.TotalTime.TotalSeconds>.75,"Voice "+pack.Name);
        }
        Application.Current.Shutdown(0);
    }catch(Exception ex){LogStep(ex.ToString());Application.Current.Shutdown(1);}
 }
}
