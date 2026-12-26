using EstateBoard.Data;
using EstateBoard.Models;
using EstateBoard.Services;

namespace EstateBoard.Forms;

public class AddBuildingForm : Form
{
    private readonly int _projectId;
    private readonly Building? _editingBuilding;
    private readonly EstateRepository _repo = new();

    private readonly TextBox txtName = new() { Dock = DockStyle.Fill };
    private readonly NumericUpDown numLevels = new() { Minimum = 1, Maximum = 50, Value = 5, Width = 120 };
    private readonly NumericUpDown numUnitsPerLevel = new() { Minimum = 1, Maximum = 20, Value = 3, Width = 120 };
    private readonly NumericUpDown numDefaultArea = new() { Minimum = 20, Maximum = 2000, Value = 120, Width = 120 };
    private readonly NumericUpDown numDefaultPrice = new() { Minimum = 0, Maximum = 1000000000, Value = 95000, Increment = 5000, ThousandsSeparator = true, Width = 150 };
    private readonly ComboBox cmbCurrency = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
    private readonly TextBox txtPrefix = new() { Text = "A", Width = 80, MaxLength = 6 };

    public int CreatedBuildingId { get; private set; }

    public AddBuildingForm(int projectId, Building? buildingToEdit = null)
    {
        _projectId = projectId;
        _editingBuilding = buildingToEdit;

        Text = _editingBuilding == null ? LocalizationService.T("Building.NewTitle") : LocalizationService.T("Building.EditTitle");
        Size = new Size(440, _editingBuilding == null ? 390 : 195);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);

        cmbCurrency.Items.AddRange(CurrencyService.SupportedCurrencies);
        cmbCurrency.SelectedIndex = 0;

        if (_editingBuilding != null)
        {
            txtName.Text = _editingBuilding.Name;
        }

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            ColumnCount = 2,
            RowCount = _editingBuilding == null ? 8 : 2
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label { Text = LocalizationService.T("Building.Name"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        layout.Controls.Add(txtName, 1, 0);

        int btnRow = 1;
        if (_editingBuilding == null)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            layout.Controls.Add(new Label { Text = LocalizationService.T("Building.Levels"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
            layout.Controls.Add(numLevels, 1, 1);

            layout.Controls.Add(new Label { Text = LocalizationService.T("Building.UnitsPerLevel"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
            layout.Controls.Add(numUnitsPerLevel, 1, 2);

            layout.Controls.Add(new Label { Text = LocalizationService.T("Building.DefaultArea"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
            layout.Controls.Add(numDefaultArea, 1, 3);

            layout.Controls.Add(new Label { Text = LocalizationService.T("Building.DefaultPrice"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 4);
            layout.Controls.Add(numDefaultPrice, 1, 4);

            layout.Controls.Add(new Label { Text = LocalizationService.T("Building.Currency"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 5);
            layout.Controls.Add(cmbCurrency, 1, 5);

            layout.Controls.Add(new Label { Text = LocalizationService.T("Building.UnitPrefix"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 6);
            layout.Controls.Add(txtPrefix, 1, 6);

            btnRow = 7;
        }
        else
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        }

        var btnBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 14, 0, 0)
        };

        var btnCreate = new Button
        {
            Text = _editingBuilding == null ? LocalizationService.T("Building.Create") : LocalizationService.T("Building.Save"),
            Width = 140,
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

        btnCreate.Click += (_, _) => Save();
        btnBar.Controls.Add(btnCreate);
        btnBar.Controls.Add(btnCancel);

        layout.Controls.Add(btnBar, 0, btnRow);
        layout.SetColumnSpan(btnBar, 2);
        Controls.Add(layout);

        AcceptButton = btnCreate;
        CancelButton = btnCancel;

        ThemeService.ApplyRtl(this);
        ThemeService.ApplyTheme(this);
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(txtName.Text))
        {
            MessageBox.Show(LocalizationService.T("Building.Name") + " *", LocalizationService.T("Msg.Validation"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtName.Focus();
            return;
        }

        if (_editingBuilding == null)
        {
            CreatedBuildingId = _repo.CreateBuildingWithUnits(
                new Building
                {
                    ProjectId = _projectId,
                    Name = txtName.Text.Trim(),
                    NumberOfLevels = (int)numLevels.Value,
                    UnitsPerLevel = (int)numUnitsPerLevel.Value
                },
                (double)numDefaultArea.Value,
                numDefaultPrice.Value,
                cmbCurrency.SelectedItem?.ToString() ?? "USD",
                txtPrefix.Text.Trim());
        }
        else
        {
            _editingBuilding.Name = txtName.Text.Trim();
            _repo.UpdateBuilding(_editingBuilding);
            CreatedBuildingId = _editingBuilding.Id;
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
