// Only smooth small longitudinal changes with an unambiguous matching side.
// Never predict a position past the latest observation.
sealed class BarMotion {
    public int Response=1;
    public double Interval=16;
    Proximity shown,target;
    double previous,changed;
    public Proximity Update(Proximity next,double now){
        double dt=now-previous;
        previous=now;
        if(target!=next){target=next;changed=now;}
        if(Response==0||next?.Occupied!=true || shown==null || next.Left!=shown.Left || next.Right!=shown.Right ||
           dt<0 || dt>=85 || now-changed>=85 || !Near(shown.First,next.First) ||
           (next.Left+next.Right>1 && !Near(shown.Second,next.Second)))return shown=next;
        if(next==shown)return next;
        double tau=Response==2?34:Math.Clamp(Interval*.85,12,25);
        double blend=1-Math.Exp(-dt/tau);
        double Move(double a,double b)=>Math.Abs(b-a)<.001?b:a+(b-a)*blend;
        return shown=next with{First=Move(shown.First,next.First),Second=Move(shown.Second,next.Second)};
    }
    static bool Near(double a,double b)=>Math.Abs(a-b)<=.75;
    public static void Check(){
        foreach(int hz in new[]{60,120,144,165,240}){
            var filter=new BarMotion();
            int still=0,rawStill=0;
            double previous=-2,raw=-2;
            for(int i=0;i<=hz*2;i++){
                double time=i*1000d/hz;
                double gap=-2+Math.Floor(time/50)*.1;
                var p=filter.Update(Proximity.Side(3) with{First=gap},time);
                if(p.First<previous || p.First>gap+1e-9 || gap-p.First>.12)throw new Exception("Incorrect bar motion");
                if(i>hz/10){
                    if(p.First==previous)still++;
                    if(raw==gap)rawStill++;
                }
                previous=p.First;raw=gap;
            }
            if(still!=0||rawStill==0)throw new Exception("Stepped motion");
            foreach(var p in new[]{Proximity.Side(2) with{First=-2},Proximity.Side(2),Proximity.Side(1),null})
                if(filter.Update(p,2010)!=p)throw new Exception("Stale side");
        }
    }
}
