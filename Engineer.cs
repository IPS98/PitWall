using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
class Engineer {
 static readonly HttpClient Shared=new(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(45)};
 readonly HttpClient http;
 public Engineer(HttpClient client=null)=>http=client??Shared;
 readonly List<object> history=new();
 public async Task<string> Ask(string model,string question,string context,string language,string style){
    if(!Regex.IsMatch(model,@"^[a-zA-Z0-9_.:-]+$")||model.Contains("cloud",StringComparison.OrdinalIgnoreCase))throw new Exception("Use a local model tag");
    var system=new{role="system",content=$"You are a {style} race engineer. Reply in {language} in up to two short sentences. Use plain spoken words. No markdown or symbols. Fuel endurance and race laps remaining are distinct. Read-only advice. Never claim to change anything. Use only the supplied current telemetry for facts. Missing values are unknown. {context}"};
    var query=new{role="user",content=question};
    object[] messages=[system,..history.TakeLast(6),query];
    using var response=await http.PostAsJsonAsync("http://127.0.0.1:11434/api/chat",new{model,messages,stream=false,think=false,options=new{num_predict=140,temperature=.2}});
    response.EnsureSuccessStatusCode();
    using var doc=JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    string answer=doc.RootElement.GetProperty("message").GetProperty("content").GetString()?.Trim();
    if(string.IsNullOrEmpty(answer))throw new Exception("No reply");
    if(!Spoken.SafeAdvice(answer))return answer;
    history.Add(query);history.Add(new{role="assistant",content=answer});
    if(history.Count>6)history.RemoveRange(0,2);
    return answer;
 }
}
