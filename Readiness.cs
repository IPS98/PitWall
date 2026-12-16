using System.IO;
using System.Windows;
using System.Text.RegularExpressions;
using System.Text.Json;

static class LocalSettings {
 public static void Write(string path,string json){
    string part=path+"."+Guid.NewGuid().ToString("N")+".tmp";
    try{File.WriteAllText(part,json);File.Move(part,path,true);}
    finally{File.Delete(part);}
 }
}
public partial class PitWindow {
 static bool RegexPitIntent(string text)=>Regex.IsMatch(text,@"^(?:(?:на наступному піт[ -]?стопі|на следующем пит[ -]?стопе|on the next stop),? )?(?:заправь?|дозаправь?|залий|залей|долий|долей|заміни|замени|поставь?|очисти|поменяй|поміняй|тиск|давление|add|change|fit|replace|refuel|set pressure|clean windshield)\b");
 void ShowMicResult(string text,long ms){
    string transcript=string.IsNullOrWhiteSpace(text)?T("No speech detected"):text;
    string action="";
    string rawKey=Radio.Clean(text);
    string DescribeTopic(string key)=>CommandGuide.Entries.FirstOrDefault(e=>e.Key==key)?.Examples[Math.Max(0,UiLanguage.SelectedIndex)][0]??key;
    if(RadioCheck(text)||RadioContext.ClippedCheck(text))action=U("Перевірка зв’язку","Radio check","Проверка связи");
    else if(VoiceName(text) is string name)action=U("Ім’я","Name","Имя")+" · "+name;
    else if(IsNameQuery(text))action=T("Who am I");
    else if(tune.Aliases.TryGetValue(rawKey,out var alias))action=DescribeTopic(alias);
    else if(CommandGuide.Topic(rawKey) is {Length:>0} known)action=DescribeTopic(known);
    else if(RadioContext.Reserve(text,conversation.Fuel(Now)) is int extra&&extra>0)action=U("Резерв у колах","Reserve laps","Запас в кругах")+" · "+extra;
    else if(RaceIntent.Planned(text))action=Plan();
    else if(RaceIntent.Topic(Radio.Clean(text)) is {Length:>0} topic)action=topic;
    else if((PitPlan.Parse(text)??PhraseBook.ExtendedOrder(text)) is Order order)
        action=order.Mode==2&&!Radio.HasLitres(text)?U("Повтори з одиницею виміру","Repeat with units","Повтори с единицей измерения"):Describe(order);
    else if(PitChange.Requested(text))action=T("Undo last change");
    else if(RadioContext.Approximate(rawKey) is {Length:>0} similar)action="≈ "+DescribeTopic(similar);
    else if(RegexPitIntent(Radio.Clean(text)))action=U("Неоднозначна команда","Unclear command","Неоднозначная команда");
    MicReport.Text=$"«{transcript}»"+(action.Length>0?"  →  "+action:"")+$"   ·   {ms} ms   ·   "+U("Лише тест","Test only","Только тест");
 }
 async void CheckMic(object sender,RoutedEventArgs e){
    if(!master||!Voice.Ready||busy||calibrating||Listening.SelectedIndex!=0||checking!=null||pending!=null){
        MicReport.Text=U("Увімкни асистента, завантаж Whisper і вибери режим «Затисни й говори». Дочекайся завершення поточної команди.","Enable the assistant, install Whisper and choose Push to talk. Wait for pending commands.","Включи ассистента, скачай Whisper и выбери режим кнопки. Дождись завершения команды.");return;
    }
    calibrating=true;MicTest.IsEnabled=false;
    int token=revision;
    try{
        Playback.Interrupt();voice.Peak=0;
        string lang=new[]{"uk","en","ru","auto"}[InputLang.SelectedIndex];
        var audio=voice.Start(Devices.SelectedIndex-1);
        for(int i=0;i<50&&!audio.IsCompleted&&token==revision;i++){
            if(i%10==0)MicReport.Text=U("Говори зараз","Speak now","Говори сейчас")+$"   {5-i/10} s";
            MicMeter.Value=voice.Peak;voice.Peak=0;
            await Task.Delay(100);
        }
        voice.Stop();
        var bytes=await audio.WaitAsync(TimeSpan.FromSeconds(3));
        if(token!=revision){MicReport.Text=T("Cancel");return;}
        MicReport.Text=T("Recognizing…");
        voice.ShortCommands=ShortCommands.IsChecked==true;
        var timer=System.Diagnostics.Stopwatch.StartNew();
        var text=await Task.Run(()=>voice.Decode(bytes,lang));
        if(token==revision)ShowMicResult(text,timer.ElapsedMilliseconds);
        else MicReport.Text=T("Cancel");
    }catch(Exception ex){MicReport.Text=ex.GetBaseException().Message;}
    finally{voice.Release();calibrating=false;MicMeter.Value=0;MicTest.IsEnabled=true;}
 }
}
