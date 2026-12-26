using EstateBoard.Data;
using EstateBoard.Models;
using EstateBoard.Services;

namespace EstateBoard.Forms;

public class UnitDetailForm : Form
{
    private readonly Unit _unit;
    private readonly EstateRepository _repo = new();

    private readonly TextBox txtUnitNumber = new() { Dock = DockStyle.Fill };
    private readonly ComboBox cmbStatus = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly ComboBox cmbUnitType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly NumericUpDown numRooms = new() { Minimum = 0, Maximum = 20, Width = 110 };
    private readonly NumericUpDown numArea = new() { Minimum = 1, Maximum = 10000, DecimalPlaces = 1, Width = 140 };
    private readonly ComboBox cmbCurrency = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
    private readonly NumericUpDown numPrice = new() { Minimum = 0, Maximum = 1000000000, DecimalPlaces = 2, ThousandsSeparator = true, Dock = DockStyle.Fill };
    private readonly NumericUpDown numDownPayment = new() { Minimum = 0, Maximum = 1000000000, DecimalPlaces = 2, ThousandsSeparator = true, Dock = DockStyle.Fill };
    private readonly DateTimePicker dtpSaleDate = new() { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Dock = DockStyle.Fill };
    private readonly TextBox txtBuyerName = new() { Dock = DockStyle.Fill };
    private readonly TextBox txtBuyerPhone = new() { Dock = DockStyle.Fill };
    private readonly TextBox txtNotes = new() { Dock = DockStyle.Fill, Multiline = true, Height = 54, ScrollBars = ScrollBars.Vertical };

    private readonly DataGridView dgvInstallments = new()
    {
        Dock = DockStyle.Fill,
        AutoGenerateColumns = false,
        AllowUserToAddRows = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        ReadOnly = true
    };

    private readonly Label lblCollectedSummary = new() { AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
    private readonly Label lblRemainingSummary = new() { AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
    private readonly ProgressBar prgCollection = new() { Dock = DockStyle.Bottom, Height = 8, Minimum = 0, Maximum = 100 };

    private static readonly string[] StatusKeys = { "Available", "Reserved", "Sold" };
    private static readonly string[] UnitTypeKeys = { "Apartment", "Duplex", "Penthouse", "Shop", "Office" };

    private List<Installment> _currentInstallments = new();

    public UnitDetailForm(Unit unit)
    {
        _unit = unit;
        Text = $"{LocalizationService.T("Unit.Title")} — {unit.UnitNumber}";
        Size = new Size(1040, 620);
        MinimumSize = new Size(900, 560);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);

        BuildLayout();
        PopulateFields();
        LoadInstallments();

        ThemeService.ApplyRtl(this);
        ThemeService.ApplyTheme(this);
    }

    private void BuildLayout()
    {
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 395,
            Padding = new Padding(14),
            SplitterWidth = 8
        };

        // --- Left Panel: Unit Details ---
        var leftContainer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18), AutoScroll = true };
        var formLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 14
        };
        formLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 138));
        formLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (int i = 0; i < 11; i++) formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 68));
        formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        formLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        AddRow(formLayout, 0, LocalizationService.T("Unit.UnitNumber"), txtUnitNumber);
        AddRow(formLayout, 1, LocalizationService.T("Unit.Status"), cmbStatus);
        AddRow(formLayout, 2, LocalizationService.T("Unit.Type"), cmbUnitType);
        AddRow(formLayout, 3, LocalizationService.T("Unit.Rooms"), numRooms);
        AddRow(formLayout, 4, LocalizationService.T("Unit.Area"), numArea);
        AddRow(formLayout, 5, LocalizationService.T("Unit.Currency"), cmbCurrency);
        AddRow(formLayout, 6, LocalizationService.T("Unit.Price"), numPrice);
        AddRow(formLayout, 7, LocalizationService.T("Unit.DownPayment"), numDownPayment);
        AddRow(formLayout, 8, LocalizationService.T("Unit.SaleDate"), dtpSaleDate);
        AddRow(formLayout, 9, LocalizationService.T("Unit.BuyerName"), txtBuyerName);
        AddRow(formLayout, 10, LocalizationService.T("Unit.BuyerPhone"), txtBuyerPhone);
        AddRow(formLayout, 11, LocalizationService.T("Unit.Notes"), txtNotes);

        var actionRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 6, 0, 0)
        };
        var btnSave = new Button { Text = LocalizationService.T("Unit.Save"), Width = 128, Height = 33, Tag = "primary" };
        var btnCancel = new Button { Text = LocalizationService.T("Unit.Cancel"), Width = 80, Height = 33, DialogResult = DialogResult.Cancel };
        var btnStatement = new Button { Text = LocalizationService.T("Unit.PrintStatement"), AutoSize = true, Height = 33, Tag = "success" };

        btnSave.Click += (_, _) => SaveUnit();
        btnStatement.Click += (_, _) => ExportClientStatement();

        actionRow.Controls.Add(btnSave);
        actionRow.Controls.Add(btnStatement);
        actionRow.Controls.Add(btnCancel);

        formLayout.Controls.Add(actionRow, 0, 12);
        formLayout.SetColumnSpan(actionRow, 2);

        var deleteRow = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 0) };
        var btnDeleteUnit = new Button { Text = LocalizationService.T("Unit.DeleteUnit"), AutoSize = true, Height = 30, Tag = "danger" };
        btnDeleteUnit.Click += (_, _) => DeleteCurrentUnit();
        deleteRow.Controls.Add(btnDeleteUnit);
        formLayout.Controls.Add(deleteRow, 0, 13);
        formLayout.SetColumnSpan(deleteRow, 2);

        leftContainer.Controls.Add(formLayout);
        split.Panel1.Controls.Add(leftContainer);

        numPrice.ValueChanged += (_, _) => UpdateFinancialBanner();
        numDownPayment.ValueChanged += (_, _) => UpdateFinancialBanner();
        cmbCurrency.SelectedIndexChanged += (_, _) => LoadInstallments();

        // --- Right Panel: Installments ---
        var rightPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };

        var summaryBanner = new Panel { Dock = DockStyle.Top, Height = 66, Padding = new Padding(14, 12, 14, 10), Tag = "alt" };
        var summaryFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Tag = "alt" };
        lblCollectedSummary.Tag = "success";
        lblRemainingSummary.Tag = "accent";
        lblRemainingSummary.Padding = new Padding(24, 0, 0, 0);
        summaryFlow.Controls.Add(lblCollectedSummary);
        summaryFlow.Controls.Add(lblRemainingSummary);
        summaryBanner.Controls.Add(summaryFlow);
        summaryBanner.Controls.Add(prgCollection);

        var topBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(0, 10, 0, 6), WrapContents = false };
        var btnGenPlan = new Button { Text = LocalizationService.T("Unit.GeneratePlan"), AutoSize = true, Height = 30, Tag = "primary" };
        var btnAddSingle = new Button { Text = LocalizationService.T("Unit.AddInst"), AutoSize = true, Height = 30 };
        var btnRecordPayment = new Button { Text = LocalizationService.T("Unit.RecordPayment"), AutoSize = true, Height = 30, Tag = "success" };
        var btnTogglePaid = new Button { Text = LocalizationService.T("Unit.TogglePaid"), AutoSize = true, Height = 30 };
        var btnDelInst = new Button { Text = LocalizationService.T("Unit.DeleteInst"), AutoSize = true, Height = 30, Tag = "danger" };

        btnGenPlan.Click += (_, _) => OpenPlanDialog(singleMode: false);
        btnAddSingle.Click += (_, _) => OpenPlanDialog(singleMode: true);
        btnRecordPayment.Click += (_, _) => RecordPaymentForSelected();
        btnTogglePaid.Click += (_, _) => ToggleSelectedInstallment();
        btnDelInst.Click += (_, _) => DeleteSelectedInstallment();

        topBar.Controls.AddRange(new Control[] { btnGenPlan, btnAddSingle, btnRecordPayment, btnTogglePaid, btnDelInst });

        SetupInstallmentGrid();

        rightPanel.Controls.Add(dgvInstallments);
        rightPanel.Controls.Add(topBar);
        rightPanel.Controls.Add(summaryBanner);
        split.Panel2.Controls.Add(rightPanel);

        Controls.Add(split);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
    }

    private void PopulateFields()
    {
        foreach (var st in StatusKeys) cmbStatus.Items.Add(LocalizationService.TranslateStatus(st));
        foreach (var ut in UnitTypeKeys) cmbUnitType.Items.Add(LocalizationService.TranslateUnitType(ut));
        cmbCurrency.Items.AddRange(CurrencyService.SupportedCurrencies);

        txtUnitNumber.Text = _unit.UnitNumber;
        cmbStatus.SelectedIndex = Math.Max(0, Array.IndexOf(StatusKeys, _unit.Status));
        cmbUnitType.SelectedIndex = Math.Max(0, Array.IndexOf(UnitTypeKeys, _unit.UnitType));
        numRooms.Value = Math.Clamp(_unit.Rooms, (int)numRooms.Minimum, (int)numRooms.Maximum);
        numArea.Value = Math.Clamp((decimal)_unit.AreaSqm, numArea.Minimum, numArea.Maximum);
        cmbCurrency.SelectedIndex = Math.Max(0, Array.IndexOf(CurrencyService.SupportedCurrencies, _unit.CurrencyCode));
        numPrice.Value = Math.Clamp(_unit.Price, numPrice.Minimum, numPrice.Maximum);
        numDownPayment.Value = Math.Clamp(_unit.DownPayment, numDownPayment.Minimum, numDownPayment.Maximum);
        txtBuyerName.Text = _unit.BuyerName;
        txtBuyerPhone.Text = _unit.BuyerPhone;
        txtNotes.Text = _unit.Notes;

        if (_unit.SaleDate.HasValue)
        {
            dtpSaleDate.Value = _unit.SaleDate.Value;
            dtpSaleDate.Checked = true;
        }
        else
        {
            dtpSaleDate.Value = DateTime.Today;
            dtpSaleDate.Checked = false;
        }
    }

    private static void AddRow(TableLayoutPanel panel, int row, string label, Control input)
    {
        panel.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        panel.Controls.Add(input, 1, row);
    }

    private void SetupInstallmentGrid()
    {
        dgvInstallments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "InstallmentNumber", HeaderText = LocalizationService.T("Installments.ColNum"), Width = 36 });
        dgvInstallments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "DueDate", HeaderText = LocalizationService.T("Installments.ColDueDate"), Width = 90, DefaultCellStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd" } });
        dgvInstallments.Columns.Add(new DataGridViewTextBoxColumn { Name = "colAmount", DataPropertyName = "Amount", HeaderText = LocalizationService.T("Statement.ColScheduled"), Width = 92 });
        dgvInstallments.Columns.Add(new DataGridViewTextBoxColumn { Name = "colPaidAmt", DataPropertyName = "EffectivePaidAmount", HeaderText = LocalizationService.T("Statement.ColPaidAmt"), Width = 92 });
        dgvInstallments.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStatus", HeaderText = LocalizationService.T("Installments.ColStatus"), Width = 78 });
        dgvInstallments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "PaymentMethod", HeaderText = LocalizationService.T("Statement.ColMethod"), Width = 88 });
        dgvInstallments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ReferenceNumber", HeaderText = LocalizationService.T("Statement.ColRef"), Width = 80 });
        dgvInstallments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Notes", HeaderText = LocalizationService.T("Installments.ColNotes"), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });

        dgvInstallments.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || dgvInstallments.Rows[e.RowIndex].DataBoundItem is not Installment inst) return;

            string curr = cmbCurrency.SelectedItem?.ToString() ?? _unit.CurrencyCode;
            string colName = dgvInstallments.Columns[e.ColumnIndex].Name;

            if (colName == "colAmount")
            {
                e.Value = CurrencyService.Format(inst.Amount, curr, includeDecimals: true);
                e.FormattingApplied = true;
            }
            else if (colName == "colPaidAmt")
            {
                e.Value = CurrencyService.Format(inst.EffectivePaidAmount, curr, includeDecimals: true);
                e.FormattingApplied = true;
            }
            else if (colName == "colStatus")
            {
                e.Value = inst.IsPaid
                    ? LocalizationService.T("Installments.StatusPaid")
                    : (inst.IsOverdue ? LocalizationService.T("Installments.StatusOverdue")
                    : (inst.IsPartiallyPaid ? LocalizationService.T("Payment.StatusPartial")
                    : LocalizationService.T("Installments.StatusPending")));
                e.FormattingApplied = true;
            }

            if (inst.IsOverdue)
                dgvInstallments.Rows[e.RowIndex].DefaultCellStyle.ForeColor = ThemeService.AccentDanger;
            else if (inst.IsPaid)
                dgvInstallments.Rows[e.RowIndex].DefaultCellStyle.ForeColor = ThemeService.AccentSuccess;
            else if (inst.IsPartiallyPaid)
                dgvInstallments.Rows[e.RowIndex].DefaultCellStyle.ForeColor = ThemeService.AccentPrimary;
        };

        dgvInstallments.CellDoubleClick += (_, _) => RecordPaymentForSelected();
    }

    private void LoadInstallments()
    {
        _currentInstallments = _repo.GetInstallmentsByUnit(_unit.Id);
        dgvInstallments.DataSource = null;
        dgvInstallments.DataSource = _currentInstallments;
        UpdateFinancialBanner();
    }

    private void UpdateFinancialBanner()
    {
        string curr = cmbCurrency.SelectedItem?.ToString() ?? _unit.CurrencyCode;
        decimal paidInstallments = _currentInstallments.Sum(i => i.EffectivePaidAmount);
        decimal totalCollected = numDownPayment.Value + paidInstallments;
        decimal remaining = Math.Max(0m, numPrice.Value - totalCollected);
        int pct = numPrice.Value > 0 ? (int)Math.Clamp(Math.Round((totalCollected / numPrice.Value) * 100m), 0, 100) : 0;

        lblCollectedSummary.Text = $"{LocalizationService.T("Unit.PaidLabel")}: {CurrencyService.Format(totalCollected, curr, true)} ({pct}%)";
        lblRemainingSummary.Text = $"{LocalizationService.T("Unit.RemainingLabel")}: {CurrencyService.Format(remaining, curr, true)}";
        prgCollection.Value = pct;
    }

    private void OpenPlanDialog(bool singleMode)
    {
        int nextNum = _currentInstallments.Count > 0 ? _currentInstallments.Max(i => i.InstallmentNumber) + 1 : 1;
        decimal unscheduled = Math.Max(0m, numPrice.Value - numDownPayment.Value - _currentInstallments.Sum(i => i.Amount));
        decimal suggested = singleMode ? (unscheduled > 0 ? Math.Round(unscheduled / 4m, 2) : 1000m) : (unscheduled > 0 ? unscheduled : 10000m);
        string curr = cmbCurrency.SelectedItem?.ToString() ?? _unit.CurrencyCode;

        using var dlg = new GeneratePlanForm(_unit.Id, nextNum, suggested, curr, singleMode);
        if (dlg.ShowDialog(this) == DialogResult.OK && dlg.GeneratedInstallments.Count > 0)
        {
            _repo.AddInstallmentsBatch(dlg.GeneratedInstallments);
            LoadInstallments();
        }
    }

    private void RecordPaymentForSelected()
    {
        if (dgvInstallments.CurrentRow?.DataBoundItem is not Installment inst) return;
        string curr = cmbCurrency.SelectedItem?.ToString() ?? _unit.CurrencyCode;

        using var dlg = new RecordPaymentForm(inst, curr);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _repo.RecordInstallmentPayment(inst.Id, dlg.PaymentAmount, dlg.PaymentMethod, dlg.ReferenceNumber, dlg.PaymentNotes);
            LoadInstallments();
        }
    }

    private void ToggleSelectedInstallment()
    {
        if (dgvInstallments.CurrentRow?.DataBoundItem is not Installment inst) return;
        _repo.ToggleInstallmentPaid(inst.Id, !inst.IsPaid);
        LoadInstallments();
    }

    private void DeleteSelectedInstallment()
    {
        if (dgvInstallments.CurrentRow?.DataBoundItem is not Installment inst) return;
        _repo.DeleteInstallment(inst.Id);
        LoadInstallments();
    }

    private void ExportClientStatement()
    {
        var building = _repo.GetBuildingById(_unit.BuildingId);
        var project = building != null ? _repo.GetProjectById(building.ProjectId) : null;

        using var sfd = new SaveFileDialog
        {
            FileName = $"Statement_{_unit.UnitNumber}_{DateTime.Now:yyyyMMdd}.pdf".Replace(" ", "_"),
            Filter = "PDF Document (*.pdf)|*.pdf"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        // Snapshot current unsaved numeric/text edits into a preview object for statement accuracy
        var snapshot = new Unit
        {
            Id = _unit.Id,
            BuildingId = _unit.BuildingId,
            Level = _unit.Level,
            UnitNumber = txtUnitNumber.Text.Trim(),
            Status = StatusKeys[Math.Max(0, cmbStatus.SelectedIndex)],
            UnitType = UnitTypeKeys[Math.Max(0, cmbUnitType.SelectedIndex)],
            Rooms = (int)numRooms.Value,
            AreaSqm = (double)numArea.Value,
            CurrencyCode = cmbCurrency.SelectedItem?.ToString() ?? _unit.CurrencyCode,
            Price = numPrice.Value,
            DownPayment = numDownPayment.Value,
            BuyerName = txtBuyerName.Text.Trim(),
            BuyerPhone = txtBuyerPhone.Text.Trim(),
            SaleDate = dtpSaleDate.Checked ? dtpSaleDate.Value.Date : _unit.SaleDate,
            Notes = txtNotes.Text.Trim()
        };

        ExportService.ExportUnitStatementToPdf(project, building, snapshot, _currentInstallments, sfd.FileName);
        MessageBox.Show(
            string.Format(LocalizationService.T("Msg.ExportSaved"), sfd.FileName),
            LocalizationService.T("Msg.ExportComplete"),
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void DeleteCurrentUnit()
    {
        string msg = string.Format(LocalizationService.T("Unit.DeleteConfirm"), _unit.UnitNumber);
        if (MessageBox.Show(msg, LocalizationService.T("Msg.ConfirmDelete"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        _repo.DeleteUnit(_unit.Id);
        DialogResult = DialogResult.OK;
        Close();
    }

    private void SaveUnit()
    {
        if (string.IsNullOrWhiteSpace(txtUnitNumber.Text))
        {
            MessageBox.Show(LocalizationService.T("Unit.ValidationUnitNumber"), LocalizationService.T("Msg.Validation"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtUnitNumber.Focus();
            return;
        }

        if (numDownPayment.Value > numPrice.Value && numPrice.Value > 0)
        {
            MessageBox.Show(LocalizationService.T("Unit.ValidationDownPayment"), LocalizationService.T("Msg.Validation"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            numDownPayment.Focus();
            return;
        }

        string selectedStatus = StatusKeys[Math.Max(0, cmbStatus.SelectedIndex)];
        if (selectedStatus == "Sold" && string.IsNullOrWhiteSpace(txtBuyerName.Text))
        {
            var confirm = MessageBox.Show(LocalizationService.T("Unit.ValidationBuyerWarn"), LocalizationService.T("Msg.Validation"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;
        }

        _unit.UnitNumber = txtUnitNumber.Text.Trim();
        _unit.Status = selectedStatus;
        _unit.UnitType = UnitTypeKeys[Math.Max(0, cmbUnitType.SelectedIndex)];
        _unit.Rooms = (int)numRooms.Value;
        _unit.AreaSqm = (double)numArea.Value;
        _unit.CurrencyCode = cmbCurrency.SelectedItem?.ToString() ?? "USD";
        _unit.Price = numPrice.Value;
        _unit.DownPayment = numDownPayment.Value;
        _unit.BuyerName = txtBuyerName.Text.Trim();
        _unit.BuyerPhone = txtBuyerPhone.Text.Trim();
        _unit.Notes = txtNotes.Text.Trim();
        _unit.SaleDate = dtpSaleDate.Checked
            ? dtpSaleDate.Value.Date
            : (selectedStatus == "Sold" ? (_unit.SaleDate ?? DateTime.Today) : null);

        _repo.UpdateUnit(_unit);
        DialogResult = DialogResult.OK;
        Close();
    }
}
