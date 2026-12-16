using System.Windows;
public partial class PitApp:Application {
    protected override void OnStartup(StartupEventArgs e){
        if(e.Args is ["--pitwall-hud",var id,var token]&&int.TryParse(id,out int pid)&&Guid.TryParseExact(token,"N",out _)){
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            base.OnStartup(e);
            new HudHost(pid,token).Start();
            return;
        }
        StartupUri=new Uri("Main.xaml",UriKind.Relative);
        base.OnStartup(e);
    }
}
