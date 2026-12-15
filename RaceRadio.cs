public partial class PitWindow {
 double serviceStart=double.NaN,lastService=double.NaN;
 int services;
 bool? servicing;
 void ClearServices(){
    services=0;serviceStart=lastService=double.NaN;servicing=null;
 }
 void TrackService(){
    double time=D("SessionTime");
    if(D("IsReplayPlaying")!=0||D("PitstopActive") is not (0 or 1)||!double.IsFinite(time)){
        servicing=null;serviceStart=double.NaN;return;
    }
    bool active=D("PitstopActive")==1;
    if(active&&servicing==false)serviceStart=time;
    if(!active&&servicing==true&&time>serviceStart){
        lastService=time-serviceStart;services++;serviceStart=double.NaN;
    }
    servicing=active;
 }
 string UnknownRadio()=>L("Поки немає даних.","No data yet.","Пока нет данных.");
 void LapReport(string label,double value){
    if(!(value is >0 and <86400)){Say(UnknownRadio());return;}
    long ms=(long)Math.Round(value*1000);
    long m=ms/60000,sec=ms/1000%60;
    string Unit(long x,string a,string b,string c)=>x%100 is >=11 and <=14?c:x%10==1?a:x%10 is >=2 and <=4?b:c;
    var minutes=L(Unit(m,"хвилина","хвилини","хвилин"),m==1?"minute":"minutes",Unit(m,"минута","минуты","минут"));
    var seconds=L(Unit(sec,"секунда","секунди","секунд"),sec==1?"second":"seconds",Unit(sec,"секунда","секунды","секунд"));
    string words=(m>0?$"{m} {minutes} ":"")+$"{sec} {seconds}";
    if(ms%1000!=0)words+=L($" і {ms%1000} тисячних",$" and {ms%1000} thousandths",$" и {ms%1000} тысячных");
    Say($"{label} {m}:{sec:00}.{ms%1000:000}",true,label+" "+words+".");
 }
 string Tires(bool heat){
    string[] corners={"LF","RF","LR","RR"};
    string[] names={L("передня ліва","front left","передняя левая"),L("передня права","front right","передняя правая"),L("задня ліва","rear left","задняя левая"),L("задня права","rear right","задняя правая")};
    List<string> readings=[];
    for(int i=0;i<4;i++){
        var values="LMR".Select(z=>D(corners[i]+(heat?"tempC":"wear")+z)).ToArray();
        if(values.Any(x=>!double.IsFinite(x)||(heat?x is <-50 or >250:x is <0 or >1)))continue;
        if(values.All(x=>x==0))continue;
        readings.Add(names[i]+" "+Math.Round(heat?values.Average():100*values.Min())+(heat?"°C":"%"));
    }
    if(readings.Count==0)return UnknownRadio();
    return (heat?L("Останній вимір. Середня температура шин. ","Last measured average tire temperatures. ","Последний замер. Средняя температура шин. "):L("Останній вимір. Мінімальний залишок протектора. ","Last measured minimum tread remaining. ","Последний замер. Минимальный остаток протектора. "))+string.Join(", ",readings)+".";
 }
 bool RaceQuestion(string text){
    string s=text.Replace("піт-стоп","пітстоп").Replace("піт стоп","пітстоп").Replace("пит-стоп","питстоп").Replace("пит стоп","питстоп").Replace("pit stop","pitstop");
    bool Has(params string[] terms)=>terms.Any(s.Contains);
    double last=D("LapLastLapTime"),best=D("LapBestLapTime");
    if(Has("rejoin","після піт","после пит","pit exit","after pit"))return false;
    if(Has("стан гум","стан шин","знос","залишок гум","протектор","износ","состояние шин","состояние резин","tire wear","tyre wear","tire condition","tyre condition","стан покриш","температур","temperature")&&Has("гум","шин","резин","покриш","протектор","tire","tyre")){
        Say(Tires(Has("температур","temperature")));return true;
    }
    if(Has("пітстоп","питстоп","pitstop","піт меню","піт-меню","пит меню","пит-меню","pit menu","піт лейн","піт-лейн","пит-лейн","pit lane")){
        if(Has("останн","последн","last","тривав","длился","duration"))LapReport(L("Обслуговування","Service time","Обслуживание"),lastService);
        else if(Has("було","зробив","виконан","было","сделал","completed","made","done"))Say(L($"Від підключення зафіксовано зупинок: {services}.",$"Stops observed since connecting: {services}.",$"С подключения зафиксировано остановок: {services}."));
        else if(Has("відкрит","відчин","открыт","open"))Say(D("PitsOpen") switch{1=>L("В’їзд дозволено.","Pits open.","Въезд разрешён."),0=>L("В’їзд закрито.","Pits closed.","Въезд закрыт."),_=>UnknownRadio()});
        else if(Has("скільки","сколько","how many","потріб","нужн")){
            var plan=FuelPlan.Create(ToGo(),D("FuelLevel"),Tank,stint.Avg(5));
            Say(plan==null?UnknownRadio():L($"За пальним із запасом на коло потрібно зупинок: {plan.Stops}.",$"Fuel stops with one spare lap: {plan.Stops}.",$"По топливу с запасом на круг нужно остановок: {plan.Stops}."));
        }else if(PitMenu.Read(d) is PitMenu menu){
            string amount=(menu.Flags&16)==0?"0":F(menu.Fuel);
            int tires=System.Numerics.BitOperations.PopCount((uint)menu.Flags&15);
            Say(L($"Дозаправка {amount} л. Шин на заміну: {tires}.",$"Refuel {amount} liters. Tires to change: {tires}.",$"Дозаправка {amount} л. Шин на замену: {tires}."));
        }else Say(UnknownRadio());
        return true;
    }
    if(Has("ремонт","repair")){
        var time=D(Has("додатков","необов","дополн","optional")?"PitOptRepairLeft":"PitRepairLeft");
        if(time==0)Say(L("Активний ремонт не зафіксовано.","No active repair reported.","Активный ремонт не зафиксирован."));
        else LapReport(L("Залишилось на ремонт","Repair time left","Осталось на ремонт"),time);
        return true;
    }
    if(Has("різниця з найкращ","разница с лучш","delta to best","gap to best","наскільки повіль","насколько медлен")){
        Say(last>0&&best>0&&last>=best?L("Відставання від найкращого ","Gap to best ","Отставание от лучшего ")+F(last-best,"0.000")+L(" секунди"," seconds"," секунды"):UnknownRadio());return true;
    }
    if(Has("останнє коло","останнього кола","останнім колом","попереднє коло","последний круг","последнего круга","last lap","previous lap"))LapReport(L("Останнє коло","Last lap","Последний круг"),last);
    else if(Has("найкращ","best lap","лучш"))LapReport(L("Найкраще коло","Best lap","Лучший круг"),best);
    else if(Has("час поточного кола","время текущего круга","current lap time"))LapReport(L("Поточне коло","Current lap","Текущий круг"),D("LapCurrentLapTime"));
    else if(Has("яке зараз коло","яке коло","на якому колі","какой круг","на каком круге","what lap","lap number"))Say(D("Lap")>0?L("Коло ","Lap ","Круг ")+F(D("Lap"),"0"):UnknownRadio());
    else if(Has("кіл проїх","проїхав кіл","завершених кіл","кругов проех","проехал круг","laps completed","completed laps"))Say(D("LapCompleted")>=0?L("Завершено кіл ","Completed laps ","Завершено кругов ")+F(D("LapCompleted"),"0"):UnknownRadio());
    else return false;
    return true;
 }
}
