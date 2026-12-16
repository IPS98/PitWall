using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using NAudio.Wave;
using Whisper.net;
using Whisper.net.LibraryLoader;
class Voice {
 public static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PitWall");
 public static int Choice;
 public static readonly string[] Names=["Base","Small Q5","Large v3 Turbo Q5"];
 public static readonly int[] Sizes=[148,190,574];
 static readonly string[] Files=["ggml-base.bin","ggml-small-q5_1.bin","ggml-large-v3-turbo-q5_0.bin"];
 static readonly string[] Hashes=[
    "60ed5bc3dd14eea856493d334349b405782ddcaf0028d4b5df4088345fba2efe",
    "ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb",
    "394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2"];
 public static bool Installed(int i)=>File.Exists(Path.Combine(Folder,Files[i]));
 static string Model=>Path.Combine(Folder,Files[Choice]);
 public static bool Ready=>File.Exists(Model);
 public static async Task Install(){
    Directory.CreateDirectory(Folder);
    using var http=new HttpClient{Timeout=TimeSpan.FromMinutes(15)};
    string model=Model;
    string hash=Hashes[Choice];
    string tmp=model+Guid.NewGuid()+".part";
    try{
        using(var f=File.Create(tmp)){
            using var input=await http.GetStreamAsync("https://huggingface.co/ggerganov/whisper.cpp/resolve/main/"+Path.GetFileName(model));
            await input.CopyToAsync(f);
        }
        using(var f=File.OpenRead(tmp)){
            if(Convert.ToHexString(await SHA256.HashDataAsync(f)).ToLowerInvariant()!=hash)throw new IOException("Model checksum failed");
        }
        File.Move(tmp,model,true);
    }finally{File.Delete(tmp);}
 }
 readonly SemaphoreSlim modelGate=new(1);
 WhisperFactory factory;
 public static void Configure(bool cpuOnly){
    if(cpuOnly||!File.Exists(Path.Combine(Environment.SystemDirectory,"vulkan-1.dll")))
        RuntimeOptions.RuntimeLibraryOrder=[RuntimeLibrary.Cpu];
    else RuntimeOptions.RuntimeLibraryOrder=[RuntimeLibrary.Vulkan,RuntimeLibrary.Cpu];
 }
 public string Backend=>RuntimeOptions.LoadedLibrary?.ToString()??"";
 public int Threads=Math.Clamp(Environment.ProcessorCount/2,1,6);
 public void UnloadIdle(){
    if(!modelGate.Wait(0))return;
    try{factory?.Dispose();factory=null;loaded=null;}finally{modelGate.Release();}
 }
 public bool ShortCommands;
 void EnsureModel(string path){
    if(path==loaded&&factory!=null)return;
    factory?.Dispose();factory=null;
    factory=WhisperFactory.FromPath(path);
    loaded=path;
 }
 public Task Preload(){
    var path=Model;
    return Task.Run(async ()=>{
        await modelGate.WaitAsync();
        try{if(path==Model&&File.Exists(path))EnsureModel(path);}
        finally{modelGate.Release();}
    });
 }
 string loaded;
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
 public async Task<string> Decode(byte[] bytes,string language,CancellationToken token=default){
    token.ThrowIfCancellationRequested();
    var audio=AudioPrep.Prepare(bytes);
    if(audio.Length==0)return "";
    string model=Model;
    await modelGate.WaitAsync(token);
    try{
    token.ThrowIfCancellationRequested();
    EnsureModel(model);
    token.ThrowIfCancellationRequested();
    string prompt=language switch{
        "uk"=>"Автоперегони. Піт-стоп, дозаправка, заправ, літрів, пальне, гума, шини, позиція, коло, погода. Перевірка зв’язку, як мене чути, моє ім’я, шини на заміну, тільки передні, задні, ліва, права.",
        "ru"=>"Автогонка. Пит-стоп, заправь, дозаправка, литров, топливо, резина, шины, позиция, круг, погода. Проверка связи, меня зовут, замени шину, переднюю, заднюю, левую, правую.",
        "en"=>"Race engineer, pit stop, tires, refuel, liters, position, weather, radio check, my name, tire change, front, rear, left, right.",
        _=>"iRacing."
    };
    var builder=factory.CreateBuilder().WithLanguage(language).WithPrompt(prompt).WithTemperature(0f).WithThreads(Threads);
    if(ShortCommands&&audio.Length<=16000*6){
        builder.WithAudioContextSize(512).WithTemperatureInc(0f).WithSingleSegment();
    }
    using var processor=builder.Build();
    string s="";
    await foreach(var segment in processor.ProcessAsync(audio,token))s+=segment.Text;
    return s.Trim();
    }finally{modelGate.Release();}
 }
}
