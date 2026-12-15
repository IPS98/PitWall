using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using NAudio.Wave;
using Microsoft.Win32;
public partial class PitWindow {
 bool calibrating;
 record Preferences(int Output,int Threshold,bool Filter,string Speaker,string Loss,string Capacity,bool Follow,bool Small=false,int ModelIndex=-1,bool Cues=true,bool Fast=false,bool Cpu=false,string[] Speakers=null,int InputLanguage=0,int ReplyLanguage=0);
 readonly string[] speakers=new string[3];
 int listedLanguage=-1;
 void RememberSpeaker(){
    if(listedLanguage>=0&&Voices.SelectedItem is string name)speakers[listedLanguage]=name;
 }
 string prefs=>Path.Combine(Voice.Folder,"garage.json");
 void Garage(){
    Recognition.ItemsSource=Voice.Names.Select((name,i)=>$"{name} • {Voice.Sizes[i]} MB").ToArray();
    Recognition.SelectedIndex=0;
    Recognition.SelectionChanged+=(_,_)=>{
        Voice.Choice=Math.Max(0,Recognition.SelectedIndex);revision++;
        if(ambient&&recording){revision++;voice.Stop();}
        if(!installing)ModelState();
        if(started)WarmVoice();
    };
    Outputs.Items.Add("Windows default");
    try{for(int i=0;i<WaveOut.DeviceCount;i++)Outputs.Items.Add(WaveOut.GetCapabilities(i).ProductName);}catch{}
    Outputs.SelectedIndex=0;
    Voices.SelectionChanged+=(_,_)=>VoiceButton();VoiceList();
    OutputLang.SelectionChanged+=(_,_)=>VoiceList();

    try{
        if(File.Exists(prefs)){
            var p=JsonSerializer.Deserialize<Preferences>(File.ReadAllText(prefs));
            Recognition.SelectedIndex=p.ModelIndex is >=0 and <=2?p.ModelIndex:p.Small?1:0;
            Outputs.SelectedIndex=Math.Clamp(p.Output,0,Outputs.Items.Count-1);
            voice.Threshold=Math.Clamp(p.Threshold,300,16000);RadioEffect.IsChecked=p.Filter;PttSound.IsChecked=p.Cues;ShortCommands.IsChecked=p.Fast;CpuOnly.IsChecked=p.Cpu;
            Loss.Text=p.Loss;Capacity.Text=p.Capacity;FollowDriver.IsChecked=p.Follow;
            if(!profiles.ContainsKey(Driver.Text.Trim())){
                InputLang.SelectedIndex=Math.Clamp(p.InputLanguage,0,3);
                OutputLang.SelectedIndex=Math.Clamp(p.ReplyLanguage,0,2);
            }
            if(p.Speakers is {Length:3})Array.Copy(p.Speakers,speakers,3);
            var selected=speakers[listedLanguage]??p.Speaker;
            if(selected!=null&&Voices.Items.Contains(selected))Voices.SelectedItem=selected;
        }
    }catch(Exception ex){Status.Text=ex.Message;}
    if(!Voice.Ready)Recognition.SelectedIndex=new[]{1,2,0}.FirstOrDefault(Voice.Installed,1);
    Noise.Text="Threshold "+voice.Threshold;
    Closed+=(_,_)=>{peer?.Dispose();download?.Cancel();};
 }
 void VoiceList(){
    if(OutputLang.SelectedIndex is <0 or >2)return;
    RememberSpeaker();
    listedLanguage=OutputLang.SelectedIndex;
    Voices.Items.Clear();
    if(OutputLang.SelectedIndex==0)foreach(var item in new[]{"Лада","Микита","Тетяна"})Voices.Items.Add(item);
    foreach(var pack in SpeechPack.All.Where(x=>x.Code.StartsWith(new[]{"uk_","en_","ru_"}[OutputLang.SelectedIndex])))Voices.Items.Add(pack.Name);
    Voices.Items.Add("Windows SAPI");
    try{
        dynamic v=Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice"));
        dynamic list=v.GetVoices("Language="+new[]{"422","409","419"}[OutputLang.SelectedIndex],"");
        for(int i=0;i<list.Count;i++)Voices.Items.Add(list.Item(i).GetDescription());
    }catch{}
    Voices.SelectedIndex=0;
    if((SelectedPack is {Ready:false}||OutputLang.SelectedIndex==0&&!Lada.Ready) && SpeechPack.All.FirstOrDefault(p=>p.Ready&&Voices.Items.Contains(p.Name)) is SpeechPack available)Voices.SelectedItem=available.Name;
    if(speakers[listedLanguage] is string saved&&Voices.Items.Contains(saved))Voices.SelectedItem=saved;
    VoiceButton();
 }
 async void Calibrate(object sender,RoutedEventArgs e){
    if(busy||calibrating){Noise.Text="Select push to talk and wait";return;}
    calibrating=true;
    try{
        Playback.Interrupt();voice.Peak=0;Noise.Text="Listening… stay quiet";
        var recordingTask=voice.Start(Devices.SelectedIndex-1);
        await Task.Delay(3000);voice.Stop();await recordingTask.WaitAsync(TimeSpan.FromSeconds(2));
        voice.Threshold=Math.Clamp(voice.Peak*2,350,16000);Noise.Text="Threshold "+voice.Threshold;
    }catch(Exception ex){Noise.Text=ex.Message;}finally{voice.Release();calibrating=false;}
 }
 static readonly HttpClient local=new(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false}){BaseAddress=new Uri("http://127.0.0.1:11434/"),Timeout=TimeSpan.FromMinutes(45)};
 CancellationTokenSource download;
 void OllamaSite(object sender,RoutedEventArgs e){
    try{Process.Start(new ProcessStartInfo("https://ollama.com/download/windows"){UseShellExecute=true});}catch(Exception ex){ModelInfo.Text=ex.Message;}
 }
 async void Models(object sender,RoutedEventArgs e){
    try{
        using var token=new CancellationTokenSource(5000);
        var doc=await local.GetFromJsonAsync<JsonElement>("api/tags",token.Token);
        var list=doc.GetProperty("models").EnumerateArray().Select(m=>m.GetProperty("name").GetString()).ToArray();
        bool found=list.Any(m=>string.Equals(m,Model.Text.Trim(),StringComparison.OrdinalIgnoreCase)||m==Model.Text.Trim()+":latest");
        if(download==null)ModelInfo.Text=(found?U("✓ Модель готова. Повторне завантаження не потрібне.","✓ Model ready. No download needed.","✓ Модель готова. Повторно скачивать не нужно."):U("Ollama працює. Завантаж вибрану модель.","Ollama is running. Download the selected model.","Ollama работает. Скачай выбранную модель."))+"  "+string.Join(", ",list);
    }catch(Exception){if(download==null)ModelInfo.Text=U("Ollama не запущена. Основні команди доступні.","Ollama offline. Core commands are available.","Ollama не запущена. Основные команды доступны.");}
 }
 async void Pull(object sender,RoutedEventArgs e){
    if(download!=null)return;
    if(!Regex.IsMatch(Model.Text,@"^[a-zA-Z0-9_.:-]+$")||Model.Text.Contains("cloud",StringComparison.OrdinalIgnoreCase)){ModelInfo.Text="Use a local model tag";return;}
    download=new();var token=download.Token;
    try{
        ModelInfo.Text="Connecting to Ollama…";
        using var request=new HttpRequestMessage(HttpMethod.Post,"api/pull"){Content=JsonContent.Create(new{model=Model.Text,stream=true})};
        using var response=await local.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token);
        response.EnsureSuccessStatusCode();
        using var reader=new StreamReader(await response.Content.ReadAsStreamAsync(token));
        while(await reader.ReadLineAsync(token) is string line){
            var row=JsonSerializer.Deserialize<JsonElement>(line);
            if(row.TryGetProperty("error",out var error))throw new IOException(error.GetString());
            ModelInfo.Text=row.GetProperty("status").GetString();
            if(row.TryGetProperty("total",out var total)&&row.TryGetProperty("completed",out var done))ModelInfo.Text+=$"  {done.GetDouble()/total.GetDouble():P0}";
        }
        Models(null,null);
    }catch(OperationCanceledException){ModelInfo.Text="Download request cancelled";}catch(Exception ex){ModelInfo.Text=ex.Message;}finally{download.Dispose();download=null;}
 }
 void CancelDownload(object sender,RoutedEventArgs e)=>download?.Cancel();
 Peer peer;
 TeamPacket incoming;
 string senderId=Guid.NewGuid().ToString("N");
 long sendAt;
 DateTime received;
 List<LapRow> recent=new();
 void ConnectPeer(object sender,RoutedEventArgs e){
    try{
        if(peer!=null){peer.Dispose();peer=null;incoming=null;Link.Content="Connect peer";PeerState.Text="Disconnected";return;}
        if(string.IsNullOrWhiteSpace(Team.Text)||string.IsNullOrWhiteSpace(EventName.Text))throw new Exception("Enter team and event first");
        var ip=IPAddress.Parse(Address.Text);var b=ip.GetAddressBytes();
        if(b.Length!=4||!(b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1] is >=16 and <=31||b[0]==100&&b[1] is >=64 and <=127))throw new Exception("Use a private LAN / VPN IPv4 address");
        peer=new Peer(47851,new IPEndPoint(ip,47851),Secret.Password);
        Secret.Clear();Link.Content="Disconnect";PeerState.Text="Waiting for peer…";received=DateTime.MinValue;
    }catch(Exception ex){PeerState.Text=ex.Message;}
 }
 void CopyOrder(object sender,RoutedEventArgs e){
    if(incoming!=null&&(DateTime.UtcNow-received).TotalSeconds<15&&incoming.Team==Team.Text.Trim()&&incoming.Event==EventName.Text.Trim())Roster.Text=string.Join(", ",incoming.Order);
 }
 void Network(){
    if(peer==null||Now<sendAt)return;
    sendAt=Now+2000;
    try{
        string team=Team.Text.Trim(),ev=EventName.Text.Trim();
        var packet=new TeamPacket(senderId,team,ev,Driver.Text,(int)D("LapCompleted"),double.IsFinite(D("FuelLevel"))?D("FuelLevel"):null,Names().Take(64).ToArray(),recent.Where(x=>x.Team==team&&x.Event==ev).TakeLast(10).ToArray(),DateTime.UtcNow){Demo=demo};
        peer.Send(packet);
        var p=peer.Receive();
        if(p!=null&&p.Sender!=senderId&&p.Team==team&&p.Event==ev&&p.Utc>received){
            incoming=p;received=p.Utc;
            PeerState.Text=$"{(p.Demo?"DEMO":"LIVE")} • {p.Driver}  /  lap {p.Lap}  /  {p.Fuel:F1} L  /  "+string.Join(" → ",p.Order);
            foreach(var lap in p.History.Where(x=>x!=null&&x.Team==team&&x.Event==ev&&x.Seconds>0&&x.Driver!=null&&Guid.TryParse(x.Id,out _))){
                if(!known.Add(lap.Id))continue;
                var file=Path.Combine(Voice.Folder,"laps","pitwall-peer.jsonl");
                History.Append(file,lap);
            }
        }else if((DateTime.UtcNow-received).TotalSeconds>12)PeerState.Text="Waiting • check address, phrase, clock, team and event";
    }catch(Exception ex){PeerState.Text=ex.Message;}
 }
 HashSet<string> known=new();
}
