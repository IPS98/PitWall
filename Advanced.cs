public partial class PitWindow {
 PitMenu advancedTarget;
 string DescribePlan(PitPlan p){
    List<string> words=[];
    var wheels=PitPlan.Wheels[Math.Max(0,OutputLang.SelectedIndex)];
    if(p.Compound>=0)words.Add(p.Compound==1?L("дощові","wet tires","дождевые"):L("сліки","slicks","слики"));
    if(p.Mask==0)words.Add(Describe(new(7)));
    else if(p.Mask>0){
        int index=Array.IndexOf(PitPlan.Masks,p.Mask);
        string wheel=wheels[index];
        words.Add(index<4?L("Тільки "+wheel+" колесо",wheel+" tire only","Только "+wheel+" колесо"):
            index==8?L("Усі шини","All tires","Все шины"):L("Тільки "+wheel+" шини",wheel+" tires only","Только "+wheel+" шины"));
    }
    if(p.Wheel>=0)words.Add(wheels[p.Wheel]+" "+p.Pressure+L(" кілопаскалів"," kilopascals"," килопаскалей"));
    if(p.Fuel>=0)words.Add(Describe(p.Fuel==0?new(11):new(2,p.Fuel)));
    if(p.Repair>=0)words.Add(p.Repair==1?L("швидкий ремонт","fast repair","быстрый ремонт"):L("без швидкого ремонту","no fast repair","без быстрого ремонта"));
    if(p.Glass>=0)words.Add(p.Glass==1?L("очистити скло","clean windshield","очистить стекло"):L("скло не чистити","no tear off","стекло не чистить"));
    return string.Join(", ",words);
 }
 void ApplyAdvanced(Order order){
    var plan=order.Plan;
    var before=PitMenu.Read(d);
    int compound=plan.Compound<0?-1:demo?plan.Compound:sim.Info.IndexFor(plan.Compound==1);
    if(before==null||(!demo&&(D("IsOnTrack")!=1||D("OnPitRoad")!=0||D("IsReplayPlaying")!=0))
       ||(plan.Wheel>=0&&!(before.Pressures[plan.Wheel]>0))
       ||(plan.Compound>=0&&(compound<0||before.Compound<0))
       ||(plan.Fuel>0&&((Tank>0&&plan.Fuel>Tank)||(sim.Info.Tank>0&&plan.Fuel>sim.Info.Tank)))){
        Say(L("План недоступний. Перевір авто та піт-меню.","Plan unavailable. Check car and pit menu.","План недоступен. Проверь авто и пит-меню."));return;
    }
    var steps=plan.Steps(compound);
    var target=steps.Aggregate(before,(state,step)=>state.Apply(step));
    if(target.Matches(before)){Say(L("Вже налаштовано.","Already set.","Уже настроено."));return;}
    if(demo){target.Write(d);lastChange=new(before,target,Now+60000);Render();Say(Applied(order));return;}
    lastChange=null;sentMenu=before;sentTick=D("_tick");restoreTarget=null;
    foreach(var step in steps)if(!sim.Send(step.Mode,step.Liters)){
        Say(L("Можлива часткова зміна. Перевір піт-меню.","Possible partial change. Check pit menu.","Возможна частичная смена. Проверь пит-меню."));return;
    }
    checking=order;advancedTarget=target;deadline=Now+3000;
    Reply.Text=L("Перевіряю піт-меню…","Checking pit menu…","Проверяю пит-меню…");
 }
}
