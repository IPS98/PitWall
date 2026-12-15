using System.Text.RegularExpressions;
static class SpokenNumbers {
 static readonly Dictionary<string,int> Words=Build();
 static Dictionary<string,int> Build(){
    Dictionary<string,int> all=new();
    foreach(var (ones,teens,tens,hundred) in new[]{
        ("один два три чотири п'ять шість сім вісім дев'ять","десять одинадцять дванадцять тринадцять чотирнадцять п'ятнадцять шістнадцять сімнадцять вісімнадцять дев'ятнадцять","двадцять тридцять сорок п'ятдесят шістдесят сімдесят вісімдесят дев'яносто","сто"),
        ("один два три четыре пять шесть семь восемь девять","десять одиннадцать двенадцать тринадцать четырнадцать пятнадцать шестнадцать семнадцать восемнадцать девятнадцать","двадцать тридцать сорок пятьдесят шестьдесят семьдесят восемьдесят девяносто","сто"),
        ("one two three four five six seven eight nine","ten eleven twelve thirteen fourteen fifteen sixteen seventeen eighteen nineteen","twenty thirty forty fifty sixty seventy eighty ninety","one hundred")}){
        string[] unit=ones.Split(),teen=teens.Split(),dec=tens.Split();
        string Word(int n)=>n switch{<10=>unit[n-1],<20=>teen[n-10],<100=>dec[n/10-2]+(n%10==0?"":" "+Word(n%10)),_=>hundred+(n==100?"":" "+Word(n-100))};
        for(int i=1;i<=150;i++){
            string w=Word(i);
            all[w]=i;
            if(hundred=="one hundred")all[w.Replace(' ','-')]=i;
        }
    }
    return all;
 }
 public static int Parse(string value)=>Regex.IsMatch(value,@"^[1-9][0-9]{0,2}$")?int.Parse(value):Words.GetValueOrDefault(value);
}
