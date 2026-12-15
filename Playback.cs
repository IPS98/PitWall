using System.IO;
using NAudio.Wave;
using NAudio.Dsp;
using NAudio.Wave.SampleProviders;
class RadioFilter(ISampleProvider source):ISampleProvider {
 readonly BiQuadFilter high=BiQuadFilter.HighPassFilter(source.WaveFormat.SampleRate,340,.7f);
 readonly BiQuadFilter low=BiQuadFilter.LowPassFilter(source.WaveFormat.SampleRate,3100,.7f);
 public WaveFormat WaveFormat=>source.WaveFormat;
 public int Read(float[] buffer,int offset,int count){
    int n=source.Read(buffer,offset,count);
    for(int i=offset;i<offset+n;i++)buffer[i]=(float)Math.Tanh(2.7*low.Transform(high.Transform(buffer[i])))*.75f;
    return n;
 }
}
static class Playback {
 public static float Rate=1.25f;
 public static int Device=-1;
 public static bool Filter;
 static WaveOutEvent current;
 static int generation;
 public static int Interrupt(){
    current?.Stop();
    return ++generation;
 }
 public static async Task Play(string path,int id){
    if(id!=generation)return;
    using var file=new AudioFileReader(path);
    using var output=new WaveOutEvent{DeviceNumber=Device,DesiredLatency=100};
    var done=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    output.PlaybackStopped+=(_,e)=>{if(e.Exception!=null)done.TrySetException(e.Exception);else done.TrySetResult();};
    ISampleProvider samples=file;
    if(Filter)samples=new RadioFilter(samples);
    output.Init(samples);
    current=output;
    try{output.Play();await done.Task.WaitAsync(TimeSpan.FromSeconds(90));}
    finally{if(output==current)current=null;}
 }
 public static async Task Sapi(string text,string code,string selected){
    int id=Interrupt();string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".wav");
    try{
        await Task.Run(()=>{
            dynamic speaker=Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice"));
            speaker.Rate=(int)Math.Round(Math.Log2(Rate)*8);
            dynamic list=speaker.GetVoices("Language="+code,"");
            if(list.Count==0)throw new Exception("No matching SAPI voice. Install a Windows voice or use Ukrainian Piper.");
            speaker.Voice=list.Item(0);
            for(int i=0;i<list.Count;i++)if(list.Item(i).GetDescription()==selected)speaker.Voice=list.Item(i);
            dynamic stream=Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpFileStream"));
            stream.Open(path,3,false);
            try{speaker.AudioOutputStream=stream;speaker.Speak(text,16);}finally{stream.Close();}
        });
        await Play(path,id);
    }finally{File.Delete(path);}
 }
}
