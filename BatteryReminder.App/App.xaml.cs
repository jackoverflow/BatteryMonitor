namespace BatteryReminder.App;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var services = IPlatformApplication.Current?.Services;
        MainPage? mainPage = null;
        
        if (services != null)
        {
            mainPage = services.GetService<MainPage>();
        }
        
        return new Window(mainPage ?? new MainPage()) { Title = "BatteryReminder.App" };
    }
}