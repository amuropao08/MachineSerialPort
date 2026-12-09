using QRCoder;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Drawing.Text;
using static MachineSerialPort.Services.SatoPrinterService;

namespace MachineSerialPort.Services
{
    public static class StickerGDIService
    {
        // พิกัดในฟอร์มวัดจากมุมซ้ายบนของ Label ส่วนกระดาษรองมี Gap 1 mm รอบด้าน
        const float OffX = 1f;
        const float OffY = 1f;
        // ปรับละเอียดหลังพิมพ์จริง (mm) บวก = ขวา/ลง
        const float ShiftX = 3f;
        const float ShiftY = 0f;
        // 0 = ไม่หนาเพิ่ม, 1 = หนาเพิ่ม 1 dot (ครึ่ง dot ทำไม่ได้)
        const int ThickenDots = 1;

        static float Snap(float mm, float dotMm) => (float)Math.Round(mm / dotMm) * dotMm;

        public static void Print(string sbpDriverPrinterName, StickerData d)
        {
            var pd = new PrintDocument();
            pd.PrinterSettings.PrinterName = sbpDriverPrinterName;   // คิวไดรเวอร์ SATO ปกติ
            pd.OriginAtMargins = false;
            pd.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
            pd.DefaultPageSettings.Landscape = true;

            // เลือกขนาดกระดาษ 101 x 152 mm (398 x 598 หน่วย 1/100 นิ้ว) จากที่ไดรเวอร์มี
            bool found = false;
            foreach (PaperSize ps in pd.PrinterSettings.PaperSizes)
            {
                bool match = (Math.Abs(ps.Width - 398) <= 4 && Math.Abs(ps.Height - 598) <= 4)
                          || (Math.Abs(ps.Width - 598) <= 4 && Math.Abs(ps.Height - 398) <= 4);
                if (match) { pd.DefaultPageSettings.PaperSize = ps; found = true; break; }
            }
            if (!found)
                throw new Exception("ไม่พบกระดาษ 101 x 152 mm ในไดรเวอร์ ให้สร้าง Custom Paper Size ก่อน");

            pd.PrintPage += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.PageUnit = GraphicsUnit.Millimeter;
                g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;

                float dotMm = 25.4f / g.DpiX;
                g.TranslateTransform(-Snap(e.PageSettings.HardMarginX / 100f * 25.4f, dotMm),
                                     -Snap(e.PageSettings.HardMarginY / 100f * 25.4f, dotMm));


                using (var font = new Font("Calibri", 9f, FontStyle.Bold, GraphicsUnit.Point))
                {
                    float[] rowY = { 3, 14, 25, 36, 47, 58, 69 };
                    string[] LL = { "Supplier", "Tannery", "Brand", "Shoe Factory", "SO No", "Customer Order No", "Article" };
                    string[] LV = { d.Supplier, d.Tannery, d.Brand, d.ShoeFactory, d.SoNo, d.CustomerOrderNo, d.Article };
                    string[] RL = { "Color", "Thickness (mm)", "Quantity (Pcs)", "Area (Sf)", "Net Weight (Kg)", "Gross Weight (Kg)", "Carton No" };
                    string[] RV = { d.Color, d.Thickness, d.Quantity, d.Area, d.NetWeight, d.GrossWeight, d.CartonNo };

                    for (int i = 0; i < rowY.Length; i++)
                    {
                        float y = rowY[i];
                        Cell(g, font, LL[i], 1f, y, 27f, 10f);
                        Cell(g, font, ":", 28f, y, 3f, 10f);
                        Cell(g, font, LV[i], 31f, y, 49f, 10f);
                        Cell(g, font, RL[i], 86f, y, 25.5f, 10f);
                        Cell(g, font, ":", 111.5f, y, 3f, 10f);
                        Cell(g, font, RV[i], 114.5f, y, 31.5f, 10f);
                    }
                }

                DrawQr(g, d.QrData, 131f, 81f, 14.817f);
                e.HasMorePages = false;
            };

            pd.Print();
        }

        static void Cell(Graphics g, Font f, string text, float x, float y, float w, float h)
        {
            float dot = 25.4f / g.DpiX;   // ขนาด 1 dot เป็น mm (อิงความละเอียดจริงของไดรเวอร์)
            var rect = new RectangleF(Snap(x + OffX + ShiftX, dot), Snap(y + OffY + ShiftY, dot), w, h);
            using (var fmt = new StringFormat(StringFormat.GenericTypographic))
            {
                fmt.Alignment = StringAlignment.Near;
                fmt.LineAlignment = StringAlignment.Near;
                g.DrawString(text ?? "", f, Brushes.Black, rect, fmt);

                if (ThickenDots > 0)
                {
                    var r2 = rect;
                    r2.X += ThickenDots * dot;
                    g.DrawString(text ?? "", f, Brushes.Black, r2, fmt);
                }
            }
        }

        static void DrawQr(Graphics g, string data, float x, float y, float size)
        {
            using (var gen = new QRCodeGenerator())
            using (var qrData = gen.CreateQrCode(data, QRCodeGenerator.ECCLevel.M))
            using (var qr = new QRCode(qrData))
            using (Bitmap bmp = qr.GetGraphic(10, Color.Black, Color.White, false))
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(bmp, x + OffX + ShiftX, y + OffY + ShiftY, size, size);
            }
        }
    }
}
