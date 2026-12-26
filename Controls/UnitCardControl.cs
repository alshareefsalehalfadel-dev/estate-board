using System.Drawing.Drawing2D;
using EstateBoard.Models;
using EstateBoard.Services;

namespace EstateBoard.Controls;

public class UnitCardControl : UserControl
{
    public Unit Unit { get; }
    public event EventHandler<Unit>? UnitClicked;

    private bool _isHovered;

    public UnitCardControl(Unit unit)
    {
        Unit = unit;
        Tag = "preserve";
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

        Margin = new Padding(8);
        Cursor = Cursors.Hand;
        MinimumSize = new Size(185, 142);

        MouseEnter += (_, _) => { _isHovered = true; Invalidate(); };
        MouseLeave += (_, _) => { _isHovered = false; Invalidate(); };
        Click += (_, _) => UnitClicked?.Invoke(this, Unit);
    }

    public void RefreshCard() => Invalidate();

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using var outerBrush = new SolidBrush(ThemeService.WindowBackColor);
        g.FillRectangle(outerBrush, ClientRectangle);

        var (cardBack, pillBack, accent, symbol) = ThemeService.GetStatusStyle(Unit.Status);
        var bounds = new Rectangle(1, 1, Width - 3, Height - 3);

        using var cardPath = ThemeService.CreateRoundedRect(bounds, 12);
        using var fillBrush = new SolidBrush(cardBack);
        g.FillPath(fillBrush, cardPath);

        using var borderPen = new Pen(_isHovered ? accent : ThemeService.BorderColor, _isHovered ? 2f : 1f);
        g.DrawPath(borderPen, cardPath);

        bool rtl = ThemeService.IsRtl;
        int stripeW = 5;
        var stripeRect = rtl
            ? new Rectangle(bounds.Right - stripeW - 1, bounds.Y + 12, stripeW, bounds.Height - 24)
            : new Rectangle(bounds.X + 1, bounds.Y + 12, stripeW, bounds.Height - 24);
        using var accentBrush = new SolidBrush(accent);
        g.FillRectangle(accentBrush, stripeRect);

        int padLeft = rtl ? 14 : 18;
        int padRight = rtl ? 18 : 14;
        int contentW = Math.Max(40, Width - padLeft - padRight);

        var textFlags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
                        (rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left);

        using var numFont = new Font("Segoe UI", 11.5f, FontStyle.Bold);
        using var badgeFont = new Font("Segoe UI", 8.25f, FontStyle.Bold);
        using var priceFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        using var metaFont = new Font("Segoe UI", 9f, FontStyle.Regular);

        // Row 1: Unit Number + Status Pill
        string statusText = $"{symbol}  {LocalizationService.TranslateStatus(Unit.Status)}";
        var pillSize = TextRenderer.MeasureText(statusText, badgeFont);
        int pillW = Math.Min(contentW / 2 + 16, pillSize.Width + 14);
        int pillH = 24;
        int pillX = rtl ? padLeft : (bounds.Right - padRight - pillW);
        var pillRect = new Rectangle(pillX, 12, pillW, pillH);

        using (var pillPath = ThemeService.CreateRoundedRect(pillRect, 7))
        using (var pillBrush = new SolidBrush(pillBack))
        {
            g.FillPath(pillBrush, pillPath);
        }
        TextRenderer.DrawText(g, statusText, badgeFont, pillRect, accent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

        var numRect = rtl
            ? new Rectangle(pillRect.Right + 8, 12, Math.Max(30, contentW - pillW - 8), 24)
            : new Rectangle(padLeft, 12, Math.Max(30, contentW - pillW - 8), 24);
        TextRenderer.DrawText(g, Unit.UnitNumber, numFont, numRect, ThemeService.TextPrimary, textFlags);

        // Row 2: Type  •  Area  •  Rooms
        string meta = $"{LocalizationService.TranslateUnitType(Unit.UnitType)}  •  {Unit.AreaSqm:N0} m²  •  {Unit.Rooms} {LocalizationService.T("Board.Rooms")}";
        TextRenderer.DrawText(g, meta, metaFont, new Rectangle(padLeft, 44, contentW, 20), ThemeService.TextSecondary, textFlags);

        // Row 3: Price + Overdue badge
        string priceText = CurrencyService.Format(Unit.Price, Unit.CurrencyCode);
        if (Unit.OverdueInstallmentsCount > 0)
        {
            string overdueText = $"! {Unit.OverdueInstallmentsCount} {LocalizationService.T("Board.OverdueTag")}";
            var odSize = TextRenderer.MeasureText(overdueText, badgeFont);
            int odW = odSize.Width + 10;
            int odX = rtl ? padLeft : (bounds.Right - padRight - odW);
            var odRect = new Rectangle(odX, 71, odW, 21);
            using var odPath = ThemeService.CreateRoundedRect(odRect, 6);
            using var odBrush = new SolidBrush(ThemeService.IsDarkMode ? Color.FromArgb(127, 29, 29) : Color.FromArgb(254, 226, 226));
            g.FillPath(odBrush, odPath);
            TextRenderer.DrawText(g, overdueText, badgeFont, odRect, ThemeService.AccentDanger,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            var priceRect = rtl
                ? new Rectangle(odRect.Right + 6, 70, Math.Max(30, contentW - odW - 6), 24)
                : new Rectangle(padLeft, 70, Math.Max(30, contentW - odW - 6), 24);
            TextRenderer.DrawText(g, priceText, priceFont, priceRect, ThemeService.TextPrimary, textFlags);
        }
        else
        {
            TextRenderer.DrawText(g, priceText, priceFont, new Rectangle(padLeft, 70, contentW, 24), ThemeService.TextPrimary, textFlags);
        }

        // Row 4: Buyer Name
        string buyer = string.IsNullOrWhiteSpace(Unit.BuyerName) ? "—" : Unit.BuyerName;
        TextRenderer.DrawText(g, buyer, metaFont, new Rectangle(padLeft, 99, contentW, 20), ThemeService.TextSecondary, textFlags);

        // Row 5: Payment Collection Progress Bar
        if (Unit.Status != "Available" || Unit.TotalCollected > 0)
        {
            int barY = Height - 15;
            var trackRect = new Rectangle(padLeft, barY, contentW, 5);
            using var trackBrush = new SolidBrush(ThemeService.BorderColor);
            g.FillRectangle(trackBrush, trackRect);

            double pct = Unit.CollectionPercent;
            int fillW = (int)Math.Round(contentW * pct / 100.0);
            if (fillW > 0)
            {
                int fillX = rtl ? (padLeft + contentW - fillW) : padLeft;
                using var progBrush = new SolidBrush(pct >= 99.9 ? ThemeService.AccentSuccess : ThemeService.AccentPrimary);
                g.FillRectangle(progBrush, new Rectangle(fillX, barY, fillW, 5));
            }
        }
    }
}
