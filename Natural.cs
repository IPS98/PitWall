using System.Text.RegularExpressions;

// Match concepts, not whole sentences. Only service requests require full token coverage.
static class Natural {
 static readonly Dictionary<string,string> Vocabulary=new();
 static void Group(string key,string words){
    foreach(var word in words.Split(' ',StringSplitOptions.RemoveEmptyEntries))Vocabulary.Add(word,key);
 }
 static Natural(){
    Group("change","змінюй замінюй менять міняти заміни замінити заміняй замінимо замінюємо міняємо міняй зміни змінити поміняй поміняти поміняємо постав поставити встанови перевзуй замени заменить поменяй поменять меняй сменить смени поменяем меняем замени-ка поменяй-ка поставь установить переобуй change swap fit replace switch install mount змінюємо перевзувай змінимо заміним поміняй-но переобуйся ставь став перекинь поменяйте замените смените поставьте замініть поміняйте поставте змініть");
    Group("tire","шини шин шину покришок покрышек гуму гума гуми резину резина резины шины колесо колеса колёс коліс колес колёса покришки покришку покрышки покрышку покрышка покришка шина баллон баллоны tire tires tyre tyres wheel wheels rubber комплект покрихи скати скаты балони балон");
    Group("front","передні передньої переднього передней переднего передній переднє передню передня передніх перед передок спереду спереди передние передний переднее переднюю передняя передних front fronts");
    Group("rear","задні задньої заднього задней заднего задній заднє задню задня задніх зад задок ззаду сзади задние задний заднее заднюю задняя задних rear rears back");
    Group("left","лівої лівого левой левого ліве лівий ліву ліва ліві лівих зліва ліворуч левое левый левую левая левые левых слева left lefts");
    Group("right","правої правого правой праве правий праву права праві правих справа праворуч правое правый правую правая правые правых right rights");
    Group("all","всіх усіх всех чотирьох четырех четырёх всі усі всю усю весь все всё all");
    Group("axle","вісь ось осі оси axle");
    Group("only","тільки лише лиш виключно только лишь исключительно only just суто");
    Group("no","не без no skip");
    Group("fuel","заправ заправити заправка дозаправка дозаправ дозаправити долий додай залий налий залити заправь заправить дозаправь дозаправить залей долей налей добавь добавь-ка добавить add refuel pour вливай влийте залийте долийте додайте дозаправте заправте доливай заливай долейте залейте добавьте заправьте дозаправьте дозправь дозаправляй");
    Group("gas","паливо палива пальне пального бензин бензину топливо топлива бензина fuel gas petrol горючего горючее горючку");
    Group("filler","мені нам давай будь-ласка прошу пожалуйста мне давайте please the me for of to");
 }
 public static string Prepare(string s){
    s=RaceLexicon.ServiceWords(s);
    s=Regex.Replace(s,@"^(?:піт ?волл?|пит ?волл?|pit ?wall|інженере|инженер)[, ]+","");
    s=Regex.Replace(s,@"\b(?:на (?:наступному |следующем |ближайшем |найближчому )?(?:піт[ -]?стопі|піті|пит[ -]?стопе|пите)|(?:at|on) (?:the )?(?:next )?pit stop)\b", " ");
    s=Regex.Replace(s,@"\b(?:с правой стороны|з правого боку)\b","справа");
    s=Regex.Replace(s,@"\b(?:с левой стороны|з лівого боку)\b","зліва");
    s=Regex.Replace(s,@"\b(передн(?:ьо|е)|задн(?:ьо|е))[- ](?=прав|лів|лев)",m=>m.Value.StartsWith("перед")?"передні ":"задні ");
    s=Regex.Replace(s,@"\bна (передній|задній|передней|задней) (осі|оси)\b","$1 вісь");
    s=Regex.Replace(s,@"\bна (перед|зад)\b","$1");
    // Whisper sometimes substitutes the first consonant. Require both the
    // replacement instruction and an explicit selection before accepting it.
    s=Regex.Replace(s,@"^чини (?=на заміну (?:тільки |лише )?(?:передні|задні|ліві|праві)$)","шини ");
    // One grammatical corner, including conjunctions inserted by speech recognition.
    const string axis=@"(?:передней|задней|передньої|задньої|переднего|заднего|переднього|заднього|переднюю|заднюю|передню|задню)";
    const string side=@"(?:правой|левой|правої|лівої|правого|левого|лівого|правую|левую|праву|ліву)";
    s=Regex.Replace(s,@"\b("+axis+@") (?:и|і|й) ("+side+@") (?=шины|шини|колеса|шину|покрышки|покришки)","$1 $2 ");
    s=Regex.Replace(s,@"\b("+side+@") (?:и|і|й) ("+axis+@") (?=шины|шини|колеса|шину|покрышки|покришки)","$1 $2 ");
    s=Regex.Replace(s,@"\b(?:всех (?:четырех|четырёх|4)|(?:усіх|всіх) (?:чотирьох|4)|all four)\b","all");
    s=Regex.Replace(s,@"\b(?:обоих|обеих|обох|обе|обидві|both) (?=передн|задн|левы|правы|лів|праві|front|rear)","");
    s=Regex.Replace(s,@"\b(?:на заміну|під заміну|на замену|заміна|замена|t[yi]re change)\b","замінити");
    s=Regex.Replace(s,@"\b(?:будь ласка|пожалуйста|please)\b"," ");
    s=Regex.Replace(s,@"\s+"," ").Trim(' ');
    s=Regex.Replace(s,@"(?<=замінити|заміни|замени|change|шини|шины|tires) *[,:–—-] *(?=тільки |лише |только |only |передн|задн|front |rear )"," ");
    return Regex.Replace(s,@"^(?:, )|(?:,)$","");
 }
 public static bool SingleTire(string part)=>Regex.IsMatch(part,@"\b(?:шина|шину|колесо|покрышку|покришку|покрышка|покришка|баллон|tire|tyre|wheel)\b");
 public static Order Service(string part){
    // Never discard unknown words, questions, alternatives or negations.
    if(part.Length==0||part.Contains('?'))return null;
    var tags=new HashSet<string>();
    var amount=new List<string>();
    bool closed=false;
    foreach(string token in part.Split(' ',StringSplitOptions.RemoveEmptyEntries)){
        if(!Vocabulary.TryGetValue(token,out string tag)){
            if(Regex.IsMatch(token,@"^(?:л|l|liters?|litres?|л[іи]тр(?:и|а|ів|ов)?)$"))tag="unit";
            else{if(closed)return null;amount.Add(token);continue;}
        }
        if(amount.Count>0)closed=true;
        if(tag!="filler"&&!tags.Add(tag))return null;
    }
    bool Has(string t)=>tags.Contains(t);
    if(Has("fuel")||Has("gas")||Has("unit")){
        if(!tags.IsSubsetOf(new[]{"fuel","gas","unit","no"}))return null;
        if(Has("no"))return part is "без заправки" or "без дозаправки"?new Order(11):null;
        int n=SpokenNumbers.Parse(string.Join(" ",amount));
        return Has("fuel")&&Has("unit")&&n is >=1 and <=999?new Order(2,n):null;
    }
    if(amount.Count!=0)return null;
    if(Has("no"))return Has("tire")&&tags.IsSubsetOf(new[]{"change","no","tire"})&&Regex.IsMatch(part,@"(?:^| )(?:не (?:міняй|меняй|змінюй|замінюй|менять|міняти)|без (?:заміни|замены)|skip (?:the )?tires|no tyres)(?: |$)")?new Order(7):null;
    if(!Has("change")||Has("front")&&Has("rear")||Has("left")&&Has("right"))return null;
    int axle=Has("front")?3:Has("rear")?12:15;
    int side=Has("left")?5:Has("right")?10:15;
    if(Has("axle")&&(axle==15||side!=15)||Has("all")&&(axle!=15||side!=15))return null;
    if(axle==15&&side==15&&!Has("all"))return null;
    if((SingleTire(part)||Regex.IsMatch(part,@"\b(?:передней|задней|передньої|задньої|правой|левой|правої|лівої|переднего|заднего|правого|левого|лівого|переднього|заднього)\b")&&!Has("axle"))&&(axle==15||side==15))return null;
    return new Order(-1,0,new PitPlan(Mask:axle&side));
 }
 public static string Query(string s){
    if(s.Length>400)return s;
    var words=Regex.Split(s,@"[^\p{L}]+");
    bool Has(params string[] stems)=>words.Any(w=>stems.Any(x=>w.StartsWith(x,StringComparison.Ordinal)));
    if(Has("пітстоп","питстоп","pitstop","ремонт","repair","заправ","дозаправ","заміни","замени","поміняй","поменяй","change","add","refuel"))return s;
    if(Has("пелотон","пелетон","групі","потоке","field","pack")&&Has("де","где","where","позиці","позици"))return "position";
    bool laps=Has("кіл","коло","колі","кола","колом","круг","lap");
    bool gas=Has("пальн","палив","бензин","топлив","баку","баке","fuel","petrol","gas","tank");
    bool finish=Has("фініш","финиш","кінця","конца","finish","end");
    bool left=Has("залиш","лишил","остал","left","remain");
    bool tires=Has("шин","гум","резин","покриш","покрыш","tyre","tire");
    if(tires){
        if(Has("темп","грі","нагр","прогр","гаряч","горяч","тепл","temp","hot","cold"))return "tire temperature";
        if(Has("стан","знос","стер","жив","залиш","знош","почува","як","що","износ","состоя","остал","как","что","wear","condition","how","life"))return "tire wear";
        return s;
    }
    if(Has("піт","пит","pit","сектор","sector","поперед","позад","вперед","сзади","ahead","behind"))return s;
    if(gas&&finish&&Has("вистач","достат","дої","хват","доед","дотяг","enough","make","last"))return "enough fuel to finish";
    if(!tires&&Has("витрат","розхід","расход","спожив","витрач","трачу","жрет","жрёт","спал","burn","consum","using"))return "fuel consumption";
    if(gas&&!Has("стратег","strategy"))return "fuel";
    if(laps){
        if(Has("різниц","разниц","delta","gap","повіль","медлен"))return s;
        if(Has("найшвид","найкращ","быстр","лучш","best","fastest","рекорд"))return "best lap";
        if(Has("останн","минул","попередн","щойно","последн","прошл","предыдущ","last","previous"))return "last lap";
        if(Has("проїх","проех","заверш","подол","пройш","completed","done","driven"))return "laps completed";
        if(finish||left)return "laps to go";
        if(Has("поточ","текущ","current")&&Has("час","время","time"))return "current lap time";
        if(Has("як","яке","якому","котр","зараз","сейчас","како","номер","which","what","number"))return "what lap";
    }
    if(Has("позиці","позиц","місц","мест","position","place","running","їду","еду")&&Has("як","яке","які","яко","котр","зараз","сейчас","како","what","where","which","моя","мій","моє","мой"))return "position";
    if(Has("погод","дощ","дожд","опад","осадк","weather","rain","forecast","градус"))return "weather";
    return s;
 }
}
