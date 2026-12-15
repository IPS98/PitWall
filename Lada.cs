using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using NAudio.Wave;
static class Lada {
 const string Model="uk_UA-ukrainian_tts-medium.onnx";
 const string Root="https://huggingface.co/rhasspy/piper-voices/resolve/main/uk/uk_UA/ukrainian_tts/medium/";
 const string Hash="7920419ac5f6fd8b6450520f24b52ed5a319cb53dd018fbcd71c9e079cbac84f";
 static string FilePath=>Path.Combine(Voice.Folder,Model);
 public static bool Ready=>File.Exists(FilePath);
 static readonly SemaphoreSlim gate=new(1);
 static InferenceSession session;
 public static async Task Install(){
    Directory.CreateDirectory(Voice.Folder);
    string tmp=FilePath+Guid.NewGuid()+".part";
    try{
        using var http=new HttpClient{Timeout=TimeSpan.FromMinutes(10)};
        using var response=await http.GetStreamAsync(Root+Model);
        using(var f=File.Create(tmp)){
            await response.CopyToAsync(f);f.Position=0;
            if(Convert.ToHexString(await SHA256.HashDataAsync(f)).ToLowerInvariant()!=Hash)throw new IOException("Voice checksum failed");
        }
        File.Move(tmp,FilePath,true);
    }finally{File.Delete(tmp);}
 }
 static readonly string[] ones="нуль один два три чотири п'ять шість сім вісім дев'ять десять одинадцять дванадцять тринадцять чотирнадцять п'ятнадцять шістнадцять сімнадцять вісімнадцять дев'ятнадцять".Split();
 static readonly string[] tens="нуль десять двадцять тридцять сорок п'ятдесят шістдесят сімдесят вісімдесят дев'яносто".Split();
 static readonly string[] hundreds="нуль сто двісті триста чотириста п'ятсот шістсот сімсот вісімсот дев'ятсот".Split();
 static string Number(string digits){
    if(digits.Length>3||digits.Length>1&&digits.StartsWith('0'))return string.Join(" ",digits.Select(c=>ones[c-'0']));
    int n=int.Parse(digits);
    if(n<20)return ones[n];
    int unit=n>=100?100:10;
    return (unit==100?hundreds:tens)[n/unit]+(n%unit==0?"":" "+Number((n%unit).ToString()));
 }
 static long[] Input(string text){
    const string alphabet="_^$ !',-.:;?абвгґдеєжзиіїйклмнопрстуфхцчшщьюя\u0301\u0306\u0308—";
    text=Regex.Replace(text.ToLowerInvariant().Replace('’','\'').Replace("f9","еф дев'ять").Replace("%"," відсотків").Replace(" л "," літрів "),@"([0-9]+)(?:[.,]([0-9]+))?",m=>Number(m.Groups[1].Value)+(m.Groups[2].Success?" і "+Number(m.Groups[2].Value):""));
    // Mark word stress for the text-based Ukrainian model, including expanded digits.
    text=Regex.Replace(text,@"\bдвадцять\b","два́дцять");
    text=Regex.Replace(text,@"\bлітрів\b","лі́трів");
    text=Regex.Replace(text,@"\b(моє|ім'я|чути|мене|шини|заміну|тільки|передні|задні|праве|ліве)\b",m=>m.Value switch{
        "моє"=>"моє́","ім'я"=>"ім'я́","чути"=>"чу́ти","мене"=>"мене́","шини"=>"ши́ни","заміну"=>"замі́ну",
        "тільки"=>"ті́льки","передні"=>"пере́дні","задні"=>"за́дні","праве"=>"пра́ве","ліве"=>"лі́ве",_=>m.Value});
    List<long> ids=[1,0];
    foreach(char c in text.Take(360)){
        int token=alphabet.IndexOf(c);
        if(token<3)continue;
        ids.Add(token);ids.Add(0);
    }
    ids.Add(2);return ids.ToArray();
 }
 public static async Task Synthesize(string text,string file,int speaker){
    await gate.WaitAsync();
    try{await Task.Run(()=>{
        if(session==null){
            using var config=new SessionOptions{IntraOpNumThreads=2,InterOpNumThreads=1};
            session=new InferenceSession(FilePath,config);
        }
        var ids=Input(text);
        var input=new[]{
            NamedOnnxValue.CreateFromTensor("input",new DenseTensor<long>(ids,new int[]{1,ids.Length})),
            NamedOnnxValue.CreateFromTensor("input_lengths",new DenseTensor<long>(new long[]{ids.Length},new int[]{1})),
            NamedOnnxValue.CreateFromTensor("scales",new DenseTensor<float>(new float[]{.5f,1f/Playback.Rate,.25f},new int[]{3})),
            NamedOnnxValue.CreateFromTensor("sid",new DenseTensor<long>(new long[]{speaker},new int[]{1}))
        };
        using var result=session.Run(input);
        var samples=result.First().AsTensor<float>().ToArray();
        float gain=.9f/Math.Max(.001f,samples.Max(x=>Math.Abs(x)));
        for(int i=0;i<samples.Length;i++)samples[i]*=gain;
        using var output=new WaveFileWriter(file,new WaveFormat(22050,16,1));
        output.WriteSamples(samples,0,samples.Length);
    });}finally{gate.Release();}
 }
 public static async Task Speak(string text,int speaker){
    int id=Playback.Interrupt();
    string file=Path.Combine(Voice.Folder,Guid.NewGuid()+".wav");
    try{await Synthesize(text,file,speaker);await Playback.Play(file,id);}
    finally{File.Delete(file);}
 }
}
