using LimpiezaDisco.App.ViewModels;

namespace LimpiezaDisco.App;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
        BindingContext = new MainViewModel();
    }
}
