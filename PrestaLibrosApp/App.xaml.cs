namespace PrestaLibrosApp
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            // los colores de la marca estan pensados para tema claro
            UserAppTheme = AppTheme.Light;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}
