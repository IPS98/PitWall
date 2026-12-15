using System.Globalization;
using System.Text.RegularExpressions;

record Metadata(double[] Boundaries,Dictionary<int,string> Drivers,string Track,string Session,double Tank){
 public double Metres {get;init;}
 public Dictionary<int,string> Compounds {get;init;}=new();
 public int IndexFor(bool wet){
    var found=Compounds.Where(x=>wet?x.Value is "wet" or "rain":x.Value is "dry" or "slick" or "slicks" or "hard" or "medium" or "soft").ToArray();
    return found.Length==1?found[0].Key:-1;
 }
 public static Metadata Empty=new([],new(),"","",0);
 public static Metadata Parse(string yaml){
    var splits=new SortedSet<double>();var drivers=new Dictionary<int,string>();
    double metres=0;int tire=-1;var compounds=new Dictionary<int,string>();
    int car=-1;string track="",session="";double tank=0,pct=1;
    foreach(var raw in yaml.Split('\n')){
        string line=raw.Trim().TrimStart('-').Trim();
        var ix=line.IndexOf(':');if(ix<1)continue;
        string value=line[(ix+1)..].Trim().Trim('"','\'');
        double Num()=>double.TryParse(value.TrimEnd('%'),CultureInfo.InvariantCulture,out var n)?n:double.NaN;
        switch(line[..ix]){
            case "TrackLength":
                var length=value.Split(' ');
                if(length.Length==2&&double.TryParse(length[0],NumberStyles.Float,CultureInfo.InvariantCulture,out var distance))metres=distance*(length[1]=="km"?1000:length[1]=="mi"?1609.344:0);
                break;
            case "TireIndex":tire=int.TryParse(value,out int ti)?ti:-1;break;
            case "TireCompoundType":if(tire is >=0 and <32)compounds[tire]=value.Trim('"').ToLowerInvariant();tire=-1;break;
            case "SectorStartPct": if(Num() is >=0 and <1)splits.Add(Num());break;
            case "CarIdx": car=int.TryParse(value,out int id)?id:-1;break;
            case "UserName": if(car is >=0 and <64 && value.Length is >0 and <100)drivers[car]=value;car=-1;break;
            case "TrackDisplayName":track=value;break;
            case "SubSessionID":session=value;break;
            case "DriverCarFuelMaxLtr":tank=Num();break;
            case "DriverCarMaxFuelPct":if(Num()>0)pct=Num()>1?Num()/100:Num();break;
        }
    }
    return new(splits.Count is >=2 and <=64 && splits.Min==0?splits.ToArray():[],drivers,track,session,tank*pct){Metres=metres,Compounds=compounds};
 }
}
class SectorClock {
 public double[] Boundaries=[],Times=[],Best=[];
 double previous=-1,last=-1,start=-1;
 public void Sample(double[] splits,double pct,double t,bool invalid){
    if(!Boundaries.SequenceEqual(splits)){
        Boundaries=splits;Times=new double[splits.Length];Best=new double[splits.Length];previous=-1;
    }
    if(invalid||splits.Length<2||!(pct>=0&&pct<=1&&t>=0)){previous=start=-1;return;}
    double step=pct-previous;
    if(step<-.5)step+=1;
    if(previous<0||step<0||step>.2||t-last>2||t<=last){if(t!=last||previous<0)start=-1;}
    else if(step>0){
        for(int i=0;i<splits.Length;i++){
            double distance=splits[i]-previous;
            if(distance<=0)distance+=1;
            if(distance>step+1e-9)continue;
            double at=last+(t-last)*distance/step;
            int idx=(i+splits.Length-1)%splits.Length;
            if(start>=0&&at>start){
                Times[idx]=at-start;
                if(Best[idx]==0||Times[idx]<Best[idx])Best[idx]=Times[idx];
            }
            start=at;
        }
    }
    previous=pct;last=t;
 }
}
class WeatherLog {
 readonly Queue<(double time,double track,double rain)> samples=new();
 public double Change=>samples.Count<2||samples.Last().time-samples.Peek().time<30?double.NaN:samples.Last().track-samples.Peek().track;
 public double RainChange=>samples.Count<2?double.NaN:samples.Last().rain-samples.Peek().rain;
 public void Add(double time,double track,double rain){
    if(!double.IsFinite(time)||!double.IsFinite(track))return;
    if(samples.Count>0&&time-samples.Last().time<5)return;
    samples.Enqueue((time,track,rain));
    while(samples.Count>1&&time-samples.Peek().time>120)samples.Dequeue();
 }
}
static class StrategyMath {
 public static int Rejoin(Dictionary<string,double> d,double loss,double pace){
    double V(string k)=>d.GetValueOrDefault(k,double.NaN);
    int me=(int)V("PlayerCarIdx"),rank=(int)V("PlayerCarClassPosition");
    double pos=V("CarIdxLapCompleted"+me)+V("LapDistPct"),cls=V("CarIdxClass"+me);
    if(!(pace>0&&rank>0&&loss>0&&pos>=0&&cls>=0))return 0;
    int rejoin=rank;
    for(int i=0;i<64;i++){
        if(i==me||V("CarIdxClass"+i)!=cls||!(V("CarIdxClassPosition"+i)>rank)||V("CarIdxOnPitRoad"+i)==1)continue;
        if(!(V("CarIdxLapDistPct"+i)>=0&&V("CarIdxLapCompleted"+i)>=0))continue;
        double gap=(pos-V("CarIdxLapCompleted"+i)-V("CarIdxLapDistPct"+i))*pace;
        if(gap>=0&&gap<loss)rejoin++;
    }
    return rejoin;
 }
 public static string Rotation(string roster,int laps,int limit,int completed,double range,double tankRange){
    var names=roster.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
    if(names.Length==0||limit<=0||laps is <1 or >999)return "Enter drivers, laps left and a stint limit.";
    int fuel=double.IsFinite(range)?Math.Max(0,(int)Math.Floor(range-.5)):limit;
    int full=tankRange>1?Math.Min(limit,(int)Math.Floor(tankRange-.5)):limit;
    int first=Math.Min(fuel,Math.Max(0,limit-completed)),start=0;
    List<string> rows=new();
    for(int i=0;start<laps&&i<12;i++){
        int end=Math.Min(laps,start+(i==0?first:full));
        rows.Add(end==start?"Pit now":$"+{start+1}–{end}  {names[i%names.Length]}");
        start=end;
    }
    return string.Join("   /   ",rows)+(start<laps?" …":"");
 }
}
record FuelPlan(int Total,int Stops,int First,double SavePerLap){
 public static FuelPlan Create(int laps,double current,double tank,double burn){
    if(laps is <=0 or >999 || !(current>=0&&burn>0&&double.IsFinite(burn)&&tank>burn&&tank<=500))return null;
    int total=(int)Math.Ceiling(Math.Max(0,(laps+1)*burn-current));
    int usable=(int)Math.Floor(tank-burn);
    if(usable<1)return null;
    int stops=(int)Math.Ceiling(total/(double)usable);
    var save=total==0?0:Math.Max(0,burn-(current+(stops-1)*usable)/(laps+1));
    return new(total,stops,Math.Min(total,usable),save);
 }
}
