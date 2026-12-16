using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Formats.Tar;
using ICSharpCode.SharpZipLib.BZip2;
using SherpaOnnx;
record SpeechPack(string Name,string Code,string Hash,string Tier="medium-int8"){
    public static readonly SpeechPack[] All=[
       new("Ryan","en_US-ryan","376eb489d42e98cb49f0e13a633e8d88580bd247ed8aacc298a733210404f771"),
       new("Lessac","en_US-lessac","f1c6d0295cf16087b05f80fdca5b44daca5cd78e2c425d419a42ba34929805f9"),
       new("Руслан","ru_RU-ruslan","93b9f8c7b34c1420bdc253a0ce5ab1cb6b6be2e8fa26c1f3b36c6189233c3e7e"),
       new("Ирина","ru_RU-irina","b0000a509f7551a80742eed5c43b8eb03f469cb9f0a42f6feee96ce0da0ebab8"),
       new("Lessac High","en_US-lessac","8619d204c7005866fe4f420181dfa79622af6a6222389f0b0818d2af31e0db0e","high"),
       new("Ryan High","en_US-ryan","6a71edf4d308b9cb2eaeadc8d1f3c6bf96120ecb7fe52c29a2b6e139c59760ed","high"),
       new("Руслан FP32","ru_RU-ruslan","0690b1cad01f86e8db9ba988af24898bdc1af774e23cb2e46b9c730269b6fd83","medium"),
       new("Ирина FP32","ru_RU-irina","1fc0f54e5e084fe287c07909f2f6e0ba6d857864cf800e3ab80286a4e8233008","medium"),
       new("Дмитрий FP32","ru_RU-dmitri","c86d0803737de13d441923ff3b3f309482fab8d7af3ec85949942809eb9a3660","medium"),
       new("Денис FP32","ru_RU-denis","efa4c18e0b5e32b81d1b6df36b9d312831e5d545200e27848ef926a4cd930300","medium"),
       new("Микита High","uk_UA-mykyta","081d253cd246d7d4d698c6dd147b74cad498dafd213527887a3a490519138243","high"),
       new("Тетяна High","uk_UA-tetiana","1206d8447b99632badeb63d6132241f76cf551874e5254eb8836db36aed7c85c","high"),
       new("Олекса High","uk_UA-Oleksa","e5524d8d6b3685abd6daa616edae22c782b1eaa1541c0e5922183cf5f2d155b7","high")];
    bool Ukrainian=>Code.StartsWith("uk_");
    string DataDir=>Path.Combine(Ukrainian?All[0].Home:Home,"espeak-ng-data");
    public int Size=>Ukrainian?(All[0].Ready?114:135):Tier=="high"?116:Tier=="medium"?67:21;
    string Package=>"vits-piper-"+Code+"-"+Tier;
    string Home=>Path.Combine(Voice.Folder,Package);
    string Model=>Path.Combine(Home,Code+"-"+Tier.Split('-')[0]+".onnx");
    public bool Ready=>Directory.Exists(DataDir)&&File.Exists(Model)&&File.Exists(Path.Combine(Home,"tokens.txt"));
    public async Task Install(){
        if(Ready)return;
        if(Ukrainian){
            await All[0].Install();
            if(Ready)return;
        }
        var stage=Directory.CreateDirectory(Path.Combine(Voice.Folder,Guid.NewGuid().ToString("N")));
        try{
            using var http=new HttpClient{Timeout=TimeSpan.FromMinutes(8)};
            if(Ukrainian){
                var id=Code.Split('-')[1];
                var url=$"https://huggingface.co/RomanStasyshyn/uk_UA-{id.ToLowerInvariant()}-high/resolve/main/{id}.onnx";
                await using(var input=await http.GetStreamAsync(url))
                await using(var output=File.Create(Path.Combine(stage.FullName,Path.GetFileName(Model)))){
                    await input.CopyToAsync(output);output.Position=0;
                    if(!Convert.ToHexString(await SHA256.HashDataAsync(output)).Equals(Hash,StringComparison.OrdinalIgnoreCase))throw new IOException("Voice SHA-256 mismatch");
                    // ONNX ModelProto.metadata_props (field 14), short ASCII entries for Sherpa Piper.
                    foreach(var entry in new[]{"comment=piper","language=Ukrainian","voice=uk","sample_rate=22050","n_speakers=1","add_blank=1"}){
                        var parts=entry.Split('=');
                        output.WriteByte(114);output.WriteByte((byte)(entry.Length+3));
                        for(int i=0;i<2;i++){
                            output.WriteByte((byte)(10+8*i));output.WriteByte((byte)parts[i].Length);
                            output.Write(System.Text.Encoding.ASCII.GetBytes(parts[i]));
                        }
                    }
                }
                const string alphabet="\u005f\u005e\u0024\u0020\u0021\u0027\u0028\u0029\u002c\u002d\u002e\u003a\u003b\u003f\u0061\u0062\u0063\u0064\u0065\u0066\u0068\u0069\u006a\u006b\u006c\u006d\u006e\u006f\u0070\u0071\u0072\u0073\u0074\u0075\u0076\u0077\u0078\u0079\u007a\u00e6\u00e7\u00f0\u00f8\u0127\u014b\u0153\u01c0\u01c1\u01c2\u01c3\u0250\u0251\u0252\u0253\u0254\u0255\u0256\u0257\u0258\u0259\u025a\u025b\u025c\u025e\u025f\u0260\u0261\u0262\u0263\u0264\u0265\u0266\u0267\u0268\u026a\u026b\u026c\u026d\u026e\u026f\u0270\u0271\u0272\u0273\u0274\u0275\u0276\u0278\u0279\u027a\u027b\u027d\u027e\u0280\u0281\u0282\u0283\u0284\u0288\u0289\u028a\u028b\u028c\u028d\u028e\u028f\u0290\u0291\u0292\u0294\u0295\u0298\u0299\u029b\u029c\u029d\u029f\u02a1\u02a2\u02b2\u02c8\u02cc\u02d0\u02d1\u02de\u03b2\u03b8\u03c7\u1d7b\u2c71\u0030\u0031\u0032\u0033\u0034\u0035\u0036\u0037\u0038\u0039\u0327\u0303\u032a\u032f\u0329\u02b0\u02e4\u03b5\u2193\u0023\u0022\u2191\u033a\u033b";
                await File.WriteAllLinesAsync(Path.Combine(stage.FullName,"tokens.txt"),alphabet.Select((c,i)=>$"{c} {i}"));
                Directory.Move(stage.FullName,Home);return;
            }
            var data=await http.GetByteArrayAsync("https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/"+Package+".tar.bz2");
            if(!Convert.ToHexString(SHA256.HashData(data)).Equals(Hash,StringComparison.OrdinalIgnoreCase))throw new IOException("SHA-256 mismatch");
            await Task.Run(()=>{
                using var input=new BZip2InputStream(new MemoryStream(data));
                TarFile.ExtractToDirectory(input,stage.FullName,false);
                Directory.Move(Path.Combine(stage.FullName,Package),Home);
            });
        } finally{if(Directory.Exists(stage.FullName))Directory.Delete(stage.FullName,true);}
    }
    static readonly object gate=new();
    static OfflineTts engine;
    static string current;
    public Task Synthesize(string text,string path)=>Task.Run(()=>{
        lock(gate){
            if(!Ready)throw new IOException("Download the selected voice first.");
            if(current!=Package||engine==null){
                engine?.Dispose();engine=null;
                OfflineTtsConfig options=new();
                options.Model.NumThreads=2;
                options.Model.Vits.Model=Model;
                options.Model.Vits.Tokens=Path.Combine(Home,"tokens.txt");
                options.Model.Vits.DataDir=DataDir;
                engine=new OfflineTts(options);
                current=Package;
            }
            var wav=engine.Generate(text,Playback.Rate,0);
            try{if(wav.NumSamples<100||!wav.SaveToWaveFile(path))throw new IOException("Voice synthesis failed");}finally{wav.Dispose();}
        }
    });
    public static void UnloadIdle(){
        if(!System.Threading.Monitor.TryEnter(gate))return;
        try{engine?.Dispose();engine=null;current=null;}finally{System.Threading.Monitor.Exit(gate);}
    }
    public Task Speak(string text)=>Playback.Cached(Package,text,path=>Synthesize(text,path));
}
