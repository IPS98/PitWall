using System.Text.RegularExpressions;

public partial class PitWindow {
 // Normalize conversational phrases only. Never loosen pit request matching.
 static string ConversationText(string raw){
    var s=Regex.Replace(raw.Trim().Normalize(),@"[‘’ʼ`´′]","'");
    s=Regex.Replace(s,@"\s+"," ");
    s=Regex.Replace(s,@"(?i)\b([іи])м\s*[' ]\s*я\b","$1м'я");
    s=Regex.Replace(s,@"(?i)^(?:(?:піт ?волл?|пит ?волл?|pit ?wall|інженере|инженер|привіт|привет|hello|hey|алло|аллоу|раз два три|раз два|один два три|раз, два, три|раз, два|перевірка зв'язку|проверка связи|radio check|скажи(?: мені)?|скажи мне|будь ласка|пожалуйста|please)[,!.: –—-]+)+(?=\p{L})","");
    return Regex.Replace(s,@"(?i),? (?:будь ласка|пожалуйста|please)(?=[.!?]*$)","").Trim();
 }
 static bool RadioCheck(string text){
    var s=Radio.Clean(ConversationText(text));
    // A short radio check is read-only, so tolerate phonetic variants and filler words.
    if(Regex.IsMatch(s,@"^(?:як|й[ао]к|як ти) *м[еаоє]н[еія] *(?:чути|чуті|чутно|чуєш)$"))return true;
    var parts=Regex.Split(s,@"[ ,.!?]+");
    if(parts.Length<=12&&parts.Any(w=>w is "чути" or "чутно" or "чуєш" or "чуєте" or "чуті" or "слышно" or "слышишь" or "слышите" or "hear" or "copy")&&
       parts.All(w=>w is "а" or "ну" or "і" or "раз" or "два" or "три" or "зараз" or "мене" or "мане" or "меня" or "мєня" or "ти" or "ви" or "як" or "йок" or "якось" or "я" or "чи" or "там" or "тут" or "добре" or "чітко" or "нормально" or "чути" or "чуті" or "чутно" or "чуєш" or "чуєте" or "мені" or "как" or "хорошо" or "сейчас" or "ты" or "вы" or "ли" or "слышно" or "слышишь" or "слышите" or "по" or "рації" or "рации" or "радіо" or "радио" or "can" or "do" or "you" or "hear" or "copy" or "me" or "loud" or "and" or "clear" or "now" or "okay" or "how" or "well" or "clearly"))return true;
    return Regex.IsMatch(s,@"^(?:(?:як|як добре|наскільки добре|як ти|як ви|чи|чи добре|ти|ви|добре|нормально)? ?(?:мене |меня |мєня )?(?:чути|чутно|чуєш|чуєте|слышно|слышишь|слышите)(?: мене| меня)?(?: добре| нормально| зараз)?|(?:как|как хорошо|насколько хорошо|как ты|как вы|ты|вы|хорошо|нормально) (?:меня |мене )?(?:слышно|слышишь|слышите|чути)(?: меня)?(?: хорошо| нормально)?|перевірка (?:радіо|зв'?язку|мікрофона)|проверка (?:радио|связи|микрофона)|ти на зв'?язку|ты на связи|radio check|mic check|sound check|do you copy|(?:how (?:well )?(?:can|do)|can|do) you hear me(?: now| clearly| okay)?|are you there)$");
 }
 static bool IsNameQuery(string text)=>Radio.Clean(ConversationText(text)) is "who am i" or "my name" or "what is my name" or "what's my name" or "моє ім'я" or "моє імя" or "яке моє ім'я" or "яке моє імя" or "як мене звати" or "як мене зовуть" or "хто я" or "как меня зовут" or "моё имя" or "мое имя" or "как моё имя" or "как мое имя";
 string VoiceName(string text){
    string name=IntroducedName(text);
    if(name==null||profiles.ContainsKey(name))return name;
    // Restrict homophone correction to the name slot in spoken introductions.
    // An explicitly saved spelling always wins.
    return name.ToLowerInvariant() switch{"воно"=>"Вано",_=>name};
 }
 static string IntroducedName(string text){
    var s=ConversationText(text).TrimEnd('.','!','…');
    var m=Regex.Match(s,@"(?i)^(?:мене (?:звати|зовуть|зовут|кличуть)|меня (?:зовут|зовуть)|(?:називай|клич|зви) мене|(?:называй|зови) меня|my name is|call me|м[оу][єеё] [іи]м'?я|(?:запам'ятай|запомни),? (?:м[оу][єеё] [іи]м'?я|мене звати|меня зовут))(?: *[,:–—.-] *| +)(?:це |это )?(.+)$");
    if(!m.Success)return null;
    var name=m.Groups[1].Value.Trim().Trim('«','»','"');
    if(!ValidName(name)||RadioCheck(name)||PitPlan.Parse(name)!=null||PitChange.Requested(name)||
       Regex.IsMatch(name,@"(?i)\b(?:не|ні|нет|як|как|яке|заміни|заправь?|додай|і|та|и|and|not|add|change|будь|ласка|please)\b"))return null;
    return char.ToUpperInvariant(name[0])+name[1..];
 }
}
