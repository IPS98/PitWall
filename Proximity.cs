record Proximity(int Left,int Right,bool Available,double First=double.NaN,double Second=double.NaN){
 static readonly string[] Progress=Enumerable.Range(0,64).Select(i=>"CarIdxLapDistPct"+i).ToArray();
 static readonly string[] PitRoad=Enumerable.Range(0,64).Select(i=>"CarIdxOnPitRoad"+i).ToArray();
 public bool Occupied=>Available&&(Left>0||Right>0);
 static readonly Proximity[] Signals=[new(0,0,false),new(0,0,true),new(1,0,true),new(0,1,true),new(1,1,true),new(2,0,true),new(0,2,true)];
 public static Proximity Side(double code)=>code is >=1 and <=6&&code==Math.Truncate(code)?Signals[(int)code]:Signals[0];
 // The spotter is the only source of side. Track progress gives an approximate
 // longitudinal delta, but cannot pair two different sides with car identities.
 public static Proximity Read(Dictionary<string,double> frame,double length)=>Read(frame,length,default,default,true);
 public static Proximity Read(Dictionary<string,double> frame,double length,ReadOnlySpan<float> positions,ReadOnlySpan<byte> pits,bool legacy=false){
    var side=Side(frame.GetValueOrDefault("CarLeftRight"));
    if(!side.Occupied||side.Left*side.Right!=0||!(length is >100 and <100000))return side;
    int me=(int)frame.GetValueOrDefault("PlayerCarIdx",-1);
    if(me is <0 or >=64)return side;
    double here=legacy?frame.GetValueOrDefault(Progress[me],-1):me<positions.Length?positions[me]:-1;
    if(!(here is >=0 and <=1))here=frame.GetValueOrDefault("LapDistPct",-1);
    if(!(here is >=0 and <=1))return side;
    int count=0;double first=double.NaN,second=double.NaN;
    for(int i=0;i<(legacy?64:positions.Length);i++){
        if(i==me)continue;
        double pos=legacy?frame.GetValueOrDefault(Progress[i],-1):positions[i];
        if(!(pos is >=0 and <=1))continue;
        double delta=pos-here;
        double meters=(delta-Math.Round(delta))*length;
        if(Math.Abs(meters)>7)continue;
        double pit=legacy?frame.GetValueOrDefault(PitRoad[i],-1):i<pits.Length?pits[i]:-1;
        if(pit==1)continue;
        if(pit!=0||++count>side.Left+side.Right)return side;
        if(count==1)first=meters;else second=meters;
    }
    if(count!=side.Left+side.Right)return side;
    if(second>first)(first,second)=(second,first);
    return side with{First=first,Second=second};
 }
 public static Proximity Demo(long now){
    double t=(now%16000)/4000.0;
    return t switch{
        <1=>Side(3) with{First=-5+10*t},
        <1.25=>Side(1),
        <2.25=>Side(2) with{First=5-10*(t-1.25)},
        <2.5=>Side(1),
        <3.5=>Side(6) with{First=4*(t-2.5),Second=-4+4*(t-2.5)},
        _=>Side(1)
    };
 }
}
