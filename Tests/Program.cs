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
