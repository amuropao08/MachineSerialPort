using System;
using System.ComponentModel;
using System.IO;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using static MachineSerialPort.Services.SatoPrinterService;

namespace MachineSerialPort.Services
{
    public static class StickerSBPLService
    {
        const char ESC = '\u001B';
        const double DotsPerMm = 8.0; // 8 dots/mm (203 DPI)

        static int Mm(double mm) => (int)Math.Round(mm * DotsPerMm);

        // ==========================================
        // 1. เลย์เอาต์สำหรับใช้งานจริง: ขนาด 100 x 100 มม.
        // ==========================================
        public static byte[] BuildLabelPack_100x100(StickerData d, bool includeQr = true)
        {
            string dateTime = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
            var sb = new StringBuilder();

            d.QrData = !string.IsNullOrEmpty(d.QrData) ? d.QrData : "2611059999";
            d.Quantity = !string.IsNullOrEmpty(d.Quantity) ? d.Quantity : "123";
            d.Area = !string.IsNullOrEmpty(d.Area) ? d.Area : "1,234.567";

            sb.Append(ESC).Append('A');
            sb.Append(ESC).Append("CS2");
            sb.Append(ESC).Append("#E4");

            // พิกัดเดิม 100x100
            Text(sb, 6, 2, 3, 3, "XM", 3, "INTERHIDES");
            Text(sb, 6, 17, 2, 2, "XM", 3, "Packing Label");
            Text(sb, 65, 17, 1, 1, "XM", 3, dateTime);
            Text(sb, 6, 27, 6, 6, "XU", 3, d.QrData);
            Text(sb, 90, 27, 1, 1, "XM", 3, d.Plant);

            Qr(sb, 5, 42, 7, 3, $"PKN00|{d.QrData}");

            TextRight(sb, 48, 53, 1, 1, 25, "XM", 3, "1");
            Text(sb, 80, 54, 1, 1, "XM", 3, "Item");

            TextRight(sb, 48, 63, 1, 1, 25, "XM", 3, d.Quantity);
            Text(sb, 80, 64, 1, 1, "XM", 3, "Pcs.");

            TextRight(sb, 48, 73, 1, 1, 25, "XM", 3, d.Area);
            Text(sb, 80, 74, 1, 1, "XM", 3, "Sq.Ft.");

            sb.Append($"{ESC}Q1");
            sb.Append(ESC).Append('Z');

            return Encoding.ASCII.GetBytes(sb.ToString());
        }


        // ==========================================
        // 2. เลย์เอาต์สำหรับทดสอบ: ขนาด 101 x 152 มม. (พลิกกลับหัว + จัดวางกระจายเต็มแผ่น)
        // ==========================================
        public static byte[] BuildLabelPack_101x152(StickerData d, bool includeQr = true)
        {
            string dateTime = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
            var sb = new StringBuilder();

            d.QrData = !string.IsNullOrEmpty(d.QrData) ? d.QrData : "2611059999";
            d.Quantity = !string.IsNullOrEmpty(d.Quantity) ? d.Quantity : "123";
            d.Area = !string.IsNullOrEmpty(d.Area) ? d.Area : "1,234.567";

            sb.Append(ESC).Append('A');
            sb.Append(ESC).Append("CS2");
            sb.Append(ESC).Append("#E5");

            Text(sb, 97, 5, 5, 5, "XS", 3, "INTERHIDES");

            Text(sb, 83, 5, 3, 3, "XS", 3, "Packing Label");
            Text(sb, 82, 59, 2, 2, "XS", 3, dateTime);

            Text(sb, 72, 5, 4, 4, "XS", 3, d.QrData);
            Text(sb, 69, 85, 2, 2, "XS", 3, d.Plant);

            Qr(sb, 58, 5, 19, 3, $"PKN00|{d.QrData}");

            Text(sb, 45, 60, 2, 2, "XS", 3, "1");
            Text(sb, 45, 84, 2, 2, "XS", 3, "Item");

            Text(sb, 35, 60, 2, 2, "XS", 3, d.Quantity);
            Text(sb, 35, 84, 2, 2, "XS", 3, "Pcs.");

            Text(sb, 25, 60, 2, 2, "XS", 3, d.Area);
            Text(sb, 25, 84, 2, 2, "XS", 3, "Sq.Ft.");

            sb.Append($"{ESC}Q1");
            sb.Append(ESC).Append('Z');

            return Encoding.ASCII.GetBytes(sb.ToString());
        }


        // ==========================================
        // 3. ฟังก์ชันช่วยวาด (Shared Methods)
        // ==========================================
        static void Text(StringBuilder sb, double xMm, double yMm, int wMult, int hMult, string fontCode, int rotation, string text)
        {
            // 1. ส่งคำสั่งหมุนก่อน (ESC + % + ค่า rotation เช่น 0, 1, 2, 3)
            sb.Append(ESC).Append('%').Append(rotation);

            // 2. กำหนดพิกัดแนวตั้งและแนวนอน
            sb.Append($"{ESC}V").Append(Mm(yMm).ToString("D4"));
            sb.Append($"{ESC}H").Append(Mm(xMm).ToString("D4"));

            // 3. กำหนดขนาดและฟอนต์
            sb.Append($"{ESC}L").Append(wMult.ToString("D2")).Append(hMult.ToString("D2"));
            sb.Append(ESC).Append(fontCode);

            // 4. ตามด้วยข้อความ
            sb.Append(ToAscii(text));
        }

        static void Qr(StringBuilder sb, double xMm, double yMm, int cellSize, int rotation, string data)
        {
            data = ToAscii(data);
            sb.Append(ESC).Append('%').Append(rotation);
            sb.Append($"{ESC}V").Append(Mm(yMm).ToString("D4"));
            sb.Append($"{ESC}H").Append(Mm(xMm).ToString("D4"));
            sb.Append($"{ESC}2D30,M,").Append(cellSize.ToString("D2")).Append(",1,0");
            sb.Append($"{ESC}DN").Append(data.Length.ToString("D4")).Append(",");
            sb.Append(data);
        }

        static void TextRight(StringBuilder sb, double xMm, double yMm, int wMult, int hMult, double fieldWidthMm, string fontCode, int rotation, string text)
        {
            text = ToAscii(text);
            double charWidthMm = 2.6;
            double textWidthMm = text.Length * charWidthMm;
            double adjustedX = 0.0;
            double adjustedY = 0.0;

            if (rotation == 0)
                adjustedX = xMm + (fieldWidthMm - textWidthMm);
            else if (rotation == 1)
                adjustedY = xMm - (fieldWidthMm - textWidthMm);
            else if (rotation == 2)
                adjustedY = xMm - (fieldWidthMm - textWidthMm);
            else if(rotation == 3)
                adjustedY = xMm + (fieldWidthMm - textWidthMm);

            if (adjustedX < xMm) adjustedX = xMm;
            if (adjustedY < yMm) adjustedY = yMm;

            sb.Append(ESC).Append('%').Append(rotation);
            sb.Append($"{ESC}V").Append(Mm(adjustedY).ToString("D4"));
            sb.Append($"{ESC}H").Append(Mm(adjustedX).ToString("D4"));
            sb.Append($"{ESC}L").Append(wMult.ToString("D2")).Append(hMult.ToString("D2"));
            sb.Append(ESC).Append(fontCode);
            sb.Append(text);
        }

        static void TextRotated(StringBuilder sb, double xMm, double yMm, int wMult, int hMult, string fontCode, string text, double labelWidthMm, double labelHeightMm)
        {
            text = ToAscii(text);
            double approxWidthMm = text.Length * (2.5 * wMult);
            double approxHeightMm = 4.0 * hMult;

            double newX = labelWidthMm - (xMm + approxWidthMm);
            double newY = labelHeightMm - (yMm + approxHeightMm);
            if (newX < 0) newX = 0;
            if (newY < 0) newY = 0;

            sb.Append($"{ESC}V").Append(Mm(newY).ToString("D4"));
            sb.Append($"{ESC}H").Append(Mm(newX).ToString("D4"));
            sb.Append($"{ESC}S2"); // หมุนหัว 180 องศาให้อ่านปกติ
            sb.Append($"{ESC}L").Append(wMult.ToString("D2")).Append(hMult.ToString("D2"));
            sb.Append(ESC).Append(fontCode);
            sb.Append(text);
        }

        static void TextRotatedRight(StringBuilder sb, double xMm, double yMm, double fieldWidthMm, string fontCode, string text, double labelWidthMm, double labelHeightMm)
        {
            text = ToAscii(text);
            double charWidthMm = 2.6;
            double textWidthMm = text.Length * charWidthMm;
            double adjustedX = xMm + (fieldWidthMm - textWidthMm);
            if (adjustedX < xMm) adjustedX = xMm;

            double approxHeightMm = 4.0;
            double newX = labelWidthMm - (adjustedX + textWidthMm);
            double newY = labelHeightMm - (yMm + approxHeightMm);
            if (newX < 0) newX = 0;
            if (newY < 0) newY = 0;

            sb.Append($"{ESC}V").Append(Mm(newY).ToString("D4"));
            sb.Append($"{ESC}H").Append(Mm(newX).ToString("D4"));
            sb.Append($"{ESC}S2");
            sb.Append($"{ESC}L0101");
            sb.Append(ESC).Append(fontCode);
            sb.Append(text);
        }

        static void QrRotated(StringBuilder sb, double xMm, double yMm, double sizeMm, int cellSize, string data, double labelWidthMm, double labelHeightMm)
        {
            data = ToAscii(data);
            double newX = labelWidthMm - (xMm + sizeMm);
            double newY = labelHeightMm - (yMm + sizeMm);
            if (newX < 0) newX = 0;
            if (newY < 0) newY = 0;

            sb.Append($"{ESC}V").Append(Mm(newY).ToString("D4"));
            sb.Append($"{ESC}H").Append(Mm(newX).ToString("D4"));
            sb.Append($"{ESC}S2");
            sb.Append($"{ESC}2D30,M,").Append(cellSize.ToString("D2")).Append(",1,0");
            sb.Append($"{ESC}DN").Append(data.Length.ToString("D4")).Append(",");
            sb.Append(data);
        }

        static string ToAscii(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s) sb.Append(c >= 32 && c < 127 ? c : '?');
            return sb.ToString();
        }


        // ==========================================
        // 4. ฟังก์ชันส่งพิมพ์ (ใช้ชุดเดิมที่เสถียร 100%)
        // ==========================================
        public static void SendViaSpooler(string printerName, byte[] data)
        {
            if (!OpenPrinter(printerName, out IntPtr h, IntPtr.Zero))
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"OpenPrinter failed: {printerName}");

            try
            {
                var di = new DOCINFO { pDocName = "SBPL Test", pDataType = "RAW" };

                if (!StartDocPrinter(h, 1, di))
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "StartDocPrinter failed");
                try
                {
                    if (!StartPagePrinter(h))
                        throw new Win32Exception(Marshal.GetLastWin32Error(), "StartPagePrinter failed");

                    IntPtr p = Marshal.AllocCoTaskMem(data.Length);
                    try
                    {
                        Marshal.Copy(data, 0, p, data.Length);
                        if (!WritePrinter(h, p, data.Length, out int written) || written != data.Length)
                            throw new Win32Exception(Marshal.GetLastWin32Error(), "WritePrinter failed");
                    }
                    finally { Marshal.FreeCoTaskMem(p); }

                    EndPagePrinter(h);
                }
                finally { EndDocPrinter(h); }
            }
            finally { ClosePrinter(h); }
        }

        public static void SendViaTcp(string ip, int port, byte[] data)
        {
            using (var client = new TcpClient())
            {
                client.SendTimeout = 5000;
                client.Connect(ip, port);
                using (var ns = client.GetStream())
                {
                    ns.Write(data, 0, data.Length);
                    ns.Flush();
                }
            }
        }

        public static void SaveDump(string path, byte[] data)
        {
            File.WriteAllBytes(path, data);
            File.WriteAllText(path + ".hex.txt", BitConverter.ToString(data).Replace("-", " "));
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        class DOCINFO
        {
            [MarshalAs(UnmanagedType.LPWStr)] public string pDocName = "";
            [MarshalAs(UnmanagedType.LPWStr)] public string? pOutputFile;
            [MarshalAs(UnmanagedType.LPWStr)] public string pDataType = "RAW";
        }

        [DllImport("winspool.drv", EntryPoint = "OpenPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool OpenPrinter(string name, out IntPtr hPrinter, IntPtr pDefault);

        [DllImport("winspool.drv", SetLastError = true)]
        static extern bool ClosePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", EntryPoint = "StartDocPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool StartDocPrinter(IntPtr hPrinter, int level, [In, MarshalAs(UnmanagedType.LPStruct)] DOCINFO di);

        [DllImport("winspool.drv", SetLastError = true)]
        static extern bool EndDocPrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", SetLastError = true)]
        static extern bool StartPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", SetLastError = true)]
        static extern bool EndPagePrinter(IntPtr hPrinter);

        [DllImport("winspool.drv", SetLastError = true)]
        static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, int count, out int written);
    }
}