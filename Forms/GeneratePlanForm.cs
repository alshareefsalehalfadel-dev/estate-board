using EstateBoard.Models;
using EstateBoard.Services;

namespace EstateBoard.Forms;

public class GeneratePlanForm : Form
{
    private readonly int _unitId;
    private readonly int _startingNumber;
    private readonly bool _singleMode;

    private readonly NumericUpDown numTotalAmount = new() { Minimum = 1, Maximum = 1000000000, DecimalPlaces = 2, ThousandsSeparator = true, Width = 170 };
    private readonly NumericUpDown numCount = new() { Minimum = 1, Maximum = 120, Value = 6, Width = 100 };
    private readonly NumericUpDown numIntervalMonths = new() { Minimum = 1, Maximum = 24, Value = 1, Width = 100 };
    private readonly DateTimePicker dtpStart = new() { Format = DateTimePickerFormat.Short, Width = 170 };
    private readonly TextBox txtNotes = new() { Dock = DockStyle.Fill };

    public List<Installment> GeneratedInstallments { get; } = new();

    public GeneratePlanForm(int unitId, int startingNumber, decimal suggestedAmount, string currencyCode, bool singleMode)
    {
        _unitId = unitId;
        _startingNumber = startingNumber;
        _singleMode = singleMode;

        Text = singleMode ? LocalizationService.T("Plan.ModeSingle") : LocalizationService.T("Plan.Title");
        Size = new Size(430, singleMode ? 270 : 340);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);

        numTotalAmount.Value = Math.Clamp(suggestedAmount > 0 ? suggestedAmount : 1000m, numTotalAmount.Minimum, numTotalAmount.Maximum);
        dtpStart.Value = DateTime.Today.AddMonths(1);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            ColumnCount = 2,
            RowCount = singleMode ? 4 : 6
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        int r = 0;
        string amountLabel = singleMode
            ? $"{LocalizationService.T("Plan.Amount")} ({currencyCode})"
            : $"{LocalizationService.T("Plan.TotalToSplit")} ({currencyCode})";
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.Controls.Add(new Label { Text = amountLabel, AutoSize = true, Anchor = AnchorStyles.Left }, 0, r);
        layout.Controls.Add(numTotalAmount, 1, r++);

        if (!singleMode)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            layout.Controls.Add(new Label { Text = LocalizationService.T("Plan.Count"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, r);
            layout.Controls.Add(numCount, 1, r++);

            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            layout.Controls.Add(new Label { Text = LocalizationService.T("Plan.Interval"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, r);
            layout.Controls.Add(numIntervalMonths, 1, r++);
        }

        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.Controls.Add(new Label { Text = LocalizationService.T("Plan.StartDate"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, r);
        layout.Controls.Add(dtpStart, 1, r++);

        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.Controls.Add(new Label { Text = LocalizationService.T("Plan.Notes"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, r);
        layout.Controls.Add(txtNotes, 1, r++);

        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var btnBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 14, 0, 0)
        };

        var btnConfirm = new Button
        {
            Text = LocalizationService.T("Plan.Confirm"),
            Width = 145,
            Height = 34,
            Tag = "primary"
        };
        var btnCancel = new Button
        {
            Text = LocalizationService.T("Unit.Cancel"),
            Width = 90,
            Height = 34,
            DialogResult = DialogResult.Cancel
        };

        btnConfirm.Click += (_, _) => BuildPlan();
        btnBar.Controls.Add(btnConfirm);
        btnBar.Controls.Add(btnCancel);

        layout.Controls.Add(btnBar, 0, r);
        layout.SetColumnSpan(btnBar, 2);
        Controls.Add(layout);

        AcceptButton = btnConfirm;
        CancelButton = btnCancel;

        ThemeService.ApplyRtl(this);
        ThemeService.ApplyTheme(this);
    }

    private void BuildPlan()
    {
        int count = _singleMode ? 1 : (int)numCount.Value;
        int interval = _singleMode ? 1 : (int)numIntervalMonths.Value;
        decimal total = numTotalAmount.Value;
        decimal baseAmt = Math.Round(total / count, 2);
        string note = txtNotes.Text.Trim();

        GeneratedInstallments.Clear();
        decimal allocated = 0m;

        for (int i = 0; i < count; i++)
        {
            decimal amount = (i == count - 1) ? (total - allocated) : baseAmt;
            allocated += amount;

            GeneratedInstallments.Add(new Installment
            {
                UnitId = _unitId,
                InstallmentNumber = _startingNumber + i,
                DueDate = dtpStart.Value.Date.AddMonths(i * interval),
                Amount = Math.Max(0.01m, amount),
                IsPaid = false,
                Notes = string.IsNullOrEmpty(note) ? $"Installment #{_startingNumber + i}" : note
            });
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
