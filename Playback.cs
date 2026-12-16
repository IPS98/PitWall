using System.IO;
using NAudio.Wave;
using NAudio.Dsp;
using NAudio.Wave.SampleProviders;
class RadioFilter(ISampleProvider source,bool opening=true):ISampleProvider {
 readonly BiQuadFilter high=BiQuadFilter.HighPassFilter(source.WaveFormat.SampleRate,390,.75f);
 readonly BiQuadFilter low=BiQuadFilter.LowPassFilter(source.WaveFormat.SampleRate,2950,.76f);
 readonly BiQuadFilter presence=BiQuadFilter.PeakingEQ(source.WaveFormat.SampleRate,1750,1.1f,4f);
 readonly Random noise=new(917);
 // A short key-up and a longer squelch release. Timings are in mono samples.
 public const int ReleaseMs=240;
 int intro=opening?source.WaveFormat.SampleRate/40:0,tail=source.WaveFormat.SampleRate*ReleaseMs/1000;
 float envelope;
 bool ended;
 public WaveFormat WaveFormat=>source.WaveFormat;
 float Static()=>noise.NextSingle()*2-1;
 public int Read(float[] buffer,int offset,int count){
    int n=0;
    while(n<count&&intro>0){
        buffer[offset+n++]=low.Transform(high.Transform(Static()*.09f));intro--;
    }
    if(!ended&&n<count){
        int got=source.Read(buffer,offset+n,count-n);
        ended=got==0;
        for(int i=0;i<got;i++){
            int index=offset+n++;
            float x=presence.Transform(high.Transform(buffer[index]));
            float level=Math.Abs(x);
            envelope+=(level-envelope)*(level>envelope?.035f:.00045f);
            float gain=Math.Clamp(.42f/Math.Max(.01f,envelope),.65f,3.5f);
            float carrier=.77f*MathF.Tanh(2.1f*gain*x)+Static()*.009f;
            buffer[index]=Math.Clamp(low.Transform(carrier),-.94f,.94f);
        }
    }
    while(ended&&n<count&&tail>0){
        // Hold the initial burst for 80 ms, then fade smoothly to silence.
        float t=Math.Clamp(tail--/(WaveFormat.SampleRate*.160f),0f,1f);
        float fade=t*t*(3-2*t);
        buffer[offset+n++]=low.Transform(high.Transform(Static()*.19f*fade));
    }
    return n;
 }
}
static class Playback {
 // Short, local-only cues. Never enqueue these in the microphone or speech stream.
 public static byte[] CuePcm(bool open){
    const int hz=24000;
    // A single continuous squelch, with no splice or second attack.
    using var silence=new RawSourceWaveStream(new MemoryStream(),new WaveFormat(hz,16,1));
    var radio=new RadioFilter(silence.ToSampleProvider(),false);
    var burst=new float[hz*RadioFilter.ReleaseMs/1000];
    radio.Read(burst,0,burst.Length);
    int count=open?hz*180/1000:burst.Length;
    var bytes=new byte[count*2];
    for(int i=0;i<count;i++){
        float x=burst[i]*Math.Min(1,i/72f);
        if(open)x*=Math.Min(1,(count-1-i)/1440f);
        BitConverter.TryWriteBytes(bytes.AsSpan(i*2,2),(short)(Math.Clamp(x,-1,1)*32767));
    }
    return bytes;
 }
 static readonly byte[] keyDown=CuePcm(true),keyUp=CuePcm(false);
 static WaveOutEvent cueOutput;
 public static async Task Cue(bool open,int device){
    cueOutput?.Stop();
    using var clip=new RawSourceWaveStream(new MemoryStream(open?keyDown:keyUp,false),new WaveFormat(24000,16,1));
    using var output=new WaveOutEvent{DeviceNumber=device,DesiredLatency=90};
    var done=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    output.PlaybackStopped+=(_,e)=>done.TrySetResult();
    cueOutput=output;
    try{output.Init(clip);output.Play();await done.Task.WaitAsync(TimeSpan.FromSeconds(2));}
    finally{if(cueOutput==output)cueOutput=null;}
 }

 public static float Rate=1.25f;
 public static int Device=-1;
 public static bool Filter,SkipIntro;
 static WaveOutEvent current;
 static int generation;
 public static int Interrupt(){
    current?.Stop();
    return ++generation;
 }
 public static event Action Started;
 static readonly Dictionary<(string,string,float),byte[]> cache=[];
 static int bytes;
 public static int CacheLimit=8;
 public static int Hits;
 public static void ClearCache(){cache.Clear();bytes=0;}
 public static async Task Cached(string voice,string text,Func<string,Task> create){
    int id=Interrupt();
    var key=(voice,text,Rate);
    if(!cache.TryGetValue(key,out var audio)){
        string path=Path.Combine(Voice.Folder,Guid.NewGuid()+".wav");
        try{await create(path);if(id!=generation)return;audio=await File.ReadAllBytesAsync(path);}
        finally{File.Delete(path);}
        if(id!=generation)return;
        if(audio.Length<=1024*1024&&Rate==key.Item3){
            while(cache.Count>0&&(bytes+audio.Length>CacheLimit*1048576||cache.Count>=64)){
                var first=cache.First();bytes-=first.Value.Length;cache.Remove(first.Key);
            }
            cache[key]=audio;bytes+=audio.Length;
        }
    }else Hits++;
    using var wav=new WaveFileReader(new MemoryStream(audio,false));
    await Output(wav.ToSampleProvider(),id);
 }
 public static async Task Play(string path,int id){
    if(id!=generation)return;
    using var file=new AudioFileReader(path);
    await Output(file,id);
 }
 static async Task Output(ISampleProvider file,int id){
    if(id!=generation)return;
    using var output=new WaveOutEvent{DeviceNumber=Device,DesiredLatency=100};
    var done=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    output.PlaybackStopped+=(_,e)=>{if(e.Exception!=null)done.TrySetException(e.Exception);else done.TrySetResult();};
    ISampleProvider samples=file;
    if(Filter)samples=new RadioFilter(samples,!SkipIntro);
    output.Init(samples);
    current=output;
    try{output.Play();Started?.Invoke();await done.Task.WaitAsync(TimeSpan.FromSeconds(90));}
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
