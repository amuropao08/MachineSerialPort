using System.Windows;
using MachineSerialPort.ViewModels;

namespace MachineSerialPort
{
    public partial class GeneralSettings : Window
    {
        public GeneralSettingsViewModel ViewModel { get; }

        public GeneralSettings()
        {
            InitializeComponent();
            ViewModel = new GeneralSettingsViewModel();
            DataContext = ViewModel;
        }

        // Wrapper Properties เพื่อให้ MainWindow เข้าถึง OriClient และ OriIsPacking ได้สะดวก
        public string OriClient
        {
            get => ViewModel.OriClient;
            set => ViewModel.OriClient = value;
        }

        public bool OriIsPacking
        {
            get => ViewModel.OriIsPacking;
            set => ViewModel.OriIsPacking = value;
        }
    }
}