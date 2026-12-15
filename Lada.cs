using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Media;
static class Lada {
 const string Model="uk_UA-lada-medium.onnx";
 const string Root="https://huggingface.co/rhasspy/piper-voices/resolve/main/uk/uk_UA/lada/medium/";
 static string Home=>Path.Combine(Voice.Folder,"Lada","piper");
 static string Exe=>Path.Combine(Home,"piper.exe");
 public static bool Ready=>File.Exists(Exe)&&File.Exists(Path.Combine(Home,Model))&&File.Exists(Path.Combine(Home,Model+".json"));
 static async Task Fetch(string url,string path,string hash){
    using var http=new HttpClient{Timeout=TimeSpan.FromMinutes(10)};
    using var response=await http.GetStreamAsync(url);
    using var f=File.Create(path);
    await response.CopyToAsync(f);f.Position=0;
    if(!Convert.ToHexString(await SHA256.HashDataAsync(f)).Equals(hash,StringComparison.OrdinalIgnoreCase))throw new IOException("SHA-256 mismatch. Voice package not installed.");
 }
 public static async Task Install(){
    var stage=Directory.CreateDirectory(Path.Combine(Voice.Folder,Guid.NewGuid().ToString("N")));
    try{
        string zip=Path.Combine(stage.FullName,"engine.zip");
        await Fetch("https://github.com/rhasspy/piper/releases/download/2023.11.14-2/piper_windows_amd64.zip",zip,"f3c58906402b24f3a96d92145f58acba6d86c9b5db896d207f78dc80811efcea");
        await Task.Run(()=>ZipFile.ExtractToDirectory(zip,stage.FullName));
        File.Delete(zip);
        string model=Path.Combine(stage.FullName,"piper",Model);
        await Fetch(Root+Model,model,"12a880820fa1088643a46c8d483624ca7df7bdca945c3496f5f9fa4386c75317");
        await Fetch(Root+Model+".json",model+".json","75fd595669f0777880f9a0d9d6548151ffe827e799fb67a069ce50af90a1993a");
        Directory.Move(stage.FullName,Path.Combine(Voice.Folder,"Lada"));
    }finally{if(Directory.Exists(stage.FullName))Directory.Delete(stage.FullName,true);}
 }
 const string Multi="uk_UA-ukrainian_tts-medium.onnx";
 public static bool Extra=>File.Exists(Path.Combine(Home,Multi))&&File.Exists(Path.Combine(Home,Multi+".json"));
 public static async Task InstallExtra(){
    if(!Ready)await Install();
    string root=Root.Replace("/lada/","/ukrainian_tts/");
    string path=Path.Combine(Home,Multi);
    string tmp=path+Guid.NewGuid();
    try{
        await Fetch(root+Multi,tmp,"7920419ac5f6fd8b6450520f24b52ed5a319cb53dd018fbcd71c9e079cbac84f");
        await Fetch(root+Multi+".json",tmp+".json","4e96e72917ca9b94edc77d6ccfee03a73f450ba2fc1ca93c2e562bc014e5aa55");
        File.Move(tmp,path,true);File.Move(tmp+".json",path+".json",true);
    }finally{File.Delete(tmp);File.Delete(tmp+".json");}
 }
 public static async Task Synthesize(string text,string file,int speaker){
        var config=new ProcessStartInfo(Exe){WorkingDirectory=Home,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,StandardInputEncoding=new UTF8Encoding(false)};
        foreach(string a in new[]{"--model",speaker==0?Model:Multi,"--output_file",file})config.ArgumentList.Add(a);
        if(speaker>0){config.ArgumentList.Add("--speaker");config.ArgumentList.Add(speaker.ToString());}
        using var proc=Process.Start(config);
        await proc.StandardInput.WriteLineAsync(text.Replace('\n',' '));proc.StandardInput.Close();
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(20));
        try{await proc.WaitForExitAsync(timeout.Token);}catch(OperationCanceledException){proc.Kill();throw;}
        if(proc.ExitCode!=0||!File.Exists(file))throw new IOException("Piper exit "+proc.ExitCode);
 }
 public static async Task Speak(string text,int speaker){
    int id=Playback.Interrupt();
    string file=Path.Combine(Voice.Folder,Guid.NewGuid()+".wav");
    try{await Synthesize(text,file,speaker);await Playback.Play(file,id);}
    finally{File.Delete(file);}
 }
}
