#nullable enable
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal sealed class BranchManagementDialogForm : Form
{
    private readonly TenantApiClient api;
    private readonly DataGridView branchesGrid;
    private readonly DataGridView branchEmployeesGrid;
    private readonly TextBox txtCode, txtName, txtAddress, txtContact;
    private readonly ComboBox cmbManager, cmbAssignEmployee, cmbTransferTarget;
    private readonly Button btnAddBranch, btnUpdateManager, btnAssignEmployee, btnTransferEmployee, btnRemoveEmployee, btnClose;
    private readonly Label lblSelectedBranch;

    private List<JsonObject> branches = new();
    private List<JsonObject> allStaff = new();

    public BranchManagementDialogForm(TenantApiClient api)
    {
        this.api = api;
        Text = "Branch & Employee Management";
        Size = new Size(980, 620);
        MinimumSize = new Size(880, 560);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.FromArgb(244, 246, 250);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 520,
            Padding = new Padding(12),
            BackColor = Color.FromArgb(244, 246, 250)
        };

        // LEFT PANEL: Branches Grid + Create Branch / Assign Manager
        var leftSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 260 };
        branchesGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        RevCareTheme.StyleEnterpriseGrid(branchesGrid);
        branchesGrid.SelectionChanged += (_, _) => OnBranchSelected();
        leftSplit.Panel1.Controls.Add(branchesGrid);

        var createCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(14) };
        int y = 10;
        void AddLbl(Control parent, string t, int x, int yPos) =>
            parent.Controls.Add(new Label { Text = t, Location = new Point(x, yPos), AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) });

        createCard.Controls.Add(new Label { Text = "Create New Branch / Update Manager", Location = new Point(14, y), AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold) });
        y += 28;

        AddLbl(createCard, "Code *", 14, y);
        AddLbl(createCard, "Branch Name *", 140, y);
        y += 18;
        txtCode = new TextBox { Location = new Point(14, y), Width = 114, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "e.g. DOWNTOWN" };
        txtName = new TextBox { Location = new Point(140, y), Width = 340, PlaceholderText = "e.g. Downtown Service Center" };
        createCard.Controls.AddRange([txtCode, txtName]);
        y += 32;

        AddLbl(createCard, "Address", 14, y);
        AddLbl(createCard, "Contact", 300, y);
        y += 18;
        txtAddress = new TextBox { Location = new Point(14, y), Width = 274, PlaceholderText = "Street, City" };
        txtContact = new TextBox { Location = new Point(300, y), Width = 180, PlaceholderText = "09XX-XXX-XXXX" };
        createCard.Controls.AddRange([txtAddress, txtContact]);
        y += 32;

        AddLbl(createCard, "Branch Manager (Existing Employee)", 14, y);
        y += 18;
        cmbManager = new ComboBox { Location = new Point(14, y), Width = 310, DropDownStyle = ComboBoxStyle.DropDownList };
        btnUpdateManager = new Button { Text = "Set Manager", Location = new Point(334, y - 2), Size = new Size(146, 28), Enabled = false };
        RevCareTheme.StyleSecondaryButton(btnUpdateManager);
        btnUpdateManager.Click += async (_, _) => await UpdateSelectedBranchManagerAsync();
        createCard.Controls.AddRange([cmbManager, btnUpdateManager]);
        y += 38;

        btnAddBranch = new Button { Text = "+ Create Branch", Location = new Point(14, y), Size = new Size(146, 34) };
        RevCareTheme.StylePrimaryButton(btnAddBranch);
        btnAddBranch.Click += async (_, _) => await AddBranchAsync();
        createCard.Controls.Add(btnAddBranch);

        leftSplit.Panel2.Controls.Add(createCard);
        split.Panel1.Controls.Add(leftSplit);

        // RIGHT PANEL: Selected Branch Employees (Assign / Transfer / Remove)
        var rightCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(14) };
        lblSelectedBranch = new Label
        {
            Dock = DockStyle.Top,
            Height = 32,
            Text = "Branch Employees — Select a branch",
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextPrimary
        };

        branchEmployeesGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        RevCareTheme.StyleEnterpriseGrid(branchEmployeesGrid);
        branchEmployeesGrid.SelectionChanged += (_, _) => UpdateEmployeeActionButtons();

        var empActions = new Panel { Dock = DockStyle.Bottom, Height = 174, BackColor = Color.White, Padding = new Padding(0, 10, 0, 0) };
        int ey = 6;
        AddLbl(empActions, "Assign Existing Employee to Selected Branch", 0, ey);
        ey += 20;
        cmbAssignEmployee = new ComboBox { Location = new Point(0, ey), Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };
        btnAssignEmployee = new Button { Text = "Assign", Location = new Point(288, ey - 2), Size = new Size(100, 28), Enabled = false };
        RevCareTheme.StylePrimaryButton(btnAssignEmployee);
        btnAssignEmployee.Click += async (_, _) => await AssignEmployeeAsync();
        empActions.Controls.AddRange([cmbAssignEmployee, btnAssignEmployee]);
        ey += 38;

        AddLbl(empActions, "Transfer Selected Employee to Another Branch", 0, ey);
        ey += 20;
        cmbTransferTarget = new ComboBox { Location = new Point(0, ey), Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };
        btnTransferEmployee = new Button { Text = "Transfer", Location = new Point(288, ey - 2), Size = new Size(100, 28), Enabled = false };
        RevCareTheme.StyleSecondaryButton(btnTransferEmployee);
        btnTransferEmployee.Click += async (_, _) => await TransferEmployeeAsync();
        empActions.Controls.AddRange([cmbTransferTarget, btnTransferEmployee]);
        ey += 40;

        btnRemoveEmployee = new Button { Text = "Remove from Branch", Location = new Point(0, ey), Size = new Size(160, 32), Enabled = false };
        RevCareTheme.StyleSecondaryButton(btnRemoveEmployee);
        btnRemoveEmployee.ForeColor = RevCareTheme.Danger;
        btnRemoveEmployee.Click += async (_, _) => await RemoveEmployeeAsync();

        btnClose = new Button { Text = "Close", Location = new Point(288, ey), Size = new Size(100, 32), DialogResult = DialogResult.OK };
        RevCareTheme.StyleSecondaryButton(btnClose);
        empActions.Controls.AddRange([btnRemoveEmployee, btnClose]);

        rightCard.Controls.Add(branchEmployeesGrid);
        rightCard.Controls.Add(empActions);
        rightCard.Controls.Add(lblSelectedBranch);
        split.Panel2.Controls.Add(rightCard);

        Controls.Add(split);
        Shown += async (_, _) => await LoadDataAsync();
    }

    private sealed record ChoiceItem(string Id, string Label) { public override string ToString() => Label; }

    private JsonObject? SelectedBranch()
    {
        if (branchesGrid.CurrentRow == null) return null;
        int idx = branchesGrid.CurrentRow.Index;
        return idx >= 0 && idx < branches.Count ? branches[idx] : null;
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var bArr = await api.Send("GET", "crm/branches") as JsonArray;
            var sArr = await api.Send("GET", "crm/staff") as JsonArray;
            if (IsDisposed) return;

            branches = bArr?.OfType<JsonObject>().ToList() ?? new();
            allStaff = sArr?.OfType<JsonObject>()
                .Where(s => (s["isActive"]?.GetValue<bool>() ?? true) && (s["hasLoginAccount"]?.GetValue<bool>() ?? true))
                .ToList() ?? new();

            var bTable = new DataTable();
            bTable.Columns.Add("Code", typeof(string));
            bTable.Columns.Add("Branch Name", typeof(string));
            bTable.Columns.Add("Manager", typeof(string));
            bTable.Columns.Add("Staff", typeof(int));
            foreach (var b in branches)
            {
                bTable.Rows.Add(
                    b["branchCode"]?.ToString() ?? "",
                    b["branchName"]?.ToString() ?? "",
                    b["managerName"]?.ToString() ?? "Unassigned",
                    b["assignedStaffCount"]?.GetValue<int>() ?? 0);
            }
            branchesGrid.DataSource = bTable;

            cmbManager.Items.Clear();
            cmbManager.Items.Add(new ChoiceItem("", "-- No Branch Manager --"));
            foreach (var s in allStaff)
            {
                string uid = s["userId"]?.ToString() ?? "";
                string name = s["displayName"]?.ToString() ?? s["userName"]?.ToString() ?? uid;
                string role = s["baseRole"]?.ToString() ?? s["role"]?.ToString() ?? "";
                cmbManager.Items.Add(new ChoiceItem(uid, $"{name} ({role})"));
            }
            cmbManager.SelectedIndex = 0;

            if (branchesGrid.Rows.Count > 0)
                branchesGrid.Rows[0].Selected = true;
            OnBranchSelected();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Branch Management", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnBranchSelected()
    {
        var branch = SelectedBranch();
        if (branch == null)
        {
            lblSelectedBranch.Text = "Branch Employees — Select a branch";
            branchEmployeesGrid.DataSource = null;
            btnUpdateManager.Enabled = false;
            UpdateEmployeeActionButtons();
            return;
        }

        string code = branch["branchCode"]?.ToString() ?? "";
        string name = branch["branchName"]?.ToString() ?? "";
        string mgrId = branch["managerUserId"]?.ToString() ?? "";
        lblSelectedBranch.Text = $"Branch Employees — {name} ({code})";
        btnUpdateManager.Enabled = true;

        for (int i = 0; i < cmbManager.Items.Count; i++)
        {
            if (cmbManager.Items[i] is ChoiceItem item && string.Equals(item.Id, mgrId, StringComparison.OrdinalIgnoreCase))
            {
                cmbManager.SelectedIndex = i;
                break;
            }
        }

        var assigned = allStaff
            .Where(s => string.Equals(s["branchCode"]?.ToString(), code, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var eTable = new DataTable();
        eTable.Columns.Add("UserId", typeof(string));
        eTable.Columns.Add("Employee", typeof(string));
        eTable.Columns.Add("Role", typeof(string));
        foreach (var emp in assigned)
        {
            eTable.Rows.Add(
                emp["userId"]?.ToString() ?? "",
                emp["displayName"]?.ToString() ?? emp["userName"]?.ToString() ?? "",
                emp["baseRole"]?.ToString() ?? emp["role"]?.ToString() ?? "");
        }
        branchEmployeesGrid.DataSource = eTable;
        if (branchEmployeesGrid.Columns.Contains("UserId")) branchEmployeesGrid.Columns["UserId"]!.Visible = false;

        cmbAssignEmployee.Items.Clear();
        foreach (var s in allStaff.Where(s => !string.Equals(s["branchCode"]?.ToString(), code, StringComparison.OrdinalIgnoreCase)))
        {
            string uid = s["userId"]?.ToString() ?? "";
            string disp = s["displayName"]?.ToString() ?? s["userName"]?.ToString() ?? uid;
            string role = s["baseRole"]?.ToString() ?? "";
            string curBranch = s["branchCode"]?.ToString() ?? "";
            string suffix = string.IsNullOrWhiteSpace(curBranch) ? "Unassigned" : $"@{curBranch}";
            cmbAssignEmployee.Items.Add(new ChoiceItem(uid, $"{disp} ({role}, {suffix})"));
        }
        if (cmbAssignEmployee.Items.Count > 0) cmbAssignEmployee.SelectedIndex = 0;

        cmbTransferTarget.Items.Clear();
        foreach (var b in branches.Where(b => !string.Equals(b["branchCode"]?.ToString(), code, StringComparison.OrdinalIgnoreCase)))
        {
            string bid = b["branchId"]?.ToString() ?? "";
            cmbTransferTarget.Items.Add(new ChoiceItem(bid, $"{b["branchName"]} ({b["branchCode"]})"));
        }
        if (cmbTransferTarget.Items.Count > 0) cmbTransferTarget.SelectedIndex = 0;

        UpdateEmployeeActionButtons();
    }

    private void UpdateEmployeeActionButtons()
    {
        var branch = SelectedBranch();
        bool hasBranch = branch != null;
        bool hasEmp = branchEmployeesGrid.CurrentRow?.DataBoundItem is DataRowView;
        btnAssignEmployee.Enabled = hasBranch && cmbAssignEmployee.SelectedItem is ChoiceItem;
        btnTransferEmployee.Enabled = hasBranch && hasEmp && cmbTransferTarget.SelectedItem is ChoiceItem;
        btnRemoveEmployee.Enabled = hasBranch && hasEmp;
    }

    private async Task AddBranchAsync()
    {
        if (string.IsNullOrWhiteSpace(txtCode.Text) || string.IsNullOrWhiteSpace(txtName.Text))
        {
            MessageBox.Show(this, "Branch code and branch name are required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        try
        {
            btnAddBranch.Enabled = false;
            string? mgrId = (cmbManager.SelectedItem as ChoiceItem)?.Id;
            await api.Send("POST", "crm/branches", new JsonObject
            {
                ["branchCode"] = txtCode.Text.Trim().ToUpperInvariant(),
                ["branchName"] = txtName.Text.Trim(),
                ["address"] = txtAddress.Text.Trim(),
                ["contactNumber"] = txtContact.Text.Trim(),
                ["managerUserId"] = string.IsNullOrWhiteSpace(mgrId) ? null : mgrId
            });
            txtCode.Clear(); txtName.Clear(); txtAddress.Clear(); txtContact.Clear();
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Create Branch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            if (!IsDisposed) btnAddBranch.Enabled = true;
        }
    }

    private async Task UpdateSelectedBranchManagerAsync()
    {
        var branch = SelectedBranch();
        if (branch == null) return;
        int bid = branch["branchId"]?.GetValue<int>() ?? 0;
        string? mgrId = (cmbManager.SelectedItem as ChoiceItem)?.Id;
        try
        {
            btnUpdateManager.Enabled = false;
            await api.Send("PUT", $"crm/branches/{bid}", new JsonObject
            {
                ["branchName"] = branch["branchName"]?.ToString() ?? "",
                ["address"] = branch["address"]?.ToString() ?? "",
                ["contactNumber"] = branch["contactNumber"]?.ToString() ?? "",
                ["managerUserId"] = string.IsNullOrWhiteSpace(mgrId) ? null : mgrId,
                ["isActive"] = true
            });
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Set Branch Manager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            if (!IsDisposed) btnUpdateManager.Enabled = true;
        }
    }

    private async Task AssignEmployeeAsync()
    {
        var branch = SelectedBranch();
        if (branch == null || cmbAssignEmployee.SelectedItem is not ChoiceItem emp) return;
        int bid = branch["branchId"]?.GetValue<int>() ?? 0;
        await MutateBranchEmployeeAsync(bid, emp.Id, "Assign", null);
    }

    private async Task TransferEmployeeAsync()
    {
        var branch = SelectedBranch();
        if (branch == null || branchEmployeesGrid.CurrentRow?.DataBoundItem is not DataRowView drv || cmbTransferTarget.SelectedItem is not ChoiceItem target) return;
        int bid = branch["branchId"]?.GetValue<int>() ?? 0;
        string uid = drv["UserId"]?.ToString() ?? "";
        if (int.TryParse(target.Id, out int targetId))
            await MutateBranchEmployeeAsync(bid, uid, "Transfer", targetId);
    }

    private async Task RemoveEmployeeAsync()
    {
        var branch = SelectedBranch();
        if (branch == null || branchEmployeesGrid.CurrentRow?.DataBoundItem is not DataRowView drv) return;
        int bid = branch["branchId"]?.GetValue<int>() ?? 0;
        string uid = drv["UserId"]?.ToString() ?? "";
        await MutateBranchEmployeeAsync(bid, uid, "Remove", null);
    }

    private async Task MutateBranchEmployeeAsync(int branchId, string userId, string action, int? targetBranchId)
    {
        try
        {
            await api.Send("PUT", $"crm/branches/{branchId}/employees", new JsonObject
            {
                ["userId"] = userId,
                ["action"] = action,
                ["targetBranchId"] = targetBranchId
            });
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Branch Employee", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
