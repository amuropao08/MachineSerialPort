using System;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using MachineSerialPort.Helpers;

namespace MachineSerialPort.Services
{
    public class SatoPrinterService
    {
        private readonly string _connectionType;
        private readonly string _printerIp;
        private readonly int _port;
        private readonly string _selectedPrinterName;

        public SatoPrinterService(string connectionType, string printerIp, int port, string selectedPrinterName)
        {
            _connectionType = connectionType;
            _printerIp = printerIp;
            _port = port;
            _selectedPrinterName = selectedPrinterName;
        }

        public async Task PrintSampleQrAsync(string qrData, string labelHeader = "SAMPLE QR CODE")
        {
            char STX = (char)0x02;
            char ETX = (char)0x03;
            char ESC = (char)0x1B;

            StringBuilder sb = new StringBuilder();
            sb.Append(STX);
            sb.Append(ESC + "A");
            sb.Append(ESC + "V050" + ESC + "H100" + ESC + "L0202" + ESC + "P02" + labelHeader);

            string qrPayload = ESC + "2D30,H,05,0,0" + ESC + $"DN{qrData.Length:D4}{qrData}";
            sb.Append(ESC + "V100" + ESC + "H120" + qrPayload);
            sb.Append(ESC + "V250" + ESC + "H100" + ESC + "L0101" + ESC + "P02" + qrData);

            sb.Append(ESC + "Q1");
            sb.Append(ESC + "Z");
            sb.Append(ETX);

            byte[] sendBuffer = Encoding.ASCII.GetBytes(sb.ToString());

            if (_connectionType.Equals("USB", StringComparison.OrdinalIgnoreCase))
            {
                await Task.Run(() =>
                {
                    bool success = PrinterHelper.SendBytesToPrinter(_selectedPrinterName, sendBuffer);
                    if (!success)
                    {
                        throw new Exception($"Failed to print to '{_selectedPrinterName}' via USB. Please check printer connection.");
                    }
                });
            }
            else
            {
                using (var client = new TcpClient())
                {
                    await client.ConnectAsync(_printerIp, _port);
                    using (var stream = client.GetStream())
                    {
                        await stream.WriteAsync(sendBuffer, 0, sendBuffer.Length);
                        await stream.FlushAsync();
                    }
                }
            }
        }

        public class StickerData
        {
            public string Supplier { get; set; } = string.Empty;
            public string Tannery { get; set; } = string.Empty;
            public string Brand { get; set; } = string.Empty;
            public string ShoeFactory { get; set; } = string.Empty;
            public string SoNo { get; set; } = string.Empty;
            public string CustomerOrderNo { get; set; } = string.Empty;
            public string Article { get; set; } = string.Empty;

            public string Color { get; set; } = string.Empty;
            public string Thickness { get; set; } = string.Empty;
            public string Quantity { get; set; } = string.Empty;
            public string Area { get; set; } = string.Empty;
            public string NetWeight { get; set; } = string.Empty;
            public string GrossWeight { get; set; } = string.Empty;
            public string CartonNo { get; set; } = string.Empty;
            public string QrData { get; set; } = string.Empty;
            public string Plant { get; set; } = string.Empty;
        }

        public static class StickerLabel
        {
            const char ESC = '\u001b';

            // ค่าจากผลทดสอบ (วัดจากขอบ Label 149 x 99 mm)
            const int OriginV = 1188;      // ค่า V ที่ขอบซ้ายของ Label (149 mm x 8)
            const int OriginH = 8;         // ค่า H ที่ขอบบนของ Label (Gap 1 mm x 8)

            const string TextScale = "0202";   // ขยายกว้าง x2 สูง x2
            const int TextCenterDots = 31;     // จัดข้อความ ~18 dots ให้อยู่กลางแถวสูง 80 dots (10 mm)

            static int D(double mm) => (int)Math.Round(mm * 8);

            static string Clean(string s) => (s ?? "").Replace("\u001b", "");

            // วางจุดอ้างอิงที่ (x, y) mm จากมุมซ้ายบนของ Label
            static void At(StringBuilder sb, double xMm, double yMm, int extraH = 0)
            {
                int v = Math.Max(0, OriginV - D(xMm));
                int h = Math.Max(0, OriginH + D(yMm) + extraH);
                sb.Append(ESC).Append("V").Append(v.ToString("0000"));
                sb.Append(ESC).Append("H").Append(h.ToString("0000"));
            }

            static void Text(StringBuilder sb, double xMm, double yMm, string text)
            {
                At(sb, xMm, yMm, TextCenterDots);
                sb.Append(ESC).Append("L").Append(TextScale);
                sb.Append(ESC).Append("XU").Append(Clean(text));
            }

            static void QrCode(StringBuilder sb, double xMm, double yMm, string data, int cell = 5)
            {
                string q = Clean(data);
                At(sb, xMm, yMm);
                sb.Append(ESC).Append("2D30,M,").Append(cell.ToString("00")).Append(",0,0");
                sb.Append(ESC).Append("DN").Append(q.Length.ToString("0000")).Append(",").Append(q);
            }

            public static byte[] Build(StickerData d, int copies = 1, bool includeQr = true)
            {
                var sb = new StringBuilder();
                sb.Append(ESC).Append("A");
                sb.Append(ESC).Append("%1");

                double[] rowY = { 3, 14, 25, 36, 47, 58, 69 };

                string[] leftLabels = { "Supplier", "Tannery", "Brand", "Shoe Factory", "SO No", "Customer Order No", "Article" };
                string[] leftValues = { d.Supplier, d.Tannery, d.Brand, d.ShoeFactory, d.SoNo, d.CustomerOrderNo, d.Article };
                string[] rightLabels = { "Color", "Thickness (mm)", "Quantity (Pcs)", "Area (Sf)", "Net Weight (Kg)", "Gross Weight (Kg)", "Carton No" };
                string[] rightValues = { d.Color, d.Thickness, d.Quantity, d.Area, d.NetWeight, d.GrossWeight, d.CartonNo };

                for (int i = 0; i < rowY.Length; i++)
                {
                    double y = rowY[i];
                    Text(sb, 1, y, leftLabels[i]);
                    Text(sb, 28, y, ":");
                    Text(sb, 31, y, leftValues[i]);

                    Text(sb, 86, y, rightLabels[i]);
                    Text(sb, 111.5, y, ":");
                    Text(sb, 114.5, y, rightValues[i]);
                }

                if (includeQr)
                    QrCode(sb, 131, 81, d.QrData);

                sb.Append(ESC).Append("Q").Append(copies.ToString());
                sb.Append(ESC).Append("Z");

                return Encoding.ASCII.GetBytes(sb.ToString());
            }
        }
    }
}