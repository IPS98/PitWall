# PitWall 0.1 • Windows x64
Experimental personal test build. Start PitWall.exe at normal user privileges. No account or separate .NET installation. A single self-extracting executable caches runtime files under %TEMP%/.net. If native speech loading fails check the Microsoft Visual C++ 2015–2022 x64 runtime and CPU support for AVX2.

## Перша перевірка
1. Запусти в DEMO. Введи довільне ім’я, вибери мови, натисни Save profile. Вибирай збережені профілі зі списку. Мова інтерфейсу англійська. Мікрофон стандартний у Windows.
2. Введи «Яка позиція?» (7 загалом, 4 у класі), «Яка погода?» (24 та 36 °C), «Скільки пального?» (18,5 л), «Стратегія» (14 л для 12 кіл із запасом ще на коло).
3. Натисни Get Whisper. Завантажиться ggml-base.bin з Hugging Face, програма перевірить SHA-256. Після цього для розпізнавання мережа не потрібна. Аудіо обробляється локально в пам’яті. Профілі та модель зберігаються в %LOCALAPPDATA%/PitWall. Windows SAPI озвучує лише за наявності голосу uk-UA, en-US або ru-RU відповідно. Для перевірки звуку спробуй English. За відсутності голосу відповіді залишаються в журналі.
4. Утримуй F8 під час фрази, відпусти та зачекай. Ліміт 9 секунд. Короткі фрази краще тестувати з явно обраною мовою. Клавіші глобальні, перевір конфлікти з біндами гри.
5. Скажи «Не міняй гуму». Перевір повтор команди. F10 скасовує запит. Повтори й натисни F9 протягом 12 секунд. У DEMO має бути Tires 0 of 4. «Дозаправка 20 літрів» і F9 має показати Fuel 20.0 L. Це кількість для додавання, не кінцевий рівень бака.
6. Для живої перевірки обери Test Drive з бензиновим авто, натисни Connect to iRacing. Звір цифри з грою. За кермом на трасі поза піт-лейном перевір одну команду, звір піт-меню вручну. Якщо немає підтвердження за 3 с, зміна все одно могла відбутися. F10 не відкочує надіслані дії. Інші програми та автоматична заправка можуть перезаписати команду. До перевірки уникай залікових гонок.
7. Laps to go вводиться й оновлюється вручну. Для оцінки потрібні два перетини фінішної лінії без піт-стопу. Показано середні за останні до 3, 5 і 10 кіл. Оцінка бере до 5 кіл і додає запас на коло. Не враховує ліміт бака, трафік чи зміну умов. Попередження при залишку до 2,5 кола.

## Command examples
- Position / Яка позиція / Какая позиция
- Weather / Яка погода / Какая погода
- Fuel / Скільки пального / Сколько топлива
- Strategy / Стратегія / Стратегия
- Best lap / Найкраще коло / Лучший круг
- No tires / Не міняй гуму / Не меняй резину
- Add 20 liters / Дозаправка 20 літрів / Заправь 20 литров
- No fuel / Скасуй заправку / Отмени заправку
- Clear all / Скасуй усе / Отмени всё

Orders use a fixed grammar. Fuel input accepts whole numbers 1–150 and some number words. One request per utterance. No free-form AI, forecast, competitor tracking, wheel input, tire selection, team sync, history, wake word or continuous listening in 0.1.

## Build
Open PitWall.csproj using the .NET 10 SDK. Run dotnet publish PitWall.csproj -c Release -o dist. Run dotnet run --project Tests to exercise the parser, fuel logic and a synthetic shared memory buffer. No Windows or simulator integration tests performed. Build is unsigned.

## Next milestones
1. Verify live telemetry, PT math, latency, speech accuracy and pit readback across cars. Add wheel mapping, selectable devices and offline Ukrainian TTS.
2. Add class gaps, multi-lap pace trends, sector comparisons, automatic lap estimates and stint alerts.
3. Add driver history, endurance roster, handover planner, optional team sync, wake word and always listening with explicit opt-in. Keep action confirmation independent of any future language model.
