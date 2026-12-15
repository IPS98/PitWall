using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using System.Globalization;
public partial class PitWindow {
 List<LapRow> history=new();
 List<List<LapRow>> groups=new();
 string raceId=Guid.NewGuid().ToString("N"),activeDriver="";
 SectorClock sectorClock=new();
 WeatherLog weather=new();
 double throttle,brake;
 int samples;
 double oldRain=double.NaN;
 long refreshAt;
 double Tank=>double.TryParse(Capacity.Text,out var c)&&c>0?c:demo?90:sim.Info.Tank;
 int Predicted=>demo?8:StrategyMath.Rejoin(d,double.TryParse(Loss.Text,out var l)?l:0,D("LapLastLapTime")>0?D("LapLastLapTime"):D("LapBestLapTime"));
 string Rejoin()=>Predicted>0?L("Орієнтовна позиція у класі після зупинки ","Estimated class position after stopping ","Примерная позиция в классе после остановки ")+Predicted:L("Недостатньо даних","Insufficient data","Недостаточно данных");
 string Rain(){
    var p=D("Precipitation");
    if(!double.IsFinite(p))return "";
    return L(". Інтенсивність опадів ",". Rain intensity ",". Интенсивность осадков ")+F(p*100,"0")+"%"+(Math.Abs(weather.RainChange)>.01?(weather.RainChange>0?L(", зростає",", increasing",", растёт"):L(", спадає",", decreasing",", снижается")):"");
 }
 void Analytics(){
    int idx=(int)D("PlayerCarIdx");
    if(sim.Info.Drivers.TryGetValue(idx,out var person)&&person!=activeDriver){
        bool swap=activeDriver!="";
        activeDriver=person;
        if(FollowDriver.IsChecked==true&&Names().Any(x=>x.Equals(person,StringComparison.OrdinalIgnoreCase))){
            var names=Names();int i=Array.FindIndex(names,x=>x.Equals(person,StringComparison.OrdinalIgnoreCase));
            Roster.Text=string.Join(", ",names.Skip(i).Concat(names.Take(i)));
            Driver.Text=names[i];if(profiles.ContainsKey(names[i]))Driver.SelectedItem=names[i];
            if(swap){race.DriverLaps=0;pending=null;engineer=new();revision++;Say("Driver • "+person);}
        }
    }
    bool invalid=D("IsOnTrack")!=1||D("IsReplayPlaying")!=0||D("OnPitRoad")!=0;
    sectorClock.Sample(sim.Info.Boundaries,D("LapDistPct"),D("SessionTime"),invalid);
    weather.Add(D("SessionTime"),Track,D("Precipitation"));
    if(!invalid&&D("Throttle")>=0&&D("Brake")>=0){samples++;throttle+=D("Throttle")>.95?1:0;brake+=D("Brake")>.05?1:0;}
    if(master&&!invalid&&Updates.IsChecked==true&&oldRain<=.01&&D("Precipitation")>.01&&!busy&&pending==null&&checking==null)
        Say(NamePrefix+L("почався дощ","rain has started","начался дождь"));
    oldRain=D("Precipitation");
 }
 void UpdatePanels(){
    Network();
    if(Now<refreshAt)return;
    refreshAt=Now+1000;
    string temp=double.IsFinite(weather.Change)?$"   Δ {weather.Change:+0.0;-0.0;0} °C":"";
    Extra.Text=U("Виїзд","Pit exit","Выезд")+$" ≈ P{(Predicted>0?Predicted.ToString():"—")}  /  {Loss.Text}s     •     {U("Дощ","Rain","Дождь")} {F(D("Precipitation")*100,"0")}%{temp}     •     {(sectorClock.Times.Length>0?sectorClock.Times.Length+U(" сектори SDK"," SDK sectors"," сектора SDK"):U("Третини кола","Distance thirds","Трети круга"))}";
    if(TeamPage.Visibility==Visibility.Visible)Rotation.Text=StrategyMath.Rotation(Roster.Text,ToGo(),Cap(),race.DriverLaps,Range,Tank/stint.Avg(5));
 }
 string DriverMemory(){
    var laps=history.Concat(recent).DistinctBy(x=>x.Id).Where(x=>x.Driver==Driver.Text.Trim()&&x.Track==sim.Info.Track&&x.Team==Team.Text.Trim()).OrderByDescending(x=>x.Utc).Take(30).ToList();
    if(laps.Count==0)return "No prior laps at this track";
    return $"{laps.Count} laps, mean {laps.Average(x=>x.Seconds):F2}s, best {laps.Min(x=>x.Seconds):F2}s, full throttle {laps.Average(x=>x.Full):P0}, braking {laps.Average(x=>x.Braking):P0}";
 }
 async void ReadArchive(object sender,RoutedEventArgs e){
    try{
        string dir=PathLog,localDir=Path.Combine(Voice.Folder,"laps");
        var data=await Task.Run(()=>History.Load(dir).Concat(dir==localDir?[]:History.Load(localDir)).DistinctBy(x=>x.Id).OrderByDescending(x=>x.Utc).ToList());
        history=data;
        foreach(var lap in data)known.Add(lap.Id);
        groups=data.GroupBy(x=>(x.Team,x.Event,x.Track,x.Session,x.Driver)).Select(g=>g.ToList()).ToList();
        Archive.ItemsSource=groups.Select(g=>$"{g[0].Utc:yyyy-MM-dd HH:mm} UTC  •  {g[0].Team}  /  {g[0].Event}  /  {g[0].Track}  /  {g[0].Driver}").ToList();
        if(groups.Count>0)Archive.SelectedIndex=0;else Summary.Text="No recorded laps yet. Drive a complete live lap with a saved profile.";
    }catch(Exception ex){Summary.Text=ex.Message;}
 }
 void ShowRace(object sender,SelectionChangedEventArgs e){
    if(Archive.SelectedIndex<0||Archive.SelectedIndex>=groups.Count)return;
    var rows=groups[Archive.SelectedIndex];
    Summary.Text=$"{rows.Count} laps   •   Best {rows.Min(x=>x.Seconds):F3} s   •   Avg {rows.Average(x=>x.Seconds):F3} s   •   Full throttle {rows.Average(x=>x.Full):P0}   •   Braking {rows.Average(x=>x.Braking):P0}";
    LapList.Text=" Lap   Time (s)   Pos   Fuel L   Full   Brake    Sectors (s)\n"+string.Join("\n",rows.Select(x=>$"{x.Lap,4}  {x.Seconds,9:F3}  {x.Position,4}  {x.Fuel,7:F1}  {x.Full,6:P0}  {x.Braking,6:P0}    "+string.Join(" / ",(x.Splits??[]).Select(t=>F(t,"0.00")))));
 }
 void Export(object sender,RoutedEventArgs e){
    if(Archive.SelectedIndex<0)return;
    var pick=new SaveFileDialog{FileName="PitWall-laps.csv",Filter="CSV|*.csv"};
    if(pick.ShowDialog()!=true)return;
    try{File.WriteAllLines(pick.FileName,new[]{"UTC,Lap,TimeSeconds,Position,FuelLiters,FullThrottleFraction,BrakingFraction"}.Concat(groups[Archive.SelectedIndex].Select(x=>FormattableString.Invariant($"{x.Utc:O},{x.Lap},{x.Seconds:F3},{x.Position},{x.Fuel:F2},{x.Full:F4},{x.Braking:F4}"))));}
    catch(Exception ex){Summary.Text=ex.Message;}
 }
}
