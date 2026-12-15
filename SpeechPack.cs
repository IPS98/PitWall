using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Formats.Tar;
using ICSharpCode.SharpZipLib.BZip2;
using SherpaOnnx;
record SpeechPack(string Name,string Code,string Hash){
    public static readonly SpeechPack[] All=[
       new("Ryan","en_US-ryan","376eb489d42e98cb49f0e13a633e8d88580bd247ed8aacc298a733210404f771"),
       new("Lessac","en_US-lessac","f1c6d0295cf16087b05f80fdca5b44daca5cd78e2c425d419a42ba34929805f9"),
       new("Руслан","ru_RU-ruslan","93b9f8c7b34c1420bdc253a0ce5ab1cb6b6be2e8fa26c1f3b36c6189233c3e7e"),
       new("Ирина","ru_RU-irina","b0000a509f7551a80742eed5c43b8eb03f469cb9f0a42f6feee96ce0da0ebab8")];
    string Package=>"vits-piper-"+Code+"-medium-int8";
    string Home=>Path.Combine(Voice.Folder,Package);
    string Model=>Path.Combine(Home,Code+"-medium.onnx");
    public bool Ready=>File.Exists(Model)&&File.Exists(Path.Combine(Home,"tokens.txt"));
    public async Task Install(){
        if(Ready)return;
        var stage=Directory.CreateDirectory(Path.Combine(Voice.Folder,Guid.NewGuid().ToString("N")));
        try{
            using var http=new HttpClient{Timeout=TimeSpan.FromMinutes(8)};
            var data=await http.GetByteArrayAsync("https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/"+Package+".tar.bz2");
            if(!Convert.ToHexString(SHA256.HashData(data)).Equals(Hash,StringComparison.OrdinalIgnoreCase))throw new IOException("SHA-256 mismatch");
            await Task.Run(()=>{
                using var input=new BZip2InputStream(new MemoryStream(data));
                TarFile.ExtractToDirectory(input,stage.FullName,false);
                Directory.Move(Path.Combine(stage.FullName,Package),Home);
            });
        } finally{Directory.Delete(stage.FullName,true);}
    }
    static readonly object gate=new();
    static OfflineTts engine;
    static string current;
    public Task Synthesize(string text,string path)=>Task.Run(()=>{
        lock(gate){
            if(!Ready)throw new IOException("Download the selected voice first.");
            if(current!=Code||engine==null){
                engine?.Dispose();engine=null;
                OfflineTtsConfig options=new();
                options.Model.NumThreads=2;
                options.Model.Vits.Model=Model;
                options.Model.Vits.Tokens=Path.Combine(Home,"tokens.txt");
                options.Model.Vits.DataDir=Path.Combine(Home,"espeak-ng-data");
                engine=new OfflineTts(options);
                current=Code;
            }
            var wav=engine.Generate(text,Playback.Rate,0);
            try{if(wav.NumSamples<100||!wav.SaveToWaveFile(path))throw new IOException("Voice synthesis failed");}finally{wav.Dispose();}
        }
    });
    public async Task Speak(string text){
        int id=Playback.Interrupt();string path=Path.Combine(Voice.Folder,Guid.NewGuid()+".wav");
        try{await Synthesize(text,path);await Playback.Play(path,id);}finally{File.Delete(path);}
    }
}
