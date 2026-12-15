using System.Text.RegularExpressions;

static class Spoken {
 public static bool SafeAdvice(string s)=>!string.IsNullOrWhiteSpace(s)&&s.Length<=220
    &&!Regex.IsMatch(s,@"[^\p{L}\p{M}\d\s.,!?%°'’–—-]|[.,!?%°’'–—-]{3}|\b(?:NaN|Infinity)\b|\d{6,}",RegexOptions.IgnoreCase)
    &&!Regex.IsMatch(s,@"\b(?:кіл|кола|кругов|круга|laps)\s+(?:на|for)\s+\d+\s+(?:кола|кіл|круг|lap)",RegexOptions.IgnoreCase);
 public static string Clean(string s,int lang){
    string Pick(string uk,string en,string ru)=>lang==0?uk:lang==2?ru:en;
    s=Regex.Replace(s.Normalize(),@"https?://\S+|<[^>]*>|\b(?:NaN|Infinity)\b"," ",RegexOptions.IgnoreCase);
    s=Regex.Replace(s,@"(?<!\w)-(?=\d)",Pick(" мінус "," minus "," минус "));
    s=Regex.Replace(s,@"(?<=\d)\s*[лL]\b",Pick(" літрів"," liters"," литров"));
    s=s.Replace("°C","°").Replace("°",Pick(" градусів"," degrees"," градусов")).Replace("%",Pick(" відсотків"," percent"," процентов"));
    s=Regex.Replace(s,@"(?<=\d)[.,]0+\b","");
    s=Regex.Replace(s,@"(?<=\d)[.,]5\b",Pick(" з половиною"," and a half"," с половиной"));
    s=Regex.Replace(s,@"(?<=\d)[.,](\d+)",m=>{
        var digits=m.Groups[1].Value;
        if(lang==0&&digits.Length==1)return " і "+new[]{"нуль","одна","дві","три","чотири","п’ять","шість","сім","вісім","дев’ять"}[digits[0]-'0']+(digits=="1"?" десята":" десятих");
        return Pick(" крапка "," point "," точка ")+string.Join(" ",digits.ToCharArray());
    });
    s=Regex.Replace(s,@"[^\p{L}\p{M}\d\s.,!?'’-]"," ");
    s=Regex.Replace(s,@"(?:[.,!?'’-]\s*){2,}",", ");
    s=Regex.Replace(s,@"\s+"," ").Trim(' ',',','-');
    return Regex.IsMatch(s,@"[\p{L}\d]")?s:"";
 }
}
