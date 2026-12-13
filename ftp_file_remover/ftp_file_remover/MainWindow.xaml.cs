using FluentFTP;
using ftp_file_remover.model;
using Microsoft.Win32;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;

namespace ftp_file_remover
{
    public partial class MainWindow : Window
    {
        private FtpClient? _ftpClient;
        private string remotePath = string.Empty;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void SetConfig(string host, int port, string login, string password)
        {
            try
            {
                if (_ftpClient is not null)
                {
                    _ftpClient.Disconnect();
                    _ftpClient.Dispose();
                    _ftpClient = null;
                }

                var ftpClient = new FtpClient(host, login, password) { Port = port };

                ftpClient.Config.ConnectTimeout = 5000;
                ftpClient.Config.EncryptionMode = FtpEncryptionMode.None;
                ftpClient.Config.DisconnectWithQuit = true;
                ftpClient.Config.RetryAttempts = 2;
                ftpClient.Config.InternetProtocolVersions = FtpIpVersion.IPv4;

                ftpClient.Connect();
                _ftpClient = ftpClient;

            }
            catch (Exception ex)
            {
                MessageBox.Show("Błąd połączenia: " + ex.Message);
            }

        }


        private async void TestConnectionButton_Click(object sender, RoutedEventArgs e)
        {
            string host = string.Empty, login = string.Empty, password = string.Empty;
            int port = 0;
            

            if (AuthModeTabControl.SelectedIndex == 0) 
            {
                // recznie:
                host = string.IsNullOrWhiteSpace(HostTextBox.Text) ? "localhost" : HostTextBox.Text.Trim();
                port = int.TryParse(PortTextBox.Text, out int p) ? p : 21;
                login = string.IsNullOrWhiteSpace(UsernameTextBox.Text) ? "anonymous" : UsernameTextBox.Text.Trim();
                password = string.IsNullOrWhiteSpace(PasswordBox.Password) ? "anonymous" : PasswordBox.Password.Trim();
                remotePath = string.IsNullOrWhiteSpace(RemotePathTextBox.Text) ? "/" : RemotePathTextBox.Text.Trim();

            }
            else if(AuthModeTabControl.SelectedIndex == 1)
            {
                // z pliku tekstowego:
                foreach(var line in TxtPreviewTextBox.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = line.Split('=');
                    if (parts.Length == 2)
                    {
                        var key = parts[0].Trim().ToLower();
                        var value = parts[1].Trim();
                        switch (key)
                        {
                            case "host":
                                host = value;
                                break;
                            case "port":
                                port = int.TryParse(value, out int p) ? p : 21;
                                break;
                            case "user":
                                login = value;
                                break;
                            case "password":
                                password = value;
                                break;
                            case "remotepath":
                                remotePath = value;
                                break;
                        }
                    }
                }
            }
            else if(AuthModeTabControl.SelectedIndex == 2)
            {
                try
                {
                    using var xmlFilePath = new FileStream(XmlFilePathTextBox.Text, FileMode.Open);
                    var xmlfile = await XDocument.LoadAsync(xmlFilePath, LoadOptions.None, cancellationToken: default);

                    host = xmlfile.Root?.Element("Host")?.Value ?? "localhost";
                    port = int.TryParse(xmlfile.Root?.Element("Port")?.Value, out int p) ? p : 21;
                    login = xmlfile.Root?.Element("Username")?.Value ?? "anonymous";
                    password = xmlfile.Root?.Element("Password")?.Value ?? "anonymous";
                    remotePath = xmlfile.Root?.Element("RemotePath")?.Value ?? "/";
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Błąd odczytu pliku XML: " + ex.Message);
                    return;
                }
            }

            SetConfig(host, port, login, password);

            if (_ftpClient is not null && _ftpClient.IsConnected)
            {
                StatusHeaderText.Text = "Połączono";
            }
            else
            {
                StatusHeaderText.Text = "Niepołączono";
            }


        }

        private async void ScanButton_Click(object sender, RoutedEventArgs e)
        {
            if (_ftpClient is null || !_ftpClient.IsConnected)
            {
                MessageBox.Show("Nie połączono z serwerem FTP. Proszę najpierw przetestować połączenie.", "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            FilesDataGrid.Items.Clear();

            var selectedComboBoxItem = DateConditionComboBox.SelectedItem as ComboBoxItem;
            string deleteCondition = selectedComboBoxItem?.Content.ToString()!;

            if(!CutoffDatePicker.SelectedDate.HasValue)
            {
                MessageBox.Show("Proszę wybrać datę.", "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            DateTime date = CutoffDatePicker.SelectedDate.Value;
            bool deleteEmptyFolders = DeleteEmptyFoldersCheckBox.IsChecked  ?? false;

            string extensionFilter = FileFilterTextBox.Text.Trim();
            if (!Regex.IsMatch(extensionFilter, @"(?i)(?:\.(?:tar\.(?:gz|bz2|xz|zst))|\.(?![./\\])([^./\\]+))$") && !string.IsNullOrEmpty(extensionFilter))
            {
                MessageBox.Show("Proszę wpisać poprawny filtr rozszerzeń.(np. .pdf)", "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            var items = _ftpClient.GetListing(remotePath, FtpListOption.Recursive);
            
            bool isOlderCondition = deleteCondition.Equals("starsze niż wybrana data", StringComparison.OrdinalIgnoreCase);

            var filteredItems = items
                .Where(item =>
                {
                    bool matchesDate = isOlderCondition
                        ? (item.Modified < date )
                        : (item.Modified.Date == date.Date);

                    bool isSkippedEmptyFolder = !deleteEmptyFolders
                        && item.Type == FtpObjectType.Directory
                        && item.Size == 0;

                    bool extensionRequired = extensionFilter == "." + item.Name.Split(".").Last();

                    return matchesDate && !isSkippedEmptyFolder && (extensionRequired || string.IsNullOrEmpty(extensionFilter));
                })
                .Select(item => new ElementToDeleteData
                {
                    Name = item.Name,
                    RemotePath = item.FullName,
                    SizeFormatted = item.Size,
                    ModifiedDate = item.Modified,
                    Type = item.Type
                });

            foreach (var row in filteredItems)
            {
                FilesDataGrid.Items.Add(row);
            }

            FilesSummaryText.Text = $"Znaleziono: {filteredItems.Count()} elementów ({filteredItems.Sum(x => x.SizeFormatted) / (1024.0 * 1024.0):F2} MB)";
            if (!string.IsNullOrEmpty(extensionFilter))
                MessageBox.Show("Przy usuwaniu plików o konkretnym rozszerzeniu, pozostałe po nich puste foldery nie zostaną usunięte.", "UWAGA", MessageBoxButton.OK, MessageBoxImage.Hand);

        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var itemsToDeletion = FilesDataGrid.Items
                    .Cast<ElementToDeleteData>()
                    .ToList();

                _ftpClient!.SetWorkingDirectory("/");

                foreach (ElementToDeleteData item in itemsToDeletion)
                {
                    if (item.Type == FtpObjectType.File)
                    {
                        _ftpClient!.DeleteFile(item.RemotePath);
                    }
                    else
                    {
                        _ftpClient!.DeleteDirectory(item.RemotePath);
                    }
                }
            }
            catch(Exception ex)
            {
                MessageBox.Show("Błąd podczas usuwania plików: " + ex.Message, "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void ExportXmlTemplate_Click(object sender, RoutedEventArgs e)
        {
            var xmlTemplate = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement("FtpConfig",
                    new XElement("Host", "null"),
                    new XElement("Port", "null"),
                    new XElement("Username", "null"),
                    new XElement("Password", "null"),
                    new XElement("RemotePath", "null")
                )
            );
            using var newFile = new FileStream("ftp-config.xml", FileMode.Create);
            await xmlTemplate.SaveAsync(newFile, SaveOptions.None, cancellationToken: default);
        }

        private void BrowseXmlFile_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Pliki XML (*.xml)|*.xml|Wszystkie pliki (*.*)|*.*";
            if (openFileDialog.ShowDialog() == true)
            {
                XmlFilePathTextBox.Text = openFileDialog.FileName;
            }
            
        }

        private async void BrowseTxtFile_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Pliki tekstowe (*.txt)|*.txt|Wszystkie pliki (*.*)|*.*";
            if (openFileDialog.ShowDialog() == true)
            {
                TxtFilePathTextBox.Text = openFileDialog.FileName;
            }
            await ReadTxtFile(openFileDialog.FileName);
        }

        private async Task ReadTxtFile(string filePath)
        {
            using var reader = new StreamReader(filePath, Encoding.UTF8);
            TxtPreviewTextBox.Text = await reader.ReadToEndAsync();
        }

        private void BlockDeletionOfEmptyFolders(object sender, TextChangedEventArgs e)
        {
            var obj = sender as TextBox;
            if (string.IsNullOrWhiteSpace(obj?.Text))
            {
                DeleteEmptyFoldersCheckBox.IsEnabled = true;
            }
            else
            {
                DeleteEmptyFoldersCheckBox.IsEnabled = false;
            }
        }

    }
}