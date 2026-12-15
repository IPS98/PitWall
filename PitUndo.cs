// Only service flags and selected litres, never the car's actual fuel level.
record PitMenu(int Flags,double Fuel){
 public static PitMenu Read(Dictionary<string,double> data){
    var f=data.GetValueOrDefault("PitSvFlags",double.NaN);
    return f is >=0 and <=127?new((int)f,data.GetValueOrDefault("PitSvFuel",double.NaN)):null;
 }
 public bool Matches(PitMenu other)=>other!=null&&Flags==other.Flags&&((Flags&16)==0||Math.Abs(Fuel-other.Fuel)<.1);
 public PitMenu Apply(Order o)=>o.Mode switch{
    0=>new(0,Fuel),7=>new(Flags&~15,Fuel),11=>new(Flags&~16,Fuel),
    2=>new(Flags|16,o.Liters),1=>new(Flags|32,Fuel),8=>new(Flags|64,Fuel),
    >=3 and <=6=>new(Flags|(1<<(o.Mode-3)),Fuel),_=>throw new ArgumentException()};
 public List<Order> RestoreFrom(PitMenu current){
    List<Order> steps=[];
    if(current==null||(current.Flags&~Flags&~16)!=0)return steps;
    if((Flags&16)!=0){
        if((current.Flags&16)==0||Math.Abs(current.Fuel-Fuel)>=.1){
            if(!(Fuel is >=1 and <=999)||Math.Abs(Math.Round(Fuel)-Fuel)>.01)return steps;
            steps.Add(new(2,(int)Math.Round(Fuel)));
        }
    }else if((current.Flags&16)!=0)steps.Add(new(11));
    int missing=Flags&~current.Flags;
    for(int i=0;i<4;i++)if((missing&(1<<i))!=0)steps.Add(new(3+i));
    if((missing&32)!=0)steps.Add(new(1));
    if((missing&64)!=0)steps.Add(new(8));
    return steps;
 }
}
record PitChange(PitMenu Before,PitMenu After,long Until){
 public bool Valid(PitMenu current,long now)=>now<Until&&After.Matches(current);
 public static bool Requested(string text)=>!text.TrimEnd().EndsWith('?')&&Radio.Clean(text) is
    "скасуй" or "скасувати" or "скасуй останню зміну" or "скасуй останню команду" or "відміни останню команду" or "відхили останню зміну" or "поверни як було" or
    "отмена" or "отмени" or "отмени последнее изменение" or "отмени последнюю команду" or "верни как было" or
    "undo" or "undo last change" or "undo last command" or "cancel" or "cancel last command";
}
