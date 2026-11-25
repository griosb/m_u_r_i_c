using System.Windows;
using System.Windows.Media;
using MURIC.Application.Interfaces;
using MURIC.Domain.Entities;

namespace MURIC.Desktop.Views;

public partial class DatabaseConnectionWindow : Window
{
    private readonly IMuricDatabaseService _databaseService;

    public DatabaseConnectionSettings? ConnectionSettings { get; private set; }

    public DatabaseConnectionWindow(IMuricDatabaseService databaseService, DatabaseConnectionSettings? current = null)
    {
        InitializeComponent();
        _databaseService = databaseService;

        if (current is not null)
        {
            ServerBox.Text = current.Server;
            DatabaseBox.Text = current.Database;
            UsernameBox.Text = current.Username;
            PasswordBox.Password = current.Password;
            PasswordTextBox.Text = current.Password;
            TrustCertCheckBox.IsChecked = current.TrustServerCertificate;
        }
    }

    private string GetCurrentPassword()
        => ShowPasswordToggle.IsChecked == true ? PasswordTextBox.Text : PasswordBox.Password;

    private void ShowPasswordToggle_Checked(object sender, RoutedEventArgs e)
    {
        PasswordTextBox.Text = PasswordBox.Password;
        PasswordBox.Visibility = Visibility.Collapsed;
        PasswordTextBox.Visibility = Visibility.Visible;
        PasswordTextBox.Focus();
        PasswordTextBox.CaretIndex = PasswordTextBox.Text.Length;
    }

    private void ShowPasswordToggle_Unchecked(object sender, RoutedEventArgs e)
    {
        PasswordBox.Password = PasswordTextBox.Text;
        PasswordTextBox.Visibility = Visibility.Collapsed;
        PasswordBox.Visibility = Visibility.Visible;
        PasswordBox.Focus();
    }

    private DatabaseConnectionSettings? TryBuildSettings()
    {
        var server = ServerBox.Text.Trim();
        var database = DatabaseBox.Text.Trim();
        var username = UsernameBox.Text.Trim();
        var password = GetCurrentPassword();

        if (string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(database) || string.IsNullOrWhiteSpace(username))
        {
            SetStatus("Complete servidor, base de datos y usuario SQL.", isError: true);
            return null;
        }

        return new DatabaseConnectionSettings
        {
            Server = server,
            Database = database,
            Username = username,
            Password = password,
            TrustServerCertificate = TrustCertCheckBox.IsChecked == true
        };
    }

    private async void TestButton_Click(object sender, RoutedEventArgs e)
    {
        var settings = TryBuildSettings();
        if (settings is null) return;

        SetBusy(true, "Probando conexión a SQL Server...");
        try
        {
            await _databaseService.TestConnectionAsync(settings);
            SetStatus("Conexión exitosa con la base de datos.", isError: false);
        }
        catch (Exception ex)
        {
            SetStatus($"Error de conexión: {ex.Message}", isError: true);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void ConnectButton_Click(object sender, RoutedEventArgs e)
    {
        var settings = TryBuildSettings();
        if (settings is null) return;

        SetBusy(true, "Validando conexión a SQL Server...");
        try
        {
            await _databaseService.TestConnectionAsync(settings);
            ConnectionSettings = settings;
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            SetStatus($"No se pudo conectar: {ex.Message}", isError: true);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy, string? message = null)
    {
        TestButton.IsEnabled = !busy;
        ConnectButton.IsEnabled = !busy;
        if (message is not null)
        {
            StatusText.Foreground = new SolidColorBrush(Color.FromRgb(0x52, 0x65, 0x79));
            StatusText.Text = message;
        }
    }

    private void SetStatus(string message, bool isError)
    {
        StatusText.Foreground = isError
            ? new SolidColorBrush(Color.FromRgb(0xB4, 0x23, 0x18))
            : new SolidColorBrush(Color.FromRgb(0x13, 0x73, 0x33));
        StatusText.Text = message;
    }
}
