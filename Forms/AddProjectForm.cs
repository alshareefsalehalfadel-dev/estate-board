using EstateBoard.Data;
using EstateBoard.Models;
using EstateBoard.Services;

namespace EstateBoard.Forms;

public class AddProjectForm : Form
{
    private readonly EstateRepository _repo = new();
    private readonly Project? _editingProject;

    private readonly TextBox txtName = new() { Dock = DockStyle.Fill };
    private readonly TextBox txtLocation = new() { Dock = DockStyle.Fill };
    private readonly TextBox txtDescription = new() { Dock = DockStyle.Fill, Multiline = true, Height = 68, ScrollBars = ScrollBars.Vertical };
    private readonly ComboBox cmbColor = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };

    public int CreatedProjectId { get; private set; }

    private static readonly (string Name, string Hex)[] Palette =
    {
        ("Royal Blue", "#2563EB"),
        ("Emerald", "#059669"),
        ("Amber Gold", "#D97706"),
        ("Slate Indigo", "#4F46E5"),
        ("Crimson", "#DC2626"),
        ("Teal", "#0D9488")
    };

    public AddProjectForm(Project? projectToEdit = null)
    {
        _editingProject = projectToEdit;
        Text = _editingProject == null ? LocalizationService.T("Project.NewTitle") : LocalizationService.T("Project.EditTitle");
        Size = new Size(440, 340);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);

        foreach (var item in Palette) cmbColor.Items.Add($"{item.Name} ({item.Hex})");
        cmbColor.SelectedIndex = 0;

        if (_editingProject != null)
        {
            txtName.Text = _editingProject.Name;
            txtLocation.Text = _editingProject.Location;
            txtDescription.Text = _editingProject.Description;
            int idx = Array.FindIndex(Palette, p => p.Hex.Equals(_editingProject.CoverColorTheme, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0) cmbColor.SelectedIndex = idx;
        }

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20),
            ColumnCount = 2,
            RowCount = 5
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label { Text = LocalizationService.T("Project.Name"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        layout.Controls.Add(txtName, 1, 0);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Project.Location"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        layout.Controls.Add(txtLocation, 1, 1);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Project.Description"), AutoSize = true, Anchor = AnchorStyles.Left | AnchorStyles.Top, Padding = new Padding(0, 6, 0, 0) }, 0, 2);
        layout.Controls.Add(txtDescription, 1, 2);

        layout.Controls.Add(new Label { Text = LocalizationService.T("Project.Color"), AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
        layout.Controls.Add(cmbColor, 1, 3);

        var btnBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 14, 0, 0)
        };

        var btnSave = new Button
        {
            Text = _editingProject == null ? LocalizationService.T("Project.Create") : LocalizationService.T("Project.Save"),
            Width = 135,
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

        btnSave.Click += (_, _) => Save();
        btnBar.Controls.Add(btnSave);
        btnBar.Controls.Add(btnCancel);

        layout.Controls.Add(btnBar, 0, 4);
        layout.SetColumnSpan(btnBar, 2);
        Controls.Add(layout);

        AcceptButton = btnSave;
        CancelButton = btnCancel;

        ThemeService.ApplyRtl(this);
        ThemeService.ApplyTheme(this);
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(txtName.Text))
        {
            MessageBox.Show(LocalizationService.T("Project.Name") + " *", LocalizationService.T("Msg.Validation"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtName.Focus();
            return;
        }

        string selectedHex = Palette[Math.Max(0, cmbColor.SelectedIndex)].Hex;

        if (_editingProject == null)
        {
            CreatedProjectId = _repo.CreateProject(new Project
            {
                Name = txtName.Text.Trim(),
                Location = txtLocation.Text.Trim(),
                Description = txtDescription.Text.Trim(),
                CoverColorTheme = selectedHex,
                DateCreated = DateTime.UtcNow
            });
        }
        else
        {
            _editingProject.Name = txtName.Text.Trim();
            _editingProject.Location = txtLocation.Text.Trim();
            _editingProject.Description = txtDescription.Text.Trim();
            _editingProject.CoverColorTheme = selectedHex;
            _repo.UpdateProject(_editingProject);
            CreatedProjectId = _editingProject.Id;
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}
