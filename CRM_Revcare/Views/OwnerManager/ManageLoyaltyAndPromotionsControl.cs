#nullable enable
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;
using crm.domain.entities;

namespace CRM_Revcare_;

internal sealed class CustomerRetentionControl : UserControl
{
    private static readonly Color NavyHeader = Color.FromArgb(30, 58, 95);
    private static readonly Color PageBg = Color.FromArgb(244, 246, 250);
    private static readonly Color CardBorder = Color.FromArgb(224, 230, 238);

    private readonly TenantApiClient api;
    private readonly ComboBox viewFilter;
    private readonly TextBox txtSearch;
    private readonly DataGridView grid;
    private readonly Button btnOutreach, btnUpdateOutcome, btnPromo, btnTogglePromo, btnRejectPromo, btnPendingApprovals, btnAdjustPoints, btnRedeemPoints, btnBiAction, btnRefresh;
    private readonly Button firstBtn, prevBtn, nextBtn, lastBtn;
    private readonly Label pageInfoLabel;
    private readonly Label[] kpiValues = new Label[5];
    private readonly Label lblGridHeader = new() { Text = "Manage Loyalty & Promotions — Retention & Outreach Hub", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, ForeColor = Color.White, Font = new Font("Segoe UI", 9.25F, FontStyle.Bold) };

    private DataTable fullTable = new();
    private int currentPage = 1;
    private int pageSize = 10;
    private int totalPages = 1;
    private string? sortColumn;
    private bool sortAscending = true;

    private List<JsonObject> customers = new();
    private List<JsonObject> outreaches = new();
    private List<JsonObject> promotions = new();
    private List<JsonObject> unconvertedInquiries = new();
    private List<JsonObject> loyaltyAccounts = new();
    private List<JsonObject> loyaltyTransactions = new();
    private List<JsonObject> promotionRedemptions = new();

    public CustomerRetentionControl(TenantApiClient api)
    {
        this.api = api;
        Dock = DockStyle.Fill;
        BackColor = PageBg;
        Padding = new Padding(14, 10, 14, 14);

        var toolbarCard = new Panel
        {
            Dock = DockStyle.Top,
            Height = 86,
            Padding = new Padding(10, 6, 10, 6),
            BackColor = Color.White
        };
        toolbarCard.Paint += DrawBorder;

        var filterRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 36,
            WrapContents = false,
            BackColor = Color.White
        };

        var actionRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 38,
            WrapContents = false,
            BackColor = Color.White
        };

        viewFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 195, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 3, 8, 2) };
        viewFilter.Items.AddRange([
            "All Customers",
            "90-Day Return Eligible",
            "Due for Follow-Up",
            "Low CSAT Recovery",
            "VIP Repeat",
            "Unconverted Inquiries",
            "Outreach History",
            "Promotions & Approvals",
            "Loyalty Accounts & Points",
            "Loyalty Transactions",
            "Promo Redemptions"
        ]);
        viewFilter.SelectedIndex = 0;

        txtSearch = new TextBox { Width = 220, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 3, 8, 2), PlaceholderText = "Search name, plate, code, branch..." };
        txtSearch.TextChanged += (_, _) => RenderGrid();

        btnOutreach = new Button { Text = "Log Outreach", Size = new Size(116, 32), Margin = new Padding(0, 2, 6, 2), Enabled = false };
        btnUpdateOutcome = new Button { Text = "Update Outcome", Size = new Size(124, 32), Margin = new Padding(0, 2, 6, 2), Visible = false, Enabled = false };
        btnPromo = new Button { Text = api.Has("Staff.Manage") ? "+ Create Promotion" : "+ Propose Promotion", Size = new Size(146, 32), Margin = new Padding(0, 2, 6, 2), Visible = (api.Has("Staff.Manage") || api.Has("Customers.Manage")) && api.HasFeature("Btn.Bi.CreateAction") };
        btnPendingApprovals = new Button { Text = "Pending Approvals", Size = new Size(150, 32), Margin = new Padding(0, 1, 8, 2), Visible = false, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(245, 158, 11), ForeColor = Color.White, Font = new Font("Segoe UI", 8.75F, FontStyle.Bold), Cursor = Cursors.Hand };
        btnPendingApprovals.FlatAppearance.BorderSize = 0;
        btnPendingApprovals.Click += (_, _) => viewFilter.SelectedItem = "Promotions & Approvals";
        btnTogglePromo = new Button { Text = "Review / Approve", Size = new Size(134, 32), Margin = new Padding(0, 2, 6, 2), Visible = false, Enabled = false };
        btnRejectPromo = new Button { Text = "Reject", Size = new Size(82, 32), Margin = new Padding(0, 2, 6, 2), Visible = false, Enabled = false };
        btnAdjustPoints = new Button { Text = "Adjust Points", Size = new Size(112, 32), Margin = new Padding(0, 2, 6, 2), Visible = api.Has("Staff.Manage"), Enabled = false };
        btnRedeemPoints = new Button { Text = "Redeem Points", Size = new Size(118, 32), Margin = new Padding(0, 2, 6, 2), Enabled = false };
        btnBiAction = new Button { Text = "BI Action", Size = new Size(92, 32), Margin = new Padding(0, 2, 6, 2), Visible = api.Has("Reports.Read") && api.HasModule("BusinessActions") && api.HasFeature("Btn.Bi.CreateAction") };
        btnRefresh = new Button { Text = "Refresh", Size = new Size(78, 32), Margin = new Padding(0, 1, 0, 2) };

        RevCareTheme.StylePrimaryButton(btnOutreach);
        RevCareTheme.StyleSecondaryButton(btnUpdateOutcome);
        RevCareTheme.StyleSecondaryButton(btnPromo);
        RevCareTheme.StyleCompletionButton(btnTogglePromo);
        RevCareTheme.StyleDangerButton(btnRejectPromo);
        RevCareTheme.StyleSecondaryButton(btnAdjustPoints);
        RevCareTheme.StyleSecondaryButton(btnRedeemPoints);
        RevCareTheme.StyleSecondaryButton(btnBiAction);
        RevCareTheme.StyleSecondaryButton(btnRefresh);
        foreach (var b in new[] { btnOutreach, btnUpdateOutcome, btnPromo, btnTogglePromo, btnRejectPromo, btnAdjustPoints, btnRedeemPoints, btnBiAction, btnRefresh })
            b.Height = 32;

        filterRow.Controls.AddRange([viewFilter, txtSearch, btnPendingApprovals, btnRefresh]);
        actionRow.Controls.AddRange([btnOutreach, btnUpdateOutcome, btnPromo, btnTogglePromo, btnRejectPromo, btnAdjustPoints, btnRedeemPoints, btnBiAction]);
        toolbarCard.Controls.Add(actionRow);
        toolbarCard.Controls.Add(filterRow);

        var kpiRow = new TableLayoutPanel { Dock = DockStyle.Top, Height = 82, ColumnCount = 5, Padding = new Padding(0, 10, 0, 10), BackColor = PageBg };
        for (int i = 0; i < 5; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        var kpiDefs = new (string Title, Color Accent)[]
        {
            ("Due / 90d Return", Color.FromArgb(37, 99, 235)),
            ("Low CSAT Recovery", Color.FromArgb(220, 38, 38)),
            ("VIP Repeat", Color.FromArgb(22, 163, 74)),
            ("Unconverted Inquiries", Color.FromArgb(217, 119, 6)),
            ("Active Promotions", Color.FromArgb(124, 58, 237))
        };
        var kpiTargets = new[] { "90-Day Return Eligible", "Low CSAT Recovery", "VIP Repeat", "Unconverted Inquiries", "Promotions & Approvals" };
        for (int i = 0; i < 5; i++)
        {
            string targetFilter = kpiTargets[i];
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Cursor = Cursors.Hand, Margin = new Padding(i == 0 ? 0 : 4, 0, i == 4 ? 0 : 4, 0) };
            card.Paint += DrawBorder;
            var stripe = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = kpiDefs[i].Accent };
            var lblT = new Label { Text = kpiDefs[i].Title, Location = new Point(12, 10), AutoSize = true, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 8F, FontStyle.Bold), ForeColor = RevCareTheme.TextSecondary };
            var lblV = new Label { Text = "0", Location = new Point(12, 30), AutoSize = true, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) };
            kpiValues[i] = lblV;
            void Jump(object? _, EventArgs __) => SelectSegment(targetFilter);
            card.Click += Jump; lblT.Click += Jump; lblV.Click += Jump;
            card.Controls.AddRange([lblV, lblT, stripe]);
            kpiRow.Controls.Add(card, i, 0);
        }

        var gridCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        gridCard.Paint += DrawBorder;
        var hdr = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = NavyHeader, Padding = new Padding(12, 0, 10, 0) };
        hdr.Controls.Add(lblGridHeader);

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
            ScrollBars = ScrollBars.Horizontal
        };
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = NavyHeader;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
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
        gridCard.Controls.Add(hdr);

        Controls.Add(gridCard);
        Controls.Add(kpiRow);
        Controls.Add(toolbarCard);

        viewFilter.SelectedIndexChanged += (_, _) => RenderGrid();
        grid.SelectionChanged += (_, _) => UpdateActionState();
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Value == null) return;
            if (grid.Columns[e.ColumnIndex].Name == "Status")
            {
                string st = e.Value.ToString() ?? "";
                if (st == "Active")
                {
                    e.CellStyle!.BackColor = Color.FromArgb(220, 252, 231);
                    e.CellStyle.ForeColor = Color.FromArgb(21, 128, 61);
                    e.CellStyle.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
                }
                else if (st.StartsWith("Pending", StringComparison.OrdinalIgnoreCase))
                {
                    e.CellStyle!.BackColor = Color.FromArgb(254, 243, 199);
                    e.CellStyle.ForeColor = Color.FromArgb(180, 83, 9);
                    e.CellStyle.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
                }
                else if (st == "Rejected")
                {
                    e.CellStyle!.BackColor = RevCareTheme.DangerBg;
                    e.CellStyle.ForeColor = Color.FromArgb(153, 27, 27);
                    e.CellStyle.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
                }
                else if (st == "Expired")
                {
                    e.CellStyle!.BackColor = Color.FromArgb(241, 245, 249);
                    e.CellStyle.ForeColor = Color.FromArgb(100, 116, 139);
                }
            }
        };
        grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) ShowSelectedRowDetailsPopup(); };
        btnRefresh.Click += async (_, _) => await LoadAsync();
        btnOutreach.Click += async (_, _) => await LogOutreachForSelectedAsync();
        btnUpdateOutcome.Click += async (_, _) => await UpdateSelectedOutreachAsync();
        btnPromo.Click += async (_, _) =>
        {
            if (await PlanBActionDialogs.ShowCreatePromotionAsync(this, api))
                await LoadAsync();
        };
        btnTogglePromo.Click += async (_, _) => await ToggleSelectedPromoAsync();
        btnRejectPromo.Click += async (_, _) => await RejectSelectedPromoAsync();
        btnAdjustPoints.Click += async (_, _) => await AdjustPointsForSelectedAsync();
        btnRedeemPoints.Click += async (_, _) => await RedeemPointsForSelectedAsync();
        btnBiAction.Click += async (_, _) =>
        {
            await PlanBActionDialogs.ShowDocumentBiActionAsync(
                this,
                api,
                "Low customer retention",
                "Create customer follow-up",
                "90-Day Eligible & Due Customers",
                "Encourage repeat service visits through advisor retention outreach.");
        };
    }

    public void SelectSegment(string filterName)
    {
        int idx = viewFilter.Items.IndexOf(filterName);
        if (idx >= 0) viewFilter.SelectedIndex = idx;
    }

    public async Task LoadAsync()
    {
        var data = await api.Send("GET", "crm/retentions/summary") as JsonObject;
        if (data == null) return;

        customers = (data["customers"] as JsonArray)?.OfType<JsonObject>().ToList() ?? new();
        outreaches = (data["outreaches"] as JsonArray)?.OfType<JsonObject>().ToList() ?? new();
        promotions = (data["promotions"] as JsonArray)?.OfType<JsonObject>().ToList() ?? new();
        unconvertedInquiries = (data["unconvertedInquiries"] as JsonArray)?.OfType<JsonObject>().ToList() ?? new();
        loyaltyAccounts = (data["loyaltyAccounts"] as JsonArray)?.OfType<JsonObject>().ToList() ?? new();
        loyaltyTransactions = (data["loyaltyTransactions"] as JsonArray)?.OfType<JsonObject>().ToList() ?? new();
        promotionRedemptions = (data["promotionRedemptions"] as JsonArray)?.OfType<JsonObject>().ToList() ?? new();

        var counts = data["counts"] as JsonObject;
        kpiValues[0].Text = counts?["dueOr90Day"]?.ToString() ?? "0";
        kpiValues[1].Text = counts?["lowCsatRecovery"]?.ToString() ?? "0";
        kpiValues[2].Text = counts?["vipRepeat"]?.ToString() ?? "0";
        kpiValues[3].Text = counts?["unconvertedInquiries"]?.ToString() ?? "0";
        int activePromos = counts?["activePromotions"]?.GetValue<int>() ?? 0;
        int pendingPromos = promotions.Count(p => !(p["isActive"]?.GetValue<bool>() ?? true));
        kpiValues[4].Text = pendingPromos > 0 ? $"{activePromos}  ({pendingPromos} pending)" : activePromos.ToString();
        btnPendingApprovals.Text = $"Pending Approvals ({pendingPromos})";
        btnPendingApprovals.Visible = pendingPromos > 0 && api.Has("Staff.Manage");
        RenderGrid();
    }

    private static void DrawBorder(object? sender, PaintEventArgs e)
    {
        if (sender is Control c)
        {
            using var pen = new Pen(CardBorder, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, c.Width - 1, c.Height - 1);
        }
    }

    private void RenderGrid()
    {
        string mode = viewFilter.SelectedItem?.ToString() ?? "All Customers";
        var dt = new DataTable();

        if (mode == "Outreach History")
        {
            dt.Columns.Add("OutreachId", typeof(int));
            dt.Columns.Add("Customer", typeof(string));
            dt.Columns.Add("Segment", typeof(string));
            dt.Columns.Add("Problem", typeof(string));
            dt.Columns.Add("Reason", typeof(string));
            dt.Columns.Add("Solution / Action", typeof(string));
            dt.Columns.Add("Channel", typeof(string));
            dt.Columns.Add("Outcome", typeof(string));
            dt.Columns.Add("Promo Code", typeof(string));
            dt.Columns.Add("Branch", typeof(string));
            dt.Columns.Add("Assigned To", typeof(string));
            dt.Columns.Add("Created By", typeof(string));
            dt.Columns.Add("Created At", typeof(string));
            foreach (var o in outreaches)
            {
                string prob = o["problem"]?.ToString() ?? o["segment"]?.ToString() ?? "";
                string sol = o["solution"]?.ToString() ?? o["offerOrNote"]?.ToString() ?? "";
                dt.Rows.Add(
                    o["outreachId"]?.GetValue<int>() ?? 0,
                    o["customerName"]?.ToString(),
                    o["segment"]?.ToString(),
                    prob,
                    o["reason"]?.ToString(),
                    sol,
                    o["channel"]?.ToString(),
                    o["outcome"]?.ToString(),
                    o["linkedPromotionCode"]?.ToString() ?? "—",
                    o["branchCode"]?.ToString() ?? "MAIN",
                    o["responsibleStaff"]?.ToString() ?? "—",
                    o["createdBy"]?.ToString() ?? "—",
                    RevCareTheme.FormatUtcTimestamp(o["createdAtUtc"]?.ToString(), ""));
            }
        }
        else if (mode == "Promotions & Approvals")
        {
            dt.Columns.Add("PromotionCampaignId", typeof(int));
            dt.Columns.Add("Code", typeof(string));
            dt.Columns.Add("Campaign Name", typeof(string));
            dt.Columns.Add("Discount", typeof(string));
            dt.Columns.Add("Scope", typeof(string));
            dt.Columns.Add("Usage", typeof(string));
            dt.Columns.Add("Valid From", typeof(string));
            dt.Columns.Add("Valid Until", typeof(string));
            dt.Columns.Add("Created By", typeof(string));
            dt.Columns.Add("Branch", typeof(string));
            dt.Columns.Add("Created At", typeof(string));
            dt.Columns.Add("Status", typeof(string));
            dt.Columns.Add("Target Reason", typeof(string));
            foreach (var p in promotions.OrderBy(x => (x["isActive"]?.GetValue<bool>() ?? true) ? 1 : 0))
            {
                string disc = p["discountType"]?.ToString() == "Percent" ? $"{p["discountValue"]}%" : $"₱{p["discountValue"]}";
                int used = p["timesUsed"]?.GetValue<int>() ?? 0;
                int? maxUses = p["maxUses"]?.GetValue<int?>();
                string usage = maxUses.HasValue && maxUses.Value > 0 ? $"{used} / {maxUses.Value}" : $"{used} / ∞";
                string validFrom = DateTime.TryParse(p["validFromUtc"]?.ToString(), out var vf) ? $"{vf.ToLocalTime():yyyy-MM-dd}" : "—";
                bool expired = false;
                string validTo = "—";
                if (DateTime.TryParse(p["validToUtc"]?.ToString(), out var vt))
                {
                    expired = vt.ToUniversalTime() < DateTime.UtcNow;
                    validTo = $"{vt.ToLocalTime():yyyy-MM-dd}";
                }
                bool isActive = p["isActive"]?.GetValue<bool>() ?? false;
                string? rejReason = p["rejectionReason"]?.ToString();
                string statusText = !isActive
                    ? (!string.IsNullOrWhiteSpace(rejReason) ? "Rejected" : "Pending / Inactive")
                    : (expired ? "Expired" : "Active");
                string createdBy = p["createdBy"]?.ToString() ?? "—";
                string branchCode = p["branchCode"]?.ToString() ?? "ALL";
                string createdAt = RevCareTheme.FormatUtcTimestamp(p["createdAtUtc"]?.ToString(), "—");
                string reasonDisplay = !string.IsNullOrWhiteSpace(rejReason)
                    ? $"[Rejected: {rejReason}] {p["targetReason"]}"
                    : (p["targetReason"]?.ToString() ?? "");
                dt.Rows.Add(
                    p["promotionCampaignId"]?.GetValue<int>() ?? 0,
                    p["code"]?.ToString(),
                    p["name"]?.ToString(),
                    disc,
                    p["scope"]?.ToString(),
                    usage,
                    validFrom,
                    validTo,
                    createdBy,
                    branchCode,
                    createdAt,
                    statusText,
                    reasonDisplay);
            }
        }
        else if (mode == "Unconverted Inquiries")
        {
            dt.Columns.Add("Inquiry #", typeof(int));
            dt.Columns.Add("Customer", typeof(string));
            dt.Columns.Add("Contact", typeof(string));
            dt.Columns.Add("Platform", typeof(string));
            dt.Columns.Add("Vehicle", typeof(string));
            dt.Columns.Add("Status", typeof(string));
            dt.Columns.Add("Created", typeof(string));
            foreach (var i in unconvertedInquiries)
            {
                dt.Rows.Add(i["inquiryId"]?.GetValue<int>() ?? 0, i["customerName"]?.ToString(), i["contactNumber"]?.ToString(), i["inquiryPlatform"]?.ToString(), i["vehicleDetails"]?.ToString(), i["status"]?.ToString(), RevCareTheme.FormatUtcTimestamp(i["createdAt"]?.ToString(), ""));
            }
        }
        else if (mode == "Loyalty Accounts & Points")
        {
            dt.Columns.Add("CustomerId", typeof(int));
            dt.Columns.Add("Customer", typeof(string));
            dt.Columns.Add("Loyalty Tier", typeof(string));
            dt.Columns.Add("Points Balance", typeof(int));
            dt.Columns.Add("Lifetime Points", typeof(int));
            dt.Columns.Add("Updated", typeof(string));
            foreach (var l in loyaltyAccounts)
            {
                dt.Rows.Add(
                    l["customerId"]?.GetValue<int>() ?? 0,
                    l["customerName"]?.ToString() ?? "",
                    l["tier"]?.ToString() ?? "Bronze",
                    l["pointsBalance"]?.GetValue<int>() ?? 0,
                    l["lifetimePoints"]?.GetValue<int>() ?? 0,
                    RevCareTheme.FormatUtcTimestamp(l["updatedAtUtc"]?.ToString(), ""));
            }
        }
        else if (mode == "Loyalty Transactions")
        {
            dt.Columns.Add("Type", typeof(string));
            dt.Columns.Add("Points Delta", typeof(int));
            dt.Columns.Add("Reason", typeof(string));
            dt.Columns.Add("Actor", typeof(string));
            dt.Columns.Add("Date", typeof(string));
            foreach (var t in loyaltyTransactions)
            {
                dt.Rows.Add(
                    t["transactionType"]?.ToString() ?? "",
                    t["pointsDelta"]?.GetValue<int>() ?? 0,
                    t["reason"]?.ToString() ?? "",
                    t["createdBy"]?.ToString() ?? "",
                    RevCareTheme.FormatUtcTimestamp(t["createdAtUtc"]?.ToString(), ""));
            }
        }
        else if (mode == "Promo Redemptions")
        {
            dt.Columns.Add("Redemption #", typeof(int));
            dt.Columns.Add("Promo Code", typeof(string));
            dt.Columns.Add("Promotion", typeof(string));
            dt.Columns.Add("Customer", typeof(string));
            dt.Columns.Add("Job Order", typeof(string));
            dt.Columns.Add("Branch", typeof(string));
            dt.Columns.Add("Discount", typeof(string));
            dt.Columns.Add("Applied By", typeof(string));
            dt.Columns.Add("Applied At", typeof(string));
            foreach (var r in promotionRedemptions)
            {
                int jid = r["jobOrderId"]?.GetValue<int>() ?? 0;
                dt.Rows.Add(
                    r["redemptionId"]?.GetValue<int>() ?? 0,
                    r["promoCode"]?.ToString() ?? $"PROMO-{r["promotionCampaignId"]}",
                    r["promoName"]?.ToString() ?? "—",
                    r["customerName"]?.ToString() ?? "—",
                    r["jobReference"]?.ToString() ?? (jid > 0 ? RecordReference.JobOrder(jid) : "—"),
                    r["branchCode"]?.ToString() ?? "MAIN",
                    RevCareTheme.FormatPeso(r["discountAmount"]?.ToString(), "₱0.00"),
                    r["appliedBy"]?.ToString() ?? "",
                    RevCareTheme.FormatUtcTimestamp(r["appliedAtUtc"]?.ToString(), ""));
            }
        }
        else
        {
            dt.Columns.Add("CustomerId", typeof(int));
            dt.Columns.Add("Customer", typeof(string));
            dt.Columns.Add("Contact", typeof(string));
            dt.Columns.Add("Vehicle", typeof(string));
            dt.Columns.Add("Segment", typeof(string));
            dt.Columns.Add("Loyalty Tier", typeof(string));
            dt.Columns.Add("Points", typeof(int));
            dt.Columns.Add("Visits", typeof(int));
            dt.Columns.Add("Lifetime Spend", typeof(string));
            dt.Columns.Add("Days Since Visit", typeof(string));
            dt.Columns.Add("Avg Rating", typeof(string));
            dt.Columns.Add("Outreaches", typeof(int));

            var rows = mode == "All Customers"
                ? customers
                : customers.Where(c => string.Equals(c["segment"]?.ToString(), mode, StringComparison.OrdinalIgnoreCase)).ToList();

            foreach (var c in rows)
            {
                dt.Rows.Add(
                    c["customerId"]?.GetValue<int>() ?? 0,
                    c["fullName"]?.ToString(),
                    c["contactNumber"]?.ToString(),
                    c["vehicleDisplay"]?.ToString(),
                    c["segment"]?.ToString(),
                    c["loyaltyTier"]?.ToString() ?? "Bronze",
                    c["loyaltyPoints"]?.GetValue<int>() ?? 0,
                    c["completedVisits"]?.GetValue<int>() ?? 0,
                    RevCareTheme.FormatPeso(c["lifetimeSpend"]?.ToString(), "₱0.00"),
                    c["daysSinceLastVisit"] != null ? c["daysSinceLastVisit"]!.ToString() + "d" : "—",
                    c["avgRating"] != null ? c["avgRating"]!.ToString() + " ★" : "—",
                    c["outreachCount"]?.GetValue<int>() ?? 0);
            }
        }

        string q = txtSearch.Text.Trim();
        if (!string.IsNullOrEmpty(q))
        {
            for (int r = dt.Rows.Count - 1; r >= 0; r--)
            {
                bool match = false;
                for (int c = 0; c < dt.Columns.Count; c++)
                {
                    if ((dt.Rows[r][c]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase))
                    {
                        match = true;
                        break;
                    }
                }
                if (!match) dt.Rows.RemoveAt(r);
            }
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
        if (grid.Columns.Contains("CustomerId")) grid.Columns["CustomerId"]!.Visible = false;
        if (grid.Columns.Contains("OutreachId")) grid.Columns["OutreachId"]!.Visible = false;
        if (grid.Columns.Contains("PromotionCampaignId")) grid.Columns["PromotionCampaignId"]!.Visible = false;

        TableViewHelper.ApplySortGlyphs(grid, sortColumn, sortAscending);
        TableViewHelper.FitRowsToViewport(grid, pageSize);
        TableViewHelper.UpdatePagerControls(firstBtn, prevBtn, pageInfoLabel, nextBtn, lastBtn, currentPage, totalPages, total, pageSize);
        grid.ClearSelection();
        grid.CurrentCell = null;
        UpdateActionState();
    }

    private void UpdateActionState()
    {
        bool hasRowSelection = grid.SelectedRows.Count > 0 && grid.CurrentRow?.DataBoundItem is DataRowView;
        var table = hasRowSelection && grid.CurrentRow?.DataBoundItem is DataRowView selDrv ? selDrv.DataView.Table : null;
        bool hasCustomer = hasRowSelection && table?.Columns.Contains("CustomerId") == true;
        string currentMode = viewFilter.SelectedItem?.ToString() ?? "All Customers";
        bool isOutreachHistory = string.Equals(currentMode, "Outreach History", StringComparison.Ordinal);
        bool isPromos = string.Equals(currentMode, "Promotions & Approvals", StringComparison.Ordinal);
        bool isLoyaltyTx = string.Equals(currentMode, "Loyalty Transactions", StringComparison.Ordinal);
        bool isRedemptions = string.Equals(currentMode, "Promo Redemptions", StringComparison.Ordinal);
        bool isCustomerView = !isOutreachHistory && !isPromos && !isLoyaltyTx && !isRedemptions;

        btnOutreach.Visible = isCustomerView;
        btnOutreach.Enabled = isCustomerView && hasCustomer;
        btnAdjustPoints.Visible = isCustomerView && api.Has("Staff.Manage");
        btnAdjustPoints.Enabled = isCustomerView && api.Has("Staff.Manage") && hasCustomer;
        btnRedeemPoints.Visible = isCustomerView;
        btnRedeemPoints.Enabled = isCustomerView && hasCustomer;

        btnUpdateOutcome.Visible = isOutreachHistory;
        btnUpdateOutcome.Enabled = isOutreachHistory && table?.Columns.Contains("OutreachId") == true;
        btnTogglePromo.Visible = isPromos && api.Has("Staff.Manage");
        btnTogglePromo.Enabled = hasRowSelection && isPromos && api.Has("Staff.Manage") && table?.Columns.Contains("PromotionCampaignId") == true;
        btnRejectPromo.Visible = isPromos && api.Has("Staff.Manage");
        btnRejectPromo.Enabled = false;
        if (!btnTogglePromo.Enabled)
        {
            btnTogglePromo.Text = "Approve / Enable";
            btnTogglePromo.FlatStyle = FlatStyle.Flat;
            btnTogglePromo.BackColor = Color.FromArgb(241, 245, 249);
            btnTogglePromo.ForeColor = Color.FromArgb(148, 163, 184);
            btnTogglePromo.FlatAppearance.BorderColor = CardBorder;
            btnTogglePromo.FlatAppearance.BorderSize = 1;
        }
        else if (grid.CurrentRow?.DataBoundItem is DataRowView promoRow && table!.Columns.Contains("Status"))
        {
            string st = promoRow["Status"]?.ToString() ?? "";
            bool isActive = st == "Active";
            btnTogglePromo.Text = isActive ? "Disable Promo" : "Approve / Enable";
            btnTogglePromo.FlatStyle = FlatStyle.Flat;
            btnTogglePromo.BackColor = isActive ? Color.White : Color.FromArgb(22, 163, 74);
            btnTogglePromo.ForeColor = isActive ? RevCareTheme.TextPrimary : Color.White;
            btnTogglePromo.FlatAppearance.BorderColor = isActive ? CardBorder : Color.FromArgb(22, 163, 74);
            btnTogglePromo.FlatAppearance.BorderSize = 1;
            btnRejectPromo.Enabled = !isActive && st != "Rejected";
        }
    }

    private async Task ToggleSelectedPromoAsync()
    {
        if (grid.CurrentRow?.DataBoundItem is not DataRowView drv || !drv.DataView.Table!.Columns.Contains("PromotionCampaignId")) return;
        int pid = Convert.ToInt32(drv["PromotionCampaignId"]);
        string status = drv.DataView.Table.Columns.Contains("Status") ? drv["Status"]?.ToString() ?? "" : "";
        if (status == "Active")
        {
            string code = drv.DataView.Table.Columns.Contains("Code") ? drv["Code"]?.ToString() ?? "" : "";
            string name = drv.DataView.Table.Columns.Contains("Campaign Name") ? drv["Campaign Name"]?.ToString() ?? "" : "";
            if (MessageBox.Show(this, $"Disable active promotion '{code}' — {name}?", "Disable Promotion", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                await api.Send("PUT", $"crm/retentions/promotions/{pid}/toggle");
                await LoadAsync();
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Toggle Promotion", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            return;
        }
        await ShowPromotionApprovalModalAsync(pid, defaultReject: false);
    }

    private async Task RejectSelectedPromoAsync()
    {
        if (grid.CurrentRow?.DataBoundItem is not DataRowView drv || !drv.DataView.Table!.Columns.Contains("PromotionCampaignId")) return;
        int pid = Convert.ToInt32(drv["PromotionCampaignId"]);
        await ShowPromotionApprovalModalAsync(pid, defaultReject: true);
    }

    private async Task ShowPromotionApprovalModalAsync(int pid, bool defaultReject)
    {
        var promo = promotions.FirstOrDefault(x => (x["promotionCampaignId"]?.GetValue<int>() ?? 0) == pid);
        if (promo == null) return;

        string code = promo["code"]?.ToString() ?? "";
        string name = promo["name"]?.ToString() ?? "";
        string disc = promo["discountType"]?.ToString() == "Percent" ? $"{promo["discountValue"]}%" : $"₱{promo["discountValue"]}";
        string scope = promo["scope"]?.ToString() ?? "All";
        string branch = promo["branchCode"]?.ToString() ?? "ALL";
        string createdBy = promo["createdBy"]?.ToString() ?? "—";
        string targetReason = promo["targetReason"]?.ToString() ?? "—";
        string validWindow = $"{(DateTime.TryParse(promo["validFromUtc"]?.ToString(), out var vf) ? vf.ToLocalTime().ToString("yyyy-MM-dd") : "—")} → {(DateTime.TryParse(promo["validToUtc"]?.ToString(), out var vt) ? vt.ToLocalTime().ToString("yyyy-MM-dd") : "—")}";

        using var dlg = new Form
        {
            Text = defaultReject ? $"Reject Promotion — {code}" : $"Review Promotion Proposal — {code}",
            ClientSize = new Size(540, 420),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = Color.White
        };

        var header = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = NavyHeader, Padding = new Padding(16, 10, 16, 10) };
        header.Controls.Add(new Label
        {
            Text = $"{code}  •  {name}",
            Dock = DockStyle.Fill,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        });

        var detailsPanel = new Panel { Dock = DockStyle.Top, Height = 152, BackColor = RevCareTheme.AltRow, Padding = new Padding(16, 10, 16, 10) };
        detailsPanel.Controls.Add(new Label
        {
            Text = $"Target Reason:\r\n{targetReason}",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9F),
            ForeColor = RevCareTheme.TextPrimary,
            UseMnemonic = false
        });
        detailsPanel.Controls.Add(new Label
        {
            Text = $"Valid: {validWindow}   •   Proposed By: {createdBy}",
            Dock = DockStyle.Top,
            Height = 24,
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextSecondary,
            UseMnemonic = false
        });
        detailsPanel.Controls.Add(new Label
        {
            Text = $"Discount: {disc}   •   Scope: {scope}   •   Branch: {branch}",
            Dock = DockStyle.Top,
            Height = 24,
            Font = new Font("Segoe UI", 9.25F, FontStyle.Bold),
            ForeColor = NavyHeader,
            UseMnemonic = false
        });

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 8), BackColor = Color.White };
        var lblRej = new Label { Text = "Rejection Reason (required only if rejecting — shown to advisor)", Dock = DockStyle.Top, Height = 20, Font = new Font("Segoe UI", 8.75F, FontStyle.Bold), ForeColor = RevCareTheme.TextPrimary };
        var txtRejectReason = new TextBox { Dock = DockStyle.Top, Height = 80, Multiline = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 9.25F) };
        var lblErr = new Label { Dock = DockStyle.Top, Height = 20, ForeColor = RevCareTheme.Danger, Font = new Font("Segoe UI", 8.5F) };
        body.Controls.Add(lblErr);
        body.Controls.Add(txtRejectReason);
        body.Controls.Add(lblRej);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = RevCareTheme.AltRow, Padding = new Padding(16, 8, 16, 8) };
        var btnApprovePromo = new Button { Text = "✓ Approve & Activate", Location = new Point(156, 8), Size = new Size(156, 34) };
        var btnRejectConfirm = new Button { Text = "Reject Proposal", Location = new Point(318, 8), Size = new Size(120, 34) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(444, 8), Size = new Size(80, 34) };
        RevCareTheme.StyleCompletionButton(btnApprovePromo);
        RevCareTheme.StyleDangerButton(btnRejectConfirm);
        RevCareTheme.StyleSecondaryButton(btnCancel);
        btnApprovePromo.Height = 34;
        btnRejectConfirm.Height = 34;
        btnCancel.Height = 34;
        footer.Controls.AddRange([btnApprovePromo, btnRejectConfirm, btnCancel]);

        bool updated = false;
        btnApprovePromo.Click += async (_, _) =>
        {
            btnApprovePromo.Enabled = btnRejectConfirm.Enabled = false;
            try
            {
                await api.Send("PUT", $"crm/retentions/promotions/{pid}/toggle");
                updated = true;
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex) { lblErr.Text = ex.Message; btnApprovePromo.Enabled = btnRejectConfirm.Enabled = true; }
        };
        btnRejectConfirm.Click += async (_, _) =>
        {
            string reason = txtRejectReason.Text.Trim();
            if (string.IsNullOrWhiteSpace(reason))
            {
                lblErr.Text = "Please enter a rejection reason so the advisor knows why.";
                txtRejectReason.Focus();
                return;
            }
            btnApprovePromo.Enabled = btnRejectConfirm.Enabled = false;
            try
            {
                await api.Send("POST", $"crm/retentions/promotions/{pid}/reject", new JsonObject { ["reason"] = reason });
                updated = true;
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex) { lblErr.Text = ex.Message; btnApprovePromo.Enabled = btnRejectConfirm.Enabled = true; }
        };

        dlg.CancelButton = btnCancel;
        dlg.Controls.Add(body);
        dlg.Controls.Add(footer);
        dlg.Controls.Add(detailsPanel);
        dlg.Controls.Add(header);
        if (defaultReject) dlg.Shown += (_, _) => txtRejectReason.Focus();

        if (dlg.ShowDialog(this) == DialogResult.OK && updated)
            await LoadAsync();
    }

    private async Task RedeemPointsForSelectedAsync()
    {
        if (grid.CurrentRow?.DataBoundItem is not DataRowView drv || !drv.DataView.Table!.Columns.Contains("CustomerId")) return;
        int cid = Convert.ToInt32(drv["CustomerId"]);
        string name = drv["Customer"]?.ToString() ?? $"Customer #{cid}";
        int currentPts = drv.DataView.Table.Columns.Contains("Points") && int.TryParse(drv["Points"]?.ToString(), out int p) ? p : 0;
        string currentTier = drv.DataView.Table.Columns.Contains("Loyalty Tier") ? (drv["Loyalty Tier"]?.ToString() ?? "Bronze") : "Bronze";

        if (currentPts <= 0)
        {
            MessageBox.Show(this, $"{name} currently has 0 redeemable loyalty points.", "Redeem Loyalty Points", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var customerJobs = new List<(int Id, string Label)> { (0, "-- Standalone Reward (No Job Order) --") };
        try
        {
            var jobsRes = await api.Send("GET", $"crm/job-orders?customerId={cid}") as JsonArray;
            foreach (var j in (jobsRes ?? []).OfType<JsonObject>())
            {
                string st = j["status"]?.ToString() ?? "";
                if (string.Equals(st, "Cancelled", StringComparison.OrdinalIgnoreCase)) continue;
                int jid = j["jobOrderId"]?.GetValue<int>() ?? 0;
                if (jid <= 0) continue;
                string v = j["vehicleDetails"]?.ToString() ?? "";
                customerJobs.Add((jid, $"JO-{jid:D5} ({st}) — {v}"));
            }
        }
        catch { }

        var rewards = new (int Cost, string Title, string Note)[]
        {
            (25, "25 pts — ₱150 Service Discount", "Redeemed: ₱150 Service Discount (25 pts)"),
            (50, "50 pts — Free Express Wash & Wax (₱650 value)", "Redeemed: Free Express Wash & Wax (50 pts)"),
            (100, "100 pts — ₱600 Detailing / PMS Voucher", "Redeemed: ₱600 Detailing / PMS Voucher (100 pts)"),
            (150, "150 pts — Free Oil & Filter Change (₱1,500 value)", "Redeemed: Free Oil & Filter Change (150 pts)"),
            (0, "Custom Points (₱5/pt value)", "Custom loyalty reward redemption")
        };

        using var dlg = new Form
        {
            Text = $"Redeem Loyalty Points — {name}",
            Size = new Size(500, 395),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = Color.White
        };

        var hdr = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = RevCareTheme.SidebarBg, Padding = new Padding(16, 8, 16, 8) };
        hdr.Controls.Add(new Label { Text = $"Available Balance: {currentPts:N0} pts  •  Tier: {currentTier} (Tier preserved on redeem)", Dock = DockStyle.Bottom, Height = 18, ForeColor = Color.FromArgb(191, 219, 254), Font = new Font("Segoe UI", 8.25F) });
        hdr.Controls.Add(new Label { Text = name, Dock = DockStyle.Top, Height = 22, ForeColor = Color.White, Font = new Font("Segoe UI", 11F, FontStyle.Bold), UseMnemonic = false });

        var lblReward = new Label { Text = "Select Reward *:", Location = new Point(18, 70), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        var cmbReward = new ComboBox { Location = new Point(18, 92), Width = 448, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) };
        foreach (var r in rewards)
        {
            string tag = r.Cost > 0 && r.Cost > currentPts ? $" [Need {r.Cost - currentPts} more pts]" : "";
            cmbReward.Items.Add(r.Title + tag);
        }

        var lblPts = new Label { Text = "Points to Redeem *:", Location = new Point(18, 128), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        var numPts = new NumericUpDown { Location = new Point(18, 150), Width = 140, Minimum = 1, Maximum = Math.Max(150, currentPts), Value = Math.Min(25, currentPts), Font = new Font("Segoe UI", 9.5F) };
        var lblPreview = new Label { Location = new Point(170, 153), Size = new Size(296, 22), Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = RevCareTheme.SidebarBg };

        var lblJob = new Label { Text = "Link to Job Order (Optional):", Location = new Point(18, 186), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        var cmbJob = new ComboBox { Location = new Point(18, 208), Width = 448, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9F) };
        foreach (var j in customerJobs) cmbJob.Items.Add(j.Label);
        cmbJob.SelectedIndex = 0;

        var lblReason = new Label { Text = "Redemption Note *:", Location = new Point(18, 244), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        var txtReason = new TextBox { Location = new Point(18, 266), Width = 448, Font = new Font("Segoe UI", 9F) };

        var btnSave = new Button { Text = "Redeem Points", Location = new Point(346, 308), Size = new Size(120, 34) };
        var btnCancel = new Button { Text = "Cancel", Location = new Point(250, 308), Size = new Size(88, 34), DialogResult = DialogResult.Cancel };
        RevCareTheme.StylePrimaryButton(btnSave);
        RevCareTheme.StyleSecondaryButton(btnCancel);
        dlg.AcceptButton = btnSave;
        dlg.CancelButton = btnCancel;

        void UpdatePreview()
        {
            int pts = (int)numPts.Value;
            if (pts > currentPts)
            {
                lblPreview.Text = $"Insufficient points (need {pts - currentPts:N0} more pts)";
                lblPreview.ForeColor = RevCareTheme.Danger;
                btnSave.Enabled = false;
            }
            else
            {
                int rem = currentPts - pts;
                lblPreview.Text = $"Remaining: {currentPts:N0} → {rem:N0} pts";
                lblPreview.ForeColor = RevCareTheme.Success;
                btnSave.Enabled = true;
            }
        }

        cmbReward.SelectedIndexChanged += (_, _) =>
        {
            int idx = cmbReward.SelectedIndex;
            if (idx < 0 || idx >= rewards.Length) return;
            var r = rewards[idx];
            if (r.Cost > 0)
            {
                numPts.Enabled = false;
                numPts.Value = Math.Clamp(r.Cost, (int)numPts.Minimum, (int)numPts.Maximum);
            }
            else
            {
                numPts.Enabled = true;
                numPts.Value = Math.Min(25, currentPts);
            }
            txtReason.Text = r.Note;
            UpdatePreview();
        };

        numPts.ValueChanged += (_, _) => UpdatePreview();

        int defaultIdx = Array.FindLastIndex(rewards, r => r.Cost > 0 && r.Cost <= currentPts);
        cmbReward.SelectedIndex = defaultIdx >= 0 ? defaultIdx : rewards.Length - 1;

        dlg.Controls.AddRange([hdr, lblReward, cmbReward, lblPts, numPts, lblPreview, lblJob, cmbJob, lblReason, txtReason, btnCancel, btnSave]);

        btnSave.Click += async (_, _) =>
        {
            int pts = (int)numPts.Value;
            if (pts <= 0 || pts > currentPts)
            {
                MessageBox.Show(dlg, $"Insufficient points. Available balance is {currentPts:N0} pts.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(txtReason.Text))
            {
                MessageBox.Show(dlg, "Redemption note is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                btnSave.Enabled = false;
                int? linkedJobId = cmbJob.SelectedIndex > 0 && cmbJob.SelectedIndex < customerJobs.Count
                    ? customerJobs[cmbJob.SelectedIndex].Id
                    : null;
                await api.Send("POST", "crm/retentions/loyalty/redeem", new JsonObject
                {
                    ["customerId"] = cid,
                    ["jobOrderId"] = linkedJobId,
                    ["pointsToRedeem"] = pts,
                    ["reason"] = txtReason.Text.Trim()
                });
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex)
            {
                btnSave.Enabled = true;
                MessageBox.Show(dlg, ex.Message, "Redeem Points", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        if (dlg.ShowDialog(this) == DialogResult.OK)
            await LoadAsync();
    }

    private async Task AdjustPointsForSelectedAsync()
    {
        if (grid.CurrentRow?.DataBoundItem is not DataRowView drv || !drv.DataView.Table!.Columns.Contains("CustomerId")) return;
        int cid = Convert.ToInt32(drv["CustomerId"]);
        string name = drv["Customer"]?.ToString() ?? $"Customer #{cid}";
        int currentPts = drv.DataView.Table.Columns.Contains("Points") && int.TryParse(drv["Points"]?.ToString(), out int p) ? p : 0;
        string currentTier = drv.DataView.Table.Columns.Contains("Loyalty Tier") ? (drv["Loyalty Tier"]?.ToString() ?? "Bronze") : "Bronze";

        using var dlg = new Form
        {
            Text = $"Adjust Loyalty Points — {name}",
            Size = new Size(460, 360),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = Color.White
        };

        var hdr = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = RevCareTheme.SidebarBg, Padding = new Padding(16, 8, 16, 8) };
        hdr.Controls.Add(new Label { Text = $"Current Balance: {currentPts:N0} pts  •  Tier: {currentTier}", Dock = DockStyle.Bottom, Height = 18, ForeColor = Color.FromArgb(191, 219, 254), Font = new Font("Segoe UI", 8.75F) });
        hdr.Controls.Add(new Label { Text = name, Dock = DockStyle.Top, Height = 22, ForeColor = Color.White, Font = new Font("Segoe UI", 11F, FontStyle.Bold), UseMnemonic = false });

        var lblAction = new Label { Text = "Action:", Location = new Point(18, 70), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        var rdoAward = new RadioButton { Text = "Award Bonus Points (+)", Location = new Point(18, 94), AutoSize = true, Checked = true, Font = new Font("Segoe UI", 9F) };
        var rdoDeduct = new RadioButton { Text = "Deduct Points (-)", Location = new Point(210, 94), AutoSize = true, Enabled = currentPts > 0, Font = new Font("Segoe UI", 9F) };

        var lblPts = new Label { Text = "Points Amount *:", Location = new Point(18, 126), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        var numPts = new NumericUpDown { Location = new Point(18, 150), Width = 160, Minimum = 1, Maximum = 100000, Value = 50, Font = new Font("Segoe UI", 9.5F) };
        var lblPreview = new Label { Location = new Point(190, 153), Size = new Size(240, 22), Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = RevCareTheme.Success };

        var lblReason = new Label { Text = "Reason *:", Location = new Point(18, 186), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        var chips = new FlowLayoutPanel { Location = new Point(18, 208), Size = new Size(410, 28), WrapContents = false };
        var txtReason = new TextBox { Location = new Point(18, 240), Width = 410, PlaceholderText = "e.g. Anniversary bonus / Manual correction" };
        foreach (var preset in new[] { "Anniversary bonus", "Service recovery", "Manual correction" })
        {
            var chip = new Button { Text = preset, AutoSize = true, Height = 23, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(241, 245, 249), ForeColor = RevCareTheme.SidebarBg, Font = new Font("Segoe UI", 7.75F, FontStyle.Bold), Cursor = Cursors.Hand };
            chip.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            chip.Click += (_, _) => txtReason.Text = preset;
            chips.Controls.Add(chip);
        }

        var btnSave = new Button { Text = "Apply Points", Location = new Point(308, 280), Size = new Size(120, 34) };
        var btnCancel = new Button { Text = "Cancel", Location = new Point(212, 280), Size = new Size(88, 34), DialogResult = DialogResult.Cancel };
        RevCareTheme.StylePrimaryButton(btnSave);
        RevCareTheme.StyleSecondaryButton(btnCancel);
        dlg.AcceptButton = btnSave;
        dlg.CancelButton = btnCancel;

        void UpdatePreview()
        {
            int amt = (int)numPts.Value;
            int delta = rdoAward.Checked ? amt : -amt;
            int next = currentPts + delta;
            if (next < 0)
            {
                lblPreview.Text = $"Exceeds balance (max {currentPts:N0} pts)";
                lblPreview.ForeColor = RevCareTheme.Danger;
                btnSave.Enabled = false;
            }
            else
            {
                lblPreview.Text = $"New Balance: {currentPts:N0} → {next:N0} pts";
                lblPreview.ForeColor = rdoAward.Checked ? RevCareTheme.Success : RevCareTheme.SidebarBg;
                btnSave.Enabled = true;
            }
        }
        rdoAward.CheckedChanged += (_, _) => UpdatePreview();
        rdoDeduct.CheckedChanged += (_, _) => UpdatePreview();
        numPts.ValueChanged += (_, _) => UpdatePreview();
        UpdatePreview();

        dlg.Controls.AddRange([hdr, lblAction, rdoAward, rdoDeduct, lblPts, numPts, lblPreview, lblReason, chips, txtReason, btnCancel, btnSave]);

        btnSave.Click += async (_, _) =>
        {
            int amt = (int)numPts.Value;
            int delta = rdoAward.Checked ? amt : -amt;
            if (currentPts + delta < 0)
            {
                MessageBox.Show(dlg, $"Cannot deduct more than the current balance ({currentPts:N0} pts).", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(txtReason.Text))
            {
                MessageBox.Show(dlg, "Reason is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                btnSave.Enabled = false;
                await api.Send("POST", "crm/retentions/loyalty/adjust", new JsonObject
                {
                    ["customerId"] = cid,
                    ["pointsDelta"] = delta,
                    ["reason"] = txtReason.Text.Trim()
                });
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex)
            {
                btnSave.Enabled = true;
                MessageBox.Show(dlg, ex.Message, "Loyalty Points", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        if (dlg.ShowDialog(this) == DialogResult.OK)
            await LoadAsync();
    }

    private async Task UpdateSelectedOutreachAsync()
    {
        if (grid.CurrentRow?.DataBoundItem is not DataRowView drv || !drv.DataView.Table!.Columns.Contains("OutreachId")) return;
        int oid = Convert.ToInt32(drv["OutreachId"]);
        string name = drv["Customer"]?.ToString() ?? $"Outreach #{oid}";
        string outcome = drv["Outcome"]?.ToString() ?? "Pending";
        string solution = drv["Solution / Action"]?.ToString() ?? "";
        if (await PlanBActionDialogs.ShowUpdateOutreachOutcomeAsync(this, api, oid, name, outcome, solution))
            await LoadAsync();
    }

    private async Task LogOutreachForSelectedAsync()
    {
        if (grid.CurrentRow?.DataBoundItem is not DataRowView drv || !drv.DataView.Table!.Columns.Contains("CustomerId")) return;
        int cid = Convert.ToInt32(drv["CustomerId"]);
        string name = drv["Customer"]?.ToString() ?? $"Customer #{cid}";
        string seg = drv["Segment"]?.ToString() ?? "Due for Follow-Up";
        if (await PlanBActionDialogs.ShowRetentionOutreachAsync(this, api, cid, name, seg))
            await LoadAsync();
    }

    private void ShowSelectedRowDetailsPopup()
    {
        if (grid.CurrentRow?.DataBoundItem is not DataRowView drv || drv.DataView.Table == null) return;
        string mode = viewFilter.SelectedItem?.ToString() ?? "Retention Record";

        using var dlg = new Form
        {
            Text = $"{mode} — Full Details",
            Size = new Size(580, 520),
            MinimumSize = new Size(460, 380),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.Sizable,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = Color.White
        };

        var hdr = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = RevCareTheme.SidebarBg, Padding = new Padding(16, 0, 16, 0) };
        hdr.Controls.Add(new Label
        {
            Text = $"{mode} — Record Details",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            UseMnemonic = false
        });

        var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(16, 12, 16, 12), BackColor = Color.White };
        var tbl = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            BackColor = Color.White
        };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        int rowIdx = 0;
        foreach (DataColumn col in drv.DataView.Table.Columns)
        {
            if (col.ColumnName is "CustomerId" or "OutreachId" or "PromotionCampaignId") continue;
            string val = drv[col.ColumnName]?.ToString() ?? "";
            if (string.IsNullOrWhiteSpace(val)) val = "—";

            var lblKey = new Label
            {
                Text = col.ColumnName,
                AutoSize = true,
                Margin = new Padding(0, 6, 10, 6),
                Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
                ForeColor = RevCareTheme.TextSecondary,
                UseMnemonic = false
            };
            var lblVal = new Label
            {
                Text = val,
                AutoSize = true,
                MaximumSize = new Size(360, 0),
                Margin = new Padding(0, 6, 0, 6),
                Font = new Font("Segoe UI", 9.25F),
                ForeColor = RevCareTheme.TextPrimary,
                UseMnemonic = false
            };
            tbl.Controls.Add(lblKey, 0, rowIdx);
            tbl.Controls.Add(lblVal, 1, rowIdx);
            tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rowIdx++;
        }
        tbl.RowCount = rowIdx;
        body.Controls.Add(tbl);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 50, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(14, 8, 14, 8) };
        var btnClose = new Button { Text = "Close", Dock = DockStyle.Right, Width = 96, DialogResult = DialogResult.OK };
        RevCareTheme.StylePrimaryButton(btnClose);
        footer.Controls.Add(btnClose);

        dlg.Controls.AddRange([body, footer, hdr]);
        dlg.AcceptButton = btnClose;
        dlg.CancelButton = btnClose;
        dlg.ShowDialog(this);
    }
}
