using System.Windows;
using MURIC.Application.UseCases;
using MURIC.Desktop.Views;
using MURIC.Infrastructure.Avro;
using MURIC.Infrastructure.DataSources;

namespace MURIC.Desktop;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var databaseService = new SqlServerMuricService();
        var avroWriter = new MuricAvroFileWriter();
        var avroReader = new MuricAvroFileReader();
        var generateUseCase = new GenerateMuricAvroFromDatabase(databaseService, avroWriter);

        var loginWindow = new DatabaseConnectionWindow(databaseService);
        var connected = loginWindow.ShowDialog();

        if (connected != true || loginWindow.ConnectionSettings is null)
        {
            Shutdown();
            return;
        }

        var mainWindow = new MainWindow(databaseService, generateUseCase, avroReader, loginWindow.ConnectionSettings);
        MainWindow = mainWindow;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        mainWindow.Show();
    }
}
