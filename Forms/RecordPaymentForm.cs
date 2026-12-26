using EstateBoard.Models;
using EstateBoard.Services;

namespace EstateBoard.Forms;

public class RecordPaymentForm : Form
{
    private readonly NumericUpDown numPayment = new() { Minimum = 0.01m, Maximum = 1000000000m, DecimalPlaces = 2, ThousandsSeparator = true, Width = 175 };
    private readonly ComboBox cmbMethod = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 175 };
    private readonly TextBox txtReference = new() { Dock = DockStyle.Fill };
    private readonly TextBox txtNotes = new() { Dock = DockStyle.Fill };

    public decimal PaymentAmount => numPayment.Value;
    public string PaymentMethod => cmbMethod.SelectedItem?.ToString() ?? "Cash";
    public string ReferenceNumber => txtReference.Text.Trim();
    public string PaymentNotes => txtNotes.Text.Trim();

    public RecordPaymentForm(Installment installment, string currencyCode)
    {
        Text = $"{LocalizationService.T("Payment.Title")} — #{installment.InstallmentNumber}";
        Size = new Size(440, 355);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);

        cmbMethod.Items.AddRange(new object[] { "Cash", "Bank Transfer", "Check", "Other" });
        cmbMethod.SelectedItem = string.IsNullOrWhiteSpace(installment.PaymentMethod) ? "Cash" : installment.PaymentMethod;
        if (cmbMethod.SelectedIndex < 0) cmbMethod.SelectedIndex = 0;

        decimal remaining = installment.RemainingAmount > 0 ? installment.RemainingAmount : installment.Amount;
        numPayment.Maximum = Math.Max(0.01m, remaining);
        numPayment.Value = Math.Clamp(remaining, numPayment.Minimum, numPayment.Maximum);
        txtReference.Text = installment.ReferenceNumber;
        txtNotes.Text = installment.Notes;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            ColumnCount = 2,
            RowCount = 8
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (int i = 0; i < 7; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label { Text = LocalizationService.T("Payment.Scheduled"), AutoSize = true, Anchor = AnchorStyles.Left, Tag = "muted" }, 0, 0);
        layout.Controls.Add(new Label { Text = CurrencyService.Format(installment.Amount, currencyCode, true), AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }, 1, 0);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Payment.AlreadyPaid"), AutoSize = true, Anchor = AnchorStyles.Left, Tag = "muted" }, 0, 1);
        layout.Controls.Add(new Label { Text = CurrencyService.Format(installment.EffectivePaidAmount, currencyCode, true), AutoSize = true, Anchor = AnchorStyles.Left, Tag = "success", Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }, 1, 1);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Payment.Remaining"), AutoSize = true, Anchor = AnchorStyles.Left, Tag = "muted" }, 0, 2);
        layout.Controls.Add(new Label { Text = CurrencyService.Format(remaining, currencyCode, true), AutoSize = true, Anchor = AnchorStyles.Left, Tag = "accent", Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }, 1, 2);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Payment.AmountNow"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
        layout.Controls.Add(numPayment, 1, 3);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Payment.Method"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 4);
        layout.Controls.Add(cmbMethod, 1, 4);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Payment.Reference"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 5);
        layout.Controls.Add(txtReference, 1, 5);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Payment.Notes"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 6);
        layout.Controls.Add(txtNotes, 1, 6);

        var btnBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 12, 0, 0) };
        var btnSave = new Button { Text = LocalizationService.T("Payment.Save"), Width = 135, Height = 34, Tag = "primary" };
        var btnCancel = new Button { Text = LocalizationService.T("Unit.Cancel"), Width = 85, Height = 34, DialogResult = DialogResult.Cancel };
        btnSave.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };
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
}
