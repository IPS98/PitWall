using System.IO.MemoryMappedFiles;
using System.Reflection;
int count=0;
void Check(bool ok){if(!ok)throw new Exception("Failed test "+(count+1));count++;}
foreach(string s in new[]{"Дозаправка 20 літрів.","Заправ двадцять літрів!","Add 20 liters","Заправь двадцать литров"})Check(Radio.Parse(s)==new Order(2,20));
foreach(string s in new[]{"не заправ 20","заправ 2.5","add 20 or 30","add 0","fuel 151","не міняй гуму і заправ 10","do not add 20","заправ мінус 2"})Check(Radio.Parse(s)==null);
Check(Radio.Parse("Не міняй гуму.")==new Order(7));
Check(Radio.Verified(new(7),16,10));
Check(!Radio.Verified(new(7),17,10));
Check(!Radio.Verified(new(2,20),16,12));
Check(Radio.Verified(new(2,20),16,20));
Check(!Radio.Verified(new(2,20),0,20));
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
var mock=new MockModel();
var assistant=new Engineer(new HttpClient(mock));
for(int i=0;i<6;i++){
 string answer=assistant.Ask("qwen3:4b","pace "+i,"position=3","uk","brief").GetAwaiter().GetResult();
 Check(answer=="advice");
}
Check(mock.Count==8);
Check(mock.Client=="127.0.0.1");
Check(mock.SystemMessage.Contains("position=3"));
var plan=FuelPlan.Create(100,20,80,2.5);
Check(plan.Total==233);Check(plan.First==77);Check(plan.Stops==4);
Check(FuelPlan.Create(8,30,80,2.5).Stops==0);
Check(FuelPlan.Create(8,10,0,2.5)==null);
Console.WriteLine($"Total verified: {count}");
class MockModel:HttpMessageHandler{
 public int Count;
 public string Client,SystemMessage;
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){
    Client=request.RequestUri.Host;
    using var json=System.Text.Json.JsonDocument.Parse(await request.Content.ReadAsStringAsync(token));
    var msgs=json.RootElement.GetProperty("messages");Count=msgs.GetArrayLength();SystemMessage=msgs[0].GetProperty("content").GetString();
    return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new StringContent("""{"message":{"content":"advice"}}""")};
 }
}
