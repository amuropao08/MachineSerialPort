using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MachineSerialPort.Helpers
{
    public static class DigitsOnlyHelper
    {
        public static readonly DependencyProperty DigitsOnlyProperty =
            DependencyProperty.RegisterAttached(
                "DigitsOnly",
                typeof(bool),
                typeof(DigitsOnlyHelper),
                new PropertyMetadata(false, OnDigitsOnlyChanged));

        public static bool GetDigitsOnly(DependencyObject obj) => (bool)obj.GetValue(DigitsOnlyProperty);
        public static void SetDigitsOnly(DependencyObject obj, bool value) => obj.SetValue(DigitsOnlyProperty, value);

        private static void OnDigitsOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not TextBox tb) return;

            // ถอด handler เดิมก่อนเสมอ กันผูกซ้ำ
            tb.PreviewTextInput -= OnPreviewTextInput;
            tb.PreviewKeyDown -= OnPreviewKeyDown;
            DataObject.RemovePastingHandler(tb, OnPasting);

            bool enabled = (bool)e.NewValue;

            // ปิด IME (ภาษาไทย) เมื่อเปิดใช้ และคืนค่าเดิมเมื่อปิด
            InputMethod.SetIsInputMethodEnabled(tb, !enabled);

            if (enabled)
            {
                tb.PreviewTextInput += OnPreviewTextInput;
                tb.PreviewKeyDown += OnPreviewKeyDown;
                DataObject.AddPastingHandler(tb, OnPasting);
            }
        }

        // เฉพาะ 0-9 แบบ ASCII (char.IsDigit จะยอมรับเลขไทยด้วย จึงไม่ใช้)
        private static bool IsAsciiDigits(string? text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (char c in text)
            {
                if (c < '0' || c > '9') return false;
            }
            return true;
        }

        // พิมพ์ทีละตัว
        private static void OnPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !IsAsciiDigits(e.Text);
        }

        // Space ไม่ผ่าน PreviewTextInput ต้องกันที่ KeyDown
        private static void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space) e.Handled = true;
        }

        // Paste และลากข้อความมาวาง
        private static void OnPasting(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(typeof(string)))
            {
                e.CancelCommand();
                return;
            }

            var tb = (TextBox)sender;
            string text = ((string)e.DataObject.GetData(typeof(string)) ?? string.Empty).Trim();

            // MaxLength = 0 หมายถึงไม่จำกัด
            bool tooLong = tb.MaxLength > 0 &&
                           text.Length > tb.MaxLength - (tb.Text.Length - tb.SelectionLength);

            if (!IsAsciiDigits(text) || tooLong)
            {
                e.CancelCommand();
                return;
            }

            e.DataObject = new DataObject(DataFormats.Text, text);
        }
    }
}