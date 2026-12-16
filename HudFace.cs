using System.Windows;
using System.Windows.Media;
using System.Globalization;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Input;

sealed class HudFace(int kind):FrameworkElement {
    public HudOptions O;
    public HudFrame F;
    public double Delta;
    static readonly Typeface normal=new("Segoe UI"),bold=new("Segoe UI Semibold"),digits=new("Consolas");
    readonly Dictionary<string,SolidColorBrush> colors=[];
    readonly Dictionary<(string,double,double,string,bool,bool,double),FormattedText> labels=[];
    const string white="#F0F5FF",grey="#A5B6CF";
    Brush Ink(string hex){
        if(!colors.TryGetValue(hex,out var b)){
            b=new((Color)ColorConverter.ConvertFromString(hex));b.Freeze();colors[hex]=b;
        }
        return b;
    }
    bool Col(int bit)=>(O.Columns&(1<<bit))!=0;
    int TableWidth=>206+(kind==2?67:0)+(Col(0)?52:0)+(Col(1)?65:0)+(Col(2)?83:0)+(Col(3)?83:0)+(Col(4)?57:0);
    public Size Bounds=>kind switch{0=>new(484,72),1=>new(278,76),2 or 3=>new(TableWidth,65+O.Rows*27),4=>new(350,72),_=>new(216,72)};
    public static string Time(double v)=>v is >0 and <86400?TimeSpan.FromSeconds(v).ToString(v>=3600?@"h\:mm\:ss\.fff":@"m\:ss\.fff"):"—";
    static string Clock(double v)=>v is >=0 and <604800?TimeSpan.FromSeconds(v).ToString(v>=86400?@"d\.hh\:mm\:ss":@"hh\:mm\:ss"):"—";
    static string Value(double v,string unit)=>double.IsFinite(v)?v.ToString("0.#")+unit:"—";
    protected override void OnRender(DrawingContext dc){
        if(O==null||F==null)return;
        var size=Bounds;
        double w=size.Width,h=size.Height;
        string a=O.Accent;
        string T(string ua,string en,string ru)=>O.T(ua,en,ru);
        double dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
        void Box(double x,double y,double width,double height,string fill,double radius=0){
            if(width>0)dc.DrawRoundedRectangle(Ink(fill),null,new(x,y,width,height),radius,radius);
        }
        void Txt(string text,double x,double y,double width,double fs=13,string color=white,bool number=false,bool strong=false){
            if(string.IsNullOrEmpty(text))text="—";
            var key=(text,width,fs,color,number,strong,dpi);
            if(!labels.TryGetValue(key,out var ft)){
                ft=new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,number?digits:strong?bold:normal,fs,Ink(color),dpi){
                    MaxTextWidth=width,MaxLineCount=1,Trimming=TextTrimming.CharacterEllipsis};
                if(labels.Count>=512)labels.Clear();
                if(kind!=1||!number||fs<20)labels[key]=ft;
            }
            dc.DrawText(ft,new(x,y));
        }
        void Metric(double x,double width,string label,string value,string color=white){
            Txt(label,x,10,width,11,grey,strong:true);Txt(value,x,30,width,19,color,true);
        }
        dc.PushOpacity(O.Opacity*.01);Box(0,0,w,h,O.Back,9);dc.Pop();
        Box(0,12,3,h-24,a,1.5);
        var me=F.Me;
        int sof=kind!=0?0:HudDriver.Strength(F.Rows.Where(r=>!O.Own||me==null||r.Car.Group==me.Car.Group).Select(r=>r.Car));
        if(kind==0){
            Metric(15,71,T("МІСЦ.","LOCAL","МЕСТН."),DateTime.Now.ToString("HH:mm"));
            Metric(88,97,T("ТРЕК","TRACK","ТРЕК"),Clock(F.Clock));
            Metric(189,126,T("ЗАЛИШИЛОСЬ","REMAINING","ОСТАЛОСЬ"),Clock(F.Left),a);
            Metric(318,81,O.Own?"SoF · CLS":"SoF",sof>0?"≈"+sof:"—");
            Metric(402,76,T("ІНЦ.","INC","ИНЦ."),F.Inc>=0?F.Inc+"x":"—",F.Inc>0?"#FFC479":white);
        }else if(kind==1){
            string color=Delta<0?O.Gain:Delta>0?O.Loss:white;
            Txt(O.Rate==4?T("ОСТ. − НАЙКРАЩЕ","LAST − BEST","ПОСЛ. − ЛУЧШИЙ"):T("Δ  ДО НАЙКРАЩОГО","Δ  SESSION BEST","Δ  К ЛУЧШЕМУ"),15,12,123,11,grey,strong:true);
            Txt(O.Rate switch{0=>"LIVE",1=>"10 Hz",2=>"2 Hz",3=>"1 Hz",_=>"LAP"},15,31,80,12,a,true);
            Txt(double.IsFinite(Delta)?Delta.ToString("+0.000;-0.000;0.000",CultureInfo.InvariantCulture):"—",139,10,136,29,color,true);
            Box(15,56,248,5,"#485970",2);
            double len=double.IsFinite(Delta)?Math.Min(124,Math.Abs(Delta)*124):0;
            Box(Delta<0?139-len:139,56,len,5,color,2);Box(138,52,2,13,white);
        }else if(kind==4){
            Metric(15,49,T("КОЛО","LAP","КРУГ"),F.Lap>0?F.Lap.ToString():"—",a);
            Metric(65,102,T("ОСТАННЄ","LAST","ПОСЛ."),Time(F.Last));
            Metric(169,103,T("НАЙКРАЩЕ","BEST","ЛУЧШИЙ"),Time(F.Best),O.Gain);
            Metric(273,75,T("ПАЛЬНЕ","FUEL","ТОПЛИВО"),F.Fuel>=0?Value(F.Fuel,"L"):"—");
        }else if(kind==5){
            Metric(15,95,T("ПОВІТРЯ","AIR","ВОЗДУХ"),Value(F.Air,"°C"));
            Metric(115,98,T("АСФАЛЬТ","TRACK","АСФАЛЬТ"),Value(F.Track,"°C"),a);
        }else{
            var rows=F.Table(kind==2,O.Own,O.Rows);
            Txt(O.Title(kind).ToUpperInvariant(),14,7,145,13,a,strong:true);
            Txt(O.Own?me?.Car.ClassName??"CLS":"ALL",w-57,9,52,11,grey,true);
            void Line(HudRow r,int y){
                bool head=r==null,mine=r?.Car.Id==F.Player;
                string cc=head?grey:HudOptions.Hex(r.Car.Color)?r.Car.Color:r.Car.Group.Aggregate(0,(v,ch)=>(v*31+ch)%6) switch{
                    0=>a,1=>"#FFB15D",2=>"#9CB8FF",3=>"#EF9ED7",4=>"#D2FF63",_=>"#7CE3FC"};
                if(mine){dc.PushOpacity(.22);Box(6,y,w-12,26,a,4);dc.Pop();}
                else if(!head&&y%2==0){dc.PushOpacity(.055);Box(6,y,w-12,26,white,4);dc.Pop();}
                if(!head)Box(8,y+5,3,16,cc,1);
                int x=16;
                void Cell(string label,string s,int width,string clr=white,bool num=true){
                    Txt(head?label:s,x,y+4,width-3,head?10:13,head?grey:clr,!head&&num,mine||head);x+=width;
                }
                int pos=head?0:O.Own?r.ClassPos:r.Pos;
                Cell("P",pos>0?pos.ToString():"–",29,mine?a:white);
                Cell("#",r?.Car.Number,36,cc);
                Cell(T("ПІЛОТ","DRIVER","ПИЛОТ"),(r?.Pit==true?"PIT · ":"")+r?.Car.Name,119,mine?a:r?.Pit==true?"#FFC479":white,false);
                if(Col(4))Cell("CLS",r?.Car.ClassName,57,cc);
                if(kind==2)Cell("≈ SEC",mine?"—":!head&&double.IsFinite(r.Gap)?r.Gap.ToString("+0.00;-0.00;0.00",CultureInfo.InvariantCulture):"—",67,mine?a:white);
                if(Col(0))Cell("iR",r?.Car.Rating>0?r.Car.Rating.ToString():"—",52);
                if(Col(1))Cell("SR",r?.Car.License,65,grey);
                if(Col(2))Cell(T("ОСТ.","LAST","ПОСЛ."),head?"":Time(r.Last),83);
                if(Col(3))Cell(T("КРАЩЕ","BEST","ЛУЧШ."),head?"":Time(r.Best),83,O.Gain);
            }
            Line(null,29);
            for(int i=0;i<rows.Length;i++)Line(rows[i],55+27*i);
            if(rows.Length==0)Txt(T("Немає даних","No data","Нет данных"),16,65,w-32,13,grey);
        }
        if(O.Edit)dc.DrawRoundedRectangle(null,new Pen(Ink(a),2),new(1,1,w-2,h-2),8,8);
        if(O.Demo||O.Edit){
            Box(w/2-25,h-14,50,14,"#FFBE60",3);
            Txt(O.Edit?"✥ EDIT":"DEMO",w/2-18,h-14,43,10,"#101525",strong:true);
        }
    }
}

sealed class HudGlass:Window {
    [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr h,int key);
    [DllImport("user32.dll")] static extern int SetWindowLongW(IntPtr h,int key,int value);
    public readonly HudFace Face;
    public bool Locked=>(GetWindowLongW(new WindowInteropHelper(this).Handle,-20)&0x20)!=0;
    public HudGlass(int kind,HudOptions o,HudPoint pos,Action<HudPoint> save){
        Title="PitWall HUD "+kind;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;
        Background=Brushes.Transparent;ShowActivated=false;ShowInTaskbar=false;Topmost=true;
        Face=new(kind){O=o};var b=Face.Bounds;
        double scale=o.Size/100d;
        Width=b.Width*scale;Height=b.Height*scale;
        Face.Width=b.Width;Face.Height=b.Height;Face.LayoutTransform=new ScaleTransform(scale,scale);
        Content=Face;
        var area=SystemParameters.WorkArea;
        Left=pos?.X??kind switch{2=>area.Right-Width-16,3 or 4=>area.Left+16,5=>area.Right-Width-16,_=>area.Left+(area.Width-Width)/2};
        Top=pos?.Y??kind switch{0=>area.Top+12,1=>area.Top+94,2=>area.Bottom-Height-18,3=>area.Top+106,4=>area.Bottom-Height-18,_=>area.Top+12};
        Left=Math.Clamp(Left,SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenLeft+Math.Max(0,SystemParameters.VirtualScreenWidth-Width));
        Top=Math.Clamp(Top,SystemParameters.VirtualScreenTop,SystemParameters.VirtualScreenTop+Math.Max(0,SystemParameters.VirtualScreenHeight-Height));
        SourceInitialized+=(_,_)=>{
            if(o.Edit)return;
            var h=new WindowInteropHelper(this).Handle;
            SetWindowLongW(h,-20,GetWindowLongW(h,-20)|0x20|0x08000000|0x80);
        };
        if(o.Edit){
            Cursor=Cursors.SizeAll;
            MouseLeftButtonDown+=(_,e)=>{
                if(e.LeftButton!=MouseButtonState.Pressed)return;
                try{DragMove();save(new(Left,Top));}catch(InvalidOperationException){}
            };
        }
    }
}
sealed record HudPoint(double X,double Y);
