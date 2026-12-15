record Proximity(int Left,int Right,bool Available){
 public bool Occupied=>Available&&(Left>0||Right>0);
 // CarLeftRight is a spotter enum. Never infer side or overlap from lap distance.
 static readonly Proximity[] Signals=[new(0,0,false),new(0,0,true),new(1,0,true),new(0,1,true),new(1,1,true),new(2,0,true),new(0,2,true)];
 public static Proximity Side(double code)=>code is >=1 and <=6&&code==Math.Truncate(code)?Signals[(int)code]:Signals[0];
}
