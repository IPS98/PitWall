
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
