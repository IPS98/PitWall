using System.IO;
using System.Text.Json;

sealed record HudOptions {
    public int Widgets {get;set;}=63;
    public int Columns {get;set;}=31;
    public int Rows {get;set;}=9;
    public int Rate {get;set;}=0;
    public int Hz {get;set;}=5;
    public int Size {get;set;}=100;
    public int Opacity {get;set;}=88;
    public int Lang {get;set;}
    public int Theme {get;set;}
    public int Layout {get;set;}
    public bool Own {get;set;}
    public bool Edit {get;set;}
    public bool Demo {get;set;}
    public int Reset {get;set;}
    public string Accent {get;set;}="#55E6C5";
    public string Back {get;set;}="#0A1220";
    public string Gain {get;set;}="#64EBAD";
    public string Loss {get;set;}="#FF7481";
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
        return this with{Rows=Math.Clamp(Rows|1,3,21),Rate=Math.Clamp(Rate,0,4),Hz=Hz is 2 or 5 or 10?Hz:5,
            Size=Math.Clamp(Size,65,155),Opacity=Math.Clamp(Opacity,10,100),Layout=Math.Clamp(Layout,0,2),Theme=Math.Clamp(Theme,0,2),
            Accent=Hex(Accent)?Accent:d.Accent,Back=Hex(Back)?Back:d.Back,Gain=Hex(Gain)?Gain:d.Gain,Loss=Hex(Loss)?Loss:d.Loss};
    }
    public string T(string uk,string en,string ru)=>Lang switch{1=>en,2=>ru,_=>uk};
    public string Title(int i)=>i switch{
        0=>T("Сесія","Session","Сессия"),1=>T("Дельта","Delta","Дельта"),2=>T("Інтервали","Relative","Интервалы"),
        3=>T("Позиції","Standings","Позиции"),4=>T("Темп і пальне","Pace & fuel","Темп и топливо"),_=>T("Погода","Weather","Погода")};
}
