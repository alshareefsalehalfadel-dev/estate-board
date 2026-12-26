using System.Drawing.Drawing2D;

namespace EstateBoard.Services;

public static class ThemeService
{
    public static bool IsDarkMode { get; set; }
    public static bool IsRtl { get; set; }

    // Core surface palette
    public static Color WindowBackColor => IsDarkMode ? Color.FromArgb(15, 23, 42) : Color.FromArgb(241, 245, 249);
    public static Color SidebarBackColor => IsDarkMode ? Color.FromArgb(11, 17, 32) : Color.FromArgb(15, 23, 42);
    public static Color SidebarHoverColor => IsDarkMode ? Color.FromArgb(30, 41, 59) : Color.FromArgb(30, 41, 59);
    public static Color SidebarActiveColor => Color.FromArgb(37, 99, 235);
    public static Color SurfaceColor => IsDarkMode ? Color.FromArgb(30, 41, 59) : Color.White;
    public static Color SurfaceAltColor => IsDarkMode ? Color.FromArgb(22, 32, 48) : Color.FromArgb(248, 250, 252);
    public static Color InputBackColor => IsDarkMode ? Color.FromArgb(15, 23, 42) : Color.White;
    public static Color TextPrimary => IsDarkMode ? Color.FromArgb(248, 250, 252) : Color.FromArgb(15, 23, 42);
    public static Color TextSecondary => IsDarkMode ? Color.FromArgb(148, 163, 184) : Color.FromArgb(100, 116, 139);
    public static Color BorderColor => IsDarkMode ? Color.FromArgb(51, 65, 85) : Color.FromArgb(226, 232, 240);

    // Brand accents
    public static Color AccentPrimary => Color.FromArgb(37, 99, 235);
    public static Color AccentPrimaryHover => Color.FromArgb(29, 78, 216);
    public static Color AccentSuccess => IsDarkMode ? Color.FromArgb(52, 211, 153) : Color.FromArgb(16, 185, 129);
    public static Color AccentWarning => IsDarkMode ? Color.FromArgb(251, 191, 36) : Color.FromArgb(217, 119, 6);
    public static Color AccentDanger => IsDarkMode ? Color.FromArgb(248, 113, 113) : Color.FromArgb(220, 38, 38);

    // Color-blind-safe status palette
    public static (Color CardBack, Color PillBack, Color Accent, string Symbol) GetStatusStyle(string status) => status switch
    {
        "Available" => IsDarkMode
            ? (Color.FromArgb(22, 42, 44), Color.FromArgb(20, 83, 45), Color.FromArgb(74, 222, 128), "●")
            : (Color.White, Color.FromArgb(220, 252, 231), Color.FromArgb(21, 128, 61), "●"),
        "Reserved" => IsDarkMode
            ? (Color.FromArgb(46, 38, 26), Color.FromArgb(113, 63, 18), Color.FromArgb(251, 191, 36), "◷")
            : (Color.White, Color.FromArgb(254, 243, 199), Color.FromArgb(180, 83, 9), "◷"),
        "Sold" => IsDarkMode
            ? (Color.FromArgb(48, 28, 36), Color.FromArgb(127, 29, 29), Color.FromArgb(248, 113, 113), "✓")
            : (Color.White, Color.FromArgb(254, 226, 226), Color.FromArgb(185, 28, 28), "✓"),
        _ => (SurfaceColor, SurfaceAltColor, TextSecondary, "•")
    };

    public static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        int diameter = Math.Max(2, radius * 2);
        var arc = new Rectangle(bounds.Location, new Size(diameter, diameter));

        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void ApplyRtl(Form form)
    {
        form.RightToLeft = IsRtl ? RightToLeft.Yes : RightToLeft.No;
        form.RightToLeftLayout = IsRtl;
    }

    public static void StyleButton(Button btn, string variant = "secondary")
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.Cursor = Cursors.Hand;
        btn.Font = new Font("Segoe UI", 9f, FontStyle.Bold);

        switch (variant)
        {
            case "primary":
                btn.BackColor = AccentPrimary;
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = AccentPrimaryHover;
                break;
            case "danger":
                btn.BackColor = IsDarkMode ? Color.FromArgb(127, 29, 29) : Color.FromArgb(254, 226, 226);
                btn.ForeColor = IsDarkMode ? Color.FromArgb(254, 202, 202) : Color.FromArgb(185, 28, 28);
                btn.FlatAppearance.BorderColor = IsDarkMode ? Color.FromArgb(185, 28, 28) : Color.FromArgb(252, 165, 165);
                btn.FlatAppearance.BorderSize = 1;
                break;
            case "success":
                btn.BackColor = IsDarkMode ? Color.FromArgb(20, 83, 45) : Color.FromArgb(220, 252, 231);
                btn.ForeColor = IsDarkMode ? Color.FromArgb(187, 247, 208) : Color.FromArgb(21, 128, 61);
                btn.FlatAppearance.BorderColor = IsDarkMode ? Color.FromArgb(22, 163, 74) : Color.FromArgb(134, 239, 172);
                btn.FlatAppearance.BorderSize = 1;
                break;
            case "sidebar":
                btn.BackColor = Color.Transparent;
                btn.ForeColor = Color.FromArgb(226, 232, 240);
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = SidebarHoverColor;
                break;
            case "sidebar-active":
                btn.BackColor = SidebarActiveColor;
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseOverBackColor = AccentPrimaryHover;
                break;
            default:
                btn.BackColor = IsDarkMode ? Color.FromArgb(51, 65, 85) : Color.FromArgb(248, 250, 252);
                btn.ForeColor = TextPrimary;
                btn.FlatAppearance.BorderColor = BorderColor;
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.MouseOverBackColor = IsDarkMode ? Color.FromArgb(71, 85, 105) : Color.FromArgb(226, 232, 240);
                break;
        }
    }

    public static void StyleDataGridView(DataGridView dgv)
    {
        dgv.BackgroundColor = SurfaceColor;
        dgv.BorderStyle = BorderStyle.None;
        dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        dgv.GridColor = BorderColor;
        dgv.RowHeadersVisible = false;
        dgv.EnableHeadersVisualStyles = false;
        dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        dgv.ColumnHeadersHeight = 42;
        dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        dgv.RowTemplate.Height = 40;

        dgv.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = SurfaceAltColor,
            ForeColor = TextSecondary,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Padding = new Padding(12, 4, 12, 4),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };

        dgv.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = SurfaceColor,
            ForeColor = TextPrimary,
            SelectionBackColor = IsDarkMode ? Color.FromArgb(30, 58, 138) : Color.FromArgb(219, 234, 254),
            SelectionForeColor = IsDarkMode ? Color.White : Color.FromArgb(15, 23, 42),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
            Padding = new Padding(12, 4, 12, 4)
        };

        dgv.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = SurfaceAltColor,
            ForeColor = TextPrimary,
            SelectionBackColor = IsDarkMode ? Color.FromArgb(30, 58, 138) : Color.FromArgb(219, 234, 254),
            SelectionForeColor = IsDarkMode ? Color.White : Color.FromArgb(15, 23, 42)
        };
    }

    public static void ApplyTheme(Control root)
    {
        if (root.Tag?.ToString() == "preserve") return;

        root.BackColor = root is Form ? WindowBackColor : SurfaceColor;
        root.ForeColor = TextPrimary;
        ApplyThemeRecursive(root);
    }

    private static void ApplyThemeRecursive(Control container)
    {
        foreach (Control child in container.Controls)
        {
            string? tag = child.Tag?.ToString();
            if (tag == "preserve") continue;

            if (tag == "sidebar")
            {
                child.BackColor = SidebarBackColor;
                child.ForeColor = Color.White;
                continue;
            }

            if (child is SplitContainer sc)
            {
                sc.BackColor = BorderColor;
                sc.Panel1.BackColor = SurfaceColor;
                sc.Panel2.BackColor = SurfaceColor;
                ApplyThemeRecursive(sc.Panel1);
                ApplyThemeRecursive(sc.Panel2);
            }
            else if (child is Panel or FlowLayoutPanel or TableLayoutPanel or GroupBox)
            {
                child.BackColor = tag switch
                {
                    "window" => WindowBackColor,
                    "alt" => SurfaceAltColor,
                    _ => SurfaceColor
                };
                child.ForeColor = TextPrimary;
                ApplyThemeRecursive(child);
            }
            else if (child is Button btn)
            {
                string variant = tag is "primary" or "danger" or "success" or "sidebar" or "sidebar-active"
                    ? tag
                    : "secondary";
                StyleButton(btn, variant);
            }
            else if (child is TextBox or ComboBox or NumericUpDown or DateTimePicker)
            {
                child.BackColor = InputBackColor;
                child.ForeColor = TextPrimary;
            }
            else if (child is DataGridView dgv)
            {
                StyleDataGridView(dgv);
            }
            else if (child is Label lbl)
            {
                lbl.ForeColor = tag switch
                {
                    "muted" => TextSecondary,
                    "accent" => AccentPrimary,
                    "danger" => AccentDanger,
                    "success" => AccentSuccess,
                    _ => TextPrimary
                };
            }
            else if (child is CheckBox or RadioButton)
            {
                child.ForeColor = TextPrimary;
            }
        }
    }
}
