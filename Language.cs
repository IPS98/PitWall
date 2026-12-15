using System.Windows;
using System.Windows.Controls;
public partial class PitWindow {
 RadioButton[] Navs()=>[RadioNav,TeamNav,VoiceNav,HistoryNav,KeysNav,PitNav,OverlayNav];
 static readonly Dictionary<string,string[]> Phrases="""
Profile and languages|Профіль і мови|Профиль и языки
Command shortcuts|Кнопки команд|Кнопки команд
Race details|Інтервали та стратегія|Интервалы и стратегия
Engineer voice|Голос інженера|Голос инженера
Reply voice|Голос|Голос
Playback device|Аудіовихід|Аудиовыход
Speech recognition|Розпізнавання мовлення|Распознавание речи
Input device|Мікрофон|Микрофон
Whisper model|Модель Whisper|Модель Whisper
Listening mode|Режим прослуховування|Режим прослушивания
Fast mode uses less audio context for clips up to 6 seconds. Check numbers in demo.|Швидкий режим скорочує обробку фраз до 6 секунд. Перевір числа в демо.|Быстрый режим ускоряет обработку фраз до 6 секунд. Проверь числа в демо.
Pit commands and listening|Піт-команди й прослуховування|Пит-команды и прослушивание
Engineer preferences|Стиль і повідомлення інженера|Стиль и сообщения инженера
Personality|Стиль відповідей|Стиль ответов
RACE SESSION|ЗАЇЗД|ЗАЕЗД
Pit service|Піт-стоп|Пит-стоп
ON SCREEN|НА ЕКРАНІ|НА ЭКРАНЕ
Overlays|Оверлеї|Оверлеи
SETTINGS|НАЛАШТУВАННЯ|НАСТРОЙКИ
Selected services|Обрані роботи|Выбранные работы
Buttons apply the same commands as your voice. Check the simulator after each change.|Кнопки діють так само, як голосові команди. Звір результат із піт-меню гри.|Кнопки работают как голосовые команды. Сверь результат с меню игры.
Replace tires|Заміна шин|Замена шин
LF · Front left|LF · Переднє ліве|LF · Переднее левое
RF · Front right|RF · Переднє праве|RF · Переднее правое
LR · Rear left|LR · Заднє ліве|LR · Заднее левое
RR · Rear right|RR · Заднє праве|RR · Заднее правое
Front pair|Передні|Передние
Rear pair|Задні|Задние
Left pair|Ліві|Левые
Right pair|Праві|Правые
All four|Усі чотири|Все четыре
Slicks|Сліки|Слики
Wets|Дощові|Дождевые
Each selection replaces the previous tire selection. Pressure example: front left 175 kPa.|Кожен вибір замінює попередній набір шин. Скажи «Тиск переднє ліве 175 кПа».|Каждый выбор заменяет предыдущий набор шин. Скажи «Давление переднее левое 175 кПа».
Other services|Додаткові роботи|Другие работы
Fast repair|Швидкий ремонт|Быстрый ремонт
No fast repair|Без швидкого ремонту|Без быстрого ремонта
Windshield|Скло|Стекло
No tear off|Не чистити скло|Не чистить стекло
Undo last change|Скасувати зміну|Отменить изменение
Show radar|Показати радар|Показать радар
Proximity radar  ·  BETA|Радар поруч  ·  БЕТА|Радар рядом  ·  БЕТА
Solid bar moving up or down = estimated position ahead or behind. Dashed bar = side only.|Суцільна смужка рухається вгору, коли сусід попереду, і вниз, коли позаду. Пунктир показує лише бік.|Сплошная полоска движется вверх, когда сосед впереди, и вниз, когда сзади. Пунктир показывает только сторону.
Radar edit mode|Редагування радара|Редактирование радара
Edit mode|Режим редагування|Режим редактирования
Center radar|По центру екрана|По центру экрана
Drag the floating radar. Double-click it or turn off edit mode to finish. Position saves automatically.|Перетягни радар мишею. Щоб завершити, двічі клацни по ньому або вимкни режим редагування. Позиція зберігається автоматично.|Перетащи радар мышью. Чтобы закончить, дважды щёлкни по нему или отключи режим редактирования. Позиция сохраняется автоматически.
Size|Розмір|Размер
Opacity|Непрозорість|Непрозрачность
Range|Радіус|Радиус
Horizontal|По горизонталі|По горизонтали
Vertical|По вертикалі|По вертикали
Use borderless windowed mode. Starts off. DEMO uses sample traffic.|Використовуй віконний режим без рамки. Після запуску радар вимкнений. У ДЕМО показано приклад.|Используй оконный режим без рамки. При запуске радар выключен. В ДЕМО показан пример.
Test microphone|Тест мікрофона|Тест микрофона
Five seconds of local recognition. Nothing is sent to iRacing.|П’ять секунд розпізнавання. Команди не надсилаються в iRacing.|Пять секунд распознавания. Команды не отправляются в iRacing.
Race radio|Радіозв’язок|Радиосвязь
Race history|Історія заїздів|История заездов
Voice & AI|Голос і ШІ|Голос и ИИ
Endurance|Команда|Команда
Controls|Керування|Управление
Assistant|Асистент|Ассистент
Connect to iRacing|Під’єднати iRacing|Подключить iRacing
Back to demo|До деморежиму|В деморежим
RACE ENGINEER|ГОНОЧНИЙ ІНЖЕНЕР|ГОНОЧНЫЙ ИНЖЕНЕР
INTERFACE|МОВА ІНТЕРФЕЙСУ|ЯЗЫК ИНТЕРФЕЙСА
DEMO|ДЕМО|ДЕМО
LIVE|НА ТРАСІ|НА ТРАССЕ
Waiting|Очікування|Ожидание
Get Whisper|Завантажити Whisper|Скачать Whisper
Downloading…|Завантаження…|Загрузка…
Ready to talk|Готовий слухати|Готов слушать
Assistant off|Асистент вимкнений|Ассистент выключен
Text mode|Текстовий режим|Текстовый режим
Hands free|Без кнопки|Без кнопки
Hold to talk|Затисни й говори|Зажми и говори
Talk|Говорити|Говорить
Recognizing…|Розпізнаю…|Распознаю…
● Listening|● Слухаю|● Слушаю
No speech detected|Не чую голосу. Перевір мікрофон.|Не слышу голос. Проверь микрофон.
OVERALL  /  CLASS|ПОЗИЦІЯ  /  КЛАС|ПОЗИЦИЯ  /  КЛАСС
FUEL  •  L|ПАЛЬНЕ  •  Л|ТОПЛИВО  •  Л
EST. LAPS  /  AVG L|КОЛА  /  Л НА КОЛО|КРУГИ  /  Л НА КРУГ
AIR  /  TRACK  •  °C|ПОВІТРЯ / ТРАСА  °C|ВОЗДУХ / ТРАССА  °C
Low fuel alert|Мало пального|Мало топлива
DRIVER PROFILE|ПРОФІЛЬ ПІЛОТА|ПРОФИЛЬ ПИЛОТА
MIC LANGUAGE|МОВА КОМАНД|ЯЗЫК КОМАНД
REPLY LANGUAGE|МОВА ВІДПОВІДІ|ЯЗЫК ОТВЕТА
LAPS LEFT • BLANK = AUTO|КІЛ ДО ФІНІШУ • АВТО|ДО ФИНИША • АВТО
Save profile|Зберегти профіль|Сохранить профиль
Voice reply|Озвучення|Озвучка
YOU SAID|РОЗПІЗНАНА ФРАЗА|РАСПОЗНАННАЯ ФРАЗА
ENGINEER|ВІДПОВІДЬ ІНЖЕНЕРА|ОТВЕТ ИНЖЕНЕРА
Radio log|Журнал розмови|Журнал разговора
Send|Надіслати|Отправить
Position|Позиція|Позиция
Weather|Погода|Погода
Fuel|Пальне|Топливо
Strategy|Стратегія|Стратегия
No tires|Без заміни шин|Без замены шин
No fuel|Без заправки|Без заправки
Add 20 liters|Додати 20 л|Добавить 20 л
Confirm|Підтвердити|Подтвердить
Cancel|Скасувати|Отменить
Rejoin|Після піт-стопу|После пит-стопа
Ahead|Попереду|Впереди
Behind|Позаду|Сзади
Sectors|Сектори|Секторы
Fuel saving|Економія|Экономия
Next driver|Наступний пілот|Следующий пилот
Best lap|Найкраще коло|Лучший круг
Last lap|Останнє коло|Последний круг
Tire wear|Стан шин|Износ шин
Tire temperature|Температура шин|Температура шин
Pit menu|Піт-меню|Пит-меню
Last pit stop|Останній піт-стоп|Последний пит-стоп
Delta to best|Різниця з найкращим|Разница с лучшим
Who am I|Моє ім’я|Моё имя
Clear all|Скасувати всі роботи|Отменить все работы
Save settings|Зберегти налаштування|Сохранить настройки
Saved|Збережено|Сохранено
Push to talk|Утримувати для розмови|Удерживать для разговора
Keyboard & wheel|Клавіатура та кермо|Клавиатура и руль
Choose a slot, then press a key or a wheel button. Esc cancels. Delete clears the slot.|Вибери поле й натисни клавішу або кнопку керма. Esc скасовує, Delete видаляє прив’язку.|Выбери поле и нажми клавишу или кнопку руля. Esc отменяет, Delete удаляет привязку.
Scan controllers|Знайти пристрої|Найти устройства
Reset bindings|Скинути прив’язки|Сбросить привязки
No controller detected|Кермо не знайдено|Руль не найден
Already in use|Вже призначено іншій дії|Уже назначено другому действию
Keyboard|Клавіша|Клавиша
Wheel button|Кнопка керма|Кнопка руля
Controller|Пристрій|Устройство
Press now…|Натисни…|Нажми…
Timed out|Час вийшов|Время истекло
Features|Функції|Функции
Pit service commands|Керування піт-стопом|Управление пит-стопом
Speech speed|Темп голосу|Скорость речи
Apply pit commands immediately|Виконувати команди піт-стопу одразу, без підтвердження|Выполнять команды пит-стопа сразу, без подтверждения
Allow pit requests in always listening mode|Дозволити піт-команди під час постійного прослуховування|Разрешить пит-команды в режиме постоянного прослушивания
Direct pit commands|Піт-стоп без підтвердження|Пит-стоп без подтверждения
Pit requests disabled|Керування піт-стопом вимкнено|Управление пит-стопом отключено
Save lap history|Записувати історію кіл|Записывать историю кругов
Show strategy details|Деталі стратегії|Детали стратегии
Show quick commands|Швидкі команди|Быстрые команды
Radio settings|Голосове керування|Голосовое управление
Reply language|Мова відповіді|Язык ответа
Test voice|Перевірити голос|Проверить голос
Microphone   /   Playback   /   Reply voice|Мікрофон   /   Навушники   /   Голос інженера|Микрофон   /   Наушники   /   Голос инженера
Calibrate • stay quiet 3 s|Калібрувати • 3 с тиші|Калибровать • 3 с тишины
Fast short commands (experimental)|Швидкі короткі команди (експериментально)|Быстрые короткие команды (экспериментально)
CPU only (restart)|Тільки CPU (після перезапуску)|Только CPU (после перезапуска)
PTT sounds|Звуки PTT|Звуки PTT
Radio filter|Ефект рації|Эффект рации
Address me by name|Звертатися до мене на ім’я|Обращаться ко мне по имени
Announce closing rivals and driver changes|Сповіщати про зближення та зміну пілотів|Сообщать о сближении и смене пилотов
Local AI  /  Ollama|Локальний ШІ  /  Ollama|Локальный ИИ  /  Ollama
Allow local AI advice for questions (read only)|Поради ШІ без керування піт-стопом|Советы ИИ без управления пит-стопом
Get Ollama|Встановити Ollama|Установить Ollama
List installed|Список моделей|Список моделей
Download / update model|Завантажити чи оновити|Скачать или обновить
Stop download|Зупинити|Остановить
Stint planner|План змін пілотів|План смен пилотов
Team   /   Event or track   /   Maximum laps per stint|Команда   /   Подія чи траса   /   Ліміт кіл на зміну|Команда   /   Событие или трасса   /   Лимит кругов на смену
Pit loss including service (seconds)   /   Tank capacity override (liters, blank = sim)|Втрата часу на піт-стопі, с   /   Бак, л (порожнє поле — з гри)|Потеря на пит-стопе, с   /   Бак, л (пустое поле — из игры)
Follow driver changes by iRacing name (use matching roster names)|Визначати зміну пілота за іменем в iRacing|Определять смену пилота по имени в iRacing
Rotation from now, current driver first (comma separated)|Черга через кому, поточний пілот перший|Очередь через запятую, текущий пилот первый
Save & calculate|Зберегти й розрахувати|Сохранить и рассчитать
Hand over to next driver|Передати наступному пілоту|Передать следующему пилоту
Direct team link|Прямий зв’язок|Прямая связь
Connect peer|Під’єднати напарника|Подключить напарника
Use peer rotation|Застосувати чергу напарника|Применить очередь напарника
Driver comparison|Порівняння пілотів|Сравнение пилотов
Choose sync folder|Вибрати спільну папку|Выбрать общую папку
Local only|Лише локально|Только локально
Refresh|Оновити|Обновить
Race archive|Архів заїздів|Архив заездов
Refresh archive|Оновити архів|Обновить архив
Export CSV|Експорт CSV|Экспорт CSV
Saved laps by event, session and driver • selected history folder|Кола за подією, сесією та пілотом|Круги по событию, сессии и пилоту
Live laps only. Choose a local sync folder shared by your team to exchange lap records. Team, event, driver, UTC time and lap data will be visible there.|У спільній папці будуть доступні команда, сесія, пілот, час і дані кіл.|В общей папке будут доступны команда, сессия, пилот, время и данные кругов.
LAN or VPN • one peer on UDP 47851. Enter peer IPv4 and a shared secret (16+ characters). Shares driver, lap, fuel, roster and recent lap history for the same team and event.|LAN або VPN • UDP 47851. Введи IPv4 напарника та спільну фразу від 16 символів. Надсилаються пілот, коло, пальне, черга й історія кіл цієї команди та події.|LAN или VPN • UDP 47851. Введи IPv4 напарника и общую фразу от 16 символов. Передаются пилот, круг, топливо, очередь и история кругов этой команды и события.
Continuous modes process microphone audio locally in short clips. Use headphones. Wake phrase “PitWall” or “Пітвол”. Push-to-talk and wake phrases support pit requests.|Для постійного прослуховування використовуй навушники. Слово активації «Пітвол». Для піт-команд використовуй кнопку або слово активації.|Для постоянного прослушивания используй наушники. Слово активации «Питвол». Для пит-команд используй кнопку или слово активации.
Interpret complex pit requests with Ollama|Розуміння складних піт-команд через Ollama|Разбор сложных пит-команд через Ollama
Test interpretation|Перевірити розуміння|Проверить понимание
Use push to talk for AI pit requests. Only one tire selection or one fuel amount in liters. Test below without changing the pit menu.|Для голосових піт-команд через ШІ затисни кнопку розмови. Одна команда на шини або заправку в літрах. Тест нижче не змінює піт-меню.|Для голосовых пит-команд через ИИ зажми кнопку разговора. Одна команда на шины или заправку в литрах. Тест ниже не меняет пит-меню.
Voice model|Модель розпізнавання|Модель распознавания
""".Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim().Split('|')).ToDictionary(x=>x[0]);
 string T(string key)=>Phrases.TryGetValue(key,out var values)?values[UiLanguage.SelectedIndex switch{0=>1,2=>2,_=>0}]:key;
 string U(string ua,string en,string ru)=>UiLanguage.SelectedIndex switch{0=>ua,2=>ru,_=>en};
 readonly Dictionary<FrameworkElement,string> originals=new();
 void Translate(DependencyObject node){
    if(node is FrameworkElement el){
        string s=el switch{TextBlock t=>t.Text,Expander exp=>exp.Header as string,ContentControl c=>c.Content as string,_=>null};
        if(originals.TryGetValue(el,out var old))s=old;
        if(s!=null&&!Phrases.ContainsKey(s)&&el is TextBlock&&s.Length>0&&el.Name==""){
            string flat=System.Text.RegularExpressions.Regex.Replace(s,@"\s+"," ");
            s=Phrases.Keys.FirstOrDefault(k=>System.Text.RegularExpressions.Regex.Replace(k,@"\s+"," ")==flat);
        }
        if(s!=null&&Phrases.ContainsKey(s)){
            originals[el]=s;
            if(el is TextBlock t)t.Text=T(s);
            else if(el is Expander exp)exp.Header=T(s);else if(el is ContentControl c){if(c is Button b&&b.Tag==null)b.Tag=s;c.Content=T(s);}
        }
    }
    if(node is ComboBox or TextBox)return;
    foreach(var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>().ToArray())Translate(child);
 }
 void Localize(){
    Translate(this);
    Heading.Text=Navs().First(x=>x.IsChecked==true).Content.ToString();
    Mode.Content=T(demo?"Connect to iRacing":"Back to demo");
    AiInstructions.Text=U("Запусти Ollama й завантаж модель один раз. Звичайні команди працюють без ШІ.","Optional. Start Ollama, download one model once and enable advice. Radio commands work independently.","Запусти Ollama и скачай модель один раз. Обычные команды работают без ИИ.");
    RefreshSlots();ModelState();VoiceButton();
    refreshAt=0;Render();
    if(!recording){
        int mode=Listening.SelectedIndex,style=Personality.SelectedIndex;
        Listening.ItemsSource=new[]{T("Push to talk"),U("Слово активації","Wake phrase","Слово активации"),U("Завжди слухати","Always listening","Всегда слушать")};
        Listening.SelectedIndex=Math.Max(0,mode);
        Personality.ItemsSource=new[]{U("Лаконічний","Concise","Краткий"),U("Підтримка","Encouraging","Поддержка"),U("Технічний","Technical","Технический")};
        Personality.SelectedIndex=Math.Max(0,style);
    }
 }
 void UpdateGuide(){
    if(!started)return;
    Talk.IsEnabled=master&&Voice.Ready&&!installing;
    MicState.Text=T(!master?"Assistant off":!Voice.Ready?"Text mode":Listening.SelectedIndex>0?"Hands free":"Ready to talk");
    if(master&&Voice.Ready&&lastTiming.Length>0)MicState.Text+="  ·  "+lastTiming;
    var sample=InputLang.SelectedIndex switch{1=>"How much fuel is left?",2=>"Сколько топлива осталось?",_=>"Скільки палива залишилось?"};
    Hint.Text=!master?U("Мікрофон і голосові відповіді вимкнені.","Microphone and voice replies are off.","Микрофон и озвучка отключены."):!Voice.Ready?U("Завантаж Whisper один раз. Можна вже вводити текст.","Download Whisper once. You can already type below.","Скачай Whisper один раз. Уже можно вводить текст."):U("Скажи","Try","Скажи")+$" «{sample}»"+(demo?"   →   18.5 L":"");
 }
}
