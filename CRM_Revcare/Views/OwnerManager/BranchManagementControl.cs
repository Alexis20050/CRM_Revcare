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

internal sealed class BranchManagementControl : UserControl
{
    private static readonly Color PageBg = Color.FromArgb(244, 246, 250);
    private static readonly Color CardBorder = Color.FromArgb(224, 230, 238);

    private readonly TenantApiClient api;
    private readonly Func<Task>? onBranchesChanged;
    private readonly DataGridView branchesGrid;
    private readonly DataGridView branchEmployeesGrid;
    private readonly TextBox txtBranchSearch;
    private readonly CheckBox chkShowInactive;
    private readonly Button btnAddBranch, btnEditBranch, btnToggleBranch, btnAssignEmployee, btnTransferEmployee, btnRemoveEmployee, btnRefresh;
    private readonly Label lblSelectedBranch, lblUnassignedCount;
    private readonly TableLayoutPanel branchAnalyticsStrip;
    private readonly BusinessIntelligenceControl.InteractiveBiChartPanel branchRevenueChart;
    private readonly BusinessIntelligenceControl.InteractiveBiChartPanel branchJobsChart;

    private List<JsonObject> branches = new();
    private List<JsonObject> displayedBranches = new();
    private List<JsonObject> allStaff = new();
    private bool busy;

    public BranchManagementControl(TenantApiClient api, Func<Task>? onBranchesChanged = null)
    {
        this.api = api;
        this.onBranchesChanged = onBranchesChanged;
        Dock = DockStyle.Fill;
        BackColor = PageBg;
        Padding = new Padding(14, 10, 14, 14);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            BackColor = PageBg,
            SplitterWidth = 10
        };
        void SyncSplit()
        {
            if (split.Width < 760) return;
            split.Panel1MinSize = 460;
            split.Panel2MinSize = 300;
            int target = Math.Clamp((int)(split.Width * 0.62), split.Panel1MinSize, split.Width - split.Panel2MinSize);
            if (split.SplitterDistance != target) split.SplitterDistance = target;
        }
        split.HandleCreated += (_, _) => SyncSplit();
        split.SizeChanged += (_, _) => SyncSplit();

        // LEFT: Full-height Tenant Branches grid + pop-up action bar
        var branchesCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        branchesCard.Paint += (_, pe) =>
        {
            using var pen = new Pen(CardBorder, 1);
            pe.Graphics.DrawRectangle(pen, 0, 0, branchesCard.Width - 1, branchesCard.Height - 1);
        };

        var bHdr = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = RevCareTheme.SidebarBg, Padding = new Padding(12, 0, 10, 0) };
        bHdr.Controls.Add(new Label
        {
            Text = "Tenant Branches",
            Dock = DockStyle.Left,
            Width = 140,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
        });

        var bHdrRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = RevCareTheme.SidebarBg,
            Padding = new Padding(0, 6, 0, 0)
        };
        btnRefresh = new Button { Text = "Refresh", Size = new Size(74, 26), Margin = new Padding(6, 0, 0, 0) };
        RevCareTheme.StyleSecondaryButton(btnRefresh);
        btnRefresh.Click += async (_, _) => await LoadAsync();

        txtBranchSearch = new TextBox { Width = 148, Height = 24, Margin = new Padding(8, 2, 0, 0), PlaceholderText = "Search branches..." };
        txtBranchSearch.TextChanged += (_, _) => RenderBranchesGrid();

        chkShowInactive = new CheckBox
        {
            Text = "Show Inactive",
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8.25F),
            Checked = false,
            Margin = new Padding(0, 4, 0, 0)
        };
        chkShowInactive.CheckedChanged += async (_, _) => await LoadAsync();

        bHdrRight.Controls.AddRange([btnRefresh, txtBranchSearch, chkShowInactive]);
        bHdr.Controls.Add(bHdrRight);

        branchesGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ScrollBars = ScrollBars.Vertical
        };
        RevCareTheme.StyleEnterpriseGrid(branchesGrid);
        branchesGrid.SelectionChanged += (_, _) => OnBranchSelected();
        branchesGrid.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await ShowEditBranchDialogAsync(); };
        branchesGrid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Value == null) return;
            if (branchesGrid.Columns[e.ColumnIndex].Name == "Status")
            {
                bool active = string.Equals(e.Value.ToString(), "Active", StringComparison.OrdinalIgnoreCase);
                e.CellStyle!.BackColor = active ? Color.FromArgb(220, 252, 231) : Color.FromArgb(241, 245, 249);
                e.CellStyle.ForeColor = active ? Color.FromArgb(21, 128, 61) : Color.FromArgb(100, 116, 139);
                e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            }
        };

        var branchBtnBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(12, 7, 12, 7),
            BackColor = Color.FromArgb(248, 250, 252)
        };
        branchBtnBar.Paint += (_, pe) =>
        {
            using var pen = new Pen(CardBorder, 1);
            pe.Graphics.DrawLine(pen, 0, 0, branchBtnBar.Width, 0);
        };
        btnAddBranch = new Button { Text = "+ New Branch", Size = new Size(124, 32), Margin = new Padding(0, 0, 8, 0) };
        btnEditBranch = new Button { Text = "Edit Branch", Size = new Size(116, 32), Margin = new Padding(0, 0, 8, 0), Enabled = false };
        btnToggleBranch = new Button { Text = "Deactivate", Size = new Size(106, 32), Margin = new Padding(0), Enabled = false };
        RevCareTheme.StylePrimaryButton(btnAddBranch);
        RevCareTheme.StyleSecondaryButton(btnEditBranch);
        RevCareTheme.StyleDangerButton(btnToggleBranch);
        btnAddBranch.Click += async (_, _) => await ShowCreateBranchDialogAsync();
        btnEditBranch.Click += async (_, _) => await ShowEditBranchDialogAsync();
        btnToggleBranch.Click += async (_, _) => await ToggleSelectedBranchAsync();
        branchBtnBar.Controls.AddRange([btnAddBranch, btnEditBranch, btnToggleBranch]);

        branchesCard.Controls.Add(branchesGrid);
        branchesCard.Controls.Add(branchBtnBar);
        branchesCard.Controls.Add(bHdr);
        split.Panel1.Controls.Add(branchesCard);

        // RIGHT: Full-height Selected Branch Employees grid + pop-up action bar
        var rightCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        rightCard.Paint += (_, pe) =>
        {
            using var pen = new Pen(CardBorder, 1);
            pe.Graphics.DrawRectangle(pen, 0, 0, rightCard.Width - 1, rightCard.Height - 1);
        };

        var empHdr = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = RevCareTheme.SidebarBg, Padding = new Padding(12, 0, 12, 0) };
        lblUnassignedCount = new Label
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleRight,
            Text = "Unassigned: 0",
            Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
            ForeColor = Color.FromArgb(253, 224, 71),
            Padding = new Padding(8, 0, 0, 0)
        };
        lblSelectedBranch = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = "Branch Employees — Select a branch",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            ForeColor = Color.White,
            AutoEllipsis = true
        };
        empHdr.Controls.Add(lblSelectedBranch);
        empHdr.Controls.Add(lblUnassignedCount);

        branchEmployeesGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ScrollBars = ScrollBars.Vertical
        };
        RevCareTheme.StyleEnterpriseGrid(branchEmployeesGrid);
        branchEmployeesGrid.SelectionChanged += (_, _) => UpdateEmployeeActionButtons();

        var empBtnBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(12, 7, 12, 7),
            BackColor = Color.FromArgb(248, 250, 252)
        };
        empBtnBar.Paint += (_, pe) =>
        {
            using var pen = new Pen(CardBorder, 1);
            pe.Graphics.DrawLine(pen, 0, 0, empBtnBar.Width, 0);
        };
        btnAssignEmployee = new Button { Text = "+ Assign / Move Staff", Size = new Size(156, 32), Margin = new Padding(0, 0, 8, 0), Enabled = false };
        btnTransferEmployee = new Button { Text = "Transfer", Size = new Size(94, 32), Margin = new Padding(0, 0, 8, 0), Enabled = false };
        btnRemoveEmployee = new Button { Text = "Unassign", Size = new Size(94, 32), Margin = new Padding(0), Enabled = false };
        RevCareTheme.StylePrimaryButton(btnAssignEmployee);
        RevCareTheme.StyleSecondaryButton(btnTransferEmployee);
        RevCareTheme.StyleDangerButton(btnRemoveEmployee);
        btnAssignEmployee.Click += async (_, _) => await ShowAssignEmployeeDialogAsync();
        btnTransferEmployee.Click += async (_, _) => await ShowTransferEmployeeDialogAsync();
        btnRemoveEmployee.Click += async (_, _) => await RemoveEmployeeAsync();
        empBtnBar.Controls.AddRange([btnAssignEmployee, btnTransferEmployee, btnRemoveEmployee]);

        rightCard.Controls.Add(branchEmployeesGrid);
        rightCard.Controls.Add(empBtnBar);
        rightCard.Controls.Add(empHdr);
        split.Panel2.Controls.Add(rightCard);

        // Top Branch Analytics Comparison Strip
        branchAnalyticsStrip = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 164,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = PageBg,
            Padding = new Padding(0, 0, 0, 10),
            Visible = false
        };
        branchAnalyticsStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        branchAnalyticsStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

        void SelectBranchByCode(string? label)
        {
            if (string.IsNullOrWhiteSpace(label)) return;
            for (int i = 0; i < displayedBranches.Count; i++)
            {
                string code = displayedBranches[i]["branchCode"]?.ToString() ?? "";
                if (string.Equals(code, label, StringComparison.OrdinalIgnoreCase) && i < branchesGrid.Rows.Count)
                {
                    branchesGrid.Rows[i].Selected = true;
                    branchesGrid.CurrentCell = branchesGrid.Rows[i].Cells[0];
                    break;
                }
            }
        }

        branchRevenueChart = new BusinessIntelligenceControl.InteractiveBiChartPanel(
            "Net Collections by Branch",
            "Click a branch bar to inspect its employees",
            BusinessIntelligenceControl.BiChartKind.HorizontalBar,
            SelectBranchByCode,
            () => Task.CompletedTask,
            showHeaderAction: false) { Margin = new Padding(0, 0, 5, 0) };
        branchJobsChart = new BusinessIntelligenceControl.InteractiveBiChartPanel(
            "Job Volume by Branch (Active + Completed)",
            "Click a branch bar to inspect its employees",
            BusinessIntelligenceControl.BiChartKind.HorizontalBar,
            SelectBranchByCode,
            () => Task.CompletedTask,
            showHeaderAction: false) { Margin = new Padding(5, 0, 0, 0) };
        branchAnalyticsStrip.Controls.Add(branchRevenueChart, 0, 0);
        branchAnalyticsStrip.Controls.Add(branchJobsChart, 1, 0);

        Controls.Add(split);
        Controls.Add(branchAnalyticsStrip);
    }

    private JsonObject? SelectedBranch()
    {
        if (branchesGrid.CurrentRow == null) return null;
        int idx = branchesGrid.CurrentRow.Index;
        return idx >= 0 && idx < displayedBranches.Count ? displayedBranches[idx] : null;
    }

    private static bool IsTenantOwner(JsonObject s) =>
        string.Equals(s["baseRole"]?.ToString() ?? "", "OwnerManager", StringComparison.OrdinalIgnoreCase);

    public async Task LoadAsync()
    {
        if (busy || IsDisposed) return;
        busy = true;
        try
        {
            bool inc = chkShowInactive.Checked;
            var bArr = await api.Send("GET", $"crm/branches?includeInactive={(inc ? "true" : "false")}") as JsonArray;
            var sArr = await api.Send("GET", "crm/staff") as JsonArray;
            if (IsDisposed) return;

            branches = bArr?.OfType<JsonObject>().ToList() ?? new();
            allStaff = sArr?.OfType<JsonObject>()
                .Where(s => s["isActive"]?.GetValue<bool>() ?? true)
                .ToList() ?? new();

            int unassignedCnt = allStaff.Count(s => !IsTenantOwner(s) && string.IsNullOrWhiteSpace(s["branchCode"]?.ToString()));
            lblUnassignedCount.Text = $"Unassigned: {unassignedCnt}";
            lblUnassignedCount.ForeColor = unassignedCnt > 0 ? Color.FromArgb(253, 224, 71) : Color.FromArgb(134, 239, 172);

            RenderBranchesGrid();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Branch Management", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            busy = false;
        }
    }

    private void RenderBranchesGrid()
    {
        string q = txtBranchSearch.Text.Trim();
        displayedBranches = string.IsNullOrEmpty(q)
            ? branches.ToList()
            : branches.Where(b =>
                (b["branchCode"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)
                || (b["branchName"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)
                || (b["managerName"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

        var bTable = new DataTable();
        bTable.Columns.Add("Code", typeof(string));
        bTable.Columns.Add("Branch", typeof(string));
        bTable.Columns.Add("Manager", typeof(string));
        bTable.Columns.Add("Staff", typeof(int));
        bTable.Columns.Add("Active", typeof(int));
        bTable.Columns.Add("Done", typeof(int));
        bTable.Columns.Add("Net Rev", typeof(string));
        bTable.Columns.Add("Status", typeof(string));
        foreach (var b in displayedBranches)
        {
            decimal net = b["netCollections"]?.GetValue<decimal>() ?? 0m;
            bool active = b["isActive"]?.GetValue<bool>() ?? true;
            bTable.Rows.Add(
                b["branchCode"]?.ToString() ?? "",
                b["branchName"]?.ToString() ?? "",
                b["managerName"]?.ToString() ?? "Unassigned",
                b["assignedStaffCount"]?.GetValue<int>() ?? 0,
                b["activeJobCount"]?.GetValue<int>() ?? 0,
                b["completedJobCount"]?.GetValue<int>() ?? 0,
                $"₱{net:N0}",
                active ? "Active" : "Inactive");
        }
        branchesGrid.DataSource = bTable;
        ApplyBranchColumnWeights();
        RenderBranchAnalytics();
        if (branchesGrid.Rows.Count > 0)
            branchesGrid.Rows[0].Selected = true;
        OnBranchSelected();
    }

    private void ApplyBranchColumnWeights()
    {
        foreach (string colName in new[] { "Code", "Staff", "Active", "Done", "Net Rev", "Status" })
        {
            if (branchesGrid.Columns.Contains(colName))
                branchesGrid.Columns[colName]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        }
        if (branchesGrid.Columns.Contains("Branch"))
        {
            var col = branchesGrid.Columns["Branch"]!;
            col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            col.FillWeight = 62f;
            col.MinimumWidth = 140;
        }
        if (branchesGrid.Columns.Contains("Manager"))
        {
            var col = branchesGrid.Columns["Manager"]!;
            col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            col.FillWeight = 38f;
            col.MinimumWidth = 110;
        }
    }

    private void RenderBranchAnalytics()
    {
        var active = displayedBranches.Where(b => b["isActive"]?.GetValue<bool>() ?? true).ToList();
        branchAnalyticsStrip.Visible = active.Count > 0;
        if (active.Count == 0) return;

        var revColors = new[] { Color.FromArgb(30, 58, 95), Color.FromArgb(37, 99, 235), Color.FromArgb(14, 165, 233), Color.FromArgb(99, 102, 241) };
        var jobColors = new[] { Color.FromArgb(22, 163, 74), Color.FromArgb(217, 119, 6), Color.FromArgb(124, 58, 237), Color.FromArgb(14, 165, 233) };

        var revData = active
            .OrderByDescending(b => b["netCollections"]?.GetValue<decimal>() ?? 0m)
            .Select((b, i) =>
            {
                string code = b["branchCode"]?.ToString() ?? "";
                decimal net = b["netCollections"]?.GetValue<decimal>() ?? 0m;
                return new BusinessIntelligenceControl.ChartDatum(code, (double)net, $"₱{net:N0}", revColors[i % revColors.Length]);
            }).ToList();

        var jobData = active
            .OrderByDescending(b => (b["activeJobCount"]?.GetValue<int>() ?? 0) + (b["completedJobCount"]?.GetValue<int>() ?? 0))
            .Select((b, i) =>
            {
                string code = b["branchCode"]?.ToString() ?? "";
                int act = b["activeJobCount"]?.GetValue<int>() ?? 0;
                int done = b["completedJobCount"]?.GetValue<int>() ?? 0;
                int total = act + done;
                return new BusinessIntelligenceControl.ChartDatum(code, total, $"{total} ({act} active / {done} done)", jobColors[i % jobColors.Length]);
            }).ToList();

        branchRevenueChart.SetData(revData, centerLabel: null);
        branchJobsChart.SetData(jobData, centerLabel: null);
    }

    private void OnBranchSelected()
    {
        var branch = SelectedBranch();
        if (branch == null)
        {
            lblSelectedBranch.Text = "Branch Employees — Select a branch";
            branchEmployeesGrid.DataSource = null;
            btnEditBranch.Enabled = false;
            btnToggleBranch.Enabled = false;
            UpdateEmployeeActionButtons();
            return;
        }

        string code = branch["branchCode"]?.ToString() ?? "";
        string name = branch["branchName"]?.ToString() ?? "";
        string mgrId = branch["managerUserId"]?.ToString() ?? "";
        bool isActive = branch["isActive"]?.GetValue<bool>() ?? true;
        lblSelectedBranch.Text = $"Branch Employees — {name} ({code})";
        btnEditBranch.Enabled = true;
        btnToggleBranch.Enabled = true;
        btnToggleBranch.Text = isActive ? "Deactivate" : "Restore";

        var assigned = allStaff
            .Where(s => string.Equals(s["branchCode"]?.ToString(), code, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var eTable = new DataTable();
        eTable.Columns.Add("UserId", typeof(string));
        eTable.Columns.Add("Employee", typeof(string));
        eTable.Columns.Add("Role", typeof(string));
        foreach (var emp in assigned)
        {
            string uid = emp["userId"]?.ToString() ?? "";
            string roleText = RevCareTheme.FormatRoleDisplayName(emp["baseRole"]?.ToString() ?? emp["role"]?.ToString() ?? "");
            if (!(emp["hasLoginAccount"]?.GetValue<bool>() ?? true))
                roleText += " (Bay Only)";
            if (!string.IsNullOrWhiteSpace(mgrId) && string.Equals(uid, mgrId, StringComparison.OrdinalIgnoreCase))
                roleText += " ★ Manager";
            eTable.Rows.Add(
                uid,
                emp["displayName"]?.ToString() ?? emp["userName"]?.ToString() ?? "",
                roleText);
        }
        branchEmployeesGrid.DataSource = eTable;
        if (branchEmployeesGrid.Columns.Contains("UserId")) branchEmployeesGrid.Columns["UserId"]!.Visible = false;
        if (branchEmployeesGrid.Columns.Contains("Employee"))
        {
            branchEmployeesGrid.Columns["Employee"]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            branchEmployeesGrid.Columns["Employee"]!.FillWeight = 52f;
        }
        if (branchEmployeesGrid.Columns.Contains("Role"))
        {
            branchEmployeesGrid.Columns["Role"]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            branchEmployeesGrid.Columns["Role"]!.FillWeight = 48f;
        }

        UpdateEmployeeActionButtons();
    }

    private void UpdateEmployeeActionButtons()
    {
        var branch = SelectedBranch();
        bool hasBranch = branch != null;
        string code = branch?["branchCode"]?.ToString() ?? "";
        bool hasAssignCandidates = hasBranch && allStaff.Any(s =>
            !IsTenantOwner(s) && !string.Equals(s["branchCode"]?.ToString(), code, StringComparison.OrdinalIgnoreCase));
        bool hasOtherBranches = hasBranch && branches.Any(b =>
            !string.Equals(b["branchCode"]?.ToString(), code, StringComparison.OrdinalIgnoreCase));
        var empRow = branchEmployeesGrid.CurrentRow?.DataBoundItem as DataRowView;
        bool hasEmp = empRow != null;

        btnAssignEmployee.Enabled = hasAssignCandidates;
        btnTransferEmployee.Enabled = hasBranch && hasEmp && hasOtherBranches;
        btnRemoveEmployee.Enabled = hasBranch && hasEmp;
    }

    private List<TenantChoice> BuildManagerChoices()
    {
        var list = new List<TenantChoice> { new("-- No Branch Manager --", "") };
        foreach (var s in allStaff)
        {
            if (!(s["hasLoginAccount"]?.GetValue<bool>() ?? true)) continue;
            string uid = s["userId"]?.ToString() ?? "";
            string name = s["displayName"]?.ToString() ?? s["userName"]?.ToString() ?? uid;
            string role = RevCareTheme.FormatRoleDisplayName(s["baseRole"]?.ToString() ?? s["role"]?.ToString() ?? "");
            string bcode = s["branchCode"]?.ToString() ?? "";
            string tag = string.IsNullOrWhiteSpace(bcode) ? (IsTenantOwner(s) ? "All Branches" : "Unassigned") : bcode;
            list.Add(new($"{name} ({role} • {tag})", uid));
        }
        return list;
    }

    private async Task ShowCreateBranchDialogAsync()
    {
        using var dlg = new TenantEntryForm();
        dlg.Bind(
            "Create New Branch",
            new JsonObject { ["managerUserId"] = "" },
            new()
            {
                new("branchCode", "Branch Code * (e.g. DOWNTOWN)", Required: true),
                new("branchName", "Branch Name *", Required: true),
                new("address", "Address", Required: false),
                new("contactNumber", "Contact Number", Required: false),
                new("managerUserId", "Branch Manager", Kind: "select", Required: false, Choices: BuildManagerChoices())
            },
            async body =>
            {
                string code = (body["branchCode"]?.ToString() ?? "").Trim().ToUpperInvariant();
                string name = (body["branchName"]?.ToString() ?? "").Trim();
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    throw new InvalidOperationException("Branch code and branch name are required.");
                string? mgrId = body["managerUserId"]?.ToString();
                await api.Send("POST", "crm/branches", new JsonObject
                {
                    ["branchCode"] = code,
                    ["branchName"] = name,
                    ["address"] = body["address"]?.ToString()?.Trim() ?? "",
                    ["contactNumber"] = body["contactNumber"]?.ToString()?.Trim() ?? "",
                    ["managerUserId"] = string.IsNullOrWhiteSpace(mgrId) ? null : mgrId
                });
            });

        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            await LoadAsync();
            if (onBranchesChanged != null) await onBranchesChanged();
        }
    }

    private async Task ShowEditBranchDialogAsync()
    {
        var branch = SelectedBranch();
        if (branch == null) return;
        int bid = branch["branchId"]?.GetValue<int>() ?? 0;
        string code = branch["branchCode"]?.ToString() ?? "";
        bool isActive = branch["isActive"]?.GetValue<bool>() ?? true;

        using var dlg = new TenantEntryForm();
        dlg.Bind(
            $"Edit Branch — {code}",
            new JsonObject
            {
                ["branchName"] = branch["branchName"]?.ToString() ?? "",
                ["address"] = branch["address"]?.ToString() ?? "",
                ["contactNumber"] = branch["contactNumber"]?.ToString() ?? "",
                ["managerUserId"] = branch["managerUserId"]?.ToString() ?? ""
            },
            new()
            {
                new("branchName", "Branch Name *", Required: true),
                new("address", "Address", Required: false),
                new("contactNumber", "Contact Number", Required: false),
                new("managerUserId", "Branch Manager", Kind: "select", Required: false, Choices: BuildManagerChoices())
            },
            async body =>
            {
                string name = (body["branchName"]?.ToString() ?? "").Trim();
                if (string.IsNullOrWhiteSpace(name))
                    throw new InvalidOperationException("Branch name is required.");
                string? mgrId = body["managerUserId"]?.ToString();
                await api.Send("PUT", $"crm/branches/{bid}", new JsonObject
                {
                    ["branchName"] = name,
                    ["address"] = body["address"]?.ToString()?.Trim() ?? "",
                    ["contactNumber"] = body["contactNumber"]?.ToString()?.Trim() ?? "",
                    ["managerUserId"] = string.IsNullOrWhiteSpace(mgrId) ? null : mgrId,
                    ["isActive"] = isActive
                });
            });

        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            await LoadAsync();
            if (onBranchesChanged != null) await onBranchesChanged();
        }
    }

    private async Task ToggleSelectedBranchAsync()
    {
        var branch = SelectedBranch();
        if (branch == null) return;
        int bid = branch["branchId"]?.GetValue<int>() ?? 0;
        string name = branch["branchName"]?.ToString() ?? "";
        bool isActive = branch["isActive"]?.GetValue<bool>() ?? true;
        string verb = isActive ? "Deactivate" : "Restore";
        if (MessageBox.Show(this, $"{verb} branch '{name}'?", $"{verb} Branch", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        try
        {
            btnToggleBranch.Enabled = false;
            await api.Send("PUT", $"crm/branches/{bid}", new JsonObject
            {
                ["branchName"] = name,
                ["address"] = branch["address"]?.ToString() ?? "",
                ["contactNumber"] = branch["contactNumber"]?.ToString() ?? "",
                ["managerUserId"] = branch["managerUserId"]?.ToString(),
                ["isActive"] = !isActive
            });
            await LoadAsync();
            if (onBranchesChanged != null) await onBranchesChanged();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, ex.Message, $"{verb} Branch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            if (!IsDisposed) btnToggleBranch.Enabled = true;
        }
    }

    private async Task ShowAssignEmployeeDialogAsync()
    {
        var branch = SelectedBranch();
        if (branch == null) return;
        int bid = branch["branchId"]?.GetValue<int>() ?? 0;
        string code = branch["branchCode"]?.ToString() ?? "";

        var choices = allStaff
            .Where(s => !IsTenantOwner(s) && !string.Equals(s["branchCode"]?.ToString(), code, StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => string.IsNullOrWhiteSpace(s["branchCode"]?.ToString()) ? 0 : 1)
            .ThenBy(s => s["displayName"]?.ToString() ?? "")
            .Select(s =>
            {
                string uid = s["userId"]?.ToString() ?? "";
                string disp = s["displayName"]?.ToString() ?? s["userName"]?.ToString() ?? uid;
                string role = RevCareTheme.FormatRoleDisplayName(s["baseRole"]?.ToString() ?? "");
                if (!(s["hasLoginAccount"]?.GetValue<bool>() ?? true))
                    role += " • Bay Only";
                string cur = s["branchCode"]?.ToString() ?? "";
                string suffix = string.IsNullOrWhiteSpace(cur) ? "Unassigned" : $"Currently in {cur}";
                return new TenantChoice($"{disp} ({role} • {suffix})", uid);
            })
            .ToList();

        if (choices.Count == 0)
        {
            MessageBox.Show(this, "No eligible staff available to assign to this branch.", "Assign / Move Staff", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dlg = new TenantEntryForm();
        dlg.Bind(
            $"Assign / Move Staff into {code}",
            new JsonObject { ["userId"] = choices[0].Value },
            new() { new("userId", "Select Employee", Kind: "select", Required: true, Choices: choices) },
            async body =>
            {
                string uid = body["userId"]?.ToString() ?? "";
                if (!string.IsNullOrWhiteSpace(uid))
                    await MutateBranchEmployeeAsync(bid, uid, "Assign", null);
            });
        dlg.ShowDialog(this);
    }

    private async Task ShowTransferEmployeeDialogAsync()
    {
        var branch = SelectedBranch();
        if (branch == null || branchEmployeesGrid.CurrentRow?.DataBoundItem is not DataRowView drv) return;
        int bid = branch["branchId"]?.GetValue<int>() ?? 0;
        string code = branch["branchCode"]?.ToString() ?? "";
        string uid = drv["UserId"]?.ToString() ?? "";
        string empName = drv["Employee"]?.ToString() ?? "Employee";

        var targets = branches
            .Where(b => !string.Equals(b["branchCode"]?.ToString(), code, StringComparison.OrdinalIgnoreCase))
            .Select(b => new TenantChoice($"{b["branchName"]} ({b["branchCode"]})", b["branchId"]?.ToString() ?? ""))
            .ToList();
        if (targets.Count == 0) return;

        using var dlg = new TenantEntryForm();
        dlg.Bind(
            $"Transfer {empName} to Another Branch",
            new JsonObject { ["targetBranchId"] = targets[0].Value },
            new() { new("targetBranchId", "Destination Branch", Kind: "select", Required: true, Choices: targets) },
            async body =>
            {
                if (int.TryParse(body["targetBranchId"]?.ToString(), out int targetId))
                    await MutateBranchEmployeeAsync(bid, uid, "Transfer", targetId);
            });
        dlg.ShowDialog(this);
    }

    private async Task RemoveEmployeeAsync()
    {
        var branch = SelectedBranch();
        if (branch == null || branchEmployeesGrid.CurrentRow?.DataBoundItem is not DataRowView drv) return;
        int bid = branch["branchId"]?.GetValue<int>() ?? 0;
        string uid = drv["UserId"]?.ToString() ?? "";
        string empName = drv["Employee"]?.ToString() ?? "Employee";
        string code = branch["branchCode"]?.ToString() ?? "";
        if (MessageBox.Show(this, $"Unassign '{empName}' from branch {code}?", "Unassign Staff", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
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
            await LoadAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Branch Employee", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
