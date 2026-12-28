using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace CaseHotkey.App;

/// <summary>Draws the tray icon ("Aa" on a rounded square) at run time, so the repo needs no image files.</summary>
internal static class TrayIcons
{
    public static Icon Make(Color fill)
    {
        var size = SystemInformation.SmallIconSize.Width;
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using var path = new GraphicsPath();
            var r = size / 4f;
            path.AddArc(0, 0, r, r, 180, 90);
            path.AddArc(size - r - 1, 0, r, r, 270, 90);
            path.AddArc(size - r - 1, size - r - 1, r, r, 0, 90);
            path.AddArc(0, size - r - 1, r, r, 90, 90);
            path.CloseFigure();
            using var brush = new SolidBrush(fill);
            g.FillPath(brush, path);
            using var font = new Font("Segoe UI", size * 0.42f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("Aa", font, Brushes.White, new RectangleF(0, 0, size, size), fmt);
        }
        var handle = bmp.GetHicon();
        try { return (Icon)Icon.FromHandle(handle).Clone(); }
        finally { Native.DestroyIcon(handle); }
    }
}
