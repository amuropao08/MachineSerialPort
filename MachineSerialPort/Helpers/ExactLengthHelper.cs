using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace MachineSerialPort.Helpers
{
    public static class ExactLengthHelper
    {
        // ---------- ExactLength: ความยาวที่ต้องการ (0 = ปิด) ----------
        public static readonly DependencyProperty ExactLengthProperty =
            DependencyProperty.RegisterAttached(
                "ExactLength", typeof(int), typeof(ExactLengthHelper),
                new PropertyMetadata(0, OnExactLengthChanged));

        public static int GetExactLength(DependencyObject obj) => (int)obj.GetValue(ExactLengthProperty);
        public static void SetExactLength(DependencyObject obj, int value) => obj.SetValue(ExactLengthProperty, value);

        // ---------- LengthMessage: ข้อความ error ({0} = ความยาวที่ต้องการ) ----------
        public static readonly DependencyProperty LengthMessageProperty =
            DependencyProperty.RegisterAttached(
                "LengthMessage", typeof(string), typeof(ExactLengthHelper),
                new PropertyMetadata("Must be exactly {0} characters"));

        public static string GetLengthMessage(DependencyObject obj) => (string)obj.GetValue(LengthMessageProperty);
        public static void SetLengthMessage(DependencyObject obj, string value) => obj.SetValue(LengthMessageProperty, value);

        // ---------- IsIncomplete: อ่านอย่างเดียว ไว้ใช้กับ Style/Trigger ----------
        private static readonly DependencyPropertyKey IsIncompletePropertyKey =
            DependencyProperty.RegisterAttachedReadOnly(
                "IsIncomplete", typeof(bool), typeof(ExactLengthHelper),
                new PropertyMetadata(false));

        public static readonly DependencyProperty IsIncompleteProperty = IsIncompletePropertyKey.DependencyProperty;
        public static bool GetIsIncomplete(DependencyObject obj) => (bool)obj.GetValue(IsIncompleteProperty);

        // ---------- Logic ----------
        private static void OnExactLengthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not TextBox tb) return;

            tb.TextChanged -= OnTextChanged;
            tb.LostFocus -= OnLostFocus;

            int length = (int)e.NewValue;
            if (length > 0)
            {
                tb.MaxLength = length;          // กันไม่ให้เกินตั้งแต่ตอนพิมพ์
                tb.TextChanged += OnTextChanged;
                tb.LostFocus += OnLostFocus;
            }

            Validate(tb);
        }

        private static void OnTextChanged(object sender, TextChangedEventArgs e)
        {
            var tb = (TextBox)sender;

            // รอให้ Binding อัปเดตค่าเข้า ViewModel เสร็จก่อน ไม่งั้น error อาจถูกล้างทับ
            tb.Dispatcher.BeginInvoke(DispatcherPriority.Background, new System.Action(() => Validate(tb)));
        }

        private static void OnLostFocus(object sender, RoutedEventArgs e) => Validate((TextBox)sender);

        private static void Validate(TextBox tb)
        {
            int length = GetExactLength(tb);

            // ว่างเปล่าไม่ถือว่า error (ให้ ViewModel เช็กตอนกดค้นหา/พิมพ์)
            bool incomplete = length > 0 && tb.Text.Length > 0 && tb.Text.Length != length;

            tb.SetValue(IsIncompletePropertyKey, incomplete);

            var be = tb.GetBindingExpression(TextBox.TextProperty);
            if (be == null) return;

            if (incomplete)
            {
                string msg = string.Format(GetLengthMessage(tb), length);
                Validation.MarkInvalid(be, new ValidationError(new ExceptionValidationRule(), be, msg, null));
            }
            else
            {
                Validation.ClearInvalid(be);
            }
        }
    }
}