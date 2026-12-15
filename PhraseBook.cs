using System.Text.RegularExpressions;

static class PhraseBook {
 // Only remove known context phrases. All action and target words must still parse.
 public static Order ExtendedOrder(string raw){
    if(string.IsNullOrWhiteSpace(raw)||raw.Length>300||raw.Contains('?'))return null;
    var s=Radio.Clean(raw);
    if(Regex.IsMatch(s,@"\b(?:не|ні|нет|без|крім|кроме|або|или|якщо|если|чи|ли|скільки|сколько|можна|можно|not|no|or|if|except|instead|should|can|would|could|don't)\b"))return null;
    s=Regex.Replace(s,@"\b(?:коли (?:я |ми )?(?:заїду|заїдемо|буду) (?:в|у|на) (?:боксах|бокси|піт|піті)|когда (?:я |мы )?(?:заеду|заедем|буду) (?:в|на) (?:боксы|боксах|пит|пите)|when (?:i|we) (?:come in|pit)|during (?:my |the )?next stop|при (?:наступному|следующем) (?:заїзді|заезде) (?:в|у) (?:бокси|боксы))\b[, ]*"," ");
    bool request=Regex.IsMatch(s,@"^(?:я )?хочу,? (?:щоб ти|чтобы ты) ");
    s=Regex.Replace(s,@"^(я )?хочу, ","$1хочу ");
    s=Regex.Replace(s,@"\b(?:хочу щоб ти|я хочу щоб ти|хочу чтобы ты|я хочу чтобы ты|i want you to|i need you to|мені потрібно|мне нужно|потрібно буде|нужно будет|треба буде|this time|цього разу|в этот раз|для мене|для меня|for me|у бак|в бак|into the tank)\b"," ");
    if(request)s=Regex.Replace(s,@"\b(?:поміняв|замінив|поменял|заменил)\b","заміни");
    if(request)s=Regex.Replace(s,@"\b(?:залив|долив|додав|долил|залил|добавил)\b","залий");
    s=Regex.Replace(s,@"\s+"," ").Trim(' ',',');
    var order=PitPlan.Parse(s);
    if(order?.Mode==2&&Radio.HasLitres(s))return order;
    return order?.Plan is {Mask:>0} p&&p==new PitPlan(p.Mask)?order:null;
 }
}
