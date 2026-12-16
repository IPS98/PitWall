using System.Windows.Media;

static partial class HudArt {
    static readonly Dictionary<string,DrawingImage> cache=new();
    public static DrawingImage Badge(string key){
        if(string.IsNullOrEmpty(key))return null;
        if(cache.TryGetValue(key,out var saved))return saved;
        var path=Path0(key)??Path1(key)??Path2(key);
        if(path==null)return null;
        var image=new DrawingImage(new GeometryDrawing(Brushes.White,null,Geometry.Parse(path)));
        image.Freeze();
        return cache[key]=image;
    }
}
