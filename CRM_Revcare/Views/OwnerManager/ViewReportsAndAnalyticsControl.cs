#nullable enable
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal sealed class BusinessIntelligenceControl : UserControl
{
    private static readonly Color NavyHeader = Color.FromArgb(30, 58, 95);
    private static readonly Color PageBg = Color.FromArgb(244, 246, 250);
    private static readonly Color CardBorder = Color.FromArgb(224, 230, 238);

    private readonly TenantApiClient api;
    private readonly Action<string, string?> navigateAction;
    private readonly Func<string, string, bool, Task> openReportAction;
    private readonly Action<string, string?, string>? onGraphDrilldown;
    private readonly Func<string, string, bool, Task>? exportPdfAction;

    private readonly ComboBox rangeSelector;
    private readonly ComboBox branchSelector;
    private readonly DateTimePicker dtpFrom, dtpTo;
    private readonly Button btnApplyCustom, btnRefresh, btnReport, btnFullReport, btnExportPdf, btnActionLog, btnPendingPromos;
    private readonly Label lblRangeMeta;
    private readonly Label lblStatTicket, lblStatTurnaround, lblStatForecast, lblStatOutliers;

    private readonly Label[] kpiTitleLabels = new Label[6];
    private readonly Label[] kpiValueLabels = new Label[6];
    private readonly Label[] kpiSubLabels = new Label[6];
    private readonly Panel[] kpiCards = new Panel[6];

    private readonly InteractiveBiChartPanel[] chartPanels = new InteractiveBiChartPanel[7];
    private readonly FlowLayoutPanel recommendedFlow;
    private JsonObject? currentDashboard;

    public BusinessIntelligenceControl(
        TenantApiClient api,
        Action<string, string?> navigateAction,
        Func<string, string, bool, Task> openReportAction,
        Action<string, string?, string>? onGraphDrilldown = null,
        Func<string, string, bool, Task>? exportPdfAction = null)
    {
        this.api = api;
        this.navigateAction = navigateAction;
        this.openReportAction = openReportAction;
        this.onGraphDrilldown = onGraphDrilldown;
        this.exportPdfAction = exportPdfAction;

        Dock = DockStyle.Fill;
        BackColor = PageBg;
        AutoScroll = true;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            Padding = new Padding(14, 10, 14, 14),
            BackColor = PageBg
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        // 1. Date Range & Report Toolbar (workspace header already shows the page title)
        var headerBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 40,
            Margin = new Padding(0, 0, 0, 8),
            BackColor = PageBg
        };

        lblRangeMeta = new Label
        {
            Text = "Granularity: Monthly",
            Dock = DockStyle.Left,
            Width = 215,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false,
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextSecondary
        };

        var toolbarRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0),
            BackColor = PageBg
        };

        btnExportPdf = new Button
        {
            Text = "Export PDF ▾",
            Size = new Size(106, 30),
            Margin = new Padding(6, 0, 0, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(185, 28, 28),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            UseMnemonic = false,
            Visible = exportPdfAction != null
        };
        btnExportPdf.FlatAppearance.BorderSize = 0;
        btnFullReport = new Button { Text = "Full Report", Size = new Size(88, 30), Margin = new Padding(6, 0, 0, 0) };
        btnReport = new Button { Text = "Summary", Size = new Size(78, 30), Margin = new Padding(6, 0, 0, 0) };
        btnRefresh = new Button { Text = "Refresh", Size = new Size(82, 30), Margin = new Padding(6, 0, 0, 0) };
        btnApplyCustom = new Button { Text = "Apply", Size = new Size(64, 30), Visible = false, Margin = new Padding(6, 0, 0, 0) };
        dtpTo = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 98, Visible = false, Value = DateTime.Today, Margin = new Padding(4, 3, 0, 0) };
        var lblTo = new Label { Text = "To:", AutoSize = true, Visible = false, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = RevCareTheme.TextSecondary, Margin = new Padding(6, 7, 2, 0) };
        dtpFrom = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 98, Visible = false, Value = DateTime.Today.AddDays(-30), Margin = new Padding(4, 3, 0, 0) };
        var lblFrom = new Label { Text = "From:", AutoSize = true, Visible = false, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = RevCareTheme.TextSecondary, Margin = new Padding(6, 7, 2, 0) };

        rangeSelector = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 142,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Margin = new Padding(4, 3, 0, 0)
        };
        rangeSelector.Items.AddRange([
            "Last 10 Days",
            "Last 20 Days",
            "Last 30 Days",
            "Last 60 Days",
            "Last 90 Days",
            "Last 6 Months",
            "All Time",
            "Custom Range..."
        ]);
        rangeSelector.SelectedIndex = 5; // Last 6 Months

        branchSelector = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 175,
            DropDownWidth = 290,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Margin = new Padding(4, 3, 6, 0),
            Visible = false
        };
        branchSelector.Items.Add("All Branches");
        branchSelector.SelectedIndex = 0;
        branchSelector.SelectedIndexChanged += async (_, _) =>
        {
            if (Visible) await LoadAsync();
        };
        if (api.HasModule("Branching") && string.IsNullOrWhiteSpace(api.BranchCode))
            _ = LoadBranchesAsync();

        var lblRangeCaption = new Label
        {
            Text = "Date Range:",
            AutoSize = true,
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextPrimary,
            Margin = new Padding(0, 7, 2, 0)
        };

        RevCareTheme.StylePrimaryButton(btnRefresh);
        RevCareTheme.StyleSecondaryButton(btnReport);
        RevCareTheme.StyleSecondaryButton(btnFullReport);
        RevCareTheme.StylePrimaryButton(btnApplyCustom);

        // Right-to-left order adds from right edge inward
        toolbarRight.Controls.AddRange([btnExportPdf, btnFullReport, btnReport, btnRefresh, btnApplyCustom, dtpTo, lblTo, dtpFrom, lblFrom, rangeSelector, lblRangeCaption, branchSelector]);
        headerBar.Controls.Add(toolbarRight);
        headerBar.Controls.Add(lblRangeMeta);
        root.Controls.Add(headerBar);

        // 2. 6 Clickable KPI Cards
        var kpiTable = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 86,
            ColumnCount = 6,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 10)
        };
        for (int i = 0; i < 6; i++) kpiTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 6F));

        var kpiDefs = new (string Title, string GraphKey, string TargetModule, string? Segment, Color Accent, Color IconBg, string Glyph)[]
        {
            ("Net Collections", "revenue", "payments", null, Color.FromArgb(37, 99, 235), Color.FromArgb(239, 246, 255), "₱"),
            ("Retention Rate", "retention", "retentions", "90-Day Return Eligible", Color.FromArgb(22, 163, 74), Color.FromArgb(240, 253, 244), "↻"),
            ("Satisfaction (CSAT)", "satisfaction", "feedbacks", null, Color.FromArgb(124, 58, 237), Color.FromArgb(245, 243, 255), "★"),
            ("Inquiry Conversion", "conversion", "inquiries", null, Color.FromArgb(217, 119, 6), Color.FromArgb(255, 251, 235), "▽"),
            ("Job Throughput", "service-demand", "workshop", null, Color.FromArgb(14, 165, 233), Color.FromArgb(240, 249, 255), "⚙"),
            ("Open Complaints", "complaints", "complaints", null, Color.FromArgb(220, 38, 38), Color.FromArgb(254, 242, 242), "!")
        };

        for (int i = 0; i < 6; i++)
        {
            var def = kpiDefs[i];
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(i == 0 ? 0 : 4, 0, i == 5 ? 0 : 4, 0),
                Padding = new Padding(0),
                Cursor = Cursors.Hand
            };
            card.Paint += (_, pe) =>
            {
                using var pen = new Pen(CardBorder, 1);
                pe.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };

            var stripe = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = def.Accent };
            var iconHost = new Panel { Dock = DockStyle.Left, Width = 38, BackColor = Color.White, Cursor = Cursors.Hand };
            var iconBadge = new Label
            {
                Text = def.Glyph,
                Size = new Size(28, 28),
                Location = new Point(7, 27),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = def.Accent,
                BackColor = def.IconBg,
                Cursor = Cursors.Hand
            };
            iconHost.Controls.Add(iconBadge);

            var textHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(2, 8, 6, 6), BackColor = Color.White, Cursor = Cursors.Hand };
            var lblT = new Label { Text = def.Title, Dock = DockStyle.Top, Height = 18, Font = new Font("Segoe UI", 8F, FontStyle.Bold), ForeColor = RevCareTheme.TextSecondary, AutoEllipsis = true, UseMnemonic = false, Cursor = Cursors.Hand };
            var lblV = new Label { Text = "—", Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI", 14F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42), AutoEllipsis = true, Cursor = Cursors.Hand };
            var lblS = new Label { Text = "Click to open →", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 7.4F, FontStyle.Bold), ForeColor = def.Accent, AutoEllipsis = true, UseMnemonic = false, Cursor = Cursors.Hand };
            textHost.Controls.AddRange([lblS, lblV, lblT]);

            card.Controls.AddRange([textHost, iconHost, stripe]);
            void OnClick(object? _, EventArgs __)
            {
                if (onGraphDrilldown != null) onGraphDrilldown(def.GraphKey, null, GetCurrentRangeQuery());
                else navigateAction(def.TargetModule, def.Segment);
            }
            void SetHover(bool hot)
            {
                Color bg = hot ? Color.FromArgb(248, 250, 252) : Color.White;
                card.BackColor = bg;
                iconHost.BackColor = bg;
                textHost.BackColor = bg;
            }
            card.Click += OnClick;
            iconHost.Click += OnClick;
            iconBadge.Click += OnClick;
            textHost.Click += OnClick;
            lblT.Click += OnClick;
            lblV.Click += OnClick;
            lblS.Click += OnClick;
            card.MouseEnter += (_, _) => SetHover(true);
            textHost.MouseEnter += (_, _) => SetHover(true);
            lblT.MouseEnter += (_, _) => SetHover(true);
            lblV.MouseEnter += (_, _) => SetHover(true);
            lblS.MouseEnter += (_, _) => SetHover(true);
            card.MouseLeave += (_, _) => SetHover(false);
            textHost.MouseLeave += (_, _) => SetHover(false);

            kpiCards[i] = card;
            kpiTitleLabels[i] = lblT;
            kpiValueLabels[i] = lblV;
            kpiSubLabels[i] = lblS;
            kpiTable.Controls.Add(card, i, 0);
        }
        root.Controls.Add(kpiTable);

        // 2b. Compact Statistical Insights Strip (powered by Microsoft.Data.Analysis)
        var statsStrip = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 36,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, 10),
            Padding = new Padding(10, 0, 10, 0)
        };
        for (int i = 0; i < 4; i++) statsStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        statsStrip.Paint += (_, pe) =>
        {
            using var pen = new Pen(CardBorder, 1);
            pe.Graphics.DrawRectangle(pen, 0, 0, statsStrip.Width - 1, statsStrip.Height - 1);
        };
        Label MakeStatLabel(string initText, Color color) => new()
        {
            Text = initText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseMnemonic = false,
            Font = new Font("Segoe UI", 8.0F, FontStyle.Bold),
            ForeColor = color
        };
        lblStatTicket = MakeStatLabel("Ticket Stats: —", RevCareTheme.TextPrimary);
        lblStatTurnaround = MakeStatLabel("Turnaround: —", RevCareTheme.TextPrimary);
        lblStatForecast = MakeStatLabel("Revenue Forecast: —", Color.FromArgb(37, 99, 235));
        lblStatOutliers = MakeStatLabel("Outliers: —", Color.FromArgb(22, 163, 74));
        statsStrip.Controls.Add(lblStatTicket, 0, 0);
        statsStrip.Controls.Add(lblStatTurnaround, 1, 0);
        statsStrip.Controls.Add(lblStatForecast, 2, 0);
        statsStrip.Controls.Add(lblStatOutliers, 3, 0);
        root.Controls.Add(statsStrip);

        // 3. Main Split: 2x4 Spacious Charts Grid (Left 70%) + Actions (Based on BI) Sidebar (Right 30%)
        var mainSplit = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 980,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0)
        };
        mainSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70F));
        mainSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
        mainSplit.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var chartsGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            Margin = new Padding(0, 0, 10, 0)
        };
        for (int c = 0; c < 2; c++) chartsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        for (int r = 0; r < 4; r++) chartsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));

        var chartMeta = new (string Title, string AxisCaption, BiChartKind Kind, string GraphKey, string Module, string Finding, string Action)[]
        {
            ("1. Monthly Revenue Trend", "Net Collections", BiChartKind.Line, "revenue", "payments", "Declining revenue", "Create targeted promotion"),
            ("2. Customer Retention Rate", "90-day Return Rate", BiChartKind.LinePercent, "retention", "retentions", "Low customer retention", "Create customer follow-up"),
            ("3. Service Demand Analysis", "Completed Services", BiChartKind.HorizontalBar, "service-demand", "workshop", "High service demand", "Create service bundle"),
            ("4. Inquiry-to-Job Order Conversion", "Conversion Funnel", BiChartKind.Funnel, "conversion", "inquiries", "Low inquiry conversion", "Create inquiry follow-up"),
            ("5. Complaints by Category", "Number of Complaints", BiChartKind.HorizontalBar, "complaints", "complaints", "Recurring complaints", "Create complaint resolution action"),
            ("6. Customer Satisfaction Analysis", "CSAT", BiChartKind.Donut, "satisfaction", "feedbacks", "Low satisfaction", "Create customer recovery action"),
            ("7. Top Customers (Net Spend)", "Top 5 Customers by Net Spend", BiChartKind.HorizontalBar, "top-customers", "retentions", "Low customer retention", "Create customer follow-up")
        };

        for (int i = 0; i < 7; i++)
        {
            var meta = chartMeta[i];
            var p = new InteractiveBiChartPanel(meta.Title, meta.AxisCaption, meta.Kind,
                onChartClick: label =>
                {
                    if (onGraphDrilldown != null) onGraphDrilldown(meta.GraphKey, label, GetCurrentRangeQuery());
                    else navigateAction(meta.Module, label);
                },
                onDocumentAction: async () =>
                {
                    await PlanBActionDialogs.ShowDocumentBiActionAsync(this, api, meta.Finding, meta.Action, meta.Title,
                        $"Action documented from BI graph '{meta.Title}'.", navigateAction);
                });
            if (i < 6)
            {
                int col = i % 2;
                int row = i / 2;
                p.Margin = new Padding(col == 0 ? 0 : 5, row == 0 ? 0 : 5, col == 1 ? 0 : 5, 5);
                chartPanels[i] = p;
                chartsGrid.Controls.Add(p, col, row);
            }
            else
            {
                p.Margin = new Padding(0, 5, 0, 0);
                chartPanels[i] = p;
                chartsGrid.Controls.Add(p, 0, 3);
                chartsGrid.SetColumnSpan(p, 2);
            }
        }
        mainSplit.Controls.Add(chartsGrid, 0, 0);

        // Right-hand Actions (Based on BI) panel beside the charts
        var actionsPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Margin = new Padding(4, 0, 0, 0),
            Padding = new Padding(1)
        };
        actionsPanel.Paint += (_, pe) =>
        {
            using var pen = new Pen(CardBorder, 1);
            pe.Graphics.DrawRectangle(pen, 0, 0, actionsPanel.Width - 1, actionsPanel.Height - 1);
        };

        var actionsHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 32,
            BackColor = NavyHeader,
            Padding = new Padding(10, 0, 8, 0)
        };
        var lblActionsTitle = new Label
        {
            Text = "Actions (Based on BI)",
            Dock = DockStyle.Fill,
            AutoSize = false,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 9.25F, FontStyle.Bold),
            ForeColor = Color.White
        };
        btnPendingPromos = new Button
        {
            Text = "Promos (0)",
            Dock = DockStyle.Right,
            Width = 84,
            Visible = false,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(124, 58, 237),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 4, 4, 4)
        };
        btnPendingPromos.FlatAppearance.BorderSize = 0;
        btnPendingPromos.Click += (_, _) => navigateAction("retentions", "Promotions & Approvals");

        btnActionLog = new Button
        {
            Text = "Log →",
            Dock = DockStyle.Right,
            Width = 72,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(43, 78, 124),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 4, 0, 4)
        };
        btnActionLog.FlatAppearance.BorderSize = 0;
        btnActionLog.Click += (_, _) => navigateAction("bi-actions", pendingBiCount > 0 ? "Pending Approval" : null);
        actionsHeader.Controls.AddRange([lblActionsTitle, btnPendingPromos, btnActionLog]);

        recommendedFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(8, 8, 8, 8),
            BackColor = Color.White
        };
        recommendedFlow.SizeChanged += (_, _) =>
        {
            int w = Math.Max(220, recommendedFlow.ClientSize.Width - 18);
            foreach (Control c in recommendedFlow.Controls)
            {
                if (c is Panel card) card.Width = w;
            }
        };

        actionsPanel.Controls.Add(recommendedFlow);
        actionsPanel.Controls.Add(actionsHeader);
        mainSplit.Controls.Add(actionsPanel, 1, 0);

        root.Controls.Add(mainSplit);
        Controls.Add(root);

        rangeSelector.SelectedIndexChanged += async (_, _) =>
        {
            bool custom = rangeSelector.SelectedItem?.ToString() == "Custom Range...";
            lblFrom.Visible = dtpFrom.Visible = lblTo.Visible = dtpTo.Visible = btnApplyCustom.Visible = custom;
            if (!custom) await LoadAsync();
        };
        btnApplyCustom.Click += async (_, _) => await LoadAsync();
        btnRefresh.Click += async (_, _) => await LoadAsync();
        btnReport.Click += async (_, _) => await openReportAction(GetCurrentRangeQueryWithBranch(), GetCurrentRangeLabel(), false);
        btnFullReport.Click += async (_, _) => await openReportAction(GetCurrentRangeQueryWithBranch(), GetCurrentRangeLabel(), true);
        if (exportPdfAction != null)
        {
            var pdfMenu = new ContextMenuStrip();
            pdfMenu.Items.Add("Export Summary Report (PDF)", null, async (_, _) =>
                await exportPdfAction(GetCurrentRangeQueryWithBranch(), GetCurrentRangeLabel(), false));
            pdfMenu.Items.Add("Export Full System Report (PDF)", null, async (_, _) =>
                await exportPdfAction(GetCurrentRangeQueryWithBranch(), GetCurrentRangeLabel(), true));
            btnExportPdf.Click += (_, _) => pdfMenu.Show(btnExportPdf, new Point(0, btnExportPdf.Height));
        }
    }

    private int? GetSelectedBranchId() =>
        branchSelector.Visible && branchSelector.SelectedItem is BiBranchOption opt && opt.BranchId > 0 ? opt.BranchId : null;

    public int? SelectedBranchId => GetSelectedBranchId();

    public string GetCurrentRangeQueryWithBranch()
    {
        string query = GetCurrentRangeQuery();
        if (GetSelectedBranchId() is int bid)
            query += $"&branchId={bid}";
        return query;
    }

    public string GetCurrentRangeLabel()
    {
        string sel = rangeSelector.SelectedItem?.ToString() ?? "Last 6 Months";
        string label = sel == "Custom Range..."
            ? $"{dtpFrom.Value:MMM d, yyyy} – {dtpTo.Value:MMM d, yyyy}"
            : sel;
        if (branchSelector.Visible && branchSelector.SelectedItem is BiBranchOption opt && opt.BranchId > 0)
            label += $" ({opt})";
        return label;
    }

    public string GetCurrentRangeQuery()
    {
        int tzOffsetMinutes = (int)Math.Round(TimeZoneInfo.Local.GetUtcOffset(DateTime.Now).TotalMinutes);
        string baseRange = rangeSelector.SelectedItem?.ToString() switch
        {
            "Last 10 Days" => "days=10",
            "Last 20 Days" => "days=20",
            "Last 30 Days" => "days=30",
            "Last 60 Days" => "days=60",
            "Last 90 Days" => "days=90",
            "Last 6 Months" => "days=180",
            "All Time" => "days=0",
            "Custom Range..." => $"fromUtc={Uri.EscapeDataString(DateTime.SpecifyKind(dtpFrom.Value.Date, DateTimeKind.Local).ToUniversalTime().ToString("O"))}&toUtc={Uri.EscapeDataString(DateTime.SpecifyKind(dtpTo.Value.Date.AddDays(1).AddSeconds(-1), DateTimeKind.Local).ToUniversalTime().ToString("O"))}",
            _ => "days=180"
        };
        return $"{baseRange}&tzOffsetMinutes={tzOffsetMinutes}";
    }

    public async Task LoadAsync()
    {
        string query = GetCurrentRangeQuery();
        if (branchSelector.Visible && branchSelector.SelectedItem is BiBranchOption opt && opt.BranchId > 0)
            query += $"&branchId={opt.BranchId}";

        UseWaitCursor = true;
        btnRefresh.Enabled = false;
        btnRefresh.Text = "Loading...";
        try
        {
            currentDashboard = await api.Send("GET", $"crm/bi/dashboard?{query}") as JsonObject;
            if (currentDashboard == null) return;

            RenderDashboard(currentDashboard);
            _ = UpdatePendingBiActionBadgeAsync();
        }
        finally
            {
                UseWaitCursor = false;
            btnRefresh.Enabled = true;
            btnRefresh.Text = "Refresh";
        }
    }

    private int pendingBiCount;

    private async Task UpdatePendingBiActionBadgeAsync()
    {
        try
        {
            int? selectedBranchId = GetSelectedBranchId();
            string actionsUrl = selectedBranchId.HasValue
                ? $"crm/bi/actions?status=Pending+Approval&branchId={selectedBranchId.Value}"
                : "crm/bi/actions?status=Pending+Approval";
            string retentionsUrl = selectedBranchId.HasValue
                ? $"crm/retentions/summary?branchId={selectedBranchId.Value}"
                : "crm/retentions/summary";

            var biTask = api.Send("GET", actionsUrl);
            Task<JsonNode?>? promoTask = api.Has("Staff.Manage") && api.HasModule("CustomerRetention")
                ? api.Send("GET", retentionsUrl)
                : null;
            if (promoTask != null) await Task.WhenAll(biTask, promoTask);
            else await biTask;

            if (IsDisposed || btnActionLog.IsDisposed) return;
            var node = await biTask;
            pendingBiCount = node is JsonArray arr ? arr.Count : 0;
            btnActionLog.Text = pendingBiCount > 0 ? $"Approve ({pendingBiCount}) →" : "Log →";
            btnActionLog.BackColor = pendingBiCount > 0 ? Color.FromArgb(217, 119, 6) : Color.FromArgb(43, 78, 124);
            btnActionLog.Width = pendingBiCount > 0 ? 104 : 72;

            if (promoTask != null && !btnPendingPromos.IsDisposed)
            {
                var retSummary = await promoTask as JsonObject;
                var promos = retSummary?["promotions"] as JsonArray;
                int pendingPromos = promos?.OfType<JsonObject>()
                    .Where(p => !selectedBranchId.HasValue || (p["branchId"]?.GetValue<int?>() is int pbid ? pbid == selectedBranchId.Value : true))
                    .Count(p => !(p["isActive"]?.GetValue<bool>() ?? true) && string.IsNullOrWhiteSpace(p["rejectionReason"]?.ToString())) ?? 0;
                btnPendingPromos.Visible = pendingPromos > 0;
                btnPendingPromos.Text = $"Promos ({pendingPromos})";
                btnPendingPromos.Width = pendingPromos >= 10 ? 90 : 82;
            }
        }
        catch { }
    }

    private async Task LoadBranchesAsync()
    {
        try
        {
            var branches = await api.GetBranchesAsync();
            if (IsDisposed) return;
            branchSelector.Items.Clear();
            branchSelector.Items.Add("All Branches");
            foreach (var node in branches)
            {
                if (node is not JsonObject b) continue;
                int bid = b["branchId"]?.GetValue<int>() ?? 0;
                string code = b["branchCode"]?.ToString() ?? "";
                string name = b["branchName"]?.ToString() ?? code;
                if (bid > 0 && !string.IsNullOrWhiteSpace(code))
                    branchSelector.Items.Add(new BiBranchOption(bid, $"{code} — {name}"));
            }
            int maxDrop = branchSelector.Width;
            foreach (var it in branchSelector.Items)
            {
                int w = TextRenderer.MeasureText(it?.ToString() ?? "", branchSelector.Font).Width + 28;
                if (w > maxDrop) maxDrop = w;
            }
            branchSelector.DropDownWidth = maxDrop;
            branchSelector.SelectedIndex = 0;
            branchSelector.Visible = branchSelector.Items.Count > 2;
        }
        catch { }
    }

    private sealed record BiBranchOption(int BranchId, string Display)
    {
        public override string ToString() => Display;
    }

    private void RenderDashboard(JsonObject dash)
    {
        var range = dash["range"] as JsonObject;
        string gran = range?["granularity"]?.ToString() ?? "Daily";
        var stats = dash["statistics"] as JsonObject;
        var tStats = stats?["ticketStats"] as JsonObject;
        var tatStats = stats?["turnaroundStats"] as JsonObject;
        var trendStats = stats?["revenueTrendStats"] as JsonObject;
        var anomStats = stats?["anomalies"] as JsonObject;
        lblRangeMeta.Text = $"{dash["tenantDisplayName"]}  •  Granularity: {gran}";
        if (stats != null)
        {
            double tMean = tStats?["mean"]?.GetValue<double>() ?? 0;
            double tMed = tStats?["median"]?.GetValue<double>() ?? 0;
            double tSd = tStats?["stdDev"]?.GetValue<double>() ?? 0;
            lblStatTicket.Text = $"Ticket: Mean ₱{tMean:N0} | Med ₱{tMed:N0} | SD ₱{tSd:N0}";

            double tatMean = tatStats?["meanHours"]?.GetValue<double>() ?? 0;
            double tatMed = tatStats?["medianHours"]?.GetValue<double>() ?? 0;
            double tatP90 = tatStats?["p90Hours"]?.GetValue<double>() ?? 0;
            lblStatTurnaround.Text = $"TAT: Mean {tatMean:0.#}h | Med {tatMed:0.#}h | P90 {tatP90:0.#}h";

            string dir = trendStats?["trendDirection"]?.ToString() ?? "Stable";
            double fc = trendStats?["nextPeriodForecast"]?.GetValue<double>() ?? 0;
            lblStatForecast.Text = $"Trend: {dir} | Next Forecast: ₱{fc:N0}";
            lblStatForecast.ForeColor = dir == "Growing" ? Color.FromArgb(22, 163, 74)
                : dir == "Declining" ? Color.FromArgb(220, 38, 38)
                : Color.FromArgb(37, 99, 235);

            int slowCnt = anomStats?["slowJobCount"]?.GetValue<int>() ?? 0;
            int highCnt = anomStats?["highTicketCount"]?.GetValue<int>() ?? 0;
            int lowCnt = anomStats?["lowTicketCount"]?.GetValue<int>() ?? 0;
            int totalAnom = slowCnt + highCnt + lowCnt;
            lblStatOutliers.Text = totalAnom == 0
                ? "Outliers: None detected"
                : $"Outliers: {slowCnt} slow (>P90), {highCnt + lowCnt} ticket";
            lblStatOutliers.ForeColor = totalAnom == 0 ? Color.FromArgb(22, 163, 74) : Color.FromArgb(217, 119, 6);
        }

        var kpis = dash["kpis"] as JsonObject;
        decimal net = kpis?["netCollections"]?.GetValue<decimal>() ?? 0m;
        double growth = kpis?["revenueGrowthPct"]?.GetValue<double>() ?? 0.0;
        double retPct = kpis?["retentionRatePct"]?.GetValue<double>() ?? 0.0;
        int retElig = kpis?["retentionEligible"]?.GetValue<int>() ?? 0;
        int retDone = kpis?["retentionReturned"]?.GetValue<int>() ?? 0;
        double retDelta = kpis?["retentionDeltaPp"]?.GetValue<double>() ?? 0.0;
        double csat = kpis?["csatScorePct"]?.GetValue<double>() ?? 0.0;
        double csatDelta = kpis?["csatDeltaPp"]?.GetValue<double>() ?? 0.0;
        int ratings = kpis?["totalRatings"]?.GetValue<int>() ?? 0;
        double conv = kpis?["conversionRatePct"]?.GetValue<double>() ?? 0.0;
        double convDelta = kpis?["conversionDeltaPp"]?.GetValue<double>() ?? 0.0;
        int inqTotal = kpis?["totalInquiries"]?.GetValue<int>() ?? 0;
        int inqConv = kpis?["convertedInquiries"]?.GetValue<int>() ?? 0;
        int jobsTotal = kpis?["totalJobsInRange"]?.GetValue<int>() ?? 0;
        int jobsDone = kpis?["completedJobsInRange"]?.GetValue<int>() ?? 0;
        double jobPct = kpis?["jobThroughputPct"]?.GetValue<double>() ?? 0.0;
        double avgTurn = kpis?["avgTurnaroundHours"]?.GetValue<double>() ?? 0.0;
        int openComp = kpis?["openComplaints"]?.GetValue<int>() ?? 0;
        int urgentComp = kpis?["urgentComplaints"]?.GetValue<int>() ?? 0;
        string topCompCat = kpis?["topComplaintCategory"]?.ToString() ?? "None";

        static string FormatPp(double delta) => delta == 0.0 ? "" : (delta > 0 ? $" • ▲ +{delta:0.#}pp" : $" • ▼ {delta:0.#}pp");

        kpiValueLabels[0].Text = RevCareTheme.FormatPeso(net.ToString("0"), "₱0");
        kpiSubLabels[0].Text = $"{(growth >= 0 ? "▲ +" : "▼ ")}{growth:0.#}% vs prior period";
        kpiSubLabels[0].ForeColor = growth >= 0 ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38);

        kpiValueLabels[1].Text = $"{retPct:0.#}%";
        kpiSubLabels[1].Text = $"{retDone}/{retElig} returned{FormatPp(retDelta)}";

        kpiValueLabels[2].Text = ratings > 0 ? $"{csat:0.#}%" : "No ratings";
        kpiSubLabels[2].Text = $"{ratings} ratings{FormatPp(csatDelta)}";

        kpiValueLabels[3].Text = inqTotal > 0 ? $"{conv:0.#}%" : "0%";
        kpiSubLabels[3].Text = $"{inqConv}/{inqTotal} converted{FormatPp(convDelta)}";

        kpiValueLabels[4].Text = jobsTotal > 0 ? $"{jobPct:0.#}%" : "0%";
        kpiSubLabels[4].Text = avgTurn > 0 ? $"{jobsDone}/{jobsTotal} done • {avgTurn:0.#}h avg" : $"{jobsDone}/{jobsTotal} jobs done";

        kpiValueLabels[5].Text = openComp.ToString();
        kpiSubLabels[5].Text = openComp > 0 ? $"{urgentComp} urgent • {topCompCat}" : "All resolved";

        var graphs = dash["graphs"] as JsonObject;

        // 1. Revenue Trend
        var revArr = (graphs?["revenueTrend"] as JsonArray)?.OfType<JsonObject>()
            .Select(x => new ChartDatum(x["label"]?.ToString() ?? "", (double)(x["netRevenue"]?.GetValue<decimal>() ?? 0m), RevCareTheme.FormatPeso((x["netRevenue"]?.GetValue<decimal>() ?? 0m).ToString("0"), "₱0"), Color.FromArgb(37, 99, 235)))
            .ToList() ?? new();
        chartPanels[0].SetData(revArr, centerLabel: null);

        // 2. Customer Retention Rate
        var retArr = (graphs?["retentionTrend"] as JsonArray)?.OfType<JsonObject>()
            .Select(x => new ChartDatum(x["label"]?.ToString() ?? "", x["retentionRatePct"]?.GetValue<double>() ?? 0.0, $"{x["retentionRatePct"]?.GetValue<double>() ?? 0:0.#}%", Color.FromArgb(22, 163, 74)))
            .ToList() ?? new();
        chartPanels[1].SetData(retArr, centerLabel: null);

        // 3. Service Demand Analysis
        var svcArr = (graphs?["serviceDemand"] as JsonArray)?.OfType<JsonObject>()
            .Select(x => new ChartDatum(
                x["serviceName"]?.ToString() ?? "",
                x["count"]?.GetValue<int>() ?? 0,
                $"{x["count"]?.GetValue<int>() ?? 0}",
                x["category"]?.ToString() == "Detailing" ? Color.FromArgb(56, 189, 248) : Color.FromArgb(37, 99, 235)))
            .ToList() ?? new();
        chartPanels[2].SetData(svcArr, centerLabel: null);

        // 4. Inquiry-to-Job Order Conversion Funnel
        var funnel = graphs?["conversionFunnel"] as JsonObject;
        int fInq = funnel?["inquiries"]?.GetValue<int>() ?? 0;
        int fEst = funnel?["estimatesPrepared"]?.GetValue<int>() ?? 0;
        int fApp = funnel?["customerApproved"]?.GetValue<int>() ?? 0;
        int fConv = funnel?["convertedToJobOrders"]?.GetValue<int>() ?? 0;
        var funnelData = new List<ChartDatum>
        {
            new("Customer Inquiries", fInq, $"{fInq} (100%)", Color.FromArgb(100, 116, 139)),
            new("Estimates Prepared", fEst, $"{fEst} ({(fInq > 0 ? Math.Round((double)fEst / fInq * 100, 0) : 0):0}%)", Color.FromArgb(59, 130, 246)),
            new("Customer Approved", fApp, $"{fApp} ({(fInq > 0 ? Math.Round((double)fApp / fInq * 100, 0) : 0):0}%)", Color.FromArgb(29, 78, 216)),
            new("Converted to Jobs", fConv, $"{fConv} ({(fInq > 0 ? Math.Round((double)fConv / fInq * 100, 0) : 0):0}%)", Color.FromArgb(22, 163, 74))
        };
        chartPanels[3].SetData(funnelData, centerLabel: $"{conv:0.#}%");

        // 5. Customer Complaint Analysis
        var compArr = (graphs?["complaintAnalysis"] as JsonArray)?.OfType<JsonObject>()
            .Select(x => new ChartDatum(
                x["category"]?.ToString() ?? "Other",
                x["count"]?.GetValue<int>() ?? 0,
                $"{x["count"]?.GetValue<int>() ?? 0}",
                Color.FromArgb(249, 115, 22)))
            .ToList() ?? new();
        chartPanels[4].SetData(compArr, centerLabel: null);

        // 6. Customer Satisfaction Distribution
        var satObj = graphs?["satisfactionDistribution"] as JsonObject;
        var satColors = new Dictionary<int, Color>
        {
            [5] = Color.FromArgb(22, 163, 74),
            [4] = Color.FromArgb(74, 222, 128),
            [3] = Color.FromArgb(148, 163, 184),
            [2] = Color.FromArgb(245, 158, 11),
            [1] = Color.FromArgb(220, 38, 38)
        };
        var satArr = (satObj?["buckets"] as JsonArray)?.OfType<JsonObject>()
            .Select(x =>
            {
                int sc = x["score"]?.GetValue<int>() ?? 5;
                int cnt = x["count"]?.GetValue<int>() ?? 0;
                return new ChartDatum(x["label"]?.ToString() ?? "", cnt, $"{cnt} ({x["percentage"]?.GetValue<double>() ?? 0:0.#}%)", satColors.GetValueOrDefault(sc, Color.Gray));
            })
            .ToList() ?? new();
        chartPanels[5].SetData(satArr, centerLabel: ratings > 0 ? $"{csat:0.#}%" : "0%");

        // 7. Top Customers (Net Spend)
        var topCustColors = new[]
        {
            Color.FromArgb(30, 58, 95),
            Color.FromArgb(37, 99, 235),
            Color.FromArgb(14, 165, 233),
            Color.FromArgb(22, 163, 74),
            Color.FromArgb(99, 102, 241)
        };
        var topCustArr = (graphs?["topCustomers"] as JsonArray)?.OfType<JsonObject>()
            .Select((x, idx) =>
            {
                decimal spend = x["netSpend"]?.GetValue<decimal>() ?? 0m;
                int jobs = x["jobCount"]?.GetValue<int>() ?? 0;
                return new ChartDatum(
                    x["customerName"]?.ToString() ?? "Customer",
                    (double)spend,
                    $"{RevCareTheme.FormatPeso(spend.ToString("0"), "₱0")} ({jobs} {(jobs == 1 ? "job" : "jobs")})",
                    topCustColors[idx % topCustColors.Length]);
            })
            .ToList() ?? new();
        chartPanels[6].SetData(topCustArr, centerLabel: null);

        // Recommended Actions (Beside charts)
        recommendedFlow.Controls.Clear();
        var recs = dash["recommendedActions"] as JsonArray;
        if (recs == null || recs.Count == 0)
        {
            recommendedFlow.Controls.Add(new Label { Text = "No critical BI anomalies in this date window.", AutoSize = true, ForeColor = RevCareTheme.TextSecondary, Padding = new Padding(4, 6, 4, 6) });
        }
        else
        {
            int cardWidth = Math.Max(220, recommendedFlow.ClientSize.Width - 18);
            foreach (var r in recs.OfType<JsonObject>())
            {
                recommendedFlow.Controls.Add(CreateRecommendationCard(r, cardWidth));
            }
        }
    }

    private static GraphicsPath CreateRoundedRectPath(Rectangle bounds, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private Panel CreateRecommendationCard(JsonObject rec, int cardWidth)
    {
        string finding = rec["sourceFinding"]?.ToString() ?? "";
        (Color accent, Color bg, string glyph) = finding switch
        {
            "Low customer retention" => (Color.FromArgb(22, 163, 74), Color.FromArgb(240, 253, 244), "↻"),
            "Low inquiry conversion" => (Color.FromArgb(37, 99, 235), Color.FromArgb(239, 246, 255), "▽"),
            "Declining revenue" => (Color.FromArgb(217, 119, 6), Color.FromArgb(255, 251, 235), "↘"),
            "Recurring complaints" => (Color.FromArgb(220, 38, 38), Color.FromArgb(254, 242, 242), "!"),
            "Low satisfaction" => (Color.FromArgb(124, 58, 237), Color.FromArgb(245, 243, 255), "★"),
            _ => (Color.FromArgb(14, 165, 233), Color.FromArgb(240, 249, 255), "◆")
        };

        string severity = rec["severity"]?.ToString() ?? "Medium";
        int activeCount = rec["activeActionCount"]?.GetValue<int>() ?? 0;
        string summaryText = rec["summary"]?.ToString() ?? "";

        int bodyWidth = Math.Max(140, cardWidth - 66);
        using var bodyFont = new Font("Segoe UI", 8.25F);
        int measuredBodyHeight = TextRenderer.MeasureText(
            summaryText,
            bodyFont,
            new Size(bodyWidth, 200),
            TextFormatFlags.WordBreak).Height;
        int bodyHeight = Math.Max(30, measuredBodyHeight + 4);
        int cardHeight = 42 + bodyHeight + 36;

        bool hovered = false;
        var card = new Panel
        {
            Width = cardWidth,
            Height = cardHeight,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, 8),
            Padding = new Padding(0)
        };
        card.Paint += (_, pe) =>
        {
            var g = pe.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(1, 1, card.Width - 3, card.Height - 3);
            using var path = CreateRoundedRectPath(rect, 8);
            using var fillBrush = new SolidBrush(hovered ? Color.FromArgb(248, 250, 252) : Color.White);
            g.FillPath(fillBrush, path);

            using var borderPen = new Pen(hovered ? Color.FromArgb(148, 163, 184) : Color.FromArgb(226, 232, 240), 1);
            g.DrawPath(borderPen, path);

            // Subtle left status strip clipped to card
            var prevClip = g.Clip;
            g.SetClip(path);
            using var accentBrush = new SolidBrush(severity == "High" ? Color.FromArgb(220, 38, 38) : accent);
            g.FillRectangle(accentBrush, 1, 1, 4, card.Height - 2);
            g.Clip = prevClip;
        };

        var iconBox = new Panel
        {
            Size = new Size(34, 34),
            Location = new Point(12, 12),
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand
        };
        iconBox.Paint += (_, pe) =>
        {
            pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var p = CreateRoundedRectPath(new Rectangle(0, 0, 33, 33), 8);
            using var br = new SolidBrush(bg);
            pe.Graphics.FillPath(br, p);
            TextRenderer.DrawText(
                pe.Graphics,
                glyph,
                new Font("Segoe UI Symbol", 11F, FontStyle.Bold),
                new Rectangle(0, 0, 34, 34),
                accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };

        // Top-right pill badge (Severity or Tracked count)
        string pillText = activeCount > 0
            ? $"{activeCount} ACTIVE"
            : (severity == "High" ? "HIGH" : severity == "Opportunity" ? "IDEA" : "MED");
        Color pillBg = activeCount > 0
            ? Color.FromArgb(220, 252, 231)
            : severity == "High" ? Color.FromArgb(254, 226, 226)
            : severity == "Opportunity" ? Color.FromArgb(224, 242, 254)
            : Color.FromArgb(241, 245, 249);
        Color pillFg = activeCount > 0
            ? Color.FromArgb(21, 128, 61)
            : severity == "High" ? Color.FromArgb(185, 28, 28)
            : severity == "Opportunity" ? Color.FromArgb(3, 105, 161)
            : Color.FromArgb(71, 85, 105);

        int pillW = activeCount > 0 ? 64 : 46;
        var pill = new Label
        {
            Text = pillText,
            Size = new Size(pillW, 20),
            Location = new Point(cardWidth - pillW - 12, 11),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 7.25F, FontStyle.Bold),
            BackColor = pillBg,
            ForeColor = pillFg
        };

        var lblTitle = new Label
        {
            Text = rec["title"]?.ToString() ?? "",
            Location = new Point(54, 11),
            Size = new Size(Math.Max(90, cardWidth - 54 - pillW - 18), 20),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            Font = new Font("Segoe UI", 9.25F, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42),
            AutoEllipsis = true,
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand
        };

        var lblReason = new Label
        {
            Text = summaryText,
            Location = new Point(54, 34),
            Size = new Size(bodyWidth, bodyHeight),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            Font = new Font("Segoe UI", 8.25F),
            ForeColor = Color.FromArgb(71, 85, 105),
            BackColor = Color.Transparent
        };

        int footerY = 38 + bodyHeight;
        var lnkOpen = new LinkLabel
        {
            Text = "Open module →",
            Location = new Point(54, footerY + 5),
            AutoSize = true,
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            LinkColor = Color.FromArgb(37, 99, 235),
            ActiveLinkColor = NavyHeader,
            LinkBehavior = LinkBehavior.HoverUnderline,
            BackColor = Color.Transparent
        };

        var btnCreate = new Button
        {
            Text = activeCount > 0 ? "+ Add Action" : "Create Action",
            Size = new Size(94, 26),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(cardWidth - 106, footerY),
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            FlatStyle = FlatStyle.Flat,
            BackColor = activeCount > 0 ? Color.White : NavyHeader,
            ForeColor = activeCount > 0 ? NavyHeader : Color.White,
            Cursor = Cursors.Hand
        };
        btnCreate.FlatAppearance.BorderColor = activeCount > 0 ? Color.FromArgb(203, 213, 225) : NavyHeader;

        string targetModule = rec["targetModule"]?.ToString() ?? "retentions";
        lblReason.Cursor = Cursors.Hand;
        card.Cursor = Cursors.Hand;
        void OpenDetails(object? _, EventArgs __) => _ = ShowRecommendationDetailsAsync(rec, targetModule);
        card.Click += OpenDetails;
        iconBox.Click += OpenDetails;
        lblTitle.Click += OpenDetails;
        pill.Click += OpenDetails;
        lblReason.Click += OpenDetails;
        lnkOpen.LinkClicked += (_, _) => navigateAction(targetModule, null);
        btnCreate.Click += async (_, _) =>
        {
            if (await PlanBActionDialogs.ShowDocumentBiActionAsync(
                this,
                api,
                rec["sourceFinding"]?.ToString(),
                rec["systemAction"]?.ToString(),
                rec["targetGroup"]?.ToString(),
                rec["suggestedReason"]?.ToString(),
                navigateAction))
            {
                await LoadAsync();
            }
        };

        void SetHover(bool on)
        {
            if (hovered == on) return;
            hovered = on;
            card.Invalidate();
        }
        card.MouseEnter += (_, _) => SetHover(true);
        card.MouseLeave += (_, _) => { if (!card.ClientRectangle.Contains(card.PointToClient(Cursor.Position))) SetHover(false); };

        card.Controls.AddRange([iconBox, lblTitle, pill, lblReason, lnkOpen, btnCreate]);
        return card;
    }

    private async Task ShowRecommendationDetailsAsync(JsonObject rec, string targetModule)
    {
        string title = rec["title"]?.ToString() ?? "BI Recommendation";
        string summary = rec["summary"]?.ToString() ?? "";
        string sourceFinding = rec["sourceFinding"]?.ToString() ?? "";
        string systemAction = rec["systemAction"]?.ToString() ?? "";
        string targetGroup = rec["targetGroup"]?.ToString() ?? "";
        string suggestedReason = rec["suggestedReason"]?.ToString() ?? "";

        List<JsonObject> matchingActions = new();
        try
        {
            if (await api.Send("GET", "crm/bi/actions") is JsonArray arr)
            {
                matchingActions = arr.OfType<JsonObject>()
                    .Where(a =>
                        string.Equals(a["sourceFinding"]?.ToString(), sourceFinding, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(a["systemAction"]?.ToString(), systemAction, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
        }
        catch { }

        if (IsDisposed) return;

        using var dlg = new Form
        {
            Text = $"BI Action Details — {title}",
            Size = new Size(700, 560),
            MinimumSize = new Size(620, 480),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = Color.White
        };

        var header = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = NavyHeader, Padding = new Padding(16, 10, 16, 8) };
        header.Controls.Add(new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 24,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            UseMnemonic = false
        });
        header.Controls.Add(new Label
        {
            Text = $"Finding: {sourceFinding}   •   Target: {targetGroup}",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.5F),
            UseMnemonic = false
        });

        var detailsBox = new TextBox
        {
            Dock = DockStyle.Top,
            Height = 148,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(248, 250, 252),
            Font = new Font("Segoe UI", 9.25F),
            Text =
                $"Finding Summary:\r\n{summary}\r\n\r\n" +
                $"Suggested BI Reason:\r\n{suggestedReason}\r\n\r\n" +
                $"System Action: {systemAction}"
        };

        var lblLogged = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Padding = new Padding(0, 8, 0, 2),
            Text = $"Documented BI Actions ({matchingActions.Count})",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextPrimary
        };

        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        RevCareTheme.StyleEnterpriseGrid(grid);
        var dt = new DataTable();
        dt.Columns.Add("Status", typeof(string));
        dt.Columns.Add("Reason", typeof(string));
        dt.Columns.Add("Responsible", typeof(string));
        dt.Columns.Add("Outcome", typeof(string));
        dt.Columns.Add("Created", typeof(string));
        foreach (var a in matchingActions)
        {
            dt.Rows.Add(
                a["status"]?.ToString() ?? "",
                a["reason"]?.ToString() ?? "",
                a["responsibleStaff"]?.ToString() ?? "",
                a["actualOutcome"]?.ToString() ?? "",
                RevCareTheme.FormatUtcTimestamp(a["createdAtUtc"]?.ToString(), ""));
        }
        grid.DataSource = dt;
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 10) };
        body.Controls.Add(grid);
        body.Controls.Add(lblLogged);
        body.Controls.Add(detailsBox);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = Color.FromArgb(245, 247, 250), Padding = new Padding(16, 9, 16, 9) };
        var btnOpenMod = new Button { Text = "Open Module →", Location = new Point(16, 9), Size = new Size(134, 34) };
        var btnAddAct = new Button { Text = "+ Add Action", Location = new Point(158, 9), Size = new Size(120, 34) };
        var btnClose = new Button { Text = "Close", Dock = DockStyle.Right, Size = new Size(92, 34), DialogResult = DialogResult.OK };
        RevCareTheme.StyleSecondaryButton(btnOpenMod);
        RevCareTheme.StylePrimaryButton(btnAddAct);
        RevCareTheme.StyleSecondaryButton(btnClose);
        btnOpenMod.Click += (_, _) => { dlg.Close(); navigateAction(targetModule, null); };
        btnAddAct.Click += async (_, _) =>
        {
            if (await PlanBActionDialogs.ShowDocumentBiActionAsync(dlg, api, sourceFinding, systemAction, targetGroup, suggestedReason, navigateAction))
            {
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
                await LoadAsync();
            }
        };
        footer.Controls.AddRange([btnOpenMod, btnAddAct, btnClose]);

        dlg.Controls.Add(body);
        dlg.Controls.Add(footer);
        dlg.Controls.Add(header);
        dlg.ShowDialog(this);
    }

    internal enum BiChartKind { Line, LinePercent, HorizontalBar, Funnel, Donut }
    internal sealed record ChartDatum(string Label, double Value, string DisplayValue, Color Color);

    internal sealed class InteractiveBiChartPanel : Panel
    {
        private readonly BiChartKind kind;
        private readonly string axisCaption;
        private readonly Action<string?> onChartClick;
        private readonly Panel canvas;
        private readonly ToolTip tip = new();
        private List<ChartDatum> data = new();
        private string? centerLabel;
        private string? selectedLabel;
        private sealed record HitRegion(int DataIndex, ChartDatum Item, Func<Point, bool> Contains);

        private readonly List<HitRegion> hitBoxes = new();
        private int hoveredIndex = -1;

        private void AddRectHit(int index, RectangleF bounds, ChartDatum item)
            => hitBoxes.Add(new HitRegion(index, item, p => bounds.Contains(p)));

        public InteractiveBiChartPanel(string title, string axisCaption, BiChartKind kind, Action<string?> onChartClick, Func<Task> onDocumentAction, bool showHeaderAction = true)
        {
            this.kind = kind;
            this.axisCaption = axisCaption;
            this.onChartClick = onChartClick;
            Dock = DockStyle.Fill;
            BackColor = Color.White;
            Padding = new Padding(1);

            Paint += (_, pe) =>
            {
                using var pen = new Pen(CardBorder, 1);
                pe.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            };

            var hdr = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = NavyHeader, Padding = new Padding(10, 0, 6, 0) };
            var lblT = new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoEllipsis = true
            };
            var btnDoc = new Button
            {
                Text = "Action",
                Dock = DockStyle.Right,
                Width = 54,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(43, 78, 124),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 7.75F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnDoc.FlatAppearance.BorderSize = 0;
            btnDoc.Click += async (_, _) => await onDocumentAction();
            btnDoc.Visible = showHeaderAction;
            hdr.Controls.AddRange([lblT, btnDoc]);

            canvas = new DoubleBufferedPanel { Dock = DockStyle.Fill, BackColor = Color.White, Cursor = Cursors.Hand };
            canvas.Paint += Canvas_Paint;
            canvas.MouseMove += Canvas_MouseMove;
            canvas.MouseLeave += (_, _) => { hoveredIndex = -1; canvas.Invalidate(); };
            canvas.MouseClick += (_, e) =>
            {
                var hit = hitBoxes.FirstOrDefault(h => h.Contains(e.Location));
                onChartClick(hit?.Item.Label);
            };

            Controls.Add(canvas);
            Controls.Add(hdr);
        }

        public void SetData(List<ChartDatum> items, string? centerLabel, string? selectedLabel = null)
        {
            data = items;
            this.centerLabel = centerLabel;
            this.selectedLabel = string.IsNullOrWhiteSpace(selectedLabel) || string.Equals(selectedLabel, "All", StringComparison.OrdinalIgnoreCase)
                ? null
                : selectedLabel;
            hoveredIndex = -1;
            canvas.Invalidate();
        }

        private Color ResolveSeriesColor(ChartDatum d, int index)
        {
            if (index == hoveredIndex) return ControlPaint.Light(d.Color, 0.25f);
            if (selectedLabel == null) return d.Color;
            bool isSelected = string.Equals(d.Label, selectedLabel, StringComparison.OrdinalIgnoreCase)
                || d.Label.StartsWith(selectedLabel, StringComparison.OrdinalIgnoreCase);
            return isSelected ? d.Color : Color.FromArgb(65, d.Color);
        }

        private void Canvas_MouseMove(object? sender, MouseEventArgs e)
        {
            var hit = hitBoxes.FirstOrDefault(h => h.Contains(e.Location));
            int idx = hit?.DataIndex ?? -1;
            if (idx != hoveredIndex)
            {
                hoveredIndex = idx;
                tip.SetToolTip(canvas, hit != null ? $"{hit.Item.Label}: {hit.Item.DisplayValue} (Click to view)" : string.Empty);
                canvas.Invalidate();
            }
        }

        private void Canvas_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            hitBoxes.Clear();

            var rect = canvas.ClientRectangle;
            if (rect.Width < 40 || rect.Height < 40) return;

            if (data.Count == 0 || data.All(d => d.Value == 0) && kind is BiChartKind.Donut or BiChartKind.HorizontalBar)
            {
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var br = new SolidBrush(RevCareTheme.TextSecondary);
                g.DrawString("No records in selected range", new Font("Segoe UI", 9F), br, rect, sf);
                return;
            }

            if (kind is BiChartKind.Line or BiChartKind.LinePercent)
                DrawLineChart(g, rect);
            else if (kind == BiChartKind.HorizontalBar)
                DrawHorizontalBars(g, rect);
            else if (kind == BiChartKind.Funnel)
                DrawFunnel(g, rect);
            else
                DrawDonut(g, rect);
        }

        private void DrawLineChart(Graphics g, Rectangle rect)
        {
            var plot = new RectangleF(46, 14, rect.Width - 62, rect.Height - 52);
            if (plot.Width < 20 || plot.Height < 20) return;

            double maxVal = kind == BiChartKind.LinePercent ? 100.0 : Math.Max(1.0, data.Max(d => d.Value) * 1.15);
            using var gridPen = new Pen(Color.FromArgb(232, 238, 245), 1);
            using var axisBrush = new SolidBrush(RevCareTheme.TextSecondary);
            using var font = new Font("Segoe UI", 7.25F);

            for (int t = 0; t <= 4; t++)
            {
                float y = plot.Bottom - (plot.Height * t / 4f);
                g.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                double v = maxVal * t / 4.0;
                string lbl = kind == BiChartKind.LinePercent ? $"{v:0}%" : (v >= 1000 ? $"₱{v / 1000:0.#}k" : $"₱{v:0}");
                g.DrawString(lbl, font, axisBrush, 4, y - 7);
            }

            if (data.Count == 0) return;
            var pts = new PointF[data.Count];
            for (int i = 0; i < data.Count; i++)
            {
                float x = data.Count == 1 ? plot.Left + plot.Width / 2f : plot.Left + (plot.Width * i / (data.Count - 1));
                float y = plot.Bottom - (float)(Math.Min(1.0, data[i].Value / maxVal) * plot.Height);
                pts[i] = new PointF(x, y);
            }

            Color lineCol = data[0].Color;
            if (pts.Length > 1)
            {
                using var areaPath = new GraphicsPath();
                areaPath.AddLine(pts[0].X, plot.Bottom, pts[0].X, pts[0].Y);
                areaPath.AddLines(pts);
                areaPath.AddLine(pts[^1].X, pts[^1].Y, pts[^1].X, plot.Bottom);
                areaPath.CloseFigure();
                using var fillBr = new LinearGradientBrush(plot, Color.FromArgb(50, lineCol), Color.FromArgb(6, lineCol), LinearGradientMode.Vertical);
                g.FillPath(fillBr, areaPath);

                using var pen = new Pen(lineCol, 2.4f);
                g.DrawLines(pen, pts);
            }

            int step = Math.Max(1, data.Count / 5);
            using var xSf = new StringFormat { Alignment = StringAlignment.Center };
            for (int i = 0; i < pts.Length; i++)
            {
                bool hov = i == hoveredIndex;
                float r = hov ? 5.2f : 3.6f;
                using var outerBr = new SolidBrush(Color.White);
                using var b = new SolidBrush(hov ? Color.FromArgb(245, 158, 11) : lineCol);
                g.FillEllipse(outerBr, pts[i].X - r - 1.2f, pts[i].Y - r - 1.2f, (r + 1.2f) * 2, (r + 1.2f) * 2);
                g.FillEllipse(b, pts[i].X - r, pts[i].Y - r, r * 2, r * 2);
                AddRectHit(i, new RectangleF(pts[i].X - 10, pts[i].Y - 10, 20, 20), data[i]);

                if (i % step == 0 || i == pts.Length - 1)
                {
                    string shortLbl = data[i].Label.Length == 8 && data[i].Label[3] == ' ' ? data[i].Label[..3] : data[i].Label;
                    g.DrawString(shortLbl, font, axisBrush, pts[i].X, plot.Bottom + 4, xSf);
                }
            }

            // Bottom legend caption
            using var legBr = new SolidBrush(lineCol);
            g.FillRectangle(legBr, rect.Width / 2f - 48, rect.Height - 15, 12, 3);
            g.DrawString(axisCaption, new Font("Segoe UI", 7.5F, FontStyle.Bold), axisBrush, rect.Width / 2f - 32, rect.Height - 20);
        }

        private void DrawHorizontalBars(Graphics g, Rectangle rect)
        {
            int count = Math.Min(6, data.Count);
            if (count == 0) return;
            double maxVal = Math.Max(1.0, data.Take(count).Max(d => d.Value));
            using var font = new Font("Segoe UI", 8.0F);
            using var valFont = new Font("Segoe UI", 8.0F, FontStyle.Bold);
            using var capFont = new Font("Segoe UI", 7.5F);
            using var textBr = new SolidBrush(RevCareTheme.TextPrimary);
            using var subBr = new SolidBrush(RevCareTheme.TextSecondary);
            using var trackBr = new SolidBrush(Color.FromArgb(241, 245, 249));

            float maxValW = 0f;
            for (int i = 0; i < count; i++)
                maxValW = Math.Max(maxValW, g.MeasureString(data[i].DisplayValue, valFont).Width);
            float valReserve = Math.Clamp(maxValW + 16f, 95f, 165f);

            float maxLblW = 0f;
            for (int i = 0; i < count; i++)
                maxLblW = Math.Max(maxLblW, g.MeasureString(data[i].Label, font).Width);
            float labelW = Math.Clamp(maxLblW + 18f, 64f, Math.Min(148f, rect.Width * 0.32f));
            float rowH = Math.Min(32f, Math.Max(22f, (rect.Height - 36f) / count));
            float barAreaW = Math.Max(50f, rect.Width - labelW - valReserve - 10f);

            using var sfLbl = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center };
            using var sfVal = new StringFormat { LineAlignment = StringAlignment.Center };

            for (int i = 0; i < count; i++)
            {
                var d = data[i];
                float y = 6f + i * rowH;
                var lblRect = new RectangleF(8f, y, labelW - 12f, rowH);
                g.DrawString(d.Label, font, textBr, lblRect, sfLbl);

                float barH = Math.Max(12f, rowH - 10f);
                float barY = y + (rowH - barH) / 2f;
                g.FillRectangle(trackBr, labelW, barY, barAreaW, barH);

                float w = (float)(d.Value / maxVal * barAreaW);
                var barRect = new RectangleF(labelW, barY, Math.Max(4f, w), barH);
                using var barBr = new SolidBrush(ResolveSeriesColor(d, i));
                g.FillRectangle(barBr, barRect);

                var valRect = new RectangleF(barRect.Right + 6f, y, rect.Width - barRect.Right - 10f, rowH);
                g.DrawString(d.DisplayValue, valFont, textBr, valRect, sfVal);

                AddRectHit(i, new RectangleF(4f, y, rect.Width - 8f, rowH - 1f), d);
            }

            using var capSf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString(axisCaption, capFont, subBr, labelW + barAreaW / 2f, rect.Height - 21f, capSf);
        }

        private void DrawFunnel(Graphics g, Rectangle rect)
        {
            if (data.Count == 0) return;
            double maxVal = Math.Max(1.0, data[0].Value);
            float leftW = rect.Width * 0.58f;
            float rowH = Math.Min(42f, (rect.Height - 20f) / data.Count);
            using var font = new Font("Segoe UI", 7.6F, FontStyle.Bold);
            using var whiteBr = new SolidBrush(Color.White);
            using var darkBr = new SolidBrush(RevCareTheme.TextPrimary);

            for (int i = 0; i < data.Count; i++)
            {
                var d = data[i];
                float ratio = (float)Math.Max(0.42, 1.0 - i * 0.16);
                float w = (leftW - 12f) * ratio;
                float x = 6f + (leftW - 12f - w) / 2f;
                float y = 10f + i * rowH;
                var barRect = new RectangleF(x, y, w, rowH - 6);
                using var br = new SolidBrush(i == hoveredIndex ? ControlPaint.Light(d.Color, 0.2f) : d.Color);
                g.FillRectangle(br, barRect);
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString($"{d.Label}\n{d.DisplayValue}", font, whiteBr, barRect, sf);
                AddRectHit(i, barRect, d);
            }

            // Right-side Overall Conversion Rate callout box
            var callout = new RectangleF(leftW + 4, 24, rect.Width - leftW - 12, rect.Height - 48);
            using var boxPen = new Pen(CardBorder, 1);
            using var boxBr = new SolidBrush(Color.FromArgb(248, 250, 252));
            g.FillRectangle(boxBr, callout);
            g.DrawRectangle(boxPen, callout.X, callout.Y, callout.Width, callout.Height);

            using var cSf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var subBr = new SolidBrush(RevCareTheme.TextSecondary);
            using var greenBr = new SolidBrush(Color.FromArgb(22, 163, 74));
            g.DrawString("Overall\nConversion", new Font("Segoe UI", 7.75F, FontStyle.Bold), subBr, new RectangleF(callout.X, callout.Y + 8, callout.Width, 34), cSf);
            if (!string.IsNullOrEmpty(centerLabel))
            {
                g.DrawString(centerLabel, new Font("Segoe UI", 13.5F, FontStyle.Bold), greenBr, new RectangleF(callout.X, callout.Y + 42, callout.Width, 36), cSf);
            }
        }

        private static bool IsPointInDonutSlice(Point p, float cx, float cy, float innerR, float outerR, float startDeg, float sweepDeg)
        {
            float dx = p.X - cx;
            float dy = p.Y - cy;
            float distSq = dx * dx + dy * dy;
            if (distSq < innerR * innerR || distSq > outerR * outerR) return false;

            float angle = (float)(Math.Atan2(dy, dx) * 180.0 / Math.PI);
            float rel = (angle - startDeg) % 360f;
            if (rel < 0f) rel += 360f;
            return rel <= sweepDeg;
        }

        private void DrawDonut(Graphics g, Rectangle rect)
        {
            double total = data.Sum(d => d.Value);
            if (total <= 0) return;
            float size = Math.Min(rect.Width * 0.44f, rect.Height - 24f);
            var pieRect = new RectangleF(10, (rect.Height - size) / 2f, size, size);
            float hole = size * 0.56f;
            float cx = pieRect.X + size / 2f;
            float cy = pieRect.Y + size / 2f;
            float outerR = size / 2f;
            float innerR = hole / 2f;
            float startAngle = -90f;

            for (int i = 0; i < data.Count; i++)
            {
                var d = data[i];
                if (d.Value <= 0) continue;
                float sweep = (float)(d.Value / total * 360.0);
                float sliceStart = startAngle;
                int sliceIndex = i;
                using var br = new SolidBrush(i == hoveredIndex ? ControlPaint.Light(d.Color, 0.25f) : d.Color);
                g.FillPie(br, pieRect, sliceStart, sweep);
                hitBoxes.Add(new HitRegion(sliceIndex, d, p => IsPointInDonutSlice(p, cx, cy, innerR, outerR, sliceStart, sweep)));
                startAngle += sweep;
            }

            var holeRect = new RectangleF(pieRect.X + (size - hole) / 2f, pieRect.Y + (size - hole) / 2f, hole, hole);
            using var whiteBr = new SolidBrush(Color.White);
            g.FillEllipse(whiteBr, holeRect);

            if (!string.IsNullOrEmpty(centerLabel))
            {
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var darkBr = new SolidBrush(RevCareTheme.TextPrimary);
                g.DrawString($"{centerLabel}\nCSAT", new Font("Segoe UI", 10F, FontStyle.Bold), darkBr, holeRect, sf);
            }

            // Legend
            float lx = pieRect.Right + 10f;
            float ly = Math.Max(14f, (rect.Height - data.Count * 22f) / 2f);
            using var lFont = new Font("Segoe UI", 7.6F);
            using var lFontHover = new Font("Segoe UI", 7.6F, FontStyle.Bold);
            using var lBr = new SolidBrush(RevCareTheme.TextPrimary);
            for (int i = 0; i < data.Count; i++)
            {
                var d = data[i];
                bool hov = i == hoveredIndex;
                using var sw = new SolidBrush(hov ? ControlPaint.Light(d.Color, 0.25f) : d.Color);
                g.FillEllipse(sw, lx, ly + 3, 9, 9);
                g.DrawString($"{d.Label}  {d.DisplayValue}", hov ? lFontHover : lFont, lBr, lx + 13, ly);
                AddRectHit(i, new RectangleF(lx, ly, rect.Width - lx, 20), d);
                ly += 22f;
            }
        }
    }

    private sealed class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }
}
