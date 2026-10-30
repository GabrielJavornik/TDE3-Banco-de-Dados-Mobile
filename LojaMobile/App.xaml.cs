using LojaMobile.Pages;

namespace LojaMobile;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Light;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var navigation = new NavigationPage(new HomePage(new LojaSession()))
        {
            BarBackgroundColor = Color.FromArgb("#0D766E"),
            BarTextColor = Colors.White
        };
        var window = new Window(navigation) { Title = "TDE 3 - Gestão de compras" };
#if WINDOWS
        window.Width = 620;
        window.Height = 930;
        window.MinimumWidth = 380;
        window.MinimumHeight = 600;
#endif
        return window;
    }
}
