using System.IO;
using System.Windows;
using Winco.Core.Config;

namespace Winco.App;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    public WincoConfig? Config { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        string directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Winco");
        var store = new ConfigStore(directory);

        try
        {
            Config = store.Load();
            if (!File.Exists(Path.Combine(directory, "config.json")))
            {
                store.Save(Config);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"O Winco não conseguiu aceder à configuração.\n{exception.Message}", "Winco",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}

