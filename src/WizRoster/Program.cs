namespace WizRoster;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // The language and font are chosen before any window is made (they are not changed while running).
        AppSettings.Current = AppSettings.Load();
        L.Language = AppSettings.Current.UiLanguage;
        Application.SetDefaultFont(AppSettings.Current.CreateFont());

        Application.Run(new MainForm(args.Length > 0 ? args[0] : null));
    }
}
