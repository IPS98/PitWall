public partial class PitWindow {
    bool Allowed(int k)=>RaceCoach.Enabled(tune.Coach,tune.Mask,k);
    bool CanAnnounce()=>master&&Speak.IsChecked==true&&!demo&&connected&&D("IsOnTrack")==1&&D("IsReplayPlaying")==0&&D("OnPitRoad")==0&&
        pending==null&&checking==null&&(!busy||ambient)&&Now>=mutedUntil;
    void Spot(int side){
        if(!radarTools.Callouts||RadarOn.IsChecked!=true||!CanAnnounce())return;
        Say(side==3?L("З обох боків","Both sides","С двух сторон"):side==1?L("Ліворуч","Left","Слева"):L("Праворуч","Right","Справа"));
    }
    void ReportLap(){
        if(demo||D("IsOnTrack")!=1||D("IsReplayPlaying")!=0||D("OnPitRoad")!=0||!(D("LapCompleted")>=0))return;
        int laps=ToGo();double burn=stint.Avg(5),fuel=D("FuelLevel");
        var rival=race.Behind;
        if(rival?.InPit==true)rival=null;
        int cap=Cap();
        var pulse=new RacePulse((int)D("LapCompleted"),D("LapBestLapTime"),burn,Track,cap>0?cap-race.DriverLaps:-1,
            rival?.Catch??double.NaN,rival?.Pace??double.NaN,laps>0&&fuel>=0?burn-fuel/laps:double.NaN);
        var tip=coach.Update(pulse,Now,tune.Coach,tune.Mask,CanAnnounce()&&Updates.IsChecked==true&&Range>2.5);
        if(tip==null)return;
        string v=F(tip.Value,"0.00"),n=F(tip.Value,"0"),pace=F(tip.Detail,"0.00");
        string message=tip.Kind switch{
            1=>L($"Позаду швидші на {pace} с. Зближення за {n} кіл.",$"Car behind is {pace} seconds faster. Catch in about {n} laps.",$"Сзади быстрее на {pace} с. Сближение через {n} кругов."),
            2=>L($"Позаду швидші на {v} с за коло.",$"Car behind is {v} seconds faster per lap.",$"Сзади быстрее на {v} с за круг."),
            3=>L($"Особистий рекорд покращено на {v} с.",$"Personal best improved by {v} seconds.",$"Личный рекорд улучшен на {v} с."),
            4=>L($"Витрата зросла на {n} відсотків.",$"Fuel consumption up {n} percent.",$"Расход вырос на {n} процентов."),
            5=>L("Температура траси змінилася до ","Track temperature now ","Температура трассы изменилась до ")+F(Track)+" °C.",
            6=>L($"До кінця стінту залишилось кіл {n}.",$"{n} laps left in your stint.",$"До конца стинта осталось кругов {n}.")+(Names().Length>1?L(" Наступний пілот "," Next driver "," Следующий пилот ")+NextName():""),
            _=>L($"Без дозаправки економ {n} мілілітрів на колі без резерву.",$"To finish without refuelling save {n} milliliters per lap with no reserve.",$"Без дозаправки экономь {n} миллилитров на круге без запаса.")
        };
        Say(NamePrefix+message);
    }
    void CalculatedFuel(int extra,bool passive){
        if(passive){Say(L("Затисни кнопку розмови.","Hold push to talk.","Зажми кнопку разговора."));return;}
        int session=epoch;Refresh();
        if(session!=epoch||!connected||checking!=null)return;
        int amount=RadioContext.Litres(ToGo(),D("FuelLevel"),stint.Avg(5),Tank,extra);
        if(amount<0){Say(L("Немає даних або не вміщується в бак. Змін немає.","Missing data or tank capacity exceeded. No changes.","Нет данных или не помещается в бак. Без изменений."));return;}
        if(amount==0){Say(L("Пального вистачає. Змін немає.","Enough fuel. No changes.","Топлива хватает. Без изменений."));return;}
        SubmitOrder(new Order(2,amount),false,false,"");
    }
}
