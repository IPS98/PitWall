using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Text;

sealed record HudDriver(int Id,string Number,string Name,string Group,string ClassName,string Color,int Rating,string License,double Estimate=0,string Make="") {
    public static readonly string[] Makes="acura alfaromeo astonmartin audi bentley bmw cadillac chevrolet citroen ferrari ford honda hyundai jaguar kia lamborghini mazda mclaren mercedes mini mitsubishi nissan opel peugeot porsche renault subaru suzuki toyota volkswagen".Split();
    public static string Brand(string raw){
        string name=new(raw.ToLowerInvariant().Where(char.IsAsciiLetterOrDigit).ToArray());
        foreach(var k in Makes)if(name.StartsWith(k,StringComparison.Ordinal))return k;
        if(name.StartsWith("chevy")||name.StartsWith("corvette")||name.StartsWith("dallarair18chevy"))return "chevrolet";
        if(name.StartsWith("vw"))return "volkswagen";
        if(name.StartsWith("amg"))return "mercedes";
        return "";
    }
    public static string LicenseHue(string license)=>license?.Trim().ToUpperInvariant().FirstOrDefault() switch{
        'A'=>"#2267DE",'B'=>"#18B766",'C'=>"#FFDC40",'D'=>"#FF922B",'R'=>"#E23D41",'P' or 'W'=>"#050505",_=>"#414752"};
    public static bool Match(double a,double b)=>a is >0 and <86400&&b is >0 and <86400&&Math.Round(a*1000)==Math.Round(b*1000);
    public static HudDriver[] Parse(string text){
        var cars=new Dictionary<int,HudDriver>();
        var row=new Dictionary<string,string>();
        string Get(string k)=>row.GetValueOrDefault(k,"");
        int Num(string k)=>int.TryParse(Get(k),out var n)?n:-1;
        void Finish(){
            int id=Num("CarIdx");
            if(id is <0 or >63||Num("CarIsPaceCar")==1||Num("IsSpectator")==1||Get("UserName")=="Pace Car")return;
            string color=Get("CarClassColor").Replace("0x","",StringComparison.OrdinalIgnoreCase).TrimStart('#');
            string make=Brand(Get("CarPath"));
            if(make=="")make=Brand(Get("CarScreenName"));
            if(make=="")make=Brand(Get("CarScreenNameShort"));
            cars[id]=new(id,Get("CarNumber"),Get("UserName"),Get("CarClassID"),Get("CarClassShortName"),
                color.Length==6&&color.All(Uri.IsHexDigit)&&color!="000000"?"#"+color:"",Num("IRating"),Get("LicString"),double.TryParse(Get("CarClassEstLapTime"),NumberStyles.Float,CultureInfo.InvariantCulture,out var est)?est:0,make);
        }
        bool reading=false;
        using var lines=new StringReader(text);
        while(lines.ReadLine() is string raw){
            string s=raw.Trim();
            if(!reading){reading=s=="Drivers:";continue;}
            if(s.Length==0)continue;
            if(s.StartsWith("- ")){Finish();row.Clear();s=s[2..].TrimStart();}
            else if(!char.IsWhiteSpace(raw[0])||s.EndsWith(':')&&raw.Length-s.Length<=2)break;
            int sep=s.IndexOf(':');
            if(sep>0)row[s[..sep]]=s[(sep+1)..].Trim().Trim('"','\'');
        }
        Finish();return cars.Values.ToArray();
    }
    public static int Strength(IEnumerable<HudDriver> drivers){
        const double factor=1600/0.6931471805599453;
        int n=0;double sum=0;
        foreach(var car in drivers)if(car.Rating>0){sum+=Math.Exp(-car.Rating/factor);n++;}
        return n==0?0:(int)Math.Round(-factor*Math.Log(sum/n));
    }
}

sealed record HudRow(HudDriver Car,int Pos,int ClassPos,double Progress,double Last,double Best,bool Pit,double Gap=double.NaN,double At=double.NaN,int Done=-1,int GapLaps=0);
sealed class HudFrame {
    public bool Live,Green,RaceSession;
    public static HashSet<int> Races(string yaml){
        var result=new HashSet<int>();
        int session=-1;
        using var reader=new StringReader(yaml);
        while(reader.ReadLine() is string line){
            var s=line.Trim().TrimStart('-').TrimStart();
            if(s.StartsWith("SessionNum:",StringComparison.Ordinal)){
                if(!int.TryParse(s[11..],out session))session=-1;
            }else if(session>=0&&s.StartsWith("SessionType:",StringComparison.Ordinal)){
                if(s[12..].Trim().Trim('"','\'').Equals("Race",StringComparison.OrdinalIgnoreCase))result.Add(session);
                session=-1;
            }
        }
        return result;
    }
    // Keep unobserved cars in their scoring slots. Only reorder comparable entries.
    public static HudRow[] Rank(HudRow[] official){
        var moving=official.Where(r=>r.Pos>0&&r.Done>=0&&r.Progress is >=0 and <=1)
            .OrderByDescending(r=>r.Done+r.Progress).ThenBy(r=>r.Pos).ToArray();
        if(moving.Length<2)return official;
        var overall=moving.Select(r=>r.Pos).Order().ToArray();
        if(overall.Distinct().Count()!=overall.Length)return official;
        var classes=moving.Where(r=>r.ClassPos>0&&r.Car.Group!="").GroupBy(r=>r.Car.Group)
            .ToDictionary(g=>g.Key,g=>new Queue<int>(g.Select(r=>r.ClassPos).Order()));
        var byId=new Dictionary<int,HudRow>();
        for(int i=0;i<moving.Length;i++){
            var row=moving[i];
            int p=row.ClassPos;
            if(p>0&&classes.TryGetValue(row.Car.Group,out var c))p=c.Dequeue();
            byId[row.Car.Id]=row with{Pos=overall[i],ClassPos=p};
        }
        return official.Select(r=>byId.GetValueOrDefault(r.Car.Id,r)).ToArray();
    }
    public HudRow[] Rows=[];
    public int Player=-1,Lap,Session,Inc=-1,Completed;
    public double Left,Air,Track,Last,Best,Delta,Fuel,Clock,Elapsed;
    public bool Valid;
    public HudRow Me=>Rows.FirstOrDefault(x=>x.Car.Id==Player);
    public static double Wrap(double d)=>d>.5?d-1:d<-.5?d+1:d;
    // Standings refers to the preceding scoring position, even outside the visible slice.
    internal static HudRow Interval(HudRow ahead,HudRow car,bool race){
        if(!race){
            if(car.Best is >0 and <86400 && ahead.Best>0 && car.Best>=ahead.Best)
                return car with{Gap=car.Best-ahead.Best};
            return car;
        }
        if(ahead.Done<0||car.Done<0||ahead.Progress is not (>=0 and <=1)||car.Progress is not (>=0 and <=1))return car;
        int laps=ahead.Done-car.Done;
        double distance=laps+(ahead.Progress-car.Progress);
        if(distance<0)return car;
        if(distance>=1)return car with{GapLaps=(int)Math.Floor(distance)};
        double a=ahead.Car.Estimate,b=car.Car.Estimate;
        if(a is >0 and <86400 && b is >0 and <86400 && ahead.At>=0 && ahead.At<=a && car.At>=0 && car.At<=b){
            double fraction=laps+(ahead.At/a-car.At/b);
            if(fraction is >0 and <1 && Math.Abs(fraction-distance)<.15)
                return car with{Gap=fraction*b};
        }
        double pace=car.Best>0?car.Best:car.Last>0?car.Last:b;
        return pace is >0 and <86400?car with{Gap=distance*pace}:car;
    }
    public HudRow[] Table(bool relative,bool own,int size){
        var me=Me;
        var rows=Rows.Where(r=>!own||me==null||r.Car.Group==me.Car.Group);
        if(relative){
            if(me==null||!(me.Progress is >=0 and <=1))return [];
            double pace=Best>0?Best:Last>0?Last:me.Car.Estimate;
            double Seconds(HudRow r){
                if(me.Car.Estimate>0&&r.Car.Estimate>0&&me.At>=0&&me.At<=me.Car.Estimate&&r.At>=0&&r.At<=r.Car.Estimate){
                    double dt=Wrap(r.At/r.Car.Estimate-me.At/me.Car.Estimate);
                    if(Math.Sign(dt)==Math.Sign(r.Gap))return dt*me.Car.Estimate;
                }
                return pace>0?pace*r.Gap:double.NaN;
            }
            rows=rows.Where(r=>r.Progress is >=0 and <=1).Select(r=>r with{Gap=Wrap(r.Progress-me.Progress)})
                .OrderByDescending(r=>r.Gap).ThenBy(r=>r.Car.Id);
            int half=size/2;
            var sorted=rows.ToArray();
            int center=Array.FindIndex(sorted,r=>r.Car.Id==Player);
            return sorted.Skip(Math.Max(0,center-half)).Take(half+1+Math.Min(half,center))
                .Select(r=>r with{Gap=Seconds(r)}).ToArray();
        }
        var order=rows.OrderBy(r=>(own?r.ClassPos:r.Pos)>0?(own?r.ClassPos:r.Pos):int.MaxValue).ThenBy(r=>r.Best>0?r.Best:double.MaxValue).ToArray();
        int Place(HudRow row)=>own?row.ClassPos:row.Pos;
        for(int i=1;i<order.Length;i++){
            int place=Place(order[i]);
            if(place<=1||Place(order[i-1])!=place-1)continue;
            if(i>=2&&Place(order[i-2])==place-1||i+1<order.Length&&Place(order[i+1])==place)continue;
            order[i]=Interval(order[i-1],order[i],RaceSession);
        }
        int at=Array.FindIndex(order,r=>r.Car.Id==Player);
        if(at<size)return order.Take(size).ToArray();
        return order.Take(1).Concat(order.Skip(Math.Clamp(at-size/2,1,order.Length-size+1)).Take(size-1)).ToArray();
    }
    public static HudFrame Demo(double t,HudFrame previous=null){
        var f=new HudFrame{Live=true,RaceSession=true,Player=6,Lap=9+(int)(t/108),Completed=8+(int)(t/108),Inc=2,Left=2400-t%2400,Air=23,Track=34,
            Last=107.482,Best=107.325,Delta=.42*Math.Sin(t*.64),Valid=true,Fuel=31-t%900*.025,Clock=53100+t,Elapsed=t};
        if(previous!=null){f.Rows=previous.Rows;return f;}
        string[] names=["A. Costa","E. Laurent","M. Popyk","K. Tanaka","J. Müller","S. Scott","I. Popyk","L. Romano","R. King","D. Kovalenko","T. Bell","F. Martin","G. Rossi","O. Lund","J. Park"];
        f.Rows=names.Select((name,i)=>{
            bool gt=i>=4;
            string[] makes=["cadillac","bmw","porsche","acura","ferrari","audi","mercedes","lamborghini","mclaren","ford","astonmartin","chevrolet","bmw","porsche","mercedes"];
            string[] licenses=["A 4.65","B 3.27","A 3.81","C 2.90","A 3.94","B 2.76","A 3.82","D 3.25","C 3.62","R 2.51","B 3.96"];
            var c=new HudDriver(i,(i*3+7).ToString(),name,gt?"2":"1",gt?"GT3":"GTP",gt?"#50DAB0":"#FFAE51",3210-91*i,licenses[i%licenses.Length],Make:makes[i]);
            double total=8+t/108+(6-i)*.017+Math.Sin(t*.52+i)*.004;
            return new HudRow(c,i+1,gt?i-3:i+1,total%1,i==6?f.Last:i is 2 or 4 or 7?(gt?106:94)+i*.147:(gt?107:95)+i*.123,i==6?f.Best:(gt?106:94)+i*.147,i==8,Done:(int)total);
        }).ToArray();return f;
    }
}
sealed class HudDelta {
    int session=-1,player=-1,completed=-1,mode=-1;
    long due;
    double elapsed,held=double.NaN;
    public double Update(HudFrame f,int speed,long now){
        bool reset=session!=f.Session||player!=f.Player||elapsed>f.Elapsed||mode!=speed||completed>f.Completed;
        bool lap=completed!=f.Completed;
        session=f.Session;player=f.Player;elapsed=f.Elapsed;mode=speed;completed=f.Completed;
        if(speed==4){
            if(reset||lap)held=f.Completed>0&&f.Last>0&&f.Best>0?f.Last-f.Best:double.NaN;
        }else if(reset||lap||now>=due||!f.Valid||!double.IsFinite(held)){
            held=f.Valid?f.Delta:double.NaN;
            due=now+(speed switch{1=>100,2=>500,3=>1000,_=>0});
        }
        return held;
    }
}

// Only the HUD process opens this view. Reuse scalar/array storage across SDK ticks.
sealed class HudFeed:IDisposable {
    MemoryMappedFile file;
    MemoryMappedViewAccessor map;
    readonly Dictionary<string,(int Type,int Offset,int Count)> vars=[];
    int revision=-1,table,count,tick=-1;
    long changed;
    HashSet<int> races=[];
    HudDriver[] drivers=[];
    int I(int p)=>map.ReadInt32(p);
    public void Dispose(){map?.Dispose();file?.Dispose();map=null;file=null;revision=tick=-1;vars.Clear();count=0;drivers=[];}
    public HudFrame Read(long now,bool slow,HudFrame previous){
        if(map==null){
            file=MemoryMappedFile.OpenExisting(@"Local\IRSDKMemMapFileName",MemoryMappedFileRights.Read);
            map=file.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read);
        }
        return Sample(map,now,slow,previous);
    }
    internal HudFrame Sample(MemoryMappedViewAccessor source,long now,bool slow,HudFrame previous){
        map=source;
        int n=I(32),len=I(36),rev=I(12);
        if((I(4)&1)==0||n is <1 or >4||len<=0)throw new InvalidDataException();
        if(count!=I(24)||table!=I(28)||count==0){
            count=I(24);table=I(28);
            if(count is <1 or >5000||table<0||table+144L*count>map.Capacity)throw new InvalidDataException();
            vars.Clear();byte[] b=new byte[32];
            for(int j=0;j<count;j++){
                int p=table+144*j;
                map.ReadArray(p+16,b,0,32);
                int type=I(p),off=I(p+4),num=I(p+8);
                if(off>=0&&num>0&&off+(long)num*(type==5?8:type<=1?1:4)<=len)
                    vars[Encoding.ASCII.GetString(b).Split('\0')[0]]=(type,off,num);
            }
        }
        if(rev!=revision){
            int size=I(16),offset=I(20);
            if(size is <1 or >4000000||offset<0||offset+(long)size>map.Capacity)throw new InvalidDataException();
            byte[] data=new byte[size];map.ReadArray(offset,data,0,size);
            if(rev!=I(12))return null;
            var yaml=Encoding.Latin1.GetString(data).TrimEnd('\0');
            races=HudFrame.Races(yaml);drivers=HudDriver.Parse(yaml);revision=rev;slow=true;
        }
        int h=48;
        for(int i=1;i<n;i++)if(I(48+16*i)>I(h))h=48+16*i;
        int start=I(h+4),current=I(h);
        if(start<0||start+(long)len>map.Capacity)throw new InvalidDataException();
        if(current!=tick){tick=current;changed=now;}
        if(now-changed>600)throw new InvalidDataException();
        double V(string name,int i=0){
            if(!vars.TryGetValue(name,out var v)||i>=v.Count)return double.NaN;
            int p=start+v.Offset;
            return v.Type switch{1=>map.ReadByte(p+i),2 or 3=>I(p+4*i),4=>map.ReadSingle(p+4*i),5=>map.ReadDouble(p+8*i),_=>double.NaN};
        }
        int N(string key,int i=0)=>V(key,i) is >=0 and <10000000?(int)V(key,i):-1;
        var f=new HudFrame{Player=N("PlayerCarIdx"),Session=N("SessionNum"),Lap=N("Lap"),Completed=N("LapCompleted"),
            Inc=N("PlayerCarMyIncidentCount"),Left=V("SessionTimeRemain"),Clock=V("SessionTimeOfDay"),Elapsed=V("SessionTime"),
            Track=V("TrackTempCrew"),Air=V("AirTemp"),Last=V("LapLastLapTime"),Best=V("LapBestLapTime"),Fuel=V("FuelLevel"),
            Delta=V("LapDeltaToSessionBestLap"),Valid=V("LapDeltaToSessionBestLap_OK")==1};
        if(f.Inc<0)f.Inc=N("PlayerCarTeamIncidentCount");
        if(!double.IsFinite(f.Track))f.Track=V("TrackTemp");
        bool race=races.Contains(f.Session)&&N("SessionState")==4&&V("IsReplayPlaying")!=1;
        bool green=race&&(!double.IsFinite(V("SessionFlags"))||((int)V("SessionFlags")&0xC001)==0);
        f.Green=green;f.RaceSession=races.Contains(f.Session);
        if(!slow&&previous!=null&&previous.Session==f.Session&&previous.Player==f.Player&&green==previous.Green)f.Rows=previous.Rows;
        else f.Rows=drivers.Select(c=>new HudRow(c,N("CarIdxPosition",c.Id),N("CarIdxClassPosition",c.Id),V("CarIdxLapDistPct",c.Id),
            V("CarIdxLastLapTime",c.Id),V("CarIdxBestLapTime",c.Id),V("CarIdxOnPitRoad",c.Id)==1,At:V("CarIdxEstTime",c.Id),Done:N("CarIdxLapCompleted",c.Id))).ToArray();
        if(green){
            if(previous!=null&&ReferenceEquals(f.Rows,previous.Rows))f.Live=previous.Live;
            else{
                var ranked=HudFrame.Rank(f.Rows);
                f.Live=!ReferenceEquals(ranked,f.Rows);
                f.Rows=ranked;
            }
        }
        return current==I(h)&&start==I(h+4)&&rev==I(12)&&(I(4)&1)!=0?f:null;
    }
}
