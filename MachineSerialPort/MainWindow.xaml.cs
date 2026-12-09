using MachineSerialPort.Connected_Services;
using MachineSerialPort.Databases;
using MachineSerialPort.Databases.Tables;
using MachineSerialPort.Helpers;
using MailKit.Net.Smtp;
using MaterialDesignThemes.Wpf;
using Microsoft.Extensions.DependencyInjection;
using MimeKit;
using SapGtMtClAt;
using System;
using System.Collections.ObjectModel;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace MachineSerialPort
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;

        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();

            _viewModel = viewModel;
            DataContext = _viewModel;

            _viewModel.RequestFocus = () =>
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    AddMeasureDataText.Focus();
                    Keyboard.Focus(AddMeasureDataText);
                }), System.Windows.Threading.DispatcherPriority.Input);
            };

            leatherDataGrid.AutoGenerateColumns = false;
            leatherDataGrid.CanUserAddRows = false;
            leatherDataGrid.CanUserDeleteRows = false;
            leatherDataGrid.IsReadOnly = true;

            packingDataGrid.AutoGenerateColumns = false;
            packingDataGrid.CanUserAddRows = false;
            packingDataGrid.CanUserDeleteRows = false;
            packingDataGrid.IsReadOnly = true;
        }

        private void DecimalTextBox_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            if (e.DataObject.GetDataPresent(DataFormats.Text))
            {
                string text = (string)e.DataObject.GetData(DataFormats.Text);
                Regex regex = new Regex(@"^[0-9]*(\.[0-9]{0,3})?$");
                if (!regex.IsMatch(text))
                {
                    e.CancelCommand();
                }
            }
            else
            {
                e.CancelCommand();
            }
        }

        private void DecimalTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space)
            {
                e.Handled = true;
            }
        }

        private void DecimalTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (sender is not TextBox textBox) return;

            string newText = textBox.Text.Remove(textBox.SelectionStart, textBox.SelectionLength)
                                 .Insert(textBox.SelectionStart, e.Text);

            Regex regex = new Regex(@"^[0-9]*(\.[0-9]{0,3})?$");
            e.Handled = !regex.IsMatch(newText);
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private async void GeneralSettings_Click(object sender, RoutedEventArgs e)
        {
            GeneralSettings win = new GeneralSettings();
            win.Owner = this;

            // ส่งค่าปัจจุบันที่มีอยู่ใน ViewModel ไปตั้งต้น
            win.OriClient = _viewModel.CurrentClient;
            win.OriIsPacking = _viewModel.IsPacking;

            // หากผู้ใช้ทำการแก้ไขตัวเลือกแล้วกดบันทึกสำเร็จ (DialogResult == true)
            if (win.ShowDialog() == true)
            {
                ConfigHelper.Reload();

                // 1. โหลดข้อมูลสลับ Client และสลับปุ่ม
                _viewModel.CurrentClient = ConfigHelper.GetValue<string>("AppSettings:SAPClient", "QAS");
                _viewModel.IsPacking = ConfigHelper.GetValue<bool>("AppSettings:PackingEnable", true);
                _viewModel.ShowTestSendDataButton = ConfigHelper.GetValue<bool>("AppSettings:ShowTestSendDataButton", false);

                // 2. สลับ Endpoint ของกลุ่ม SAP Web Services ตาม Client ตัวใหม่ทันที
                _viewModel._dataService.SetSapEndpoint(_viewModel.CurrentClient);
                _viewModel.UpdateSapEndpoints(_viewModel.CurrentClient); // ปรับลิงก์ URL ปลายทางใน ViewModel

                // 3. ดึงรหัสผ่าน RFC ที่เกี่ยวข้อง (ใช้รหัสเดียวกันทุก Client อย่างที่คุณยืนยัน)
                var result = _viewModel._dataService.GetRfcPwd();
                if (result.GetValue().IsSuccess)
                {
                    _viewModel.sapPass = result.GetValue().Message;
                }
                else
                {
                    await ConfigHelper.ShowSmartDialog(
                        "InfoTemplate",
                        "Cannot get password for SAP user log in",
                        PackIconKind.WarningCircle,
                        Brushes.DarkOrange
                    );
                }

                // 4. หาก Client หรือสถานะการจัด Packing เปลี่ยนแปลง ให้เคลียร์ข้อมูลการวัดชั่วคราวทิ้งทันที เพื่อความถูกต้องทางบัญชีของ SAP
                if (win.OriClient != _viewModel.CurrentClient || win.OriIsPacking != _viewModel.IsPacking)
                {
                    _viewModel.ResetData();

                    await ConfigHelper.ShowSmartDialog(
                        "InfoTemplate",
                        $"System has switched to SAP [{_viewModel.CurrentClient}] Client successfully. Current session reset completed.",
                        PackIconKind.InformationOutline,
                        Brushes.DodgerBlue
                    );
                }
                else
                {
                    await ConfigHelper.ShowSmartDialog(
                        "InfoTemplate",
                        "Settings saved successfully.",
                        PackIconKind.SuccessCircle,
                        Brushes.ForestGreen
                    );
                }
            }
        }


        public string GenerateOTP()
        {
            Random res = new Random();
            return res.Next(100000, 999999).ToString();
        }

        private async void LoadSession_Click(object sender, RoutedEventArgs e)
        {
            var win = new LoadSessionWindow
            {
                Owner = this
            };

            if (win.ShowDialog() == true && win.SelectedSession != null)
            {
                _viewModel.LoadManualJob(win.SelectedSession);
                await ConfigHelper.ShowSmartDialog(
                        "InfoTemplate",
                        $"Loaded {win.SelectedSession.CustomSessionName} successfully.",
                        PackIconKind.SuccessCircle,
                        Brushes.ForestGreen
                    );
            }
        }

        private async void ManualSave_Click(object sender, RoutedEventArgs e)
        {
            string jobName = Microsoft.VisualBasic.Interaction.InputBox("Enter Job Name (e.g. Batch_001):", "Manual Save", "");

            if (!string.IsNullOrWhiteSpace(jobName))
            {
                await _viewModel.SaveManualJob(jobName);
            }
        }

        private void Reprint_Click(object sender, RoutedEventArgs e)
        {
            Reprint win = new Reprint();
            win.DataContext = this.DataContext;
            win.Owner = this;
            win.ShowDialog();
        }

        private async void Request_Click(object sender, RoutedEventArgs e)
        {
            string email = ConfigHelper.GetValue<string>("AppSettings:RequestOTPEmail");

            if (!string.IsNullOrWhiteSpace(email))
            {
                string generatedOtp = GenerateOTP();

                await Task.Run(() => SendOTPEmail(email, generatedOtp));

                OTPWindow otpPopup = new OTPWindow(generatedOtp, email);
                otpPopup.Owner = this;

                if (otpPopup.ShowDialog() == true)
                {
                    _viewModel.IsReadyToAdd = true;
                    await ConfigHelper.ShowSmartDialog(
                            "InfoTemplate",
                            "Add Measure Data Granted.",
                            PackIconKind.SuccessCircle,
                            Brushes.ForestGreen
                        );
                }
            }
            else
            {
                await ConfigHelper.ShowSmartDialog(
                            "InfoTemplate",
                            "You have not set email for received OTP",
                            PackIconKind.WarningCircle,
                            Brushes.DarkOrange
                        );
            }
        }

        public void SendOTPEmail(string userEmail, string otp)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Leather Measurement App", "notification@interhides.com"));
            message.To.Add(new MailboxAddress("Add Measure Approver", userEmail));
            message.Subject = "Your Verification Code for Approve Add Measure";

            message.Body = new TextPart("plain")
            {
                Text = $"Your OTP code is: {otp}. It will expire in 5 minutes."
            };

            using (var client = new SmtpClient())
            {
                client.Connect("smtp.office365.com", 587, MailKit.Security.SecureSocketOptions.StartTls);
                client.Authenticate("notification@interhides.com", "y&UCM4Av^jxW");
                client.Send(message);
                client.Disconnect(true);
            }
        }

        private bool _isClosingConfirmed = false;

        private async void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_isClosingConfirmed) return;

            if (_viewModel.Leather.Count > 0 && !_viewModel.IsManualSaved)
            {
                e.Cancel = true;

                var result = await ConfigHelper.ShowSmartDialog(
                        "ConfirmTemplate",
                        "You have unsaved measurements. Are you sure you want to exit?",
                        PackIconKind.AlertCircle,
                        Brushes.Goldenrod
                    );

                if (result)
                {
                    _isClosingConfirmed = true;
                    this.Close();
                }
            }
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await Task.Delay(200);
            await _viewModel.CheckForRecovery();
        }
    }
}