using System.IO;
using System.Text.Json;

sealed record HudOptions {
    public int Widgets {get;set;}=30;
    public int Columns {get;set;}=15;
    public int Rows {get;set;}=9;
    public int Rate {get;set;}=0;
    public int Hz {get;set;}=10;
    public int Size {get;set;}=100;
    public int Opacity {get;set;}=88;
    public int WidgetLanguage {get;set;}=-1;
    public int ResolveLanguage(int ui)=>WidgetLanguage is >=0 and <=2?WidgetLanguage:Math.Clamp(ui,0,2);
    public int Lang {get;set;}

    public int Layout {get;set;}
    public bool ShowGap {get;set;}=true;
    public bool Logos {get;set;}=true;
    public bool Own {get;set;}
    public bool Edit {get;set;}
    public bool Demo {get;set;}
    public int Reset {get;set;}
    public string Accent {get;set;}="#FFD239";
    public string Back {get;set;}="#101115";
    public string Gain {get;set;}="#50ED93";
    public string Loss {get;set;}="#FF515B";
    public static bool Hex(string s)=>s is {Length:7}&&s[0]=='#'&&s.Skip(1).All(Uri.IsHexDigit);
    public static string Folder=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PitWall","HUD");
    public static string PathFor(string name)=>Path.Combine(Folder,name+".json");
    public static T Load<T>(string name) where T:new(){
        try{return JsonSerializer.Deserialize<T>(File.ReadAllText(PathFor(name)))??new T();}catch{return new T();}
    }
    public static void Save<T>(string name,T value){
        Directory.CreateDirectory(Folder);
        string dest=PathFor(name),tmp=dest+".tmp";
        File.WriteAllText(tmp,JsonSerializer.Serialize(value));File.Move(tmp,dest,true);
    }
    public HudOptions Clean(){
        var d=new HudOptions();
        return this with{Widgets=Widgets&30,Columns=Columns&15,WidgetLanguage=Math.Clamp(WidgetLanguage,-1,2),Rows=Math.Clamp(Rows|1,3,21),Rate=Math.Clamp(Rate,0,4),Hz=Hz is 2 or 5 or 10?Hz:5,
            Size=Math.Clamp(Size,65,155),Opacity=Math.Clamp(Opacity,10,100),Layout=Math.Clamp(Layout,0,2),
            Accent=Hex(Accent)?Accent:d.Accent,Back=Hex(Back)?Back:d.Back,Gain=Hex(Gain)?Gain:d.Gain,Loss=Hex(Loss)?Loss:d.Loss};
    }
    public string T(string uk,string en,string ru)=>Lang switch{1=>en,2=>ru,_=>uk};
    public string Title(int i)=>i switch{
        1=>T("Дельта","Delta","Дельта"),2=>T("Інтервали","Relative","Интервалы"),
        3=>T("Позиції","Standings","Позиции"),4=>T("Темп і пальне","Pace & fuel","Темп и топливо"),_=>""};
}
