using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using NAudio.Wave;
using Whisper.net;
class Voice {
 public static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PitWall");
 static string Model=>Path.Combine(Folder,"ggml-base.bin");
 public static bool Ready=>File.Exists(Model);
 public static async Task Install(){
    Directory.CreateDirectory(Folder);
    using var http=new HttpClient{Timeout=TimeSpan.FromMinutes(15)};
    string tmp=Model+Guid.NewGuid()+".part";
    try{
        using(var f=File.Create(tmp)){
            using var input=await http.GetStreamAsync("https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base.bin");
            await input.CopyToAsync(f);
        }
        using(var f=File.OpenRead(tmp)){
            if(Convert.ToHexString(await SHA256.HashDataAsync(f)).ToLowerInvariant()!="60ed5bc3dd14eea856493d334349b405782ddcaf0028d4b5df4088345fba2efe")throw new IOException("Model checksum failed");
        }
        File.Move(tmp,Model,true);
    }finally{File.Delete(tmp);}
 }
 WhisperFactory factory;
 public int Threshold=1050;
 public int Peak;
 WaveInEvent mic;
 public Task<byte[]> Start(int device,bool auto=false){
    var done=new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
    var data=new MemoryStream();
    mic=new WaveInEvent{DeviceNumber=device,WaveFormat=new WaveFormat(16000,16,1),BufferMilliseconds=60};
    int quiet=0;
    bool speaking=false,stopped=false;
    mic.DataAvailable+=(_,e)=>{
        if(stopped)return;
        data.Write(e.Buffer,0,e.BytesRecorded);
        
        int peak=0;
        for(int i=0;i+1<e.BytesRecorded;i+=2)peak=Math.Max(peak,Math.Abs((int)BitConverter.ToInt16(e.Buffer,i)));
        Peak=Math.Max(peak,Peak);if(!auto)return;
        if(peak>Threshold){speaking=true;quiet=0;}else quiet++;
        if(!speaking && data.Length>11520){
            Array.Copy(data.GetBuffer(),data.Length-7680,data.GetBuffer(),0,7680);
            data.SetLength(7680);data.Position=7680;
        }
        if(speaking && quiet>=10){stopped=true;mic.StopRecording();}
    };
    mic.RecordingStopped+=(_,e)=>{
        if(e.Exception!=null)done.TrySetException(e.Exception);else done.TrySetResult(data.ToArray());
    };
    mic.StartRecording();return done.Task;
 }
 public void Stop()=>mic?.StopRecording();
 public void Release(){mic?.Dispose();mic=null;}
 public async Task<string> Decode(byte[] bytes,string language){
    float[] audio=new float[bytes.Length/2];
    for(int i=0;i<audio.Length;i++)audio[i]=BitConverter.ToInt16(bytes,i*2)/32768f;
    if(audio.Length<4800 || audio.Max(x=>Math.Abs(x))<.009)return "";
    factory??=WhisperFactory.FromPath(Model);
    using var processor=factory.CreateBuilder().WithLanguage(language).WithThreads(Math.Min(4,Math.Max(1,Environment.ProcessorCount/2))).Build();
    string s="";
    await foreach(var segment in processor.ProcessAsync(audio))s+=segment.Text;
    return s.Trim();
 }
}
