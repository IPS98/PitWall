using System.Text.RegularExpressions;
record PitPlan(int Mask=-1,int Fuel=-1,int Repair=-1,int Glass=-1,int Compound=-1,int Wheel=-1,int Pressure=0){
 public static readonly string[] Keys=["PitSvLFP","PitSvRFP","PitSvLRP","PitSvRRP"];
 public static readonly string[][] Wheels=[
    ["переднє ліве","переднє праве","заднє ліве","заднє праве","передні","задні","ліві","праві","всі"],
    ["front left","front right","rear left","rear right","front","rear","left","right","all"],
    ["переднее левое","переднее правое","заднее левое","заднее правое","передние","задние","левые","правые","все"]];
 public static readonly int[] Masks=[1,2,4,8,3,12,5,10,15];
 static int WheelMask(string s){
    s=Regex.Replace(s,@"^(?:тільки|лише|только|only|the) ","");
    s=Regex.Replace(s,@" (?:колесо|колеса|шини|шины|гуму|резину|tyres?|tires?|wheels?)$","");
    if(s is "всю" or "усі" or "усю" or "all four")return 15;
    foreach(var list in Wheels){
        int i=Array.IndexOf(list,s);if(i>=0)return Masks[i];
        for(int j=0;j<4;j++)if(string.Join(" ",list[j].Split().Reverse())==s)return Masks[j];
    }
    return 0;
 }
 public static Order Parse(string text){
    if(string.IsNullOrWhiteSpace(text)||text.Contains('?')||text.Length>300)return null;
    var s=CommandGuide.NormalizeOrder(Radio.Clean(text));
    const string stop=@"(?:на наступному (?:піт[ -]?стопі|піті)|на следующем пит[ -]?стопе|on the next (?:pit )?stop)";
    s=Regex.Replace(s,"^"+stop+@",? | "+stop+"$","");
    s=Regex.Replace(s,@"^(?:будь ласка|пожалуйста|please),? |,? (?:будь ласка|пожалуйста|please)$","");
    s=Regex.Replace(s,@"(?<=\d)[ -](?=літр|литр|lit[er])"," ");
    s=Regex.Replace(s,@"\b(?:кіло ?паскал(?:ів|я)|килопаскал(?:ей|я)|kilopascals?)\b","кпа");
    if(Radio.Parse(s) is Order simple)return simple;
    s=Natural.Prepare(s);
    if(s.Length==0)return null;
    if(Radio.Parse(s) is Order normalized)return normalized;
    if(Natural.Service(s) is Order flexible)return flexible;
    // Speech recognition often omits delimiters between complete instructions.
    s=Regex.Replace(s,@"(?<=\b(?:літрів|литров|liters|litres|гуму|резину|tires|колеса|шини|шины|repair|ремонт|скло|стекло|windshield)) (?=(?:заміни|поміняй|замени|поменяй|постав|не роби ремонт|без ремонту|без ремонта|не делай ремонт|очисти|заправ|додай|залей|change|add|no fast repair|clean windshield)\b)",", ");
    var plan=new PitPlan();
    var parts=Regex.Split(s,@",\s*(?:(?:і|й|та|и|and) )?| (?:і|й|та|и|and) ");
    foreach(string part in parts){
        var basic=Radio.Parse(part)??Natural.Service(part);
        if(basic?.Mode==2&&plan.Fuel<0&&Radio.HasLitres(part))plan=plan with{Fuel=basic.Liters};
        else if(basic?.Mode==11&&plan.Fuel<0)plan=plan with{Fuel=0};
        else if(basic?.Mode==7&&plan.Mask<0)plan=plan with{Mask=0};
        else if(basic?.Plan is {Mask: >0} choice&&plan.Mask<0)plan=plan with{Mask=choice.Mask};
        else if(plan.Repair<0&&part is "увімкни швидкий ремонт" or "швидкий ремонт" or "быстрый ремонт" or "включи быстрый ремонт" or "fast repair" or "enable fast repair")plan=plan with{Repair=1};
        else if(plan.Repair<0&&part is "без ремонту" or "без швидкого ремонту" or "не роби ремонт" or "вимкни швидкий ремонт" or "без ремонта" or "не делай ремонт" or "без быстрого ремонта" or "отключи быстрый ремонт" or "no fast repair" or "disable fast repair")plan=plan with{Repair=0};
        else if(plan.Glass<0&&part is "очисти лобове скло" or "очисти скло" or "протри скло" or "очисти лобовое стекло" or "очисти стекло" or "clean windshield" or "tear off")plan=plan with{Glass=1};
        else if(plan.Glass<0&&part is "не чисти скло" or "не чисти стекло" or "no tear off")plan=plan with{Glass=0};
        else{
            string tire=Regex.Replace(part,@"^(?:заміни|поміняй|постав|замени|поменяй|поставь|change|replace|fit|switch to) ","");
            if(plan.Compound<0&&plan.Mask<0&&tire is "дощові" or "дощові шини" or "дощову гуму" or "дождевые шины" or "дождевые" or "дождевую резину" or "wets" or "wet tires" or "wet tyres")
                plan=plan with{Compound=1,Mask=15};
            else if(plan.Compound<0&&plan.Mask<0&&tire is "сліки" or "сухі шини" or "слики" or "сухие шины" or "slicks" or "dry tires" or "dry tyres")
                plan=plan with{Compound=0,Mask=15};
            else if(tire!=part&&plan.Mask<0&&WheelMask(tire)>0&&(!Natural.SingleTire(part)||Array.IndexOf(Masks,WheelMask(tire))<4))plan=plan with{Mask=WheelMask(tire)};
            else{
                var m=Regex.Match(part,@"^(?:встанови тиск|тиск|давление|установи давление|set pressure|pressure) (.+?) (\d{2,3}|[\p{L}' ]+) (?:кпа|kpa|кілопаскалів|килопаскалей)$");
                if(!m.Success||plan.Wheel>=0)return null;
                int wheel=Array.IndexOf(Masks,WheelMask(m.Groups[1].Value));
                int kpa=SpokenNumbers.Parse(m.Groups[2].Value);
                if(wheel is <0 or >3||kpa is <50 or >500)return null;
                plan=plan with{Wheel=wheel,Pressure=kpa};
            }
        }
    }
    if(plan.Wheel>=0&&plan.Mask>=0&&(plan.Mask&(1<<plan.Wheel))==0)return null;
    return new Order(-1,0,plan);
 }
 public List<Order> Steps(int compoundIndex){
    List<Order> a=[];
    if(Compound>=0)a.Add(new(12,compoundIndex));
    if(Mask>=0){
        a.Add(new(7));
        for(int i=0;i<4;i++)if((Mask&(1<<i))!=0&&Wheel!=i)a.Add(new(3+i));
    }
    if(Wheel>=0)a.Add(new(3+Wheel,Pressure));
    if(Fuel>=0)a.Add(Fuel==0?new(11):new(2,Fuel));
    if(Repair>=0)a.Add(new(Repair==1?8:10));
    if(Glass>=0)a.Add(new(Glass==1?1:9));
    return a;
 }
}
