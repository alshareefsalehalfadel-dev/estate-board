using EstateBoard.Data;
using EstateBoard.Models;
using EstateBoard.Services;

namespace EstateBoard.Forms;

public class BulkUpdateForm : Form
{
    private readonly Building _building;
    private readonly EstateRepository _repo = new();

    private readonly ComboBox cmbFloor = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 165 };
    private readonly ComboBox cmbStatus = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 165 };
    private readonly NumericUpDown numPricePct = new() { Minimum = -90, Maximum = 500, DecimalPlaces = 1, Value = 0, Width = 120 };
    private readonly ComboBox cmbCurrency = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 165 };
    private readonly ComboBox cmbUnitType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 165 };

    private static readonly string[] StatusKeys = { "All", "Available", "Reserved", "Sold" };
    private static readonly string[] UnitTypeKeys = { "", "Apartment", "Duplex", "Penthouse", "Shop", "Office" };

    public int UpdatedCount { get; private set; }

    public BulkUpdateForm(Building building)
    {
        _building = building;
        Text = LocalizationService.T("Bulk.Title");
        Size = new Size(440, 330);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);

        cmbFloor.Items.Add(LocalizationService.T("Toolbar.AllFloors"));
        for (int lvl = building.NumberOfLevels; lvl >= 1; lvl--)
            cmbFloor.Items.Add($"{LocalizationService.T("Board.Floor")} {lvl}");
        cmbFloor.SelectedIndex = 0;

        foreach (var st in StatusKeys) cmbStatus.Items.Add(LocalizationService.TranslateStatus(st));
        cmbStatus.SelectedIndex = 1; // Default to Available units for safety

        cmbCurrency.Items.Add(LocalizationService.T("Bulk.NoChange"));
        cmbCurrency.Items.AddRange(CurrencyService.SupportedCurrencies);
        cmbCurrency.SelectedIndex = 0;

        cmbUnitType.Items.Add(LocalizationService.T("Bulk.NoChange"));
        for (int i = 1; i < UnitTypeKeys.Length; i++)
            cmbUnitType.Items.Add(LocalizationService.TranslateUnitType(UnitTypeKeys[i]));
        cmbUnitType.SelectedIndex = 0;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            ColumnCount = 2,
            RowCount = 6
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (int i = 0; i < 5; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label { Text = LocalizationService.T("Bulk.FloorScope"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        layout.Controls.Add(cmbFloor, 1, 0);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Bulk.StatusScope"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        layout.Controls.Add(cmbStatus, 1, 1);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Bulk.PricePct"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        layout.Controls.Add(numPricePct, 1, 2);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Bulk.Currency"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
        layout.Controls.Add(cmbCurrency, 1, 3);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Bulk.UnitType"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 4);
        layout.Controls.Add(cmbUnitType, 1, 4);

        var btnBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 12, 0, 0) };
        var btnApply = new Button { Text = LocalizationService.T("Bulk.Apply"), Width = 145, Height = 34, Tag = "primary" };
        var btnCancel = new Button { Text = LocalizationService.T("Unit.Cancel"), Width = 85, Height = 34, DialogResult = DialogResult.Cancel };
        btnApply.Click += (_, _) => Apply();
        btnBar.Controls.Add(btnApply);
        btnBar.Controls.Add(btnCancel);

        layout.Controls.Add(btnBar, 0, 5);
        layout.SetColumnSpan(btnBar, 2);
        Controls.Add(layout);

        AcceptButton = btnApply;
        CancelButton = btnCancel;

        ThemeService.ApplyRtl(this);
        ThemeService.ApplyTheme(this);
    }

    private void Apply()
    {
        int? floor = cmbFloor.SelectedIndex > 0 ? _building.NumberOfLevels - (cmbFloor.SelectedIndex - 1) : null;
        string status = StatusKeys[Math.Max(0, cmbStatus.SelectedIndex)];
        string? newCurr = cmbCurrency.SelectedIndex > 0 ? cmbCurrency.SelectedItem?.ToString() : null;
        string? newType = cmbUnitType.SelectedIndex > 0 ? UnitTypeKeys[cmbUnitType.SelectedIndex] : null;

        UpdatedCount = _repo.BulkUpdateUnits(_building.Id, floor, status, numPricePct.Value, newCurr, newType);
        MessageBox.Show(
            string.Format(LocalizationService.T("Bulk.Done"), UpdatedCount),
            LocalizationService.T("Bulk.Title"),
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);

        DialogResult = DialogResult.OK;
        Close();
    }
}
