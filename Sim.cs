using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Text;

class Sim : IDisposable {
    static readonly string[] TelemetryKeys="Throttle Brake Speed PlayerCarIdx LapLastLapTime SessionLapsRemainEx SessionTimeRemain SessionState SessionNum SessionTime LapCompleted LapDistPct LapBestLapTime FuelLevel PlayerCarPosition PlayerCarClassPosition AirTemp TrackTemp TrackTempCrew Precipitation PitSvFlags PitSvFuel IsOnTrack IsReplayPlaying OnPitRoad Lap LapCurrentLapTime PitstopActive PitsOpen PitRepairLeft PitOptRepairLeft LFwearL LFwearM LFwearR LFtempCL LFtempCM LFtempCR RFwearL RFwearM RFwearR RFtempCL RFtempCM RFtempCR LRwearL LRwearM LRwearR LRtempCL LRtempCM LRtempCR RRwearL RRwearM RRwearR RRtempCL RRtempCM RRtempCR CarLeftRight PitSvLFP PitSvRFP PitSvLRP PitSvRRP PitSvTireCompound".Split();
    MemoryMappedFile file;
    MemoryMappedViewAccessor view;
    Dictionary<string,(int type,int off)> fields = new();
    Dictionary<string,int> counts=new();
    public Metadata Info=Metadata.Empty;
    int version=-1;
    static readonly string[] Cars=["CarIdxClassPosition","CarIdxLastLapTime","CarIdxLapDistPct","CarIdxLapCompleted","CarIdxOnPitRoad","CarIdxClass"];
    internal static readonly string[][] Labels=Cars.Select(key=>Enumerable.Range(0,64).Select(i=>key+i).ToArray()).ToArray();
    int last=-1;
    long changed;
    int I(int p)=>view.ReadInt32(p);
    public void Dispose(){
        view?.Dispose(); file?.Dispose(); view=null; file=null; fields.Clear();counts.Clear(); last=version=-1; Info=Metadata.Empty;
    }
    public virtual Dictionary<string,double> Read(){
        if(view==null){
            if(!OperatingSystem.IsWindows())throw new PlatformNotSupportedException();
            file=MemoryMappedFile.OpenExisting(@"Local\IRSDKMemMapFileName", MemoryMappedFileRights.Read);
            view=file.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read);
        }
        if((I(4)&1)==0 || I(32) is <1 or >4 || I(24) is <1 or >5000) throw new InvalidOperationException();
        int update=I(12),len=I(16);
        if(update!=version&&len is >0 and <4000000){
            byte[] yaml=new byte[len];
            view.ReadArray(I(20),yaml,0,len);
            if(update==I(12)){
                Info=Metadata.Parse(Encoding.Latin1.GetString(yaml).TrimEnd('\0'));version=update;
            }
        }
        if(fields.Count!=I(24)){
            fields.Clear();
            byte[] b=new byte[32];
            for(int i=0;i<I(24);i++){
                int p=I(28)+144*i;
                view.ReadArray(p+16,b,0,32);
                string name=Encoding.ASCII.GetString(b).Split('\0')[0];
                counts[name]=I(p+8);
                fields[name]=(I(p),I(p+4));
            }
        }
        for(int attempt=0;attempt<4;attempt++){
            var h=Enumerable.Range(0,I(32)).Select(i=>48+16*i).MaxBy(I);
            int tick=I(h), start=I(h+4);
            if(last!=tick) {last=tick; changed=Environment.TickCount64;}
            if(Environment.TickCount64-changed>500) throw new InvalidOperationException();
            var data=new Dictionary<string,double>(448);
            foreach(string key in TelemetryKeys){
                if(!fields.TryGetValue(key,out var f))continue;
                int p=start+f.off;
                data[key]=f.type switch{1=>view.ReadByte(p),2 or 3=>I(p),4=>view.ReadSingle(p),5=>view.ReadDouble(p),_=>double.NaN};
            }
            for(int column=0;column<Cars.Length;column++){
                var key=Cars[column];
                if(!fields.TryGetValue(key,out var f))continue;
                int stride=f.type==1?1:4;
                for(int i=0;i<Math.Min(64,counts[key]);i++){
                    int p=start+f.off+stride*i;
                    data[Labels[column][i]]=f.type switch{1=>view.ReadByte(p),2=>I(p),4=>view.ReadSingle(p),_=>double.NaN};
                }
            }
            if(I(h)==tick && data.ContainsKey("FuelLevel")){data["_tick"]=tick;return data;}
        }
        throw new InvalidOperationException();
    }
    // Fast path for the overlay. Do not publish partial frames to the race logic.
    readonly Dictionary<string,double> nearFrame=new(140);
    static readonly string[] FastKeys=["IsOnTrack","IsReplayPlaying","OnPitRoad","CarLeftRight","PlayerCarIdx","LapDistPct"];
    public Proximity RadarSample(){
        if(view==null||I(32) is <1 or >4||(I(4)&1)==0||I(24)!=fields.Count)return null;
        int h=48;
        for(int i=1;i<I(32);i++)if(I(48+16*i)>I(h))h=48+16*i;
        int tick=I(h),start=I(h+4);
        if(tick==last&&Environment.TickCount64-changed>450)return null;
        nearFrame.Clear();
        foreach(var key in FastKeys){
            if(!fields.TryGetValue(key,out var f))continue;
            int p=start+f.off;
            nearFrame[key]=f.type switch{1=>view.ReadByte(p),2 or 3=>I(p),4=>view.ReadSingle(p),_=>double.NaN};
        }
        if(nearFrame.GetValueOrDefault("IsOnTrack")!=1||nearFrame.GetValueOrDefault("OnPitRoad",1)!=0||nearFrame.GetValueOrDefault("IsReplayPlaying",1)!=0)return null;
        if(Proximity.Side(nearFrame.GetValueOrDefault("CarLeftRight")).Occupied){
            for(int col=2;col<=4;col+=2){
                var name=Cars[col];
                if(!fields.TryGetValue(name,out var f))continue;
                int stride=f.type==1?1:4;
                for(int i=0;i<Math.Min(64,counts[name]);i++){
                    int p=start+f.off+i*stride;
                    nearFrame[Labels[col][i]]=f.type switch{1=>view.ReadByte(p),2=>I(p),4=>view.ReadSingle(p),_=>double.NaN};
                }
            }
        }
        return I(h)==tick&&I(h+4)==start?Proximity.Read(nearFrame,Info.Metres):null;
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint RegisterWindowMessage(string name);
    [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr hwnd,uint msg,IntPtr w,IntPtr l);
    internal static bool ValidService(int mode,int value)=>mode switch{
        0 or 1 or 7 or 8 or 9 or 10 or 11=>value==0,
        2=>value is >=1 and <=999,
        3 or 4 or 5 or 6=>value==0||value is >=50 and <=500,
        12=>value is >=0 and <=255,
        _=>false
    };
    public virtual bool Send(int mode,int liters){
        if(!ValidService(mode,liters))return false;
        uint msg=RegisterWindowMessage("IRSDK_BROADCASTMSG");
        return msg!=0 && PostMessageW(65535,msg,9|(mode<<16),liters);
    }
}
