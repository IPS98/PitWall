using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

public partial class PitWindow {
    int guideCategory,guideLanguage,guideType,guideResults;
    string guideQuery="";
    TextBox guideSearch;
    ComboBox guideGroups,guideLang;
    void BuildGuide(){
        GuidePage.Children.Clear();
        int ui=Math.Max(0,UiLanguage.SelectedIndex);
        string[] languages=["Українська","English","Русский"];
        var accent=new SolidColorBrush(Color.FromRgb(96,236,206));
        var dim=new SolidColorBrush(Color.FromRgb(174,193,216));
        TextBlock Text(string s,Brush color,double size=14)=>new(){Text=s,Foreground=color,FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new(0,3,0,5)};
        var searchBar=new DockPanel{Margin=new(3,5,4,8)};
        var reset=new Button{Content=U("Скинути","Reset","Сбросить")};
        DockPanel.SetDock(reset,Dock.Right);searchBar.Children.Add(reset);
        var input=guideSearch=new TextBox{Text=guideQuery,Margin=new(0,3,6,3)};
        searchBar.Children.Add(input);
        GuidePage.Children.Add(Text(U("Пошук за фразою або відповіддю будь-якою мовою","Search phrases and answers in any language","Поиск по фразам и ответам на любом языке"),dim));
        GuidePage.Children.Add(searchBar);
        ComboBox Select(string[] list,int index)=>new(){ItemsSource=list,SelectedIndex=index,Margin=new(2,0,5,8)};
        var groups=guideGroups=Select(new[]{U("Усі теми","All topics","Все темы")}.Concat(CommandGuide.Groups.Select(x=>x[ui])).ToArray(),guideCategory);
        var lang=guideLang=Select(new[]{U("Усі мови","All languages","Все языки")}.Concat(languages).ToArray(),guideLanguage);
        var kind=Select([U("Усі типи","All types","Все типы"),U("Запитання","Questions","Вопросы"),U("Команди","Commands","Команды")],guideType);
        var filters=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
        foreach(var box in new[]{groups,lang,kind})filters.Children.Add(box);
        GuidePage.Children.Add(filters);
        GuidePage.Children.Add(Text(U("Відповіді наведені для прикладу. Перегляд не змінює піт-меню. Розгорни картку, щоб побачити всі варіанти.","Sample replies only. Browsing never changes pit settings. Expand a card to see every example.","Ответы приведены для примера. Просмотр не меняет пит-меню. Раскрой карточку для всех вариантов."),dim,13));
        var count=Text("",accent);GuidePage.Children.Add(count);
        var rows=new StackPanel();GuidePage.Children.Add(rows);
        static string Fold(string s)=>s.ToLowerInvariant().Replace('ё','е').Replace('’','\'').Replace("'", "").Replace("-"," ");
        void Draw(){
            guideCategory=groups.SelectedIndex;guideLanguage=lang.SelectedIndex;guideType=kind.SelectedIndex;guideQuery=input.Text;
            int[] langs=guideLanguage==0?[ui,(ui+1)%3,(ui+2)%3]:[guideLanguage-1];
            var terms=Fold(guideQuery.Trim()).Split(' ',StringSplitOptions.RemoveEmptyEntries);
            rows.Children.Clear();guideResults=0;int phrases=0,last=-1;
            foreach(var entry in CommandGuide.Entries){
                if(guideCategory>0&&entry.Category!=guideCategory-1||guideType>0&&entry.Action!=(guideType==2))continue;
                var topic=CommandGuide.Groups[entry.Category];
                string haystack=Fold(string.Join(" ",topic.Concat(entry.Replies).Concat(entry.Examples.SelectMany(x=>x))));
                if(!terms.All(t=>haystack.Contains(t)))continue;
                if(last!=entry.Category){
                    var header=Text(topic[ui],Brushes.White,18);header.FontWeight=FontWeights.SemiBold;header.Margin=new(3,15,0,7);
                    rows.Children.Add(header);last=entry.Category;
                }
                guideResults++;
                int n=langs.Sum(i=>entry.Examples[i].Length);phrases+=n;
                var title=new DockPanel{MinWidth=420};
                var badge=Text((entry.Action?U("Команда","Command","Команда"):U("Запит","Question","Запрос"))+"  ·  "+n,entry.Action?Brushes.Wheat:accent,12);
                badge.Margin=new(18,4,0,0);DockPanel.SetDock(badge,Dock.Right);title.Children.Add(badge);
                var summary=new StackPanel{MaxWidth=440,HorizontalAlignment=HorizontalAlignment.Left};
                int first=langs[0];
                string example=entry.Examples[first].FirstOrDefault(s=>terms.All(t=>Fold(s).Contains(t)))??entry.Examples[first][0];
                summary.Children.Add(Text(example,Brushes.White,16));
                summary.Children.Add(Text("→  "+entry.Replies[first],dim));
                title.Children.Add(summary);
                var exp=new Expander{Header=title,Foreground=accent,HorizontalContentAlignment=HorizontalAlignment.Stretch};
                exp.Expanded+=(_,_)=>{
                    if(exp.Content!=null)return;
                    var body=new StackPanel{Margin=new(28,4,6,4)};
                    foreach(int i in langs){
                        var language=Text(languages[i],accent);language.FontWeight=FontWeights.SemiBold;body.Children.Add(language);
                        foreach(var phrase in entry.Examples[i])body.Children.Add(Text("•  "+phrase,Brushes.White));
                        body.Children.Add(Text("→  "+entry.Replies[i],accent));
                    }
                    if(entry.Key.Contains("20 liters"))body.Children.Add(Text(U("Заміни 20 на ціле число 1–999. Вимовляй одиницю. Враховуй об’єм бака.","Use 1–999 whole litres. Say the unit. Respect tank capacity.","Замени 20 целым числом 1–999. Произнеси единицу. Учитывай объём бака."),dim));
                    if(entry.Key.StartsWith("!pressure"))body.Children.Add(Text(U("Вкажи 50–500 кПа в межах налаштувань авто.","Use 50–500 kPa within the car's limits.","Укажи 50–500 кПа в пределах настроек авто."),dim));
                    if(entry.Key=="@intro")body.Children.Add(Text(U("Заміни Вано своїм ім’ям.","Replace Vano with your name.","Замени Вано своим именем."),dim));
                    exp.Content=body;
                };
                rows.Children.Add(new Border{Style=(Style)FindResource("card"),Margin=new(2,2,4,5),Padding=new(12,8,12,8),Child=exp});
            }
            if(guideResults==1&&terms.Length>0&&rows.Children[rows.Children.Count-1] is Border {Child:Expander match})match.IsExpanded=true;
            count.Text=guideResults==0?U("Збігів немає. Зміни пошук або скинь фільтри.","No matches. Change the search or reset filters.","Нет совпадений. Измени запрос или сбрось фильтры."):
                U($"Запитів і команд — {guideResults}    ·    Прикладів — {phrases}",$"{guideResults} topics    ·    {phrases} examples",$"Запросов и команд — {guideResults}    ·    Примеров — {phrases}");
        }
        foreach(var box in new[]{groups,lang,kind})box.SelectionChanged+=(_,_)=>Draw();
        input.TextChanged+=(_,_)=>Draw();
        reset.Click+=(_,_)=>{input.Clear();groups.SelectedIndex=lang.SelectedIndex=kind.SelectedIndex=0;input.Focus();};
        Draw();
    }
}
