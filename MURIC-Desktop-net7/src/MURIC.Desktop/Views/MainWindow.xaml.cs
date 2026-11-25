using System.IO;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using MURIC.Application.Interfaces;
using MURIC.Application.UseCases;
using MURIC.Domain.Entities;

namespace MURIC.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly IMuricDatabaseService _databaseService;
    private readonly GenerateMuricAvroFromDatabase _generateUseCase;
    private readonly IAvroFileReader _avroReader;
    private DatabaseConnectionSettings _dbSettings;
    private string? _lastGeneratedAvroPath;

    public MainWindow(
        IMuricDatabaseService databaseService,
        GenerateMuricAvroFromDatabase generateUseCase,
        IAvroFileReader avroReader,
        DatabaseConnectionSettings dbSettings)
    {
        InitializeComponent();
        _databaseService = databaseService;
        _generateUseCase = generateUseCase;
        _avroReader = avroReader;
        _dbSettings = dbSettings;

        PeriodPicker.SelectedDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month));
        OutputDirectoryBox.Text = string.Empty;

        RefreshDbSummary();
    }

    private void RefreshDbSummary()
    {
        DbConnectionSummary.Text = $"Servidor: {_dbSettings.Server}   |   Base de datos: {_dbSettings.Database}   |   Usuario: {_dbSettings.Username}";
    }

    private void ToggleEntityHelpButton_Changed(object sender, RoutedEventArgs e)
    {
        EntityHelpPanel.Visibility = ToggleEntityHelpButton.IsChecked == true
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void ChangeDbButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new DatabaseConnectionWindow(_databaseService, _dbSettings)
        {
            Owner = this
        };

        if (dialog.ShowDialog() == true && dialog.ConnectionSettings is not null)
        {
            _dbSettings = dialog.ConnectionSettings;
            RefreshDbSummary();
            SetStatus("Conexión a base de datos actualizada correctamente.", isError: false);
        }
    }

    private void BrowseOutput_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Seleccione la carpeta de salida para el archivo AVRO",
            UseDescriptionForTitle = true,
            SelectedPath = Directory.Exists(OutputDirectoryBox.Text)
                ? OutputDirectoryBox.Text
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            OutputDirectoryBox.Text = dialog.SelectedPath;
        }
    }

    private async void GenerateAvroButton_Click(object sender, RoutedEventArgs e)
    {
        var entityType = EntityTypeBox.Text.Trim();
        var entityCode = EntityCodeBox.Text.Trim();
        var outputDir = OutputDirectoryBox.Text.Trim();
        var numRadic = NumRadicBox.Text.Trim();

        if (!int.TryParse(entityType, out _) || !int.TryParse(entityCode, out _))
        {
            SetStatus("El tipo de entidad y el código de entidad deben ser valores numéricos enteros.", isError: true);
            return;
        }

        if (PeriodPicker.SelectedDate is null)
        {
            SetStatus("Seleccione la fecha del período a transmitir.", isError: true);
            return;
        }

        if (string.IsNullOrWhiteSpace(outputDir) || !Directory.Exists(outputDir))
        {
            SetStatus("Debe seleccionar una carpeta de salida antes de generar el archivo AVRO.", isError: true);
            MessageBox.Show(
                this,
                "Por favor seleccione primero una carpeta de salida usando el botón 'Examinar'.",
                "Ruta de salida obligatoria",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        var entity = new EntityConfiguration
        {
            EntityTypeCode = entityType,
            EntityCode = entityCode,
            ReportingPeriod = DateOnly.FromDateTime(PeriodPicker.SelectedDate.Value)
        };

        var saveDialog = new SaveFileDialog
        {
            Title = "Guardar archivo AVRO MURIC",
            Filter = "Archivo AVRO|*.avro|Todos los archivos|*.*",
            DefaultExt = ".avro",
            FileName = entity.BuildBaseFileName() + ".avro",
            InitialDirectory = Directory.Exists(outputDir)
                ? outputDir
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };

        if (saveDialog.ShowDialog(this) != true)
            return;

        var chosenFilePath = saveDialog.FileName;
        var chosenDir = Path.GetDirectoryName(chosenFilePath);
        if (!string.IsNullOrWhiteSpace(chosenDir))
            OutputDirectoryBox.Text = chosenDir;

        GenerateAvroButton.IsEnabled = false;
        ChangeDbButton.IsEnabled = false;
        SetStatus($"Ejecutando [dbo].[SPRPT_MURIC] para {entity.ReportingPeriod:MM/yyyy} y generando archivo AVRO...", isError: false, isNeutral: true);

        try
        {
            var result = await _generateUseCase.ExecuteAsync(
                _dbSettings,
                entity,
                chosenFilePath,
                string.IsNullOrWhiteSpace(numRadic) ? null : numRadic);

            _lastGeneratedAvroPath = result.AvroFilePath;

            SetStatus(
                $"Archivo AVRO generado correctamente: {result.AvroFilePath} " +
                $"(Créditos: {result.CreditsCount}, Demográficos: {result.AttributesCount}, Movimientos: {result.MovementsCount}).",
                isError: false);

            MessageBox.Show(
                this,
                $"Archivo AVRO generado sin cifrado:\n\n{result.AvroFilePath}\n\n" +
                $"Créditos: {result.CreditsCount}\n" +
                $"Demográficos: {result.AttributesCount}\n" +
                $"Movimientos: {result.MovementsCount}",
                "Generación MURIC completada",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            SetStatus($"Error al generar el archivo AVRO: {ex.Message}", isError: true);
            MessageBox.Show(
                this,
                ex.Message,
                "Error al generar AVRO",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            GenerateAvroButton.IsEnabled = true;
            ChangeDbButton.IsEnabled = true;
        }
    }

    private async void InspectAvroButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Seleccione un archivo AVRO para inspeccionar",
            Filter = "Archivos AVRO|*.avro|Todos los archivos|*.*",
            InitialDirectory = !string.IsNullOrWhiteSpace(_lastGeneratedAvroPath) && File.Exists(_lastGeneratedAvroPath)
                ? Path.GetDirectoryName(_lastGeneratedAvroPath)
                : Directory.Exists(OutputDirectoryBox.Text)
                    ? OutputDirectoryBox.Text
                    : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            FileName = !string.IsNullOrWhiteSpace(_lastGeneratedAvroPath) && File.Exists(_lastGeneratedAvroPath)
                ? Path.GetFileName(_lastGeneratedAvroPath)
                : string.Empty
        };

        if (dialog.ShowDialog() != true)
            return;

        InspectAvroButton.IsEnabled = false;
        SetStatus($"Leyendo archivo AVRO: {dialog.FileName}...", isError: false, isNeutral: true);

        try
        {
            var json = await Task.Run(() => _avroReader.ReadAsPrettyJsonAsync(dialog.FileName));
            SetStatus($"Vista previa cargada para: {dialog.FileName}", isError: false);

            var viewer = new AvroViewerWindow(dialog.FileName, json)
            {
                Owner = this
            };
            viewer.ShowDialog();
        }
        catch (Exception ex)
        {
            SetStatus($"Error al leer el archivo AVRO: {ex.Message}", isError: true);
            MessageBox.Show(this, ex.Message, "Error al leer AVRO", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            InspectAvroButton.IsEnabled = true;
        }
    }

    private void SetStatus(string message, bool isError, bool isNeutral = false)
    {
        StatusText.Foreground = isNeutral
            ? new SolidColorBrush(Color.FromRgb(0x52, 0x65, 0x79))
            : isError
                ? new SolidColorBrush(Color.FromRgb(0xB4, 0x23, 0x18))
                : new SolidColorBrush(Color.FromRgb(0x13, 0x73, 0x33));
        StatusText.Text = message;
    }

    // Manejadores preservados para la sección de archivos (actualmente oculta/deshabilitada)
    private static string? PickFile()
    {
        var d = new OpenFileDialog { Filter = "Archivos compatibles|*.xlsx;*.xlsm;*.csv|Excel|*.xlsx;*.xlsm|CSV|*.csv" };
        return d.ShowDialog() == true ? d.FileName : null;
    }

    private void BrowseCredits_Click(object sender, RoutedEventArgs e) => CreditsPath.Text = PickFile() ?? CreditsPath.Text;
    private void BrowseAttributes_Click(object sender, RoutedEventArgs e) => AttributesPath.Text = PickFile() ?? AttributesPath.Text;
    private void BrowseMovements_Click(object sender, RoutedEventArgs e) => MovementsPath.Text = PickFile() ?? MovementsPath.Text;
}
