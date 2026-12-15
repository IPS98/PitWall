using System.Windows;

public partial class PitWindow {
 CancellationTokenSource intentRequest;
 Func<string,string,CancellationToken,Task<Intent>> classify=(model,words,token)=>Intent.Classify(local,model,words,token);
 void StopIntent(){
    intentRequest?.Cancel();
    intentRequest=null;
 }
 void SubmitOrder(Order o,bool passive,bool microphone,string text){
    if(AllowPit.IsChecked!=true){Reply.Text=T("Pit requests disabled");Say(Reply.Text,false);return;}
    if(passive&&Listening.SelectedIndex!=1&&AmbientPit.IsChecked!=true){
        Say(L("Для піт-команди затисни кнопку.","Hold to talk for pit service.","Для пит-команды зажми кнопку."));return;
    }
    if(microphone&&o.Mode==2&&!Radio.HasLitres(text)){
        Say(L("Повтори кількість зі словом літрів.","Repeat the amount with the word liters.","Повтори количество со словом литров."));return;
    }
    if(Direct.IsChecked==true){ExecuteOrder(o);return;}
    pending=o;deadline=Now+12000;
    Say((demo?L("Демо. ","Demo. ","Демо. "):"")+Describe(o)+L(". Підтвердь",". Confirm",". Подтверди"));
 }
 string NoIntent()=>L("Уточни команду. Нічого не змінено.","Please clarify. Nothing changed.","Уточни команду. Без изменений.");
 async Task Interpret(string text,bool service,bool microphone){
    StopIntent();
    using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(service?8:15));
    intentRequest=cts;
    var model=Model.Text.Trim();
    var menu=PitMenu.Read(d);
    long request=questionId,began=Now;
    int rev=revision,session=epoch;
    bool Current()=>intentRequest==cts&&request==questionId&&rev==revision&&session==epoch&&master&&connected&&
        model==Model.Text.Trim()&&pending==null&&checking==null&&!recording&&(service?SmartPit.IsChecked==true&&AllowPit.IsChecked==true:AI.IsChecked==true);
    Reply.Text=L("Уточнюю через Ollama…","Checking with Ollama…","Уточняю через Ollama…");
    try{
        var intent=await classify(model,text,cts.Token);
        if(!Current())return;
        if(cts.IsCancellationRequested){Say(NoIntent());return;}
        if(service){
            if(intent?.Validate(text) is not Order valid||menu==null){Say(NoIntent());return;}
            Refresh();
            if(!Current())return;
            if(Now-began>8000||!menu.Matches(PitMenu.Read(d))){Say(NoIntent());return;}
            SubmitOrder(valid,false,microphone,text);
        }else if(intent?.Query is string query){
            // Only built-in read-only topics can reach this branch.
            Run(query,true);Heard.Text=text;
        }else if(intent==null||intent.Kind!="unknown")Say(NoIntent());
        else Ask(text);
    }catch(Exception){
        if(Current())Say(L("Ollama недоступна. Змін немає.","Ollama unavailable. Nothing changed.","Ollama недоступна. Без изменений."));
    }finally{if(intentRequest==cts)intentRequest=null;}
 }
 async void TestIntent(object sender,RoutedEventArgs e){
    var phrase=IntentPhrase.Text.Trim();
    if(phrase.Length==0)return;
    IntentTest.IsEnabled=false;
    IntentResult.Text="Ollama …";
    try{
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(35));
        var answer=await classify(Model.Text.Trim(),phrase,timeout.Token);
        var order=answer?.Validate(phrase);
        string result=order!=null?Describe(order):answer?.Query??U("Неоднозначно","Unclear","Неоднозначно");
        IntentResult.Text=U("Лише тест","Test only","Только тест")+" · "+result;
    }catch(Exception){IntentResult.Text=U("Перевір Ollama і назву моделі.","Check Ollama and the model name.","Проверь Ollama и название модели.");}
    finally{IntentTest.IsEnabled=true;}
 }
}
