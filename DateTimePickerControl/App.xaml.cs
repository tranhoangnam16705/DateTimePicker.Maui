namespace DateTimePickerControl;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    // .NET MAUI 10: use CreateWindow instead of MainPage setter
    protected override Window CreateWindow(IActivationState? activationState)
        => new Window(new AppShell());
}
