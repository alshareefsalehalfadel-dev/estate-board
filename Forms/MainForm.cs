using EstateBoard.Controls;
using EstateBoard.Data;
using EstateBoard.Models;
using EstateBoard.Services;

namespace EstateBoard.Forms;

public class MainForm : Form
{
    private readonly EstateRepository _repo = new();

    private string _activeView = "board"; // "board", "installments", "clients", "activity"
    private bool _isInitializing;

    // Sidebar controls
    private Panel sidebarPanel = null!;
    private Label lblBrand = null!;
    private Label lblBrandSub = null!;
    private Label lblSecPortfolio = null!;
    private Label lblSecTools = null!;
    private Label lblSecPrefs = null!;
    private Button btnNavBoard = null!;
    private Button btnNavInstallments = null!;
    private Button btnNavClients = null!;
    private Button btnNavActivity = null!;
    private Button btnExportExcel = null!;
    private Button btnImportExcel = null!;
    private Button btnExportPdf = null!;
    private Button btnRates = null!;
    private Button btnBackup = null!;
    private Button btnRestore = null!;
    private Button btnToggleTheme = null!;
    private Button btnToggleLang = null!;

    // Header / Filter controls
    private Label lblProject = null!;
    private Label lblBuilding = null!;
    private Label lblStatus = null!;
    private Label lblFloor = null!;
    private readonly ComboBox cmbProjects = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
    private readonly ComboBox cmbBuildings = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly ComboBox cmbStatusFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 112 };
    private readonly ComboBox cmbFloorFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 112 };
    private readonly TextBox txtSearch = new() { Width = 215 };

    private Button btnAddProject = null!;
    private Button btnEditProject = null!;
    private Button btnDelProject = null!;
    private Button btnAddBuilding = null!;
    private Button btnEditBuilding = null!;
    private Button btnDelBuilding = null!;
    private Button btnAddUnit = null!;
    private Button btnAddFloor = null!;
    private Button btnBulkEdit = null!;

    // KPI Cards
    private readonly KpiCardControl kpiUnits = new();
    private readonly KpiCardControl kpiPortfolio = new();
    private readonly KpiCardControl kpiCollected = new();
    private readonly KpiCardControl kpiRemaining = new();
    private readonly KpiCardControl kpiOverdue = new();

    // Content Views
    private Panel contentHost = null!;
    private Panel boardViewPanel = null!;
    private Panel gridHost = null!;

    private Panel installmentsViewPanel = null!;
    private Label lblInstTitle = null!;
    private readonly ComboBox cmbInstFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 155 };
    private Button btnInstRecordPayment = null!;
    private Button btnInstTogglePaid = null!;
    private Button btnInstOpenUnit = null!;
    private DataGridView dgvAllInstallments = null!;

    private Panel clientsViewPanel = null!;
    private Label lblClientsTitle = null!;
    private Label lblPortfolioOverdueTitle = null!;
    private DataGridView dgvClients = null!;
    private DataGridView dgvPortfolioOverdue = null!;

    private Panel activityViewPanel = null!;
    private Label lblActivityTitle = null!;
    private DataGridView dgvActivity = null!;

    private List<Project> _projects = new();
    private List<Building> _buildings = new();
    private List<Unit> _currentUnits = new();
    private List<Installment> _currentInstallments = new();

    private static readonly string[] StatusFilterKeys = { "All", "Available", "Reserved", "Sold" };

    public MainForm()
    {
        _isInitializing = true;

        // Restore persisted user preferences & exchange rates
        ThemeService.IsDarkMode = _repo.GetSetting("Theme", "Light") == "Dark";
        ThemeService.IsRtl = _repo.GetSetting("Language", "EN") == "AR";
        _repo.LoadExchangeRatesIntoService();

        Size = new Size(1380, 840);
        MinimumSize = new Size(1100, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);
        KeyPreview = true;
        KeyDown += MainForm_KeyDown;

        TryLoadAppIcon();
        BuildLayout();
        ApplyLocalization();
        ApplyVisualState();

        int? lastProjectId = int.TryParse(_repo.GetSetting("LastProjectId"), out int pid) ? pid : null;
        int? lastBuildingId = int.TryParse(_repo.GetSetting("LastBuildingId"), out int bid) ? bid : null;

        _isInitializing = false;
        LoadProjects(lastProjectId, lastBuildingId);
    }

    private void TryLoadAppIcon()
    {
        try
        {
            string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "app.ico");
            if (File.Exists(icoPath))
            {
                Icon = new Icon(icoPath);
            }
        }
        catch
        {
            // Keep default icon if file cannot be loaded
        }
    }

    private void MainForm_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.F)
        {
            SwitchView("board");
            txtSearch.Focus();
            txtSearch.SelectAll();
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.N)
        {
            using var dlg = new AddProjectForm();
            if (dlg.ShowDialog(this) == DialogResult.OK) LoadProjects(dlg.CreatedProjectId);
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.E)
        {
            ExportCurrent("xlsx");
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.P)
        {
            ExportCurrent("pdf");
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.F5)
        {
            RefreshCurrentBuildingData();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Escape && (!string.IsNullOrEmpty(txtSearch.Text) || cmbStatusFilter.SelectedIndex != 0 || cmbFloorFilter.SelectedIndex != 0))
        {
            txtSearch.Clear();
            cmbStatusFilter.SelectedIndex = 0;
            cmbFloorFilter.SelectedIndex = 0;
            e.Handled = true;
        }
    }

    private void BuildLayout()
    {
        // --- Sidebar ---
        sidebarPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 250,
            Padding = new Padding(16, 20, 16, 16),
            Tag = "sidebar"
        };

        lblBrand = new Label
        {
            Dock = DockStyle.Top,
            Height = 36,
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            ForeColor = Color.White,
            TextAlign = ContentAlignment.MiddleLeft
        };
        lblBrandSub = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = Color.FromArgb(148, 163, 184),
            TextAlign = ContentAlignment.TopLeft
        };

        var sidebarStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0, 10, 0, 0),
            Tag = "sidebar"
        };

        lblSecPortfolio = CreateSidebarSectionLabel();
        btnNavBoard = CreateSidebarButton();
        btnNavInstallments = CreateSidebarButton();
        btnNavClients = CreateSidebarButton();
        btnNavActivity = CreateSidebarButton();

        lblSecTools = CreateSidebarSectionLabel();
        btnExportExcel = CreateSidebarButton();
        btnImportExcel = CreateSidebarButton();
        btnExportPdf = CreateSidebarButton();
        btnRates = CreateSidebarButton();
        btnBackup = CreateSidebarButton();
        btnRestore = CreateSidebarButton();

        lblSecPrefs = CreateSidebarSectionLabel();
        btnToggleTheme = CreateSidebarButton();
        btnToggleLang = CreateSidebarButton();

        btnNavBoard.Click += (_, _) => SwitchView("board");
        btnNavInstallments.Click += (_, _) => SwitchView("installments");
        btnNavClients.Click += (_, _) => SwitchView("clients");
        btnNavActivity.Click += (_, _) => SwitchView("activity");
        btnExportExcel.Click += (_, _) => ExportCurrent("xlsx");
        btnImportExcel.Click += (_, _) => ImportExcelToCurrentBuilding();
        btnExportPdf.Click += (_, _) => ExportCurrent("pdf");
        btnRates.Click += (_, _) => OpenExchangeRatesDialog();
        btnBackup.Click += (_, _) => BackupDatabase();
        btnRestore.Click += (_, _) => RestoreDatabase();
        btnToggleTheme.Click += (_, _) => ToggleTheme();
        btnToggleLang.Click += (_, _) => ToggleLanguage();

        sidebarStack.Controls.AddRange(new Control[]
        {
            lblSecPortfolio, btnNavBoard, btnNavInstallments, btnNavClients, btnNavActivity,
            lblSecTools, btnExportExcel, btnImportExcel, btnExportPdf, btnRates, btnBackup, btnRestore,
            lblSecPrefs, btnToggleTheme, btnToggleLang
        });

        sidebarPanel.Controls.Add(sidebarStack);
        sidebarPanel.Controls.Add(lblBrandSub);
        sidebarPanel.Controls.Add(lblBrand);

        // --- Main Right Workspace ---
        var workspace = new Panel { Dock = DockStyle.Fill, Tag = "window" };

        var headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 114,
            Padding = new Padding(20, 14, 20, 10)
        };

        var row1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false };
        lblProject = new Label { AutoSize = true, Padding = new Padding(0, 7, 6, 0), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        lblBuilding = new Label { AutoSize = true, Padding = new Padding(20, 7, 6, 0), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };

        btnAddProject = new Button { AutoSize = true, Height = 32, Margin = new Padding(6, 2, 4, 2), Padding = new Padding(8, 0, 8, 0), Tag = "primary" };
        btnEditProject = new Button { AutoSize = true, Height = 32, Margin = new Padding(4, 2, 4, 2), Padding = new Padding(8, 0, 8, 0) };
        btnDelProject = new Button { AutoSize = true, Height = 32, Margin = new Padding(4, 2, 4, 2), Padding = new Padding(8, 0, 8, 0), Tag = "danger" };
        btnAddBuilding = new Button { AutoSize = true, Height = 32, Margin = new Padding(6, 2, 4, 2), Padding = new Padding(8, 0, 8, 0), Tag = "primary" };
        btnEditBuilding = new Button { AutoSize = true, Height = 32, Margin = new Padding(4, 2, 4, 2), Padding = new Padding(8, 0, 8, 0) };
        btnDelBuilding = new Button { AutoSize = true, Height = 32, Margin = new Padding(4, 2, 4, 2), Padding = new Padding(8, 0, 8, 0), Tag = "danger" };

        row1.Controls.AddRange(new Control[]
        {
            lblProject, cmbProjects, btnAddProject, btnEditProject, btnDelProject,
            lblBuilding, cmbBuildings, btnAddBuilding, btnEditBuilding, btnDelBuilding
        });

        var row2 = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, WrapContents = false, Padding = new Padding(0, 6, 0, 0) };
        lblStatus = new Label { AutoSize = true, Padding = new Padding(16, 6, 6, 0), Font = new Font("Segoe UI", 9.25f, FontStyle.Bold) };
        lblFloor = new Label { AutoSize = true, Padding = new Padding(14, 6, 6, 0), Font = new Font("Segoe UI", 9.25f, FontStyle.Bold) };

        btnAddUnit = new Button { AutoSize = true, Height = 31, Margin = new Padding(16, 1, 5, 1), Padding = new Padding(8, 0, 8, 0), Tag = "success" };
        btnAddFloor = new Button { AutoSize = true, Height = 31, Margin = new Padding(5, 1, 5, 1), Padding = new Padding(8, 0, 8, 0) };
        btnBulkEdit = new Button { AutoSize = true, Height = 31, Margin = new Padding(5, 1, 5, 1), Padding = new Padding(8, 0, 8, 0) };

        row2.Controls.AddRange(new Control[]
        {
            txtSearch, lblStatus, cmbStatusFilter, lblFloor, cmbFloorFilter,
            btnAddUnit, btnAddFloor, btnBulkEdit
        });

        headerPanel.Controls.Add(row2);
        headerPanel.Controls.Add(row1);

        // --- KPI Strip ---
        var kpiStrip = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 124,
            ColumnCount = 5,
            RowCount = 1,
            Padding = new Padding(14, 10, 14, 6),
            Tag = "window"
        };
        for (int i = 0; i < 5; i++) kpiStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
        kpiStrip.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        kpiUnits.Dock = DockStyle.Fill;
        kpiPortfolio.Dock = DockStyle.Fill;
        kpiCollected.Dock = DockStyle.Fill;
        kpiRemaining.Dock = DockStyle.Fill;
        kpiOverdue.Dock = DockStyle.Fill;

        kpiStrip.Controls.Add(kpiUnits, 0, 0);
        kpiStrip.Controls.Add(kpiPortfolio, 1, 0);
        kpiStrip.Controls.Add(kpiCollected, 2, 0);
        kpiStrip.Controls.Add(kpiRemaining, 3, 0);
        kpiStrip.Controls.Add(kpiOverdue, 4, 0);

        // --- Content Host ---
        contentHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 4, 12, 12), Tag = "window" };

        // View 1: Elevation Board
        boardViewPanel = new Panel { Dock = DockStyle.Fill, Tag = "window" };
        gridHost = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Tag = "window" };
        boardViewPanel.Controls.Add(gridHost);

        // View 2: Building Installments
        installmentsViewPanel = new Panel { Dock = DockStyle.Fill, Visible = false, Padding = new Padding(12) };
        var instHeader = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false, Padding = new Padding(0, 4, 0, 6) };
        lblInstTitle = new Label { AutoSize = true, Font = new Font("Segoe UI", 11.5f, FontStyle.Bold), Padding = new Padding(0, 5, 16, 0) };
        btnInstRecordPayment = new Button { AutoSize = true, Height = 30, Tag = "success" };
        btnInstTogglePaid = new Button { AutoSize = true, Height = 30 };
        btnInstOpenUnit = new Button { AutoSize = true, Height = 30, Tag = "primary" };

        btnInstRecordPayment.Click += (_, _) => RecordPaymentFromBuildingInstallment();
        btnInstTogglePaid.Click += (_, _) => ToggleSelectedBuildingInstallment();
        btnInstOpenUnit.Click += (_, _) => OpenUnitFromSelectedInstallment();
        cmbInstFilter.SelectedIndexChanged += (_, _) => RenderInstallmentsView();

        instHeader.Controls.AddRange(new Control[] { lblInstTitle, cmbInstFilter, btnInstRecordPayment, btnInstTogglePaid, btnInstOpenUnit });

        dgvAllInstallments = CreateStandardGrid();
        dgvAllInstallments.CellDoubleClick += (_, _) => OpenUnitFromSelectedInstallment();
        dgvAllInstallments.CellFormatting += DgvAllInstallments_CellFormatting;

        installmentsViewPanel.Controls.Add(dgvAllInstallments);
        installmentsViewPanel.Controls.Add(instHeader);

        // View 3: Clients & Portfolio-Wide Overdue
        clientsViewPanel = new Panel { Dock = DockStyle.Fill, Visible = false, Padding = new Padding(10), Tag = "window" };
        var clientsSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 285, SplitterWidth = 8 };

        var topClientsPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
        lblClientsTitle = new Label { Dock = DockStyle.Top, Height = 32, Font = new Font("Segoe UI", 11f, FontStyle.Bold) };
        dgvClients = CreateStandardGrid();
        dgvClients.CellFormatting += DgvClients_CellFormatting;
        topClientsPanel.Controls.Add(dgvClients);
        topClientsPanel.Controls.Add(lblClientsTitle);

        var bottomOverduePanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
        lblPortfolioOverdueTitle = new Label { Dock = DockStyle.Top, Height = 32, Font = new Font("Segoe UI", 11f, FontStyle.Bold), Tag = "danger" };
        dgvPortfolioOverdue = CreateStandardGrid();
        dgvPortfolioOverdue.CellFormatting += DgvPortfolioOverdue_CellFormatting;
        dgvPortfolioOverdue.CellDoubleClick += (_, _) => OpenUnitFromPortfolioOverdue();
        bottomOverduePanel.Controls.Add(dgvPortfolioOverdue);
        bottomOverduePanel.Controls.Add(lblPortfolioOverdueTitle);

        clientsSplit.Panel1.Controls.Add(topClientsPanel);
        clientsSplit.Panel2.Controls.Add(bottomOverduePanel);
        clientsViewPanel.Controls.Add(clientsSplit);

        // View 4: Activity Audit Log
        activityViewPanel = new Panel { Dock = DockStyle.Fill, Visible = false, Padding = new Padding(12) };
        lblActivityTitle = new Label { Dock = DockStyle.Top, Height = 34, Font = new Font("Segoe UI", 11.5f, FontStyle.Bold) };
        dgvActivity = CreateStandardGrid();
        activityViewPanel.Controls.Add(dgvActivity);
        activityViewPanel.Controls.Add(lblActivityTitle);

        contentHost.Controls.Add(boardViewPanel);
        contentHost.Controls.Add(installmentsViewPanel);
        contentHost.Controls.Add(clientsViewPanel);
        contentHost.Controls.Add(activityViewPanel);

        workspace.Controls.Add(contentHost);
        workspace.Controls.Add(kpiStrip);
        workspace.Controls.Add(headerPanel);

        Controls.Add(workspace);
        Controls.Add(sidebarPanel);

        // Wire Portfolio & Building events
        cmbProjects.SelectedIndexChanged += (_, _) =>
        {
            if (_isInitializing) return;
            if (cmbProjects.SelectedItem is Project p) _repo.SetSetting("LastProjectId", p.Id.ToString());
            LoadBuildings();
        };
        cmbBuildings.SelectedIndexChanged += (_, _) =>
        {
            if (_isInitializing) return;
            if (cmbBuildings.SelectedItem is Building b) _repo.SetSetting("LastBuildingId", b.Id.ToString());
            PopulateFloorFilter();
            RefreshCurrentBuildingData();
        };
        cmbStatusFilter.SelectedIndexChanged += (_, _) => { if (!_isInitializing) RenderBuildingGrid(); };
        cmbFloorFilter.SelectedIndexChanged += (_, _) => { if (!_isInitializing) RenderBuildingGrid(); };
        txtSearch.TextChanged += (_, _) => { if (!_isInitializing) RenderBuildingGrid(); };

        btnAddProject.Click += (_, _) =>
        {
            using var dlg = new AddProjectForm();
            if (dlg.ShowDialog(this) == DialogResult.OK) LoadProjects(dlg.CreatedProjectId);
        };
        btnEditProject.Click += (_, _) =>
        {
            if (cmbProjects.SelectedItem is not Project p) return;
            using var dlg = new AddProjectForm(p);
            if (dlg.ShowDialog(this) == DialogResult.OK) LoadProjects(p.Id, (cmbBuildings.SelectedItem as Building)?.Id);
        };
        btnDelProject.Click += (_, _) => DeleteCurrentProject();

        btnAddBuilding.Click += (_, _) =>
        {
            if (cmbProjects.SelectedItem is not Project p) return;
            using var dlg = new AddBuildingForm(p.Id);
            if (dlg.ShowDialog(this) == DialogResult.OK) LoadBuildings(dlg.CreatedBuildingId);
        };
        btnEditBuilding.Click += (_, _) =>
        {
            if (cmbProjects.SelectedItem is not Project p || cmbBuildings.SelectedItem is not Building b) return;
            using var dlg = new AddBuildingForm(p.Id, b);
            if (dlg.ShowDialog(this) == DialogResult.OK) LoadBuildings(b.Id);
        };
        btnDelBuilding.Click += (_, _) => DeleteCurrentBuilding();

        btnAddUnit.Click += (_, _) => AddSingleUnitToCurrentBuilding();
        btnAddFloor.Click += (_, _) => AppendFloorToCurrentBuilding();
        btnBulkEdit.Click += (_, _) => OpenBulkUpdateDialog();
    }

    private static DataGridView CreateStandardGrid() => new()
    {
        Dock = DockStyle.Fill,
        AutoGenerateColumns = false,
        AllowUserToAddRows = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        ReadOnly = true
    };

    private static Label CreateSidebarSectionLabel() => new()
    {
        Width = 212,
        Height = 26,
        Font = new Font("Segoe UI", 8f, FontStyle.Bold),
        ForeColor = Color.FromArgb(100, 116, 139),
        Padding = new Padding(8, 8, 8, 0),
        Margin = new Padding(0, 12, 0, 4)
    };

    private static Button CreateSidebarButton() => new()
    {
        Width = 212,
        Height = 38,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(12, 0, 12, 0),
        Margin = new Padding(0, 4, 0, 4),
        Tag = "sidebar"
    };

    private void ApplyLocalization()
    {
        Text = LocalizationService.T("App.Title");
        lblBrand.Text = LocalizationService.T("App.Brand");
        lblBrandSub.Text = LocalizationService.T("App.Subtitle");

        lblSecPortfolio.Text = LocalizationService.T("Section.Projects");
        lblSecTools.Text = LocalizationService.T("Section.Tools");
        lblSecPrefs.Text = LocalizationService.T("Section.Appearance");

        btnNavBoard.Text = "▦  " + LocalizationService.T("Nav.Board");
        btnNavInstallments.Text = "▤  " + LocalizationService.T("Nav.Installments");
        btnNavClients.Text = "◎  " + LocalizationService.T("Nav.Clients");
        btnNavActivity.Text = "☰  " + LocalizationService.T("Nav.Activity");

        btnExportExcel.Text = "⤓  " + LocalizationService.T("Nav.ExportExcel");
        btnImportExcel.Text = "⤒  " + LocalizationService.T("Nav.ImportExcel");
        btnExportPdf.Text = "⤓  " + LocalizationService.T("Nav.ExportPdf");
        btnRates.Text = "⇄  " + LocalizationService.T("Nav.Rates");
        btnBackup.Text = "⛁  " + LocalizationService.T("Nav.Backup");
        btnRestore.Text = "↺  " + LocalizationService.T("Nav.Restore");
        btnToggleTheme.Text = ThemeService.IsDarkMode ? "☀  " + LocalizationService.T("Nav.ThemeLight") : "☾  " + LocalizationService.T("Nav.ThemeDark");
        btnToggleLang.Text = "🌐  " + LocalizationService.T("Nav.LangSwitch");

        lblProject.Text = LocalizationService.T("Toolbar.Project");
        lblBuilding.Text = LocalizationService.T("Toolbar.Building");
        lblStatus.Text = LocalizationService.T("Toolbar.Status");
        lblFloor.Text = LocalizationService.T("Toolbar.Floor");
        txtSearch.PlaceholderText = LocalizationService.T("Toolbar.SearchPlaceholder");

        btnAddProject.Text = LocalizationService.T("Toolbar.NewProject");
        btnEditProject.Text = LocalizationService.T("Toolbar.EditProject");
        btnDelProject.Text = LocalizationService.T("Toolbar.DeleteProject");
        btnAddBuilding.Text = LocalizationService.T("Toolbar.NewBuilding");
        btnEditBuilding.Text = LocalizationService.T("Toolbar.EditBuilding");
        btnDelBuilding.Text = LocalizationService.T("Toolbar.DeleteBuilding");
        btnAddUnit.Text = LocalizationService.T("Toolbar.AddUnit");
        btnAddFloor.Text = LocalizationService.T("Toolbar.AddFloor");
        btnBulkEdit.Text = LocalizationService.T("Toolbar.BulkEdit");

        lblInstTitle.Text = LocalizationService.T("Installments.Title");
        btnInstRecordPayment.Text = LocalizationService.T("Unit.RecordPayment");
        btnInstTogglePaid.Text = LocalizationService.T("Installments.MarkPaid");
        btnInstOpenUnit.Text = LocalizationService.T("Installments.OpenUnit");

        lblClientsTitle.Text = LocalizationService.T("Clients.Title");
        lblPortfolioOverdueTitle.Text = LocalizationService.T("Clients.OverdueTitle");
        lblActivityTitle.Text = LocalizationService.T("Activity.Title");

        int statusIdx = Math.Max(0, cmbStatusFilter.SelectedIndex);
        bool prevInit = _isInitializing;
        _isInitializing = true;
        cmbStatusFilter.Items.Clear();
        foreach (var key in StatusFilterKeys) cmbStatusFilter.Items.Add(LocalizationService.TranslateStatus(key));
        cmbStatusFilter.SelectedIndex = Math.Min(statusIdx, cmbStatusFilter.Items.Count - 1);

        int instIdx = Math.Max(0, cmbInstFilter.SelectedIndex);
        cmbInstFilter.Items.Clear();
        cmbInstFilter.Items.AddRange(new object[]
        {
            LocalizationService.T("Installments.FilterAll"),
            LocalizationService.T("Installments.FilterUnpaid"),
            LocalizationService.T("Installments.FilterOverdue"),
            LocalizationService.T("Installments.FilterPaid")
        });
        cmbInstFilter.SelectedIndex = Math.Min(instIdx, cmbInstFilter.Items.Count - 1);

        SetupAllGridColumns();
        PopulateFloorFilter();
        _isInitializing = prevInit;

        var align = ThemeService.IsRtl ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft;
        foreach (var b in new[] { btnNavBoard, btnNavInstallments, btnNavClients, btnNavActivity, btnExportExcel, btnImportExcel, btnExportPdf, btnRates, btnBackup, btnRestore, btnToggleTheme, btnToggleLang })
            b.TextAlign = align;
        lblBrand.TextAlign = align;
        lblBrandSub.TextAlign = ThemeService.IsRtl ? ContentAlignment.TopRight : ContentAlignment.TopLeft;
    }

    private void SetupAllGridColumns()
    {
        dgvAllInstallments.Columns.Clear();
        dgvAllInstallments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "UnitNumber", HeaderText = LocalizationService.T("Installments.ColUnit"), Width = 84 });
        dgvAllInstallments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "BuyerName", HeaderText = LocalizationService.T("Installments.ColBuyer"), Width = 160 });
        dgvAllInstallments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "InstallmentNumber", HeaderText = LocalizationService.T("Installments.ColNum"), Width = 40 });
        dgvAllInstallments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "DueDate", HeaderText = LocalizationService.T("Installments.ColDueDate"), Width = 98, DefaultCellStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd" } });
        dgvAllInstallments.Columns.Add(new DataGridViewTextBoxColumn { Name = "colAmt", DataPropertyName = "Amount", HeaderText = LocalizationService.T("Statement.ColScheduled"), Width = 100 });
        dgvAllInstallments.Columns.Add(new DataGridViewTextBoxColumn { Name = "colPaidAmt", DataPropertyName = "EffectivePaidAmount", HeaderText = LocalizationService.T("Statement.ColPaidAmt"), Width = 100 });
        dgvAllInstallments.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStatus", HeaderText = LocalizationService.T("Installments.ColStatus"), Width = 92 });
        dgvAllInstallments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "PaymentMethod", HeaderText = LocalizationService.T("Statement.ColMethod"), Width = 96 });
        dgvAllInstallments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ReferenceNumber", HeaderText = LocalizationService.T("Statement.ColRef"), Width = 88 });
        dgvAllInstallments.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Notes", HeaderText = LocalizationService.T("Installments.ColNotes"), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });

        dgvClients.Columns.Clear();
        dgvClients.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "BuyerName", HeaderText = LocalizationService.T("Installments.ColBuyer"), Width = 185 });
        dgvClients.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "BuyerPhone", HeaderText = LocalizationService.T("Installments.ColPhone"), Width = 140 });
        dgvClients.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "UnitsCount", HeaderText = LocalizationService.T("Clients.ColUnits"), Width = 68 });
        dgvClients.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "UnitsList", HeaderText = LocalizationService.T("Clients.ColUnitsList"), Width = 175 });
        dgvClients.Columns.Add(new DataGridViewTextBoxColumn { Name = "colTotal", DataPropertyName = "TotalValueDisplay", HeaderText = LocalizationService.T("Clients.ColTotal"), Width = 125 });
        dgvClients.Columns.Add(new DataGridViewTextBoxColumn { Name = "colCol", DataPropertyName = "TotalCollectedDisplay", HeaderText = LocalizationService.T("Clients.ColCollected"), Width = 125 });
        dgvClients.Columns.Add(new DataGridViewTextBoxColumn { Name = "colBal", DataPropertyName = "RemainingBalanceDisplay", HeaderText = LocalizationService.T("Clients.ColBalance"), Width = 125 });
        dgvClients.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "OverdueCount", HeaderText = LocalizationService.T("Clients.ColOverdue"), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });

        dgvPortfolioOverdue.Columns.Clear();
        dgvPortfolioOverdue.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ProjectName", HeaderText = LocalizationService.T("Toolbar.Project").TrimEnd(':'), Width = 155 });
        dgvPortfolioOverdue.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "BuildingName", HeaderText = LocalizationService.T("Toolbar.Building").TrimEnd(':'), Width = 115 });
        dgvPortfolioOverdue.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "UnitNumber", HeaderText = LocalizationService.T("Installments.ColUnit"), Width = 80 });
        dgvPortfolioOverdue.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "BuyerName", HeaderText = LocalizationService.T("Installments.ColBuyer"), Width = 160 });
        dgvPortfolioOverdue.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "BuyerPhone", HeaderText = LocalizationService.T("Installments.ColPhone"), Width = 135 });
        dgvPortfolioOverdue.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "DueDate", HeaderText = LocalizationService.T("Installments.ColDueDate"), Width = 98, DefaultCellStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd" } });
        dgvPortfolioOverdue.Columns.Add(new DataGridViewTextBoxColumn { Name = "colOverdueRem", DataPropertyName = "RemainingAmount", HeaderText = LocalizationService.T("Clients.ColBalance"), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });

        dgvActivity.Columns.Clear();
        dgvActivity.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Timestamp", HeaderText = LocalizationService.T("Activity.ColTime"), Width = 155, DefaultCellStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd HH:mm" } });
        dgvActivity.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "ActionType", HeaderText = LocalizationService.T("Activity.ColAction"), Width = 140 });
        dgvActivity.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "EntityName", HeaderText = LocalizationService.T("Activity.ColEntity"), Width = 165 });
        dgvActivity.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Details", HeaderText = LocalizationService.T("Activity.ColDetails"), AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
    }

    private void SwitchView(string view)
    {
        _activeView = view;
        boardViewPanel.Visible = view == "board";
        installmentsViewPanel.Visible = view == "installments";
        clientsViewPanel.Visible = view == "clients";
        activityViewPanel.Visible = view == "activity";

        ThemeService.StyleButton(btnNavBoard, view == "board" ? "sidebar-active" : "sidebar");
        ThemeService.StyleButton(btnNavInstallments, view == "installments" ? "sidebar-active" : "sidebar");
        ThemeService.StyleButton(btnNavClients, view == "clients" ? "sidebar-active" : "sidebar");
        ThemeService.StyleButton(btnNavActivity, view == "activity" ? "sidebar-active" : "sidebar");

        if (view == "installments") RenderInstallmentsView();
        else if (view == "clients") RenderClientsView();
        else if (view == "activity") RenderActivityView();
        else RenderBuildingGrid();
    }

    private void LoadProjects(int? selectProjectId = null, int? selectBuildingId = null)
    {
        _isInitializing = true;
        _projects = _repo.GetAllProjects();
        cmbProjects.DataSource = null;
        cmbProjects.DisplayMember = nameof(Project.Name);
        cmbProjects.DataSource = _projects;

        if (selectProjectId.HasValue)
        {
            var match = _projects.FirstOrDefault(p => p.Id == selectProjectId.Value);
            if (match != null) cmbProjects.SelectedItem = match;
        }
        _isInitializing = false;

        LoadBuildings(selectBuildingId);
    }

    private void LoadBuildings(int? selectBuildingId = null)
    {
        _isInitializing = true;
        if (cmbProjects.SelectedItem is not Project project)
        {
            _buildings = new();
            cmbBuildings.DataSource = null;
            _isInitializing = false;
            RefreshCurrentBuildingData();
            return;
        }

        _buildings = _repo.GetBuildingsByProject(project.Id);
        cmbBuildings.DataSource = null;
        cmbBuildings.DisplayMember = nameof(Building.Name);
        cmbBuildings.DataSource = _buildings;

        if (selectBuildingId.HasValue)
        {
            var match = _buildings.FirstOrDefault(b => b.Id == selectBuildingId.Value);
            if (match != null) cmbBuildings.SelectedItem = match;
        }

        PopulateFloorFilter();
        _isInitializing = false;
        RefreshCurrentBuildingData();
    }

    private void PopulateFloorFilter()
    {
        int prevIndex = cmbFloorFilter.SelectedIndex;
        cmbFloorFilter.Items.Clear();
        cmbFloorFilter.Items.Add(LocalizationService.T("Toolbar.AllFloors"));

        if (cmbBuildings.SelectedItem is Building b)
        {
            for (int lvl = b.NumberOfLevels; lvl >= 1; lvl--)
                cmbFloorFilter.Items.Add($"{LocalizationService.T("Board.Floor")} {lvl}");
        }

        cmbFloorFilter.SelectedIndex = (prevIndex >= 0 && prevIndex < cmbFloorFilter.Items.Count) ? prevIndex : 0;
    }

    private void RefreshCurrentBuildingData()
    {
        if (cmbBuildings.SelectedItem is not Building building)
        {
            _currentUnits = new();
            _currentInstallments = new();
            UpdateKpiCards(new BuildingStats { PrimaryCurrency = CurrencyService.DisplayCurrency });
            RenderBuildingGrid();
            RenderInstallmentsView();
            return;
        }

        _currentUnits = _repo.GetUnitsByBuilding(building.Id);
        _currentInstallments = _repo.GetInstallmentsByBuilding(building.Id);
        var stats = _repo.GetBuildingStats(building.Id);

        UpdateKpiCards(stats);
        if (_activeView == "board") RenderBuildingGrid();
        else if (_activeView == "installments") RenderInstallmentsView();
        else if (_activeView == "clients") RenderClientsView();
        else if (_activeView == "activity") RenderActivityView();
    }

    private void UpdateKpiCards(BuildingStats stats)
    {
        string curr = stats.PrimaryCurrency;
        string breakdown = $"{LocalizationService.T("Status.Available")}: {stats.AvailableCount}  •  {LocalizationService.T("Status.Reserved")}: {stats.ReservedCount}  •  {LocalizationService.T("Status.Sold")}: {stats.SoldCount}";

        kpiUnits.SetData(
            LocalizationService.T("Kpi.Units"),
            $"{stats.TotalUnits}  ({stats.OccupancyPercent:0}%)",
            breakdown,
            ThemeService.AccentPrimary,
            stats.OccupancyPercent);

        kpiPortfolio.SetData(
            $"{LocalizationService.T("Kpi.PortfolioValue")} ({curr})",
            CurrencyService.Format(stats.TotalPortfolioValue, curr),
            $"{LocalizationService.T("Kpi.Occupancy")}: {stats.OccupancyPercent:0.0}%",
            Color.FromArgb(99, 102, 241));

        double collectedPct = stats.TotalPortfolioValue > 0
            ? (double)(stats.TotalCollected / stats.TotalPortfolioValue) * 100.0
            : 0.0;

        kpiCollected.SetData(
            LocalizationService.T("Kpi.Collected"),
            CurrencyService.Format(stats.TotalCollected, curr),
            $"{collectedPct:0.0}%",
            ThemeService.AccentSuccess,
            collectedPct);

        kpiRemaining.SetData(
            LocalizationService.T("Kpi.Receivables"),
            CurrencyService.Format(stats.RemainingReceivables, curr),
            $"{stats.SoldCount + stats.ReservedCount} / {stats.TotalUnits}",
            ThemeService.AccentWarning);

        kpiOverdue.SetData(
            LocalizationService.T("Kpi.Overdue"),
            stats.OverdueInstallmentsCount.ToString(),
            stats.OverdueInstallmentsCount > 0
                ? CurrencyService.Format(stats.OverdueAmount, curr)
                : LocalizationService.T("Kpi.NoOverdue"),
            stats.OverdueInstallmentsCount > 0 ? ThemeService.AccentDanger : ThemeService.AccentSuccess);
    }

    private void RenderBuildingGrid()
    {
        gridHost.SuspendLayout();
        gridHost.Controls.Clear();

        if (cmbBuildings.SelectedItem is not Building building)
        {
            ShowEmptyState(LocalizationService.T("Board.NoBuildings"), "");
            gridHost.ResumeLayout();
            return;
        }

        string statusKey = StatusFilterKeys[Math.Clamp(cmbStatusFilter.SelectedIndex, 0, StatusFilterKeys.Length - 1)];
        string search = txtSearch.Text.Trim();
        int? selectedFloor = null;
        if (cmbFloorFilter.SelectedIndex > 0)
        {
            selectedFloor = building.NumberOfLevels - (cmbFloorFilter.SelectedIndex - 1);
        }

        var filtered = _currentUnits.Where(u =>
        {
            if (statusKey != "All" && !u.Status.Equals(statusKey, StringComparison.OrdinalIgnoreCase))
                return false;
            if (selectedFloor.HasValue && u.Level != selectedFloor.Value)
                return false;
            if (!string.IsNullOrEmpty(search))
            {
                bool match = u.UnitNumber.Contains(search, StringComparison.OrdinalIgnoreCase)
                             || u.BuyerName.Contains(search, StringComparison.OrdinalIgnoreCase)
                             || u.BuyerPhone.Contains(search, StringComparison.OrdinalIgnoreCase)
                             || u.UnitType.Contains(search, StringComparison.OrdinalIgnoreCase);
                if (!match) return false;
            }
            return true;
        }).ToList();

        if (filtered.Count == 0)
        {
            ShowEmptyState(LocalizationService.T("Board.EmptyTitle"), LocalizationService.T("Board.EmptyHint"));
            gridHost.ResumeLayout();
            return;
        }

        int maxLevel = Math.Max(building.NumberOfLevels, _currentUnits.Select(u => u.Level).DefaultIfEmpty(1).Max());
        var levelsToShow = selectedFloor.HasValue
            ? new List<int> { selectedFloor.Value }
            : Enumerable.Range(1, maxLevel).Reverse().ToList();

        int maxCols = Math.Max(1, Math.Max(building.UnitsPerLevel, _currentUnits.GroupBy(u => u.Level).Select(g => g.Count()).DefaultIfEmpty(1).Max()));

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = maxCols + 1,
            RowCount = levelsToShow.Count,
            Tag = "window",
            Padding = new Padding(0, 0, 8, 12)
        };

        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        for (int c = 0; c < maxCols; c++)
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / maxCols));

        for (int r = 0; r < levelsToShow.Count; r++)
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 158));

        for (int rowIdx = 0; rowIdx < levelsToShow.Count; rowIdx++)
        {
            int level = levelsToShow[rowIdx];
            var lvlLabel = new Label
            {
                Text = $"{LocalizationService.T("Board.Floor")}\n{level}",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ThemeService.TextSecondary,
                Tag = "muted"
            };
            table.Controls.Add(lvlLabel, 0, rowIdx);

            var levelUnits = _currentUnits.Where(u => u.Level == level).OrderBy(u => u.Id).ToList();
            for (int colIdx = 0; colIdx < levelUnits.Count && colIdx < maxCols; colIdx++)
            {
                var unit = levelUnits[colIdx];
                if (!filtered.Any(f => f.Id == unit.Id)) continue;

                var card = new UnitCardControl(unit) { Dock = DockStyle.Fill };
                card.UnitClicked += (_, clickedUnit) => OpenUnitDialog(clickedUnit);
                table.Controls.Add(card, colIdx + 1, rowIdx);
            }
        }

        gridHost.Controls.Add(table);
        gridHost.ResumeLayout();
    }

    private void ShowEmptyState(string title, string subtitle)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Tag = "window" };
        var lbl1 = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 42,
            TextAlign = ContentAlignment.BottomCenter,
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            ForeColor = ThemeService.TextSecondary,
            Padding = new Padding(0, 40, 0, 0)
        };
        var lbl2 = new Label
        {
            Text = subtitle,
            Dock = DockStyle.Top,
            Height = 32,
            TextAlign = ContentAlignment.TopCenter,
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = ThemeService.TextSecondary
        };
        panel.Controls.Add(lbl2);
        panel.Controls.Add(lbl1);
        gridHost.Controls.Add(panel);
    }

    private void RenderInstallmentsView()
    {
        int filterIdx = Math.Max(0, cmbInstFilter.SelectedIndex);
        var list = filterIdx switch
        {
            1 => _currentInstallments.Where(i => !i.IsPaid).ToList(),
            2 => _currentInstallments.Where(i => i.IsOverdue).ToList(),
            3 => _currentInstallments.Where(i => i.IsPaid).ToList(),
            _ => _currentInstallments
        };

        dgvAllInstallments.DataSource = null;
        dgvAllInstallments.DataSource = list;
    }

    private void RenderClientsView()
    {
        dgvClients.DataSource = null;
        dgvClients.DataSource = _repo.GetAllClientsSummary();

        dgvPortfolioOverdue.DataSource = null;
        dgvPortfolioOverdue.DataSource = _repo.GetPortfolioOverdueInstallments();
    }

    private void RenderActivityView()
    {
        dgvActivity.DataSource = null;
        dgvActivity.DataSource = _repo.GetRecentActivity(250);
    }

    private void DgvAllInstallments_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || dgvAllInstallments.Rows[e.RowIndex].DataBoundItem is not Installment inst) return;

        string colName = dgvAllInstallments.Columns[e.ColumnIndex].Name;
        if (colName == "colAmt")
        {
            e.Value = CurrencyService.Format(inst.Amount, inst.CurrencyCode, true);
            e.FormattingApplied = true;
        }
        else if (colName == "colPaidAmt")
        {
            e.Value = CurrencyService.Format(inst.EffectivePaidAmount, inst.CurrencyCode, true);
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
            dgvAllInstallments.Rows[e.RowIndex].DefaultCellStyle.ForeColor = ThemeService.AccentDanger;
        else if (inst.IsPaid)
            dgvAllInstallments.Rows[e.RowIndex].DefaultCellStyle.ForeColor = ThemeService.AccentSuccess;
        else if (inst.IsPartiallyPaid)
            dgvAllInstallments.Rows[e.RowIndex].DefaultCellStyle.ForeColor = ThemeService.AccentPrimary;
    }

    private void DgvClients_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || dgvClients.Rows[e.RowIndex].DataBoundItem is not ClientSummary c) return;
        string colName = dgvClients.Columns[e.ColumnIndex].Name;
        if (colName == "colTotal") { e.Value = CurrencyService.Format(c.TotalValueDisplay, c.DisplayCurrency); e.FormattingApplied = true; }
        else if (colName == "colCol") { e.Value = CurrencyService.Format(c.TotalCollectedDisplay, c.DisplayCurrency); e.FormattingApplied = true; }
        else if (colName == "colBal") { e.Value = CurrencyService.Format(c.RemainingBalanceDisplay, c.DisplayCurrency); e.FormattingApplied = true; }

        if (c.OverdueCount > 0) dgvClients.Rows[e.RowIndex].DefaultCellStyle.ForeColor = ThemeService.AccentDanger;
    }

    private void DgvPortfolioOverdue_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || dgvPortfolioOverdue.Rows[e.RowIndex].DataBoundItem is not Installment inst) return;
        if (dgvPortfolioOverdue.Columns[e.ColumnIndex].Name == "colOverdueRem")
        {
            e.Value = CurrencyService.Format(inst.RemainingAmount, inst.CurrencyCode, true);
            e.FormattingApplied = true;
        }
        dgvPortfolioOverdue.Rows[e.RowIndex].DefaultCellStyle.ForeColor = ThemeService.AccentDanger;
    }

    private void OpenUnitDialog(Unit unit)
    {
        var fresh = _repo.GetUnitById(unit.Id) ?? unit;
        using var detail = new UnitDetailForm(fresh);
        detail.ShowDialog(this);
        RefreshCurrentBuildingData();
    }

    private void RecordPaymentFromBuildingInstallment()
    {
        if (dgvAllInstallments.CurrentRow?.DataBoundItem is not Installment inst) return;
        using var dlg = new RecordPaymentForm(inst, inst.CurrencyCode);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _repo.RecordInstallmentPayment(inst.Id, dlg.PaymentAmount, dlg.PaymentMethod, dlg.ReferenceNumber, dlg.PaymentNotes);
            RefreshCurrentBuildingData();
        }
    }

    private void ToggleSelectedBuildingInstallment()
    {
        if (dgvAllInstallments.CurrentRow?.DataBoundItem is not Installment inst) return;
        _repo.ToggleInstallmentPaid(inst.Id, !inst.IsPaid);
        RefreshCurrentBuildingData();
    }

    private void OpenUnitFromSelectedInstallment()
    {
        if (dgvAllInstallments.CurrentRow?.DataBoundItem is not Installment inst) return;
        var unit = _repo.GetUnitById(inst.UnitId);
        if (unit != null) OpenUnitDialog(unit);
    }

    private void OpenUnitFromPortfolioOverdue()
    {
        if (dgvPortfolioOverdue.CurrentRow?.DataBoundItem is not Installment inst) return;
        var unit = _repo.GetUnitById(inst.UnitId);
        if (unit != null) OpenUnitDialog(unit);
    }

    private void AddSingleUnitToCurrentBuilding()
    {
        if (cmbBuildings.SelectedItem is not Building b) return;
        using var dlg = new AddUnitForm(b);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            LoadBuildings(b.Id);
        }
    }

    private void AppendFloorToCurrentBuilding()
    {
        if (cmbBuildings.SelectedItem is not Building b) return;
        var sample = _currentUnits.FirstOrDefault();
        double defaultArea = sample?.AreaSqm ?? 120;
        decimal defaultPrice = sample?.Price ?? 95000m;
        string currency = sample?.CurrencyCode ?? CurrencyService.DisplayCurrency;

        _repo.AppendFloorToBuilding(b.Id, Math.Max(1, b.UnitsPerLevel), defaultArea, defaultPrice, currency);
        LoadBuildings(b.Id);
    }

    private void OpenBulkUpdateDialog()
    {
        if (cmbBuildings.SelectedItem is not Building b) return;
        using var dlg = new BulkUpdateForm(b);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            RefreshCurrentBuildingData();
        }
    }

    private void OpenExchangeRatesDialog()
    {
        using var dlg = new ExchangeRatesForm();
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            RefreshCurrentBuildingData();
        }
    }

    private void ImportExcelToCurrentBuilding()
    {
        if (cmbBuildings.SelectedItem is not Building b) return;
        using var ofd = new OpenFileDialog { Filter = "Excel Workbook (*.xlsx)|*.xlsx" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;

        var (added, updated) = ExportService.ImportUnitsFromExcel(ofd.FileName, b.Id, _repo);
        MessageBox.Show(
            string.Format(LocalizationService.T("Import.Success"), added, updated),
            LocalizationService.T("Nav.ImportExcel"),
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
        LoadBuildings(b.Id);
    }

    private void DeleteCurrentProject()
    {
        if (cmbProjects.SelectedItem is not Project p) return;
        string msg = string.Format(LocalizationService.T("Project.DeleteConfirm"), p.Name);
        if (MessageBox.Show(msg, LocalizationService.T("Msg.ConfirmDelete"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        _repo.DeleteProject(p.Id);
        LoadProjects();
    }

    private void DeleteCurrentBuilding()
    {
        if (cmbBuildings.SelectedItem is not Building b) return;
        string msg = string.Format(LocalizationService.T("Building.DeleteConfirm"), b.Name);
        if (MessageBox.Show(msg, LocalizationService.T("Msg.ConfirmDelete"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        _repo.DeleteBuilding(b.Id);
        LoadBuildings();
    }

    private void ExportCurrent(string format)
    {
        if (cmbProjects.SelectedItem is not Project project || cmbBuildings.SelectedItem is not Building building)
            return;

        var units = _repo.GetUnitsByBuilding(building.Id);
        var installments = _repo.GetInstallmentsByBuilding(building.Id);
        var stats = _repo.GetBuildingStats(building.Id);

        using var sfd = new SaveFileDialog
        {
            FileName = $"{project.Name}_{building.Name}_{DateTime.Now:yyyyMMdd}.{format}".Replace(" ", "_"),
            Filter = format == "xlsx" ? "Excel Workbook (*.xlsx)|*.xlsx" : "PDF Report (*.pdf)|*.pdf"
        };

        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        if (format == "xlsx")
            ExportService.ExportBuildingToExcel(project, building, units, installments, stats, sfd.FileName);
        else
            ExportService.ExportBuildingToPdf(project, building, units, stats, sfd.FileName);

        MessageBox.Show(
            string.Format(LocalizationService.T("Msg.ExportSaved"), sfd.FileName),
            LocalizationService.T("Msg.ExportComplete"),
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void BackupDatabase()
    {
        using var sfd = new SaveFileDialog
        {
            FileName = $"EstateBoard_Backup_{DateTime.Now:yyyyMMdd_HHmm}.db",
            Filter = "SQLite Database Backup (*.db)|*.db"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        DatabaseHelper.BackupDatabase(sfd.FileName);
        _repo.LogActivity("Backup", "Database", Path.GetFileName(sfd.FileName));
        MessageBox.Show(
            string.Format(LocalizationService.T("Msg.BackupSuccess"), sfd.FileName),
            LocalizationService.T("Nav.Backup"),
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void RestoreDatabase()
    {
        if (MessageBox.Show(LocalizationService.T("Msg.RestoreConfirm"), LocalizationService.T("Nav.Restore"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        using var ofd = new OpenFileDialog { Filter = "SQLite Database Backup (*.db)|*.db" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;

        DatabaseHelper.RestoreDatabase(ofd.FileName);
        _repo.LoadExchangeRatesIntoService();
        _repo.LogActivity("Restore", "Database", Path.GetFileName(ofd.FileName));
        MessageBox.Show(LocalizationService.T("Msg.RestoreSuccess"), LocalizationService.T("Nav.Restore"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        LoadProjects();
    }

    private void ToggleTheme()
    {
        ThemeService.IsDarkMode = !ThemeService.IsDarkMode;
        _repo.SetSetting("Theme", ThemeService.IsDarkMode ? "Dark" : "Light");
        ApplyLocalization();
        ApplyVisualState();
        RefreshCurrentBuildingData();
    }

    private void ToggleLanguage()
    {
        ThemeService.IsRtl = !ThemeService.IsRtl;
        _repo.SetSetting("Language", ThemeService.IsRtl ? "AR" : "EN");
        ApplyLocalization();
        ApplyVisualState();
        RefreshCurrentBuildingData();
    }

    private void ApplyVisualState()
    {
        ThemeService.ApplyRtl(this);
        ThemeService.ApplyTheme(this);

        sidebarPanel.BackColor = ThemeService.SidebarBackColor;
        ThemeService.StyleButton(btnNavBoard, _activeView == "board" ? "sidebar-active" : "sidebar");
        ThemeService.StyleButton(btnNavInstallments, _activeView == "installments" ? "sidebar-active" : "sidebar");
        ThemeService.StyleButton(btnNavClients, _activeView == "clients" ? "sidebar-active" : "sidebar");
        ThemeService.StyleButton(btnNavActivity, _activeView == "activity" ? "sidebar-active" : "sidebar");
        foreach (var b in new[] { btnExportExcel, btnImportExcel, btnExportPdf, btnRates, btnBackup, btnRestore, btnToggleTheme, btnToggleLang })
            ThemeService.StyleButton(b, "sidebar");

        kpiUnits.Invalidate();
        kpiPortfolio.Invalidate();
        kpiCollected.Invalidate();
        kpiRemaining.Invalidate();
        kpiOverdue.Invalidate();
    }
}
