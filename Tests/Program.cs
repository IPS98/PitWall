using System.IO.MemoryMappedFiles;
using System.Reflection;
System.Text.RegularExpressions.Regex.CacheSize=256;
int count=0;
void Check(bool ok,[System.Runtime.CompilerServices.CallerLineNumber] int line=0){if(!ok)throw new Exception("Failed test "+(count+1)+" on line "+line);count++;}
Check(new HudOptions{Widgets=63,Columns=31}.Clean() is {Widgets:30,Columns:15});
foreach(int langHud in new[]{0,1,2}){Check(new HudOptions().ResolveLanguage(langHud)==langHud);Check(new HudOptions{WidgetLanguage=langHud}.ResolveLanguage((langHud+1)%3)==langHud);}
Check(HudDriver.Brand("mercedesamggt3")=="mercedes"&&HudDriver.Brand("Porsche 911")=="porsche"&&HudDriver.Brand("unknown")=="");
Check(HudDriver.Match(92.33301,92.33302)&&!HudDriver.Match(-1,-1)&&!HudDriver.Match(92.333,92.334));
Check("ABCDR".Select(x=>HudDriver.LicenseHue(x+" 3.0")).Distinct().Count()==5);
using(var hudMap=MemoryMappedFile.CreateNew(null,65536))
using(var viewHud=hudMap.CreateViewAccessor())
using(var testFeed=new HudFeed()){
    var keys=new (string Key,int Type,int Count)[]{("PlayerCarIdx",2,1),("SessionNum",2,1),("Lap",2,1),("LapCompleted",2,1),
        ("PlayerCarMyIncidentCount",2,1),("SessionTimeRemain",5,1),("LapDeltaToSessionBestLap",4,1),("LapDeltaToSessionBestLap_OK",1,1),
        ("CarIdxPosition",2,64),("CarIdxClassPosition",2,64),("CarIdxLapDistPct",4,64),("CarIdxEstTime",4,64),
        ("CarIdxLastLapTime",4,64),("CarIdxBestLapTime",4,64),("CarIdxOnPitRoad",1,64),("CarIdxLapCompleted",2,64),("SessionState",2,1),("SessionFlags",3,1)};
    viewHud.Write(4,1);viewHud.Write(12,1);viewHud.Write(24,keys.Length);viewHud.Write(28,128);viewHud.Write(32,1);viewHud.Write(36,4608);
    viewHud.Write(48,1);viewHud.Write(52,4096);
    for(int j=0;j<keys.Length;j++){
        int addr=128+j*144;
        viewHud.Write(addr,keys[j].Type);viewHud.Write(addr+4,j*256);viewHud.Write(addr+8,keys[j].Count);
        byte[] key=System.Text.Encoding.ASCII.GetBytes(keys[j].Key);
        viewHud.WriteArray(addr+16,key,0,key.Length);
    }
    var header=System.Text.Encoding.ASCII.GetBytes("SessionInfo:\n Sessions:\n - SessionNum: 0\n   SessionType: Race\nDriverInfo:\n Drivers:\n"+string.Concat(Enumerable.Range(0,64).Select(j=>
        $" - CarIdx: {j}\n   UserName: Driver {j}\n   CarClassID: {j%2}\n   CarClassEstLapTime: {100+j%2*10}\n   IRating: {1250+j}\n")));
    viewHud.Write(16,header.Length);viewHud.Write(20,12288);viewHud.WriteArray(12288,header,0,header.Length);
    viewHud.Write(4096+4*256,3);viewHud.Write(4096+5*256,650.0);viewHud.Write(4096+6*256,-.25f);viewHud.Write(4096+7*256,(byte)1);
    for(int j=0;j<64;j++){
        viewHud.Write(4096+8*256+j*4,64-j);viewHud.Write(4096+9*256+j*4,32-j/2);
        float pct=(.99f+j*.02f)%1;
        viewHud.Write(4096+10*256+j*4,pct);viewHud.Write(4096+11*256+j*4,pct*(100+j%2*10));
        viewHud.Write(4096+12*256+j*4,100f+j);viewHud.Write(4096+13*256+j*4,99f+j);
    }
    var firstHud=testFeed.Sample(viewHud,0,true,null);
    Check(firstHud.Rows.Length==64&&firstHud.Valid&&firstHud.Delta==-.25&&firstHud.Inc==3&&firstHud.Left==650);
    Check(firstHud.Me.Pos==64&&firstHud.Me.Last==100&&firstHud.Me.Best==99);
    Check(Math.Abs(firstHud.Table(true,false,9).Single(r=>r.Car.Id==1).Gap-2)<.001);
    Check(firstHud.Table(false,true,9).First().Car.Id==62);
    for(int t=1;t<=600;t++){
        viewHud.Write(48,t+1);
        viewHud.Write(4096+6*256,t*.01f);
        var nextHud=testFeed.Sample(viewHud,t*16,t%12==0,firstHud);
        Check(nextHud.Rows.Length==64&&Math.Abs(nextHud.Delta-t*.01)<.00001&&ReferenceEquals(nextHud.Rows,firstHud.Rows)==(t%12!=0));
        firstHud=nextHud;
    }
    viewHud.Write(4096+16*256,4);
    for(int j=0;j<64;j++){
        viewHud.Write(4096+15*256+4*j,4);
        viewHud.Write(4096+10*256+4*j,j*.01f);
    }
    for(int j=0;j<120;j++){
        viewHud.Write(48,602+j);
        viewHud.Write(4096+10*256,j%2==0?.81f:.005f);
        var pass=testFeed.Sample(viewHud,9610+j*2,true,null);
        Check(pass.Live&&pass.Me.Pos==(j%2==0?1:64)&&pass.Me.ClassPos==(j%2==0?1:32));
        var playerRow=pass.Table(false,false,9).Single(row=>row.Car.Id==0);
        Check(j%2==0?double.IsNaN(playerRow.Gap):Math.Abs(playerRow.Gap-.495)<.001);
    }
    viewHud.Write(4096+15*256,5);
    Check(testFeed.Sample(viewHud,9900,true,null).Me.Pos==1);
    viewHud.Write(4096+10*256,-1f);
    Check(testFeed.Sample(viewHud,9910,true,null).Me.Pos==64);
    viewHud.Write(4096+10*256,.91f);
    viewHud.Write(4096+17*256,0x4000);
    Check(testFeed.Sample(viewHud,9920,true,null).Me.Pos==64);
    viewHud.Write(4096+17*256,0);viewHud.Write(4096+16*256,5);
    Check(testFeed.Sample(viewHud,9930,true,null).Me.Pos==64);
    bool expiredHud=false;
    try{testFeed.Sample(viewHud,11000,true,null);}catch(InvalidDataException){expiredHud=true;}
    Check(expiredHud);
}
{
    var drivers=HudDriver.Parse("DriverInfo:\n Drivers:\n - CarIdx: 0\n   UserName: Pace Car\n   CarIsPaceCar: 1\n - CarIdx: 7\n   UserName: Ivan Popyk\n   CarNumber: '007'\n   IRating: 2500\n   CarClassColor: 0x22ff44\n   LicString: A 3.50\n   CarClassEstLapTime: 105.4\n - CarIdx: 4\n   IsSpectator: 1\nSessionInfo:\n");
    Check(drivers.Length==1&&drivers[0].Number=="007"&&drivers[0].Color=="#22ff44"&&drivers[0].Estimate==105.4);
    Check(HudDriver.Strength(drivers)==2500&&HudDriver.Strength([])==0);
    var sample=HudFrame.Demo(0);
    var lead=sample.Rows[4] with{Done=5,Progress=.01,Best=99};
    var chase=sample.Rows[5] with{Done=4,Progress=.99,Best=100};
    Check(Math.Abs(HudFrame.Interval(lead,chase,true).Gap-2)<.001);
    Check(HudFrame.Interval(lead,chase,false).Gap==1);
    Check(HudFrame.Interval(lead,chase with{Done=3},true).GapLaps==1);
    Check(double.IsNaN(HudFrame.Interval(chase,lead,true).Gap));
    Check(double.IsNaN(HudFrame.Interval(lead,chase with{Progress=-1},true).Gap));
    Check(Math.Abs(HudFrame.Interval(lead with{Car=lead.Car with{Estimate=90},At=1.8},chase with{Car=chase.Car with{Estimate=100},At=99},true).Gap-3)<.001);
    var visible=sample.Table(false,false,3);
    Check(double.IsNaN(visible[0].Gap)&&visible[1].Pos==6&&visible[1].Gap>0&&visible[2].Gap>0);
    Check(double.IsNaN(sample.Table(false,true,9)[0].Gap));
    var lost=new HudFrame{RaceSession=true,Rows=[lead,chase with{Pos=7}]};
    Check(double.IsNaN(lost.Table(false,false,9)[1].Gap));
    Check(sample.Table(false,true,9).All(r=>r.Car.ClassName=="GT3"));
    Check(sample.Table(false,false,3).Any(r=>r.Car.Id==6));
    Check(Math.Abs(HudFrame.Wrap(.99)-(-.01))<.000001);
    Check(sample.Table(true,false,7)[3].Car.Id==6);
    var hd=new HudDelta();
    sample.Delta=-.5;Check(hd.Update(sample,3,0)==-.5);
    sample.Delta=.45;Check(hd.Update(sample,3,999)==-.5&&hd.Update(sample,3,1000)==.45);
    sample.Valid=false;Check(double.IsNaN(hd.Update(sample,3,1010)));
    sample.Last=100;sample.Best=99;
    Check(hd.Update(sample,4,1030)==1);
    sample.Last=101;Check(hd.Update(sample,4,1040)==1);
    sample.Completed++;Check(hd.Update(sample,4,1050)==2);
    for(int j=0;j<1000;j++){
        var fr=HudFrame.Demo(j*.25);
        var around=fr.Table(true,false,9);
        Check(around.Length==9&&around[4].Car.Id==6&&around.SequenceEqual(around.OrderByDescending(r=>r.Gap)));
    }
}
foreach(string s in new[]{"Дозаправка 20 літрів.","Заправ двадцять літрів!","Add 20 liters","Заправь двадцать литров"})Check(Radio.Parse(s)==new Order(2,20));
foreach(string s in new[]{"не заправ 20","заправ 2.5","add 20 or 30","add 0","fuel 1000","не міняй гуму і заправ 10","do not add 20","заправ мінус 2"})Check(Radio.Parse(s)==null);
Check(Radio.Parse("Не міняй гуму.")==new Order(7));
Check(Radio.Verified(new(7),16,10));
Check(!Radio.Verified(new(7),17,10));
Check(!Radio.Verified(new(2,20),16,12));
Check(Radio.Verified(new(2,20),16,20));
Check(!Radio.Verified(new(2,20),0,20));
Check(Radio.Parse("дозаправка сто п’ятдесят один літр")==new Order(2,151));
Check(Radio.Parse("Заправь двести сорок литров")==new Order(2,240));
Check(Radio.Parse("add nine hundred and ninety-nine liters")==new Order(2,999));
var st=new Stint();st.Track(0,40,false);st.Track(1,39,false);st.Track(2,36.5,false);
Check(st.Avg(5)==2.5);Check(st.Need(12,18.5)==14);
st.Track(2,60,true);st.Track(3,58,false);Check(st.Burns.Count==1);
using var mem=MemoryMappedFile.CreateNew(null,4096);
using var v=mem.CreateViewAccessor();
using var sim=new Sim();
typeof(Sim).GetField("view",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(sim,v);
v.Write(4,1);v.Write(24,1);v.Write(28,128);v.Write(32,2);
v.Write(48,10);v.Write(52,1000);v.Write(64,11);v.Write(68,1200);
v.Write(128,4);v.Write(132,8);v.WriteArray(144,"FuelLevel"u8.ToArray(),0,9);v.Write(1208,18.5f);
Check(sim.Read()["FuelLevel"]==18.5);
Console.WriteLine(count+" checks passed");
Check(Race.Remaining(11,300,100)==11);
Check(Race.Remaining(32767,250,100)==4);
Check(Race.Remaining(32767,250,-1)==0);
Check(Race.Schedule("A, B",12,5).SequenceEqual(new[]{"+1–5   A","+6–10   B","+11–12   A"}));
Check(Race.Schedule("",12,5).Length==0);
Check(Race.Schedule("A",12,0).Length==0);
var race=new Race();
var d=new Dictionary<string,double>{{"PlayerCarIdx",0},{"PlayerCarClassPosition",2},{"LapDistPct",.5},{"SessionTime",0},{"OnPitRoad",0}};
for(int i=0;i<3;i++){
 d["CarIdxLapCompleted"+i]=2;d["CarIdxLastLapTime"+i]=100+i*(i==1?1:-1);d["CarIdxOnPitRoad"+i]=0;
 d["CarIdxClass"+i]=1;d["CarIdxClassPosition"+i]=new[]{2,1,3}[i];d["CarIdxLapDistPct"+i]=new[]{.5,.6,.46}[i];
}
Check(!race.Update(d));Check(Math.Abs(race.Ahead.Gap-10)<.01);Check(Math.Abs(race.Behind.Catch-2)<.01);
d["CarIdxClass2"]=2;d["CarIdxLapCompleted0"]=3;
Check(race.Update(d));Check(race.DriverLaps==1);Check(race.Behind==null);Check(!race.Update(d));
var tmp=Directory.CreateTempSubdirectory();
try{
 var file=Path.Combine(tmp.FullName,"pitwall-test.jsonl");
 LapRow row=new(DateTime.UtcNow,"team","test","event",2,91.34,"1");
 History.Append(file,row);History.Append(file,row);File.AppendAllText(file,"partial");
 Check(History.Load(tmp.FullName).Single().Driver=="test");
}finally{tmp.Delete(true);}
Console.WriteLine($"Total {count} checks passed");
var meta=Metadata.Parse("""
WeekendInfo:
 TrackDisplayName: Bathurst
 SubSessionID: 123
DriverInfo:
 DriverCarFuelMaxLtr: 120.0
 DriverCarMaxFuelPct: 0.75
 Drivers:
 - CarIdx: 5
   UserName: Driver A
 - CarIdx: 7
   UserName: Driver B
SplitTimeInfo:
 Sectors:
 - SectorNum: 0
   SectorStartPct: 0.00000
 - SectorNum: 1
   SectorStartPct: 0.25500
 - SectorNum: 2
   SectorStartPct: 0.71000
""");
Check(meta.Track=="Bathurst");Check(meta.Session=="123");Check(meta.Tank==90);
Check(meta.Drivers[7]=="Driver B");Check(meta.Boundaries.Length==3);
var sc=new SectorClock();
for(int i=0;i<220;i++)sc.Sample(meta.Boundaries,i%100/100.0,i,false);
Check(Math.Abs(sc.Times[0]-25.5)<.001);
Check(Math.Abs(sc.Times[1]-45.5)<.001);
Check(Math.Abs(sc.Times[2]-29)<.001);
Check(Math.Abs(sc.Times.Sum()-100)<.01);
sc.Sample([],0,230,true);Check(sc.Times.Length==0);
var rain=new WeatherLog();
for(int i=0;i<240;i+=5)rain.Add(i,24+i/120d,i/1000d);
Check(Math.Abs(rain.Change-1)<.001);Check(Math.Abs(rain.RainChange-.12)<.001);
d["CarIdxClass2"]=1;d["CarIdxLapCompleted0"]=2;
Check(StrategyMath.Rejoin(d,3,100)==2);
Check(StrategyMath.Rejoin(d,10,100)==3);
d["CarIdxOnPitRoad2"]=1;Check(StrategyMath.Rejoin(d,10,100)==2);
Check(StrategyMath.Rotation("A,B",20,10,8,15,20).StartsWith("+1–2  A"));
Check(StrategyMath.Rotation("A,B",20,10,0,4,20).StartsWith("+1–3  A"));
Check(StrategyMath.Rotation("A,B",20,10,10,4,20).StartsWith("Pit now"));
int FreePort(){using var sock=new System.Net.Sockets.UdpClient(0);return ((System.Net.IPEndPoint)sock.Client.LocalEndPoint).Port;}
int pa=FreePort(),pb=FreePort();while(pb==pa)pb=FreePort();
using var one=new Peer(pa,new(System.Net.IPAddress.Loopback,pb),"test-key-long-enough");
using var two=new Peer(pb,new(System.Net.IPAddress.Loopback,pa),"test-key-long-enough");
var msg=new TeamPacket("one","demo","test","Driver A",3,18.5,["A","B"],[],DateTime.UtcNow);
one.Send(msg);
TeamPacket result=null;
Check(SpinWait.SpinUntil(()=> (result=two.Receive())!=null,2000));
Check(result.Driver=="Driver A"&&result.Fuel==18.5);
var corrupted=one.Pack(msg);corrupted[^1]^=1;Check(two.Open(corrupted)==null);
Check(two.Open(one.Pack(msg with{Utc=DateTime.UtcNow.AddHours(-1)}))==null);
Check(two.Open([])==null);
using var wrong=new Peer(0,new(System.Net.IPAddress.Loopback,pa),"different-phrase-test");
Check(wrong.Open(one.Pack(msg))==null);
Console.WriteLine($"Verified {count} checks");
Check(Radio.Parse("На наступному піті, додай мені сорок сім літрів.")==new Order(2,47));
Check(Radio.Parse("Залей сто двадцать пять литров")==new Order(2,125));
Check(Radio.Parse("Please add thirty-three liters.")==new Order(2,33));
Check(Radio.Parse("Дозаправка 20л")==new Order(2,20));
Check(Radio.Parse("Залий п’ятдесят літрів, будь ласка!")==new Order(2,50));
Check(Radio.Parse("Add 20 liters and clear all")==null);
Check(Radio.Parse("додай двадцять або тридцять літрів")==null);
Check(Radio.Parse("please do not add 30 liters")==null);
Check(Radio.Parse("add -12")==null);
var plan=FuelPlan.Create(100,20,80,2.5);
Check(plan.Total==233);Check(plan.First==77);Check(plan.Stops==4);
Check(FuelPlan.Create(8,30,80,2.5).Stops==0);
Check(FuelPlan.Create(8,10,0,2.5)==null);
foreach(var phrase in new[]{"До запровка 20 літрів.","до заправка 20 літрів","Дозаправка, 20 літрів."})Check(Radio.Parse(phrase)==new Order(2,20));
Check(Radio.Parse("Не заправ 20 літрів")==null);
Check(Radio.Parse("заправ 2,5 літрів")==null);
Check(Radio.Parse("Без заміни гуми.")==new Order(7));
Check(Radio.Parse("Міняй гуму.")==null);
Check(Radio.Parse("Заправ двадцять, ні, тридцять літрів")==null);
// Replay a four-lap run through a synthetic iRacing memory map, including a driver change.
using(var replay=MemoryMappedFile.CreateNew(null,65536))
using(var view=replay.CreateViewAccessor())
using(var independent=new Telemetry())
using(var reader=new Sim()){
    typeof(Sim).GetField("view",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(reader,view);
    var names="FuelLevel LapCompleted LapDistPct SessionTime PitSvFlags PitSvFuel IsOnTrack CarIdxClassPosition PlayerCarIdx CarLeftRight IsReplayPlaying OnPitRoad CarIdxLapDistPct CarIdxOnPitRoad".Split();
    view.Write(4,1);view.Write(36,512);view.Write(24,names.Length);view.Write(28,128);view.Write(32,1);view.Write(52,4096);
    for(int i=0;i<names.Length;i++){
        int addr=128+i*144;
        view.Write(addr,new[]{4,2,4,5,3,4,1,2,2,2,1,1,4,1}[i]);view.Write(addr+4,i*8);view.Write(addr+8,i is 7 or 12 or 13?2:1);
        view.WriteArray(addr+16,System.Text.Encoding.ASCII.GetBytes(names[i]),0,names[i].Length);
    }
    void Driver(string name,int rev){
        var yaml=System.Text.Encoding.ASCII.GetBytes("TrackLength: 4 km\nDrivers:\n - CarIdx: 0\n   UserName: "+name+"\n - SectorStartPct: 0\n - SectorStartPct: 0.30\n - SectorStartPct: 0.70");
        view.WriteArray(8192,yaml,0,yaml.Length);view.Write(16,yaml.Length);view.Write(20,8192);view.Write(12,rev);
    }
    Driver("Driver A",1);
    var meter=new Stint();var clock=new SectorClock();
    for(int tick=0;tick<=2000;tick++){
        if(tick==1500)Driver("Driver B",2);
        view.Write(48,tick);view.Write(4096,50f-tick/200f);view.Write(4104,tick/500);view.Write(4112,(tick%500)/500f);
        view.Write(4120,tick*.2);view.Write(4128,16);view.Write(4136,20f);view.Write(4144,(byte)1);view.Write(4156,2);
        view.Write(4168,2);view.Write(4196,(float)(((tick%500)/500.0+.003)%1));
        var frame=reader.Read();
        var close=reader.RadarSample();
        Check(close!=null&&close.Left==1&&close.Right==0&&close.Occupied);
        view.Write(4192,(tick%500)/500f);
        view.Write(4196,(float)(((tick%500)/500.0+1+(tick%101-50)/40000.0)%1));
        view.Write(4168,3);var dynamicSide=reader.RadarSample();
        Check(dynamicSide.Right==1&&Math.Abs(dynamicSide.First-(tick%101-50)/10.0)<.001);
        Check(independent.Sample(view,tick*20L)==dynamicSide);
        view.Write(4201,(byte)1);Check(double.IsNaN(reader.RadarSample().First));view.Write(4201,(byte)0);
        view.Write(4168,1);Check(!reader.RadarSample().Occupied);
        Check(!independent.Sample(view,tick*20L).Occupied);
        view.Write(4168,6);Check(reader.RadarSample().Right==2);
        view.Write(4184,(byte)1);Check(independent.Sample(view,tick*20L)==null);Check(reader.RadarSample()==null);view.Write(4184,(byte)0);
        view.Write(4176,(byte)1);Check(independent.Sample(view,tick*20L)==null);Check(reader.RadarSample()==null);view.Write(4176,(byte)0);
        meter.Track((int)frame["LapCompleted"],frame["FuelLevel"],false);
        clock.Sample(reader.Info.Boundaries,frame["LapDistPct"],frame["SessionTime"],false);
        if(tick==1)Check(reader.Info.Drivers[0]=="Driver A");
        if(tick==2000){
            Check(independent.Sample(view,tick*20L+251)==null);
            Check(reader.Info.Drivers[0]=="Driver B");Check(frame["CarIdxClassPosition1"]==2);
            Check(frame["IsOnTrack"]==1);Check(frame["SessionTime"]==400);
            Check(Radio.Verified(new(2,20),(int)frame["PitSvFlags"],frame["PitSvFuel"]));
        }
    }
    Check(Math.Abs(meter.Avg(3)-2.5)<.001);Check(Math.Abs(clock.Times.Sum()-100)<.001);
    view.Write(4,0);
    try{reader.Read();Check(false);}catch(InvalidOperationException){Check(true);}
}
foreach(var phrase in new[]{"Заправь, двадцать литров.","Долей мне ещё 20 литров топлива","Залий 20л","Дозаправ 20 літрів пального"})Check(Radio.Parse(phrase)==new Order(2,20));
foreach(var phrase in new[]{"Заправь 20 литров?","Не долей 20 литров","Долий 20 або 30"})Check(Radio.Parse(phrase)==null);
Check(AudioPrep.Prepare(new byte[32000]).Length==0);
var quiet=Enumerable.Range(0,16000).SelectMany(i=>BitConverter.GetBytes((short)(300*Math.Sin(i*.1)))).ToArray();
Check(AudioPrep.Prepare(quiet).Max()>.08f);
Check(Radio.Parse("Заправ 20 литрів.")==new Order(2,20));
Check(Radio.Parse("Не міня гуму.")==new Order(7));
Check(Radio.Parse("Не меняй резина.")==new Order(7));
Check(Radio.Parse("Дудо 35 литрів.")==null);
Check(!Spoken.SafeAdvice("Ваня )(?*:(?* 12 кіл на 3 кола *?(*):?()"));
Check(!Spoken.SafeAdvice("12 кіл на 3 кола"));
Check(Spoken.SafeAdvice("Ваня, пального на сім кіл."));
Check(Spoken.Clean("18,5 л",0)=="18 з половиною літрів");
Check(Spoken.Clean("20.0 л",2)=="20 литров");
Check(Spoken.Clean("—",0)=="");
Check(Spoken.Clean("Ваня, 7,4.",0)=="Ваня, 7 і чотири десятих.");
Check(Spoken.Clean("Fuel 3.05",1)=="Fuel 3 point 0 5");
Check(Spoken.Clean("-3°C",1)=="minus 3 degrees");
foreach(var phrase in new[]{"Скасуй останню зміну!","верни как было","Undo last command."})Check(PitChange.Requested(phrase));
foreach(var phrase in new[]{"Не скасуй","Отмени заправку","undo?","Скасуй усе"})Check(!PitChange.Requested(phrase));
for(int mask=0;mask<128;mask++){
    var startMenu=new PitMenu(mask,12);
    foreach(var op in new[]{new Order(2,20),new Order(7),new Order(11),new Order(0)}){
        var afterMenu=startMenu.Apply(op);
        var restored=afterMenu;
        foreach(var step in startMenu.RestoreFrom(afterMenu))restored=restored.Apply(step);
        Check(startMenu.Matches(restored));
    }
}
Check(new PitMenu(16,12.5).RestoreFrom(new PitMenu(16,20)).Count==0);
var change=new PitChange(new(16,12),new(16,20),60000);
Check(change.Valid(new(16,20),59999));Check(!change.Valid(new(16,20),60000));Check(!change.Valid(new(16,25),100));
Check(Radio.Parse("Заправ 20 літів.")==new Order(2,20));
Check(Radio.Parse("Заправ двадця піітрів.")==null);
foreach(string q in new[]{"Кономія","єкономія","економія","Яка потрібна економія до фінішу?","Как сэкономить топливо?","fuel saving","How much fuel should I save?"}){
    Check(Radio.Savings(q));Check(Radio.Parse(q)==null);
}
foreach(string q in new[]{"Команда","Заправ 20 літрів","позиція","економіка"})Check(!Radio.Savings(q));
Check(!Radio.HasLitres("Заправ 23."));Check(Radio.HasLitres("Заправ 20 літрів."));Check(Radio.HasLitres("Залей 10л"));Check(Radio.HasLitres("Add 30 liters"));
foreach(var test in new (string text,int mask)[]{
    ("Заміни тільки передні",3),("заміни переднє ліве колесо",1),("заміни всю гуму",15),("change rear right",8),("замени только левые",5),("поменяй задние шины",12),("change right",10),("поміняй заднє ліве",4),("front right",0)}){
    var pitRequest=PitPlan.Parse(test.text)?.Plan;
    Check((pitRequest?.Mask??0)==test.mask);
    if(pitRequest==null)continue;
    for(int f=0;f<128;f++){
        var beforeMenu=new PitMenu(f,25);
        var changedMenu=pitRequest.Steps(-1).Aggregate(beforeMenu,(m,o)=>m.Apply(o));
        Check(changedMenu.Flags==((f&~15)|test.mask));
        Check(beforeMenu.Matches(beforeMenu.RestoreFrom(changedMenu).Aggregate(changedMenu,(m,o)=>m.Apply(o))));
    }
}
Check(PitPlan.Parse("На наступному піт-стопі заправ 30 літрів, заміни тільки передні колеса і не роби ремонт")?.Plan==new PitPlan(3,30,0));
Check(PitPlan.Parse("Тиск переднє ліве 175 кПа")?.Plan?.Pressure==175);
Check(PitPlan.Parse("Не замінюй гуму на наступному пітстопі")==new Order(7));
foreach(var bad in new[]{"change left and change right","add 30 liters and unknown","тиск переднє ліве 999 кПа","change all?","не заміни передні","no tires and fit wets"})Check(PitPlan.Parse(bad)==null);
var sheet=Metadata.Parse("TrackLength: 4 km\n - TireIndex: 3\n   TireCompoundType: Wet\n - TireIndex: 2\n   TireCompoundType: Dry");
Check(sheet.IndexFor(true)==3&&sheet.IndexFor(false)==2&&sheet.Metres==4000);
foreach(double invalid in new[]{-1,0,1,2.5,7,double.NaN,double.PositiveInfinity})Check(!Proximity.Side(invalid).Occupied);
foreach(var line in new[]{"Заправ 30 літрів заміни тільки передні колеса не роби ремонт","Please add 30 liters change front tires no fast repair","Заправь 30 литров поменяй передние колеса без ремонта"}){
    Check(PitPlan.Parse(line)?.Plan==new PitPlan(3,30,0));
}
foreach(var line in new[]{"заправ 20 літрів? заміни всі","заправ 20 літрів і 35","заправ 20 літрів, ні, 35 літрів","заправ 20 літрів та заміни невідомі колеса","add 15 liters and no fuel","заміни передні й задні","change all and no tires","fit wets and fit slicks","pressure front left 150.5 kpa"})Check(PitPlan.Parse(line)==null);
foreach(int litres in Enumerable.Range(1,999)){
    foreach(var fragment in new[]{$"Заправ {litres} літрів",$"Заправь {litres} литров",$"Add {litres} liters"}){
        Check(PitPlan.Parse(fragment)==new Order(2,litres));
        Check(PitPlan.Parse(fragment+"?")==null);
    }
}
for(int sideCode=0;sideCode<=6;sideCode++){
    var signal=Proximity.Side(sideCode);Check(signal.Occupied==(sideCode>=2));
    Check(signal.Available==(sideCode!=0)&&signal.Left==new[]{0,0,1,0,1,2,0}[sideCode]&&signal.Right==new[]{0,0,0,1,1,0,2}[sideCode]);
}
foreach(var action in new[]{"заміни","поміняй","зміни","постав","на заміну","замени","поменяй","на замену","change","swap","replace"})
foreach(var noun in new[]{"шини","гуму","колеса","покришки","резину","шины","tires","tyres"})
foreach(var (where,mask) in new[]{("тільки передні",3),("лише задні",12),("зліва",5),("праві",10),("ліву передню",1),("праве заднє",8),("только задние",12),("only front right",2),("rear left",4)}){
    foreach(var sentence in new[]{$"{action} {noun} {where}",$"{noun} {action} {where}",$"{where} {noun} {action}"}){
        Check(PitPlan.Parse(sentence)?.Plan?.Mask==mask);
    }
}
foreach(var command in new[]{"шини на заміну тільки передні","Шини на заміну, тільки передні.","Пітвол, будь ласка поміняй гуму на передній осі","на наступному піті лише передні шини поміняй","шины на замену только передние","постав гуму лише на перед"})Check(PitPlan.Parse(command)?.Plan?.Mask==3);
foreach(var command in new[]{"не міняй тільки передні","чи треба шини на заміну тільки передні","шини на заміну тільки передні?","заміни передні або задні","шини на заміну не передні","шини на заміну ліві праві","заміни всі крім правих","передні шини","передні шини під заміну чи ні","постав передні і не знаю","шини на заміну тільки передні, ні задні","чи можна залити 20 літрів","не додавай 20 літрів","заправ 20 літрів або 10","заправ двадцять пального п'ять літрів"})Check(PitPlan.Parse(command)==null);
foreach(var command in new[]{"налий мені двадцять літрів пального","двадцять літрів залий","на наступному піті додай палива 20 літрів","залей мне топлива 20 литров","please add fuel 20 liters"})Check(PitPlan.Parse(command)==new Order(2,20));
Check(PitPlan.Parse("шини на заміну тільки передні і заправ 20 літрів")?.Plan==new PitPlan(3,20));
foreach(var (corner,mask) in new[]{("переднюю левую",1),("переднюю правую",2),("заднюю левую",4),("заднюю правую",8),("передню ліву",1),("передню праву",2),("задню ліву",4),("задню праву",8)})
foreach(var verb in new[]{"замени","поменяй","смени","заміни","поміняй"})
foreach(var noun in new[]{"шину","резину","покрышку","покришку"}){
    var reverse=string.Join(" ",corner.Split().Reverse());
    foreach(var phrase in new[]{$"{verb} {corner} {noun}",$"{verb} только {reverse} {noun}",$"{noun} {verb} {corner}",$"{corner} {noun} на замену"}){
        Check(PitPlan.Parse(phrase)?.Plan==new PitPlan(mask));
    }
}
foreach(string part in new[]{"замени правую шину","заміни передню шину","замени переднюю правую или левую шину","не меняй переднюю правую шину","замени левое колесо","change front tire"})Check(PitPlan.Parse(part)==null);
Check(PitPlan.Parse("Чини на заміну тільки передні.")?.Plan==new PitPlan(3));
foreach(var unclear in new[]{"чини передні","чини на заміну","чини на заміну тільки передні?","чини на заміну не передні","чини на заміну передні або задні","не чини на заміну тільки передні","чини на заміну тільки передні і заправ 30 літрів"})Check(PitPlan.Parse(unclear)==null);
foreach(var (utterance,selection) in new[]{("Замена передней и правой шины.",2),("Замена передней правой шины.",2),("Замена всех шин.",15),("Заміна всіх шин",15),("Заміна передньої правої шини",2),("Замена левой задней шины",4),("Замена заднего правого колеса",8),("Замена передних колёс",3),("Замена всех четырёх колёс",15),("Замена обоих задних колес",12),("Заміна обох лівих шин",5)})
    Check(PitPlan.Parse(utterance)?.Plan==new PitPlan(selection));
foreach(string unclear in new[]{"Замена передней шины","Замена передних и правых шин","Отмена замены всех шин","Замена всех шин?","Без замены передней правой шины","Замена левой или правой шины"})Check(PitPlan.Parse(unclear)==null);
var packFrame=new Dictionary<string,double>{{"CarLeftRight",3},{"PlayerCarIdx",1},{"LapDistPct",.9995},{"CarIdxLapDistPct0",.00025},{"CarIdxOnPitRoad0",0}};
Check(Math.Abs(Proximity.Read(packFrame,4000).First-3)<.001);
packFrame["CarIdxLapDistPct2"]=.999;packFrame["CarIdxOnPitRoad2"]=0;
Check(double.IsNaN(Proximity.Read(packFrame,4000).First));
packFrame["CarLeftRight"]=4;Check(double.IsNaN(Proximity.Read(packFrame,4000).First));
packFrame["CarLeftRight"]=6;var pairReading=Proximity.Read(packFrame,4000);
Check(Math.Abs(pairReading.First-3)<.001&&Math.Abs(pairReading.Second+2)<.001);
Check(double.IsNaN(Proximity.Read(packFrame,0).First));
const string complex="Коли заїду в бокси, заміни тільки передні шини";
Check(PhraseBook.ExtendedOrder(complex)?.Plan==new PitPlan(3));
Check(PhraseBook.ExtendedOrder("Я хочу, чтобы ты заменил переднюю правую шину")?.Plan==new PitPlan(2));
Check(PhraseBook.ExtendedOrder("When I pit, add twenty liters for me")==new Order(2,20));
foreach(string unsafeText in new[]{"додай 20 або 30 літрів","when I pit add 20 liters?","if wet add 20 liters","не заправ 20 літрів","я вже залив 20 літрів","я заменил переднюю правую шину","I want you to add 20 liters and replace front tires","when i pit add 20","коли заїду в бокси, нічого не міняй","скасуй усе"})
    Check(PhraseBook.ExtendedOrder(unsafeText)==null);
foreach(var phrase in new[]{"Дозправь по плану плюс круг","дозаправь по плану плюс один круг","Заправ за планом плюс коло","залий до фінішу із запасом на одне коло","refuel to finish plus one lap","по плану заправь","на следующем пит-стопе долей по плану плюс 1 круг"})Check(RaceIntent.Planned(phrase));
foreach(var phrase in new[]{"не дозаправь по плану","заправь по плану?","долей по плану плюс два круга","заправь по плану 20 литров","заправ до фінішу або 20 літрів","сколько надо дозаправить","как думаешь заправить по плану","плюс круг","если дождь заправь по плану"})Check(!RaceIntent.Planned(phrase));
foreach(var (phrase,topic) in new[]{("сколько надо дозаправить","needed"),("сколько мне не хватает топлива до финиша","needed"),("скільки потрібно долити","needed"),("какие мы выедем после пита","rejoin"),("на якому місці опинимось після піту","rejoin"),("какое время пита","duration"),("how long was my last stop","duration"),("які пошкодження","damage"),("что у нас по повреждениям","damage"),("сколько потеряем на пите","loss")})Check(RaceIntent.Topic(phrase)==topic);
foreach(var (key,uk,ru,en) in new[]{
 ("fuel","що там у баку","что там в баке","how much juice is left in the tank"),
 ("fuel consumption","скільки я в середньому витрачаю пального на коло","сколько топлива расходую за круг","how much gas do I burn per lap"),
 ("next driver","хто наступний пілот","кто следующий пилот","who is the next driver"),
 ("optional repair","додатковий ремонт","дополнительный ремонт","optional repair"),
 ("fuel consumption","скільки спалюю за коло","сколько жрёт машина на круг","what is my average fuel burn"),
 ("enough fuel to finish","чи дотягнемо на цьому пальному до фінішу","доедем до финиша на этом топливе","can we make it to the flag on fuel"),
 ("needed","скільки бензину треба долити","сколько горючего нужно долить","how much do we need to add"),
 ("fuel saving","яка економія до фінішу","сколько экономить на круге","how much fuel should we save"),
 ("position","якими їдемо в класі","какими едем в классе","where are we running"),
 ("behind","який відрив від машини позаду","кто меня догоняет","gap to the car behind"),
 ("ahead","скільки до машини попереду","кто впереди","how close is the car in front"),
 ("best lap","мій рекорд кола","лучший круг","personal best lap"),
 ("last lap","час крайнього кола","за сколько проехал прошлый круг","what was my previous lap"),
 ("laps to go","скільки кіл до кінця","сколько кругов осталось","how many laps remain"),
 ("laps completed","скільки кіл подолали","сколько кругов завершено","laps completed"),
 ("tire temperature","чи прогрілися покришки","как нагрелась резина","how hot are my tyres"),
 ("tire wear","чи жива гума","остался ли протектор","how is the rubber holding up"),
 ("weather","температура асфальту","как там с дождём","is the track wet"),
 ("pit menu","що замовлено в боксах","что выбрано на пите","what is selected in the pit menu"),
 ("pit lane open","чи відкритий піт","пит открыт","is pit lane open"),
 ("last pitstop","скільки часу стояв у боксах","время последнего пита","last pit stop duration"),
 ("loss","скільки втрачу на піті","сколько потеряю в боксах","what does a pit stop cost"),
 ("rejoin","де опинимось після піту","какими выедем после пита","where will we rejoin after pitting"),
 ("damage","що пошкоджено","что у нас сломано","is the car damaged")
}){
    foreach(string line in new[]{uk,ru,en})
        foreach(string prefix in new[]{"","PitWall, ","Engineer, "}){
            var got=RaceLexicon.Ask(prefix+line+"?");
            if(got!=key)throw new Exception($"Intent '{line}' got '{got}' expected '{key}'");
            Check(got==key);
        }
}
foreach(string request in new[]{"хлопці, поміняйте передню пару","ребята, замените оба передних","crew, swap both front tyres","на ближайшем пите поставьте пару передних","командо, замініть обидва передні колеса"}){
    Check(PitPlan.Parse(request)?.Plan==new PitPlan(3));
    Check(PitPlan.Parse(request+"?")==null);
}
foreach(string request in new[]{"залиш гуму як є","ребята, резину не трогай","keep current tyres","stay on these tires"})Check(PitPlan.Parse(request)==new Order(7));
foreach(string request in new[]{"заправте двадцять літрів","ребята, долейте двадцать литров","crew, top me up with twenty litres"})Check(PitPlan.Parse(request)==new Order(2,20));
foreach(string request in new[]{"не залейте 20 литров","crew, do not swap both front tyres","якщо сухо замініть обидва передні","скільки залити 20 літрів","залейте 20 или 30 литров","add 20 liters unless it rains","top up with 20 or 30 liters","скажи чи варто заправити 30 літрів"})Check(PitPlan.Parse(request)==null&&PhraseBook.ExtendedOrder(request)==null&&!RaceIntent.Planned(request));
foreach(string request in new[]{"відкоти останню зміну","отмени последнее действие","undo that"})Check(PitChange.Requested(request)&&!PitChange.Requested(request+"?"));
Check(Sim.ValidService(2,20)&&Sim.ValidService(6,175)&&!Sim.ValidService(2,0)&&!Sim.ValidService(13,0)&&!Sim.ValidService(2,-5)&&!Sim.ValidService(7,100));
string[] inputs={"Яка в мене витрата пального на коло?","Сколько топлива осталось?","Where are we running?","Долейте двадцать литров","Заміни праве переднє колесо","Keep current tyres"};
var timings=new double[1200];
for(int j=0;j<timings.Length;j++){
    string input=inputs[j%inputs.Length];
    long started=System.Diagnostics.Stopwatch.GetTimestamp();
    if(RaceLexicon.IsQuestion(input))Check(RaceLexicon.Ask(input).Length>0);
    else Check(PitPlan.Parse(input)!=null);
    timings[j]=System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMicroseconds;
}
Array.Sort(timings);
Console.WriteLine($"Parser microseconds (mixed text, 1200 runs): median {timings[600]:F1} p95 {timings[1140]:F1}");
// Same mapped buffers and deltas for the scalar and bulk readers.
using(var mapping=MemoryMappedFile.CreateNew(null,65536))
using(var map=mapping.CreateViewAccessor())
using(var fast=new Telemetry())
using(var scalar=new Sim()){
    typeof(Sim).GetField("view",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(scalar,map);
    string[] fields=["FuelLevel","IsOnTrack","CarLeftRight","PlayerCarIdx","LapDistPct","IsReplayPlaying","OnPitRoad","CarIdxLapDistPct","CarIdxOnPitRoad"];
    map.Write(4,1);map.Write(36,512);map.Write(24,fields.Length);map.Write(28,128);map.Write(32,1);map.Write(52,4096);
    for(int j=0;j<fields.Length;j++){
        int addr=128+j*144;
        map.Write(addr,new[]{4,1,2,2,4,1,1,4,1}[j]);map.Write(addr+4,j==8?320:j==7?64:j*8);map.Write(addr+8,j>=7?64:1);
        map.WriteArray(addr+16,System.Text.Encoding.ASCII.GetBytes(fields[j]),0,fields[j].Length);
    }
    var header=System.Text.Encoding.ASCII.GetBytes("TrackLength: 4 km\n");
    map.WriteArray(8192,header,0,header.Length);map.Write(16,header.Length);map.Write(20,8192);map.Write(12,1);
    map.Write(4104,(byte)1);map.Write(4112,3);map.Write(4120,0);
    for(int j=0;j<64;j++)map.Write(4160+j*4,j==0?.5f:j/200f);
    map.Write(48,1);scalar.Read();
    var oldUs=new double[5000];var bulkUs=new double[5000];
    for(int j=0;j<5100;j++){
        map.Write(48,j+2);map.Write(4412,.5f+(j%101-50)/40000f);
        long startTime=System.Diagnostics.Stopwatch.GetTimestamp();var old=scalar.RadarSample();
        long mid=System.Diagnostics.Stopwatch.GetTimestamp();var current=fast.Sample(map,j*16L);
        long endTime=System.Diagnostics.Stopwatch.GetTimestamp();
        Check(old==current&&current?.Right==1&&Math.Abs(current.First-(j%101-50)*.1)<.001);
        if(j>=100){
            oldUs[j-100]=System.Diagnostics.Stopwatch.GetElapsedTime(startTime,mid).TotalMicroseconds;
            bulkUs[j-100]=System.Diagnostics.Stopwatch.GetElapsedTime(mid,endTime).TotalMicroseconds;
        }
    }
    map.Write(4408,.5003f);Check(double.IsNaN(fast.Sample(map,81600).First));
    map.Write(4478,(byte)1);Check(double.IsFinite(fast.Sample(map,81600).First));
    map.Write(4112,4);Check(double.IsNaN(fast.Sample(map,81600).First));
    map.Write(4112,1);Check(!fast.Sample(map,81600).Occupied);
    Array.Sort(oldUs);Array.Sort(bulkUs);
    Console.WriteLine($"64-car microseconds scalar median {oldUs[2500]} p95 {oldUs[4750]} bulk median {bulkUs[2500]} p95 {bulkUs[4750]}");
}
int checkedPhrases=0;
foreach(var item in CommandGuide.Entries){
    Check(item.Examples.Length==3&&item.Replies.Length==3&&item.Replies.All(s=>s.Length>0));
    foreach(var phrase in item.Examples.SelectMany(s=>s)){
        checkedPhrases++;
        bool ok=item.Key switch{
            "@intro" or "@name"=>true,
            "@plan"=>RaceIntent.Planned(phrase),
            "@undo"=>PitChange.Requested(phrase),
            _ when item.Action=>PitPlan.Parse(phrase) is Order parsed&&parsed==PitPlan.Parse(item.Key[1..])&&!RaceLexicon.IsQuestion(phrase),
            _=>CommandGuide.Topic(Radio.Clean(phrase))==item.Key&&PitPlan.Parse(phrase)==null
        };
        if(!ok)throw new Exception("Guide mismatch "+phrase+" -> "+item.Key);
        Check(ok);
        if(item.Action)Check(PitPlan.Parse(phrase+"?")==null&&!RaceIntent.Planned(phrase+"?")&&!PitChange.Requested(phrase+"?"));
    }
}
Console.WriteLine($"Phrase guide {CommandGuide.Entries.Count} intents, {checkedPhrases} examples");
foreach(string orderText in new[]{"перевзуйте передні шини","поміняймо передні колеса","переобуйте передние шины","замініть front tires","replace the tyres on the front axle"}){
    Check(PitPlan.Parse(orderText)?.Plan?.Mask==3);
    Check(PitPlan.Parse(orderText+"?")==null);
}
var dialogState=new RadioContext();
dialogState.Set("fuel",1000);
Check(dialogState.Follow("а до фінішу вистачить",3000)=="enough fuel to finish");
Check(dialogState.Follow("а до финиша хватит",3000)=="enough fuel to finish");
Check(dialogState.Follow("and in laps",3000)=="fuel range");
Check(dialogState.Follow("and in laps",31000)=="");
foreach(var phrase in new[]{"Тоді заправ із запасом на два кола","Тогда заправь с запасом на два круга","Then refuel with two extra laps"}){
    Check(RadioContext.Reserve(phrase,true)==2&&RadioContext.Reserve(phrase,false)==0);
    Check(RadioContext.Reserve(phrase+"?",true)==0);
}
Check(RadioContext.Reserve("долей по плану плюс два круга",false)==2);
foreach(var invalid in new[]{"не заправ із запасом на два кола","тогда плюс два круга","тоді заправ плюс 6 кіл","refuel to finish plus two or three laps","refuel with zero laps","fuel remaining"})Check(RadioContext.Reserve(invalid,true)==0);
Check(RadioContext.Litres(12,18.5,2.5,100,2)==17);
Check(RadioContext.Litres(12,18.5,2.5,30,2)==-1);
Check(RadioContext.Litres(12,double.NaN,2.5,100,1)==-1);
Check(RadioContext.Litres(3,20,2.5,80,2)==0);
Check(RadioContext.Approximate("скільки пальног")=="fuel");
Check(RadioContext.Approximate("last lpa")=="last lap");
Check(RadioContext.Approximate("какая погод")=="weather");
Check(RadioContext.Approximate("заправ 20")=="");
Check(RadioContext.CanAlias("мій маячок")&&!RadioContext.CanAlias("не міняй гуму")&&!RadioContext.CanAlias("add 20"));
var raceCoach=new RaceCoach();
var pulse=new RacePulse(4,110,2,30,10,15,.1,.05);
Check(raceCoach.Update(pulse,1000,2,255,true)==null);
Check(raceCoach.Update(pulse with{Lap=5,Best=109},2000,2,255,true)?.Kind==3);
Check(raceCoach.Update(pulse with{Lap=6,Temp=36},3000,2,255,true)==null);
Check(raceCoach.Update(pulse with{Lap=7,StintLeft=3},20000,1,255,true)?.Kind==6);
Check(raceCoach.Update(pulse with{Lap=8,Catch=3},100000,0,255,true)==null);
for(int k=1;k<8;k++){
    var coachTest=new RaceCoach();
    coachTest.Update(pulse,0,3,1<<k,true);
    var changedPulse=pulse with{Lap=5,Best=109,Burn=2.2,Temp=34,StintLeft=1,Catch=2,Pace=.4};
    Check(coachTest.Update(changedPulse,50000,3,1<<k,true)?.Kind==k);
    Check(coachTest.Update(changedPulse,100000,3,1<<k,true)==null);
    Check(coachTest.Update(changedPulse with{Lap=6},150000,3,1<<k,false)==null);
}
Console.WriteLine($"Total verified: {count}");
