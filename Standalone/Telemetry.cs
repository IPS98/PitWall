using System.IO;
using System.IO.MemoryMappedFiles;
using System.Text;
using System.Globalization;

// Independent consumer of the public SDK telemetry buffers. No broadcast channel.
sealed class Telemetry : IDisposable {
    static readonly string[] Keys=["IsOnTrack","IsReplayPlaying","OnPitRoad","CarLeftRight","PlayerCarIdx","LapDistPct","CarIdxLapDistPct","CarIdxOnPitRoad"];
    record Field(int Offset,int Type,string[] Names,bool Array);
    readonly List<Field> fields=[];
    readonly Dictionary<string,double> frame=new(6);
    readonly float[] progress=new float[64];
    readonly byte[] pits=new byte[64];
    MemoryMappedFile file;
    MemoryMappedViewAccessor view;
    int revision=-1,variables,table,last=-1;
    long changed,retry;
    double length;
    public int Tick=>last;
    public bool Active {get;private set;}
    public bool Connected {get;private set;}
    public void Dispose(){
        view?.Dispose();file?.Dispose();view=null;file=null;
        Active=Connected=false;fields.Clear();last=revision=-1;variables=0;length=0;
    }
    int I(int p)=>view.ReadInt32(p);
    void LoadFields(){
        int count=I(24),start=I(28);
        if(count==variables&&start==table)return;
        if(count is <1 or >5000||start<0||start+144L*count>view.Capacity)throw new InvalidDataException();
        byte[] name=new byte[32];
        fields.Clear();
        for(int i=0;i<count;i++){
            int p=start+144*i;
            view.ReadArray(p+16,name,0,32);
            string key=Encoding.ASCII.GetString(name).Split('\0')[0];
            if(!Keys.Contains(key))continue;
            int type=I(p),offset=I(p+4);
            int n=key.StartsWith("CarIdx")?Math.Min(64,I(p+8)):1;
            if(type is <0 or >4||offset<0||n<1||offset+(long)n*(type<=1?1:4)>I(36))throw new InvalidDataException();
            fields.Add(new(offset,type,Enumerable.Range(0,n).Select(j=>key.StartsWith("CarIdx")?key+j:key).ToArray(),key.StartsWith("CarIdx")));
        }
        fields.Sort((a,b)=>a.Array.CompareTo(b.Array));
        variables=count;table=start;
    }
    void TrackLength(){
        int rev=I(12);
        if(rev==revision)return;
        length=0;
        int start=I(20),size=I(16);
        if(size<=0||start<=0||start+(long)size>view.Capacity)return;
        // TrackLength belongs to WeekendInfo, near the start of the SDK session header.
        byte[] header=new byte[Math.Min(size,8192)];
        view.ReadArray(start,header,0,header.Length);
        if(rev!=I(12))return;
        foreach(string raw in Encoding.ASCII.GetString(header).Split('\n')){
            string line=raw.Trim();
            if(!line.StartsWith("TrackLength:",StringComparison.Ordinal))continue;
            var parts=line[12..].Trim().Split(' ',StringSplitOptions.RemoveEmptyEntries);
            if(parts.Length==2&&double.TryParse(parts[0],NumberStyles.Float,CultureInfo.InvariantCulture,out double v))
                length=v*(parts[1] switch{"km"=>1000,"mi"=>1609.344,"m"=>1,_=>0});
            break;
        }
        revision=rev;
    }
    public Proximity Read(long now){
        if(now<retry)return null;
        try{
            if(file==null){
                file=MemoryMappedFile.OpenExisting(@"Local\IRSDKMemMapFileName",MemoryMappedFileRights.Read);
                view=file.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read);
            }
            for(int attempt=0;attempt<3;attempt++){
                var result=Sample(view,now);
                if(!torn)return result;
            }
            return null;
        }catch(Exception){Dispose();retry=now+900;return null;}
    }
    bool torn;
    internal Proximity Sample(MemoryMappedViewAccessor source,long now){
        torn=false;view=source;
        int buffers=I(32);
        if((I(4)&1)==0||buffers is <1 or >4){Dispose();retry=now+500;return null;}
        int h=48;
        for(int i=1;i<buffers;i++)if(I(48+16*i)>I(h))h=48+16*i;
        int tick=I(h),start=I(h+4);
        if(tick!=last){last=tick;changed=now;}
        if(now-changed>250){Active=Connected=false;if(now-changed>1500)Dispose();return null;}
        LoadFields();TrackLength();
        frame.Clear();
        int positions=0,flags=0;
        foreach(var field in fields){
            int p=checked(start+field.Offset);
            if(field.Array){
                var side=Proximity.Side(frame.GetValueOrDefault("CarLeftRight"));
                if(!side.Occupied||side.Left*side.Right!=0)break;
                int n=field.Names.Length;
                if(field.Type==4&&field.Names[0]=="CarIdxLapDistPct0")positions=view.ReadArray(p,progress,0,n);
                if(field.Type==1&&field.Names[0]=="CarIdxOnPitRoad0")flags=view.ReadArray(p,pits,0,n);
                continue;
            }
            foreach(string key in field.Names){
                frame[key]=field.Type switch{0 or 1=>view.ReadByte(p),2 or 3=>I(p),4=>view.ReadSingle(p),_=>double.NaN};
                p+=field.Type<=1?1:4;
            }
        }
        if(tick!=I(h)||start!=I(h+4)){torn=true;return null;}
        if((I(4)&1)==0){Active=Connected=false;return null;}
        Connected=true;
        Active=frame.GetValueOrDefault("IsOnTrack")==1&&frame.GetValueOrDefault("OnPitRoad",-1)==0&&frame.GetValueOrDefault("IsReplayPlaying",-1)==0;
        return Active?Proximity.Read(frame,length,progress.AsSpan(0,positions),pits.AsSpan(0,flags)):null;
    }
}
