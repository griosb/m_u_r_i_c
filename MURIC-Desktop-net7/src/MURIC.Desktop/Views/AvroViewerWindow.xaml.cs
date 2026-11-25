using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace MURIC.Desktop.Views;

public partial class AvroViewerWindow : Window
{
    private readonly string _avroPath;
    private readonly string _jsonContent;

    public AvroViewerWindow(string avroPath, string jsonContent)
    {
        InitializeComponent();
        _avroPath = avroPath;
        _jsonContent = jsonContent;

        FilePathText.Text = avroPath;
        JsonContentBox.Text = jsonContent;
    }

    private void SaveJsonButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Exportar vista previa JSON",
            Filter = "Archivo JSON|*.json",
            FileName = Path.GetFileNameWithoutExtension(_avroPath) + ".json",
            InitialDirectory = Path.GetDirectoryName(_avroPath)
        };

        if (dialog.ShowDialog() == true)
        {
            File.WriteAllText(dialog.FileName, _jsonContent);
            MessageBox.Show(this, $"JSON exportado en:\n{dialog.FileName}", "Exportación completada", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
