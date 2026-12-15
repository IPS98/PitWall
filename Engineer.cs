using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
class Engineer {
 static readonly HttpClient Shared=new(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(45)};
 readonly HttpClient http;
 public Engineer(HttpClient client=null)=>http=client??Shared;
 readonly List<object> history=new();
 public async Task<string> Ask(string model,string question,string context,string language,string style){
    if(!Regex.IsMatch(model,@"^[a-zA-Z0-9_.:-]+$")||model.Contains("cloud",StringComparison.OrdinalIgnoreCase))throw new Exception("Use a local model tag");
    var system=new{role="system",content=$"You are a {style} race engineer. Reply in {language} in up to two short sentences. Read-only advice. Never claim to change anything. Use only the supplied current telemetry for facts. Missing values are unknown. {context}"};
    var query=new{role="user",content=question};
    object[] messages=[system,..history.TakeLast(6),query];
    using var response=await http.PostAsJsonAsync("http://127.0.0.1:11434/api/chat",new{model,messages,stream=false,think=false,options=new{num_predict=140,temperature=.2}});
    response.EnsureSuccessStatusCode();
    using var doc=JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    string answer=doc.RootElement.GetProperty("message").GetProperty("content").GetString()?.Trim();
    if(string.IsNullOrEmpty(answer))throw new Exception("No reply");
    history.Add(query);history.Add(new{role="assistant",content=answer});
    if(history.Count>6)history.RemoveRange(0,2);
    return answer;
 }
}
static class Wheel {
 [StructLayout(LayoutKind.Sequential)]
 struct Info {public uint size,flags,x,y,z,r,u,v,buttons,number,pov,a,b;}
 [DllImport("winmm.dll")]static extern uint joyGetPosEx(uint id,ref Info info);
 public static uint Buttons(int device){
    if(device<0)return 0;
    Info v=new(){size=(uint)Marshal.SizeOf<Info>(),flags=128};
    return joyGetPosEx((uint)device,ref v)==0?v.buttons:0;
 }
}
