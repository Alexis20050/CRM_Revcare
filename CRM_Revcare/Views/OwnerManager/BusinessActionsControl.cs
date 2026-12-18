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

internal sealed class BusinessActionsControl : UserControl
{
    private static readonly Color NavyHeader = Color.FromArgb(30, 58, 95);
    private static readonly Color PageBg = RevCareTheme.AppBg;
    private static readonly Color CardBorder = RevCareTheme.Border;

    private readonly TenantApiClient api;
    private readonly ComboBox statusFilter;
    private readonly ComboBox branchFilter;
    private readonly TextBox txtSearch;
    private readonly Dictionary<int, string> branchCodeById = new();
    private readonly DataGridView grid;
    private readonly Button btnAdd, btnViewDetails, btnUpdateStatus, btnApprove, btnReject, btnPendingApprovals, btnPromo, btnRefresh, btnToggleCharts;
    private readonly Button firstBtn, prevBtn, nextBtn, lastBtn;
    private readonly Label pageInfoLabel;
    private readonly Label[] kpiValues = new Label[5];
    private readonly BusinessIntelligenceControl.InteractiveBiChartPanel retentionChart, csatChart, servicesChart;
    private readonly TableLayoutPanel chartsRow;
    private readonly bool isOwnerManager;

    private List<JsonObject> actions = new();
    private DataTable fullTable = new();
    private int currentPage = 1;
    private int pageSize = 15;
    private int totalPages = 1;
    private string? sortColumn;
    private bool sortAscending = true;
    private bool chartsVisible = true;
    private int? pendingBranchFilterId;

    public BusinessActionsControl(TenantApiClient api, Action? onBackToBi = null)
    {
        this.api = api;
        isOwnerManager = api.Has("Staff.Manage");
        Dock = DockStyle.Fill;
        BackColor = PageBg;
        Padding = new Padding(14, 10, 14, 12);

        // 1. Two-row responsive toolbar card (prevents clipping on 1024-1280px screens)
        var toolbarCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 88,
            BackColor = Color.White,
            Padding = new Padding(10, 6, 10, 6)
        };
        toolbarCard.Paint += DrawBorder;

        var filterRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 38,
            WrapContents = false,
            BackColor = Color.White,
            Margin = new Padding(0)
        };

        var actionRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 38,
            WrapContents = false,
            BackColor = Color.White,
            Margin = new Padding(0)
        };

        if (onBackToBi != null)
        {
            var btnBack = new Button { Text = "← Back to BI", Size = new Size(106, 32), Margin = new Padding(0, 2, 8, 2) };
            RevCareTheme.StyleSecondaryButton(btnBack);
            btnBack.Height = 32;
            btnBack.Click += (_, _) => onBackToBi();
            filterRow.Controls.Add(btnBack);
        }

        txtSearch = new TextBox
        {
            Width = 225,
            Font = new Font("Segoe UI", 9.25F),
            Margin = new Padding(0, 4, 8, 2),
            PlaceholderText = "Search finding, action, staff, reason..."
        };
        txtSearch.TextChanged += (_, _) => RenderGrid();

        statusFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 4, 8, 2) };
        statusFilter.Items.AddRange(["All Statuses", "Pending Approval", "Planned", "In Progress", "Completed", "Rejected"]);
        statusFilter.SelectedIndex = 0;

        branchFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 185, DropDownWidth = 270, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 4, 8, 2), Visible = false };
        branchFilter.Items.Add("All Branches");
        branchFilter.SelectedIndex = 0;
        branchFilter.SelectedIndexChanged += (_, _) => { RenderGrid(); _ = LoadEvidenceGraphsAsync(); };
        if (api.HasModule("Branching") && string.IsNullOrWhiteSpace(api.BranchCode))
            _ = LoadBranchesAsync();

        btnPendingApprovals = new Button
        {
            Text = "Pending Review (0)",
            Size = new Size(138, 32),
            Margin = new Padding(0, 2, 8, 2),
            Visible = isOwnerManager,
            BackColor = Color.FromArgb(245, 158, 11),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnPendingApprovals.FlatAppearance.BorderSize = 0;

        btnToggleCharts = new Button { Text = "Hide Evidence Graphs", Size = new Size(148, 32), Margin = new Padding(0, 2, 6, 2) };
        btnRefresh = new Button { Text = "Refresh", Size = new Size(80, 32), Margin = new Padding(0, 2, 0, 2) };
        RevCareTheme.StyleSecondaryButton(btnToggleCharts);
        RevCareTheme.StyleSecondaryButton(btnRefresh);
        btnToggleCharts.Height = 32;
        btnRefresh.Height = 32;

        filterRow.Controls.AddRange([txtSearch, statusFilter, branchFilter, btnPendingApprovals, btnToggleCharts, btnRefresh]);

        btnAdd = new Button
        {
            Text = isOwnerManager ? "+ Document BI Action" : "+ Request BI Action",
            Size = new Size(160, 32),
            Margin = new Padding(0, 2, 6, 2),
            Visible = api.HasFeature("Btn.Bi.CreateAction")
        };
        btnPromo = new Button
        {
            Text = "+ Promotion",
            Size = new Size(106, 32),
            Margin = new Padding(0, 2, 10, 2),
            Visible = isOwnerManager && api.HasFeature("Btn.Bi.CreateAction")
        };
        btnApprove = new Button { Text = "Approve Plan", Size = new Size(112, 32), Margin = new Padding(0, 2, 6, 2), Visible = isOwnerManager, Enabled = false };
        btnReject = new Button { Text = "Reject", Size = new Size(80, 32), Margin = new Padding(0, 2, 6, 2), Visible = isOwnerManager, Enabled = false };
        btnUpdateStatus = new Button { Text = "Update Progress", Size = new Size(124, 32), Margin = new Padding(0, 2, 6, 2), Enabled = false };
        btnViewDetails = new Button { Text = "Full Details", Size = new Size(98, 32), Margin = new Padding(0, 2, 0, 2), Enabled = false };

        RevCareTheme.StylePrimaryButton(btnAdd);
        RevCareTheme.StyleSecondaryButton(btnPromo);
        RevCareTheme.StyleCompletionButton(btnApprove);
        RevCareTheme.StyleDangerButton(btnReject);
        RevCareTheme.StyleSecondaryButton(btnUpdateStatus);
        RevCareTheme.StyleSecondaryButton(btnViewDetails);
        foreach (var b in new[] { btnAdd, btnPromo, btnApprove, btnReject, btnUpdateStatus, btnViewDetails })
            b.Height = 32;

        actionRow.Controls.AddRange([btnAdd, btnPromo, btnApprove, btnReject, btnUpdateStatus, btnViewDetails]);

        toolbarCard.Controls.Add(actionRow);
        toolbarCard.Controls.Add(filterRow);

        // 2. Five clickable KPI summary cards (including Pending Approval queue)
        var kpiRow = new TableLayoutPanel { Dock = DockStyle.Top, Height = 68, ColumnCount = 5, Padding = new Padding(0, 6, 0, 6), BackColor = PageBg };
        for (int i = 0; i < 5; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        var kpiDefs = new (string Title, string StatusTarget, Color Accent)[]
        {
            ("Total BI Actions", "All Statuses", NavyHeader),
            ("Pending Approval", "Pending Approval", Color.FromArgb(217, 119, 6)),
            ("Planned", "Planned", Color.FromArgb(37, 99, 235)),
            ("In Progress", "In Progress", Color.FromArgb(79, 70, 229)),
            ("Completed", "Completed", Color.FromArgb(22, 163, 74))
        };
        for (int i = 0; i < 5; i++)
        {
            string statusTarget = kpiDefs[i].StatusTarget;
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Cursor = Cursors.Hand,
                Margin = new Padding(i == 0 ? 0 : 4, 0, i == 4 ? 0 : 4, 0)
            };
            card.Paint += DrawBorder;
            var stripe = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = kpiDefs[i].Accent };
            var lblT = new Label { Text = kpiDefs[i].Title, Location = new Point(12, 6), AutoSize = true, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 8.25F, FontStyle.Bold), ForeColor = RevCareTheme.TextSecondary };
            var lblV = new Label { Text = "0", Location = new Point(12, 23), AutoSize = true, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 14F, FontStyle.Bold), ForeColor = RevCareTheme.TextPrimary };
            kpiValues[i] = lblV;
            void JumpKpi(object? _, EventArgs __) => SelectStatusFilter(statusTarget);
            card.Click += JumpKpi; lblT.Click += JumpKpi; lblV.Click += JumpKpi;
            card.Controls.AddRange([lblV, lblT, stripe]);
            kpiRow.Controls.Add(card, i, 0);
        }

        // 3. Collapsible Evidence Graphs Strip
        chartsRow = new TableLayoutPanel { Dock = DockStyle.Top, Height = 152, ColumnCount = 3, Padding = new Padding(0, 0, 0, 8), BackColor = PageBg };
        for (int i = 0; i < 3; i++) chartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        async Task ProposeFromChart(string finding, string action, string target, string reason)
        {
            if (await PlanBActionDialogs.ShowDocumentBiActionAsync(this, api, finding, action, target, reason))
                await LoadAsync();
        }
        retentionChart = new BusinessIntelligenceControl.InteractiveBiChartPanel(
            "90-Day Return Rate Trend (%)",
            "Click chart to propose a retention BI action",
            BusinessIntelligenceControl.BiChartKind.Line,
            _ => { },
            () => ProposeFromChart("Low customer retention", "Create customer follow-up", "90-Day Eligible Customers", "Improve repeat customer visits based on retention trend."),
            showHeaderAction: false) { Margin = new Padding(0, 0, 4, 0) };
        csatChart = new BusinessIntelligenceControl.InteractiveBiChartPanel(
            "Customer Satisfaction / CSAT (%)",
            "Click chart to propose a CSAT recovery action",
            BusinessIntelligenceControl.BiChartKind.Line,
            _ => { },
            () => ProposeFromChart("Low satisfaction", "Create customer recovery action", "Recent Detractors (<=3★)", "Recover dissatisfied customers highlighted by CSAT trend."),
            showHeaderAction: false) { Margin = new Padding(4, 0, 4, 0) };
        servicesChart = new BusinessIntelligenceControl.InteractiveBiChartPanel(
            "Top Requested Services (Volume)",
            "Click chart to propose a service bundle action",
            BusinessIntelligenceControl.BiChartKind.HorizontalBar,
            _ => { },
            () => ProposeFromChart("High service demand", "Create service bundle", "Repeat Workshop Visitors", "Capitalize on top requested services with cross-sell bundles."),
            showHeaderAction: false) { Margin = new Padding(4, 0, 0, 0) };
        chartsRow.Controls.Add(retentionChart, 0, 0);
        chartsRow.Controls.Add(csatChart, 1, 0);
        chartsRow.Controls.Add(servicesChart, 2, 0);

        // 4. Main DataGridView Card with Pagination (full available height for multi-row scanning)
        var gridCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        gridCard.Paint += DrawBorder;
        var cardHdr = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = NavyHeader, Padding = new Padding(12, 0, 12, 0) };
        cardHdr.Controls.Add(new Label
        {
            Text = "Documented Business Intelligence Actions & Approval Queue",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.25F, FontStyle.Bold),
            UseMnemonic = false
        });
        cardHdr.Controls.Add(new Label
        {
            Text = isOwnerManager ? "Double-click row to inspect • Click 'Pending Review' for pop-up approval queue" : "Double-click any row to inspect details & notes",
            Dock = DockStyle.Right,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.25F),
            UseMnemonic = false
        });

        grid = new BufferedDataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            RowHeadersVisible = false,
            BorderStyle = BorderStyle.None,
            EnableHeadersVisualStyles = false,
            GridColor = Color.FromArgb(236, 240, 246),
            ColumnHeadersHeight = 34,
            RowTemplate = { Height = 32 },
            ShowCellToolTips = true
        };
        grid.ColumnHeadersDefaultCellStyle.BackColor = RevCareTheme.GridHeader;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = NavyHeader;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        grid.DefaultCellStyle.SelectionBackColor = RevCareTheme.SelectedRow;
        grid.DefaultCellStyle.SelectionForeColor = RevCareTheme.TextPrimary;
        grid.AlternatingRowsDefaultCellStyle.BackColor = RevCareTheme.AltRow;
        grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = RevCareTheme.SelectedRow;
        grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = RevCareTheme.TextPrimary;
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || grid.Columns[e.ColumnIndex].Name != "Status" || e.CellStyle == null) return;
            string st = e.Value?.ToString() ?? "";
            (e.CellStyle.BackColor, e.CellStyle.ForeColor) = GetStatusColors(st);
            e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        };
        grid.ColumnHeaderMouseClick += (_, e) =>
        {
            if (e.ColumnIndex < 0 || e.ColumnIndex >= grid.Columns.Count) return;
            string col = grid.Columns[e.ColumnIndex].Name;
            if (string.Equals(sortColumn, col, StringComparison.OrdinalIgnoreCase))
                sortAscending = !sortAscending;
            else
            {
                sortColumn = col;
                sortAscending = true;
            }
            currentPage = 1;
            RenderPage();
        };

        var pagerBar = TableViewHelper.CreatePagerBar(
            () => { if (currentPage != 1) { currentPage = 1; RenderPage(); } },
            () => { if (currentPage > 1) { currentPage--; RenderPage(); } },
            () => { if (currentPage < totalPages) { currentPage++; RenderPage(); } },
            () => { if (currentPage != totalPages) { currentPage = totalPages; RenderPage(); } },
            out firstBtn, out prevBtn, out pageInfoLabel, out nextBtn, out lastBtn,
            pageSize,
            newSize =>
            {
                pageSize = newSize;
                currentPage = 1;
                RenderPage();
            },
            new[] { 10, 15, 20, 25, 50 });
        grid.SizeChanged += (_, _) => TableViewHelper.FitRowsToViewport(grid, pageSize);

        gridCard.Controls.Add(grid);
        gridCard.Controls.Add(pagerBar);
        gridCard.Controls.Add(cardHdr);

        Controls.Add(gridCard);
        Controls.Add(chartsRow);
        Controls.Add(kpiRow);
        Controls.Add(toolbarCard);

        // Events
        statusFilter.SelectedIndexChanged += (_, _) => RenderGrid();
        btnToggleCharts.Click += (_, _) =>
        {
            chartsVisible = !chartsVisible;
            chartsRow.Visible = chartsVisible;
            btnToggleCharts.Text = chartsVisible ? "Hide Evidence Graphs" : "Show Evidence Graphs";
        };
        grid.SelectionChanged += (_, _) => SyncSelectionUi();
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) ShowSelectedActionDetails(); };
        btnPendingApprovals.Click += async (_, _) => await ShowPendingApprovalsPopupAsync();
        btnApprove.Click += async (_, _) => await ReviewSelectedActionAsync(true);
        btnReject.Click += async (_, _) => await ReviewSelectedActionAsync(false);
        btnViewDetails.Click += (_, _) => ShowSelectedActionDetails();
        btnUpdateStatus.Click += async (_, _) => await UpdateSelectedOutcomeAsync();
        btnRefresh.Click += async (_, _) => await LoadAsync();
        btnAdd.Click += async (_, _) =>
        {
            if (await PlanBActionDialogs.ShowDocumentBiActionAsync(this, api))
                await LoadAsync();
        };
        btnPromo.Click += async (_, _) =>
        {
            if (await PlanBActionDialogs.ShowCreatePromotionAsync(this, api))
                RevCareTheme.ShowStatusDialog(
                    this,
                    "Promotion Created",
                    "Targeted promotion created successfully.",
                    "ACTIVE / QUEUED",
                    RevCareTheme.SuccessBg,
                    RevCareTheme.Success,
                    null,
                    "The campaign is now available in Manage Loyalty & Promotions.");
        };
    }

    public void SelectStatusFilter(string statusText)
    {
        int idx = statusFilter.Items.IndexOf(statusText);
        if (idx >= 0) statusFilter.SelectedIndex = idx;
    }

    public void SelectBranchFilter(int? branchId)
    {
        pendingBranchFilterId = branchId is > 0 ? branchId : null;
        ApplyPendingBranchSelection();
    }

    private void ApplyPendingBranchSelection()
    {
        if (branchFilter.Items.Count == 0) return;
        if (!pendingBranchFilterId.HasValue)
        {
            if (branchFilter.SelectedIndex != 0) branchFilter.SelectedIndex = 0;
            return;
        }
        for (int i = 0; i < branchFilter.Items.Count; i++)
        {
            if (branchFilter.Items[i] is ActionBranchOption bo && bo.BranchId == pendingBranchFilterId.Value)
            {
                if (branchFilter.SelectedIndex != i) branchFilter.SelectedIndex = i;
                return;
            }
        }
        if (branchFilter.SelectedIndex != 0) branchFilter.SelectedIndex = 0;
    }

    private static (Color Bg, Color Fg) GetStatusColors(string status) => status switch
    {
        "Pending Approval" => (RevCareTheme.WarningBg, Color.FromArgb(146, 64, 14)),
        "Rejected" => (RevCareTheme.DangerBg, Color.FromArgb(153, 27, 27)),
        "Planned" => (Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175)),
        "In Progress" => (Color.FromArgb(224, 231, 255), Color.FromArgb(55, 48, 163)),
        "Completed" => (RevCareTheme.SuccessBg, RevCareTheme.Success),
        _ => (Color.White, RevCareTheme.TextPrimary)
    };

    private JsonObject? SelectedAction
    {
        get
        {
            if (grid.CurrentRow?.DataBoundItem is DataRowView drv && int.TryParse(drv["ActionId"]?.ToString(), out int id))
                return actions.FirstOrDefault(a => a["actionId"]?.GetValue<int>() == id);
            return null;
        }
    }

    private string FormatBranch(JsonObject a)
    {
        int bid = a["branchId"]?.GetValue<int>() ?? 0;
        return branchCodeById.GetValueOrDefault(bid, bid > 0 ? $"BR-{bid}" : "MAIN");
    }

    private void SyncSelectionUi()
    {
        var sel = SelectedAction;
        bool hasSel = sel != null;
        string st = sel?["status"]?.ToString() ?? "";
        bool isPending = hasSel && string.Equals(st, "Pending Approval", StringComparison.OrdinalIgnoreCase);

        btnViewDetails.Enabled = hasSel;
        btnUpdateStatus.Enabled = hasSel && (isOwnerManager || (!isPending && !string.Equals(st, "Rejected", StringComparison.OrdinalIgnoreCase)));
        btnApprove.Enabled = isOwnerManager && isPending;
        btnReject.Enabled = isOwnerManager && isPending;
    }

    public async Task ShowPendingApprovalsPopupAsync()
    {
        int selectedBranchId = branchFilter.Visible && branchFilter.SelectedItem is ActionBranchOption bo ? bo.BranchId : 0;
        string branchScopeLabel = selectedBranchId > 0 && branchFilter.SelectedItem is ActionBranchOption opt ? opt.Display : "All Branches";
        List<JsonObject> GetPendingItems() => actions
            .Where(a => string.Equals(a["status"]?.ToString(), "Pending Approval", StringComparison.OrdinalIgnoreCase))
            .Where(a => selectedBranchId <= 0 || (a["branchId"]?.GetValue<int>() ?? 0) == selectedBranchId)
            .OrderByDescending(a => a["actionId"]?.GetValue<int>() ?? 0)
            .ToList();

        var pending = GetPendingItems();
        if (pending.Count == 0)
        {
            string scopeMsg = selectedBranchId > 0
                ? $"No pending BI action requests await approval for {branchScopeLabel} right now."
                : "No pending BI action requests await approval right now.";
            RevCareTheme.ShowStatusDialog(
                this,
                "Pending BI Action Requests",
                scopeMsg,
                "ALL CAUGHT UP",
                RevCareTheme.SuccessBg,
                RevCareTheme.Success,
                null,
                "Click '+ Document BI Action' to log a new plan, switch branch to 'All Branches', or inspect Planned/Completed actions.");
            return;
        }

        using var dlg = new Form
        {
            Text = $"Pending BI Action Requests — {branchScopeLabel}",
            ClientSize = new Size(920, 560),
            MinimumSize = new Size(780, 480),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.Sizable,
            MaximizeBox = true,
            MinimizeBox = false,
            BackColor = PageBg,
            Font = new Font("Segoe UI", 9.25F)
        };

        var header = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = NavyHeader, Padding = new Padding(18, 0, 18, 0) };
        var lblQueuePill = new Label
        {
            Text = $"{pending.Count} PENDING",
            Dock = DockStyle.Right,
            Width = 132,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = RevCareTheme.WarningBg,
            ForeColor = Color.FromArgb(146, 64, 14),
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            UseMnemonic = false
        };
        header.Controls.Add(new Label
        {
            Text = $"Pending BI Action Requests — {branchScopeLabel}",
            Dock = DockStyle.Fill,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11.25F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        });
        header.Controls.Add(lblQueuePill);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            BackColor = PageBg,
            SplitterWidth = 10,
            Padding = new Padding(12, 12, 12, 10)
        };
        void SyncPopupSplit()
        {
            if (split.Width < 680) return;
            split.Panel1MinSize = 310;
            split.Panel2MinSize = 340;
            int target = Math.Clamp((int)(split.Width * 0.45), split.Panel1MinSize, split.Width - split.Panel2MinSize);
            if (split.SplitterDistance != target) split.SplitterDistance = target;
        }
        split.HandleCreated += (_, _) => SyncPopupSplit();
        split.SizeChanged += (_, _) => SyncPopupSplit();

        // Left: Full list of pending BI requests
        var leftCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        leftCard.Paint += DrawBorder;
        var leftHdr = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = RevCareTheme.GridHeader, Padding = new Padding(10, 0, 10, 0) };
        leftHdr.Controls.Add(new Label
        {
            Text = "Select Pending Request",
            Dock = DockStyle.Fill,
            ForeColor = NavyHeader,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        });

        var qGrid = new BufferedDataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            RowHeadersVisible = false,
            BorderStyle = BorderStyle.None,
            EnableHeadersVisualStyles = false,
            GridColor = Color.FromArgb(236, 240, 246),
            ColumnHeadersHeight = 32,
            RowTemplate = { Height = 34 }
        };
        qGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        qGrid.ColumnHeadersDefaultCellStyle.ForeColor = NavyHeader;
        qGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
        qGrid.DefaultCellStyle.SelectionBackColor = RevCareTheme.SelectedRow;
        qGrid.DefaultCellStyle.SelectionForeColor = RevCareTheme.TextPrimary;
        leftCard.Controls.Add(qGrid);
        leftCard.Controls.Add(leftHdr);

        // Right: Selected request details + Owner review controls
        var rightCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(14, 12, 14, 12) };
        rightCard.Paint += DrawBorder;

        var lblSelTitle = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextPrimary,
            AutoEllipsis = true,
            UseMnemonic = false
        };
        var lblSelMeta = new Label
        {
            Dock = DockStyle.Top,
            Height = 40,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextSecondary,
            UseMnemonic = false
        };
        var lblReasonCap = new Label
        {
            Text = "Documented Reason / Justification",
            Dock = DockStyle.Top,
            Height = 20,
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            ForeColor = NavyHeader
        };
        var txtReason = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = RevCareTheme.AltRow,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9.25F)
        };
        var reviewPanel = new Panel { Dock = DockStyle.Bottom, Height = 154, Padding = new Padding(0, 10, 0, 0), BackColor = Color.White };
        var lblNotesCap = new Label
        {
            Text = "Owner Review Notes (required when rejecting)",
            Dock = DockStyle.Top,
            Height = 20,
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextPrimary
        };
        var txtNotes = new TextBox
        {
            Dock = DockStyle.Top,
            Height = 64,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Segoe UI", 9.25F),
            PlaceholderText = "Optional approval note, or explain rejection reason for staff..."
        };
        var lblErr = new Label
        {
            Dock = DockStyle.Top,
            Height = 20,
            Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
            ForeColor = RevCareTheme.Danger
        };
        var actionBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 40,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.White
        };
        var btnCloseQ = new Button { Text = "Close", Size = new Size(88, 34), DialogResult = DialogResult.Cancel, Margin = new Padding(6, 0, 0, 0) };
        var btnRejectQ = new Button { Text = "Reject Request", Size = new Size(126, 34), Margin = new Padding(6, 0, 0, 0) };
        var btnApproveQ = new Button { Text = "✓ Approve Plan", Size = new Size(140, 34), Margin = new Padding(0) };
        RevCareTheme.StyleSecondaryButton(btnCloseQ);
        RevCareTheme.StyleDangerButton(btnRejectQ);
        RevCareTheme.StyleCompletionButton(btnApproveQ);
        btnCloseQ.Height = 34;
        btnRejectQ.Height = 34;
        btnApproveQ.Height = 34;
        actionBar.Controls.AddRange([btnCloseQ, btnRejectQ, btnApproveQ]);
        reviewPanel.Controls.Add(actionBar);
        reviewPanel.Controls.Add(lblErr);
        reviewPanel.Controls.Add(txtNotes);
        reviewPanel.Controls.Add(lblNotesCap);

        rightCard.Controls.Add(txtReason);
        rightCard.Controls.Add(lblReasonCap);
        rightCard.Controls.Add(lblSelMeta);
        rightCard.Controls.Add(lblSelTitle);
        rightCard.Controls.Add(reviewPanel);

        split.Panel1.Controls.Add(leftCard);
        split.Panel2.Controls.Add(rightCard);

        var footerBar = new Panel { Dock = DockStyle.Bottom, Height = 44, BackColor = Color.White, Padding = new Padding(14, 6, 14, 6) };
        footerBar.Paint += (_, pe) =>
        {
            using var pen = new Pen(CardBorder, 1);
            pe.Graphics.DrawLine(pen, 0, 0, footerBar.Width, 0);
        };
        var btnFilterMainGrid = new Button { Text = "Filter Main Table to Pending Only", Size = new Size(220, 30), Dock = DockStyle.Left };
        RevCareTheme.StyleSecondaryButton(btnFilterMainGrid);
        btnFilterMainGrid.Height = 30;
        btnFilterMainGrid.Click += (_, _) =>
        {
            SelectStatusFilter("Pending Approval");
            dlg.Close();
        };
        footerBar.Controls.Add(btnFilterMainGrid);

        void BindPendingGrid(int? preferActionId = null)
        {
            pending = GetPendingItems();
            lblQueuePill.Text = $"{pending.Count} PENDING";
            var dt = new DataTable();
            dt.Columns.Add("ActionId", typeof(int));
            if (branchCodeById.Count > 1) dt.Columns.Add("Branch", typeof(string));
            dt.Columns.Add("Finding & Action", typeof(string));
            dt.Columns.Add("Submitted By", typeof(string));
            foreach (var p in pending)
            {
                int aid = p["actionId"]?.GetValue<int>() ?? 0;
                string staff = string.IsNullOrWhiteSpace(p["responsibleStaff"]?.ToString())
                    ? (p["createdBy"]?.ToString() ?? "Staff")
                    : p["responsibleStaff"]!.ToString();
                string summary = $"#{aid} • {p["sourceFinding"]} → {p["systemAction"]}";
                if (branchCodeById.Count > 1) dt.Rows.Add(aid, FormatBranch(p), summary, staff);
                else dt.Rows.Add(aid, summary, staff);
            }
            qGrid.DataSource = dt;
            if (qGrid.Columns["ActionId"] is { } idCol) idCol.Visible = false;
            if (qGrid.Columns["Branch"] is { } bCol) bCol.FillWeight = 20;
            if (qGrid.Columns["Finding & Action"] is { } fCol) fCol.FillWeight = 52;
            if (qGrid.Columns["Submitted By"] is { } sCol) sCol.FillWeight = 28;

            if (qGrid.Rows.Count > 0)
            {
                int pickRow = 0;
                if (preferActionId.HasValue)
                {
                    for (int r = 0; r < qGrid.Rows.Count; r++)
                    {
                        if (qGrid.Rows[r].Cells["ActionId"]?.Value is int idVal && idVal == preferActionId.Value)
                        {
                            pickRow = r;
                            break;
                        }
                    }
                }
                qGrid.ClearSelection();
                qGrid.Rows[pickRow].Selected = true;
                qGrid.CurrentCell = qGrid.Rows[pickRow].Cells.Cast<DataGridViewCell>().First(c => c.Visible);
            }
            SyncQueueSelection();
        }

        JsonObject? SelectedPending()
        {
            if (qGrid.CurrentRow?.DataBoundItem is DataRowView drv && int.TryParse(drv["ActionId"]?.ToString(), out int aid))
                return pending.FirstOrDefault(a => a["actionId"]?.GetValue<int>() == aid);
            return null;
        }

        void SyncQueueSelection()
        {
            var act = SelectedPending();
            lblErr.Text = "";
            if (act == null)
            {
                lblSelTitle.Text = "No pending requests";
                lblSelMeta.Text = "";
                txtReason.Text = "";
                btnApproveQ.Enabled = false;
                btnRejectQ.Enabled = false;
                return;
            }
            int aid = act["actionId"]?.GetValue<int>() ?? 0;
            lblSelTitle.Text = $"#{aid} • {act["sourceFinding"]} → {act["systemAction"]}";
            string br = branchCodeById.Count > 1 ? $"Branch: {FormatBranch(act)}  •  " : "";
            string target = string.IsNullOrWhiteSpace(act["targetGroup"]?.ToString()) ? "General" : act["targetGroup"]!.ToString();
            string staff = string.IsNullOrWhiteSpace(act["responsibleStaff"]?.ToString()) ? (act["createdBy"]?.ToString() ?? "Staff") : act["responsibleStaff"]!.ToString();
            string created = RevCareTheme.FormatUtcTimestamp(act["createdAtUtc"]?.ToString(), "—");
            lblSelMeta.Text = $"{br}Target: {target}\r\nStaff: {staff}  •  Created: {created}";
            txtReason.Text = act["reason"]?.ToString() ?? "";
            txtNotes.Text = "";
            btnApproveQ.Enabled = isOwnerManager;
            btnRejectQ.Enabled = isOwnerManager;
        }

        qGrid.SelectionChanged += (_, _) => SyncQueueSelection();

        async Task DecideFromQueueAsync(bool approve)
        {
            var act = SelectedPending();
            if (act == null) return;
            int aid = act["actionId"]?.GetValue<int>() ?? 0;
            string notes = txtNotes.Text.Trim();
            if (!approve && string.IsNullOrWhiteSpace(notes))
            {
                lblErr.Text = "Please enter a rejection reason before rejecting.";
                txtNotes.Focus();
                return;
            }
            btnApproveQ.Enabled = false;
            btnRejectQ.Enabled = false;
            lblErr.Text = "";
            try
            {
                await api.ReviewBusinessActionAsync(aid, approve, string.IsNullOrWhiteSpace(notes) ? null : notes, act["rowVersion"]);
                string sysAct = act["systemAction"]?.ToString() ?? "";
                string reason = act["reason"]?.ToString() ?? "";
                await LoadAsync();
                await ShowReviewDecisionDialogAsync(aid, sysAct, reason, approve);
                BindPendingGrid();
                if (pending.Count == 0)
                    dlg.Close();
            }
            catch (Exception ex)
            {
                lblErr.Text = ex.Message;
                btnApproveQ.Enabled = isOwnerManager;
                btnRejectQ.Enabled = isOwnerManager;
            }
        }

        btnApproveQ.Click += async (_, _) => await DecideFromQueueAsync(true);
        btnRejectQ.Click += async (_, _) => await DecideFromQueueAsync(false);

        int? initialId = SelectedAction is { } curSel && string.Equals(curSel["status"]?.ToString(), "Pending Approval", StringComparison.OrdinalIgnoreCase)
            ? curSel["actionId"]?.GetValue<int>()
            : null;
        BindPendingGrid(initialId);

        dlg.CancelButton = btnCloseQ;
        dlg.Controls.Add(split);
        dlg.Controls.Add(footerBar);
        dlg.Controls.Add(header);
        dlg.ShowDialog(this);
    }

    private void ShowSelectedActionDetails()
    {
        var act = SelectedAction;
        if (act == null) return;
        int id = act["actionId"]?.GetValue<int>() ?? 0;
        string st = act["status"]?.ToString() ?? "";
        bool isPending = string.Equals(st, "Pending Approval", StringComparison.OrdinalIgnoreCase);

        using var dlg = new Form
        {
            Text = $"BI Action #{id} — {act["systemAction"]}",
            ClientSize = new Size(620, 500),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = Color.White
        };

        var header = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = NavyHeader, Padding = new Padding(16, 10, 16, 10) };
        var (pillBg, pillFg) = GetStatusColors(st);
        var hdrPill = new Label
        {
            Text = st.ToUpperInvariant(),
            Dock = DockStyle.Right,
            Width = 140,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = pillBg,
            ForeColor = pillFg,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold)
        };
        header.Controls.Add(new Label
        {
            Text = $"{act["sourceFinding"]} → {act["systemAction"]}",
            Dock = DockStyle.Fill,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        });
        header.Controls.Add(hdrPill);

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 14, 18, 12), AutoScroll = true, BackColor = Color.White };
        var metaGrid = new TableLayoutPanel { Dock = DockStyle.Top, Height = 96, ColumnCount = 2, RowCount = 3, BackColor = RevCareTheme.AltRow, Padding = new Padding(10) };
        metaGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        metaGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        void AddMeta(string lbl, string val, int col, int row)
        {
            metaGrid.Controls.Add(new Label
            {
                Text = $"{lbl}: {val}",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9F),
                ForeColor = RevCareTheme.TextPrimary,
                AutoEllipsis = true,
                UseMnemonic = false
            }, col, row);
        }
        AddMeta("Branch", FormatBranch(act), 0, 0);
        AddMeta("Responsible Staff", act["responsibleStaff"]?.ToString() ?? "—", 1, 0);
        AddMeta("Target Group", string.IsNullOrWhiteSpace(act["targetGroup"]?.ToString()) ? "—" : act["targetGroup"]!.ToString(), 0, 1);
        AddMeta("Created", RevCareTheme.FormatUtcTimestamp(act["createdAtUtc"]?.ToString(), "—"), 1, 1);
        AddMeta("Submitted By", act["createdBy"]?.ToString() ?? "—", 0, 2);
        AddMeta("Reviewed By", string.IsNullOrWhiteSpace(act["reviewedBy"]?.ToString()) ? "Awaiting Review" : $"{act["reviewedBy"]} ({RevCareTheme.FormatUtcTimestamp(act["reviewedAtUtc"]?.ToString(), "—")})", 1, 2);

        var txtBody = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5F),
            Text =
                $"Documented Reason:\r\n{act["reason"]}\r\n\r\n" +
                $"Review Notes:\r\n{(string.IsNullOrWhiteSpace(act["reviewNotes"]?.ToString()) ? "None recorded." : act["reviewNotes"]!.ToString())}\r\n\r\n" +
                $"Actual Outcome:\r\n{(string.IsNullOrWhiteSpace(act["actualOutcome"]?.ToString()) ? "Not recorded yet." : act["actualOutcome"]!.ToString())}"
        };
        var bodySpacer = new Panel { Dock = DockStyle.Top, Height = 10 };
        body.Controls.Add(txtBody);
        body.Controls.Add(bodySpacer);
        body.Controls.Add(metaGrid);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = RevCareTheme.AltRow, Padding = new Padding(16, 8, 16, 8) };
        var footerButtons = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 440, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = RevCareTheme.AltRow };
        var btnClose = new Button { Text = "Close", Size = new Size(88, 34), DialogResult = DialogResult.Cancel, Margin = new Padding(6, 0, 0, 0) };
        RevCareTheme.StyleSecondaryButton(btnClose);
        btnClose.Height = 34;
        footerButtons.Controls.Add(btnClose);

        bool decidedInModal = false;
        if (isOwnerManager && isPending)
        {
            var btnModalReject = new Button { Text = "Reject Request", Size = new Size(124, 34), Margin = new Padding(6, 0, 0, 0) };
            var btnModalApprove = new Button { Text = "✓ Approve Plan", Size = new Size(134, 34), Margin = new Padding(0) };
            RevCareTheme.StyleDangerButton(btnModalReject);
            RevCareTheme.StyleCompletionButton(btnModalApprove);
            btnModalReject.Height = 34;
            btnModalApprove.Height = 34;
            btnModalApprove.Click += async (_, _) =>
            {
                dlg.Close();
                if (await ReviewSelectedActionAsync(true)) decidedInModal = true;
            };
            btnModalReject.Click += async (_, _) =>
            {
                dlg.Close();
                if (await ReviewSelectedActionAsync(false)) decidedInModal = true;
            };
            footerButtons.Controls.Add(btnModalReject);
            footerButtons.Controls.Add(btnModalApprove);
        }
        footer.Controls.Add(footerButtons);

        dlg.CancelButton = btnClose;
        dlg.Controls.Add(body);
        dlg.Controls.Add(footer);
        dlg.Controls.Add(header);
        dlg.ShowDialog(this);
        if (decidedInModal) _ = LoadAsync();
    }

    public async Task LoadAsync()
    {
        UseWaitCursor = true;
        btnRefresh.Enabled = false;
        try
        {
            var node = await api.Send("GET", "crm/bi/actions");
            actions = node is JsonArray arr ? arr.OfType<JsonObject>().ToList() : new();
            RenderGrid();
            _ = LoadEvidenceGraphsAsync();
        }
        finally
        {
            UseWaitCursor = false;
            btnRefresh.Enabled = true;
        }
    }

    private async Task LoadEvidenceGraphsAsync()
    {
        try
        {
            int selectedBranchId = branchFilter.Visible && branchFilter.SelectedItem is ActionBranchOption bo ? bo.BranchId : 0;
            string url = selectedBranchId > 0 ? $"crm/bi/actions/evidence?branchId={selectedBranchId}" : "crm/bi/actions/evidence";
            if (await api.Send("GET", url) is not JsonObject ev || IsDisposed) return;

            var retData = (ev["retentionTrend"] as JsonArray)?.OfType<JsonObject>()
                .Select(x => new BusinessIntelligenceControl.ChartDatum(
                    x["label"]?.ToString() ?? "",
                    x["returnRatePct"]?.GetValue<double>() ?? 0.0,
                    $"{x["returnRatePct"]?.GetValue<double>() ?? 0:0.#}%",
                    Color.FromArgb(22, 163, 74)))
                .ToList() ?? new();
            retentionChart.SetData(retData, centerLabel: null);

            var csatData = (ev["csatTrend"] as JsonArray)?.OfType<JsonObject>()
                .Select(x => new BusinessIntelligenceControl.ChartDatum(
                    x["label"]?.ToString() ?? "",
                    x["csatPct"]?.GetValue<double>() ?? 0.0,
                    $"{x["csatPct"]?.GetValue<double>() ?? 0:0.#}%",
                    Color.FromArgb(37, 99, 235)))
                .ToList() ?? new();
            csatChart.SetData(csatData, centerLabel: null);

            var barColors = new[] { NavyHeader, Color.FromArgb(37, 99, 235), Color.FromArgb(14, 165, 233), Color.FromArgb(22, 163, 74), Color.FromArgb(124, 58, 237) };
            var svcData = (ev["topServices"] as JsonArray)?.OfType<JsonObject>()
                .Select((x, idx) => new BusinessIntelligenceControl.ChartDatum(
                    x["serviceName"]?.ToString() ?? "Service",
                    x["count"]?.GetValue<int>() ?? 0,
                    $"{x["count"]?.GetValue<int>() ?? 0}",
                    barColors[idx % barColors.Length]))
                .ToList() ?? new();
            servicesChart.SetData(svcData, centerLabel: null);
        }
        catch { }
    }

    private async Task<bool> ReviewSelectedActionAsync(bool approve)
    {
        var act = SelectedAction;
        if (act == null) return false;
        int id = act["actionId"]?.GetValue<int>() ?? 0;
        if (id <= 0) return false;

        using var dlg = new Form
        {
            Text = approve ? $"Approve BI Action #{id}" : $"Reject BI Action #{id}",
            ClientSize = new Size(520, 390),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = Color.White
        };

        var summary = new Panel { Dock = DockStyle.Top, Height = 136, BackColor = RevCareTheme.AltRow, Padding = new Padding(16, 12, 16, 10) };
        summary.Controls.Add(new Label
        {
            Text = $"{act["sourceFinding"]} → {act["systemAction"]}",
            Dock = DockStyle.Top,
            Height = 24,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = NavyHeader,
            AutoEllipsis = true,
            UseMnemonic = false
        });
        summary.Controls.Add(new Label
        {
            Text = $"Branch: {FormatBranch(act)}   •   Staff: {act["responsibleStaff"]}   •   Target: {act["targetGroup"]}",
            Dock = DockStyle.Top,
            Height = 22,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextSecondary,
            AutoEllipsis = true,
            UseMnemonic = false
        });
        summary.Controls.Add(new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = RevCareTheme.AltRow,
            ForeColor = RevCareTheme.TextPrimary,
            Font = new Font("Segoe UI", 9F),
            Text = $"Reason: {act["reason"]}"
        });

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 10), BackColor = Color.White };
        var lblCap = new Label
        {
            Text = approve ? "Approval Notes (optional)" : "Rejection Reason (required — visible to staff) *",
            Dock = DockStyle.Top,
            Height = 22,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextPrimary
        };
        var txtNotes = new TextBox
        {
            Dock = DockStyle.Top,
            Height = 104,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Segoe UI", 9.5F)
        };
        var lblErr = new Label { Dock = DockStyle.Top, Height = 22, ForeColor = RevCareTheme.Danger, Font = new Font("Segoe UI", 8.5F) };
        body.Controls.Add(lblErr);
        body.Controls.Add(txtNotes);
        body.Controls.Add(lblCap);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = RevCareTheme.AltRow, Padding = new Padding(16, 8, 16, 8) };
        var btnSubmit = new Button { Text = approve ? "✓ Confirm Approval" : "Confirm Rejection", Location = new Point(256, 8), Size = new Size(150, 34) };
        var btnCancel = new Button { Text = "Cancel", Location = new Point(414, 8), Size = new Size(90, 34), DialogResult = DialogResult.Cancel };
        if (approve) RevCareTheme.StyleCompletionButton(btnSubmit);
        else RevCareTheme.StyleDangerButton(btnSubmit);
        RevCareTheme.StyleSecondaryButton(btnCancel);
        btnSubmit.Height = 34;
        btnCancel.Height = 34;
        footer.Controls.AddRange([btnSubmit, btnCancel]);

        bool saved = false;
        btnSubmit.Click += async (_, _) =>
        {
            string notes = txtNotes.Text.Trim();
            if (!approve && string.IsNullOrWhiteSpace(notes))
            {
                lblErr.Text = "Rejection reason is required.";
                return;
            }
            btnSubmit.Enabled = false;
            try
            {
                await api.ReviewBusinessActionAsync(id, approve, string.IsNullOrWhiteSpace(notes) ? null : notes, act["rowVersion"]);
                saved = true;
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex)
            {
                lblErr.Text = ex.Message;
                btnSubmit.Enabled = true;
            }
        };

        dlg.CancelButton = btnCancel;
        dlg.Controls.Add(body);
        dlg.Controls.Add(footer);
        dlg.Controls.Add(summary);

        if (dlg.ShowDialog(this) == DialogResult.OK && saved)
        {
            await LoadAsync();
            await ShowReviewDecisionDialogAsync(id, act["systemAction"]?.ToString() ?? "", act["reason"]?.ToString() ?? "", approve);
            return true;
        }
        return false;
    }

    private async Task ShowReviewDecisionDialogAsync(int actionId, string systemAction, string reason, bool approve)
    {
        bool canCreatePromo = approve && (systemAction is "Create targeted promotion" or "Create service bundle");
        var details = new List<(string Label, string Value)>
        {
            ("Reference", $"ACT-{actionId:D6}"),
            ("System Action", systemAction)
        };
        if (!string.IsNullOrWhiteSpace(reason))
            details.Add(("Reason", RevCareTheme.TruncatePreview(reason, 90)));

        var choice = RevCareTheme.ShowStatusDialog(
            this,
            approve ? "BI Action Approved" : "BI Action Rejected",
            approve ? $"BI Action #{actionId} approved and moved to Planned." : $"BI Action #{actionId} rejected with documented reason.",
            approve ? "PLANNED" : "REJECTED",
            approve ? Color.FromArgb(219, 234, 254) : RevCareTheme.DangerBg,
            approve ? Color.FromArgb(30, 64, 175) : RevCareTheme.Danger,
            details,
            canCreatePromo
                ? "Would you like to create the linked promotion campaign now?"
                : (approve ? "Responsible staff can now execute and track progress on this action plan." : "The submitter can inspect your review note in BI Action Plans."),
            primaryButtonText: "Done",
            secondaryButtonText: canCreatePromo ? "Create Promotion Now" : null);

        if (canCreatePromo && choice == DialogResult.Yes)
            await PlanBActionDialogs.ShowCreatePromotionAsync(this, api, actionId, reason);
    }

    private void RenderGrid()
    {
        string filter = statusFilter.SelectedIndex > 0 ? statusFilter.SelectedItem?.ToString() ?? "" : "";
        int selectedBranchId = branchFilter.Visible && branchFilter.SelectedItem is ActionBranchOption bo ? bo.BranchId : 0;
        string q = txtSearch.Text.Trim();

        var branchFiltered = actions
            .Where(a => selectedBranchId <= 0 || (a["branchId"]?.GetValue<int>() ?? 0) == selectedBranchId)
            .ToList();

        // Update KPI cards and Pending Review badge on the branch slice before status filter so totals stay informative
        int branchPendingCount = branchFiltered.Count(a => string.Equals(a["status"]?.ToString(), "Pending Approval", StringComparison.OrdinalIgnoreCase));
        kpiValues[0].Text = branchFiltered.Count.ToString();
        kpiValues[1].Text = branchPendingCount.ToString();
        kpiValues[2].Text = branchFiltered.Count(a => string.Equals(a["status"]?.ToString(), "Planned", StringComparison.OrdinalIgnoreCase)).ToString();
        kpiValues[3].Text = branchFiltered.Count(a => string.Equals(a["status"]?.ToString(), "In Progress", StringComparison.OrdinalIgnoreCase)).ToString();
        kpiValues[4].Text = branchFiltered.Count(a => string.Equals(a["status"]?.ToString(), "Completed", StringComparison.OrdinalIgnoreCase)).ToString();

        btnPendingApprovals.Text = $"Pending Review ({branchPendingCount})";
        btnPendingApprovals.BackColor = branchPendingCount > 0 ? Color.FromArgb(245, 158, 11) : Color.FromArgb(148, 163, 184);

        var filtered = branchFiltered
            .Where(a => string.IsNullOrEmpty(filter) || string.Equals(a["status"]?.ToString(), filter, StringComparison.OrdinalIgnoreCase))
            .Where(a => string.IsNullOrEmpty(q)
                || (a["sourceFinding"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)
                || (a["systemAction"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)
                || (a["targetGroup"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)
                || (a["reason"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)
                || (a["responsibleStaff"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)
                || FormatBranch(a).Contains(q, StringComparison.OrdinalIgnoreCase))
            // Keep Pending Approval requests prioritized at the top by default
            .OrderBy(a => string.Equals(a["status"]?.ToString(), "Pending Approval", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenByDescending(a => a["actionId"]?.GetValue<int>() ?? 0)
            .ToList();

        var dt = new DataTable();
        dt.Columns.Add("ActionId", typeof(int));
        if (branchCodeById.Count > 1) dt.Columns.Add("Branch", typeof(string));
        dt.Columns.Add("Source Finding", typeof(string));
        dt.Columns.Add("System Action", typeof(string));
        dt.Columns.Add("Target Group", typeof(string));
        dt.Columns.Add("Documented Reason", typeof(string));
        dt.Columns.Add("Responsible", typeof(string));
        dt.Columns.Add("Status", typeof(string));
        dt.Columns.Add("Created", typeof(string));

        foreach (var a in filtered)
        {
            var rowVals = new List<object> { a["actionId"]?.GetValue<int>() ?? 0 };
            if (branchCodeById.Count > 1) rowVals.Add(FormatBranch(a));
            rowVals.Add(a["sourceFinding"]?.ToString() ?? "");
            rowVals.Add(a["systemAction"]?.ToString() ?? "");
            rowVals.Add(a["targetGroup"]?.ToString() ?? "");
            rowVals.Add(a["reason"]?.ToString() ?? "");
            rowVals.Add(a["responsibleStaff"]?.ToString() ?? "");
            rowVals.Add(a["status"]?.ToString() ?? "");
            rowVals.Add(RevCareTheme.FormatUtcTimestamp(a["createdAtUtc"]?.ToString(), ""));
            dt.Rows.Add(rowVals.ToArray());
        }

        fullTable = dt;
        currentPage = 1;
        if (sortColumn != null && !fullTable.Columns.Contains(sortColumn))
            sortColumn = null;
        RenderPage();
    }

    private void RenderPage()
    {
        var allRows = fullTable.Rows.Cast<DataRow>().ToList();
        if (!string.IsNullOrWhiteSpace(sortColumn) && fullTable.Columns.Contains(sortColumn))
        {
            string col = sortColumn;
            allRows.Sort((a, b) =>
            {
                int cmp = TableViewHelper.CompareValues(a[col]?.ToString(), b[col]?.ToString());
                return sortAscending ? cmp : -cmp;
            });
        }

        int total = allRows.Count;
        totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        currentPage = Math.Clamp(currentPage, 1, totalPages);

        var pageTable = fullTable.Clone();
        foreach (var row in allRows.Skip((currentPage - 1) * pageSize).Take(pageSize))
            pageTable.ImportRow(row);

        grid.DataSource = pageTable;
        if (grid.IsHandleCreated)
        {
            void SetColWidth(string colName, int width)
            {
                if (grid.Columns.Contains(colName) && grid.Columns[colName] is { DataGridView: not null } col)
                {
                    col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    col.Width = width;
                }
            }
            SetColWidth("ActionId", 66);
            SetColWidth("Branch", 78);
            SetColWidth("Status", 136);
            SetColWidth("Created", 142);
        }
        TableViewHelper.ApplySortGlyphs(grid, sortColumn, sortAscending);
        TableViewHelper.FitRowsToViewport(grid, pageSize);
        TableViewHelper.UpdatePagerControls(firstBtn, prevBtn, pageInfoLabel, nextBtn, lastBtn, currentPage, totalPages, total, pageSize);
        SyncSelectionUi();
    }

    private async Task LoadBranchesAsync()
    {
        try
        {
            var branches = await api.GetBranchesAsync();
            if (IsDisposed) return;
            branchCodeById.Clear();
            branchFilter.Items.Clear();
            branchFilter.Items.Add("All Branches");
            foreach (var node in branches)
            {
                if (node is not JsonObject b) continue;
                int bid = b["branchId"]?.GetValue<int>() ?? 0;
                string code = b["branchCode"]?.ToString() ?? "";
                string name = b["branchName"]?.ToString() ?? code;
                if (bid <= 0 || string.IsNullOrWhiteSpace(code)) continue;
                branchCodeById[bid] = code;
                branchFilter.Items.Add(new ActionBranchOption(bid, $"{code} — {name}"));
            }
            int maxDrop = branchFilter.Width;
            foreach (var it in branchFilter.Items)
            {
                int w = TextRenderer.MeasureText(it?.ToString() ?? "", branchFilter.Font).Width + 28;
                if (w > maxDrop) maxDrop = w;
            }
            branchFilter.DropDownWidth = maxDrop;
            branchFilter.Visible = branchFilter.Items.Count > 2;
            ApplyPendingBranchSelection();
            if (Visible && grid.IsHandleCreated)
                RenderGrid();
        }
        catch { }
    }

    private sealed record ActionBranchOption(int BranchId, string Display)
    {
        public override string ToString() => Display;
    }

    private static void DrawBorder(object? sender, PaintEventArgs e)
    {
        if (sender is Control c)
        {
            using var pen = new Pen(CardBorder, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, c.Width - 1, c.Height - 1);
        }
    }

    private async Task UpdateSelectedOutcomeAsync()
    {
        var act = SelectedAction;
        if (act == null) return;

        using var dlg = new Form
        {
            Text = $"Update BI Action #{act["actionId"]}",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(440, 260),
            BackColor = Color.White
        };
        var cmb = new ComboBox { Location = new Point(20, 36), Width = 396, DropDownStyle = ComboBoxStyle.DropDownList };
        cmb.Items.AddRange(["Planned", "In Progress", "Completed"]);
        string curSt = act["status"]?.ToString() ?? "Planned";
        cmb.SelectedItem = cmb.Items.Contains(curSt) ? curSt : "Planned";
        var txtOutcome = new TextBox { Location = new Point(20, 92), Width = 396, Height = 76, Multiline = true, Text = act["actualOutcome"]?.ToString() ?? "" };
        var btnSave = new Button { Text = "Save Update", Location = new Point(214, 190), Size = new Size(112, 34) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(334, 190), Size = new Size(82, 34) };
        RevCareTheme.StylePrimaryButton(btnSave);
        RevCareTheme.StyleSecondaryButton(btnCancel);
        btnSave.Height = 34;
        btnCancel.Height = 34;

        dlg.Controls.AddRange([
            new Label { Text = "Status", Location = new Point(20, 14), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) },
            cmb,
            new Label { Text = "Actual Outcome", Location = new Point(20, 70), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) },
            txtOutcome,
            btnSave, btnCancel
        ]);

        btnSave.Click += async (_, _) =>
        {
            btnSave.Enabled = false;
            try
            {
                await api.Send("PUT", $"crm/bi/actions/{act["actionId"]}/status", new JsonObject
                {
                    ["status"] = cmb.SelectedItem?.ToString() ?? "In Progress",
                    ["actualOutcome"] = txtOutcome.Text.Trim(),
                    ["rowVersion"] = act["rowVersion"]?.DeepClone()
                });
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(dlg, ex.Message, "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnSave.Enabled = true;
            }
        };

        if (dlg.ShowDialog(this) == DialogResult.OK)
            await LoadAsync();
    }
}
