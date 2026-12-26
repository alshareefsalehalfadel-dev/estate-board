using EstateBoard.Data;
using EstateBoard.Services;

namespace EstateBoard.Forms;

public class ExchangeRatesForm : Form
{
    private readonly EstateRepository _repo = new();
    private readonly ComboBox cmbDisplayCurrency = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly NumericUpDown numEur = new() { Minimum = 0.0001m, Maximum = 1000000m, DecimalPlaces = 4, Width = 150 };
    private readonly NumericUpDown numSyp = new() { Minimum = 1m, Maximum = 10000000m, DecimalPlaces = 0, ThousandsSeparator = true, Width = 150 };
    private readonly NumericUpDown numTry = new() { Minimum = 0.01m, Maximum = 1000000m, DecimalPlaces = 2, Width = 150 };

    public ExchangeRatesForm()
    {
        Text = LocalizationService.T("Rates.Title");
        Size = new Size(440, 320);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);

        cmbDisplayCurrency.Items.AddRange(CurrencyService.SupportedCurrencies);
        cmbDisplayCurrency.SelectedItem = CurrencyService.DisplayCurrency;

        numEur.Value = Math.Clamp(CurrencyService.GetRatePerUsd("EUR"), numEur.Minimum, numEur.Maximum);
        numSyp.Value = Math.Clamp(CurrencyService.GetRatePerUsd("SYP"), numSyp.Minimum, numSyp.Maximum);
        numTry.Value = Math.Clamp(CurrencyService.GetRatePerUsd("TRY"), numTry.Minimum, numTry.Maximum);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            ColumnCount = 2,
            RowCount = 6
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label { Text = LocalizationService.T("Rates.DisplayCurrency"), AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }, 0, 0);
        layout.Controls.Add(cmbDisplayCurrency, 1, 0);

        var lblHint = new Label { Text = LocalizationService.T("Rates.Hint"), AutoSize = true, Tag = "muted", Anchor = AnchorStyles.Left };
        layout.Controls.Add(lblHint, 0, 1);
        layout.SetColumnSpan(lblHint, 2);

        layout.Controls.Add(new Label { Text = "1 USD = EUR (€):", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        layout.Controls.Add(numEur, 1, 2);

        layout.Controls.Add(new Label { Text = "1 USD = SYP (ل.س):", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
        layout.Controls.Add(numSyp, 1, 3);

        layout.Controls.Add(new Label { Text = "1 USD = TRY (₺):", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 4);
        layout.Controls.Add(numTry, 1, 4);

        var btnBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 14, 0, 0) };
        var btnSave = new Button { Text = LocalizationService.T("Rates.Save"), Width = 125, Height = 34, Tag = "primary" };
        var btnCancel = new Button { Text = LocalizationService.T("Unit.Cancel"), Width = 85, Height = 34, DialogResult = DialogResult.Cancel };
        btnSave.Click += (_, _) => Save();
        btnBar.Controls.Add(btnSave);
        btnBar.Controls.Add(btnCancel);

        layout.Controls.Add(btnBar, 0, 5);
        layout.SetColumnSpan(btnBar, 2);
        Controls.Add(layout);

        AcceptButton = btnSave;
        CancelButton = btnCancel;

        ThemeService.ApplyRtl(this);
        ThemeService.ApplyTheme(this);
    }

    private void Save()
    {
        CurrencyService.DisplayCurrency = cmbDisplayCurrency.SelectedItem?.ToString() ?? "USD";
        CurrencyService.SetRatePerUsd("EUR", numEur.Value);
        CurrencyService.SetRatePerUsd("SYP", numSyp.Value);
        CurrencyService.SetRatePerUsd("TRY", numTry.Value);
        _repo.SaveExchangeRatesFromService();

        DialogResult = DialogResult.OK;
        Close();
    }
}
