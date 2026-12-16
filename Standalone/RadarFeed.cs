
// One reader owns the mapping. Never queue old samples on the UI dispatcher.
sealed class RadarFeed : IDisposable {
    internal sealed record Snapshot(Proximity Reading,bool Active,bool Connected,long Timestamp,int Hz,long Missed,double Interval);
    readonly CancellationTokenSource stop=new();
    Snapshot latest;
    readonly Task worker;
    public RadarFeed(){
        var token=stop.Token;
        worker=Task.Run(async ()=>{
            using var reader=new Telemetry();
            using var timer=new PeriodicTimer(TimeSpan.FromMilliseconds(16));
            long since=Environment.TickCount64,missed=0,changed=since;
            int last=-1,hz=0,samples=0;
            double spacing=16;
            try{
                do{
                    long now=Environment.TickCount64;
                    var reading=reader.Read(now);
                    int interval=reader.Active?16:reader.Connected?80:250;
                    if(timer.Period.TotalMilliseconds!=interval)timer.Period=TimeSpan.FromMilliseconds(interval);
                    if(!reader.Connected){missed=0;last=-1;hz=0;samples=0;}
                    else if(reader.Tick!=last){
                        if(last>=0&&reader.Tick>last){
                            missed+=reader.Tick-last-1;
                            spacing=.8*spacing+.2*Math.Clamp(now-changed,5,80);
                        }
                        samples++;last=reader.Tick;changed=now;
                    }
                    if(now-since>=1000){hz=(int)Math.Round(1000d*samples/(now-since));samples=0;since=now;}
                    Volatile.Write(ref latest,new Snapshot(reading,reader.Active,reader.Connected,changed,hz,missed,spacing));
                }while(await timer.WaitForNextTickAsync(token));
            }catch(OperationCanceledException) when(token.IsCancellationRequested){}
        });
    }
    public Snapshot Current(){
        var item=Volatile.Read(ref latest);
        return item!=null&&(!item.Connected||Environment.TickCount64-item.Timestamp<=250)?item:null;
    }
    public void Dispose(){
        stop.Cancel();
        _=worker.ContinueWith(_=>stop.Dispose(),TaskScheduler.Default);
    }
}

// Both shells use the same SDK reader, motion filter, demo clock and frame scheduling.
sealed class RadarEngine : IDisposable {
    readonly BarMotion motion=new();
    readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
    readonly System.Diagnostics.Stopwatch demo=new();
    RadarFeed feed;
    bool rendering,wasDemo;
    TimeSpan lastFrame=TimeSpan.MinValue;
    public readonly RadarTape Tape=new();
    public long Now=>clock.ElapsedMilliseconds;
    public int Limit=60;
    public int Response {set=>motion.Response=value;}
    public int Hz=>Live?.Hz??0;
    public long Missed=>Live?.Missed??0;
    public long Age=>Live?.Connected==true?Environment.TickCount64-Live.Timestamp:0;
    public int Fps=>rendering?fps:0;
    int fps,frames,side;
    long since,sideUntil;
    double due;
    public event Action<int> SideChanged;
    public event Action Frame;
    public long DemoTime=>demo.ElapsedMilliseconds;
    public RadarFeed.Snapshot Live {get;private set;}
    void Render(object sender,EventArgs args){
        var frame=((System.Windows.Media.RenderingEventArgs)args).RenderingTime;
        if(frame==lastFrame)return;
        lastFrame=frame;
        double ms=clock.Elapsed.TotalMilliseconds,step=1000d/Limit;
        if(ms+.35<due)return;
        due=ms-due>step?ms+step:due+step;
        frames++;
        if(Now-since>=1000){fps=(int)Math.Round(1000d*frames/(Now-since));frames=0;since=Now;}
        Frame?.Invoke();
    }
    void Animate(bool on){
        if(on==rendering)return;
        rendering=on;
        if(on){
            // A new overlap starts immediately even after an idle gap or profile change.
            due=clock.Elapsed.TotalMilliseconds;lastFrame=TimeSpan.MinValue;
            frames=fps=0;since=Now;
            System.Windows.Media.CompositionTarget.Rendering+=Render;
        }
        else System.Windows.Media.CompositionTarget.Rendering-=Render;
    }
    public Proximity Read(bool enabled,bool simulation,bool allowLive){
        if(wasDemo!=simulation||!enabled){
            if(Tape.Recording||Tape.Playing)Tape.Stop();
            motion.Update(null,Now);wasDemo=simulation;
        }
        if(enabled&&simulation){if(!demo.IsRunning)demo.Restart();}
        else demo.Reset();
        if(enabled&&!simulation&&allowLive)feed??=new RadarFeed();
        else {feed?.Dispose();feed=null;}
        Live=feed?.Current();
        if(!simulation&&Tape.Playing)Tape.Stop();
        var raw=demo.IsRunning?(Tape.Playing?Tape.At(Now):Proximity.Demo(DemoTime)):Live?.Reading;
        if(enabled)Tape.Add(Now,raw);
        int nextSide=simulation||raw?.Occupied!=true?0:(raw.Left>0?1:0)+(raw.Right>0?2:0);
        if(nextSide!=side){
            int old=side;side=nextSide;
            if(side!=0&&(Now>=sideUntil||old!=0)){sideUntil=Now+1800;SideChanged?.Invoke(side);}
        }
        motion.Interval=Live?.Interval??16;
        var reading=motion.Update(simulation&&!Tape.Playing?null:raw,clock.Elapsed.TotalMilliseconds);
        if(simulation&&!Tape.Playing)reading=raw;
        Animate(reading?.Occupied==true);
        return reading;
    }
    public void Dispose(){Animate(false);feed?.Dispose();feed=null;Frame=null;}
}
