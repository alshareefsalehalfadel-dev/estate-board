using EstateBoard.Data;
using EstateBoard.Models;
using EstateBoard.Services;

namespace EstateBoard.Forms;

public class AddUnitForm : Form
{
    private readonly int _buildingId;
    private readonly EstateRepository _repo = new();

    private readonly NumericUpDown numFloor = new() { Minimum = 1, Maximum = 60, Value = 1, Width = 110 };
    private readonly TextBox txtUnitNumber = new() { Dock = DockStyle.Fill };
    private readonly ComboBox cmbUnitType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly NumericUpDown numRooms = new() { Minimum = 0, Maximum = 20, Value = 3, Width = 110 };
    private readonly NumericUpDown numArea = new() { Minimum = 1, Maximum = 10000, Value = 120, DecimalPlaces = 1, Width = 140 };
    private readonly ComboBox cmbCurrency = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    private readonly NumericUpDown numPrice = new() { Minimum = 0, Maximum = 1000000000, Value = 95000, Increment = 5000, ThousandsSeparator = true, Width = 160 };

    private static readonly string[] UnitTypeKeys = { "Apartment", "Duplex", "Penthouse", "Shop", "Office" };

    public AddUnitForm(Building building)
    {
        _buildingId = building.Id;
        Text = LocalizationService.T("AddUnit.Title");
        Size = new Size(430, 380);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);

        numFloor.Value = Math.Clamp(building.NumberOfLevels, 1, 60);
        txtUnitNumber.Text = $"L{building.NumberOfLevels}-A{building.UnitsPerLevel + 1}";

        foreach (var ut in UnitTypeKeys) cmbUnitType.Items.Add(LocalizationService.TranslateUnitType(ut));
        cmbUnitType.SelectedIndex = 0;

        cmbCurrency.Items.AddRange(CurrencyService.SupportedCurrencies);
        cmbCurrency.SelectedItem = CurrencyService.DisplayCurrency;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            ColumnCount = 2,
            RowCount = 8
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (int i = 0; i < 7; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label { Text = LocalizationService.T("AddUnit.Floor"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        layout.Controls.Add(numFloor, 1, 0);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Unit.UnitNumber"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        layout.Controls.Add(txtUnitNumber, 1, 1);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Unit.Type"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        layout.Controls.Add(cmbUnitType, 1, 2);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Unit.Rooms"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
        layout.Controls.Add(numRooms, 1, 3);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Unit.Area"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 4);
        layout.Controls.Add(numArea, 1, 4);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Unit.Currency"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 5);
        layout.Controls.Add(cmbCurrency, 1, 5);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Unit.Price"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 6);
        layout.Controls.Add(numPrice, 1, 6);

        var btnBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 12, 0, 0) };
        var btnSave = new Button { Text = LocalizationService.T("AddUnit.Create"), Width = 125, Height = 34, Tag = "primary" };
        var btnCancel = new Button { Text = LocalizationService.T("Unit.Cancel"), Width = 85, Height = 34, DialogResult = DialogResult.Cancel };
        btnSave.Click += (_, _) => Save();
        btnBar.Controls.Add(btnSave);
        btnBar.Controls.Add(btnCancel);

        layout.Controls.Add(btnBar, 0, 7);
        layout.SetColumnSpan(btnBar, 2);
        Controls.Add(layout);

        AcceptButton = btnSave;
        CancelButton = btnCancel;

        ThemeService.ApplyRtl(this);
        ThemeService.ApplyTheme(this);
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(txtUnitNumber.Text))
        {
            MessageBox.Show(LocalizationService.T("Unit.ValidationUnitNumber"), LocalizationService.T("Msg.Validation"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtUnitNumber.Focus();
            return;
        }

        _repo.AddUnit(new Unit
        {
            BuildingId = _buildingId,
            Level = (int)numFloor.Value,
            UnitNumber = txtUnitNumber.Text.Trim(),
            Status = "Available",
            UnitType = UnitTypeKeys[Math.Max(0, cmbUnitType.SelectedIndex)],
            Rooms = (int)numRooms.Value,
            AreaSqm = (double)numArea.Value,
            CurrencyCode = cmbCurrency.SelectedItem?.ToString() ?? "USD",
            Price = numPrice.Value
        });

        DialogResult = DialogResult.OK;
        Close();
    }
}
