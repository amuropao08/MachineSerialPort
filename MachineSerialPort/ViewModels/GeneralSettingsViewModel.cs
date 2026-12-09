using MachineSerialPort.Helpers;
using MaterialDesignThemes.Wpf;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace MachineSerialPort.ViewModels
{
    public class GeneralSettingsViewModel : INotifyPropertyChanged
    {
        public string OriClient { get; set; } = string.Empty;
        public bool OriIsPacking { get; set; }

        private string _selectedClient = "QAS";
        public string SelectedClient
        {
            get => _selectedClient;
            set { if (_selectedClient != value) { _selectedClient = value; OnPropertyChanged(); } }
        }

        private string _otpRequestEmail = string.Empty;
        public string OTPRequestEmail
        {
            get => _otpRequestEmail;
            set { if (_otpRequestEmail != value) { _otpRequestEmail = value; OnPropertyChanged(); } }
        }

        private bool _isPackingEnable;
        public bool IsPackingEnable
        {
            get => _isPackingEnable;
            set { if (_isPackingEnable != value) { _isPackingEnable = value; OnPropertyChanged(); } }
        }

        private bool _isShowTestSendDataButton;
        public bool IsShowTestSendDataButton
        {
            get => _isShowTestSendDataButton;
            set { if (_isShowTestSendDataButton != value) { _isShowTestSendDataButton = value; OnPropertyChanged(); } }
        }

        private string _printerIp = "192.168.47.7";
        public string PrinterIp
        {
            get => _printerIp;
            set
            {
                if (_printerIp != value)
                {
                    _printerIp = value;
                    OnPropertyChanged();
                    ValidatePrinterIp();
                }
            }
        }

        private string _ipErrorMessage = string.Empty;
        public string IpErrorMessage
        {
            get => _ipErrorMessage;
            set { if (_ipErrorMessage != value) { _ipErrorMessage = value; OnPropertyChanged(); } }
        }

        private string _printerPort = "9100";
        public string PrinterPort
        {
            get => _printerPort;
            set
            {
                if (_printerPort != value)
                {
                    _printerPort = value;
                    OnPropertyChanged();
                    ValidatePrinterPort();
                }
            }
        }

        private string _portErrorMessage = string.Empty;
        public string PortErrorMessage
        {
            get => _portErrorMessage;
            set { if (_portErrorMessage != value) { _portErrorMessage = value; OnPropertyChanged(); } }
        }

        private string _selectedConnectionType = "USB";
        public string SelectedConnectionType
        {
            get => _selectedConnectionType;
            set
            {
                if (_selectedConnectionType != value)
                {
                    _selectedConnectionType = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsLanSelected));
                    OnPropertyChanged(nameof(IsUsbSelected));
                }
            }
        }

        private string _selectedPrinterName = string.Empty;
        public string SelectedPrinterName
        {
            get => _selectedPrinterName;
            set
            {
                if (_selectedPrinterName != value)
                {
                    _selectedPrinterName = value;
                    OnPropertyChanged();
                    // Automatically update port text display if desired
                    DetectedUsbPort = PrinterHelper.GetPrinterPort(value);
                }
            }
        }

        private string _detectedUsbPort = string.Empty;
        public string DetectedUsbPort
        {
            get => _detectedUsbPort;
            set { if (_detectedUsbPort != value) { _detectedUsbPort = value; OnPropertyChanged(); } }
        }

        public ObservableCollection<string> SelectedClients { get; set; } = new ObservableCollection<string> { "QAS", "PRD" };
        public ObservableCollection<string> ConnectionTypes { get; } = new ObservableCollection<string> { "LAN", "USB" };
        public ObservableCollection<string> InstalledPrinters { get; } = new ObservableCollection<string>();

        public bool IsLanSelected => SelectedConnectionType == "LAN";
        public bool IsUsbSelected => SelectedConnectionType == "USB";
        public ICommand SaveCommand { get; }

        public GeneralSettingsViewModel()
        {
            LoadSettings();
            // แก้ไข CS1593: ปรับให้ใช้ Action และ Func<bool> แบบไม่รับ parameter ให้ตรงกับ RelayCommand
            SaveCommand = new RelayCommand(async () => await SaveData(), () => CanSave());
        }

        private bool ValidatePrinterIp()
        {
            if (string.IsNullOrWhiteSpace(PrinterIp))
            {
                IpErrorMessage = "IP Address cannot be empty.";
                return false;
            }

            if (!IpValidationHelper.IsValidIp(PrinterIp))
            {
                IpErrorMessage = "Invalid IP format (e.g., 192.168.1.200).";
                return false;
            }

            IpErrorMessage = string.Empty;
            return true;
        }

        private bool ValidatePrinterPort()
        {
            if (!int.TryParse(PrinterPort, out int port) || port <= 0 || port > 65535)
            {
                PortErrorMessage = "Invalid port (1-65535).";
                return false;
            }
            PortErrorMessage = string.Empty;
            return true;
        }

        public void RefreshInstalledPrinters()
        {
            InstalledPrinters.Clear();
            foreach (var printer in PrinterHelper.GetInstalledPrinters())
            {
                InstalledPrinters.Add(printer);
            }

            if (InstalledPrinters.Count > 0 && string.IsNullOrEmpty(SelectedPrinterName))
            {
                // Try auto-selecting a printer with "SATO" in the name
                SelectedPrinterName = InstalledPrinters.FirstOrDefault(p =>
                    p.IndexOf("SATO", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    p.IndexOf("CG408", StringComparison.OrdinalIgnoreCase) >= 0)
                    ?? InstalledPrinters[0];
            }
        }

        private bool CanSave()
        {
            return string.IsNullOrEmpty(IpErrorMessage) &&
                   string.IsNullOrEmpty(PortErrorMessage) &&
                   !string.IsNullOrWhiteSpace(PrinterIp) &&
                   !string.IsNullOrWhiteSpace(PrinterPort);
        }

        private void LoadSettings()
        {
            // 1. โหลดกลุ่ม AppSettings
            IsPackingEnable = ConfigHelper.GetValue<bool>("AppSettings:PackingEnable", true);
            IsShowTestSendDataButton = ConfigHelper.GetValue<bool>("AppSettings:ShowTestSendDataButton", false);
            OTPRequestEmail = ConfigHelper.GetValue<string>("AppSettings:RequestOTPEmail") ?? string.Empty;
            SelectedClient = ConfigHelper.GetValue<string>("AppSettings:SAPClient") ?? "QAS";

            // 2. โหลดกลุ่ม PrinterSettings
            SelectedConnectionType = ConfigHelper.GetValue<string>("PrinterSettings:ConnectionType", "USB");
            PrinterIp = ConfigHelper.GetValue<string>("PrinterSettings:PrinterIp", "192.168.47.7");
            PrinterPort = ConfigHelper.GetValue<int>("PrinterSettings:PrinterPort", 9100).ToString();

            RefreshInstalledPrinters();

            string savedPrinter = ConfigHelper.GetValue<string>("PrinterSettings:PrinterName", string.Empty);
            if (!string.IsNullOrEmpty(savedPrinter) && InstalledPrinters.Contains(savedPrinter))
            {
                SelectedPrinterName = savedPrinter;
            }

            // 3. เก็บค่าดั้งเดิมลงตัวแปร Ori หลังดึงข้อมูลชุดจริงเสร็จสิ้นทั้งหมดแล้ว
            OriClient = SelectedClient;
            OriIsPacking = IsPackingEnable;
        }

        private async Task SaveData()
        {
            if (!ValidatePrinterIp() || !ValidatePrinterPort()) return;

            bool confirmNeeded = OriClient != SelectedClient || OriIsPacking != IsPackingEnable;

            if (confirmNeeded)
            {
                var result = await ConfigHelper.ShowSmartDialog(
                    "ConfirmTemplate",
                    "You have changed Client or Packing setting.\nProgram needs to reset current state to Startup.\nAll current measuring data will be lost.\nDo you confirm to proceed?",
                    PackIconKind.QuestionMarkCircle,
                    Brushes.Goldenrod,
                    "CONFIRM",
                    "CANCEL"
                );

                if (!result) return;
            }

            try
            {
                string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");

                JsonNode rootNode;
                if (File.Exists(configPath))
                {
                    string jsonContent = File.ReadAllText(configPath);
                    rootNode = JsonNode.Parse(jsonContent) ?? new JsonObject();
                }
                else
                {
                    rootNode = new JsonObject();
                }

                if (rootNode["AppSettings"] == null)
                {
                    rootNode["AppSettings"] = new JsonObject();
                }
                if (rootNode["PrinterSettings"] == null)
                {
                    rootNode["PrinterSettings"] = new JsonObject();
                }

                var appSettings = rootNode["AppSettings"]!;
                appSettings["PackingEnable"] = IsPackingEnable;
                appSettings["ShowTestSendDataButton"] = IsShowTestSendDataButton;
                appSettings["RequestOTPEmail"] = OTPRequestEmail;
                appSettings["SAPClient"] = SelectedClient;

                var printerSettings = rootNode["PrinterSettings"]!;
                printerSettings["ConnectionType"] = SelectedConnectionType;
                printerSettings["PrinterIp"] = PrinterIp.Trim();
                printerSettings["PrinterPort"] = int.TryParse(PrinterPort, out int p) ? p : 9100;
                printerSettings["PrinterName"] = SelectedPrinterName.Trim();

                var options = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(configPath, rootNode.ToJsonString(options));

                if (!confirmNeeded)
                {
                    await ConfigHelper.ShowSmartDialog(
                        "InfoTemplate",
                        "Settings saved successfully.",
                        PackIconKind.SuccessCircle,
                        Brushes.ForestGreen
                    );
                }

                // ปิดหน้าต่าง GeneralSettings ปัจจุบัน
                foreach (Window window in Application.Current.Windows)
                {
                    if (window is GeneralSettings settingsWindow)
                    {
                        settingsWindow.DialogResult = true;
                        settingsWindow.Close();
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save settings: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}