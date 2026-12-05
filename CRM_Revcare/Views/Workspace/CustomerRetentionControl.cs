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

internal sealed class CustomerRetentionControl : UserControl
{
    private static readonly Color NavyHeader = Color.FromArgb(30, 58, 95);
    private static readonly Color PageBg = Color.FromArgb(244, 246, 250);
    private static readonly Color CardBorder = Color.FromArgb(224, 230, 238);

    private readonly TenantApiClient api;
    private readonly ComboBox viewFilter;
    private readonly DataGridView grid;
    private readonly Button btnOutreach, btnUpdateOutcome, btnPromo, btnBiAction, btnRefresh;
    private readonly Label[] kpiValues = new Label[5];
    private readonly Label lblGridHeader = new() { Text = "Manage Loyalty & Promotions — Retention & Outreach Hub", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.White, Font = new Font("Segoe UI", 9.25F, FontStyle.Bold) };

    private List<JsonObject> customers = new();
    private List<JsonObject> outreaches = new();
    private List<JsonObject> promotions = new();
    private List<JsonObject> unconvertedInquiries = new();

    public CustomerRetentionControl(TenantApiClient api)
    {
        this.api = api;
        Dock = DockStyle.Fill;
        BackColor = PageBg;
        Padding = new Padding(14, 10, 14, 14);

        var top = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(10, 8, 10, 6),
            BackColor = Color.White,
            WrapContents = false
        };
        top.Paint += DrawBorder;

        viewFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 4, 8, 4) };
        viewFilter.Items.AddRange([
            "All Customers",
            "90-Day Return Eligible",
            "Due for Follow-Up",
            "Low CSAT Recovery",
            "VIP Repeat",
            "Unconverted Inquiries",
            "Outreach History",
            "Active Promotions"
        ]);
        viewFilter.SelectedIndex = 0;

        btnOutreach = new Button { Text = "Log Retention Outreach", Size = new Size(166, 32), Margin = new Padding(0, 2, 8, 2), Enabled = false };
        btnUpdateOutcome = new Button { Text = "Update Outcome", Size = new Size(126, 32), Margin = new Padding(0, 2, 8, 2), Visible = false, Enabled = false };
        btnPromo = new Button { Text = "+ Create Promotion", Size = new Size(146, 32), Margin = new Padding(0, 2, 8, 2), Visible = api.Has("Staff.Manage") && api.HasFeature("Btn.Bi.CreateAction") };
        btnBiAction = new Button { Text = "Document BI Action", Size = new Size(144, 32), Margin = new Padding(0, 2, 8, 2), Visible = api.Has("Reports.Read") && api.HasModule("BusinessActions") && api.HasFeature("Btn.Bi.CreateAction") };
        btnRefresh = new Button { Text = "Refresh", Size = new Size(78, 32), Margin = new Padding(0, 2, 8, 2) };

        RevCareTheme.StylePrimaryButton(btnOutreach);
        RevCareTheme.StyleSecondaryButton(btnUpdateOutcome);
        RevCareTheme.StyleSecondaryButton(btnPromo);
        RevCareTheme.StyleSecondaryButton(btnBiAction);
        RevCareTheme.StyleSecondaryButton(btnRefresh);

        top.Controls.AddRange([viewFilter, btnOutreach, btnUpdateOutcome, btnPromo, btnBiAction, btnRefresh]);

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
        for (int i = 0; i < 5; i++)
        {
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(i == 0 ? 0 : 4, 0, i == 4 ? 0 : 4, 0) };
            card.Paint += DrawBorder;
            var stripe = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = kpiDefs[i].Accent };
            var lblT = new Label { Text = kpiDefs[i].Title, Location = new Point(12, 10), AutoSize = true, Font = new Font("Segoe UI", 8F, FontStyle.Bold), ForeColor = RevCareTheme.TextSecondary };
            var lblV = new Label { Text = "0", Location = new Point(12, 30), AutoSize = true, Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) };
            kpiValues[i] = lblV;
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
            RowTemplate = { Height = 32 }
        };
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = NavyHeader;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);

        gridCard.Controls.Add(grid);
        gridCard.Controls.Add(hdr);

        Controls.Add(gridCard);
        Controls.Add(kpiRow);
        Controls.Add(top);

        viewFilter.SelectedIndexChanged += (_, _) => RenderGrid();
        grid.SelectionChanged += (_, _) => UpdateActionState();
        btnRefresh.Click += async (_, _) => await LoadAsync();
        btnOutreach.Click += async (_, _) => await LogOutreachForSelectedAsync();
        btnUpdateOutcome.Click += async (_, _) => await UpdateSelectedOutreachAsync();
        btnPromo.Click += async (_, _) =>
        {
            if (await PlanBActionDialogs.ShowCreatePromotionAsync(this, api))
                await LoadAsync();
        };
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

        var counts = data["counts"] as JsonObject;
        kpiValues[0].Text = counts?["dueOr90Day"]?.ToString() ?? "0";
        kpiValues[1].Text = counts?["lowCsatRecovery"]?.ToString() ?? "0";
        kpiValues[2].Text = counts?["vipRepeat"]?.ToString() ?? "0";
        kpiValues[3].Text = counts?["unconvertedInquiries"]?.ToString() ?? "0";
        kpiValues[4].Text = counts?["activePromotions"]?.ToString() ?? "0";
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
                    o["responsibleStaff"]?.ToString() ?? "—",
                    o["createdBy"]?.ToString() ?? "—",
                    RevCareTheme.FormatUtcTimestamp(o["createdAtUtc"]?.ToString(), ""));
            }
        }
        else if (mode == "Active Promotions")
        {
            dt.Columns.Add("Code", typeof(string));
            dt.Columns.Add("Campaign Name", typeof(string));
            dt.Columns.Add("Discount", typeof(string));
            dt.Columns.Add("Scope", typeof(string));
            dt.Columns.Add("Target Reason", typeof(string));
            dt.Columns.Add("Used", typeof(int));
            dt.Columns.Add("Active", typeof(string));
            foreach (var p in promotions)
            {
                string disc = p["discountType"]?.ToString() == "Percent" ? $"{p["discountValue"]}%" : $"₱{p["discountValue"]}";
                dt.Rows.Add(p["code"]?.ToString(), p["name"]?.ToString(), disc, p["scope"]?.ToString(), p["targetReason"]?.ToString(), p["timesUsed"]?.GetValue<int>() ?? 0, (p["isActive"]?.GetValue<bool>() ?? false) ? "Yes" : "No");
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
        else
        {
            dt.Columns.Add("CustomerId", typeof(int));
            dt.Columns.Add("Customer", typeof(string));
            dt.Columns.Add("Contact", typeof(string));
            dt.Columns.Add("Vehicle", typeof(string));
            dt.Columns.Add("Segment", typeof(string));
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
                    c["completedVisits"]?.GetValue<int>() ?? 0,
                    RevCareTheme.FormatPeso(c["lifetimeSpend"]?.ToString(), "₱0.00"),
                    c["daysSinceLastVisit"] != null ? c["daysSinceLastVisit"]!.ToString() + "d" : "—",
                    c["avgRating"] != null ? c["avgRating"]!.ToString() + " ★" : "—",
                    c["outreachCount"]?.GetValue<int>() ?? 0);
            }
        }

        grid.DataSource = dt;
        if (grid.Columns.Contains("CustomerId")) grid.Columns["CustomerId"]!.Visible = false;
        if (grid.Columns.Contains("OutreachId")) grid.Columns["OutreachId"]!.Visible = false;
        UpdateActionState();
    }

    private void UpdateActionState()
    {
        var table = (grid.CurrentRow?.DataBoundItem as DataRowView)?.DataView.Table;
        btnOutreach.Enabled = table?.Columns.Contains("CustomerId") == true;
        bool isOutreachHistory = string.Equals(viewFilter.SelectedItem?.ToString(), "Outreach History", StringComparison.Ordinal);
        btnUpdateOutcome.Visible = isOutreachHistory;
        btnUpdateOutcome.Enabled = isOutreachHistory && table?.Columns.Contains("OutreachId") == true;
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
}
