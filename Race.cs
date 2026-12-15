using System.Text.Json;
using System.IO;
record LapRow(DateTime Utc,string Team,string Driver,string Event,int Lap,double Seconds,string Id){
 public string Track{get;init;}="";
 public string Session{get;init;}="";
 public int Position{get;init;}
 public double Fuel{get;init;}
 public double Full{get;init;}
 public double Braking{get;init;}
 public double[] Splits{get;init;}=[];
}
record Rival(int Id,double Gap,double Pace,bool InPit){
 public double Catch=>Pace>0.05 && Gap>0?Gap/Pace:double.NaN;
}
class Race {
 readonly Dictionary<int,Queue<double>> times=new();
 readonly Dictionary<int,int> last=new();
 public Rival Ahead,Behind;
 public double[] Splits=new double[3];
 double stamp=-1,previous=-1;
 int sector=-1;
 public int DriverLaps;
 public bool Update(Dictionary<string,double> d){
    double Get(string key)=>d.GetValueOrDefault(key,double.NaN);
    int me=(int)Get("PlayerCarIdx"),pos=(int)Get("PlayerCarClassPosition");
    Ahead=Behind=null;
    if(me<0||me>=64)return false;
    bool complete=false;
    double pct=Get("LapDistPct"),now=Get("SessionTime");
    if(pct>=0&&pct<=1&&double.IsFinite(now)){
        int part=Math.Min(2,(int)(3*pct));
        if(previous<0||now-previous>2||now<previous||Get("OnPitRoad")==1){stamp=-1;sector=part;}
        if(part!=sector){
            if(stamp>=0&&part==(sector+1)%3)Splits[sector]=now-stamp;
            stamp=now;sector=part;
        }
        previous=now;
    }
    for(int i=0;i<64;i++){
        int lap=(int)Get("CarIdxLapCompleted"+i);
        if(lap<0)continue;
        if(!times.TryGetValue(i,out var q))times[i]=q=new();
        double t=Get("CarIdxLastLapTime"+i);
        if(!last.TryGetValue(i,out var old)||old!=lap){
            if(lap<old)q.Clear();
            if(t>0 && Get("CarIdxOnPitRoad"+i)==0){
                q.Enqueue(t);if(q.Count>5)q.Dequeue();
                if(i==me&&last.ContainsKey(i)&&lap==old+1){complete=true;DriverLaps++;}
            }
            last[i]=lap;
        }
    }
    if(pos<=0||!times.TryGetValue(me,out var my))return complete;
    double reference=my.Count>0?my.Average():Get("LapBestLapTime");
    for(int i=0;i<64;i++){
        double place=Get("CarIdxClassPosition"+i);
        if(i==me||place<=0||Math.Abs(place-pos)!=1||Get("CarIdxClass"+i)!=Get("CarIdxClass"+me))continue;
        double dist=Get("CarIdxLapDistPct"+i);
        if(!(dist>=0&&dist<=1&&pct>=0&&pct<=1&&Get("CarIdxLapCompleted"+i)>=0))continue;
        double sign=place<pos?1:-1;
        double gap=sign*(Get("CarIdxLapCompleted"+i)-Get("CarIdxLapCompleted"+me)+dist-pct)*reference;
        var delta=times.TryGetValue(i,out var q)&&q.Count>0&&my.Count>0?sign*(q.Average()-my.Average()):double.NaN;
        bool pit=Get("CarIdxOnPitRoad"+i)==1;
        Rival r=new(i,gap>=0&&reference>0?gap:double.NaN,pit?double.NaN:delta,pit);
        if(sign>0)Ahead=r;else Behind=r;
    }
    return complete;
 }
 public static int Remaining(double laps,double seconds,double pace){
    if(laps>=1&&laps<=999)return (int)laps;
    return seconds>0&&seconds<86400&&pace>0?(int)Math.Ceiling(seconds/pace)+1:0;
 }
 public static string[] Schedule(string roster,int laps,int limit){
    var names=roster.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
    if(names.Length==0||laps is <1 or >999||limit<1)return [];
    List<string> rows=new();
    for(int i=0;i<laps;i+=limit)rows.Add($"+{i+1}–{Math.Min(i+limit,laps)}   {names[rows.Count%names.Length]}");
    return rows.ToArray();
 }
}
static class History {
 public static List<LapRow> Load(string folder){
    List<LapRow> rows=new();
    if(!Directory.Exists(folder))return rows;
    foreach(var file in Directory.EnumerateFiles(folder,"pitwall-*.jsonl").Take(200)){
        try{
            if(new FileInfo(file).Length>8000000)continue;
            foreach(var line in File.ReadLines(file)){
                try{
                    if(JsonSerializer.Deserialize<LapRow>(line) is {Seconds:>0 and <86400,Driver:not null,Id:not null} r)rows.Add(r);
                }catch(JsonException){}
            }
        }catch(IOException){}
    }
    return rows.DistinctBy(x=>x.Id).ToList();
 }
 public static void Append(string path,LapRow row){
    Directory.CreateDirectory(Path.GetDirectoryName(path));
    File.AppendAllText(path,JsonSerializer.Serialize(row)+Environment.NewLine);
 }
}
