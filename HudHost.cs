using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;

sealed class HudHost(int pid,string token) {
    readonly HudGlass[] windows=new HudGlass[6];
    readonly HudFeed feed=new();
    readonly DispatcherTimer timer=new(DispatcherPriority.Background);
    HudOptions options;
    HudFrame frame;
    HudDelta delta=new();
    HudPoint[] positions;
    Process parent;
    long configDue,tableDue,retry,origin,lastGood;
    DateTime stamp;
    string Layout=>"layout-"+options.Layout;
    public void Start(){
        try{
            parent=Process.GetProcessById(pid);
            origin=Environment.TickCount64;
            timer.Tick+=(_,_)=>Tick();
            timer.Interval=TimeSpan.FromMilliseconds(40);
            timer.Start();Tick();
        }catch{Stop();}
    }
    void Stop(){
        timer.Stop();feed.Dispose();parent?.Dispose();
        Application.Current.Shutdown();
    }
    void Configure(HudOptions next){
        foreach(var glass in windows)glass?.Close();
        Array.Clear(windows);
        bool reset=options!=null&&next.Reset!=options.Reset;
        options=next.Clean();
        positions=reset?new HudPoint[6]:HudOptions.Load<List<HudPoint>>(Layout).ToArray();
        if(positions.Length!=6)positions=new HudPoint[6];
        if(reset)HudOptions.Save(Layout,positions);
        for(int i=0;i<6;i++){
            if((options.Widgets&(1<<i))==0)continue;
            int index=i;
            windows[i]=new HudGlass(i,options,positions[i],point=>{
                positions[index]=point;
                try{HudOptions.Save(Layout,positions);}catch(IOException){}
            });
        }
        feed.Dispose();frame=null;delta=new();tableDue=retry=0;
        timer.Interval=Interval();
    }
    TimeSpan Interval()=>TimeSpan.FromMilliseconds(options.Widgets==0?250:
        windows[1]!=null&&options.Rate==0?16:1000/Math.Max(options.Hz,windows[1]!=null&&options.Rate==1?10:2));
    void Tick(){
        long now=Environment.TickCount64;
        try{
            if(now>=configDue){
                configDue=now+250;
                string path=HudOptions.PathFor(token);
                if(parent.HasExited||!File.Exists(path)){Stop();return;}
                var time=File.GetLastWriteTimeUtc(path);
                if(options==null||time!=stamp){
                    Configure(System.Text.Json.JsonSerializer.Deserialize<HudOptions>(File.ReadAllText(path)));
                    stamp=time;
                }
            }
            if(now<retry||options.Widgets==0)return;
            bool slow=now>=tableDue;
            try{
                var next=options.Demo||options.Edit?HudFrame.Demo((now-origin)*.001,slow?null:frame):feed.Read(now,slow,frame);
                if(next==null){
                    if(now-lastGood>600)throw new InvalidDataException();
                    return;
                }
                if(retry>0){timer.Interval=Interval();retry=0;}
                lastGood=now;frame=next;
            }catch{
                feed.Dispose();frame=null;delta=new();retry=now+800;timer.Interval=TimeSpan.FromMilliseconds(200);
                foreach(var win in windows)win?.Hide();
                return;
            }
            double diff=delta.Update(frame,options.Rate,now);
            if(slow)tableDue=now+1000/options.Hz;
            for(int i=0;i<windows.Length;i++){
                var win=windows[i];
                if(win==null||!slow&&i!=1&&win.IsVisible)continue;
                if(i==1&&win.IsVisible&&win.Face.Delta.Equals(diff))continue;
                win.Face.F=frame;win.Face.Delta=diff;win.Face.InvalidateVisual();
                if(!win.IsVisible)win.Show();
            }
        }catch{Stop();}
    }
}
