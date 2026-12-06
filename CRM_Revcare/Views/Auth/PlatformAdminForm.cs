#nullable enable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal sealed partial class PlatformAdminForm : Form
{
    private static readonly Color SidebarBg = Color.FromArgb(20, 34, 53);
    private static readonly Color ActiveNavBg = Color.FromArgb(37, 99, 235);
    private static readonly Color NavyHeader = Color.FromArgb(30, 58, 95);
    private static readonly Color PageBg = Color.FromArgb(244, 246, 250);
    private static readonly Color CardBorder = Color.FromArgb(224, 230, 238);

    private readonly TenantApiClient api;
    private bool busy;
    internal bool LogoutRequested { get; private set; }

    private readonly Panel contentHost = new() { Dock = DockStyle.Fill, BackColor = PageBg, Padding = new Padding(18, 14, 18, 16) };
    private readonly Label pageTitle = new() { Text = "Tenants & Provisioning", AutoSize = true, Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) };
    private readonly Label pageSubtitle = new() { Text = "Manage tenant databases, onboarding, and status.", AutoSize = true, Font = new Font("Segoe UI", 8.75F), ForeColor = RevCareTheme.TextSecondary };
    private readonly Dictionary<string, Button> navButtons = new();
    private readonly Dictionary<string, Panel> pages = new();
    private string activePage = "tenants";

    // Page 1: Tenants
    private readonly Label[] tenantKpiValues = new Label[4];
    private readonly DataGridView tenantsGrid = CreateStyledGrid();
    private List<TenantRegistrationRow> cachedTenants = new();

    // Page 2: Modules & Button Toggles
    private readonly ListBox tenantPickerForModules = new() { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.5F), ItemHeight = 28, HorizontalScrollbar = true };
    private readonly Label selectedTenantLabel = new() { Text = "Select a tenant", AutoSize = true, Font = new Font("Segoe UI", 10.5F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) };
    private readonly ComboBox planSelector = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
    private readonly FlowLayoutPanel accessMatrixFlow = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = PageBg, Padding = new Padding(0, 6, 6, 6) };

    // Page 3: Reports (Per-Tenant & Whole Platform)
    private readonly ComboBox reportScopeCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
    private readonly ComboBox reportTenantCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, Font = new Font("Segoe UI", 9F), Visible = false };
    private readonly ComboBox reportDaysCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, Font = new Font("Segoe UI", 9F) };
    private readonly Label[] reportKpiTitles = new Label[6];
    private readonly Label[] reportKpiValues = new Label[6];
    private readonly DataGridView reportPrimaryGrid = CreateStyledGrid();
    private readonly DataGridView reportSecondaryGrid = CreateStyledGrid();
    private readonly Label reportSecondaryHeader = new() { Text = "Module Adoption Across Tenants", Dock = DockStyle.Top, Height = 26, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = NavyHeader };
    private JsonObject? lastReportPayload;

    // Page 4: System Config & Backup
    private readonly Label lblBackupStatus = new() { AutoSize = true, Font = new Font("Segoe UI", 9.25F), ForeColor = RevCareTheme.TextPrimary };
    private readonly Label lblBackupResult = new() { AutoSize = true, Font = new Font("Segoe UI", 8.75F), ForeColor = RevCareTheme.TextSecondary };
    private readonly DataGridView settingsGrid = new() { Dock = DockStyle.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect };

    // Page 5: Audit Log
    private readonly ComboBox auditTenantFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190, Font = new Font("Segoe UI", 9F) };
    private readonly DataGridView auditGrid = CreateStyledGrid();

    public PlatformAdminForm() : this(new TenantApiClient("https://localhost:7105")) { }

    public PlatformAdminForm(TenantApiClient api)
    {
        this.api = api;
        InitializeComponent();
        BuildShell();
        Shown += async (_, _) => await InitializeDataAsync();
    }

    private void BuildShell()
    {
        // Left Dark-Navy Sidebar
        var sidebar = new Panel { Dock = DockStyle.Left, Width = 232, BackColor = SidebarBg };

        var brandPanel = new Panel { Dock = DockStyle.Top, Height = 66, BackColor = SidebarBg, Padding = new Padding(14, 12, 14, 8) };
        var badge = new Label { Text = "R", Size = new Size(34, 34), Location = new Point(14, 15), BackColor = ActiveNavBg, ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 12.5F, FontStyle.Bold) };
        var bTitle = new Label { Text = "RevCare", Location = new Point(56, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 12.5F, FontStyle.Bold) };
        var bSub = new Label { Text = "SUPERADMIN CONSOLE", Location = new Point(57, 35), AutoSize = true, ForeColor = Color.FromArgb(148, 163, 184), Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
        brandPanel.Controls.AddRange([badge, bTitle, bSub]);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 78, BackColor = Color.FromArgb(16, 28, 44), Padding = new Padding(12, 8, 12, 10) };
        var lblAdmin = new Label { Text = $"Super Admin: {api.Username}", Dock = DockStyle.Top, Height = 22, ForeColor = Color.FromArgb(203, 213, 225), Font = new Font("Segoe UI", 8.75F, FontStyle.Bold) };
        var btnSignOut = new Button { Text = "Sign Out", Dock = DockStyle.Bottom, Height = 32, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(30, 46, 68), ForeColor = Color.White, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Cursor = Cursors.Hand };
        btnSignOut.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
        btnSignOut.Click += (_, _) => { LogoutRequested = true; Close(); };
        footer.Controls.AddRange([btnSignOut, lblAdmin]);

        var navStack = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12, 10, 12, 10), BackColor = SidebarBg };
        void AddNav(string key, string text)
        {
            var btn = new Button
            {
                Text = "  " + text,
                Width = 208,
                Height = 38,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9.25F, FontStyle.Bold),
                ForeColor = Color.FromArgb(226, 232, 240),
                BackColor = SidebarBg,
                Margin = new Padding(0, 0, 0, 4),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += async (_, _) => await SwitchPageAsync(key);
            navButtons[key] = btn;
            navStack.Controls.Add(btn);
        }

        AddNav("tenants", "Tenants & Provisioning");
        AddNav("access", "Modules & Button Toggles");
        AddNav("reports", "Platform & Tenant Reports");
        AddNav("system", "System Config & Backup");
        AddNav("audit", "Platform Audit Log");

        sidebar.Controls.AddRange([navStack, footer, brandPanel]);

        // Main Right Host
        var mainHost = new Panel { Dock = DockStyle.Fill, BackColor = PageBg };
        var topHeader = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.White, Padding = new Padding(20, 10, 20, 8) };
        topHeader.Paint += (_, pe) => { using var p = new Pen(CardBorder, 1); pe.Graphics.DrawLine(p, 0, topHeader.Height - 1, topHeader.Width, topHeader.Height - 1); };
        pageTitle.Location = new Point(20, 8);
        pageSubtitle.Location = new Point(21, 36);
        var envBadge = new Label
        {
            Text = $"ENV: {api.EnvironmentDisplayName}",
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AutoSize = true,
            BackColor = Color.FromArgb(239, 246, 255),
            ForeColor = ActiveNavBg,
            Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
            Padding = new Padding(8, 4, 8, 4),
            Location = new Point(topHeader.Width - 130, 18)
        };
        topHeader.Controls.AddRange([pageTitle, pageSubtitle, envBadge]);

        pages["tenants"] = BuildTenantsPage();
        pages["access"] = BuildAccessControlPage();
        pages["reports"] = BuildReportsPage();
        pages["system"] = BuildSystemConfigPage();
        pages["audit"] = BuildAuditPage();

        foreach (var p in pages.Values)
        {
            p.Dock = DockStyle.Fill;
            p.Visible = false;
            contentHost.Controls.Add(p);
        }

        mainHost.Controls.Add(contentHost);
        mainHost.Controls.Add(topHeader);

        Controls.Add(mainHost);
        Controls.Add(sidebar);
        UpdateNavStyles();
        pages["tenants"].Visible = true;
    }

    private async Task SwitchPageAsync(string key)
    {
        activePage = key;
        foreach (var kv in pages) kv.Value.Visible = kv.Key == key;
        UpdateNavStyles();

        (pageTitle.Text, pageSubtitle.Text) = key switch
        {
            "tenants" => ("Tenants & Provisioning", "Register tenant organizations, verify database health, and manage tenant lifecycle."),
            "access" => ("Modules & Button Toggles", "Turn ON/OFF modules, granular UI buttons, and subscription plans per tenant."),
            "reports" => ("Platform & Tenant Reports", "Generate technical, adoption, and operational summary reports per tenant or across the whole platform."),
            "system" => ("System Config & Backup", "Configure global platform settings and trigger cloud database backup synchronization."),
            _ => ("Platform Audit Log", "Immutable audit trail of module, button toggle, subscription, backup, and configuration changes.")
        };

        if (key == "access") await LoadTenantAccessMatrixAsync();
        else if (key == "reports") await LoadReportAsync();
        else if (key == "system") await LoadSystemConfigAsync();
        else if (key == "audit") await LoadAuditAsync();
    }

    private void UpdateNavStyles()
    {
        foreach (var kv in navButtons)
        {
            bool active = kv.Key == activePage;
            kv.Value.BackColor = active ? ActiveNavBg : SidebarBg;
            kv.Value.ForeColor = active ? Color.White : Color.FromArgb(203, 213, 225);
        }
    }

    private Panel BuildTenantsPage()
    {
        var page = new Panel { BackColor = PageBg };

        var kpiRow = new TableLayoutPanel { Dock = DockStyle.Top, Height = 78, ColumnCount = 4, Margin = new Padding(0, 0, 0, 12) };
        for (int i = 0; i < 4; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        var defs = new (string Title, Color Accent)[]
        {
            ("Total Tenants", Color.FromArgb(37, 99, 235)),
            ("Ready & Active", Color.FromArgb(22, 163, 74)),
            ("Provisioning", Color.FromArgb(217, 119, 6)),
            ("Suspended / Inactive", Color.FromArgb(220, 38, 38))
        };
        for (int i = 0; i < 4; i++)
        {
            var card = CreateKpiCard(defs[i].Title, defs[i].Accent, out var valLbl, out _);
            card.Margin = new Padding(i == 0 ? 0 : 6, 0, i == 3 ? 0 : 6, 0);
            tenantKpiValues[i] = valLbl;
            kpiRow.Controls.Add(card, i, 0);
        }

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(0, 8, 0, 6), BackColor = PageBg };
        var btnRegister = CreateActionButton("+ Register Tenant", ActiveNavBg, Color.White);
        var btnStatus = CreateActionButton("Update Status", Color.FromArgb(22, 163, 74), Color.White);
        var btnHealth = CreateActionButton("Test DB Health", Color.FromArgb(71, 85, 105), Color.White);
        var btnOwner = CreateActionButton("Provision Owner", Color.FromArgb(124, 58, 237), Color.White);
        var btnRefresh = CreateActionButton("Refresh", Color.White, RevCareTheme.TextPrimary, true);

        btnRegister.Click += async (_, _) => await ShowRegisterTenantDialog();
        btnStatus.Click += async (_, _) => await ShowUpdateStatusDialog();
        btnHealth.Click += async (_, _) => await TestSelectedTenantHealth();
        btnOwner.Click += async (_, _) => await ShowProvisionOwnerDialog();
        btnRefresh.Click += async (_, _) => await LoadTenantsAsync();

        toolbar.Controls.AddRange([btnRegister, btnStatus, btnHealth, btnOwner, btnRefresh]);

        var gridCard = WrapInCard(tenantsGrid);
        page.Controls.Add(gridCard);
        page.Controls.Add(toolbar);
        page.Controls.Add(kpiRow);
        return page;
    }

    private Panel BuildAccessControlPage()
    {
        var page = new Panel { BackColor = PageBg };
        var split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1, BackColor = PageBg, SplitterWidth = 6 };
        bool splitInitialized = false;
        void EnsureAccessSplitWidth()
        {
            if (splitInitialized || split.Width < 360) return;
            split.Panel1MinSize = 260;
            split.SplitterDistance = Math.Min(300, split.Width - 200);
            splitInitialized = true;
        }
        split.HandleCreated += (_, _) => EnsureAccessSplitWidth();
        split.SizeChanged += (_, _) => EnsureAccessSplitWidth();

        var leftCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        leftCard.Paint += DrawCardBorder;
        var leftHdr = CreateNavyHeader("Registered Tenants");
        var leftPad = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        leftPad.Controls.Add(tenantPickerForModules);
        leftCard.Controls.Add(leftPad);
        leftCard.Controls.Add(leftHdr);
        split.Panel1.Controls.Add(leftCard);

        var rightHost = new Panel { Dock = DockStyle.Fill, BackColor = PageBg, Padding = new Padding(12, 0, 0, 0) };
        var topBar = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = Color.White, Padding = new Padding(12, 10, 12, 10) };
        topBar.Paint += DrawCardBorder;
        selectedTenantLabel.AutoSize = false;
        selectedTenantLabel.AutoEllipsis = true;
        selectedTenantLabel.Location = new Point(12, 14);
        selectedTenantLabel.Size = new Size(300, 26);

        var planControls = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 430, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Padding = new Padding(0, 2, 0, 0) };
        topBar.SizeChanged += (_, _) =>
        {
            selectedTenantLabel.Width = Math.Max(140, topBar.ClientSize.Width - planControls.Width - 28);
        };
        var btnRefresh = CreateActionButton("Refresh", Color.White, RevCareTheme.TextPrimary, true);
        var btnApplyPlan = CreateActionButton("Apply Plan", ActiveNavBg, Color.White);
        btnRefresh.Click += async (_, _) => await LoadTenantAccessMatrixAsync();
        btnApplyPlan.Click += async (_, _) => await ApplySubscriptionPlanAsync();
        planControls.Controls.AddRange([btnRefresh, btnApplyPlan, planSelector]);

        topBar.Controls.AddRange([selectedTenantLabel, planControls]);

        accessMatrixFlow.SizeChanged += (_, _) =>
        {
            int w = Math.Max(460, accessMatrixFlow.ClientSize.Width - 22);
            foreach (Control c in accessMatrixFlow.Controls) c.Width = w;
        };

        rightHost.Controls.Add(accessMatrixFlow);
        rightHost.Controls.Add(topBar);
        split.Panel2.Controls.Add(rightHost);

        tenantPickerForModules.SelectedIndexChanged += async (_, _) =>
        {
            if (activePage == "access") await LoadTenantAccessMatrixAsync();
        };

        page.Controls.Add(split);
        return page;
    }

    private Panel BuildReportsPage()
    {
        var page = new Panel { BackColor = PageBg };

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, BackColor = Color.White, Padding = new Padding(10, 8, 10, 8), Margin = new Padding(0, 0, 0, 10) };
        bar.Paint += DrawCardBorder;

        reportScopeCombo.Items.AddRange(["Whole Platform (All Tenants)", "Single Tenant Report"]);
        reportScopeCombo.SelectedIndex = 0;
        reportDaysCombo.Items.AddRange(["Last 30 Days", "Last 60 Days", "Last 90 Days", "Last 6 Months", "All Time"]);
        reportDaysCombo.SelectedIndex = 0;

        var btnGen = CreateActionButton("Generate", ActiveNavBg, Color.White);
        var btnPrint = CreateActionButton("Print / Save PDF", NavyHeader, Color.White);
        var btnCsv = CreateActionButton("Export CSV", Color.White, RevCareTheme.TextPrimary, true);

        reportScopeCombo.SelectedIndexChanged += async (_, _) =>
        {
            reportTenantCombo.Visible = reportScopeCombo.SelectedIndex == 1;
            if (activePage == "reports") await LoadReportAsync();
        };
        reportTenantCombo.SelectedIndexChanged += async (_, _) => { if (activePage == "reports" && reportTenantCombo.Visible) await LoadReportAsync(); };
        reportDaysCombo.SelectedIndexChanged += async (_, _) => { if (activePage == "reports") await LoadReportAsync(); };
        btnGen.Click += async (_, _) => await LoadReportAsync();
        btnPrint.Click += (_, _) => PreviewCurrentReport();
        btnCsv.Click += (_, _) => ExportCurrentReportCsv();

        bar.Controls.AddRange([
            new Label { Text = "Scope:", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Margin = new Padding(2, 6, 4, 0) },
            reportScopeCombo,
            reportTenantCombo,
            new Label { Text = "Window:", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Margin = new Padding(8, 6, 4, 0) },
            reportDaysCombo,
            btnGen,
            btnPrint,
            btnCsv
        ]);

        var kpiRow = new TableLayoutPanel { Dock = DockStyle.Top, Height = 78, ColumnCount = 6, Margin = new Padding(0, 8, 0, 10) };
        for (int i = 0; i < 6; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 6F));
        var kpiColors = new[]
        {
            Color.FromArgb(37, 99, 235), Color.FromArgb(14, 165, 233), Color.FromArgb(124, 58, 237),
            Color.FromArgb(22, 163, 74), Color.FromArgb(217, 119, 6), Color.FromArgb(220, 38, 38)
        };
        for (int i = 0; i < 6; i++)
        {
            var card = CreateKpiCard("Metric", kpiColors[i], out var v, out var t);
            card.Margin = new Padding(i == 0 ? 0 : 4, 0, i == 5 ? 0 : 4, 0);
            reportKpiTitles[i] = t;
            reportKpiValues[i] = v;
            kpiRow.Controls.Add(card, i, 0);
        }

        var gridsSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, BackColor = PageBg, SplitterWidth = 6 };
        bool gridsSplitInitialized = false;
        void EnsureReportSplitHeight()
        {
            if (gridsSplitInitialized || gridsSplit.Height < 340) return;
            gridsSplit.Panel1MinSize = 180;
            gridsSplit.SplitterDistance = Math.Min(270, gridsSplit.Height - 160);
            gridsSplitInitialized = true;
        }
        gridsSplit.HandleCreated += (_, _) => EnsureReportSplitHeight();
        gridsSplit.SizeChanged += (_, _) => EnsureReportSplitHeight();
        gridsSplit.Panel1.Controls.Add(WrapInCard(reportPrimaryGrid));
        var bottomPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        bottomPanel.Controls.Add(WrapInCard(reportSecondaryGrid));
        bottomPanel.Controls.Add(reportSecondaryHeader);
        gridsSplit.Panel2.Controls.Add(bottomPanel);

        page.Controls.Add(gridsSplit);
        page.Controls.Add(kpiRow);
        page.Controls.Add(bar);
        return page;
    }

    private Panel BuildSystemConfigPage()
    {
        var page = new Panel { BackColor = PageBg };

        var backupCard = new Panel { Dock = DockStyle.Top, Height = 128, BackColor = Color.White, Padding = new Padding(1) };
        backupCard.Paint += DrawCardBorder;
        var backupHdr = CreateNavyHeader("Cloud Backup & Sync");
        var backupBody = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 12, 14, 10) };
        lblBackupStatus.Location = new Point(14, 12);
        lblBackupResult.Location = new Point(14, 38);
        var btnSyncNow = CreateActionButton("Run Cloud Backup Sync Now", ActiveNavBg, Color.White);
        btnSyncNow.Location = new Point(14, 62);
        btnSyncNow.Width = 220;
        btnSyncNow.Click += async (_, _) => await TriggerBackupSyncAsync(btnSyncNow);
        backupBody.Controls.AddRange([lblBackupStatus, lblBackupResult, btnSyncNow]);
        backupCard.Controls.AddRange([backupBody, backupHdr]);

        var cfgSpacer = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = PageBg };

        var cfgCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        cfgCard.Paint += DrawCardBorder;
        var cfgHdr = CreateNavyHeader("Global Platform Configuration");
        var cfgToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(10, 6, 10, 6), BackColor = Color.White };
        var btnSaveCfg = CreateActionButton("Save Configuration", Color.FromArgb(22, 163, 74), Color.White);
        var btnReloadCfg = CreateActionButton("Reload", Color.White, RevCareTheme.TextPrimary, true);
        btnSaveCfg.Click += async (_, _) => await SaveSystemConfigAsync();
        btnReloadCfg.Click += async (_, _) => await LoadSystemConfigAsync();
        cfgToolbar.Controls.AddRange([btnSaveCfg, btnReloadCfg]);

        cfgCard.Controls.Add(settingsGrid);
        cfgCard.Controls.Add(cfgToolbar);
        cfgCard.Controls.Add(cfgHdr);

        page.Controls.Add(cfgCard);
        page.Controls.Add(cfgSpacer);
        page.Controls.Add(backupCard);
        return page;
    }

    private Panel BuildAuditPage()
    {
        var page = new Panel { BackColor = PageBg };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 6, 0, 8), BackColor = PageBg };
        var btnRefresh = CreateActionButton("Refresh Audit Log", Color.White, RevCareTheme.TextPrimary, true);
        auditTenantFilter.SelectedIndexChanged += async (_, _) => { if (activePage == "audit") await LoadAuditAsync(); };
        btnRefresh.Click += async (_, _) => await LoadAuditAsync();
        bar.Controls.AddRange([
            new Label { Text = "Filter by Tenant:", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Margin = new Padding(0, 6, 6, 0) },
            auditTenantFilter,
            btnRefresh
        ]);
        page.Controls.Add(WrapInCard(auditGrid));
        page.Controls.Add(bar);
        return page;
    }

    private async Task InitializeDataAsync()
    {
        await LoadPlansAsync();
        await LoadTenantsAsync();
        await LoadAuditAsync();
    }

    private async Task LoadPlansAsync()
    {
        try
        {
            var plans = await api.GetMasterPlansAsync();
            planSelector.Items.Clear();
            foreach (var p in plans.OfType<JsonObject>())
            {
                string id = p["planId"]?.ToString() ?? "";
                string name = p["planName"]?.ToString() ?? id;
                planSelector.Items.Add(new PlanPickerItem(id, name));
            }
        }
        catch { }
    }

    private async Task LoadTenantsAsync()
    {
        if (busy || IsDisposed) return;
        busy = true;
        try
        {
            var arr = await api.GetMasterTenantsAsync();
            if (IsDisposed) return;
            var list = new List<TenantRegistrationRow>();
            foreach (var item in arr.OfType<JsonObject>())
            {
                list.Add(new TenantRegistrationRow(
                    item["tenantId"]?.GetValue<string>() ?? "",
                    item["displayName"]?.GetValue<string>() ?? "",
                    item["currentPlanId"]?.GetValue<string>() ?? "PlanA",
                    item["connectionKey"]?.GetValue<string>() ?? "",
                    item["status"]?.GetValue<string>() ?? "",
                    item["isActive"]?.GetValue<bool>() ?? true,
                    item["createdAtUtc"] != null ? DateTime.Parse(item["createdAtUtc"]!.ToString()).ToLocalTime() : DateTime.MinValue
                ));
            }

            cachedTenants = list;
            tenantsGrid.DataSource = list.ToList();
            GridMetadataColumns.Hide(tenantsGrid);

            tenantKpiValues[0].Text = list.Count.ToString();
            tenantKpiValues[1].Text = list.Count(t => t.Status == "Ready" && t.IsActive).ToString();
            tenantKpiValues[2].Text = list.Count(t => t.Status == "Provisioning").ToString();
            tenantKpiValues[3].Text = list.Count(t => t.Status == "Suspended" || !t.IsActive).ToString();

            string? prevModTenant = (tenantPickerForModules.SelectedItem as TenantPickerItem)?.TenantId;
            tenantPickerForModules.Items.Clear();
            auditTenantFilter.Items.Clear();
            auditTenantFilter.Items.Add("All Tenants");
            auditTenantFilter.Items.Add("platform");
            reportTenantCombo.Items.Clear();

            foreach (var t in list)
            {
                var pickerItem = new TenantPickerItem(t.TenantId, $"{t.DisplayName} ({t.TenantId}) [{t.PlanId}]");
                tenantPickerForModules.Items.Add(pickerItem);
                reportTenantCombo.Items.Add(pickerItem);
                auditTenantFilter.Items.Add(t.TenantId);
            }

            if (tenantPickerForModules.Items.Count > 0)
            {
                int idx = 0;
                for (int i = 0; i < tenantPickerForModules.Items.Count; i++)
                {
                    if ((tenantPickerForModules.Items[i] as TenantPickerItem)?.TenantId == prevModTenant) { idx = i; break; }
                }
                tenantPickerForModules.SelectedIndex = idx;
            }
            if (reportTenantCombo.Items.Count > 0 && reportTenantCombo.SelectedIndex < 0) reportTenantCombo.SelectedIndex = 0;
            if (auditTenantFilter.SelectedIndex < 0) auditTenantFilter.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, "Failed to load tenants: " + ex.Message, "Platform Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { busy = false; }
    }

    private async Task LoadTenantAccessMatrixAsync()
    {
        if (IsDisposed || tenantPickerForModules.SelectedItem is not TenantPickerItem item) return;
        var tenantInfo = cachedTenants.FirstOrDefault(t => t.TenantId == item.TenantId);
        selectedTenantLabel.Text = $"{item.DisplayName}";

        if (tenantInfo != null)
        {
            for (int i = 0; i < planSelector.Items.Count; i++)
            {
                if ((planSelector.Items[i] as PlanPickerItem)?.PlanId == tenantInfo.PlanId)
                {
                    planSelector.SelectedIndex = i;
                    break;
                }
            }
        }

        try
        {
            var modules = await api.GetTenantModulesAsync(item.TenantId);
            var features = await api.GetTenantFeaturesAsync(item.TenantId);
            if (IsDisposed) return;

            accessMatrixFlow.SuspendLayout();
            accessMatrixFlow.Controls.Clear();
            int cardWidth = Math.Max(460, accessMatrixFlow.ClientSize.Width - 22);

            foreach (var mod in modules)
            {
                var childFeatures = features.Where(f => string.Equals(f.ModuleId, mod.ModuleId, StringComparison.OrdinalIgnoreCase)).ToList();
                accessMatrixFlow.Controls.Add(CreateModuleToggleCard(item.TenantId, mod, childFeatures, cardWidth));
            }
            accessMatrixFlow.ResumeLayout();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, "Failed to load access matrix: " + ex.Message, "Platform Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private Panel CreateModuleToggleCard(string tenantId, ModuleEntitlementInfo mod, List<FeatureEntitlementInfo> childFeatures, int width)
    {
        int rowHeight = 36;
        int height = 64 + childFeatures.Count * rowHeight;
        var card = new Panel
        {
            Width = width,
            Height = height,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, 10),
            Padding = new Padding(12, 10, 12, 8)
        };
        card.Paint += DrawCardBorder;

        var lblTitle = new Label
        {
            Text = mod.DisplayName + (mod.IsImplemented ? "" : "  [Coming Soon]"),
            Location = new Point(12, 10),
            AutoSize = true,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42)
        };
        var lblMeta = new Label
        {
            Text = $"{mod.Description}" + (string.IsNullOrWhiteSpace(mod.RequiredDependencies) ? "" : $"  •  Requires: {mod.RequiredDependencies}"),
            Location = new Point(12, 31),
            Width = width - 140,
            Height = 18,
            AutoEllipsis = true,
            Font = new Font("Segoe UI", 8F),
            ForeColor = RevCareTheme.TextSecondary
        };

        var modSwitch = new ToggleSwitchControl
        {
            Checked = mod.IsEnabled,
            Enabled = mod.IsImplemented,
            Location = new Point(width - 82, 14),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        modSwitch.Click += async (_, _) =>
        {
            bool target = !mod.IsEnabled;
            using var prompt = new EntitlementReasonPromptForm(mod.DisplayName, target);
            if (prompt.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                await api.UpdateTenantModuleAsync(tenantId, mod.ModuleId, target, prompt.Reason);
                await LoadTenantAccessMatrixAsync();
                await LoadAuditAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Entitlement Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        card.Controls.AddRange([lblTitle, lblMeta, modSwitch]);

        int y = 58;
        foreach (var feat in childFeatures)
        {
            var row = new Panel
            {
                Location = new Point(22, y),
                Size = new Size(width - 36, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.FromArgb(248, 250, 252)
            };
            var lblFeat = new Label
            {
                Text = "↳  " + feat.DisplayName,
                Location = new Point(10, 6),
                Width = row.Width - 110,
                Height = 20,
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = mod.IsEnabled ? RevCareTheme.TextPrimary : RevCareTheme.TextSecondary
            };
            var featSwitch = new ToggleSwitchControl
            {
                Checked = feat.IsEnabled,
                Enabled = mod.IsEnabled,
                Location = new Point(row.Width - 76, 4),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            featSwitch.Click += async (_, _) =>
            {
                bool target = !feat.IsEnabled;
                using var prompt = new EntitlementReasonPromptForm(feat.DisplayName, target);
                if (prompt.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    await api.UpdateTenantFeatureAsync(tenantId, feat.FeatureKey, target, prompt.Reason);
                    await LoadTenantAccessMatrixAsync();
                    await LoadAuditAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Button Toggle Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            row.Controls.AddRange([lblFeat, featSwitch]);
            card.Controls.Add(row);
            y += rowHeight;
        }

        return card;
    }

    private async Task ApplySubscriptionPlanAsync()
    {
        if (tenantPickerForModules.SelectedItem is not TenantPickerItem tenantItem) return;
        if (planSelector.SelectedItem is not PlanPickerItem planItem) return;

        using var prompt = new EntitlementReasonPromptForm($"Plan → {planItem.PlanName}", true);
        if (prompt.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            await api.ChangeTenantSubscriptionAsync(tenantItem.TenantId, planItem.PlanId, prompt.Reason);
            MessageBox.Show(this, $"Applied '{planItem.PlanName}' to {tenantItem.DisplayName}.", "Plan Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await LoadTenantsAsync();
            await LoadTenantAccessMatrixAsync();
            await LoadAuditAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Plan change failed: " + ex.Message, "Plan Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task LoadReportAsync()
    {
        int days = reportDaysCombo.SelectedItem?.ToString() switch
        {
            "Last 30 Days" => 30,
            "Last 60 Days" => 60,
            "Last 90 Days" => 90,
            "Last 6 Months" => 180,
            _ => 0
        };

        try
        {
            if (reportScopeCombo.SelectedIndex == 0)
            {
                var rep = await api.GetMasterSummaryReportAsync(days);
                if (rep == null || IsDisposed) return;
                lastReportPayload = rep;

                var totals = rep["platformTotals"]?.AsObject();
                reportKpiTitles[0].Text = "Tenants (Ready)";
                reportKpiValues[0].Text = $"{totals?["totalTenants"]} ({totals?["readyTenants"]})";
                reportKpiTitles[1].Text = "Active Staff";
                reportKpiValues[1].Text = totals?["totalActiveStaff"]?.ToString() ?? "0";
                reportKpiTitles[2].Text = "Job Orders";
                reportKpiValues[2].Text = totals?["totalJobOrders"]?.ToString() ?? "0";
                reportKpiTitles[3].Text = "Net Collections";
                reportKpiValues[3].Text = RevCareTheme.FormatPeso((totals?["totalNetCollections"]?.GetValue<decimal>() ?? 0m).ToString("0"), "₱0");
                reportKpiTitles[4].Text = "Avg CSAT";
                reportKpiValues[4].Text = $"{totals?["averageCsatPct"]}%";
                reportKpiTitles[5].Text = "Open Complaints";
                reportKpiValues[5].Text = totals?["totalOpenComplaints"]?.ToString() ?? "0";

                var tenantRows = (rep["tenantSummaries"] as JsonArray)?.OfType<JsonObject>().Select(r => new
                {
                    Tenant = $"{r["displayName"]} ({r["tenantId"]})",
                    Plan = r["planId"]?.ToString() ?? "",
                    Status = r["status"]?.ToString() ?? "",
                    DB = (r["dbReachable"]?.GetValue<bool>() ?? false) ? "Connected" : "Unreachable",
                    Staff = r["activeStaffCount"]?.GetValue<int>() ?? 0,
                    Customers = r["customerCount"]?.GetValue<int>() ?? 0,
                    Jobs = r["jobOrderCount"]?.GetValue<int>() ?? 0,
                    Completion = $"{r["completionRatePct"]}%",
                    NetCollections = RevCareTheme.FormatPeso((r["netCollections"]?.GetValue<decimal>() ?? 0m).ToString("0"), "₱0"),
                    CSAT = $"{r["csatPct"]}%",
                    OpenComplaints = r["openComplaints"]?.GetValue<int>() ?? 0
                }).ToList();
                reportPrimaryGrid.DataSource = tenantRows;

                reportSecondaryHeader.Text = "Module Adoption Across Tenants";
                var adoptionRows = (rep["moduleAdoption"] as JsonArray)?.OfType<JsonObject>().Select(m => new
                {
                    Module = m["displayName"]?.ToString() ?? "",
                    Implemented = (m["isImplemented"]?.GetValue<bool>() ?? false) ? "Yes" : "Coming Soon",
                    EnabledTenants = $"{m["enabledTenants"]} / {m["totalTenants"]}",
                    Adoption = $"{m["adoptionPct"]}%"
                }).ToList();
                reportSecondaryGrid.DataSource = adoptionRows;
            }
            else if (reportTenantCombo.SelectedItem is TenantPickerItem tItem)
            {
                var rep = await api.GetMasterTenantReportAsync(tItem.TenantId, days);
                if (rep == null || IsDisposed) return;
                lastReportPayload = rep;

                var tel = rep["telemetry"]?.AsObject();
                reportKpiTitles[0].Text = "DB Health";
                reportKpiValues[0].Text = (tel?["dbReachable"]?.GetValue<bool>() ?? false) ? "Connected" : "Offline";
                reportKpiTitles[1].Text = "Active Staff";
                reportKpiValues[1].Text = tel?["activeStaffCount"]?.ToString() ?? "0";
                reportKpiTitles[2].Text = "Job Orders";
                reportKpiValues[2].Text = $"{tel?["jobOrderCount"]} ({tel?["completionRatePct"]}%)";
                reportKpiTitles[3].Text = "Net Collections";
                reportKpiValues[3].Text = RevCareTheme.FormatPeso((tel?["netCollections"]?.GetValue<decimal>() ?? 0m).ToString("0"), "₱0");
                reportKpiTitles[4].Text = "CSAT Score";
                reportKpiValues[4].Text = $"{tel?["csatPct"]}%";
                reportKpiTitles[5].Text = "Open Complaints";
                reportKpiValues[5].Text = tel?["openComplaints"]?.ToString() ?? "0";

                var modRows = (rep["moduleStatus"] as JsonArray)?.OfType<JsonObject>().Select(m => new
                {
                    Module = m["displayName"]?.ToString() ?? "",
                    Status = (m["isEnabled"]?.GetValue<bool>() ?? false) ? "Enabled" : "Disabled",
                    UpdatedBy = m["updatedBy"]?.ToString() ?? "",
                    Reason = m["reason"]?.ToString() ?? ""
                }).ToList();
                reportPrimaryGrid.DataSource = modRows;

                reportSecondaryHeader.Text = $"Button / Feature Access Matrix — {tItem.DisplayName}";
                var featRows = (rep["featureStatus"] as JsonArray)?.OfType<JsonObject>().Select(f => new
                {
                    FeatureButton = f["displayName"]?.ToString() ?? "",
                    Module = f["moduleId"]?.ToString() ?? "",
                    ButtonState = (f["isEnabled"]?.GetValue<bool>() ?? true) ? "ON" : "OFF",
                    ModuleActive = (f["moduleEnabled"]?.GetValue<bool>() ?? false) ? "Yes" : "No",
                    Reason = f["reason"]?.ToString() ?? ""
                }).ToList();
                reportSecondaryGrid.DataSource = featRows;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Failed to generate report: " + ex.Message, "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void PreviewCurrentReport()
    {
        if (lastReportPayload == null) return;
        string html = reportScopeCombo.SelectedIndex == 0
            ? ReportTemplateBuilder.BuildPlatformSummaryReportHtml(lastReportPayload, api.Username)
            : ReportTemplateBuilder.BuildSingleTenantAdminReportHtml(lastReportPayload, api.Username);
        using var preview = new ReportPreviewDialogForm("SuperAdmin Platform Report", html);
        preview.ShowDialog(this);
    }

    private void ExportCurrentReportCsv()
    {
        if (reportPrimaryGrid.Rows.Count == 0) return;
        using var sfd = new SaveFileDialog { Filter = "CSV Files (*.csv)|*.csv", FileName = $"RevCare_AdminReport_{DateTime.Now:yyyyMMdd_HHmm}.csv" };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        var sb = new StringBuilder();
        var headers = reportPrimaryGrid.Columns.Cast<DataGridViewColumn>().Select(c => $"\"{c.HeaderText.Replace("\"", "\"\"")}\"");
        sb.AppendLine(string.Join(",", headers));
        foreach (DataGridViewRow row in reportPrimaryGrid.Rows)
        {
            var cells = row.Cells.Cast<DataGridViewCell>().Select(c => $"\"{(c.Value?.ToString() ?? "").Replace("\"", "\"\"")}\"");
            sb.AppendLine(string.Join(",", cells));
        }
        File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
        MessageBox.Show(this, "Report exported successfully.", "CSV Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task LoadSystemConfigAsync()
    {
        try
        {
            var cfg = await api.GetSystemConfigAsync();
            if (cfg == null || IsDisposed) return;

            bool backupReady = cfg["backupConfigured"]?.GetValue<bool>() ?? false;
            lblBackupStatus.Text = backupReady
                ? "Status: Local PlatformMaster + CloudBackup targets are configured and ready for manual or background sync."
                : "Status: Cloud backup sync is inactive in this environment (requires local PlatformMaster + CloudBackup connection strings).";

            var rows = (cfg["settings"] as JsonArray)?.OfType<JsonObject>().Select(s => new SettingEditRow
            {
                SettingKey = s["settingKey"]?.ToString() ?? "",
                SettingValue = s["settingValue"]?.ToString() ?? "",
                Description = s["description"]?.ToString() ?? "",
                UpdatedBy = s["updatedBy"]?.ToString() ?? ""
            }).ToList() ?? new();

            settingsGrid.DataSource = rows;
            if (settingsGrid.Columns["SettingKey"] is { } colKey) colKey.ReadOnly = true;
            if (settingsGrid.Columns["Description"] is { } colDesc) colDesc.ReadOnly = true;
            if (settingsGrid.Columns["UpdatedBy"] is { } colBy) colBy.ReadOnly = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Failed to load system config: " + ex.Message, "System Config", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task SaveSystemConfigAsync()
    {
        if (settingsGrid.DataSource is not List<SettingEditRow> rows) return;
        var arr = new JsonArray();
        foreach (var r in rows)
        {
            arr.Add(new JsonObject
            {
                ["settingKey"] = r.SettingKey,
                ["settingValue"] = r.SettingValue,
                ["description"] = r.Description
            });
        }
        try
        {
            await api.SaveSystemConfigAsync(arr);
            MessageBox.Show(this, "Platform system settings saved.", "System Config", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await LoadSystemConfigAsync();
            await LoadAuditAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Save failed: " + ex.Message, "System Config", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task TriggerBackupSyncAsync(Button btnSyncNow)
    {
        string prevText = btnSyncNow.Text;
        UseWaitCursor = true;
        btnSyncNow.Enabled = false;
        btnSyncNow.Text = "Syncing to Cloud...";
        try
        {
            var res = await api.TriggerBackupSyncAsync();
            var synced = res?["synced"] as JsonArray;
            lblBackupResult.Text = synced != null ? "Last sync: " + string.Join(" | ", synced.Select(x => x?.ToString())) : "Sync completed.";
            MessageBox.Show(this, lblBackupResult.Text, "Cloud Backup Sync", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await LoadAuditAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Backup Sync", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            UseWaitCursor = false;
            btnSyncNow.Enabled = true;
            btnSyncNow.Text = prevText;
        }
    }

    private async Task ShowRegisterTenantDialog()
    {
        using var dlg = new RegisterTenantDialogForm();
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            await api.RegisterMasterTenantAsync(dlg.TenantId, dlg.DisplayName, dlg.ConnectionKey);
            MessageBox.Show(this, $"Tenant '{dlg.DisplayName}' registered with status 'Provisioning'.", "Tenant Registered", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await LoadTenantsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Registration failed: " + ex.Message, "Platform Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task ShowUpdateStatusDialog()
    {
        if (tenantsGrid.CurrentRow?.DataBoundItem is not TenantRegistrationRow row)
        {
            MessageBox.Show(this, "Select a tenant from the grid first.", "Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var dlg = new UpdateTenantStatusDialogForm(row.TenantId, row.DisplayName, row.Status, row.IsActive);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            await api.UpdateMasterTenantStatusAsync(row.TenantId, dlg.SelectedStatus, dlg.SelectedIsActive);
            await LoadTenantsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Status update failed: " + ex.Message, "Platform Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task TestSelectedTenantHealth()
    {
        if (tenantsGrid.CurrentRow?.DataBoundItem is not TenantRegistrationRow row)
        {
            MessageBox.Show(this, "Select a tenant from the grid first.", "Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            var health = await api.GetMasterTenantHealthAsync(row.TenantId);
            bool isConfigured = health?["isConfigured"]?.GetValue<bool>() ?? false;
            bool isReachable = health?["isReachable"]?.GetValue<bool>() ?? false;
            bool identityMatches = health?["identityMatches"]?.GetValue<bool>() ?? false;
            string diag = health?["diagnostics"]?.GetValue<string>() ?? "";
            using var dlg = new TenantHealthDialogForm(
                row.DisplayName,
                row.TenantId,
                row.Status,
                row.IsActive,
                row.ConnectionKey,
                isConfigured,
                isReachable,
                identityMatches,
                diag);
            dlg.ShowDialog(this);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Health check failed: " + ex.Message, "Platform Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task ShowProvisionOwnerDialog()
    {
        if (tenantsGrid.CurrentRow?.DataBoundItem is not TenantRegistrationRow row)
        {
            MessageBox.Show(this, "Select a tenant from the grid first.", "Selection", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var dlg = new ProvisionOwnerDialogForm(row.TenantId, row.DisplayName);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var res = await api.ProvisionMasterTenantOwnerAsync(row.TenantId, dlg.Username, dlg.Password, dlg.OwnerDisplayName);
            string profileStatus = res?["profileProvisioningStatus"]?.GetValue<string>() ?? "Synced";
            string reason = res?["provisioningFailureReason"]?.GetValue<string>() ?? "";
            MessageBox.Show(this, $"Owner '{dlg.Username}' provisioned (Profile: {profileStatus}).\n{reason}", "Owner Provisioned", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Owner provisioning failed: " + ex.Message, "Platform Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task LoadAuditAsync()
    {
        try
        {
            string? sel = auditTenantFilter.SelectedItem?.ToString();
            string? tenantFilter = sel == "All Tenants" ? null : sel;
            var arr = await api.GetMasterAuditAsync(tenantFilter);
            var list = arr.OfType<JsonObject>().Select(item => new AuditLogRow(
                item["id"]?.GetValue<long>() ?? 0,
                item["tenantId"]?.GetValue<string>() ?? "",
                item["moduleId"]?.GetValue<string>() ?? "",
                item["action"]?.GetValue<string>() ?? "",
                item["reason"]?.GetValue<string>() ?? "",
                item["actor"]?.GetValue<string>() ?? "",
                item["occurredAtUtc"] != null ? DateTime.Parse(item["occurredAtUtc"]!.ToString()).ToLocalTime().ToString("g") : ""
            )).ToList();
            auditGrid.DataSource = list;
        }
        catch { }
    }

    private static DataGridView CreateStyledGrid()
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
            ColumnHeadersHeight = 34,
            RowTemplate = { Height = 30 },
            EnableHeadersVisualStyles = false,
            GridColor = Color.FromArgb(236, 240, 246)
        };
        g.ColumnHeadersDefaultCellStyle.BackColor = NavyHeader;
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
        g.DefaultCellStyle.Font = new Font("Segoe UI", 8.75F);
        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        g.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);
        return g;
    }

    private static Panel WrapInCard(Control inner)
    {
        var p = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        p.Paint += DrawCardBorder;
        p.Controls.Add(inner);
        return p;
    }

    private static Panel CreateNavyHeader(string text)
    {
        var hdr = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = NavyHeader, Padding = new Padding(12, 0, 10, 0) };
        hdr.Controls.Add(new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.White, Font = new Font("Segoe UI", 9.25F, FontStyle.Bold) });
        return hdr;
    }

    private static Panel CreateKpiCard(string titleText, Color accent, out Label valueLabel, out Label titleLabel)
    {
        var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(0) };
        card.Paint += DrawCardBorder;
        var stripe = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = accent };
        titleLabel = new Label { Text = titleText, Location = new Point(14, 12), AutoSize = true, Font = new Font("Segoe UI", 8.25F, FontStyle.Bold), ForeColor = RevCareTheme.TextSecondary };
        valueLabel = new Label { Text = "0", Location = new Point(14, 34), AutoSize = true, Font = new Font("Segoe UI", 16F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) };
        card.Controls.AddRange([valueLabel, titleLabel, stripe]);
        return card;
    }

    private static Button CreateActionButton(string text, Color bg, Color fg, bool bordered = false)
    {
        var b = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(88, 30),
            Height = 30,
            FlatStyle = FlatStyle.Flat,
            BackColor = bg,
            ForeColor = fg,
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            Padding = new Padding(10, 0, 10, 0),
            Margin = new Padding(0, 0, 8, 0),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = bordered ? 1 : 0;
        if (bordered) b.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        return b;
    }

    private static void DrawCardBorder(object? sender, PaintEventArgs e)
    {
        if (sender is Control c)
        {
            using var pen = new Pen(CardBorder, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, c.Width - 1, c.Height - 1);
        }
    }

    private sealed class ToggleSwitchControl : Control
    {
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool Checked { get; set; }
        public ToggleSwitchControl()
        {
            Size = new Size(56, 24);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color track = !Enabled ? Color.FromArgb(203, 213, 225) : (Checked ? Color.FromArgb(22, 163, 74) : Color.FromArgb(148, 163, 184));
            using var path = new GraphicsPath();
            int r = Height - 2;
            path.AddArc(1, 1, r, r, 90, 180);
            path.AddArc(Width - r - 1, 1, r, r, 270, 180);
            path.CloseFigure();
            using var br = new SolidBrush(track);
            g.FillPath(br, path);

            int knobX = Checked ? Width - r : 2;
            using var knobBr = new SolidBrush(Color.White);
            g.FillEllipse(knobBr, knobX, 2, r - 2, r - 2);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var txtBr = new SolidBrush(Color.White);
            g.DrawString(Checked ? "ON" : "OFF", new Font("Segoe UI", 6.5F, FontStyle.Bold), txtBr, Checked ? new RectangleF(4, 0, Width - r - 2, Height) : new RectangleF(r, 0, Width - r - 4, Height), sf);
        }
    }

    private sealed record TenantRegistrationRow(string TenantId, string DisplayName, string PlanId, string ConnectionKey, string Status, bool IsActive, DateTime CreatedAtLocal);
    private sealed record AuditLogRow(long Id, string TenantId, string Target, string Action, string Reason, string Actor, string Timestamp);
    private sealed record TenantPickerItem(string TenantId, string DisplayName) { public override string ToString() => DisplayName; }
    private sealed record PlanPickerItem(string PlanId, string PlanName) { public override string ToString() => PlanName; }
    private sealed class SettingEditRow
    {
        public string SettingKey { get; set; } = "";
        public string SettingValue { get; set; } = "";
        public string Description { get; set; } = "";
        public string UpdatedBy { get; set; } = "";
    }
}

internal sealed class EntitlementReasonPromptForm : Form
{
    private readonly TextBox reasonBox;
    public string Reason => reasonBox.Text.Trim();

    public EntitlementReasonPromptForm(string targetName, bool enabling)
    {
        Text = (enabling ? "Enable " : "Disable ") + targetName;
        Size = new Size(470, 290);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        BackColor = Color.White;

        var lbl = new Label
        {
            Text = $"Reason for {(enabling ? "enabling" : "disabling")} '{targetName}' (mandatory for audit):",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Location = new Point(20, 14),
            Size = new Size(420, 36)
        };

        reasonBox = new TextBox
        {
            Location = new Point(20, 88),
            Size = new Size(420, 90),
            Multiline = true,
            Font = new Font("Segoe UI", 9.5F),
            ScrollBars = ScrollBars.Vertical
        };

        var chips = new FlowLayoutPanel { Location = new Point(20, 52), Size = new Size(420, 30), WrapContents = false };
        foreach (var preset in new[] { "Plan upgrade", "Client request", "Security restriction", "Trial access" })
        {
            var chip = new Button { Text = preset, AutoSize = true, Height = 24, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(241, 245, 249), ForeColor = Color.FromArgb(30, 58, 95), Font = new Font("Segoe UI", 7.75F, FontStyle.Bold), Cursor = Cursors.Hand };
            chip.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            chip.Click += (_, _) => reasonBox.Text = preset;
            chips.Controls.Add(chip);
        }

        var okBtn = new Button
        {
            Text = enabling ? "Confirm Enable" : "Confirm Disable",
            DialogResult = DialogResult.OK,
            Location = new Point(210, 194),
            Size = new Size(135, 34),
            BackColor = enabling ? Color.FromArgb(22, 163, 74) : Color.FromArgb(220, 38, 38),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };
        okBtn.FlatAppearance.BorderSize = 0;
        okBtn.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(reasonBox.Text))
            {
                MessageBox.Show(this, "A reason is mandatory for entitlement changes.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
            }
        };

        var cancelBtn = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(355, 194), Size = new Size(85, 34) };
        Controls.AddRange([lbl, chips, reasonBox, okBtn, cancelBtn]);
        AcceptButton = okBtn; CancelButton = cancelBtn;
    }
}

internal sealed class RegisterTenantDialogForm : Form
{
    private readonly TextBox idBox = new(), nameBox = new(), connBox = new();
    public string TenantId => idBox.Text.Trim();
    public string DisplayName => nameBox.Text.Trim();
    public string ConnectionKey => connBox.Text.Trim();

    public RegisterTenantDialogForm()
    {
        Text = "Register New Tenant";
        Size = new Size(440, 310);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9F);

        int y = 16;
        void AddRow(string labelText, TextBox tb, string placeholder)
        {
            var lbl = new Label { Text = labelText, Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            tb.Location = new Point(20, y + 20);
            tb.Size = new Size(385, 25);
            tb.PlaceholderText = placeholder;
            Controls.AddRange([lbl, tb]);
            y += 56;
        }
        AddRow("Tenant ID (e.g. tenant-b):", idBox, "tenant-b");
        AddRow("Business Display Name:", nameBox, "RevCare Tenant B");
        AddRow("Database Connection Key reference:", connBox, "TenantB");

        var note = new Label { Text = "Note: Tenant is created with status 'Provisioning' until its database is ready.", Location = new Point(20, y), Size = new Size(385, 36), ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5F) };
        Controls.Add(note);
        y += 44;

        var ok = new Button { Text = "Register Tenant", DialogResult = DialogResult.OK, Location = new Point(190, y), Size = new Size(130, 34), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        ok.FlatAppearance.BorderSize = 0;
        ok.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(idBox.Text) || string.IsNullOrWhiteSpace(nameBox.Text) || string.IsNullOrWhiteSpace(connBox.Text))
            {
                MessageBox.Show(this, "All fields are required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
            }
        };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(330, y), Size = new Size(75, 34) };
        Controls.AddRange([ok, cancel]);
        AcceptButton = ok; CancelButton = cancel;
    }
}

internal sealed class UpdateTenantStatusDialogForm : Form
{
    private readonly ComboBox statusCombo = new();
    private readonly CheckBox activeCheck = new();
    public string SelectedStatus => statusCombo.SelectedItem?.ToString() ?? "Ready";
    public bool SelectedIsActive => activeCheck.Checked;

    public UpdateTenantStatusDialogForm(string tenantId, string displayName, string currentStatus, bool currentIsActive)
    {
        Text = $"Update Status — {displayName}";
        Size = new Size(400, 240);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9F);

        var lbl = new Label { Text = $"Update Provisioning/Access Status for '{tenantId}':", Location = new Point(20, 16), Size = new Size(350, 25), Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        statusCombo.Location = new Point(20, 45);
        statusCombo.Size = new Size(345, 26);
        statusCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        statusCombo.Items.AddRange(["Ready", "Provisioning", "Suspended"]);
        statusCombo.SelectedItem = currentStatus;

        activeCheck.Text = "Tenant Account Active (uncheck to deactivate access)";
        activeCheck.Location = new Point(20, 85);
        activeCheck.Size = new Size(350, 26);
        activeCheck.Checked = currentIsActive;

        var ok = new Button { Text = "Save Status", DialogResult = DialogResult.OK, Location = new Point(175, 140), Size = new Size(110, 34), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        ok.FlatAppearance.BorderSize = 0;
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(295, 140), Size = new Size(70, 34) };
        Controls.AddRange([lbl, statusCombo, activeCheck, ok, cancel]);
        AcceptButton = ok; CancelButton = cancel;
    }
}

internal sealed class ProvisionOwnerDialogForm : Form
{
    private readonly TextBox userBox = new(), passBox = new(), nameBox = new();
    public string Username => userBox.Text.Trim();
    public string Password => passBox.Text;
    public string OwnerDisplayName => nameBox.Text.Trim();

    public ProvisionOwnerDialogForm(string tenantId, string displayName)
    {
        Text = $"Provision Initial Owner — {displayName}";
        Size = new Size(440, 290);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9F);

        int y = 16;
        void AddRow(string labelText, TextBox tb, bool isPass)
        {
            var lbl = new Label { Text = labelText, Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            tb.Location = new Point(20, y + 20);
            tb.Size = new Size(385, 25);
            if (isPass) tb.UseSystemPasswordChar = true;
            Controls.AddRange([lbl, tb]);
            y += 54;
        }
        AddRow("Owner Username:", userBox, false);
        AddRow("Initial Password (min 12 chars):", passBox, true);
        AddRow("Display Name (Full Name):", nameBox, false);

        var ok = new Button { Text = "Provision Owner", DialogResult = DialogResult.OK, Location = new Point(185, y + 10), Size = new Size(135, 34), BackColor = Color.FromArgb(124, 58, 237), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
        ok.FlatAppearance.BorderSize = 0;
        ok.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(userBox.Text) || passBox.Text.Length < 12)
            {
                MessageBox.Show(this, "Username is required and password must be at least 12 characters.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
            }
        };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(330, y + 10), Size = new Size(75, 34) };
        Controls.AddRange([ok, cancel]);
        AcceptButton = ok; CancelButton = cancel;
    }
}

internal sealed class TenantHealthDialogForm : Form
{
    public TenantHealthDialogForm(
        string displayName,
        string tenantId,
        string status,
        bool isActive,
        string connectionKey,
        bool isConfigured,
        bool isReachable,
        bool identityMatches,
        string diagnostics)
    {
        bool allHealthy = isConfigured && isReachable && identityMatches;
        Text = "Tenant Database Health Check";
        Size = new Size(490, string.IsNullOrWhiteSpace(diagnostics) ? 355 : 420);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.FromArgb(248, 250, 252);
        Font = new Font("Segoe UI", 9F);

        var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.FromArgb(30, 58, 95), Padding = new Padding(18, 12, 18, 10) };
        header.Controls.Add(new Label
        {
            Text = $"{displayName} ({tenantId})",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
            Location = new Point(18, 10),
            AutoSize = true
        });
        header.Controls.Add(new Label
        {
            Text = $"Status: {status}  |  Active: {(isActive ? "Yes" : "No")}  |  Connection Key: {connectionKey}",
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.75F),
            Location = new Point(18, 36),
            AutoSize = true
        });
        Controls.Add(header);

        var card = new Panel
        {
            Location = new Point(18, 80),
            Size = new Size(438, 138),
            BackColor = Color.White
        };
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(226, 232, 240));
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };

        void AddCheckRow(int rowIndex, string labelText, bool ok)
        {
            int y = 16 + rowIndex * 38;
            card.Controls.Add(new Label
            {
                Text = labelText,
                Location = new Point(16, y + 3),
                Size = new Size(280, 22),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59)
            });
            card.Controls.Add(new Label
            {
                Text = ok ? "PASS" : "FAIL",
                Location = new Point(342, y),
                Size = new Size(76, 26),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                BackColor = ok ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 226, 226),
                ForeColor = ok ? Color.FromArgb(21, 128, 61) : Color.FromArgb(185, 28, 28)
            });
        }

        AddCheckRow(0, "Connection Configured", isConfigured);
        AddCheckRow(1, "Database Reachable", isReachable);
        AddCheckRow(2, "Tenant Identity Matches", identityMatches);
        Controls.Add(card);

        int footerY = 232;
        if (!string.IsNullOrWhiteSpace(diagnostics))
        {
            var diagBox = new TextBox
            {
                Location = new Point(18, 228),
                Size = new Size(438, 56),
                Multiline = true,
                ReadOnly = true,
                BackColor = Color.White,
                Text = diagnostics,
                ScrollBars = ScrollBars.Vertical
            };
            Controls.Add(diagBox);
            footerY = 296;
        }

        var badge = new Label
        {
            Text = allHealthy ? "All health checks passed." : "Attention required on one or more checks.",
            Location = new Point(18, footerY + 8),
            Size = new Size(240, 22),
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            ForeColor = allHealthy ? Color.FromArgb(21, 128, 61) : Color.FromArgb(180, 83, 9)
        };

        var copyBtn = new Button
        {
            Text = "Copy",
            Location = new Point(268, footerY + 2),
            Size = new Size(84, 32),
            BackColor = Color.White,
            ForeColor = Color.FromArgb(30, 41, 59),
            FlatStyle = FlatStyle.Flat
        };
        copyBtn.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        copyBtn.Click += (_, _) =>
        {
            string summary = $"Tenant: {displayName} ({tenantId})\r\nStatus: {status} | Active: {isActive} | Key: {connectionKey}\r\nConnection Configured: {(isConfigured ? "YES" : "NO")}\r\nDatabase Reachable: {(isReachable ? "YES" : "NO")}\r\nTenant Identity Matches: {(identityMatches ? "YES" : "NO")}" +
                             (string.IsNullOrWhiteSpace(diagnostics) ? "" : $"\r\nDiagnostics: {diagnostics}");
            Clipboard.SetText(summary);
            copyBtn.Text = "Copied";
        };

        var closeBtn = new Button
        {
            Text = "Close",
            DialogResult = DialogResult.OK,
            Location = new Point(362, footerY + 2),
            Size = new Size(94, 32),
            BackColor = Color.FromArgb(30, 58, 95),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };
        closeBtn.FlatAppearance.BorderSize = 0;

        Controls.AddRange([badge, copyBtn, closeBtn]);
        AcceptButton = closeBtn;
        CancelButton = closeBtn;
    }
}
