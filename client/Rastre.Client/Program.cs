using Rastre.Client.Api;
using Rastre.Client.Forms;
using Rastre.Client.Ui;

namespace Rastre.Client;

internal static class Program
{
    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Rastre",
        "startup.log");

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        AppSettings.Load();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            Log("ThreadException", e.Exception);
            MessageBox.Show(
                e.Exception.Message,
                "Erreur RASTRE",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                Log("UnhandledException", ex);
                MessageBox.Show(
                    ex.Message,
                    "Erreur fatale RASTRE",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Log("UnobservedTaskException", e.Exception);
            e.SetObserved();
        };

        try
        {
            Log("Info", null, $"Démarrage — API={AppConfig.ApiBaseUrl}");
            var api = new ApiClient(AppConfig.ApiBaseUrl);

            while (true)
            {
                using var login = new LoginForm(api);
                if (login.ShowDialog() != DialogResult.OK)
                {
                    return;
                }

                using var main = new MainForm(api);
                Application.Run(main);

                if (!main.ReloginRequested)
                {
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            Log("Startup", ex);
            MessageBox.Show(
                ex.ToString() + Environment.NewLine + Environment.NewLine +
                "Journal : " + LogPath,
                "Erreur au démarrage RASTRE",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private static void Log(string kind, Exception? ex, string? info = null)
    {
        try
        {
            var dir = Path.GetDirectoryName(LogPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {kind}: {info ?? ex?.ToString() ?? ""}{Environment.NewLine}";
            File.AppendAllText(LogPath, line);
        }
        catch
        {
            // ignore
        }
    }
}
