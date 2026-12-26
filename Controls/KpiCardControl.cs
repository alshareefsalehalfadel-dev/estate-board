using System.Drawing.Drawing2D;
using EstateBoard.Services;

namespace EstateBoard.Controls;

public class KpiCardControl : UserControl
{
    private string _title = string.Empty;
    private string _value = string.Empty;
    private string _subtitle = string.Empty;
    private Color _accentColor = ThemeService.AccentPrimary;
    private double? _progressPercent;

    public KpiCardControl()
    {
        Tag = "preserve";
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Margin = new Padding(7);
        MinimumSize = new Size(165, 104);
        Height = 108;
    }

    public void SetData(string title, string value, string subtitle, Color accentColor, double? progressPercent = null)
    {
        _title = title;
        _value = value;
        _subtitle = subtitle;
        _accentColor = accentColor;
        _progressPercent = progressPercent;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using var bgBrush = new SolidBrush(ThemeService.WindowBackColor);
        g.FillRectangle(bgBrush, ClientRectangle);

        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        using var cardPath = ThemeService.CreateRoundedRect(rect, 12);
        using var surfaceBrush = new SolidBrush(ThemeService.SurfaceColor);
        using var borderPen = new Pen(ThemeService.BorderColor, 1f);

        g.FillPath(surfaceBrush, cardPath);
        g.DrawPath(borderPen, cardPath);

        bool rtl = ThemeService.IsRtl;
        int padX = 16;
        int contentW = Math.Max(40, Width - padX * 2);

        // Top accent indicator
        int accentX = rtl ? (rect.Right - padX - 40) : (rect.X + padX);
        var accentRect = new Rectangle(accentX, rect.Y + 1, 40, 4);
        using var accentBrush = new SolidBrush(_accentColor);
        g.FillRectangle(accentBrush, accentRect);

        var flags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
                    (rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left);

        using var titleFont = new Font("Segoe UI", 9f, FontStyle.Bold);
        using var valueFont = new Font("Segoe UI", 15.5f, FontStyle.Bold);
        using var subFont = new Font("Segoe UI", 8.75f, FontStyle.Regular);

        TextRenderer.DrawText(g, _title, titleFont, new Rectangle(padX, 14, contentW, 20), ThemeService.TextSecondary, flags);
        TextRenderer.DrawText(g, _value, valueFont, new Rectangle(padX, 38, contentW, 30), ThemeService.TextPrimary, flags);

        if (_progressPercent.HasValue)
        {
            TextRenderer.DrawText(g, _subtitle, subFont, new Rectangle(padX, 71, contentW, 18), ThemeService.TextSecondary, flags);

            int barY = Height - 14;
            var trackRect = new Rectangle(padX, barY, contentW, 5);
            using var trackBrush = new SolidBrush(ThemeService.BorderColor);
            g.FillRectangle(trackBrush, trackRect);

            int fillW = (int)Math.Round(contentW * Math.Clamp(_progressPercent.Value, 0, 100) / 100.0);
            if (fillW > 0)
            {
                int fillX = rtl ? (padX + contentW - fillW) : padX;
                g.FillRectangle(accentBrush, new Rectangle(fillX, barY, fillW, 5));
            }
        }
        else
        {
            TextRenderer.DrawText(g, _subtitle, subFont, new Rectangle(padX, 74, contentW, 20), ThemeService.TextSecondary, flags);
        }
    }
}
