using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace DisplayTesterSuite;

internal static class PatternRenderer
{
    public static void Render(Graphics g, Rectangle bounds, TestPatternDefinition pattern, double animationPhase)
    {
        g.ResetTransform();
        g.PageUnit = GraphicsUnit.Pixel;
        // SourceOver is required by GDI+ ClearType text rendering. Solid fills and
        // the 1-pixel patterns remain exact because every source pixel is opaque.
        g.CompositingMode = CompositingMode.SourceOver;
        g.CompositingQuality = CompositingQuality.HighSpeed;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.SmoothingMode = SmoothingMode.None;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        switch (pattern.Kind)
        {
            case PatternKind.Geometry: DrawGeometry(g, bounds); break;
            case PatternKind.SolidBlack: g.Clear(Color.Black); break;
            case PatternKind.SolidWhite: g.Clear(Color.White); break;
            case PatternKind.SolidRed: g.Clear(Color.FromArgb(255, 0, 0)); break;
            case PatternKind.SolidGreen: g.Clear(Color.FromArgb(0, 255, 0)); break;
            case PatternKind.SolidBlue: g.Clear(Color.FromArgb(0, 0, 255)); break;
            case PatternKind.Gray25: g.Clear(Color.FromArgb(64, 64, 64)); break;
            case PatternKind.Gray50: g.Clear(Color.FromArgb(128, 128, 128)); break;
            case PatternKind.Gray75: g.Clear(Color.FromArgb(192, 192, 192)); break;
            case PatternKind.GrayGradient: DrawGrayGradient(g, bounds); break;
            case PatternKind.ColorGradient: DrawColorGradient(g, bounds); break;
            case PatternKind.ColorBars: DrawColorBars(g, bounds); break;
            case PatternKind.Checkerboard: DrawCheckerboard(g, bounds); break;
            case PatternKind.FineLines: DrawFineLines(g, bounds); break;
            case PatternKind.TextSharpness: DrawTextSharpness(g, bounds); break;
            case PatternKind.Gamma: DrawGamma(g, bounds); break;
            case PatternKind.Motion: DrawMotion(g, bounds, animationPhase); break;
            default: g.Clear(Color.Black); break;
        }
    }

    private static void DrawGeometry(Graphics g, Rectangle r)
    {
        g.Clear(Color.Black);
        var resolution = ResolutionCatalog.Detect(r.Width, r.Height);
        var gridColumns = r.Width >= r.Height ? resolution.GridColumns : resolution.GridRows;
        var gridRows = r.Width >= r.Height ? resolution.GridRows : resolution.GridColumns;
        using var gridPen = new Pen(Color.FromArgb(90, 90, 90), 1);
        using var majorPen = new Pen(Color.FromArgb(180, 180, 180), 2);
        using var borderPen = new Pen(Color.White, 4);
        using var crossPen = new Pen(Color.Cyan, 2);

        var verticalMajorInterval = Math.Max(1, gridColumns / 4);
        var horizontalMajorInterval = Math.Max(1, gridRows / 3);
        for (var i = 1; i < gridColumns; i++)
        {
            var x = r.Left + i * r.Width / gridColumns;
            g.DrawLine(i % verticalMajorInterval == 0 ? majorPen : gridPen, x, r.Top, x, r.Bottom - 1);
        }
        for (var i = 1; i < gridRows; i++)
        {
            var y = r.Top + i * r.Height / gridRows;
            g.DrawLine(i % horizontalMajorInterval == 0 ? majorPen : gridPen, r.Left, y, r.Right - 1, y);
        }

        g.DrawRectangle(borderPen, r.Left + 3, r.Top + 3, r.Width - 7, r.Height - 7);
        g.DrawLine(crossPen, r.Left + r.Width / 2 - 70, r.Top + r.Height / 2, r.Left + r.Width / 2 + 70, r.Top + r.Height / 2);
        g.DrawLine(crossPen, r.Left + r.Width / 2, r.Top + r.Height / 2 - 70, r.Left + r.Width / 2, r.Top + r.Height / 2 + 70);

        var circleSize = Math.Min(r.Width / 4, r.Height * 4 / 9);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.DrawEllipse(majorPen, r.Left + (r.Width - circleSize) / 2, r.Top + (r.Height - circleSize) / 2, circleSize, circleSize);
        g.SmoothingMode = SmoothingMode.None;

        using var font = new Font("Segoe UI", Math.Clamp(r.Height / 60f, 14f, 64f), FontStyle.Bold, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(Color.White);
        var orientation = r.Width >= r.Height ? "横向" : "纵向";
        DrawCentered(g, $"{r.Width} × {r.Height}  |  {resolution.Name}  |  {resolution.AspectLabel}  |  {orientation}点对点网格", font, brush,
            new RectangleF(r.Left, r.Top + r.Height * 0.055f, r.Width, font.Height * 1.5f));

        DrawCornerMark(g, r.Left + 20, r.Top + 20, true, true);
        DrawCornerMark(g, r.Right - 21, r.Top + 20, false, true);
        DrawCornerMark(g, r.Left + 20, r.Bottom - 21, true, false);
        DrawCornerMark(g, r.Right - 21, r.Bottom - 21, false, false);
    }

    private static void DrawCornerMark(Graphics g, int x, int y, bool right, bool down)
    {
        using var pen = new Pen(Color.Yellow, 3);
        g.DrawLine(pen, x, y, x + (right ? 55 : -55), y);
        g.DrawLine(pen, x, y, x, y + (down ? 55 : -55));
    }

    private static void DrawGrayGradient(Graphics g, Rectangle r)
    {
        g.Clear(Color.FromArgb(24, 24, 24));
        var margin = r.Width / 20;
        var bar = new Rectangle(margin, r.Height / 5, r.Width - margin * 2, r.Height / 4);
        using (var gradient = new LinearGradientBrush(bar, Color.Black, Color.White, 0f))
            g.FillRectangle(gradient, bar);

        var stepY = r.Height * 3 / 5;
        var stepH = r.Height / 5;
        for (var i = 0; i < 32; i++)
        {
            var value = (int)Math.Round(i * 255d / 31);
            using var brush = new SolidBrush(Color.FromArgb(value, value, value));
            var x1 = margin + i * (r.Width - margin * 2) / 32;
            var x2 = margin + (i + 1) * (r.Width - margin * 2) / 32;
            g.FillRectangle(brush, x1, stepY, x2 - x1 + 1, stepH);
        }

        using var font = new Font("Segoe UI", Math.Max(16, r.Height / 54f), FontStyle.Regular, GraphicsUnit.Pixel);
        using var textBrush = new SolidBrush(Color.White);
        g.DrawString("连续 0 → 255", font, textBrush, margin, bar.Bottom + 24);
        g.DrawString("32 阶灰阶", font, textBrush, margin, stepY - font.Height - 18);
    }

    private static void DrawColorGradient(Graphics g, Rectangle r)
    {
        g.Clear(Color.FromArgb(16, 16, 16));
        var margin = r.Width / 18;
        var gap = r.Height / 24;
        var barH = (r.Height - gap * 6) / 4;
        var colors = new[] { Color.Red, Color.Lime, Color.Blue, Color.White };
        var labels = new[] { "红色通道", "绿色通道", "蓝色通道", "中性灰阶" };
        using var font = new Font("Segoe UI", Math.Max(15, r.Height / 65f), FontStyle.Bold, GraphicsUnit.Pixel);
        using var labelBrush = new SolidBrush(Color.FromArgb(230, 230, 230));

        for (var i = 0; i < colors.Length; i++)
        {
            var y = gap + i * (barH + gap);
            var rect = new Rectangle(margin, y, r.Width - margin * 2, barH);
            using var gradient = new LinearGradientBrush(rect, Color.Black, colors[i], 0f);
            g.FillRectangle(gradient, rect);
            g.DrawString(labels[i], font, labelBrush, margin + 16, y + 12);
        }
    }

    private static void DrawColorBars(Graphics g, Rectangle r)
    {
        g.Clear(Color.Black);
        var colors = new[]
        {
            Color.White, Color.Yellow, Color.Cyan, Color.Lime, Color.Magenta, Color.Red, Color.Blue, Color.Black
        };
        var topH = r.Height * 2 / 3;
        for (var i = 0; i < colors.Length; i++)
        {
            using var brush = new SolidBrush(colors[i]);
            var x1 = i * r.Width / colors.Length;
            var x2 = (i + 1) * r.Width / colors.Length;
            g.FillRectangle(brush, x1, 0, x2 - x1 + 1, topH);
        }

        var lower = new[]
        {
            Color.FromArgb(255, 0, 0), Color.FromArgb(191, 0, 0), Color.FromArgb(128, 0, 0), Color.FromArgb(64, 0, 0),
            Color.FromArgb(0, 255, 0), Color.FromArgb(0, 191, 0), Color.FromArgb(0, 128, 0), Color.FromArgb(0, 64, 0),
            Color.FromArgb(0, 0, 255), Color.FromArgb(0, 0, 191), Color.FromArgb(0, 0, 128), Color.FromArgb(0, 0, 64)
        };
        for (var i = 0; i < lower.Length; i++)
        {
            using var brush = new SolidBrush(lower[i]);
            var x1 = i * r.Width / lower.Length;
            var x2 = (i + 1) * r.Width / lower.Length;
            g.FillRectangle(brush, x1, topH, x2 - x1 + 1, r.Height - topH);
        }
    }

    private static void DrawCheckerboard(Graphics g, Rectangle r)
    {
        using var tile = new Bitmap(2, 2, PixelFormat.Format32bppPArgb);
        tile.SetPixel(0, 0, Color.White);
        tile.SetPixel(1, 0, Color.Black);
        tile.SetPixel(0, 1, Color.Black);
        tile.SetPixel(1, 1, Color.White);
        using var brush = new TextureBrush(tile, WrapMode.Tile);
        g.FillRectangle(brush, r);
    }

    private static void DrawFineLines(Graphics g, Rectangle r)
    {
        g.Clear(Color.Black);
        var halfW = r.Width / 2;
        var halfH = r.Height / 2;
        using var white = new SolidBrush(Color.White);

        for (var x = 0; x < halfW; x += 2)
            g.FillRectangle(white, x, 0, 1, halfH);
        for (var y = 0; y < halfH; y += 2)
            g.FillRectangle(white, halfW, y, r.Width - halfW, 1);

        var rgb = new[] { Color.Red, Color.Lime, Color.Blue };
        for (var x = 0; x < halfW; x++)
        {
            using var brush = new SolidBrush(rgb[x % 3]);
            g.FillRectangle(brush, x, halfH, 1, r.Height - halfH);
        }
        for (var y = halfH; y < r.Height; y++)
        {
            using var brush = new SolidBrush(rgb[(y - halfH) % 3]);
            g.FillRectangle(brush, halfW, y, r.Width - halfW, 1);
        }

        using var divider = new Pen(Color.FromArgb(128, 128, 128), 2);
        g.DrawLine(divider, halfW, 0, halfW, r.Height);
        g.DrawLine(divider, 0, halfH, r.Width, halfH);
    }

    private static void DrawTextSharpness(Graphics g, Rectangle r)
    {
        g.Clear(Color.White);
        var y = Math.Max(30, r.Height / 30);
        var sizes = new[] { 8f, 9f, 10f, 12f, 16f, 24f, 36f, 48f, 72f };
        foreach (var size in sizes)
        {
            using var font = new Font("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Point);
            var text = $"{size:0} pt  中文清晰度测试  Display Test · AaBb 0123456789  |  细节与边缘";
            TextRenderer.DrawText(g, text, font, new Point(r.Width / 24, y), Color.Black, Color.White,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            y += Math.Max(font.Height + 10, r.Height / 40);
        }

        using var mono = new Font("Consolas", Math.Max(10, r.Height / 90f), FontStyle.Regular, GraphicsUnit.Pixel);
        var baselineY = Math.Min(r.Bottom - mono.Height * 4, y + 20);
        for (var i = 0; i < 3; i++)
            TextRenderer.DrawText(g, $"Il1|  O0Q  MWmw  []{{}}()  +-=/\\  RGB  {r.Width}×{r.Height}", mono,
                new Point(r.Width / 24, baselineY + i * (mono.Height + 5)), Color.FromArgb(i * 80, i * 80, i * 80), Color.White,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
    }

    private static void DrawGamma(Graphics g, Rectangle r)
    {
        g.Clear(Color.FromArgb(128, 128, 128));
        var margin = r.Width / 16;
        var gap = Math.Max(2, r.Width / 1000);
        var rowH = r.Height / 5;
        DrawLevelRow(g, new Rectangle(margin, r.Height / 8, r.Width - margin * 2, rowH), 0, 31, 16, gap);
        DrawLevelRow(g, new Rectangle(margin, r.Height * 3 / 8, r.Width - margin * 2, rowH), 112, 143, 16, gap);
        DrawLevelRow(g, new Rectangle(margin, r.Height * 5 / 8, r.Width - margin * 2, rowH), 224, 255, 16, gap);

        using var font = new Font("Segoe UI", Math.Max(15, r.Height / 62f), FontStyle.Bold, GraphicsUnit.Pixel);
        using var white = new SolidBrush(Color.White);
        using var black = new SolidBrush(Color.Black);
        g.DrawString("近黑 0–31", font, white, margin, r.Height / 8 - font.Height - 10);
        g.DrawString("中灰 112–143", font, black, margin, r.Height * 3 / 8 - font.Height - 10);
        g.DrawString("近白 224–255", font, black, margin, r.Height * 5 / 8 - font.Height - 10);
    }

    private static void DrawLevelRow(Graphics g, Rectangle row, int start, int end, int count, int gap)
    {
        using var font = new Font("Segoe UI", Math.Max(11, row.Height / 7f), FontStyle.Regular, GraphicsUnit.Pixel);
        for (var i = 0; i < count; i++)
        {
            var value = (int)Math.Round(start + i * (end - start) / (double)(count - 1));
            var x1 = row.Left + i * row.Width / count;
            var x2 = row.Left + (i + 1) * row.Width / count;
            using var brush = new SolidBrush(Color.FromArgb(value, value, value));
            g.FillRectangle(brush, x1 + gap, row.Top, x2 - x1 - gap, row.Height);
            var textColor = value < 120 ? Color.White : Color.Black;
            TextRenderer.DrawText(g, value.ToString(), font, new Rectangle(x1, row.Bottom - font.Height - 5, x2 - x1, font.Height + 2),
                textColor, Color.Transparent, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
        }
    }

    private static void DrawMotion(Graphics g, Rectangle r, double phase)
    {
        g.Clear(Color.FromArgb(18, 18, 18));
        using var centerPen = new Pen(Color.FromArgb(50, 255, 255, 255), 1);
        for (var x = 0; x < r.Width; x += Math.Max(20, r.Width / 96))
            g.DrawLine(centerPen, x, 0, x, r.Height);

        var box = Math.Max(80, r.Height / 9);
        var travel = r.Width + box * 2;
        var xPos = (int)((phase * r.Width / 2.3) % travel) - box;
        var yPositions = new[] { r.Height / 4, r.Height / 2, r.Height * 3 / 4 };
        var colors = new[] { Color.White, Color.FromArgb(255, 255, 0), Color.FromArgb(0, 255, 255) };
        for (var i = 0; i < yPositions.Length; i++)
        {
            var directionX = i % 2 == 0 ? xPos : r.Width - xPos - box;
            using var brush = new SolidBrush(colors[i]);
            g.FillRectangle(brush, directionX, yPositions[i] - box / 2, box, box);
            using var edge = new Pen(Color.FromArgb(180, 255, 0, 255), 3);
            g.DrawRectangle(edge, directionX, yPositions[i] - box / 2, box, box);
        }

        using var font = new Font("Segoe UI", Math.Max(16, r.Height / 55f), FontStyle.Bold, GraphicsUnit.Pixel);
        using var textBrush = new SolidBrush(Color.White);
        DrawCentered(g, "动态响应目视辅助 · 观察移动方块边缘的拖尾、重影或撕裂", font, textBrush,
            new RectangleF(0, r.Height / 16f, r.Width, font.Height * 2));
    }

    private static void DrawCentered(Graphics g, string text, Font font, Brush brush, RectangleF rect)
    {
        using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(text, font, brush, rect, format);
    }
}
