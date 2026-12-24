using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace RcloneTray;

/// <summary>
/// Draws the tray icon at runtime so the icon itself communicates mount and
/// upload state: green/check when idle, blue progress ring while syncing,
/// amber when waiting/servicing and red when the mount needs attention.
/// </summary>
internal static class TrayIconRenderer
{
    private const int RenderSize = 32;

    public static Icon CreateIcon(ServiceStatus status)
    {
        using var bitmap = Draw(status, RenderSize);
        var handle = bitmap.GetHicon();
        try
        {
            using var temporary = Icon.FromHandle(handle);
            return (Icon)temporary.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(handle);
        }
    }

    internal static Bitmap Draw(ServiceStatus status, int size)
    {
        if (size < 16)
            throw new ArgumentOutOfRangeException(nameof(size), "Icon size must be at least 16 pixels.");

        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.CompositingQuality = CompositingQuality.HighQuality;
        graphics.Clear(Color.Transparent);

        var sync = status.Phase == MountPhase.Mounted ? status.Sync : null;
        var (background, glyph) = PickVisual(status.Phase, sync);
        var s = (float)size;

        using (var fill = new SolidBrush(background))
            graphics.FillEllipse(fill, s * 0.035f, s * 0.035f, s * 0.93f, s * 0.93f);

        if (sync is { Phase: SyncPhase.Uploading or SyncPhase.Waiting })
            DrawProgressRing(graphics, s, sync.Percent);

        DrawGlyph(graphics, s, glyph);
        return bitmap;
    }

    private static (Color Background, Glyph Glyph) PickVisual(MountPhase phase, SyncProgressInfo? sync)
    {
        if (phase == MountPhase.Mounted && sync is not null)
        {
            return sync.Phase switch
            {
                SyncPhase.Uploading => (Color.FromArgb(19, 108, 207), Glyph.Upload),
                SyncPhase.Waiting => (Color.FromArgb(62, 115, 188), Glyph.Clock),
                _ => (Color.FromArgb(22, 146, 92), Glyph.Check)
            };
        }

        return phase switch
        {
            MountPhase.Mounted => (Color.FromArgb(22, 146, 92), Glyph.Check),
            MountPhase.Starting or MountPhase.Stopping => (Color.FromArgb(197, 137, 30), Glyph.Dots),
            MountPhase.Degraded => (Color.FromArgb(221, 125, 23), Glyph.Exclamation),
            MountPhase.Faulted => (Color.FromArgb(202, 58, 66), Glyph.Cross),
            _ => (Color.FromArgb(109, 119, 134), Glyph.Stop)
        };
    }

    private static void DrawProgressRing(Graphics graphics, float s, int? percent)
    {
        var ring = new RectangleF(s * 0.095f, s * 0.095f, s * 0.81f, s * 0.81f);
        var width = s * 0.085f;
        using var track = new Pen(Color.FromArgb(105, 255, 255, 255), width)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        graphics.DrawEllipse(track, ring);

        if (percent is not int value || value <= 0)
            return;

        using var progress = new Pen(Color.FromArgb(180, 243, 255), width)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        graphics.DrawArc(progress, ring, -90f, 360f * Math.Clamp(value, 0, 100) / 100f);
    }

    private static void DrawGlyph(Graphics graphics, float s, Glyph glyph)
    {
        using var pen = new Pen(Color.White, s * 0.085f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        switch (glyph)
        {
            case Glyph.Check:
                graphics.DrawLines(pen,
                [
                    new PointF(s * 0.255f, s * 0.515f),
                    new PointF(s * 0.43f, s * 0.68f),
                    new PointF(s * 0.745f, s * 0.36f)
                ]);
                break;

            case Glyph.Upload:
                graphics.DrawLine(pen, s * 0.5f, s * 0.72f, s * 0.5f, s * 0.30f);
                graphics.DrawLines(pen,
                [
                    new PointF(s * 0.34f, s * 0.46f),
                    new PointF(s * 0.5f, s * 0.30f),
                    new PointF(s * 0.66f, s * 0.46f)
                ]);
                break;

            case Glyph.Clock:
                graphics.DrawEllipse(pen, s * 0.26f, s * 0.26f, s * 0.48f, s * 0.48f);
                graphics.DrawLine(pen, s * 0.5f, s * 0.50f, s * 0.5f, s * 0.35f);
                graphics.DrawLine(pen, s * 0.5f, s * 0.50f, s * 0.62f, s * 0.57f);
                break;

            case Glyph.Dots:
                using (var dot = new SolidBrush(Color.White))
                {
                    foreach (var x in new[] { 0.29f, 0.5f, 0.71f })
                        graphics.FillEllipse(dot, s * x - s * 0.05f, s * 0.45f, s * 0.10f, s * 0.10f);
                }
                break;

            case Glyph.Exclamation:
                graphics.DrawLine(pen, s * 0.5f, s * 0.28f, s * 0.5f, s * 0.57f);
                using (var dot = new SolidBrush(Color.White))
                    graphics.FillEllipse(dot, s * 0.455f, s * 0.665f, s * 0.09f, s * 0.09f);
                break;

            case Glyph.Cross:
                graphics.DrawLine(pen, s * 0.32f, s * 0.32f, s * 0.68f, s * 0.68f);
                graphics.DrawLine(pen, s * 0.68f, s * 0.32f, s * 0.32f, s * 0.68f);
                break;

            default:
                using (var square = new SolidBrush(Color.White))
                    graphics.FillRectangle(square, s * 0.34f, s * 0.34f, s * 0.32f, s * 0.32f);
                break;
        }
    }

    private enum Glyph
    {
        Check,
        Upload,
        Clock,
        Dots,
        Exclamation,
        Cross,
        Stop
    }
}
