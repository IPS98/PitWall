using System.Text.RegularExpressions;

sealed class RadioContext {
    string last="";
    long until;
    public void Reset(){last="";until=0;}
    public void Set(string topic,long now){
        last=topic;until=now+30000;
    }
    public bool Fuel(long now)=>now<until&&last is "fuel" or "fuel range" or "fuel consumption" or "needed" or "enough fuel to finish" or "strategy" or "fuel saving";
    public string Follow(string clean,long now){
        if(now>=until)return "";
        if(Fuel(now)){
            if(clean is "а до фінішу" or "а до фінішу вистачить" or "доїдемо" or "а вистачить" or "на фініш вистачить" or "а до финиша" or "а до финиша хватит" or "доедем" or "а хватит" or "хватит до финиша" or "will it last" or "is that enough" or "can we make it" or "and to the finish" or "is that enough to finish")return "enough fuel to finish";
            if(clean is "а скільки додати" or "скільки бракує" or "а скільки не вистачає" or "а сколько добавить" or "сколько не хватает" or "how much more" or "how much extra")return "needed";
            if(clean is "а в колах" or "на скільки кіл" or "а в кругах" or "на сколько кругов" or "and in laps" or "how many laps")return "fuel range";
            if(clean is "а скільки економити" or "а сколько экономить" or "how much should i save")return "fuel saving";
        }
        if(last is "ahead" or "behind"){
            if(clean is "а позаду" or "а сзади" or "and behind")return "behind";
            if(clean is "а попереду" or "а впереди" or "and ahead")return "ahead";
            if(clean is "а який темп" or "а какая разница" or "and the pace" or "коли наздожене" or "когда догонит" or "when will he catch me")return last;
        }
        return "";
    }
    // Context can supply the subject, never a verb, quantity or unit.
    static readonly Regex ReservePattern=new(@"^(?:(?:тоді|тогда|then|окей|добре|хорошо|okay)[, ]+)?(?:заправ|дозаправ|долий|залий|заправь|дозаправь|долей|залей|refuel|fuel me|fill up) (?:(за планом|по плану|до фінішу|до финиша|to finish|to the finish|as planned) )?(?:із запасом на|з запасом на|с запасом на|плюс|plus|with) (одне|один|два|три|чотири|четыре|п'ять|пять|one|two|three|four|five|[1-5]) (?:extra |spare )?(?:коло|кола|кіл|круг|круга|кругов|laps?)(?: to spare)?$",RegexOptions.CultureInvariant);
    public static int Reserve(string raw,bool context){
        if(raw.Length>200||raw.Contains('?'))return 0;
        var m=ReservePattern.Match(Radio.Clean(raw));
        if(!m.Success||!context&&!m.Groups[1].Success)return 0;
        return m.Groups[2].Value is "одне"?1:SpokenNumbers.Parse(m.Groups[2].Value);
    }
    public static int Litres(int laps,double fuel,double burn,double tank,int extra){
        if(laps is <1 or >999||extra is <1 or >5||!(fuel>=0&&fuel<=tank&&tank is >0 and <=500&&burn is >0 and <500))return -1;
        double amount=Math.Ceiling(Math.Max(0,(laps+extra)*burn-fuel));
        return amount<=Math.Floor(tank-fuel)?(int)amount:-1;
    }
    static readonly Lazy<(string Text,string Key)[]> phrases=new(()=>CommandGuide.Entries
        .Where(x=>!x.Action&&!x.Key.StartsWith('@')).SelectMany(x=>x.Examples.SelectMany(a=>a).Select(s=>(Radio.Clean(s),x.Key))).ToArray());
    static bool OneEdit(string a,string b){
        if(a.Length>b.Length)(a,b)=(b,a);
        if(b.Length-a.Length>1)return false;
        int i=0;while(i<a.Length&&a[i]==b[i])i++;
        if(i==a.Length)return true;
        if(a.Length==b.Length&&i+1<a.Length&&a[i]==b[i+1]&&a[i+1]==b[i]&&a.AsSpan(i+2).SequenceEqual(b.AsSpan(i+2)))return true;
        return a.AsSpan(i+(a.Length==b.Length?1:0)).SequenceEqual(b.AsSpan(i+1));
    }
    public static string Approximate(string clean){
        if(clean.Length is <6 or >90||clean.Any(char.IsDigit)||Regex.IsMatch(clean,@"\b(?:не|нет|ні|no|not|or|или|або|заміни|замени|заправь?|долей|долий|додай|add|refuel|change|swap|skip|undo)\b"))return "";
        string result="";
        foreach(var (text,key) in phrases.Value){
            if(!OneEdit(clean,text))continue;
            if(result!=""&&result!=key)return "";
            result=key;
        }
        return result;
    }
    public static bool CanAlias(string phrase){
        var s=Radio.Clean(phrase);
        return s.Length is >=4 and <=64&&Regex.IsMatch(s,@"^[\p{L}' -]+$")&&
            !Regex.IsMatch(s,@"\b(?:ні|не|нет|без|no|not|if|чи|якщо|если|or|або|или|unless|never|don't|cancel|undo|скасуй|отмени)\b")&&
            !RaceLexicon.IsQuestion(s)&&CommandGuide.Topic(s)==""&&RaceLexicon.Ask(s)==""&&Approximate(s)==""&&
            PitPlan.Parse(s)==null&&!RaceIntent.Planned(s)&&!PitChange.Requested(s);
    }
}

record RacePulse(int Lap,double Best,double Burn,double Temp,int StintLeft,double Catch,double Pace,double Saving);
record Tip(int Kind,double Value,double Detail=0);
sealed class RaceCoach {
    RacePulse previous;
    readonly long[] next=new long[9];
    long quietUntil;
    public static bool Enabled(int mode,int mask,int kind)=>mode switch{
        0=>kind==0,1=>kind is 0 or 1 or 2 or 6,2=>kind!=8,_=>(mask&(1<<kind))!=0
    };
    public Tip Update(RacePulse p,long now,int mode,int mask,bool free){
        var old=previous;
        if(old==null||p.Lap<old.Lap){previous=p;return null;}
        if(p.Lap==old.Lap)return null;
        previous=p;
        if(!free||now<quietUntil)return null;
        bool Can(int k)=>Enabled(mode,mask,k)&&now>=next[k];
        Tip Pick(int k,double v,double detail=0){
            quietUntil=now+12000;next[k]=now+(k is 1 or 2?90000:45000);return new(k,v,detail);
        }
        if(p.StintLeft is 1 or 3&&Can(6))return Pick(6,p.StintLeft);
        if(p.Catch is >0 and <=5&&Can(1))return Pick(1,Math.Ceiling(p.Catch),p.Pace);
        if(p.Pace is >=.25 and <30&&Can(2))return Pick(2,p.Pace);
        if(p.Best>0&&old.Best>p.Best+.005&&Can(3))return Pick(3,old.Best-p.Best);
        if(old.Burn>0&&p.Burn>=old.Burn*1.05&&Can(4))return Pick(4,100*(p.Burn/old.Burn-1));
        if(Math.Abs(p.Temp-old.Temp)>=2&&Can(5))return Pick(5,p.Temp-old.Temp);
        if(p.Saving is >0 and <2&&Can(7))return Pick(7,Math.Ceiling(p.Saving*1000));
        return null;
    }
}
