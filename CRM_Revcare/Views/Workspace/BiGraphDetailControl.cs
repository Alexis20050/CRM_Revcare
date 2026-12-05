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

internal sealed class BiGraphDetailControl : UserControl
{
    private static readonly Color NavyHeader = Color.FromArgb(30, 58, 95);
    private static readonly Color PageBg = Color.FromArgb(244, 246, 250);
    private static readonly Color CardBorder = Color.FromArgb(224, 230, 238);

    private readonly TenantApiClient api;
    private readonly Action onBackToBi;
    private readonly Action<string, string?> onOpenModule;

    private readonly Label lblTitle = new() { Text = "BI Insight Detail", Dock = DockStyle.Top, Height = 23, AutoSize = false, AutoEllipsis = true, Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42), UseMnemonic = false };
    private readonly Label lblSubtitle = new() { Text = "", Dock = DockStyle.Fill, AutoSize = false, AutoEllipsis = true, Font = new Font("Segoe UI", 8.5F), ForeColor = RevCareTheme.TextSecondary, UseMnemonic = false };
    private readonly Label lblAnalysis = new() { Text = "", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9.25F), ForeColor = Color.FromArgb(30, 41, 59), UseMnemonic = false };
    private readonly ComboBox cmbSegment = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 155, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
    private readonly Button btnDocumentAction = new() { Text = "Create BI Action", Size = new Size(126, 30) };
    private readonly Button btnOpenModule = new() { Text = "Open Module →", AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(155, 30), Padding = new Padding(10, 0, 10, 0), UseMnemonic = false };

    private readonly Panel[] kpiStripes = new Panel[4];
    private readonly Label[] kpiTitles = new Label[4];
    private readonly Label[] kpiValues = new Label[4];
    private readonly Label[] kpiSubs = new Label[4];

    private readonly Label lblBreakdownTitle = new() { Text = "Summary Breakdown", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.White, Font = new Font("Segoe UI", 9.25F, FontStyle.Bold) };
    private readonly Label lblRecordsTitle = new() { Text = "Linked Records", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.White, Font = new Font("Segoe UI", 9.25F, FontStyle.Bold) };
    private readonly TextBox txtSearch = new() { Width = 210, PlaceholderText = "Filter records...", Font = new Font("Segoe UI", 8.75F) };

    private readonly DataGridView breakdownGrid = CreateGrid();
    private readonly DataGridView recordsGrid = CreateGrid();

    private string currentGraph = "revenue";
    private string currentRangeQuery = "days=180";
    private string? currentSegment;
    private bool suppressSegmentChange;
    private JsonObject? payload;
    private List<JsonObject> rawRecords = new();

    public BiGraphDetailControl(
        TenantApiClient api,
        Action onBackToBi,
        Action<string, string?> onOpenModule)
    {
        this.api = api;
        this.onBackToBi = onBackToBi;
        this.onOpenModule = onOpenModule;

        Dock = DockStyle.Fill;
        BackColor = PageBg;
        Padding = new Padding(14, 10, 14, 14);

        // Top Navigation & Action Bar
        var topBar = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Color.White, Padding = new Padding(12, 8, 12, 8) };
        topBar.Paint += DrawBorder;

        var leftHost = new Panel { Dock = DockStyle.Left, Width = 112, BackColor = Color.White };
        var btnBack = new Button { Text = "← Back to BI", Size = new Size(104, 32), Location = new Point(0, 5) };
        RevCareTheme.StyleSecondaryButton(btnBack);
        btnBack.Click += (_, _) => onBackToBi();
        leftHost.Controls.Add(btnBack);

        var titleHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 8, 0), BackColor = Color.White };
        titleHost.Controls.Add(lblSubtitle);
        titleHost.Controls.Add(lblTitle);

        var rightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 6, 0, 0),
            BackColor = Color.White
        };

        RevCareTheme.StyleSecondaryButton(btnOpenModule);
        RevCareTheme.StylePrimaryButton(btnDocumentAction);
        btnOpenModule.Margin = new Padding(6, 0, 0, 0);
        btnDocumentAction.Margin = new Padding(6, 0, 0, 0);
        cmbSegment.Margin = new Padding(4, 2, 0, 0);

        btnOpenModule.Click += (_, _) =>
        {
            string mod = payload?["targetModule"]?.ToString() ?? "payments";
            onOpenModule(mod, currentSegment == "All" ? null : currentSegment);
        };
        btnDocumentAction.Click += async (_, _) =>
        {
            if (payload == null) return;
            await PlanBActionDialogs.ShowDocumentBiActionAsync(
                this,
                api,
                payload["recommendedFinding"]?.ToString(),
                payload["recommendedAction"]?.ToString(),
                currentSegment ?? payload["title"]?.ToString(),
                payload["suggestedReason"]?.ToString(),
                onOpenModule);
        };
        cmbSegment.SelectedIndexChanged += async (_, _) =>
        {
            if (suppressSegmentChange) return;
            currentSegment = cmbSegment.SelectedItem?.ToString();
            await LoadDrilldownAsync(currentGraph, currentSegment, currentRangeQuery);
        };

        rightFlow.Controls.AddRange([
            btnOpenModule,
            btnDocumentAction,
            cmbSegment,
            new Label { Text = "Filter:", AutoSize = true, Font = new Font("Segoe UI", 8.75F, FontStyle.Bold), ForeColor = RevCareTheme.TextSecondary, Margin = new Padding(0, 6, 4, 0) }
        ]);

        topBar.Controls.AddRange([titleHost, rightFlow, leftHost]);

        // 4 Contextual KPI Cards
        var kpiRow = new TableLayoutPanel { Dock = DockStyle.Top, Height = 86, ColumnCount = 4, Padding = new Padding(0, 10, 0, 10), BackColor = PageBg };
        for (int i = 0; i < 4; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        for (int i = 0; i < 4; i++)
        {
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(i == 0 ? 0 : 5, 0, i == 3 ? 0 : 5, 0), Padding = new Padding(10, 8, 10, 6) };
            card.Paint += DrawBorder;
            var stripe = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = NavyHeader };
            var lblT = new Label { Dock = DockStyle.Top, Height = 18, Font = new Font("Segoe UI", 8.25F, FontStyle.Bold), ForeColor = RevCareTheme.TextSecondary, AutoEllipsis = true };
            var lblV = new Label { Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI", 14.5F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42), AutoEllipsis = true };
            var lblS = new Label { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 7.75F), ForeColor = RevCareTheme.TextSecondary, AutoEllipsis = true };
            card.Controls.AddRange([lblS, lblV, lblT, stripe]);
            kpiStripes[i] = stripe;
            kpiTitles[i] = lblT;
            kpiValues[i] = lblV;
            kpiSubs[i] = lblS;
            kpiRow.Controls.Add(card, i, 0);
        }

        // Split: Breakdown Grid (Top) + Linked Records Grid (Bottom)
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 215, BackColor = PageBg };

        var breakdownCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        breakdownCard.Paint += DrawBorder;
        var bHdr = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = NavyHeader, Padding = new Padding(12, 0, 10, 0) };
        bHdr.Controls.Add(lblBreakdownTitle);
        breakdownCard.Controls.Add(breakdownGrid);
        breakdownCard.Controls.Add(bHdr);
        split.Panel1.Controls.Add(breakdownCard);

        var recordsOuter = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0), BackColor = PageBg };
        var recordsCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        recordsCard.Paint += DrawBorder;
        var rHdr = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = NavyHeader, Padding = new Padding(12, 4, 10, 4) };
        txtSearch.Dock = DockStyle.Right;
        txtSearch.TextChanged += (_, _) => ApplyRecordFilter();
        rHdr.Controls.Add(lblRecordsTitle);
        rHdr.Controls.Add(txtSearch);
        recordsCard.Controls.Add(recordsGrid);
        recordsCard.Controls.Add(rHdr);
        recordsOuter.Controls.Add(recordsCard);
        split.Panel2.Controls.Add(recordsOuter);

        recordsGrid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            if (recordsGrid.Columns.Contains("jobOrderId") && recordsGrid.Rows[e.RowIndex].Cells["jobOrderId"].Value is int jid && jid > 0)
            {
                using var dlg = new JobOrderDetailsDialogForm(api, jid, null, false, null);
                dlg.ShowDialog(this);
            }
        };

        // Plain-English Description / Analysis Card
        var analysisOuter = new Panel { Dock = DockStyle.Top, Height = 82, Padding = new Padding(0, 8, 0, 0), BackColor = PageBg };
        var analysisCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(12, 7, 12, 7) };
        analysisCard.Paint += DrawBorder;
        var analysisStripe = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = NavyHeader };
        var analysisContent = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 0, 0), BackColor = Color.White };
        var lblAnalysisHdr = new Label
        {
            Text = "ANALYSIS & DESCRIPTION",
            Dock = DockStyle.Top,
            Height = 16,
            Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
            ForeColor = NavyHeader
        };
        analysisContent.Controls.Add(lblAnalysis);
        analysisContent.Controls.Add(lblAnalysisHdr);
        analysisCard.Controls.Add(analysisContent);
        analysisCard.Controls.Add(analysisStripe);
        analysisOuter.Controls.Add(analysisCard);

        Controls.Add(split);
        Controls.Add(kpiRow);
        Controls.Add(analysisOuter);
        Controls.Add(topBar);
    }

    public async Task LoadDrilldownAsync(string graphKey, string? segment, string rangeQuery)
    {
        currentGraph = graphKey;
        currentRangeQuery = string.IsNullOrWhiteSpace(rangeQuery) ? "days=180" : rangeQuery;
        currentSegment = segment;

        string url = $"crm/bi/drilldown?graph={Uri.EscapeDataString(graphKey)}&{currentRangeQuery}";
        if (!string.IsNullOrWhiteSpace(segment) && segment != "All")
            url += $"&segment={Uri.EscapeDataString(segment)}";

        payload = await api.Send("GET", url) as JsonObject;
        if (payload == null || IsDisposed) return;

        lblTitle.Text = payload["title"]?.ToString() ?? "BI Insight Detail";
        lblSubtitle.Text = payload["subtitle"]?.ToString() ?? "";
        lblAnalysis.Text = payload["analysisSummary"]?.ToString()
            ?? payload["subtitle"]?.ToString()
            ?? "";
        btnOpenModule.Text = payload["targetModuleLabel"]?.ToString() ?? "Open Module →";
        lblBreakdownTitle.Text = payload["breakdownTitle"]?.ToString() ?? "Breakdown";
        lblRecordsTitle.Text = payload["recordsTitle"]?.ToString() ?? "Linked Records";

        suppressSegmentChange = true;
        try
        {
            cmbSegment.Items.Clear();
            if (payload["segments"] is JsonArray segs)
            {
                foreach (var s in segs) cmbSegment.Items.Add(s?.ToString() ?? "");
            }
            string activeSeg = payload["activeSegment"]?.ToString() ?? "All";
            int idx = cmbSegment.Items.IndexOf(activeSeg);
            if (idx >= 0) cmbSegment.SelectedIndex = idx;
            else if (cmbSegment.Items.Count > 0) cmbSegment.SelectedIndex = 0;
        }
        finally { suppressSegmentChange = false; }

        if (payload["kpis"] is JsonArray kpis)
        {
            for (int i = 0; i < 4 && i < kpis.Count; i++)
            {
                if (kpis[i] is not JsonObject k) continue;
                Color accent = k["accent"]?.ToString() switch
                {
                    "green" => Color.FromArgb(22, 163, 74),
                    "red" => Color.FromArgb(220, 38, 38),
                    "amber" => Color.FromArgb(217, 119, 6),
                    "purple" => Color.FromArgb(124, 58, 237),
                    _ => Color.FromArgb(37, 99, 235)
                };
                kpiStripes[i].BackColor = accent;
                kpiTitles[i].Text = k["title"]?.ToString() ?? "";
                kpiValues[i].Text = k["value"]?.ToString() ?? "—";
                kpiSubs[i].Text = k["sub"]?.ToString() ?? "";
                kpiSubs[i].ForeColor = accent;
            }
        }

        breakdownGrid.DataSource = BuildDataTable(payload["breakdownRows"] as JsonArray);
        rawRecords = (payload["records"] as JsonArray)?.OfType<JsonObject>().ToList() ?? new();
        txtSearch.Text = "";
        ApplyRecordFilter();
    }

    private void ApplyRecordFilter()
    {
        string q = txtSearch.Text.Trim();
        var filtered = string.IsNullOrEmpty(q)
            ? rawRecords
            : rawRecords.Where(r => r.Any(kv => kv.Value?.ToString()?.Contains(q, StringComparison.OrdinalIgnoreCase) == true)).ToList();

        var arr = new JsonArray();
        foreach (var item in filtered) arr.Add(item.DeepClone());
        recordsGrid.DataSource = BuildDataTable(arr);
        if (recordsGrid.Columns.Contains("jobOrderId"))
            recordsGrid.Columns["jobOrderId"]!.Visible = false;
    }

    private static DataTable BuildDataTable(JsonArray? arr)
    {
        var dt = new DataTable();
        if (arr == null || arr.Count == 0) return dt;
        var first = arr.OfType<JsonObject>().FirstOrDefault();
        if (first == null) return dt;

        foreach (var kv in first)
        {
            Type colType = kv.Key == "jobOrderId" ? typeof(int) : typeof(string);
            dt.Columns.Add(kv.Key, colType);
        }

        foreach (var obj in arr.OfType<JsonObject>())
        {
            var row = dt.NewRow();
            foreach (DataColumn col in dt.Columns)
            {
                var node = obj[col.ColumnName];
                if (col.DataType == typeof(int))
                    row[col.ColumnName] = int.TryParse(node?.ToString(), out int v) ? v : DBNull.Value;
                else if (node is JsonValue jv && jv.TryGetValue<decimal>(out var dec) && col.ColumnName is "Gross" or "Refunds" or "NetRevenue" or "Amount" or "EstRevenue")
                    row[col.ColumnName] = $"₱{dec:N2}";
                else
                    row[col.ColumnName] = node?.ToString() ?? "";
            }
            dt.Rows.Add(row);
        }
        return dt;
    }

    private static DataGridView CreateGrid()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersHeight = 32,
            RowTemplate = { Height = 28 },
            EnableHeadersVisualStyles = false,
            GridColor = Color.FromArgb(236, 240, 246)
        };
        g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(30, 58, 95);
        g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        g.DefaultCellStyle.Font = new Font("Segoe UI", 8.5F);
        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        g.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
        return g;
    }

    private static void DrawBorder(object? sender, PaintEventArgs e)
    {
        if (sender is Control c)
        {
            using var pen = new Pen(CardBorder, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, c.Width - 1, c.Height - 1);
        }
    }
}
