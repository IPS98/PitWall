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
    static readonly Typeface normal=new(new FontFamily("Arial"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),bold=new(new FontFamily("Arial Black, Arial"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),
        digits=new(new FontFamily("Arial"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
    readonly Dictionary<string,SolidColorBrush> colors=[];
    readonly Dictionary<(string,double,double,string,bool,bool,double),FormattedText> labels=[];
    const string white="#FAFAFA",grey="#A6A9B2";
    SolidColorBrush Ink(string hex){
        if(!colors.TryGetValue(hex,out var b)){
            b=new((Color)ColorConverter.ConvertFromString(hex));b.Freeze();colors[hex]=b;
        }
        return b;
    }
    bool Col(int bit)=>(O.Columns&(1<<bit))!=0;
    int OtherWidth=>81+(O.Logos?34:0)+(kind==2?72:O.ShowGap?80:0)+(Col(0)?58:0)+(Col(1)?71:0)+(Col(2)?98:0)+(Col(3)?98:0);
    int TableWidth=>Math.Max(kind==3?515:0,OtherWidth+145);
    public Size Bounds=>kind switch{1=>new(278,76),2 or 3=>new(TableWidth,(kind==3?138:74)+O.Rows*33),4=>new(402,77),_=>throw new ArgumentOutOfRangeException()};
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
            Txt(label,x,10,width,11,grey,strong:true);Txt(value,x,27,width,21,color,true);
        }
        dc.PushOpacity(O.Opacity*.01);Box(0,0,w,h,O.Back,4);dc.Pop();
        if(kind is not (2 or 3))Box(0,0,4,h,a);
        var me=F.Me;
        if(kind==1){
            string color=Delta<0?O.Gain:Delta>0?O.Loss:white;
            Txt(O.Rate==4?T("ОСТ. − КРАЩЕ","LAST − BEST","ПОСЛ. − ЛУЧШ."):T("Δ НАЙКРАЩЕ","Δ  SESSION BEST","Δ  К ЛУЧШЕМУ"),15,12,123,11,grey,strong:true);
            Txt(O.Rate switch{0=>T("НАЖИВО","LIVE","ОНЛАЙН"),1=>"10 "+T("Гц","Hz","Гц"),2=>"2 "+T("Гц","Hz","Гц"),3=>"1 "+T("Гц","Hz","Гц"),_=>T("КОЛО","LAP","КРУГ")},15,31,80,12,a,true);
            Txt(double.IsFinite(Delta)?Delta.ToString("+0.000;-0.000;0.000",CultureInfo.InvariantCulture):"—",139,10,136,27,color,true);
            Box(15,56,248,5,"#485970",2);
            double len=double.IsFinite(Delta)?Math.Min(124,Math.Abs(Delta)*124):0;
            Box(Delta<0?139-len:139,56,len,5,color,2);Box(138,52,2,13,white);
        }else if(kind==4){
            Metric(15,49,T("КОЛО","LAP","КРУГ"),F.Lap>0?F.Lap.ToString():"—",a);
            Metric(65,125,T("ОСТАННЄ","LAST","ПОСЛ."),Time(F.Last));
            Metric(192,125,T("НАЙКРАЩЕ","BEST","ЛУЧШИЙ"),Time(F.Best),O.Gain);
            Metric(318,82,T("ПАЛЬНЕ","FUEL","ТОПЛИВО"),F.Fuel>=0?Value(F.Fuel,T(" л"," L"," л")):"—");
        }else{
            var rows=F.Table(kind==2,O.Own,O.Rows);
            var records=F.Rows.Where(r=>r.Best is >0 and <86400).GroupBy(r=>r.Car.Group).ToDictionary(g=>g.Key,g=>g.Min(r=>r.Best));
            dc.PushOpacity(.72);Box(0,0,w,35,"#060608");dc.Pop();
            Box(0,0,5,35,a);
            Txt(O.Title(kind).ToUpperInvariant(),14,6,138,16,white,strong:true);
            if(F.Live&&w>460)Txt("● LIVE",151,10,65,12,O.Gain,strong:true);
            int offset=kind==3?64:0;
            string field=O.Own?T("МІЙ КЛАС","MY CLASS","МОЙ КЛАСС"):T("УСІ","ALL","ВСЕ");
            Txt(field,w-96,10,93,11,a,strong:true);
            if(kind==3){
                int sof=HudDriver.Strength(F.Rows.Where(r=>!O.Own||me==null||r.Car.Group==me.Car.Group).Select(r=>r.Car));
                Txt(T("ПК","PC","ПК")+"  "+DateTime.Now.ToString("HH:mm"),w-300,9,87,14,white,true);
                Txt(T("Трек","Sim","Трек")+"  "+Clock(F.Clock),w-212,9,114,14,white,true);
                dc.PushOpacity(.94);Box(0,35,w,63,"#101217");dc.Pop();
                double unit=(w-22)/5.95;
                Box(5,39,unit*1.95-6,55,a,4);
                void Stat(int i,string label,string value,string color=white){
                    double x=11+(i==0?0:i+.95)*unit,span=unit*(i==0?1.95:1);
                    if(i>0){dc.PushOpacity(.24);Box(x-7,45,1,40,grey);dc.Pop();}
                    var accent=Ink(a).Color;
                    string contrast=accent.R*.3+accent.G*.59+accent.B*.11>140?"#080B0E":white;
                    Txt(label,x,43,span-9,11,i==0?contrast:grey,strong:true);
                    Txt(value,x,59,span-10,i==0?(value.Length>8?21:29):18,i==0?contrast:color,true);
                }
                Stat(0,T("ЗАЛИШОК","TIME LEFT","ОСТАЛОСЬ"),Clock(F.Left),a);
                Stat(1,"SoF",sof>0?"≈"+sof:"—");
                Stat(2,T("ІНЦ.","INC","ИНЦ."),F.Inc>=0?F.Inc+"x":"—",F.Inc>0?"#FFAC54":white);
                Stat(3,T("ПОВІТРЯ","AIR","ВОЗДУХ"),Value(F.Air,"°C"));
                Stat(4,T("ТРАСА","TRACK","ТРАССА"),Value(F.Track,"°C"));
            }
            void Line(HudRow r,int y){
                bool head=r==null,mine=r?.Car.Id==F.Player;
                string cc=head?grey:HudOptions.Hex(r.Car.Color)?r.Car.Color:r.Car.Group.Aggregate(0,(v,ch)=>(v*31+ch)%6) switch{
                    0=>a,1=>"#FFB15D",2=>"#9CB8FF",3=>"#EF9ED7",4=>"#D2FF63",_=>"#7CE3FC"};
                if(mine){dc.PushOpacity(.2);Box(0,y,w,32,a);dc.Pop();Box(w-4,y,4,32,a);}
                else if(!head&&y%2==0){dc.PushOpacity(.065);Box(0,y,w,32,white);dc.Pop();}
                if(!head)Box(0,y+2,6,26,cc,1);
                int x=11;
                void Cell(string label,string s,int width,string clr=white,bool num=true){
                    Txt(head?label:s,x,y+(head?3:6),width-3,head?11:width==98?17:15,head?grey:clr,!head&&num,mine||head);x+=width;
                }
                int pos=head?0:O.Own?r.ClassPos:r.Pos;
                Cell("P",pos>0?pos.ToString():"–",28,mine?a:white);
                Cell("#",r?.Car.Number,34,cc);
                if(O.Logos){
                    if(!head&&HudArt.Badge(r.Car.Make) is DrawingImage logo){
                        double ratio=Math.Min(25/logo.Width,22/logo.Height);
                        double lw=ratio*logo.Width,lh=ratio*logo.Height;
                        dc.DrawImage(logo,new Rect(x+(25-lw)/2,y+(30-lh)/2,lw,lh));
                    }
                    x+=34;
                }
                Cell(T("ПІЛОТ","DRIVER","ПИЛОТ"),(r?.Pit==true?T("ПІТ · ","PIT · ","ПИТ · "):"")+r?.Car.Name,TableWidth-OtherWidth,mine?a:r?.Pit==true?"#FFC479":white,false);
                if(Col(0))Cell("iR",r?.Car.Rating>0?r.Car.Rating.ToString():"—",58);
                if(kind==2)Cell(T("ІНТ.","GAP","ИНТ."),mine?"—":!head&&double.IsFinite(r.Gap)?r.Gap.ToString("+0.00;-0.00;0.00",CultureInfo.InvariantCulture):"—",72,mine?a:white);
                else if(O.ShowGap){
                    string interval=head?"":r.GapLaps>0?"+"+r.GapLaps+T(" кол."," L"," кр."):
                        double.IsFinite(r.Gap)?r.Gap.ToString("+0.00",CultureInfo.InvariantCulture):"—";
                    Cell("GAP",interval,80,mine?a:white);
                }
                if(Col(1)){
                    if(head)Cell("SR","",71);
                    else{
                        string sr=r.Car.License??"";
                        string fill=HudDriver.LicenseHue(sr);
                        Box(x-3,y+4,61,22,fill,3);
                        Txt(sr,x+3,y+5,53,13.5,fill is "#18B766" or "#FFDC40" or "#FF922B"?"#080B0E":white,true);
                        x+=71;
                    }
                }
                bool fastest=!head&&HudDriver.Match(r.Best,records.GetValueOrDefault(r.Car.Group));
                bool pb=!head&&HudDriver.Match(r.Last,r.Best);
                const string purple="#E486FF";
                if(Col(2))Cell(T("ОСТАННЄ","LAST","ПОСЛ."),head?"":Time(r.Last),98,pb?(fastest?purple:O.Gain):white);
                if(Col(3))Cell(T("КРАЩЕ","BEST","ЛУЧШ."),head?"":Time(r.Best),98,fastest?purple:"#F3F4F8");
            }
            Line(null,36+offset);
            for(int i=0;i<rows.Length;i++)Line(rows[i],59+offset+33*i);
            if(rows.Length==0)Txt(T("Немає даних","No data","Нет данных"),16,65+offset,w-32,13,grey);
        }
        if(O.Edit)dc.DrawRoundedRectangle(null,new Pen(Ink(a),2),new(1,1,w-2,h-2),8,8);
        if(O.Demo||O.Edit){
            Box(w/2-35,h-14,70,14,"#FFBE60",3);
            Txt(O.Edit?T("РУХАТИ","MOVE","ДВИГАТЬ"):T("ДЕМО","DEMO","ДЕМО"),w/2-20,h-14,54,10,"#101525",strong:true);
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
        Left=pos?.X??kind switch{2=>area.Right-Width-16,3 or 4=>area.Left+16,_=>area.Left+(area.Width-Width)/2};
        Top=pos?.Y??kind switch{1=>area.Top+12,2=>area.Bottom-Height-18,3=>area.Top+22,4=>area.Bottom-Height-18,_=>area.Top+12};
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
