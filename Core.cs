using System.Text.RegularExpressions;
record Order(int Mode,int Liters=0,PitPlan Plan=null);
static class Radio {
 public static string Clean(string s)=>Regex.Replace(s.ToLowerInvariant().Trim().TrimEnd('.','!','?').Replace('’','\''),@"\s+"," ");
 // Tolerate a clipped initial vowel only for read-only questions.
 public static bool Savings(string phrase)=>Regex.IsMatch(Clean(phrase),
    @"\b(?:[еэєи]?коном(?:і[яюї]|и[яюи]|ити|ить|лю|ь|итися|и|имо)?|[зс][еэ]коном\p{L}*|заощад\p{L}*|зберегти пальне|save (?:on )?(?:fuel|gas)|fuel sav(?:ing|ings|er)|fuel economy|how much (?:fuel )?(?:do i )?(?:need to |should i )?save)\b");
 public static bool HasLitres(string text)=>Regex.IsMatch(Clean(text),@"(?:\s|(?<=\d))(?:л|l|liters?|litres?|літів|л[іи]тр(?:и|а|ів|ов)?)(?:\s|,|$)");
 public static Order Parse(string s){
    if(s.TrimEnd().EndsWith('?'))return null;
    s=Regex.Replace(Clean(s),@"^(?:please|будь ласка|пожалуйста),? |,? (?:please|будь ласка|пожалуйста)$","");
    s=Regex.Replace(s,@"^(?:на наступному піті|на следующем пит стопе|on the next stop),? ","");
    s=Regex.Replace(s,@"^(?:до ?запр[ао]вка),? ","дозаправка ");
    s=Regex.Replace(s,@"^(заправь|заправ|залей|долей|додай|долий|залий|добавь|заправка|дозаправка|refuel|add), ","$1 ");
    s=Regex.Replace(s,@"^(?:пітвол|питвол|pitwall)[, ]+","");
    if(s is "не міня гуму" or "не меняй резина" or "резину не менять" or "не менять резину" or "не менять шины" or "не меняй шины" or "без замены резины" or "без резины" or "без зміни шин" or "гуму не міняй" or "не змінюй шини" or "без заміни шин" or "без заміни гуми" or "неміняй гуму" or "безаміни гуми" or "не міняй шини" or "no tires" or "no tyres" or "don't change tires" or "do not change tires" or "без гуми" or "не міняй гуму" or "не змінюй гуму" or "не замінюй гуму" or "не меняй резину" or "без замены шин")return new(7);
    if(s is "no fuel" or "скасуй заправку" or "без дозаправки" or "отмени заправку" or "не заправляй" or "скасуй дозаправку" or "отмени дозаправку")return new(11);
    if(s is "clear all" or "скасуй усе" or "скасуй все" or "отмени всё" or "отмени все")return new(0);
    var m=Regex.Match(s,@"^(?:заправка|заправить|дозаправить|долей|заправься|дозаправка|дозаправ|заправ|заправити|долий|додай|залий|заправь|дозаправь|добавь|залей|add|fuel|refuel) (?:мені |мне )?(?:ще |ещё |еще )?(.+)$");
    if(!m.Success)return null;
    string number=m.Groups[1].Value;
    number=Regex.Replace(number,@" (?:пального|палива|топлива|бензина|бензину|of fuel)$","");
    number=Regex.Replace(number,@"(?: |(?<=\d))(?:л|l|liters?|litres?|літів|л[іи]тр(?:и|а|ів|ов)?)$","");
    int n=SpokenNumbers.Parse(number);
    return n is >0 and <=999?new(2,n):null;
 }
 public static bool Verified(Order o,int flags,double amount)=> flags>=0 && (o.Mode switch{
    7=>(flags&15)==0,11=>(flags&16)==0,0=>(flags&127)==0,2=>(flags&16)!=0 && Math.Abs(amount-o.Liters)<.1,_=>false});
}
class Stint {
 public List<double> Burns=new();
 int lap=-1; double first,prev; bool bad=true;
 public void Track(int current,double fuel,bool pit){
    if(current<0||fuel<0)return;
    if(pit || fuel>prev+.05)bad=true;
    if(lap!=current){
        var use=first-fuel;
        if(!bad && current==lap+1 && use>.01){Burns.Add(use);if(Burns.Count>10)Burns.RemoveAt(0);}
        first=fuel;lap=current;bad=pit||prev==0;
    }
    prev=fuel;
 }
 public double Avg(int n)=>Burns.Count==0?double.NaN:Burns.TakeLast(n).Average();
 public double Need(int laps,double fuel)=>Math.Max(0,Math.Ceiling((laps+1)*Avg(5)-fuel));
}
