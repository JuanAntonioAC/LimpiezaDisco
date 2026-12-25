namespace LimpiezaDisco.App;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell())
        {
            Title = "LimpiezaDisco",
            Width = 980,
            Height = 740
        };
    }
}
