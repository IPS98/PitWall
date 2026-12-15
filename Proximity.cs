record Proximity(int Left,int Right,double Ahead,double Behind,bool Available){
 public static Proximity Read(Dictionary<string,double> d,double length){
    int side=(int)d.GetValueOrDefault("CarLeftRight");
    double front=double.PositiveInfinity,rear=double.PositiveInfinity;
    int player=(int)d.GetValueOrDefault("PlayerCarIdx",-1);
    double pos=d.GetValueOrDefault("LapDistPct",-1);
    if(length>100&&player>=0&&pos is >=0 and <=1){
        for(int i=0;i<64;i++){
            if(i==player||d.GetValueOrDefault("CarIdxOnPitRoad"+i)==1)continue;
            var pct=d.GetValueOrDefault("CarIdxLapDistPct"+i,-1);
            if(!(pct is >=0 and <=1))continue;
            var delta=pct-pos;delta=(delta-Math.Round(delta))*length;
            if(delta>0)front=Math.Min(front,delta);
            if(delta<0)rear=Math.Min(rear,-delta);
        }
    }
    return new(side switch{2 or 4=>1,5=>2,_=>0},side switch{3 or 4=>1,6=>2,_=>0},front,rear,side is >=1 and <=6);
 }
}
