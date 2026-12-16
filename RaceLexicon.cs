using System.Text.RegularExpressions;

// Read-only vocabulary. Prefixes work on individual words, never on service commands.
static class RaceLexicon {
    static readonly Dictionary<string,string[]> groups=new();
    static void Group(string name,string words)=>groups.Add(name,words.Split(' '));
    static RaceLexicon(){
        Group("gas","бак tank топлив оплив пальн ального алива палив горюч бензин соляр газол fuel petrol gas juice літр литр liter litre горючк");
        Group("burn","расход витрат витрач розхід спожив випал спал зжига сжигаю спалюю трачу трат їсть жере жрет жрёт сжига згора burn consum usage using расходую");
        Group("lap","lap круг коло кола колі кіл колах оберт");
        Group("finish","фініш финиш finish картат клетчат checkered chequered кінця конца end flag дистанц");
        Group("need","потріб треба надо нужн браку неста необхід short need requir missing");
        Group("enough","вистач стачить достат хват дотяг дотян протян протяг дої доед доїж enough make last stretch sufficient reach");
        Group("add","долив доліт долит долить добавить доливать залити залить додати дозаправ заправ refuel refill add top");
        Group("save","економ эконом еканом эканом коном єконом беречь берегти зекон сэкон заощад зберегти save saving lift");
        Group("pit","піт пит бокс pit stop box service зупин останов");
        Group("exit","вийд виї виед выед выез окаж опин поверн верн выйд rejoin emerge exit return merge");
        Group("loss","втра потер втрача програ проигра кошту loss lose cost losing");
        Group("place","місц мест позиц позиці позіці озиці озици їдем їду едем еду иду йду running standing place rank position order sitting");
        Group("ahead","попереду впереди спереди лідер лидер ahead leader front");
        Group("behind","позаду ззаду сзади догон наздоган переслід преслед хвост хвіст behind chasing following trailing");
        Group("gap","інтервал интервал відрив отрыв розрив разрыв дистанц відстав отстав ближ найближ ближай далеко різниц разниц секунд gap delta interval distance close catch gaining");
        Group("best","бест найкра найшвид рекорд кращ лучш быстр best fastest quickest record personal");
        Group("last","крайн останн минул прошл послед попередн предыдущ щойно только last previous recent just");
        Group("time","врем час тайм длит трив стоял стояв занял зайня time duration long take took spent");
        Group("tire","шина шин шину гум резин покриш покрыш колес коліс балон баллон протектор каучук tyre tire rubber tread wheel");
        Group("heat","градус температур нагр гаряч горяч холод тепл прогр перегр temp heat hot cold warm");
        Group("wear","знос износ зношен залиш остал жив стер стёр стерл стан состоя стира знош ресурс держ трим протектор вбит убит wear worn shape condition life remaining holding rubber tread");
        Group("weather","погод огода дощ дожд хмар облач опад осадк сухо мокр асфальт трек трас повіт воздух air track asphalt ambient weather rain wet forecast sunny cloud precipitation");
        Group("damage","повреж пошкод ушкод побит разбит розбит злам слом помял пом'яв damage broken wreck bent hurt");
        Group("done","проїх проех заверш закончи подол covered completed done finished made logged");
        Group("remaining","лиш залиш остал остав remain left more still until ещё еще");
        Group("ask","як как що что хто кто де где скіль скока сколь скіки чи скаж підкаж подска напом нагада розкаж расска який какая який котр tell give whats what how are can do where who check report status");
    }
    // Isolated speech errors only ever produce a status reply or a request to repeat.
    public static bool ClippedCheck(string raw)=>Regex.IsMatch(Radio.Clean(raw),
        @"^(?:йок|як|як[ао]|якось)[, ]+(?:мане|мене)[, ]*чу[, ]*ти$");
    public static bool UnclearUnit(string raw)=>Regex.IsMatch(Radio.Clean(raw),
        @"^(?:заправ|дозаправ|долий|додай|залий|заправь|долей|залей|добавь|refuel|add) (?:[1-9][0-9]{0,2}|[\p{L}'-]+(?: [\p{L}'-]+){0,3}) (?:ітрів|итров|ліплі|літрі|литро|litters|leeters)$");
    public static string Ask(string raw){
        if(string.IsNullOrWhiteSpace(raw)||raw.Length>400)return "";
        var text=Regex.Replace(Radio.Clean(raw),@"^(?:пітвол|питвол|pitwall|engineer)[, ]+","");
        var words=Regex.Split(text,@"[^\p{L}']+");
        bool Has(string group){
            foreach(var w in words)foreach(var root in groups[group])
                if(w.StartsWith(root,StringComparison.Ordinal))return true;
            return false;
        }
        bool Any(params string[] options){
            foreach(var w in words)foreach(var x in options)if(w==x)return true;
            return false;
        }
        if(Any("зв’язок","зв'язок","связь","связи","hear","copy","mic","microphone","микрофон","мікрофон")&&
            Any("прийом","приймаєш","чутно","чути","перевірка","проверка","слышно","прием","приём","hear","copy","check"))return "radio check";
        if(text.Contains("запас ходу")||text.Contains("запас хода")||text.Contains("fuel range"))return "fuel";
        if(Has("damage"))return "damage";
        if(Any("пілот","пилот","водій","водитель","driver")&&Any("наступний","следующий","next"))return "next driver";
        if(Any("ремонт","ремонту","ремонта","repair","repairs"))
            return Any("додатковий","необов’язковий","необов'язковий","дополнительный","optional")?"optional repair":"repair";
        bool gas=Has("gas"),pit=Has("pit"),laps=Has("lap"),finish=Has("finish");
        if(pit&&!Has("save")){
            if(Has("exit")||Any("після","после","after")&&(Has("place")||Any("где","де","where")))return "rejoin";
            if(Has("loss"))return "loss";
            if(Any("відкрито","відкритий","открыт","открыты","open","відкриті","закрыт","закритий"))return "pit lane open";
            if(Has("done")&&!Has("time"))return "pitstop completed";
            if(Any("заплановано","запланировано","меню","menu","selected","стоїть","стоит","выбрано","обрано","settings","заказано","замовлено"))return "pit menu";
            if((Has("time")&&!Any("ремонт","repair"))||(Has("last")&&!laps))return "last pitstop";
            if(!gas&&(Has("need")||Any("скільки","сколько","many")))return "how many pitstops";
        }
        if(Has("save")&&(gas||laps||finish||Any("економія","экономия","кономія","кономия")))return pit?"fuel saving one less stop":"fuel saving";
        if(Has("add")&&(Has("need")||Any("скільки","сколько","скока","much"))||gas&&Has("need")&&!Has("burn"))return "needed";
        if(gas&&finish&&Has("enough"))return "enough fuel to finish";
        if(Has("burn")&&(gas||laps||!pit))return "fuel consumption";
        if(Has("tire")){
            if(Has("heat"))return "tire temperature";
            if(Has("wear")||Has("ask"))return "tire wear";
        }
        if(gas&&!Any("стратегія","стратегия","strategy","план","plan"))return "fuel";
        if(Any("розрив","дельта","разница","отставание","delta","gap","різниця")&&Has("best"))return "delta to best";
        if(Has("behind"))return "behind";
        if(Has("ahead")||text.Contains("in front"))return "ahead";
        if(Any("розбивка","спліт","спліти","сплит","сплиты","сектор","сектори","сектора","splits","sector","sectors"))return "sector";
        if(Has("weather")&&(Has("heat")||!laps&&!Has("place")))return "weather";
        if(laps){
            if(Has("best"))return "best lap";
            if(Has("last")&&!Has("remaining"))return "last lap";
            if(Has("done"))return "laps completed";
            if(finish||Has("remaining"))return "laps to go";
            if(Has("time"))return "current lap time";
            if(Has("ask")||Any("номер","number","which"))return "what lap";
        }
        if(Has("place")||Any("пелотоні","пелотоне","пелетоні","класе","класі","классе","standings","pack"))return "position";
        if(Any("стратегія","стратегию","стратегия","стратегію","стратегии","strategy","план","plan"))return "strategy";
        return "";
    }
    // Normalize only complete, explicit instructions. Keep every unknown token.
    public static string ServiceWords(string s){
        // Inflections and compound corner names are normalized token by token.
        s=Regex.Replace(s,@"\b(?:перевзуйте|поміняймо|поміняйте|замінимо|замініть|замените|смените|поменяйте|переобуйте|поменяй-ка|поміняй-но|mount|install)\b","change");
        s=Regex.Replace(s,@"\b(?:налейте|налийте)\b","add");
        s=Regex.Replace(s,@"\b(?:на передніх колесах|on the front axle)\b","front");
        s=Regex.Replace(s,@"\b(?:на задніх колесах|on the rear axle)\b","rear");
        s=Regex.Replace(s,@"\b(?:колёсах|колесах|колёсами|колесами|покришках|покрышках|шинах|скати|скаты|покришками|покрышками)\b","tires");
        s=Regex.Replace(s,@"\b(?:left hand side)\b","left");
        s=Regex.Replace(s,@"\b(?:right hand side)\b","right");
        s=Regex.Replace(s,@"^(?:(?:слухай|слушай|хлопці|ребята|команда|командо|інженере|инженер|пітвол|питвол|pitwall|hey|guys|engineer|crew|team|please|будь ласка|пожалуйста)[, ]+){1,4}","");
        s=Regex.Replace(s,@"^(?:на (?:ближчому|следующем|найближчому|наступному|ближайшем) (?:заїзді|заезде|обслуговуванні|обслуживании|піті|пите)|(?:at |on |for )?(?:our |the |my )?next (?:pit ?stop|stop)|в боксах|у боксах|на питлейне|на пітлейні|in the pits)[, ]+","");
        s=Regex.Replace(s,@"\b(?:будь ласка|будь-ласка|пожалуйста|please)\b,?"," ");
        s=Regex.Replace(s,@"\b(?:передньо|передне|front)[ -]?(?=прав|лів|лев|left|right)","front ");
        s=Regex.Replace(s,@"\b(?:задньо|задне|rear|back)[ -]?(?=прав|лів|лев|left|right)","rear ");
        s=Regex.Replace(s,@"\b(left|right)-(front|rear)\b","$1 $2");
        s=Regex.Replace(s,@"\b(?:передню пару|переднюю пару|пару передніх|пару передних|обидва передні|оба передних|both front|front pair|two fronts)\b","front");
        s=Regex.Replace(s,@"\b(?:задню пару|заднюю пару|пару задніх|пару задних|обидва задні|оба задних|both rear|rear pair|two rears)\b","rear");
        s=Regex.Replace(s,@"\b(?:всі чотири|усі чотири|все четыре|все 4|усі 4|всі 4|all 4|all four|повний комплект|полный комплект|a full set of|a fresh set of|a new set of)\b","all");
        s=Regex.Replace(s,@"\b(?:під заміну|под замену|до заміни|к замене)\b","замінити");

        s=Regex.Replace(s,@"\b(?:top me up with|top up with|put in|give me|fill me up with|put in another|долий у бак|долей в бак|залий в бак|залей в бак) (?=[\p{L}\d -]+ (?:літр|литр|litre|liter))","add ");
        s=Regex.Replace(s,@"\b(?:у бак|в бак|into the tank|in the tank|for me)$","");
        s=Regex.Replace(s,@"\s+"," ").Trim(' ',',');
        return s switch{
            "шини не чіпай" or "гуму не чіпай" or "не чіпай гуму" or "залиш старі шини" or "залиш поточну гуму" or "залиш гуму як є" or "залиш ці шини" or "без заміни коліс" or "не перевзувай" or
            "шины не трогай" or "не трогай резину" or "резину не трогай" or "оставь старые шины" or "оставь текущую резину" or "оставь резину как есть" or "без замены колес" or "не переобувай" or
            "stay on these tires" or "stay on these tyres" or "keep the tires" or "keep the tyres" or "keep current tires" or "keep current tyres" or "leave the tyres alone" or "leave the tires alone" or "skip the tire change" or "no tire change" or "no tyre change" or "don't change tyres" or "do not change tyres"=>"no tires",
            "пальне не додавай" or "не доливай пальне" or "без пального" or "топливо не добавляй" or "не доливай топливо" or "без топлива" or "skip fuel" or "no refuel" or "don't refuel" or "do not refuel"=>"no fuel",
            "зніми плівку" or "протри лобове" or "помий скло" or "сними пленку" or "сними плёнку" or "протри лобовое" or "протри стекло" or "clean the windshield" or "clean the windscreen" or "remove tear off"=>"clean windshield",
            "активуй швидкий ремонт" or "додай швидкий ремонт" or "активируй быстрый ремонт" or "добавь быстрый ремонт" or "turn on fast repair"=>"fast repair",
            "скасуй швидкий ремонт" or "отмени быстрый ремонт" or "turn off fast repair"=>"no fast repair",
            _=>s
        };
    }
    public static bool IsQuestion(string raw)=>raw.Contains('?')||Regex.IsMatch(raw,@"^(?:(?:а|ну|hey|please|инженер|інженере|engineer)[, ]+)*(?:підкажи|скажи|нагадай|подскажи|напомни|розкажи|расскажи|доповідай|доложи|report|give me an update|скільки|сколько|яка|яке|який|які|як|чи|как|какая|какие|какое|какой|где|де|хто|кто|що|что|на скільки|на сколько|what|what's|how|tell|where|who|do we|do i|are we|can we|can i|should|could we)\b",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
}
