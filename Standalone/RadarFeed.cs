
// One reader owns the mapping. Never queue old samples on the UI dispatcher.
sealed class RadarFeed : IDisposable {
    internal sealed record Snapshot(Proximity Reading,bool Active,bool Connected,long Timestamp);
    readonly CancellationTokenSource stop=new();
    Snapshot latest;
    readonly Task worker;
    public RadarFeed(){
        var token=stop.Token;
        worker=Task.Run(async ()=>{
            using var reader=new Telemetry();
            using var timer=new PeriodicTimer(TimeSpan.FromMilliseconds(16));
            try{
                do{
                    long now=Environment.TickCount64;
                    var reading=reader.Read(now);
                    int interval=reader.Active?16:reader.Connected?80:250;
                    if(timer.Period.TotalMilliseconds!=interval)timer.Period=TimeSpan.FromMilliseconds(interval);
                    Volatile.Write(ref latest,new Snapshot(reading,reader.Active,reader.Connected,now));
                }while(await timer.WaitForNextTickAsync(token));
            }catch(OperationCanceledException) when(token.IsCancellationRequested){}
        });
    }
    public Snapshot Current(){
        var item=Volatile.Read(ref latest);
        return item!=null&&Environment.TickCount64-item.Timestamp<=250?item:null;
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
    bool rendering;
    TimeSpan lastFrame=TimeSpan.MinValue;
    public event Action Frame;
    public long DemoTime=>demo.ElapsedMilliseconds;
    public RadarFeed.Snapshot Live {get;private set;}
    void Render(object sender,EventArgs args){
        var frame=((System.Windows.Media.RenderingEventArgs)args).RenderingTime;
        if(frame==lastFrame)return;
        lastFrame=frame;Frame?.Invoke();
    }
    void Animate(bool on){
        if(on==rendering)return;
        rendering=on;
        if(on)System.Windows.Media.CompositionTarget.Rendering+=Render;
        else System.Windows.Media.CompositionTarget.Rendering-=Render;
    }
    public Proximity Read(bool enabled,bool simulation,bool allowLive){
        if(enabled&&simulation){if(!demo.IsRunning)demo.Restart();}
        else demo.Reset();
        if(enabled&&!simulation&&allowLive)feed??=new RadarFeed();
        else {feed?.Dispose();feed=null;}
        Live=feed?.Current();
        var reading=motion.Update(Live?.Reading,clock.Elapsed.TotalMilliseconds);
        if(demo.IsRunning)reading=Proximity.Demo(DemoTime);
        Animate(reading?.Occupied==true);
        return reading;
    }
    public void Dispose(){Animate(false);feed?.Dispose();feed=null;Frame=null;}
}
