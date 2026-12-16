using System.Text.RegularExpressions;

static class RaceIntent {
 public static bool Planned(string raw){
    if(raw.Length>240||raw.Contains('?'))return false;
    var s=Natural.Prepare(Radio.Clean(raw));
    s=Regex.Replace(s,@"\s*,\s*"," ");
    const string verb=@"(?:долейте|долийте|залейте|залийте|заправте|заправьте|top up|fill up|дозаправь|дозправь|заправь|залей|долей|добавь|заправ|дозаправ|додай|долий|залий|refuel|add fuel|fuel me)";
    const string plan=@"(?:за розрахунком|по расчету|по расчёту|за стратегією|по стратегии|за планом|по плану|согласно плану|до финиша|до фінішу|to finish|to the finish|according to plan|as planned|per plan|to the flag|to the end)";
    const string extra=@"(?:(?:плюс|\+|и ещё|и еще|і ще|plus) (?:(?:один|одне|1|one|a) )?(?:круг|коло|lap)|(?:с запасом|із запасом|з запасом) на (?:(?:один|одне|1) )?(?:круг|коло)|with (?:one|a) (?:extra|spare) lap|with a lap to spare)";
    return Regex.IsMatch(s,"^(?:"+verb+@" (?:мне |мені )?(?:(?:топливо|пальне|палива|бензин) )?"+plan+"|"+plan+" "+verb+")(?: "+extra+")?$");
 }
 public static string Topic(string text){
    var words=Regex.Split(text,@"[^\p{L}]+");
    bool Has(params string[] stems)=>words.Any(w=>stems.Any(x=>w.StartsWith(x,StringComparison.Ordinal)));
    if(Has("поврежд","пошкод","ушкодж","damage","поломк","зламан","сломано","разбит","розбит","разбил","розбив","побит","помят","зім'ят","broken","wrecked"))return "damage";
    bool pit=Has("пит","піт","бокс","pit","остановк","зупин","service","stop");
    if(pit&&Has("вые","виї","вийд","выйд","верн","поверн","окаж","опин","выез","виїж","rejoin","emerge","exit")||
        pit&&Has("после","після","after")&&Has("пози","мест","місц","где","де","каки","яки","where","place"))return "rejoin";
    if(pit&&Has("потер","втрат","loss","lose","cost"))return "loss";
    if(pit&&Has("время","час","сколько","скільки","дли","займ","трива","стоял","стояв","прост","duration","time","long")&&
       !Has("нужно","потріб","надо","зупин","остановок","пітстопів","питстопов","many","repair","ремонт","заправ","дозаправ"))return "duration";
    if(Has("сколько","скільки","насколько","скока","скильки","how","обсяг","объём","объем")&&
       (Has("дозаправ","заправ","долить","долив","долити","залить","залити","добавить","додати","refuel","add")||
        Has("топлив","бензин","пальн","палив","литр","літр","fuel","litre","liter")&&Has("надо","нуж","потріб","треба","браку","нехват","хватает","вистачає","need","short")))return "needed";
    return "";
 }
}
