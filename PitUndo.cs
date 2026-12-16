// Only service flags and selected litres, never the car's actual fuel level.
record PitMenu(int Flags,double Fuel,int Compound=-1,double[] Pressures=null){
 public static PitMenu Read(Dictionary<string,double> data){
    var f=data.GetValueOrDefault("PitSvFlags",double.NaN);
    return f is >=0 and <=127?new((int)f,data.GetValueOrDefault("PitSvFuel",double.NaN),(int)data.GetValueOrDefault("PitSvTireCompound",-1),PitPlan.Keys.Select(k=>data.GetValueOrDefault(k,double.NaN)).ToArray()):null;
 }
 public void Write(Dictionary<string,double> data){
    data["PitSvFlags"]=Flags;data["PitSvFuel"]=Fuel;data["PitSvTireCompound"]=Compound;
    if(Pressures!=null)for(int i=0;i<4;i++)data[PitPlan.Keys[i]]=Pressures[i];
 }
 public bool Matches(PitMenu other)=>other!=null&&Flags==other.Flags&&Compound==other.Compound&&((Flags&16)==0||Math.Abs(Fuel-other.Fuel)<.1)
    &&(Pressures==null||other.Pressures!=null&&Pressures.Zip(other.Pressures,(a,b)=>a.Equals(b)||Math.Abs(a-b)<.51).All(x=>x));
 public PitMenu Apply(Order o){
    if(o.Mode is >=3 and <=6){
        var p=Pressures?.ToArray();
        if(o.Liters>0&&p!=null)p[o.Mode-3]=o.Liters;
        return this with{Flags=Flags|1<<(o.Mode-3),Pressures=p};
    }
    return o.Mode switch{
        0=>this with{Flags=0},7=>this with{Flags=Flags&~15},11=>this with{Flags=Flags&~16},
        2=>this with{Flags=Flags|16,Fuel=o.Liters},1=>this with{Flags=Flags|32},8=>this with{Flags=Flags|64},
        9=>this with{Flags=Flags&~32},10=>this with{Flags=Flags&~64},12=>this with{Compound=o.Liters},
        _=>throw new ArgumentException()};
 }
 public List<Order> RestoreFrom(PitMenu current){
    List<Order> steps=[];
    if(current==null)return steps;
    if(Compound!=current.Compound){if(Compound<0)return [];steps.Add(new(12,Compound));}
    int active=current.Flags&15;
    for(int i=0;i<4;i++)if(Pressures!=null&&current.Pressures!=null&&!Pressures[i].Equals(current.Pressures[i])&&!(Math.Abs(Pressures[i]-current.Pressures[i])<.51)){
        if(!(Pressures[i] is >=50 and <=500)||Math.Abs(Pressures[i]-Math.Round(Pressures[i]))>.5)return [];
        steps.Add(new(3+i,(int)Math.Round(Pressures[i])));active|=1<<i;
    }
    if((active&~Flags)!=0){steps.Add(new(7));active=0;}
    for(int i=0;i<4;i++)if((Flags&~active&(1<<i))!=0)steps.Add(new(3+i));
    if((Flags&16)!=0){
        if((current.Flags&16)==0||Math.Abs(current.Fuel-Fuel)>=.1){
            if(!(Fuel is >=1 and <=999)||Math.Abs(Math.Round(Fuel)-Fuel)>.01)return [];
            steps.Add(new(2,(int)Math.Round(Fuel)));
        }
    }else if((current.Flags&16)!=0)steps.Add(new(11));
    if(((Flags^current.Flags)&32)!=0)steps.Add(new((Flags&32)!=0?1:9));
    if(((Flags^current.Flags)&64)!=0)steps.Add(new((Flags&64)!=0?8:10));
    return steps;
 }
}
record PitChange(PitMenu Before,PitMenu After,long Until){
 public bool Valid(PitMenu current,long now)=>now<Until&&After.Matches(current);
 public static bool Requested(string text)=>!text.TrimEnd().EndsWith('?')&&Radio.Clean(text) is
    "скасуй" or "скасувати" or "скасуй останню зміну" or "скасуй останню команду" or "відміни останню команду" or "відхили останню зміну" or "поверни як було" or
    "отмена" or "отмени" or "отмени последнее изменение" or "отмени последнюю команду" or "верни как было" or
    "відкоти останню зміну" or "скасуй попередню команду" or "поверни попередні налаштування" or "відміни останню зміну" or
    "откати последнее изменение" or "отмени предыдущую команду" or "верни предыдущие настройки" or "отмени последнее действие" or
    "undo that" or "undo my last command" or "revert last change" or "roll that back" or "undo" or "undo last change" or "undo last command" or "cancel" or "cancel last command";
}
