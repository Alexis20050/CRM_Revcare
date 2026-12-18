#nullable enable
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CRM_Revcare_;

/// <summary>
/// Pure hard-coded GDI+ vector renderer for the RevCare Auto Hub CRM brand emblem.
/// Draws the automotive gear, heartbeat pulse, and sleek vehicle silhouette with zero external image files.
/// </summary>
internal static class RevCareLogoRenderer
{
    public static void AttachBrandEmblem(Control target)
    {
        target.Text = "";
        target.BackColor = Color.Transparent;
        target.Paint -= OnPaintEmblem;
        target.Paint += OnPaintEmblem;
        target.Invalidate();
    }

    public static void AttachHeaderAccent(Panel header)
    {
        header.Paint -= OnPaintHeaderAccent;
        header.Paint += OnPaintHeaderAccent;
    }

    private static void OnPaintHeaderAccent(object? sender, PaintEventArgs e)
    {
        if (sender is not Control c || c.Width <= 0 || c.Height <= 3) return;
        using var brush = new LinearGradientBrush(
            new Rectangle(0, c.Height - 3, c.Width, 3),
            RevCareTheme.Primary,
            RevCareTheme.AccentSky,
            LinearGradientMode.Horizontal);
        e.Graphics.FillRectangle(brush, 0, c.Height - 3, c.Width, 3);
    }

    private static void OnPaintEmblem(object? sender, PaintEventArgs e)
    {
        if (sender is not Control c || c.Width < 16 || c.Height < 16) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var rect = new RectangleF(1f, 1f, c.Width - 2f, c.Height - 2f);
        float radius = Math.Max(6f, rect.Width * 0.22f);

        using (var bgPath = CreateRoundedRect(rect, radius))
        using (var bgBrush = new LinearGradientBrush(rect, RevCareTheme.Primary, RevCareTheme.SidebarBg, LinearGradientMode.ForwardDiagonal))
        using (var borderPen = new Pen(Color.FromArgb(140, 56, 189, 248), 1.2f))
        {
            g.FillPath(bgBrush, bgPath);
            g.DrawPath(borderPen, bgPath);
        }

        float w = rect.Width;
        float h = rect.Height;
        float ox = rect.X;
        float oy = rect.Y;

        // Subtle gear ring on the left-center
        float gx = ox + w * 0.34f;
        float gy = oy + h * 0.56f;
        float grOuter = w * 0.24f;
        float grInner = w * 0.16f;

        using (var gearPen = new Pen(Color.FromArgb(225, 255, 255, 255), Math.Max(1.6f, w * 0.055f)))
        {
            for (int i = 0; i < 8; i++)
            {
                double ang = i * Math.PI / 4.0;
                float x1 = gx + (float)(Math.Cos(ang) * (grInner + 0.5f));
                float y1 = gy + (float)(Math.Sin(ang) * (grInner + 0.5f));
                float x2 = gx + (float)(Math.Cos(ang) * grOuter);
                float y2 = gy + (float)(Math.Sin(ang) * grOuter);
                g.DrawLine(gearPen, x1, y1, x2, y2);
            }
            g.DrawEllipse(gearPen, gx - grInner, gy - grInner, grInner * 2f, grInner * 2f);
        }

        // Sleek car roof + hood silhouette sweeping across the top
        using (var carPath = new GraphicsPath())
        {
            carPath.AddBezier(
                new PointF(ox + w * 0.28f, oy + h * 0.40f),
                new PointF(ox + w * 0.44f, oy + h * 0.18f),
                new PointF(ox + w * 0.68f, oy + h * 0.20f),
                new PointF(ox + w * 0.88f, oy + h * 0.44f));
            using var carPen = new Pen(Color.White, Math.Max(1.8f, w * 0.06f))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawPath(carPen, carPath);
        }

        // Heartbeat / diagnostic pulse line in Sky Accent (#38BDF8)
        using (var pulsePen = new Pen(RevCareTheme.AccentSky, Math.Max(1.6f, w * 0.055f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        })
        {
            g.DrawLines(pulsePen, new[]
            {
                new PointF(ox + w * 0.14f, gy),
                new PointF(ox + w * 0.30f, gy),
                new PointF(ox + w * 0.37f, gy - h * 0.14f),
                new PointF(ox + w * 0.44f, gy + h * 0.12f),
                new PointF(ox + w * 0.52f, gy - h * 0.04f),
                new PointF(ox + w * 0.86f, gy - h * 0.04f)
            });
        }
    }

    private static GraphicsPath CreateRoundedRect(RectangleF r, float radius)
    {
        float d = radius * 2f;
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
