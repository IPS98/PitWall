using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Input;
using System.Runtime.InteropServices;
using System.Globalization;
using System.IO;
using System.Text.Json;

class RadarFace:FrameworkElement {
 public bool Extended;
 int palette,scaleIndex=1;
 bool fade;
 static readonly string[] colours=["#FF812B","#FFDA28","#FFFFFF","#FF599F"];
 double carScale=>scaleIndex==0?.85:scaleIndex==2?1.1:1;
 public void Theme(int colour,int size,bool entrance){
    if(colour==palette&&scaleIndex==size&&fade==entrance)return;
    palette=colour;scaleIndex=size;fade=entrance;InvalidateVisual();
 }
 readonly TranslateTransform[] offsets=[new(),new()];
 internal int DrawCount {get;private set;}
 static double Y(double gap)=>-Math.Clamp(gap*10,-70,70);
 static bool SameKind(double a,double b)=>double.IsFinite(a)==double.IsFinite(b);
 public Proximity Reading;
 public string Label="";
 static SolidColorBrush Paint(string color)=>new((Color)ColorConverter.ConvertFromString(color));
 public void Set(Proximity p,string label){
    if(Reading==p&&Label==label)return;
    // The standalone overlay keeps the car and text in the retained drawing.
    // WPF updates just the two transforms between changes of side or marker type.
    bool reuse=Extended && p!=null && Reading!=null && Label==label &&
        Reading.Left==p.Left && Reading.Right==p.Right &&
        SameKind(Reading.First,p.First) && SameKind(Reading.Second,p.Second);
    if(fade&&p?.Occupied==true&&(Reading?.Occupied!=true||Reading.Left!=p.Left||Reading.Right!=p.Right))
        BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(.65,1,TimeSpan.FromMilliseconds(65)){FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop});
    Reading=p;Label=label;
    if(Extended && p!=null){
        if(double.IsFinite(p.First))offsets[0].Y=Y(p.First);
        if(double.IsFinite(p.Second))offsets[1].Y=Y(p.Second);
    }
    if(!reuse)InvalidateVisual();
 }
 protected override void OnRender(DrawingContext g){
    DrawCount++;
    double scale=Math.Min(ActualWidth/300,ActualHeight/(Extended?190:144));
    if(scale<=0)return;
    g.PushTransform(new TranslateTransform(ActualWidth/2,ActualHeight/2));
    g.PushTransform(new ScaleTransform(scale,scale));
    void Box(double x,double y,double w,double h,string c,double r=4)=>g.DrawRoundedRectangle(Paint(c),null,new Rect(x-w/2,y-h/2,w,h),r,r);
    // Leave the track visible around the indicators. Only the preview gets a label.
    if(Label!=""){
        Box(0,-58,Label=="DEMO"?65:138,24,"#DF091321",7);
        var text=new FormattedText(Label,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Bold"),14,Paint("#A7C9DD"),VisualTreeHelper.GetDpi(this).PixelsPerDip);
        g.DrawText(text,new Point(-text.Width/2,-68));
    }
    // A contrasting keyline keeps the compact silhouette visible over kerbs.
    g.PushTransform(new ScaleTransform(carScale,carScale));
    Box(0,0,23,46,"#F0091321",7);
    Box(0,0,19,42,"#54F2CE",6);
    Box(0,-6,15,7,"#092332",3);
    Box(0,10,14,5,"#092332",2);
    g.Pop();
    for(int sign=-1;sign<=1;sign+=2){
        int cars=(sign<0?Reading?.Left:Reading?.Right)??0;
        for(int i=0;i<cars;i++){
            double x=sign*(43+17*i);
            double gap=i==0?Reading.First:Reading.Second;
            if(double.IsFinite(gap)){
                // Above the driver means ahead. Keep the marker within the HUD.
                if(Extended)g.PushTransform(offsets[i]);
                double y=Extended?0:-Math.Clamp(gap*10,-48,48);
                Box(x,y,15,46*carScale,"#F0091321",7);
                Box(x,y,11,42*carScale,colours[palette],5);
                if(Extended)g.Pop();
            }else{
                // A broken line is a side warning without a position estimate.
                for(int j=-1;j<=1;j++){
                    Box(x,j*28,13,25,"#F0091321",5);
                    Box(x,j*28,9,21,colours[palette],4);
                }
            }
        }
    }
    g.Pop();g.Pop();
 }
}
class RadarWindow:Window {
 public readonly RadarFace Face=new();
 public readonly bool Editable;
 public bool Moving;
 [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr hwnd,int index);
 [DllImport("user32.dll")] static extern int SetWindowLongW(IntPtr hwnd,int index,int value);
 public RadarWindow(bool edit,Action dropped,Action done){
    Editable=edit;
    WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
    ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;ShowActivated=false;Topmost=true;Content=Face;
    SourceInitialized+=(_,_)=>{
        var hwnd=new WindowInteropHelper(this).Handle;
        SetWindowLongW(hwnd,-20,GetWindowLongW(hwnd,-20)|0x80|(edit?0:0x08000020));
    };
    if(!edit)return;
    Cursor=Cursors.SizeAll;
    MouseLeftButtonDown+=(_,e)=>{
        e.Handled=true;
        if(e.ClickCount==2){done();return;}
        if(e.ButtonState!=MouseButtonState.Pressed)return;
        Moving=true;
        try{DragMove();}finally{Moving=false;}
        if(IsVisible)dropped();
    };
    KeyDown+=(_,e)=>{if(e.Key==Key.Escape)done();};
 }
}
