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
    private static readonly Color SidebarBg = RevCareTheme.SidebarBg;
    private static readonly Color ActiveNavBg = RevCareTheme.ActiveNav;
    private static readonly Color NavyHeader = RevCareTheme.SidebarBg;
    private static readonly Color PageBg = RevCareTheme.AppBg;
    private static readonly Color CardBorder = RevCareTheme.Border;

    private readonly TenantApiClient api;
    private bool busy;
    internal bool LogoutRequested { get; private set; }

    private readonly Panel contentHost = new() { Dock = DockStyle.Fill, BackColor = PageBg, Padding = new Padding(18, 14, 18, 16) };
    private readonly Label pageTitle = new() { Text = "Configure System", AutoSize = true, UseMnemonic = false, Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) };
    private readonly Label pageSubtitle = new() { Text = "Manage tenant provisioning, platform configuration, reports, and audit logs.", AutoSize = true, Font = new Font("Segoe UI", 8.75F), ForeColor = RevCareTheme.TextSecondary };
    private readonly Dictionary<string, Button> navButtons = new();
    private readonly DataGridView platformTermsGrid = new();
    private readonly RichTextBox platformTermsPreview = new();
    private readonly Label lblActivePlatformTerms = new();
    private List<JsonObject> cachedPlatformTerms = [];
    private Button? btnActivatePlatformTerms, btnClonePlatformTerms, btnPrintPlatformTerms, btnPdfPlatformTerms;

    private readonly Dictionary<string, Panel> pages = new();
    private string activePage = "system";
    private TabControl? systemTabs;
    private TabControl? subscriptionsTabs;

    // Page 1: Tenants
    private readonly Label[] tenantKpiValues = new Label[4];
    private readonly TextBox tenantSearchBox = new() { Width = 210, Font = new Font("Segoe UI", 9F), PlaceholderText = "Search tenant, plan, status..." };
    private readonly DataGridView tenantsGrid = CreateStyledGrid();
    private readonly ChartCanvas[] tenantCharts = new ChartCanvas[2];
    private readonly List<ChartBarItem>[] tenantChartData = [[], []];
    private List<TenantRegistrationRow> cachedTenants = new();

    // Page 2: Modules & Button Toggles
    private readonly ListBox tenantPickerForModules = new() { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 9.5F), ItemHeight = 28, HorizontalScrollbar = true };
    private readonly Label selectedTenantLabel = new() { Text = "Select a tenant", AutoSize = true, Font = new Font("Segoe UI", 10.5F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) };
    private readonly ComboBox planSelector = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
    private readonly TextBox moduleSearchBox = new() { Width = 170, Font = new Font("Segoe UI", 9F), PlaceholderText = "Search modules..." };
    private readonly FlowLayoutPanel accessMatrixFlow = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = PageBg, Padding = new Padding(0, 6, 6, 6) };
    private string cachedAccessTenantId = "";
    private List<ModuleEntitlementInfo> cachedAccessModules = new();
    private List<FeatureEntitlementInfo> cachedAccessFeatures = new();

    // Page 3: Reports (Per-Tenant & Whole Platform)
    private readonly ComboBox reportScopeCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
    private readonly ComboBox reportTenantCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, Font = new Font("Segoe UI", 9F), Visible = false };
    private readonly ComboBox reportDaysCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, Font = new Font("Segoe UI", 9F) };
    private readonly DateTimePicker reportFromPicker = new() { Width = 112, Format = DateTimePickerFormat.Short, Font = new Font("Segoe UI", 8.75F), Visible = false, Value = DateTime.Today.AddDays(-30) };
    private readonly DateTimePicker reportToPicker = new() { Width = 112, Format = DateTimePickerFormat.Short, Font = new Font("Segoe UI", 8.75F), Visible = false, Value = DateTime.Today };
    private readonly Label[] reportKpiTitles = new Label[6];
    private readonly Label[] reportKpiValues = new Label[6];
    private readonly DataGridView reportPrimaryGrid = CreateStyledGrid();
    private readonly DataGridView reportSecondaryGrid = CreateStyledGrid();
    private readonly Label reportSecondaryHeader = new() { Text = "Module Adoption Across Tenants", Dock = DockStyle.Top, Height = 26, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = NavyHeader };
    private readonly ChartCanvas[] reportCharts = new ChartCanvas[3];
    private readonly Label[] reportChartTitles = new Label[3];
    private readonly List<ChartBarItem>[] reportChartData = [[], [], []];
    private readonly SuperAdminChartKind[] reportChartKinds = [SuperAdminChartKind.VerticalColumn, SuperAdminChartKind.Donut, SuperAdminChartKind.HorizontalBar];
    private readonly bool[] reportChartIsCurrency = new bool[3];
    private readonly bool[] reportChartIsPercent = new bool[3];
    private JsonObject? lastReportPayload;

    // Page 4: System Config & Backup
    private readonly Label lblBackupStatus = new() { AutoSize = true, Font = new Font("Segoe UI", 9.25F), ForeColor = RevCareTheme.TextPrimary };
    private readonly Label lblBackupResult = new() { AutoSize = true, Font = new Font("Segoe UI", 8.75F), ForeColor = RevCareTheme.TextSecondary };
    private readonly DataGridView backupHistoryGrid = CreateStyledGrid();
    private readonly DataGridView settingsGrid = new() { Dock = DockStyle.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect };

    // Page 5: Audit Log
    private readonly ComboBox auditTenantFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190, Font = new Font("Segoe UI", 9F) };
    private readonly TextBox auditSearchBox = new() { Width = 210, Font = new Font("Segoe UI", 9F), PlaceholderText = "Search actor, module, reason..." };
    private readonly DataGridView auditGrid = CreateStyledGrid();
    private List<AuditLogRow> cachedAuditRows = new();

    // Page 6: Subscriptions & Income
    private readonly Label[] subKpiValues = new Label[4];
    private readonly TextBox subSearchBox = new() { Width = 220, Font = new Font("Segoe UI", 9F), PlaceholderText = "Search subscriber, plan, status..." };
    private readonly DataGridView subSubscribersGrid = CreateStyledGrid();
    private readonly DataGridView subPaymentsGrid = CreateStyledGrid();
    private readonly DataGridView subPlanBreakdownGrid = CreateStyledGrid();
    private readonly ChartCanvas[] subCharts = new ChartCanvas[4];
    private readonly Label[] subChartTitles = new Label[4];
    private readonly List<ChartBarItem>[] subChartData = [[], [], [], []];
    private readonly ComboBox subReportScopeCombo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 225, Font = new Font("Segoe UI", 8.75F, FontStyle.Bold), Margin = new Padding(0, 4, 6, 0) };
    private Button? btnIncomeLedger;
    private List<JsonObject> cachedSubscribers = new();
    private List<JsonObject> filteredSubscribers = new();
    private List<JsonObject> cachedSubPayments = new();
    private List<JsonObject> cachedPlanBreakdowns = new();
    private JsonObject? lastSubscriptionsOverview;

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
        var badge = new Label { Size = new Size(38, 38), Location = new Point(12, 13) };
        RevCareLogoRenderer.AttachBrandEmblem(badge);
        var bTitle = new Label { Text = "RevCare", Location = new Point(58, 12), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI", 12.5F, FontStyle.Bold) };
        var bSub = new Label { Text = "SUPERADMIN CONSOLE", Location = new Point(59, 35), AutoSize = true, ForeColor = RevCareTheme.AccentSky, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold) };
        brandPanel.Controls.AddRange([badge, bTitle, bSub]);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 78, BackColor = Color.FromArgb(8, 22, 52), Padding = new Padding(12, 8, 12, 10) };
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
                UseMnemonic = false,
                Margin = new Padding(0, 0, 0, 4),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Paint += (_, pe) =>
            {
                if (key == activePage)
                {
                    using var bar = new SolidBrush(RevCareTheme.AccentSky);
                    pe.Graphics.FillRectangle(bar, 0, 4, 4, Math.Max(0, btn.Height - 8));
                }
            };
            btn.Click += async (_, _) => await SwitchPageAsync(key);
            navButtons[key] = btn;
            navStack.Controls.Add(btn);
        }

        AddNav("system", "Configure System");
        AddNav("subscriptions", "Subscriptions & Income");
        AddNav("backup", "Backup & Restore");
        AddNav("access", "Module Management");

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
        topHeader.SizeChanged += (_, _) =>
        {
            envBadge.Location = new Point(Math.Max(200, topHeader.ClientSize.Width - envBadge.Width - 20), 18);
        };
        topHeader.Controls.AddRange([pageTitle, pageSubtitle, envBadge]);

        pages["system"] = BuildConfigureSystemContainer();
        pages["subscriptions"] = BuildSubscriptionsContainer();
        pages["backup"] = BuildBackupRestorePage();
        pages["access"] = BuildAccessControlPage();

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
        pages["system"].Visible = true;
    }

    private Panel BuildConfigureSystemContainer()
    {
        var container = new Panel { Dock = DockStyle.Fill, BackColor = PageBg };
        systemTabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Padding = new Point(12, 6)
        };

        TabPage MakeTab(string title, Control content)
        {
            var tab = new TabPage(title) { BackColor = PageBg, Padding = new Padding(6) };
            content.Dock = DockStyle.Fill;
            tab.Controls.Add(content);
            return tab;
        }

        systemTabs.TabPages.Add(MakeTab("Tenants & Provisioning", BuildTenantsPage()));
        systemTabs.TabPages.Add(MakeTab("Platform Settings", BuildSystemConfigPage()));
        systemTabs.TabPages.Add(MakeTab("Platform Reports", BuildReportsPage()));
        systemTabs.TabPages.Add(MakeTab("Platform Audit Log", BuildAuditPage()));

        systemTabs.SelectedIndexChanged += async (_, _) => await LoadActiveSystemTabAsync();
        container.Controls.Add(systemTabs);
        return container;
    }

    private async Task LoadActiveSystemTabAsync()
    {
        if (systemTabs == null) return;
        switch (systemTabs.SelectedIndex)
        {
            case 1: await LoadSystemConfigAsync(); break;
            case 2: await LoadReportAsync(); break;
            case 3: await LoadAuditAsync(); break;
        }
    }

    private async Task SwitchPageAsync(string key)
    {
        activePage = key;
        foreach (var kv in pages) kv.Value.Visible = kv.Key == key;
        UpdateNavStyles();

        (pageTitle.Text, pageSubtitle.Text) = key switch
        {
            "system" => ("Configure System", "Manage tenant provisioning, platform configuration, reports, and audit logs."),
            "subscriptions" => ("Subscriptions & Income", "Track tenant subscriptions, plan pricing, recurring revenue (MRR/ARR), billing history, and platform terms."),
            "backup" => ("Backup & Restore", "Run cloud backup synchronization and monitor backup health across tenant databases."),
            _ => ("Module Management", "Turn ON/OFF modules, granular UI buttons, and subscription plans per tenant.")
        };

        if (key == "access") await LoadTenantAccessMatrixAsync();
        else if (key == "subscriptions") await LoadActiveSubscriptionsTabAsync();
        else if (key == "backup") await LoadBackupPageAsync();
        else if (key == "system") await LoadActiveSystemTabAsync();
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

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, MinimumSize = new Size(0, 46), Padding = new Padding(0, 8, 0, 6), BackColor = PageBg };
        var btnRegister = CreateActionButton("+ Register Tenant", ActiveNavBg, Color.White);
        btnRegister.Click += async (_, _) => await ShowRegisterTenantDialog();

        var btnTenantActions = CreateDropdownActionButton(
            "Manage Tenant ▾",
            NavyHeader,
            Color.White,
            false,
            ("Update Tenant Status", ShowUpdateStatusDialog),
            ("Test DB Health", TestSelectedTenantHealth),
            ("Add / Sync Owner Account", ShowProvisionOwnerDialog));

        var btnRefresh = CreateActionButton("Refresh", Color.White, RevCareTheme.TextPrimary, true);
        btnRefresh.Click += async (_, _) => await LoadTenantsAsync();

        var tenantChartsRow = new TableLayoutPanel { Dock = DockStyle.Top, Height = 148, ColumnCount = 2, Margin = new Padding(0, 0, 0, 8), BackColor = PageBg };
        tenantChartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
        tenantChartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
        tenantChartsRow.Controls.Add(CreateSuperAdminChartCard("Tenant Readiness Status", SuperAdminChartKind.Donut, tenantChartData[0], false, false, out tenantCharts[0], new Padding(0, 0, 6, 8)), 0, 0);
        tenantChartsRow.Controls.Add(CreateSuperAdminChartCard("Provisioned Tenants by Plan Tier", SuperAdminChartKind.HorizontalBar, tenantChartData[1], false, false, out tenantCharts[1], new Padding(6, 0, 0, 8)), 1, 0);

        var btnToggleTenantCharts = CreateActionButton("Hide Graphs", Color.White, RevCareTheme.TextPrimary, true);
        btnToggleTenantCharts.Width = 108;
        btnToggleTenantCharts.Click += (_, _) =>
        {
            tenantChartsRow.Visible = !tenantChartsRow.Visible;
            btnToggleTenantCharts.Text = tenantChartsRow.Visible ? "Hide Graphs" : "Show Graphs";
        };

        toolbar.Controls.AddRange([tenantSearchBox, btnRegister, btnTenantActions, btnToggleTenantCharts, btnRefresh]);
        tenantSearchBox.Margin = new Padding(0, 3, 8, 0);
        tenantSearchBox.TextChanged += (_, _) => ApplyTenantFilter();

        tenantsGrid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || tenantsGrid.Columns[e.ColumnIndex].Name != "Status" || e.CellStyle == null) return;
            string st = e.Value?.ToString() ?? "";
            (e.CellStyle.BackColor, e.CellStyle.ForeColor) = st switch
            {
                "Ready" => (Color.FromArgb(220, 252, 231), Color.FromArgb(22, 101, 52)),
                "Provisioning" => (Color.FromArgb(254, 243, 199), Color.FromArgb(146, 64, 14)),
                _ => (Color.FromArgb(254, 226, 226), Color.FromArgb(153, 27, 27))
            };
            e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        };

        var gridCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        gridCard.Paint += DrawCardBorder;
        var gridHdr = CreateNavyHeader("Registered Tenants & Provisioning Directory");
        var gridPad = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        gridPad.Controls.Add(tenantsGrid);
        gridCard.Controls.AddRange([gridPad, gridHdr]);

        page.Controls.Add(gridCard);
        page.Controls.Add(tenantChartsRow);
        page.Controls.Add(toolbar);
        page.Controls.Add(kpiRow);
        return page;
    }

    private Panel BuildSubscriptionsContainer()
    {
        var container = new Panel { Dock = DockStyle.Fill, BackColor = PageBg };
        subscriptionsTabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Padding = new Point(12, 6)
        };

        TabPage MakeSubTab(string title, Control content)
        {
            var tab = new TabPage(title) { BackColor = PageBg, Padding = new Padding(6) };
            content.Dock = DockStyle.Fill;
            tab.Controls.Add(content);
            return tab;
        }

        subscriptionsTabs.TabPages.Add(MakeSubTab("Subscriptions & Revenue", BuildSubscriptionsIncomePage()));
        subscriptionsTabs.TabPages.Add(MakeSubTab("Platform Terms & Conditions", BuildPlatformTermsPage()));
        subscriptionsTabs.SelectedIndexChanged += async (_, _) => await LoadActiveSubscriptionsTabAsync();

        container.Controls.Add(subscriptionsTabs);
        return container;
    }

    private async Task LoadActiveSubscriptionsTabAsync()
    {
        if (subscriptionsTabs == null) return;
        if (subscriptionsTabs.SelectedIndex == 0)
            await LoadSubscriptionsOverviewAsync();
        else
            await LoadPlatformTermsAsync();
    }

    private Panel BuildPlatformTermsPage()
    {
        var page = new Panel { BackColor = PageBg };

        var banner = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = Color.White, Padding = new Padding(14, 10, 14, 10), Margin = new Padding(0, 0, 0, 8) };
        banner.Paint += DrawCardBorder;
        lblActivePlatformTerms.Dock = DockStyle.Fill;
        lblActivePlatformTerms.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
        lblActivePlatformTerms.ForeColor = NavyHeader;
        lblActivePlatformTerms.TextAlign = ContentAlignment.MiddleLeft;
        lblActivePlatformTerms.Text = "Active Platform Policy: Loading...";
        lblActivePlatformTerms.UseMnemonic = false;
        banner.Controls.Add(lblActivePlatformTerms);

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, BackColor = PageBg, WrapContents = false, Padding = new Padding(0, 6, 0, 4) };
        var btnNew = CreateActionButton("+ New Policy Version", ActiveNavBg, Color.White);
        btnNew.Width = 158;
        btnNew.Click += async (_, _) => await ShowPublishPlatformTermsDialogAsync(null);

        btnActivatePlatformTerms = CreateActionButton("Activate Version", Color.FromArgb(22, 163, 74), Color.White);
        btnActivatePlatformTerms.Width = 132;
        btnActivatePlatformTerms.Click += async (_, _) => await ActivateSelectedPlatformTermsAsync();

        btnClonePlatformTerms = CreateActionButton("Clone Selected", Color.White, RevCareTheme.TextPrimary, true);
        btnClonePlatformTerms.Width = 120;
        btnClonePlatformTerms.Click += async (_, _) => await ShowPublishPlatformTermsDialogAsync(GetSelectedPlatformTerms());

        var btnPrintExport = CreateDropdownActionButton(
            "Print / Export ▾",
            NavyHeader,
            Color.White,
            false,
            ("Print / Preview", () => { PreviewSelectedPlatformTerms(); return Task.CompletedTask; }),
            ("Export as PDF", () => { ExportSelectedPlatformTermsPdf(); return Task.CompletedTask; }));
        btnPrintExport.Width = 132;
        btnPrintPlatformTerms = btnPrintExport;
        btnPdfPlatformTerms = null;

        var btnRefresh = CreateActionButton("Refresh", Color.White, RevCareTheme.TextPrimary, true);
        btnRefresh.Width = 84;
        btnRefresh.Click += async (_, _) => await LoadPlatformTermsAsync();

        bar.Controls.AddRange([btnNew, btnActivatePlatformTerms, btnClonePlatformTerms, btnPrintExport, btnRefresh]);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            BackColor = PageBg,
            SplitterWidth = 8,
            SplitterDistance = 210
        };

        var gridCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        gridCard.Paint += DrawCardBorder;
        var gridHdr = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = NavyHeader, Padding = new Padding(12, 0, 12, 0) };
        gridHdr.Controls.Add(new Label
        {
            Text = "Platform Terms & Conditions Versions",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            UseMnemonic = false
        });
        platformTermsGrid.Dock = DockStyle.Fill;
        platformTermsGrid.ReadOnly = true;
        platformTermsGrid.AllowUserToAddRows = false;
        platformTermsGrid.AllowUserToDeleteRows = false;
        platformTermsGrid.MultiSelect = false;
        platformTermsGrid.RowHeadersVisible = false;
        platformTermsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        platformTermsGrid.BackgroundColor = Color.White;
        platformTermsGrid.BorderStyle = BorderStyle.None;
        platformTermsGrid.EnableHeadersVisualStyles = false;
        platformTermsGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
        platformTermsGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(30, 41, 59);
        platformTermsGrid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        platformTermsGrid.ColumnHeadersHeight = 34;
        platformTermsGrid.RowTemplate.Height = 30;
        platformTermsGrid.SelectionChanged += (_, _) => RenderSelectedPlatformTermsClauses();
        platformTermsGrid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && platformTermsGrid.Columns[e.ColumnIndex].Name == "Status")
            {
                bool active = string.Equals(e.Value?.ToString(), "Active", StringComparison.OrdinalIgnoreCase);
                e.CellStyle!.ForeColor = active ? Color.FromArgb(21, 128, 61) : Color.FromArgb(100, 116, 139);
                e.CellStyle.BackColor = active ? Color.FromArgb(220, 252, 231) : Color.FromArgb(241, 245, 249);
                e.CellStyle.Font = new Font(platformTermsGrid.Font, FontStyle.Bold);
            }
        };
        gridCard.Controls.Add(platformTermsGrid);
        gridCard.Controls.Add(gridHdr);

        var previewCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        previewCard.Paint += DrawCardBorder;
        var previewHdr = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = NavyHeader, Padding = new Padding(12, 0, 12, 0) };
        previewHdr.Controls.Add(new Label
        {
            Text = "Selected Policy Clauses (Full Legal Text)",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            UseMnemonic = false
        });
        platformTermsPreview.Dock = DockStyle.Fill;
        platformTermsPreview.ReadOnly = true;
        platformTermsPreview.BorderStyle = BorderStyle.None;
        platformTermsPreview.BackColor = Color.White;
        platformTermsPreview.ForeColor = RevCareTheme.TextPrimary;
        platformTermsPreview.Font = new Font("Segoe UI", 9.5F);
        platformTermsPreview.Padding = new Padding(16);
        var previewPad = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 12, 16, 12) };
        previewPad.Controls.Add(platformTermsPreview);
        previewCard.Controls.Add(previewPad);
        previewCard.Controls.Add(previewHdr);

        split.Panel1.Controls.Add(gridCard);
        split.Panel2.Controls.Add(previewCard);

        page.Controls.Add(split);
        page.Controls.Add(bar);
        page.Controls.Add(banner);
        return page;
    }

    private JsonObject? GetSelectedPlatformTerms()
    {
        if (platformTermsGrid.CurrentRow != null && platformTermsGrid.CurrentRow.Index >= 0 && platformTermsGrid.CurrentRow.Index < cachedPlatformTerms.Count)
            return cachedPlatformTerms[platformTermsGrid.CurrentRow.Index];
        return cachedPlatformTerms.FirstOrDefault();
    }

    private async Task LoadPlatformTermsAsync()
    {
        try
        {
            var arr = await api.GetMasterPlatformTermsAsync();
            cachedPlatformTerms = arr.OfType<JsonObject>().ToList();

            var active = cachedPlatformTerms.FirstOrDefault(p => p["isActive"]?.GetValue<bool>() == true);
            lblActivePlatformTerms.Text = active != null
                ? $"Active Platform Policy: {active["version"]} — {active["title"]}"
                : "Active Platform Policy: None active";

            platformTermsGrid.DataSource = cachedPlatformTerms.Select(p =>
            {
                int count = (p["clauses"] as JsonArray)?.Count ?? 0;
                bool isAct = p["isActive"]?.GetValue<bool>() == true;
                string pub = p["publishedAtUtc"] != null && DateTime.TryParse(p["publishedAtUtc"]!.ToString(), out var dt)
                    ? dt.ToLocalTime().ToString("yyyy-MM-dd HH:mm")
                    : "Default";
                return new
                {
                    Version = p["version"]?.ToString() ?? "",
                    Title = p["title"]?.ToString() ?? "",
                    Status = isAct ? "Active" : "Archived",
                    Clauses = $"{count} clause(s)",
                    Published = pub,
                    PublishedBy = p["publishedBy"]?.ToString() ?? "System"
                };
            }).ToList();

            if (platformTermsGrid.Columns["Title"] != null)
            {
                platformTermsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
                platformTermsGrid.Columns["Title"]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }
            RenderSelectedPlatformTermsClauses();
        }
        catch (Exception ex)
        {
            lblActivePlatformTerms.Text = "Active Platform Policy: Failed to load (click Refresh)";
            if (!IsDisposed) MessageBox.Show(this, "Failed to load platform terms: " + ex.Message, "Platform Terms", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RenderSelectedPlatformTermsClauses()
    {
        var sel = GetSelectedPlatformTerms();
        bool hasSel = sel != null;
        bool isAct = sel?["isActive"]?.GetValue<bool>() == true;
        if (btnActivatePlatformTerms != null) btnActivatePlatformTerms.Enabled = hasSel && !isAct;
        if (btnClonePlatformTerms != null) btnClonePlatformTerms.Enabled = hasSel;
        if (btnPrintPlatformTerms != null) btnPrintPlatformTerms.Enabled = hasSel;
        if (btnPdfPlatformTerms != null) btnPdfPlatformTerms.Enabled = hasSel;

        platformTermsPreview.Clear();
        if (sel == null)
        {
            platformTermsPreview.Text = "Select a platform terms version above to read its full clauses.";
            return;
        }

        string ver = sel["version"]?.ToString() ?? "";
        string title = sel["title"]?.ToString() ?? "";
        string pubBy = sel["publishedBy"]?.ToString() ?? "System";
        var clauses = (sel["clauses"] as JsonArray)?.Select(x => x?.ToString() ?? "").Where(s => !string.IsNullOrWhiteSpace(s)).ToList() ?? [];

        platformTermsPreview.SelectionFont = new Font("Segoe UI", 11F, FontStyle.Bold);
        platformTermsPreview.SelectionColor = NavyHeader;
        platformTermsPreview.AppendText($"{ver} — {title}  [{(isAct ? "ACTIVE" : "ARCHIVED")}]\r\n");

        platformTermsPreview.SelectionFont = new Font("Segoe UI", 8.5F, FontStyle.Italic);
        platformTermsPreview.SelectionColor = RevCareTheme.TextSecondary;
        platformTermsPreview.AppendText($"Published by {pubBy}  •  {clauses.Count} clause(s)\r\n\r\n");

        for (int i = 0; i < clauses.Count; i++)
        {
            platformTermsPreview.SelectionFont = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            platformTermsPreview.SelectionColor = ActiveNavBg;
            platformTermsPreview.AppendText($"{i + 1}. ");
            platformTermsPreview.SelectionFont = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            platformTermsPreview.SelectionColor = RevCareTheme.TextPrimary;
            platformTermsPreview.AppendText($"{clauses[i]}\r\n\r\n");
        }
        platformTermsPreview.SelectionStart = 0;
        platformTermsPreview.ScrollToCaret();
    }

    private async Task ShowPublishPlatformTermsDialogAsync(JsonObject? cloneFrom)
    {
        string suggestedVer = $"v1.{cachedPlatformTerms.Count}";
        string initialTitle = cloneFrom?["title"]?.ToString() ?? "RevCare SaaS Platform Terms of Service & Subscription Agreement";
        var initialClauses = (cloneFrom?["clauses"] as JsonArray)?.Select(x => x?.ToString() ?? "").Where(s => !string.IsNullOrWhiteSpace(s)).ToList() ?? [];

        using var dlg = new Form
        {
            Text = cloneFrom != null ? $"Clone Platform Terms ({cloneFrom["version"]})" : "Publish New Platform Terms Version",
            ClientSize = new Size(680, 520),
            MinimumSize = new Size(580, 440),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.Sizable,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.25F)
        };

        var header = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = NavyHeader, Padding = new Padding(20, 10, 20, 8) };
        header.Controls.Add(new Label
        {
            Text = cloneFrom != null ? $"Clone Platform Terms from {cloneFrom["version"]}" : "Publish New Platform Terms Version",
            Location = new Point(20, 10),
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
            UseMnemonic = false
        });
        header.Controls.Add(new Label
        {
            Text = "Enter one clause per line. Published versions are immutable and audit-logged.",
            Location = new Point(21, 35),
            AutoSize = true,
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.5F),
            UseMnemonic = false
        });

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(20, 14, 20, 10), BackColor = Color.White };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));

        static Label Lbl(string t) => new() { Text = t, AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = Color.FromArgb(51, 65, 85), UseMnemonic = false };
        var txtVer = new TextBox { Dock = DockStyle.Fill, Text = suggestedVer, PlaceholderText = "e.g., v1.1 or v2.0", Margin = new Padding(0, 6, 0, 6) };
        var txtTitle = new TextBox { Dock = DockStyle.Fill, Text = initialTitle, Margin = new Padding(0, 6, 0, 6) };
        var txtClauses = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Text = string.Join(Environment.NewLine, initialClauses),
            PlaceholderText = "Enter each clause on a new line...",
            Margin = new Padding(0, 6, 0, 6)
        };
        var chkActivate = new CheckBox { Dock = DockStyle.Fill, Checked = true, Text = "Set as Active Platform Terms & Conditions immediately", UseMnemonic = false };

        var clauseLbl = Lbl("Clauses *");
        clauseLbl.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        clauseLbl.Margin = new Padding(0, 10, 0, 0);
        body.Controls.Add(Lbl("Version *"), 0, 0); body.Controls.Add(txtVer, 1, 0);
        body.Controls.Add(Lbl("Policy Title *"), 0, 1); body.Controls.Add(txtTitle, 1, 1);
        body.Controls.Add(clauseLbl, 0, 2); body.Controls.Add(txtClauses, 1, 2);
        body.Controls.Add(chkActivate, 1, 3);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(20, 9, 20, 9) };
        footer.Paint += (_, pe) => { using var pen = new Pen(CardBorder, 1); pe.Graphics.DrawLine(pen, 0, 0, footer.Width, 0); };
        var btnSave = CreateActionButton("Publish Version", ActiveNavBg, Color.White);
        btnSave.Dock = DockStyle.Right;
        btnSave.Width = 140;
        var btnCancel = CreateActionButton("Cancel", Color.White, RevCareTheme.TextPrimary, true);
        btnCancel.Dock = DockStyle.Right;
        btnCancel.Width = 92;
        btnCancel.DialogResult = DialogResult.Cancel;
        var spacer = new Panel { Dock = DockStyle.Right, Width = 8, BackColor = Color.Transparent };
        footer.Controls.AddRange([btnCancel, spacer, btnSave]);

        btnSave.Click += async (_, _) =>
        {
            var lines = txtClauses.Text.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (string.IsNullOrWhiteSpace(txtVer.Text) || string.IsNullOrWhiteSpace(txtTitle.Text) || lines.Length == 0)
            {
                MessageBox.Show(dlg, "Enter a version, policy title, and at least one clause.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            btnSave.Enabled = false;
            try
            {
                await api.SaveMasterPlatformTermsAsync(txtVer.Text.Trim(), txtTitle.Text.Trim(), lines, chkActivate.Checked);
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex)
            {
                btnSave.Enabled = true;
                MessageBox.Show(dlg, ex.Message, "Platform Terms", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        dlg.AcceptButton = btnSave;
        dlg.CancelButton = btnCancel;
        dlg.Controls.Add(body);
        dlg.Controls.Add(footer);
        dlg.Controls.Add(header);

        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            await LoadPlatformTermsAsync();
            await LoadAuditAsync();
            MessageBox.Show(this, "Platform Terms & Conditions version published.", "Published", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private async Task ActivateSelectedPlatformTermsAsync()
    {
        var sel = GetSelectedPlatformTerms();
        string ver = sel?["version"]?.ToString() ?? "";
        if (string.IsNullOrWhiteSpace(ver)) return;
        try
        {
            await api.ActivateMasterPlatformTermsAsync(ver);
            await LoadPlatformTermsAsync();
            await LoadAuditAsync();
            MessageBox.Show(this, $"Platform Terms {ver} is now active.", "Activated", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Platform Terms", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void PreviewSelectedPlatformTerms()
    {
        var sel = GetSelectedPlatformTerms();
        if (sel == null) return;
        string ver = sel["version"]?.ToString() ?? "v1.0";
        string title = sel["title"]?.ToString() ?? "RevCare SaaS Platform Terms & Conditions";
        bool isAct = sel["isActive"]?.GetValue<bool>() == true;
        string pub = sel["publishedAtUtc"] != null && DateTime.TryParse(sel["publishedAtUtc"]!.ToString(), out var dt)
            ? dt.ToLocalTime().ToString("yyyy-MM-dd HH:mm")
            : "Default";
        string pubBy = sel["publishedBy"]?.ToString() ?? "System";
        var clauses = (sel["clauses"] as JsonArray)?.Select(x => x?.ToString() ?? "").Where(s => !string.IsNullOrWhiteSpace(s)).ToList() ?? [];

        string html = ReportTemplateBuilder.BuildTermsPolicyHtml("RevCare SaaS Platform", sel, api.Username ?? "SuperAdmin");
        using var preview = new ReportPreviewDialogForm($"Platform Terms — {ver}", html);
        preview.ShowDialog(this);
    }

    private void ExportSelectedPlatformTermsPdf()
    {
        var sel = GetSelectedPlatformTerms();
        if (sel == null) return;
        string ver = sel["version"]?.ToString() ?? "v1.0";
        string title = sel["title"]?.ToString() ?? "RevCare SaaS Platform Terms & Conditions";
        bool isAct = sel["isActive"]?.GetValue<bool>() == true;
        string pub = sel["publishedAtUtc"] != null && DateTime.TryParse(sel["publishedAtUtc"]!.ToString(), out var dt)
            ? dt.ToLocalTime().ToString("yyyy-MM-dd HH:mm")
            : "Default";
        string pubBy = sel["publishedBy"]?.ToString() ?? "System";
        var clauses = (sel["clauses"] as JsonArray)?.Select(x => x?.ToString() ?? "").Where(s => !string.IsNullOrWhiteSpace(s)).ToList() ?? [];

        using var sfd = new SaveFileDialog
        {
            Title = "Export Platform Terms & Conditions as PDF",
            Filter = "PDF Document (*.pdf)|*.pdf",
            FileName = $"RevCare_Platform_Terms_{ver}_{DateTime.Now:yyyyMMdd}.pdf"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        var rows = clauses.Select((c, idx) => (IReadOnlyList<string>)new[] { $"{idx + 1}", c }).ToList();
        PdfReportExporter.WriteReport(
            sfd.FileName,
            title: $"Platform Terms & Conditions — {ver}",
            subtitle: $"{title}  •  Status: {(isAct ? "ACTIVE" : "ARCHIVED")}  •  Published {pub} by {pubBy}",
            kpis:
            [
                new PdfKpiItem("Version", ver),
                new PdfKpiItem("Status", isAct ? "Active" : "Archived"),
                new PdfKpiItem("Total Clauses", clauses.Count.ToString()),
                new PdfKpiItem("Scope", "All SaaS Tenants")
            ],
            sections:
            [
                new PdfTableSection(
                    Heading: "Terms & Conditions Clauses",
                    Headers: ["#", "Clause Text"],
                    Rows: rows,
                    WeightHints: [0.08, 0.92])
            ],
            footerText: $"RevCare SaaS Platform Governance  •  Exported {DateTime.Now:yyyy-MM-dd HH:mm}");
        MessageBox.Show(this, $"Platform Terms PDF saved:\n{sfd.FileName}", "PDF Exported", MessageBoxButtons.OK, MessageBoxIcon.Information);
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

        var planControls = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 680, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Padding = new Padding(0, 2, 0, 0) };
        topBar.SizeChanged += (_, _) =>
        {
            selectedTenantLabel.Width = Math.Max(140, topBar.ClientSize.Width - planControls.Width - 28);
        };
        var btnRefresh = CreateActionButton("Refresh", Color.White, RevCareTheme.TextPrimary, true);
        var btnSyncDefaults = CreateActionButton("Sync Plan Defaults", Color.White, RevCareTheme.TextPrimary, true);
        btnSyncDefaults.Width = 140;
        var btnApplyPlan = CreateActionButton("Apply Plan", ActiveNavBg, Color.White);
        btnRefresh.Click += async (_, _) => await LoadTenantAccessMatrixAsync();
        btnSyncDefaults.Click += async (_, _) => await SyncTenantPlanDefaultsAsync();
        btnApplyPlan.Click += async (_, _) => await ApplySubscriptionPlanAsync();
        moduleSearchBox.Margin = new Padding(0, 2, 6, 0);
        moduleSearchBox.TextChanged += (_, _) => RenderAccessMatrixCards();
        planControls.Controls.AddRange([btnRefresh, btnSyncDefaults, btnApplyPlan, planSelector, moduleSearchBox]);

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

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, MinimumSize = new Size(0, 48), BackColor = Color.White, Padding = new Padding(10, 8, 10, 8), Margin = new Padding(0, 0, 0, 10) };
        bar.Paint += DrawCardBorder;

        reportScopeCombo.Items.AddRange(["Whole Platform (All Tenants)", "Single Tenant Report"]);
        reportScopeCombo.SelectedIndex = 0;
        reportDaysCombo.Items.AddRange(["Last 30 Days", "Last 60 Days", "Last 90 Days", "Last 6 Months", "All Time", "Custom Range..."]);
        reportDaysCombo.SelectedIndex = 0;

        var btnGen = CreateActionButton("Generate", ActiveNavBg, Color.White);
        btnGen.Width = 92;
        var btnPrint = CreateActionButton("Preview Report", NavyHeader, Color.White);
        btnPrint.Width = 122;
        var btnExportReport = CreateDropdownActionButton(
            "Export ▾",
            Color.FromArgb(185, 28, 28),
            Color.White,
            false,
            ("Preview Report", () => { PreviewCurrentReport(); return Task.CompletedTask; }),
            ("Export as PDF", () => { ExportCurrentReportPdf(); return Task.CompletedTask; }));

        reportScopeCombo.SelectedIndexChanged += async (_, _) =>
        {
            reportTenantCombo.Visible = reportScopeCombo.SelectedIndex == 1;
            if (activePage is "system" or "reports") await LoadReportAsync();
        };
        reportTenantCombo.SelectedIndexChanged += async (_, _) => { if (activePage is "system" or "reports" && reportTenantCombo.Visible) await LoadReportAsync(); };
        reportDaysCombo.SelectedIndexChanged += async (_, _) =>
        {
            bool custom = string.Equals(reportDaysCombo.SelectedItem?.ToString(), "Custom Range...", StringComparison.Ordinal);
            reportFromPicker.Visible = custom;
            reportToPicker.Visible = custom;
            if (activePage is "system" or "reports") await LoadReportAsync();
        };
        btnGen.Click += async (_, _) => await LoadReportAsync();
        btnPrint.Click += (_, _) => PreviewCurrentReport();

        bar.Controls.AddRange([
            new Label { Text = "Scope:", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Margin = new Padding(2, 6, 4, 0) },
            reportScopeCombo,
            reportTenantCombo,
            new Label { Text = "Window:", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Margin = new Padding(8, 6, 4, 0) },
            reportDaysCombo,
            reportFromPicker,
            reportToPicker,
            btnGen,
            btnPrint,
            btnExportReport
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

        var chartsRow = new TableLayoutPanel { Dock = DockStyle.Top, Height = 195, ColumnCount = 3, Margin = new Padding(0, 0, 0, 8) };
        for (int i = 0; i < 3; i++)
        {
            chartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 3F));
            int chartIdx = i;
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1), Margin = new Padding(i == 0 ? 0 : 4, 0, i == 2 ? 0 : 4, 0) };
            card.Paint += DrawCardBorder;

            var hdr = new Panel { Dock = DockStyle.Top, Height = 28, BackColor = NavyHeader, Padding = new Padding(10, 0, 10, 0) };
            var lbl = new Label
            {
                Text = $"Chart {i + 1}",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.75F, FontStyle.Bold)
            };
            hdr.Controls.Add(lbl);
            reportChartTitles[chartIdx] = lbl;

            var canvas = new ChartCanvas();
            canvas.Paint += (_, e) => DrawSuperAdminChart(e.Graphics, canvas.ClientRectangle, reportChartKinds[chartIdx], reportChartData[chartIdx], reportChartIsCurrency[chartIdx], reportChartIsPercent[chartIdx]);
            reportCharts[chartIdx] = canvas;

            card.Controls.Add(canvas);
            card.Controls.Add(hdr);
            chartsRow.Controls.Add(card, i, 0);
        }

        var gridsSplit = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, BackColor = PageBg, SplitterWidth = 6 };
        bool gridsSplitInitialized = false;
        void EnsureReportSplitHeight()
        {
            if (gridsSplitInitialized || gridsSplit.Height < 220) return;
            gridsSplit.Panel1MinSize = 100;
            gridsSplit.Panel2MinSize = 100;
            gridsSplit.SplitterDistance = Math.Clamp(gridsSplit.Height / 2, gridsSplit.Panel1MinSize, gridsSplit.Height - gridsSplit.Panel2MinSize);
            gridsSplitInitialized = true;
        }
        gridsSplit.HandleCreated += (_, _) => EnsureReportSplitHeight();
        gridsSplit.SizeChanged += (_, _) => EnsureReportSplitHeight();
        gridsSplit.Panel1.Controls.Add(WrapInCard(reportPrimaryGrid));
        var bottomPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };
        bottomPanel.Controls.Add(WrapInCard(reportSecondaryGrid));
        bottomPanel.Controls.Add(reportSecondaryHeader);
        gridsSplit.Panel2.Controls.Add(bottomPanel);

        page.Controls.Add(gridsSplit);
        page.Controls.Add(chartsRow);
        page.Controls.Add(kpiRow);
        page.Controls.Add(bar);
        return page;
    }

    private Panel BuildBackupRestorePage()
    {
        var page = new Panel { BackColor = PageBg };

        var backupCard = new Panel { Dock = DockStyle.Top, Height = 150, BackColor = Color.White, Padding = new Padding(1) };
        backupCard.Paint += DrawCardBorder;
        var backupHdr = CreateNavyHeader("Backup & Restore");
        var backupBody = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 12, 14, 10) };
        lblBackupStatus.Location = new Point(14, 14);
        lblBackupResult.Location = new Point(14, 42);
        var btnSyncNow = CreateActionButton("Run Cloud Backup Sync Now", ActiveNavBg, Color.White);
        btnSyncNow.Location = new Point(14, 72);
        btnSyncNow.Width = 220;
        btnSyncNow.Click += async (_, _) => await TriggerBackupSyncAsync(btnSyncNow);
        var btnRefreshBackup = CreateActionButton("Refresh Status", Color.White, RevCareTheme.TextPrimary, true);
        btnRefreshBackup.Location = new Point(244, 72);
        btnRefreshBackup.Width = 130;
        btnRefreshBackup.Click += async (_, _) => await LoadBackupPageAsync();
        backupBody.Controls.AddRange([lblBackupStatus, lblBackupResult, btnSyncNow, btnRefreshBackup]);
        backupCard.Controls.AddRange([backupBody, backupHdr]);

        var historyCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        historyCard.Paint += DrawCardBorder;
        var historyHdr = CreateNavyHeader("Cloud Backup Sync History");
        var historyBody = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
        historyBody.Controls.Add(backupHistoryGrid);
        historyCard.Controls.AddRange([historyBody, historyHdr]);

        var spacer = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = PageBg };

        page.Controls.Add(historyCard);
        page.Controls.Add(spacer);
        page.Controls.Add(backupCard);
        return page;
    }

    private Panel BuildSubscriptionsIncomePage()
    {
        var page = new Panel { BackColor = PageBg };

        var kpiRow = new TableLayoutPanel { Dock = DockStyle.Top, Height = 78, ColumnCount = 4, Margin = new Padding(0, 0, 0, 10) };
        for (int i = 0; i < 4; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        var defs = new (string Title, Color Accent)[]
        {
            ("Monthly Recurring Revenue (MRR)", Color.FromArgb(22, 163, 74)),
            ("Annual Run Rate (ARR)", Color.FromArgb(37, 99, 235)),
            ("Total Collected Income", Color.FromArgb(124, 58, 237)),
            ("Active Paid Subscribers", Color.FromArgb(14, 165, 233))
        };
        for (int i = 0; i < 4; i++)
        {
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(i == 0 ? 0 : 6, 0, i == 3 ? 0 : 6, 0) };
            card.Paint += DrawCardBorder;
            var stripe = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = defs[i].Accent };
            var lblT = new Label { Text = defs[i].Title, Location = new Point(14, 10), AutoSize = true, Font = new Font("Segoe UI", 8.25F, FontStyle.Bold), ForeColor = RevCareTheme.TextSecondary };
            var lblV = new Label { Text = "—", Location = new Point(14, 32), AutoSize = true, Font = new Font("Segoe UI", 14.5F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) };
            subKpiValues[i] = lblV;
            card.Controls.AddRange([lblV, lblT, stripe]);
            kpiRow.Controls.Add(card, i, 0);
        }

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, MinimumSize = new Size(0, 44), Padding = new Padding(0, 4, 0, 6), BackColor = PageBg };
        var btnRecordPay = CreateActionButton("+ Record Payment", ActiveNavBg, Color.White);
        btnRecordPay.Width = 148;
        btnRecordPay.Click += async (_, _) => await RecordSelectedSubscriptionPaymentAsync();

        var btnPlanActions = CreateDropdownActionButton(
            "Plans & Actions ▾",
            NavyHeader,
            Color.White,
            false,
            ("View Plans Catalog", ShowViewPlansDialogAsync),
            ("Edit Plan Price", () => EditPlanPricingAsync()),
            ("Switch Subscriber Plan", SwitchSelectedSubscriberPlanAsync));

        btnIncomeLedger = CreateActionButton("Income Ledger", Color.FromArgb(15, 118, 110), Color.White);
        btnIncomeLedger.Click += async (_, _) => await ShowSubscriptionLedgerDialogAsync();

        var btnSubReports = CreateDropdownActionButton(
            "Reports & Export ▾",
            Color.FromArgb(185, 28, 28),
            Color.White,
            false,
            ("Preview Platform Subscription Report", () => { subReportScopeCombo.SelectedIndex = 0; PreviewSubscriptionReport(); return Task.CompletedTask; }),
            ("Export Platform Report (PDF)", () => { subReportScopeCombo.SelectedIndex = 0; ExportSubscriptionPdf(); return Task.CompletedTask; }),
            ("Preview Selected Tenant Statement", () => { subReportScopeCombo.SelectedIndex = 1; PreviewSubscriptionReport(); return Task.CompletedTask; }),
            ("Export Selected Tenant Statement (PDF)", () => { subReportScopeCombo.SelectedIndex = 1; ExportSubscriptionPdf(); return Task.CompletedTask; }));

        subReportScopeCombo.Items.Clear();
        subReportScopeCombo.Items.AddRange(["Whole Platform (All Subscribers)", "Selected Tenant Statement"]);
        subReportScopeCombo.SelectedIndex = 0;

        var subChartsRow = new TableLayoutPanel { Dock = DockStyle.Top, Height = 336, ColumnCount = 2, RowCount = 2, Margin = new Padding(0, 0, 0, 8), BackColor = PageBg };
        subChartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        subChartsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        subChartsRow.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        subChartsRow.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        subChartsRow.Controls.Add(CreateSuperAdminChartCard("Monthly Collections Trend", SuperAdminChartKind.LineArea, subChartData[0], true, false, out subCharts[0], out subChartTitles[0], new Padding(0, 0, 6, 6)), 0, 0);
        subChartsRow.Controls.Add(CreateSuperAdminChartCard("Monthly Rate (MRR) per Tenant", SuperAdminChartKind.VerticalColumn, subChartData[1], true, false, out subCharts[1], out subChartTitles[1], new Padding(6, 0, 0, 6)), 1, 0);
        subChartsRow.Controls.Add(CreateSuperAdminChartCard("Collected Income Share per Tenant", SuperAdminChartKind.Donut, subChartData[2], true, false, out subCharts[2], out subChartTitles[2], new Padding(0, 2, 6, 8)), 0, 1);
        subChartsRow.Controls.Add(CreateSuperAdminChartCard("Collections by Payment Method", SuperAdminChartKind.Donut, subChartData[3], true, false, out subCharts[3], out subChartTitles[3], new Padding(6, 2, 0, 8)), 1, 1);

        var btnToggleSubCharts = CreateActionButton("Hide Graphs", Color.White, RevCareTheme.TextPrimary, true);
        btnToggleSubCharts.Width = 104;
        btnToggleSubCharts.Click += (_, _) =>
        {
            subChartsRow.Visible = !subChartsRow.Visible;
            btnToggleSubCharts.Text = subChartsRow.Visible ? "Hide Graphs" : "Show Graphs";
        };
        var btnRefresh = CreateActionButton("Refresh", Color.White, RevCareTheme.TextPrimary, true);
        btnRefresh.Width = 84;
        btnRefresh.Click += async (_, _) => await LoadSubscriptionsOverviewAsync();
        subSearchBox.Margin = new Padding(0, 4, 8, 0);
        subSearchBox.Width = 190;
        subSearchBox.TextChanged += (_, _) => RenderSubscribersGrid();
        subSubscribersGrid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex < 0 || e.RowIndex >= filteredSubscribers.Count) return;
            string tid = filteredSubscribers[e.RowIndex]["tenantId"]?.ToString() ?? "";
            await ShowSubscriptionLedgerDialogAsync(tid);
        };
        bar.Controls.AddRange([subSearchBox, btnRecordPay, btnPlanActions, btnIncomeLedger, btnSubReports, btnToggleSubCharts, btnRefresh]);

        subSubscribersGrid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || subSubscribersGrid.Columns[e.ColumnIndex].Name != "Status" || e.CellStyle == null) return;
            string st = e.Value?.ToString() ?? "";
            (e.CellStyle.BackColor, e.CellStyle.ForeColor) = st.Equals("Active", StringComparison.OrdinalIgnoreCase)
                ? (Color.FromArgb(220, 252, 231), Color.FromArgb(22, 101, 52))
                : (Color.FromArgb(254, 226, 226), Color.FromArgb(153, 27, 27));
            e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        };

        var subscribersCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        subscribersCard.Paint += DrawCardBorder;
        var subHdr = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = NavyHeader, Padding = new Padding(12, 0, 12, 0) };
        subHdr.Controls.Add(new Label
        {
            Text = "Active & Provisioned Subscribers (Who Availed)",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.25F, FontStyle.Bold),
            UseMnemonic = false
        });
        subHdr.Controls.Add(new Label
        {
            Text = "Double-click a tenant row to open its Income Ledger",
            Dock = DockStyle.Right,
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.25F),
            UseMnemonic = false
        });
        var subBody = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        subBody.Controls.Add(subSubscribersGrid);
        subscribersCard.Controls.AddRange([subBody, subHdr]);

        page.Controls.Add(subscribersCard);
        page.Controls.Add(subChartsRow);
        page.Controls.Add(bar);
        page.Controls.Add(kpiRow);
        return page;
    }

    private Panel BuildSystemConfigPage()
    {
        var page = new Panel { BackColor = PageBg };

        var cfgCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        cfgCard.Paint += DrawCardBorder;
        var cfgHdr = CreateNavyHeader("Configure System");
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
        return page;
    }

    private Panel BuildAuditPage()
    {
        var page = new Panel { BackColor = PageBg };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 6, 0, 8), BackColor = PageBg };
        var btnRefresh = CreateActionButton("Refresh Audit Log", Color.White, RevCareTheme.TextPrimary, true);
        auditTenantFilter.SelectedIndexChanged += async (_, _) => { if (activePage == "system") await LoadAuditAsync(); };
        auditSearchBox.Margin = new Padding(6, 2, 6, 0);
        auditSearchBox.TextChanged += (_, _) => ApplyAuditFilter();
        btnRefresh.Click += async (_, _) => await LoadAuditAsync();
        bar.Controls.AddRange([
            new Label { Text = "Filter by Tenant:", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Margin = new Padding(0, 6, 6, 0) },
            auditTenantFilter,
            auditSearchBox,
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
            ApplyTenantFilter();

            tenantKpiValues[0].Text = list.Count.ToString();
            tenantKpiValues[1].Text = list.Count(t => t.Status == "Ready" && t.IsActive).ToString();
            tenantKpiValues[2].Text = list.Count(t => t.Status == "Provisioning").ToString();
            tenantKpiValues[3].Text = list.Count(t => t.Status == "Suspended" || !t.IsActive).ToString();

            tenantChartData[0].Clear();
            tenantChartData[0].Add(new ChartBarItem("Ready", list.Count(t => t.Status == "Ready" && t.IsActive), Color.FromArgb(22, 163, 74)));
            tenantChartData[0].Add(new ChartBarItem("Provisioning", list.Count(t => t.Status == "Provisioning"), Color.FromArgb(217, 119, 6)));
            tenantChartData[0].Add(new ChartBarItem("Suspended", list.Count(t => t.Status == "Suspended" || !t.IsActive), Color.FromArgb(220, 38, 38)));

            tenantChartData[1].Clear();
            var planColors = new[] { Color.FromArgb(37, 99, 235), Color.FromArgb(15, 118, 110), Color.FromArgb(124, 58, 237), Color.FromArgb(14, 165, 233) };
            int pColorIdx = 0;
            foreach (var grp in list.GroupBy(t => string.IsNullOrWhiteSpace(t.PlanId) ? "Unassigned" : t.PlanId).OrderBy(g => g.Key))
            {
                tenantChartData[1].Add(new ChartBarItem(grp.Key, grp.Count(), planColors[pColorIdx++ % planColors.Length]));
            }
            foreach (var c in tenantCharts) c?.Invalidate();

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

            cachedAccessTenantId = item.TenantId;
            cachedAccessModules = modules;
            cachedAccessFeatures = features;
            RenderAccessMatrixCards();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, "Failed to load access matrix: " + ex.Message, "Platform Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RenderAccessMatrixCards()
    {
        if (IsDisposed || string.IsNullOrWhiteSpace(cachedAccessTenantId)) return;
        string q = moduleSearchBox.Text.Trim();
        Point prevScroll = new(-accessMatrixFlow.AutoScrollPosition.X, -accessMatrixFlow.AutoScrollPosition.Y);
        accessMatrixFlow.SuspendLayout();
        accessMatrixFlow.Controls.Clear();
        int cardWidth = Math.Max(460, accessMatrixFlow.ClientSize.Width - 22);

        foreach (var mod in cachedAccessModules)
        {
            var childFeatures = cachedAccessFeatures
                .Where(f => string.Equals(f.ModuleId, mod.ModuleId, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (!string.IsNullOrWhiteSpace(q))
            {
                bool modMatch = mod.DisplayName.Contains(q, StringComparison.OrdinalIgnoreCase)
                             || mod.ModuleId.Contains(q, StringComparison.OrdinalIgnoreCase)
                             || mod.Description.Contains(q, StringComparison.OrdinalIgnoreCase);
                if (!modMatch)
                {
                    childFeatures = childFeatures
                        .Where(f => f.DisplayName.Contains(q, StringComparison.OrdinalIgnoreCase)
                                 || f.FeatureKey.Contains(q, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    if (childFeatures.Count == 0) continue;
                }
            }
            accessMatrixFlow.Controls.Add(CreateModuleToggleCard(cachedAccessTenantId, mod, childFeatures, cardWidth));
        }
        accessMatrixFlow.ResumeLayout();
        accessMatrixFlow.AutoScrollPosition = prevScroll;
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
            UseMnemonic = false,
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
            UseMnemonic = false,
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
            if (!modSwitch.Enabled) return;
            bool target = !modSwitch.Checked;
            using var prompt = new EntitlementReasonPromptForm(mod.DisplayName, target);
            if (prompt.ShowDialog(this) != DialogResult.OK) return;
            modSwitch.Enabled = false;
            UseWaitCursor = true;
            try
            {
                await api.UpdateTenantModuleAsync(tenantId, mod.ModuleId, target, prompt.Reason);
                modSwitch.Checked = target;
                modSwitch.Invalidate();
                await LoadTenantAccessMatrixAsync();
                await LoadAuditAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Entitlement Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                UseWaitCursor = false;
                if (!modSwitch.IsDisposed) modSwitch.Enabled = mod.IsImplemented;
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
                UseMnemonic = false,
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

    private async Task SyncTenantPlanDefaultsAsync()
    {
        if (tenantPickerForModules.SelectedItem is not TenantPickerItem tenantItem) return;
        var confirm = MessageBox.Show(this,
            $"Reset module entitlements for {tenantItem.DisplayName} back to its current subscription plan defaults?",
            "Sync Plan Defaults", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;

        try
        {
            await api.SyncTenantPlanDefaultsAsync(tenantItem.TenantId);
            MessageBox.Show(this, $"Module entitlements for {tenantItem.DisplayName} synced to plan defaults.", "Plan Synced", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await LoadTenantAccessMatrixAsync();
            await LoadAuditAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Sync failed: " + ex.Message, "Sync Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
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
        bool isCustom = string.Equals(reportDaysCombo.SelectedItem?.ToString(), "Custom Range...", StringComparison.Ordinal);
        DateTime? fromUtc = isCustom ? reportFromPicker.Value.Date.ToUniversalTime() : null;
        DateTime? toUtc = isCustom ? reportToPicker.Value.Date.AddDays(1).AddSeconds(-1).ToUniversalTime() : null;
        if (isCustom && toUtc <= fromUtc) toUtc = fromUtc!.Value.AddDays(1);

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
                var rep = await api.GetMasterSummaryReportAsync(days, fromUtc, toUtc);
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

                var tenantList = (rep["tenantSummaries"] as JsonArray)?.OfType<JsonObject>().ToList() ?? [];
                var barColors = new[] { Color.FromArgb(37, 99, 235), Color.FromArgb(14, 165, 233), Color.FromArgb(22, 163, 74), Color.FromArgb(124, 58, 237), Color.FromArgb(217, 119, 6) };

                reportChartTitles[0].Text = "Net Collections by Tenant (₱)";
                reportChartKinds[0] = SuperAdminChartKind.VerticalColumn;
                reportChartIsCurrency[0] = true;
                reportChartIsPercent[0] = false;
                reportChartData[0] = tenantList.Select((r, idx) => new ChartBarItem(
                    r["tenantId"]?.ToString() ?? "Tenant",
                    (double)(r["netCollections"]?.GetValue<decimal>() ?? 0m),
                    barColors[idx % barColors.Length])).ToList();

                reportChartTitles[1].Text = "Job Orders Share by Tenant";
                reportChartKinds[1] = SuperAdminChartKind.Donut;
                reportChartIsCurrency[1] = false;
                reportChartIsPercent[1] = false;
                reportChartData[1] = tenantList.Select((r, idx) => new ChartBarItem(
                    $"{r["tenantId"]}",
                    r["jobOrderCount"]?.GetValue<int>() ?? 0,
                    barColors[(idx + 1) % barColors.Length])).ToList();

                reportChartTitles[2].Text = "Top Module Adoption (%)";
                reportChartKinds[2] = SuperAdminChartKind.HorizontalBar;
                reportChartIsCurrency[2] = false;
                reportChartIsPercent[2] = true;
                reportChartData[2] = ((rep["moduleAdoption"] as JsonArray)?.OfType<JsonObject>() ?? [])
                    .Where(m => m["isImplemented"]?.GetValue<bool>() ?? false)
                    .OrderByDescending(m => m["adoptionPct"]?.GetValue<double>() ?? 0.0)
                    .Take(5)
                    .Select((m, idx) => new ChartBarItem(
                        m["displayName"]?.ToString() ?? "",
                        m["adoptionPct"]?.GetValue<double>() ?? 0.0,
                        barColors[(idx + 2) % barColors.Length])).ToList();

                foreach (var c in reportCharts) c?.Invalidate();
            }
            else if (reportTenantCombo.SelectedItem is TenantPickerItem tItem)
            {
                var rep = await api.GetMasterTenantReportAsync(tItem.TenantId, days, fromUtc, toUtc);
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

                int totalJobs = tel?["jobOrderCount"]?.GetValue<int>() ?? 0;
                int doneJobs = tel?["completedJobCount"]?.GetValue<int>() ?? 0;
                int totalInq = tel?["inquiryCount"]?.GetValue<int>() ?? 0;
                int convInq = tel?["convertedInquiryCount"]?.GetValue<int>() ?? 0;
                int totalCust = tel?["customerCount"]?.GetValue<int>() ?? 0;

                reportChartTitles[0].Text = $"Workload Funnel — {tItem.DisplayName}";
                reportChartKinds[0] = SuperAdminChartKind.Funnel;
                reportChartIsCurrency[0] = false;
                reportChartIsPercent[0] = false;
                reportChartData[0] = [
                    new ChartBarItem("Customers", totalCust, Color.FromArgb(37, 99, 235)),
                    new ChartBarItem("Inquiries", totalInq, Color.FromArgb(14, 165, 233)),
                    new ChartBarItem("Converted", convInq, Color.FromArgb(124, 58, 237)),
                    new ChartBarItem("Job Orders", totalJobs, Color.FromArgb(217, 119, 6)),
                    new ChartBarItem("Completed", doneJobs, Color.FromArgb(22, 163, 74))
                ];

                decimal netCol = tel?["netCollections"]?.GetValue<decimal>() ?? 0m;
                decimal refunds = tel?["refundsIssued"]?.GetValue<decimal>() ?? 0m;
                reportChartTitles[1].Text = "Collections vs Refunds (₱)";
                reportChartKinds[1] = SuperAdminChartKind.VerticalColumn;
                reportChartIsCurrency[1] = true;
                reportChartIsPercent[1] = false;
                reportChartData[1] = [
                    new ChartBarItem("Net Collections", (double)netCol, Color.FromArgb(22, 163, 74)),
                    new ChartBarItem("Refunds Issued", (double)refunds, Color.FromArgb(220, 38, 38))
                ];

                var mods = (rep["moduleStatus"] as JsonArray)?.OfType<JsonObject>().ToList() ?? [];
                var feats = (rep["featureStatus"] as JsonArray)?.OfType<JsonObject>().ToList() ?? [];
                double modPct = mods.Count > 0 ? Math.Round(mods.Count(m => m["isEnabled"]?.GetValue<bool>() ?? false) * 100.0 / mods.Count, 1) : 0.0;
                double featPct = feats.Count > 0 ? Math.Round(feats.Count(f => f["isEnabled"]?.GetValue<bool>() ?? true) * 100.0 / feats.Count, 1) : 0.0;
                double compPct = tel?["completionRatePct"]?.GetValue<double>() ?? 0.0;
                double csatPct = tel?["csatPct"]?.GetValue<double>() ?? 0.0;

                reportChartTitles[2].Text = "Quality & Entitlement Health (%)";
                reportChartKinds[2] = SuperAdminChartKind.RadialGauges;
                reportChartIsCurrency[2] = false;
                reportChartIsPercent[2] = true;
                reportChartData[2] = [
                    new ChartBarItem("Completion Rate", compPct, Color.FromArgb(37, 99, 235)),
                    new ChartBarItem("CSAT Score", csatPct, Color.FromArgb(22, 163, 74)),
                    new ChartBarItem("Modules Enabled", modPct, Color.FromArgb(124, 58, 237)),
                    new ChartBarItem("Buttons Active", featPct, Color.FromArgb(14, 165, 233))
                ];

                foreach (var c in reportCharts) c?.Invalidate();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Failed to generate report: " + ex.Message, "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void PreviewCurrentReport()
    {
        if (lastReportPayload == null)
        {
            MessageBox.Show(this, "Generate a report first before previewing.", "Report Preview", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        bool isWholePlatform = reportScopeCombo.SelectedIndex == 0;
        string title = isWholePlatform
            ? "SuperAdmin Platform Summary Report"
            : $"Tenant Report — {lastReportPayload["tenant"]?["displayName"]?.ToString() ?? "Tenant"}";
        string html = isWholePlatform
            ? ReportTemplateBuilder.BuildPlatformSummaryReportHtml(lastReportPayload, api.Username)
            : ReportTemplateBuilder.BuildSingleTenantAdminReportHtml(lastReportPayload, api.Username);
        using var preview = new ReportPreviewDialogForm(title, html);
        preview.ShowDialog(this);
    }

    private void ExportCurrentReportPdf()
    {
        if (lastReportPayload == null)
        {
            MessageBox.Show(this, "Generate a report first before exporting to PDF.", "PDF Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        bool isWholePlatform = reportScopeCombo.SelectedIndex == 0;
        string tenantSlug = isWholePlatform
            ? "Platform"
            : (lastReportPayload["tenant"]?["tenantId"]?.ToString() ?? "Tenant");

        using var sfd = new SaveFileDialog
        {
            Filter = "PDF Files (*.pdf)|*.pdf",
            FileName = $"RevCare_AdminReport_{tenantSlug}_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        WritePlatformOrTenantReportPdf(lastReportPayload, isWholePlatform, sfd.FileName, api.Username);
        MessageBox.Show(this, $"PDF report saved to:\n{sfd.FileName}", "PDF Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    internal static void WritePlatformOrTenantReportPdf(JsonObject payload, bool isWholePlatform, string filePath, string generatedBy)
    {
        string rangeLabel = payload["rangeLabel"]?.ToString() ?? "Last 30 Days";
        string generatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

        if (isWholePlatform)
        {
            var totals = payload["platformTotals"]?.AsObject();
            var kpis = new List<PdfKpiItem>
            {
                new("Tenants", $"{totals?["totalTenants"]} ({totals?["readyTenants"]} Ready)"),
                new("Reachable DBs", totals?["reachableDatabases"]?.ToString() ?? "0"),
                new("Active Staff", totals?["totalActiveStaff"]?.ToString() ?? "0"),
                new("Job Orders", totals?["totalJobOrders"]?.ToString() ?? "0"),
                new("Net Collections", $"PHP {totals?["totalNetCollections"]?.GetValue<decimal>() ?? 0m:N2}"),
                new("Avg CSAT", $"{totals?["averageCsatPct"]}%")
            };

            var tenantRows = ((payload["tenantSummaries"] as JsonArray)?.OfType<JsonObject>() ?? [])
                .Select(r => (IReadOnlyList<string>)[
                    r["displayName"]?.ToString() ?? "",
                    r["tenantId"]?.ToString() ?? "",
                    r["planId"]?.ToString() ?? "",
                    r["status"]?.ToString() ?? "",
                    (r["dbReachable"]?.GetValue<bool>() ?? false) ? "Connected" : "Offline",
                    r["activeStaffCount"]?.ToString() ?? "0",
                    r["customerCount"]?.ToString() ?? "0",
                    r["jobOrderCount"]?.ToString() ?? "0",
                    $"{r["completionRatePct"]}%",
                    $"PHP {r["netCollections"]?.GetValue<decimal>() ?? 0m:N2}",
                    $"{r["csatPct"]}%",
                    r["openComplaints"]?.ToString() ?? "0"
                ]).ToList();

            var moduleRows = ((payload["moduleAdoption"] as JsonArray)?.OfType<JsonObject>() ?? [])
                .Select(m => (IReadOnlyList<string>)[
                    m["displayName"]?.ToString() ?? "",
                    (m["isImplemented"]?.GetValue<bool>() ?? false) ? "Yes" : "Coming Soon",
                    $"{m["enabledTenants"]} / {m["totalTenants"]}",
                    $"{m["adoptionPct"]}%"
                ]).ToList();

            var sections = new List<PdfTableSection>
            {
                new("1. Per-Tenant Comparison",
                    ["Tenant", "ID", "Plan", "Status", "DB Health", "Staff", "Customers", "Jobs", "Completion", "Net Collections", "CSAT", "Complaints"],
                    tenantRows,
                    [1.6, 0.9, 0.7, 0.8, 1.0, 0.6, 0.8, 0.6, 0.9, 1.4, 0.7, 0.8]),
                new("2. Module Adoption Across Tenants",
                    ["Module", "Implemented", "Enabled Tenants", "Adoption %"],
                    moduleRows,
                    [2.4, 1.0, 1.2, 0.9])
            };

            PdfReportExporter.WriteReport(
                filePath,
                "RevCare Auto Hub CRM - Platform-Wide Summary Report",
                $"Scope: Whole Platform | Period: {rangeLabel} | Generated by: {generatedBy} | {generatedAt}",
                kpis,
                sections,
                "SuperAdmin Platform Governance Report | RevCare Auto Hub CRM");
            return;
        }

        var t = payload["tenant"]?.AsObject();
        var tel = payload["telemetry"]?.AsObject();
        string tenantName = t?["displayName"]?.ToString() ?? "Tenant";
        string tenantId = t?["tenantId"]?.ToString() ?? "";

        var tKpis = new List<PdfKpiItem>
        {
            new("DB Health", (tel?["dbReachable"]?.GetValue<bool>() ?? false) ? "Connected" : "Offline"),
            new("Active Staff", tel?["activeStaffCount"]?.ToString() ?? "0"),
            new("Customers", tel?["customerCount"]?.ToString() ?? "0"),
            new("Job Orders", $"{tel?["jobOrderCount"]} ({tel?["completionRatePct"]}%)"),
            new("Net Collections", $"PHP {tel?["netCollections"]?.GetValue<decimal>() ?? 0m:N2}"),
            new("CSAT / Complaints", $"{tel?["csatPct"]}% / {tel?["openComplaints"] ?? 0}")
        };

        var roleRows = ((payload["roleBreakdown"] as JsonArray)?.OfType<JsonObject>() ?? [])
            .Select(r => (IReadOnlyList<string>)[r["role"]?.ToString() ?? "", r["count"]?.ToString() ?? "0"]).ToList();

        var modRows = ((payload["moduleStatus"] as JsonArray)?.OfType<JsonObject>() ?? [])
            .Select(m => (IReadOnlyList<string>)[
                m["displayName"]?.ToString() ?? "",
                (m["isEnabled"]?.GetValue<bool>() ?? false) ? "Enabled" : "Disabled",
                m["updatedBy"]?.ToString() ?? "",
                m["reason"]?.ToString() ?? ""
            ]).ToList();

        var featRows = ((payload["featureStatus"] as JsonArray)?.OfType<JsonObject>() ?? [])
            .Select(f => (IReadOnlyList<string>)[
                f["displayName"]?.ToString() ?? "",
                f["moduleId"]?.ToString() ?? "",
                (f["isEnabled"]?.GetValue<bool>() ?? true) ? "ON" : "OFF",
                (f["moduleEnabled"]?.GetValue<bool>() ?? false) ? "Yes" : "No",
                f["reason"]?.ToString() ?? ""
            ]).ToList();

        var tenantSections = new List<PdfTableSection>
        {
            new("1. Staff Distribution by Role", ["Role", "Active Accounts"], roleRows, [2.5, 1.0]),
            new("2. Module Access Matrix", ["Module", "Status", "Last Updated By", "Reason"], modRows, [1.8, 0.9, 1.2, 2.2]),
            new("3. Button / Feature Access Matrix", ["Feature / Button", "Module", "Button State", "Module Active", "Reason"], featRows, [1.8, 1.1, 0.9, 0.9, 2.0])
        };

        PdfReportExporter.WriteReport(
            filePath,
            $"RevCare Per-Tenant Governance Report - {tenantName} ({tenantId})",
            $"Plan: {t?["currentPlanId"]} | Status: {t?["status"]} | Period: {rangeLabel} | Generated by: {generatedBy} | {generatedAt}",
            tKpis,
            tenantSections,
            $"SuperAdmin Per-Tenant Report ({tenantId}) | RevCare Auto Hub CRM");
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
            if (IsDisposed || Disposing || !IsHandleCreated) return;
            MessageBox.Show(this, "Platform system settings saved.", "System Config", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await LoadSystemConfigAsync();
            await LoadAuditAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !Disposing && IsHandleCreated)
                MessageBox.Show(this, "Save failed: " + ex.Message, "System Config", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task TriggerBackupSyncAsync(Button btnSyncNow)
    {
        if (IsDisposed || Disposing) return;
        string prevText = btnSyncNow.Text;
        UseWaitCursor = true;
        btnSyncNow.Enabled = false;
        btnSyncNow.Text = "Syncing to Cloud...";
        try
        {
            var res = await api.TriggerBackupSyncAsync();
            if (IsDisposed || Disposing || !IsHandleCreated) return;
            var synced = res?["synced"] as JsonArray;
            lblBackupResult.Text = synced != null ? "Last sync: " + string.Join(" | ", synced.Select(x => x?.ToString())) : "Sync completed.";
            MessageBox.Show(this, lblBackupResult.Text, "Cloud Backup Sync", MessageBoxButtons.OK, MessageBoxIcon.Information);
            if (!IsDisposed && !Disposing)
            {
                await LoadBackupPageAsync();
                await LoadAuditAsync();
            }
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !Disposing && IsHandleCreated)
                MessageBox.Show(this, ex.Message, "Backup Sync", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            if (!IsDisposed && !Disposing)
            {
                UseWaitCursor = false;
                if (!btnSyncNow.IsDisposed)
                {
                    btnSyncNow.Enabled = true;
                    btnSyncNow.Text = prevText;
                }
            }
        }
    }

    private async Task ShowRegisterTenantDialog()
    {
        JsonObject? defaults = null;
        JsonArray? plans = null;
        try
        {
            var defTask = api.GetNextTenantDefaultsAsync();
            var planTask = api.GetMasterPlansAsync();
            await Task.WhenAll(defTask, planTask);
            defaults = await defTask;
            plans = await planTask;
        }
        catch { }

        using var dlg = new RegisterTenantDialogForm(defaults, plans);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var res = await api.OnboardMasterTenantAsync(
                dlg.DisplayName,
                dlg.SelectedPlanId,
                dlg.SelectedBillingCycle,
                dlg.OwnerFirstName,
                dlg.OwnerLastName,
                dlg.OwnerUsername,
                dlg.OwnerPassword,
                dlg.TenantId,
                dlg.CompanyCode,
                dlg.ConnectionKey,
                dlg.DatabaseName,
                dlg.AutoProvisionDatabase,
                dlg.RecordInitialPayment);

            string createdId = res?["tenantId"]?.ToString() ?? dlg.TenantId;
            string summary = res?["provisioningSummary"]?.ToString() ?? res?["status"]?.ToString() ?? "Ready";
            MessageBox.Show(
                this,
                $"Tenant '{dlg.DisplayName}' ({createdId}) onboarded!\n" +
                $"Plan: {dlg.SelectedPlanId} ({dlg.SelectedBillingCycle})\n" +
                $"Owner Login: {dlg.OwnerUsername}\n" +
                $"Database Status: {summary}",
                "Tenant Onboarded",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            await LoadTenantsAsync();
            await LoadSubscriptionsOverviewAsync();
            await LoadAuditAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Tenant onboarding failed: " + ex.Message, "Platform Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            var res = await api.ProvisionMasterTenantOwnerAsync(
                row.TenantId,
                dlg.Username,
                dlg.Password,
                dlg.OwnerDisplayName,
                dlg.FirstName,
                dlg.LastName);
            string profileStatus = res?["profileProvisioningStatus"]?.GetValue<string>() ?? "Synced";
            string reason = res?["provisioningFailureReason"]?.GetValue<string>() ?? "";
            MessageBox.Show(this, $"Owner '{dlg.Username}' ({dlg.OwnerDisplayName}) provisioned (Profile: {profileStatus}).\n{reason}", "Owner Provisioned", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Owner provisioning failed: " + ex.Message, "Platform Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ApplyTenantFilter()
    {
        string q = tenantSearchBox.Text.Trim();
        var rows = string.IsNullOrWhiteSpace(q)
            ? cachedTenants
            : cachedTenants.Where(t =>
                t.TenantId.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                t.DisplayName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                t.PlanId.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                t.Status.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        tenantsGrid.DataSource = rows.ToList();
        GridMetadataColumns.Hide(tenantsGrid);
    }

    private async Task LoadSubscriptionsOverviewAsync()
    {
        try
        {
            var ov = await api.GetMasterSubscriptionOverviewAsync();
            if (ov == null || IsDisposed) return;
            lastSubscriptionsOverview = ov;

            var kpis = ov["kpis"] as JsonObject;
            subKpiValues[0].Text = RevCareTheme.FormatPeso((kpis?["mrr"]?.GetValue<decimal>() ?? 0m).ToString("0.00"), "₱0.00");
            subKpiValues[1].Text = RevCareTheme.FormatPeso((kpis?["arr"]?.GetValue<decimal>() ?? 0m).ToString("0.00"), "₱0.00");
            subKpiValues[2].Text = RevCareTheme.FormatPeso((kpis?["totalCollectedIncome"]?.GetValue<decimal>() ?? 0m).ToString("0.00"), "₱0.00");
            subKpiValues[3].Text = $"{kpis?["activeSubscribers"] ?? 0} / {kpis?["totalTenants"] ?? 0}";

            cachedSubscribers = (ov["subscribers"] as JsonArray)?.OfType<JsonObject>().ToList() ?? new();
            cachedSubPayments = (ov["payments"] as JsonArray)?.OfType<JsonObject>().ToList() ?? new();
            RenderSubscribersGrid();

            var payRows = cachedSubPayments.Select(p => new
            {
                RefNo = p["referenceNo"]?.ToString() ?? "",
                Subscriber = p["tenantName"]?.ToString() ?? p["tenantId"]?.ToString() ?? "",
                Plan = p["planId"]?.ToString() ?? "",
                Cycle = p["billingCycle"]?.ToString() ?? "",
                AmountPaid = RevCareTheme.FormatPeso((p["amountPaid"]?.GetValue<decimal>() ?? 0m).ToString("0.00"), "₱0.00"),
                Method = p["paymentMethod"]?.ToString() ?? "",
                PaidDate = p["paidAtUtc"] != null ? DateTime.Parse(p["paidAtUtc"]!.ToString()).ToLocalTime().ToString("g") : "",
                RecordedBy = p["recordedBy"]?.ToString() ?? ""
            }).ToList();
            subPaymentsGrid.DataSource = payRows;

            cachedPlanBreakdowns = (ov["planBreakdown"] as JsonArray)?.OfType<JsonObject>().ToList() ?? new();
            var planRows = cachedPlanBreakdowns.Select(p => new
            {
                Plan = p["planId"]?.ToString() ?? "",
                MonthlyPrice = RevCareTheme.FormatPeso((p["monthlyPrice"]?.GetValue<decimal>() ?? 0m).ToString("0.00"), "₱0.00"),
                Subscribers = p["subscriberCount"]?.GetValue<int>() ?? 0,
                MRR = RevCareTheme.FormatPeso((p["monthlyRevenue"]?.GetValue<decimal>() ?? 0m).ToString("0.00"), "₱0.00"),
                Collected = RevCareTheme.FormatPeso((p["collectedTotal"]?.GetValue<decimal>() ?? 0m).ToString("0.00"), "₱0.00")
            }).ToList();
            subPlanBreakdownGrid.DataSource = planRows;

            var tenantPalette = new[]
            {
                Color.FromArgb(37, 99, 235),
                Color.FromArgb(15, 118, 110),
                Color.FromArgb(124, 58, 237),
                Color.FromArgb(14, 165, 233),
                Color.FromArgb(217, 119, 6),
                Color.FromArgb(22, 163, 74)
            };
            subChartData[0].Clear();
            subChartData[1].Clear();
            subChartData[2].Clear();
            subChartData[3].Clear();

            // Graph 1: Monthly Subscription Collections Trend
            var monthlyGroups = cachedSubPayments
                .Select(p =>
                {
                    DateTime dt = DateTime.TryParse(p["paidAtUtc"]?.ToString(), out var parsed)
                        ? parsed.ToLocalTime()
                        : DateTime.Today;
                    decimal amt = p["amountPaid"]?.GetValue<decimal>() ?? 0m;
                    return (MonthKey: new DateTime(dt.Year, dt.Month, 1), Amount: amt);
                })
                .GroupBy(x => x.MonthKey)
                .OrderBy(g => g.Key)
                .TakeLast(6)
                .ToList();
            foreach (var mg in monthlyGroups)
                subChartData[0].Add(new ChartBarItem(mg.Key.ToString("MMM yyyy"), (double)mg.Sum(x => x.Amount), Color.FromArgb(37, 99, 235)));

            // Graph 2: Monthly Rate (MRR) per Tenant
            var orderedByMrr = cachedSubscribers
                .OrderByDescending(x => x["monthlyRate"]?.GetValue<decimal>() ?? 0m)
                .ThenBy(x => x["tenantId"]?.ToString())
                .Take(6)
                .ToList();
            for (int i = 0; i < orderedByMrr.Count; i++)
            {
                var s = orderedByMrr[i];
                string shortLabel = FormatTenantChartLabel(s);
                double mrr = (double)(s["monthlyRate"]?.GetValue<decimal>() ?? 0m);
                subChartData[1].Add(new ChartBarItem(shortLabel, mrr, tenantPalette[i % tenantPalette.Length]));
            }

            // Graph 3: Collected Income Share per Tenant
            var orderedByPaid = cachedSubscribers
                .OrderByDescending(x => x["totalPaid"]?.GetValue<decimal>() ?? 0m)
                .ThenBy(x => x["tenantId"]?.ToString())
                .Take(6)
                .ToList();
            for (int i = 0; i < orderedByPaid.Count; i++)
            {
                var s = orderedByPaid[i];
                string shortLabel = FormatTenantChartLabel(s);
                double paid = (double)(s["totalPaid"]?.GetValue<decimal>() ?? 0m);
                subChartData[2].Add(new ChartBarItem(shortLabel, paid, tenantPalette[i % tenantPalette.Length]));
            }

            // Graph 4: Collections by Payment Method
            Color[] methodPalette =
            {
                Color.FromArgb(15, 118, 110),
                Color.FromArgb(37, 99, 235),
                Color.FromArgb(124, 58, 237),
                Color.FromArgb(217, 119, 6),
                Color.FromArgb(14, 165, 233)
            };
            var methodGroups = cachedSubPayments
                .GroupBy(p => string.IsNullOrWhiteSpace(p["paymentMethod"]?.ToString()) ? "Other" : p["paymentMethod"]!.ToString().Trim())
                .Select(g => (Method: g.Key, Total: g.Sum(x => x["amountPaid"]?.GetValue<decimal>() ?? 0m)))
                .Where(x => x.Total > 0m)
                .OrderByDescending(x => x.Total)
                .ToList();
            for (int i = 0; i < methodGroups.Count; i++)
                subChartData[3].Add(new ChartBarItem(methodGroups[i].Method, (double)methodGroups[i].Total, methodPalette[i % methodPalette.Length]));

            for (int i = 0; i < subCharts.Length; i++)
                subCharts[i]?.Invalidate();
            if (btnIncomeLedger != null)
                btnIncomeLedger.Text = $"Income Ledger ({cachedSubPayments.Count})";
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, "Failed to load subscription overview: " + ex.Message, "Subscriptions & Income", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RenderSubscribersGrid()
    {
        string q = subSearchBox.Text.Trim();
        filteredSubscribers = string.IsNullOrWhiteSpace(q)
            ? cachedSubscribers
            : cachedSubscribers.Where(s =>
                (s["tenantId"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase) ||
                (s["displayName"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase) ||
                (s["planId"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase) ||
                (s["planName"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase) ||
                (s["subscriptionStatus"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

        subSubscribersGrid.DataSource = filteredSubscribers.Select(s => new
        {
            TenantId = s["tenantId"]?.ToString() ?? "",
            Subscriber = s["displayName"]?.ToString() ?? "",
            Code = s["companyCode"]?.ToString() ?? "",
            Plan = $"{s["planId"]} — {s["planName"]}",
            Cycle = s["billingCycle"]?.ToString() ?? "Monthly",
            MonthlyRate = RevCareTheme.FormatPeso((s["monthlyRate"]?.GetValue<decimal>() ?? 0m).ToString("0.00"), "₱0.00"),
            Status = s["subscriptionStatus"]?.ToString() ?? "",
            StartDate = s["startDateUtc"] != null ? DateTime.Parse(s["startDateUtc"]!.ToString()).ToLocalTime().ToString("yyyy-MM-dd") : "",
            RenewalDate = s["endDateUtc"] != null ? DateTime.Parse(s["endDateUtc"]!.ToString()).ToLocalTime().ToString("yyyy-MM-dd") : "Auto-Monthly",
            TotalPaid = RevCareTheme.FormatPeso((s["totalPaid"]?.GetValue<decimal>() ?? 0m).ToString("0.00"), "₱0.00")
        }).ToList();
    }

    private static string FormatTenantChartLabel(JsonObject sub)
    {
        string display = sub["displayName"]?.ToString() ?? "";
        string tid = sub["tenantId"]?.ToString() ?? "tenant";
        if (string.IsNullOrWhiteSpace(display)) return tid;
        return display.StartsWith("RevCare ", StringComparison.OrdinalIgnoreCase)
            ? display["RevCare ".Length..]
            : display;
    }

    private JsonObject? GetSelectedSubscriberRow()
    {
        int rowIdx = subSubscribersGrid.CurrentRow?.Index
            ?? (subSubscribersGrid.SelectedRows.Count > 0 ? subSubscribersGrid.SelectedRows[0].Index : -1);
        if (rowIdx >= 0 && rowIdx < filteredSubscribers.Count)
            return filteredSubscribers[rowIdx];
        if (filteredSubscribers.Count > 0)
            return filteredSubscribers[0];
        return cachedSubscribers.Count > 0 ? cachedSubscribers[0] : null;
    }

    private (bool IsWholePlatform, JsonObject? SelectedSub, IReadOnlyList<JsonObject> TenantPayments) ResolveSubscriptionReportSelection()
    {
        bool wholePlatform = subReportScopeCombo.SelectedIndex <= 0;
        var selectedSub = wholePlatform ? null : GetSelectedSubscriberRow();
        if (!wholePlatform && selectedSub == null)
            return (false, null, []);

        string tid = selectedSub?["tenantId"]?.ToString() ?? "";
        var payments = wholePlatform
            ? cachedSubPayments
            : cachedSubPayments.Where(p => string.Equals(p["tenantId"]?.ToString(), tid, StringComparison.OrdinalIgnoreCase)).ToList();
        return (wholePlatform, selectedSub, payments);
    }

    private void PreviewSubscriptionReport()
    {
        if (lastSubscriptionsOverview == null)
        {
            MessageBox.Show(this, "Refresh Subscriptions & Income first before generating a report.", "Subscription Report", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var (wholePlatform, selectedSub, tenantPays) = ResolveSubscriptionReportSelection();
        if (!wholePlatform && selectedSub == null)
        {
            MessageBox.Show(this, "Select a tenant subscriber row first.", "Subscription Report", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        decimal totalCollected = lastSubscriptionsOverview["kpis"]?["totalCollectedIncome"]?.GetValue<decimal>() ?? 0m;
        string title = wholePlatform
            ? "SuperAdmin Subscriptions & Income Report"
            : $"Tenant Subscription Statement — {selectedSub!["displayName"]}";
        string html = wholePlatform
            ? ReportTemplateBuilder.BuildPlatformSubscriptionReportHtml(lastSubscriptionsOverview, api.Username)
            : ReportTemplateBuilder.BuildSingleTenantSubscriptionReportHtml(selectedSub!, tenantPays, totalCollected, api.Username);

        using var preview = new ReportPreviewDialogForm(title, html);
        preview.ShowDialog(this);
    }

    private void ExportSubscriptionPdf()
    {
        if (lastSubscriptionsOverview == null)
        {
            MessageBox.Show(this, "Refresh Subscriptions & Income first before exporting.", "PDF Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var (wholePlatform, selectedSub, tenantPays) = ResolveSubscriptionReportSelection();
        if (!wholePlatform && selectedSub == null)
        {
            MessageBox.Show(this, "Select a tenant subscriber row first.", "PDF Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string slug = wholePlatform ? "Platform" : (selectedSub!["tenantId"]?.ToString() ?? "Tenant");
        using var sfd = new SaveFileDialog
        {
            Filter = "PDF Files (*.pdf)|*.pdf",
            FileName = $"RevCare_SubscriptionReport_{slug}_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        WriteSubscriptionReportPdf(lastSubscriptionsOverview, selectedSub, tenantPays, sfd.FileName, api.Username);
        MessageBox.Show(this, $"Subscription PDF report saved to:\n{sfd.FileName}", "PDF Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    internal static void WriteSubscriptionReportPdf(
        JsonObject overview,
        JsonObject? selectedTenant,
        IReadOnlyList<JsonObject> tenantPayments,
        string filePath,
        string generatedBy)
    {
        var kpisObj = overview["kpis"]?.AsObject();
        decimal platformCollected = kpisObj?["totalCollectedIncome"]?.GetValue<decimal>() ?? 0m;
        string generatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

        if (selectedTenant == null)
        {
            var kpis = new List<PdfKpiItem>
            {
                new("Monthly Recurring (MRR)", $"PHP {kpisObj?["mrr"]?.GetValue<decimal>() ?? 0m:N2}"),
                new("Annual Run Rate (ARR)", $"PHP {kpisObj?["arr"]?.GetValue<decimal>() ?? 0m:N2}"),
                new("Total Collected Income", $"PHP {platformCollected:N2}"),
                new("Active Paid Subscribers", $"{kpisObj?["activeSubscribers"] ?? 0} / {kpisObj?["totalTenants"] ?? 0}")
            };

            var subRows = ((overview["subscribers"] as JsonArray)?.OfType<JsonObject>() ?? [])
                .Select(s => (IReadOnlyList<string>)[
                    s["tenantId"]?.ToString() ?? "",
                    s["displayName"]?.ToString() ?? "",
                    s["companyCode"]?.ToString() ?? "",
                    $"{s["planId"]} ({s["planName"]})",
                    s["billingCycle"]?.ToString() ?? "",
                    $"PHP {s["monthlyRate"]?.GetValue<decimal>() ?? 0m:N2}",
                    s["subscriptionStatus"]?.ToString() ?? "",
                    s["endDateUtc"] != null && DateTime.TryParse(s["endDateUtc"]!.ToString(), out var rdt) ? rdt.ToLocalTime().ToString("yyyy-MM-dd") : "Auto-Monthly",
                    $"PHP {s["totalPaid"]?.GetValue<decimal>() ?? 0m:N2}"
                ]).ToList();

            var planRows = ((overview["planBreakdown"] as JsonArray)?.OfType<JsonObject>() ?? [])
                .Select(p => (IReadOnlyList<string>)[
                    p["planId"]?.ToString() ?? "",
                    $"PHP {p["monthlyPrice"]?.GetValue<decimal>() ?? 0m:N2}",
                    p["subscriberCount"]?.ToString() ?? "0",
                    $"PHP {p["monthlyRevenue"]?.GetValue<decimal>() ?? 0m:N2}",
                    $"PHP {p["collectedTotal"]?.GetValue<decimal>() ?? 0m:N2}"
                ]).ToList();

            var payRows = ((overview["payments"] as JsonArray)?.OfType<JsonObject>() ?? [])
                .Select(p => (IReadOnlyList<string>)[
                    p["referenceNo"]?.ToString() ?? "",
                    p["tenantName"]?.ToString() ?? p["tenantId"]?.ToString() ?? "",
                    p["planId"]?.ToString() ?? "",
                    p["billingCycle"]?.ToString() ?? "",
                    $"PHP {p["amountPaid"]?.GetValue<decimal>() ?? 0m:N2}",
                    p["paymentMethod"]?.ToString() ?? "",
                    p["paidAtUtc"] != null && DateTime.TryParse(p["paidAtUtc"]!.ToString(), out var pdt) ? pdt.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "",
                    p["recordedBy"]?.ToString() ?? ""
                ]).ToList();

            var sections = new List<PdfTableSection>
            {
                new("1. Active & Provisioned Subscribers (Per Tenant)",
                    ["Tenant ID", "Subscriber", "Code", "Plan", "Cycle", "Monthly Rate", "Status", "Renewal Date", "Total Paid"],
                    subRows,
                    [0.9, 1.4, 0.7, 1.3, 0.7, 1.0, 0.7, 0.9, 1.0]),
                new("2. Plan Pricing & Revenue Breakdown",
                    ["Plan", "Monthly Price", "Subscribers", "MRR", "Collected Total"],
                    planRows,
                    [1.2, 1.2, 0.9, 1.2, 1.2]),
                new("3. SuperAdmin Income Ledger (Subscription Payments)",
                    ["Ref No", "Subscriber", "Plan", "Cycle", "Amount Paid", "Method", "Paid Date", "Recorded By"],
                    payRows,
                    [1.2, 1.3, 0.7, 0.7, 1.0, 0.9, 1.1, 0.9])
            };

            PdfReportExporter.WriteReport(
                filePath,
                "RevCare Auto Hub CRM - SuperAdmin Subscriptions & Income Report",
                $"Scope: Whole Platform (All Subscribers) | Generated by: {generatedBy} | {generatedAt}",
                kpis,
                sections,
                "SuperAdmin Subscription & Revenue Report | RevCare Auto Hub CRM");
            return;
        }

        string tid = selectedTenant["tenantId"]?.ToString() ?? "";
        string tName = selectedTenant["displayName"]?.ToString() ?? tid;
        decimal rate = selectedTenant["monthlyRate"]?.GetValue<decimal>() ?? 0m;
        decimal totalPaid = selectedTenant["totalPaid"]?.GetValue<decimal>() ?? 0m;
        double sharePct = platformCollected > 0m ? Math.Round((double)(totalPaid / platformCollected * 100m), 1) : 0.0;
        string renewalDate = selectedTenant["endDateUtc"] != null && DateTime.TryParse(selectedTenant["endDateUtc"]!.ToString(), out var rd)
            ? rd.ToLocalTime().ToString("yyyy-MM-dd")
            : "Auto-Monthly";

        var tKpis = new List<PdfKpiItem>
        {
            new("Monthly Rate", $"PHP {rate:N2}"),
            new("Billing Cycle", selectedTenant["billingCycle"]?.ToString() ?? "Monthly"),
            new("Total Paid", $"PHP {totalPaid:N2}"),
            new("Platform Share", $"{sharePct:0.#}% ({tenantPayments.Count} Txns)")
        };

        var tenantPayRows = tenantPayments.Select(p => (IReadOnlyList<string>)[
            p["referenceNo"]?.ToString() ?? "",
            p["planId"]?.ToString() ?? "",
            p["billingCycle"]?.ToString() ?? "",
            $"PHP {p["amountPaid"]?.GetValue<decimal>() ?? 0m:N2}",
            p["paymentMethod"]?.ToString() ?? "",
            p["paidAtUtc"] != null && DateTime.TryParse(p["paidAtUtc"]!.ToString(), out var pdt) ? pdt.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "",
            p["recordedBy"]?.ToString() ?? "",
            p["notes"]?.ToString() ?? ""
        ]).ToList();

        var tSections = new List<PdfTableSection>
        {
            new("1. Subscription Payment History",
                ["Ref No", "Plan", "Cycle", "Amount Paid", "Method", "Paid Date", "Recorded By", "Notes"],
                tenantPayRows,
                [1.1, 0.7, 0.7, 1.0, 0.9, 1.1, 0.9, 1.5])
        };

        PdfReportExporter.WriteReport(
            filePath,
            $"Tenant Subscription Statement - {tName} ({tid})",
            $"Plan: {selectedTenant["planId"]} | Status: {selectedTenant["subscriptionStatus"]} | Renewal: {renewalDate} | Generated by: {generatedBy} | {generatedAt}",
            tKpis,
            tSections,
            $"SuperAdmin Per-Tenant Subscription Statement ({tid}) | RevCare Auto Hub CRM");
    }

    private async Task ShowSubscriptionLedgerDialogAsync(string? initialTenantId = null)
    {
        if (lastSubscriptionsOverview == null)
            await LoadSubscriptionsOverviewAsync();
        if (IsDisposed) return;

        using var dlg = new Form
        {
            Text = "SuperAdmin Income Ledger & Plan Revenue Breakdown",
            ClientSize = new Size(980, 590),
            MinimumSize = new Size(820, 480),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.Sizable,
            MaximizeBox = true,
            MinimizeBox = false,
            BackColor = PageBg,
            Font = new Font("Segoe UI", 9.25F)
        };

        decimal totalCollected = lastSubscriptionsOverview?["kpis"]?["totalCollectedIncome"]?.GetValue<decimal>() ?? 0m;
        var header = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = NavyHeader, Padding = new Padding(18, 0, 18, 0) };
        var lblTotalPill = new Label
        {
            Text = $"TOTAL: {RevCareTheme.FormatPeso(totalCollected.ToString("0.00"), "₱0.00")}",
            Dock = DockStyle.Right,
            AutoSize = true,
            MinimumSize = new Size(160, 28),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(220, 252, 231),
            ForeColor = Color.FromArgb(22, 101, 52),
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            Padding = new Padding(10, 4, 10, 4),
            UseMnemonic = false
        };
        header.Controls.Add(new Label
        {
            Text = "SuperAdmin Income Ledger & Plan Revenue Breakdown",
            Dock = DockStyle.Fill,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11.25F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        });
        header.Controls.Add(lblTotalPill);

        var tabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9.25F, FontStyle.Bold), Padding = new Point(12, 6) };

        // Tab 1: Subscription Payment Ledger
        var ledgerTab = new TabPage("Subscription Payment Ledger") { BackColor = PageBg, Padding = new Padding(10) };
        var ledgerBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(0, 3, 0, 5), BackColor = PageBg };
        var cmbTenantFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 3, 8, 0) };
        cmbTenantFilter.Items.Add("All Tenants");
        foreach (var s in cachedSubscribers)
            cmbTenantFilter.Items.Add(new TenantPickerItem(s["tenantId"]?.ToString() ?? "", $"{s["displayName"]} ({s["tenantId"]})"));

        int selTenantIdx = 0;
        if (!string.IsNullOrWhiteSpace(initialTenantId))
        {
            for (int i = 1; i < cmbTenantFilter.Items.Count; i++)
            {
                if (cmbTenantFilter.Items[i] is TenantPickerItem ti && string.Equals(ti.TenantId, initialTenantId, StringComparison.OrdinalIgnoreCase))
                {
                    selTenantIdx = i;
                    break;
                }
            }
        }
        cmbTenantFilter.SelectedIndex = selTenantIdx;

        var txtPaySearch = new TextBox { Width = 200, Font = new Font("Segoe UI", 9F), PlaceholderText = "Search ref, subscriber, method...", Margin = new Padding(0, 4, 8, 0) };
        var btnLedgerRecord = CreateActionButton("+ Record Payment", ActiveNavBg, Color.White);
        var btnLedgerPdf = CreateActionButton("Export PDF", Color.FromArgb(185, 28, 28), Color.White);

        var ledgerGrid = CreateStyledGrid();
        void BindLedger()
        {
            string? tidFilter = cmbTenantFilter.SelectedItem is TenantPickerItem ti ? ti.TenantId : null;
            string q = txtPaySearch.Text.Trim();
            var filtered = cachedSubPayments
                .Where(p => string.IsNullOrWhiteSpace(tidFilter) || string.Equals(p["tenantId"]?.ToString(), tidFilter, StringComparison.OrdinalIgnoreCase))
                .Where(p => string.IsNullOrWhiteSpace(q)
                    || (p["referenceNo"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)
                    || (p["tenantName"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)
                    || (p["paymentMethod"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)
                    || (p["planId"]?.ToString() ?? "").Contains(q, StringComparison.OrdinalIgnoreCase))
                .ToList();

            ledgerGrid.DataSource = filtered.Select(p => new
            {
                RefNo = p["referenceNo"]?.ToString() ?? "",
                Subscriber = p["tenantName"]?.ToString() ?? p["tenantId"]?.ToString() ?? "",
                Plan = p["planId"]?.ToString() ?? "",
                Cycle = p["billingCycle"]?.ToString() ?? "",
                AmountPaid = RevCareTheme.FormatPeso((p["amountPaid"]?.GetValue<decimal>() ?? 0m).ToString("0.00"), "₱0.00"),
                Method = p["paymentMethod"]?.ToString() ?? "",
                PaidDate = p["paidAtUtc"] != null ? DateTime.Parse(p["paidAtUtc"]!.ToString()).ToLocalTime().ToString("yyyy-MM-dd h:mm tt") : "",
                RecordedBy = p["recordedBy"]?.ToString() ?? ""
            }).ToList();

            decimal filteredSum = filtered.Sum(p => p["amountPaid"]?.GetValue<decimal>() ?? 0m);
            lblTotalPill.Text = $"SHOWN: {RevCareTheme.FormatPeso(filteredSum.ToString("0.00"), "₱0.00")} ({filtered.Count})";
        }

        cmbTenantFilter.SelectedIndexChanged += (_, _) => BindLedger();
        txtPaySearch.TextChanged += (_, _) => BindLedger();
        btnLedgerRecord.Click += async (_, _) =>
        {
            await RecordSelectedSubscriptionPaymentAsync();
            BindLedger();
        };
        btnLedgerPdf.Click += (_, _) =>
        {
            subReportScopeCombo.SelectedIndex = cmbTenantFilter.SelectedIndex > 0 ? 1 : 0;
            ExportSubscriptionPdf();
        };

        ledgerBar.Controls.AddRange([cmbTenantFilter, txtPaySearch, btnLedgerRecord, btnLedgerPdf]);
        var ledgerCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(8) };
        ledgerCard.Paint += DrawCardBorder;
        ledgerCard.Controls.Add(ledgerGrid);
        ledgerTab.Controls.Add(ledgerCard);
        ledgerTab.Controls.Add(ledgerBar);

        // Tab 2: Plan Pricing & Revenue Breakdown
        var planTab = new TabPage("Plan Pricing & Revenue Breakdown") { BackColor = PageBg, Padding = new Padding(10) };
        var planBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(0, 3, 0, 5), BackColor = PageBg };
        var btnEditPriceModal = CreateActionButton("Edit Plan Price", Color.FromArgb(15, 118, 110), Color.White);
        var btnViewCatalogModal = CreateActionButton("View Plans Catalog", NavyHeader, Color.White);
        var planModalGrid = CreateStyledGrid();
        void BindPlans()
        {
            planModalGrid.DataSource = cachedPlanBreakdowns.Select(p => new
            {
                Plan = p["planId"]?.ToString() ?? "",
                PlanName = p["planName"]?.ToString() ?? "",
                MonthlyPrice = RevCareTheme.FormatPeso((p["monthlyPrice"]?.GetValue<decimal>() ?? 0m).ToString("0.00"), "₱0.00"),
                Subscribers = p["subscriberCount"]?.GetValue<int>() ?? 0,
                MRR = RevCareTheme.FormatPeso((p["monthlyRevenue"]?.GetValue<decimal>() ?? 0m).ToString("0.00"), "₱0.00"),
                Collected = RevCareTheme.FormatPeso((p["collectedTotal"]?.GetValue<decimal>() ?? 0m).ToString("0.00"), "₱0.00")
            }).ToList();
        }
        btnEditPriceModal.Click += async (_, _) => { if (await EditPlanPricingAsync()) BindPlans(); };
        btnViewCatalogModal.Click += async (_, _) => { await ShowViewPlansDialogAsync(); BindPlans(); };
        planModalGrid.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0 && await EditPlanPricingAsync()) BindPlans(); };
        planBar.Controls.AddRange([btnEditPriceModal, btnViewCatalogModal]);
        var planCardModal = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(8) };
        planCardModal.Paint += DrawCardBorder;
        planCardModal.Controls.Add(planModalGrid);
        planTab.Controls.Add(planCardModal);
        planTab.Controls.Add(planBar);

        tabs.TabPages.Add(ledgerTab);
        tabs.TabPages.Add(planTab);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 50, BackColor = Color.White, Padding = new Padding(16, 9, 16, 9) };
        var btnClose = CreateActionButton("Close", Color.White, RevCareTheme.TextPrimary, true);
        btnClose.Dock = DockStyle.Right;
        btnClose.DialogResult = DialogResult.Cancel;
        footer.Controls.Add(btnClose);

        BindLedger();
        BindPlans();

        dlg.CancelButton = btnClose;
        dlg.Controls.Add(tabs);
        dlg.Controls.Add(footer);
        dlg.Controls.Add(header);
        dlg.ShowDialog(this);
    }

    private async Task RecordSelectedSubscriptionPaymentAsync()
    {
        if (subSubscribersGrid.CurrentRow == null || subSubscribersGrid.CurrentRow.Index < 0 || subSubscribersGrid.CurrentRow.Index >= filteredSubscribers.Count)
        {
            MessageBox.Show(this, "Select a subscriber row first.", "Subscriptions & Income", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var sub = filteredSubscribers[subSubscribersGrid.CurrentRow.Index];
        string tenantId = sub["tenantId"]?.ToString() ?? "";
        string displayName = sub["displayName"]?.ToString() ?? tenantId;
        string planId = sub["planId"]?.ToString() ?? "PlanA";
        decimal monthlyRate = sub["monthlyRate"]?.GetValue<decimal>() ?? 1999m;
        var planBreakdown = cachedPlanBreakdowns.FirstOrDefault(p => string.Equals(p["planId"]?.ToString(), planId, StringComparison.OrdinalIgnoreCase));
        decimal annualRate = planBreakdown?["annualPrice"]?.GetValue<decimal>() ?? (monthlyRate * 10m);
        string prettyPlan = FormatPlanBadgeLabel(planId);

        using var dlg = new Form
        {
            Text = $"Record Subscription Payment — {displayName}",
            ClientSize = new Size(540, 445),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.25F)
        };

        var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = NavyHeader, Padding = new Padding(20, 10, 20, 10) };
        header.Controls.Add(new Label
        {
            Text = "Record Subscription Payment",
            Location = new Point(20, 10),
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            UseMnemonic = false
        });
        header.Controls.Add(new Label
        {
            Text = $"{displayName}  •  {prettyPlan}  •  Monthly {RevCareTheme.FormatPeso(monthlyRate.ToString("0.00"), "₱0.00")} / Annual {RevCareTheme.FormatPeso(annualRate.ToString("0.00"), "₱0.00")}",
            Location = new Point(21, 36),
            AutoSize = true,
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.5F),
            UseMnemonic = false
        });

        var bodyPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 5,
            Padding = new Padding(22, 18, 22, 12),
            BackColor = Color.White
        };
        bodyPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
        bodyPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int r = 0; r < 4; r++) bodyPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        bodyPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        static Label MakeFieldLbl(string text) => new()
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85),
            UseMnemonic = false
        };

        var cmbCycle = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 6, 0, 6) };
        cmbCycle.Items.AddRange(["Monthly", "Annual"]);
        cmbCycle.SelectedIndex = 0;

        var txtAmount = new TextBox { Dock = DockStyle.Fill, Text = monthlyRate.ToString("0.00"), Margin = new Padding(0, 6, 0, 6) };
        cmbCycle.SelectedIndexChanged += (_, _) =>
        {
            txtAmount.Text = (cmbCycle.SelectedItem?.ToString() == "Annual" ? annualRate : monthlyRate).ToString("0.00");
        };

        var cmbMethod = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 6, 0, 6) };
        cmbMethod.Items.AddRange(["Bank Transfer", "GCash", "Card", "Cash"]);
        cmbMethod.SelectedIndex = 0;

        var txtRef = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "e.g., OR-2026-0142 or Bank/GCash Ref #", Margin = new Padding(0, 6, 0, 6) };
        var txtNotes = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, PlaceholderText = "Optional billing remarks...", Margin = new Padding(0, 6, 0, 6) };

        bodyPanel.Controls.Add(MakeFieldLbl("Billing Cycle *"), 0, 0); bodyPanel.Controls.Add(cmbCycle, 1, 0);
        bodyPanel.Controls.Add(MakeFieldLbl("Amount Paid (PHP) *"), 0, 1); bodyPanel.Controls.Add(txtAmount, 1, 1);
        bodyPanel.Controls.Add(MakeFieldLbl("Payment Method *"), 0, 2); bodyPanel.Controls.Add(cmbMethod, 1, 2);
        bodyPanel.Controls.Add(MakeFieldLbl("Reference / OR #"), 0, 3); bodyPanel.Controls.Add(txtRef, 1, 3);
        var notesLbl = MakeFieldLbl("Notes");
        notesLbl.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        notesLbl.Margin = new Padding(0, 10, 0, 0);
        bodyPanel.Controls.Add(notesLbl, 0, 4); bodyPanel.Controls.Add(txtNotes, 1, 4);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(20, 10, 20, 10) };
        footer.Paint += (_, pe) => { using var pen = new Pen(CardBorder, 1); pe.Graphics.DrawLine(pen, 0, 0, footer.Width, 0); };

        var btnSave = CreateActionButton("Record Payment", ActiveNavBg, Color.White);
        btnSave.Dock = DockStyle.Right;
        btnSave.Width = 148;
        var btnCancel = CreateActionButton("Cancel", Color.White, RevCareTheme.TextPrimary, true);
        btnCancel.Dock = DockStyle.Right;
        btnCancel.Width = 94;
        btnCancel.Margin = new Padding(0, 0, 8, 0);
        btnCancel.DialogResult = DialogResult.Cancel;

        var btnSpacer = new Panel { Dock = DockStyle.Right, Width = 8, BackColor = Color.Transparent };
        footer.Controls.AddRange([btnCancel, btnSpacer, btnSave]);

        btnSave.Click += async (_, _) =>
        {
            if (!decimal.TryParse(txtAmount.Text.Trim(), out decimal amt) || amt <= 0m)
            {
                MessageBox.Show(dlg, "Enter a valid positive payment amount.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtAmount.Focus();
                return;
            }
            btnSave.Enabled = false;
            try
            {
                await api.RecordSubscriptionPaymentAsync(
                    tenantId,
                    amt,
                    planId,
                    cmbCycle.SelectedItem?.ToString() ?? "Monthly",
                    cmbMethod.SelectedItem?.ToString() ?? "Bank Transfer",
                    txtRef.Text.Trim(),
                    txtNotes.Text.Trim());
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex)
            {
                btnSave.Enabled = true;
                MessageBox.Show(dlg, ex.Message, "Payment Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        dlg.AcceptButton = btnSave;
        dlg.CancelButton = btnCancel;
        dlg.Controls.Add(bodyPanel);
        dlg.Controls.Add(footer);
        dlg.Controls.Add(header);

        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            await LoadSubscriptionsOverviewAsync();
            MessageBox.Show(this, $"Subscription payment recorded for {displayName}.", "Income Recorded", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private async Task SwitchSelectedSubscriberPlanAsync()
    {
        if (subSubscribersGrid.CurrentRow == null || subSubscribersGrid.CurrentRow.Index < 0 || subSubscribersGrid.CurrentRow.Index >= filteredSubscribers.Count)
        {
            MessageBox.Show(this, "Select a subscriber row first.", "Switch Plan", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var sub = filteredSubscribers[subSubscribersGrid.CurrentRow.Index];
        string tenantId = sub["tenantId"]?.ToString() ?? "";
        string displayName = sub["displayName"]?.ToString() ?? tenantId;
        string currentPlan = sub["planId"]?.ToString() ?? "PlanA";

        var planChoices = new List<TenantChoice>();
        foreach (var item in planSelector.Items.OfType<PlanPickerItem>())
            planChoices.Add(new(item.PlanName, item.PlanId));
        if (planChoices.Count == 0)
        {
            planChoices.Add(new("Plan A - Transactions & Data Collection", "PlanA"));
            planChoices.Add(new("Plan B - Professional BI & Analytics", "PlanB"));
            planChoices.Add(new("Plan C - Enterprise Multi-Branch & Analytics", "PlanC"));
        }

        using var dlg = new TenantEntryForm();
        dlg.Bind(
            $"Switch Subscription Plan — {displayName}",
            new JsonObject { ["planId"] = currentPlan },
            new()
            {
                new("planId", "Target Subscription Plan", Kind: "select", Required: true, Choices: planChoices),
                new("reason", "Reason for Plan Change", Required: true)
            },
            async body =>
            {
                await api.ChangeTenantSubscriptionAsync(
                    tenantId,
                    body["planId"]?.ToString() ?? currentPlan,
                    body["reason"]?.ToString() ?? "Plan updated by SuperAdmin");
            });

        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            await LoadTenantsAsync();
            await LoadSubscriptionsOverviewAsync();
            await LoadAuditAsync();
            MessageBox.Show(this, $"Subscription plan updated for {displayName}.", "Plan Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private async Task<bool> EditPlanPricingAsync(string? preselectedPlanId = null)
    {
        if (cachedPlanBreakdowns.Count == 0)
            await LoadSubscriptionsOverviewAsync();
        if (cachedPlanBreakdowns.Count == 0) return false;

        int selIdx = -1;
        if (!string.IsNullOrWhiteSpace(preselectedPlanId))
            selIdx = cachedPlanBreakdowns.FindIndex(p => string.Equals(p["planId"]?.ToString(), preselectedPlanId, StringComparison.OrdinalIgnoreCase));
        if (selIdx < 0)
        {
            selIdx = (subPlanBreakdownGrid.CurrentRow != null && subPlanBreakdownGrid.CurrentRow.Index >= 0 && subPlanBreakdownGrid.CurrentRow.Index < cachedPlanBreakdowns.Count)
                ? subPlanBreakdownGrid.CurrentRow.Index
                : 0;
        }

        using var dlg = new Form
        {
            Text = "Edit Subscription Plan Pricing",
            ClientSize = new Size(570, 470),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.25F)
        };

        var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = NavyHeader, Padding = new Padding(20, 10, 20, 10) };
        header.Controls.Add(new Label
        {
            Text = "Edit Subscription Plan Pricing",
            Location = new Point(20, 10),
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            UseMnemonic = false
        });
        header.Controls.Add(new Label
        {
            Text = "Adjust monthly/annual plan rates and optionally recalculate active subscriber MRR/ARR.",
            Location = new Point(21, 36),
            AutoSize = true,
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.5F),
            UseMnemonic = false
        });

        var bodyPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 6,
            Padding = new Padding(22, 16, 22, 10),
            BackColor = Color.White
        };
        bodyPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165));
        bodyPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bodyPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        bodyPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        bodyPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        bodyPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        bodyPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        bodyPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        static Label MakeFieldLbl(string text) => new()
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(51, 65, 85),
            UseMnemonic = false
        };

        var cmbPlan = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(0, 6, 0, 6) };
        foreach (var p in cachedPlanBreakdowns)
        {
            string pid = p["planId"]?.ToString() ?? "PlanA";
            string pname = p["planName"]?.ToString() ?? pid;
            cmbPlan.Items.Add(new PlanPickerItem(pid, $"{FormatPlanBadgeLabel(pid)} — {pname}"));
        }

        var txtMonthly = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 6, 0, 6) };
        var txtAnnual = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 6, 0, 6) };
        var lblSavings = new Label
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 118, 110),
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };

        var chkSync = new CheckBox
        {
            Dock = DockStyle.Fill,
            Checked = true,
            Text = "Apply new rate to active subscribers now (recalculate MRR/ARR)",
            Font = new Font("Segoe UI", 8.75F),
            ForeColor = RevCareTheme.TextPrimary,
            UseMnemonic = false
        };

        var txtReason = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            PlaceholderText = "e.g., Q1 2027 plan tier adjustment / annual promo pricing",
            Margin = new Padding(0, 6, 0, 6)
        };

        void UpdateSavingsHint()
        {
            if (decimal.TryParse(txtMonthly.Text.Trim(), out decimal m) && m > 0m &&
                decimal.TryParse(txtAnnual.Text.Trim(), out decimal a) && a > 0m)
            {
                decimal yearly = m * 12m;
                if (yearly > a)
                {
                    decimal save = yearly - a;
                    decimal pct = Math.Round((save / yearly) * 100m, 1);
                    lblSavings.ForeColor = Color.FromArgb(15, 118, 110);
                    lblSavings.Text = $"Annual billing saves {RevCareTheme.FormatPeso(save.ToString("0.00"), "₱0.00")}/yr ({pct:0.#}% discount)";
                    return;
                }
            }
            lblSavings.ForeColor = RevCareTheme.TextSecondary;
            lblSavings.Text = "Leave Annual blank to default to 12× monthly rate.";
        }

        void LoadSelectedPlanValues()
        {
            if (cmbPlan.SelectedIndex < 0 || cmbPlan.SelectedIndex >= cachedPlanBreakdowns.Count) return;
            var p = cachedPlanBreakdowns[cmbPlan.SelectedIndex];
            txtMonthly.Text = (p["monthlyPrice"]?.GetValue<decimal>() ?? 1999m).ToString("0.00");
            txtAnnual.Text = (p["annualPrice"]?.GetValue<decimal>() ?? 19990m).ToString("0.00");
            UpdateSavingsHint();
        }

        cmbPlan.SelectedIndexChanged += (_, _) => LoadSelectedPlanValues();
        txtMonthly.TextChanged += (_, _) => UpdateSavingsHint();
        txtAnnual.TextChanged += (_, _) => UpdateSavingsHint();
        cmbPlan.SelectedIndex = Math.Clamp(selIdx, 0, Math.Max(0, cmbPlan.Items.Count - 1));
        LoadSelectedPlanValues();

        bodyPanel.Controls.Add(MakeFieldLbl("Subscription Plan *"), 0, 0); bodyPanel.Controls.Add(cmbPlan, 1, 0);
        bodyPanel.Controls.Add(MakeFieldLbl("Monthly Price (PHP) *"), 0, 1); bodyPanel.Controls.Add(txtMonthly, 1, 1);
        bodyPanel.Controls.Add(MakeFieldLbl("Annual Price (PHP)"), 0, 2); bodyPanel.Controls.Add(txtAnnual, 1, 2);
        bodyPanel.Controls.Add(lblSavings, 1, 3);
        bodyPanel.Controls.Add(MakeFieldLbl("Subscriber Sync"), 0, 4); bodyPanel.Controls.Add(chkSync, 1, 4);
        var reasonLbl = MakeFieldLbl("Reason for Change *");
        reasonLbl.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        reasonLbl.Margin = new Padding(0, 10, 0, 0);
        bodyPanel.Controls.Add(reasonLbl, 0, 5); bodyPanel.Controls.Add(txtReason, 1, 5);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(20, 10, 20, 10) };
        footer.Paint += (_, pe) => { using var pen = new Pen(CardBorder, 1); pe.Graphics.DrawLine(pen, 0, 0, footer.Width, 0); };

        var btnSave = CreateActionButton("Save Pricing", ActiveNavBg, Color.White);
        btnSave.Dock = DockStyle.Right;
        btnSave.Width = 132;
        var btnCancel = CreateActionButton("Cancel", Color.White, RevCareTheme.TextPrimary, true);
        btnCancel.Dock = DockStyle.Right;
        btnCancel.Width = 94;
        btnCancel.DialogResult = DialogResult.Cancel;
        var btnSpacer = new Panel { Dock = DockStyle.Right, Width = 8, BackColor = Color.Transparent };
        footer.Controls.AddRange([btnCancel, btnSpacer, btnSave]);

        btnSave.Click += async (_, _) =>
        {
            if (cmbPlan.SelectedItem is not PlanPickerItem picked) return;
            if (!decimal.TryParse(txtMonthly.Text.Trim(), out decimal monthly) || monthly <= 0m)
            {
                MessageBox.Show(dlg, "Enter a valid positive monthly price.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtMonthly.Focus();
                return;
            }
            string reason = txtReason.Text.Trim();
            if (string.IsNullOrWhiteSpace(reason))
            {
                MessageBox.Show(dlg, "Please enter a brief reason for this price change.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtReason.Focus();
                return;
            }
            decimal? annual = decimal.TryParse(txtAnnual.Text.Trim(), out decimal parsedAnnual) && parsedAnnual > 0m
                ? parsedAnnual
                : null;
            btnSave.Enabled = false;
            try
            {
                await api.UpdatePlanPricingAsync(picked.PlanId, monthly, annual, chkSync.Checked, reason);
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex)
            {
                btnSave.Enabled = true;
                MessageBox.Show(dlg, ex.Message, "Pricing Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        dlg.AcceptButton = btnSave;
        dlg.CancelButton = btnCancel;
        dlg.Controls.Add(bodyPanel);
        dlg.Controls.Add(footer);
        dlg.Controls.Add(header);

        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            await LoadSubscriptionsOverviewAsync();
            await LoadAuditAsync();
            MessageBox.Show(this, "Plan pricing updated and revenue breakdown refreshed.", "Pricing Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }
        return false;
    }

    private static string FormatPlanBadgeLabel(string planId) => planId.Trim() switch
    {
        "PlanA" => "PLAN A",
        "PlanB" => "PLAN B",
        "PlanC" => "PLAN C",
        _ => planId.Trim().ToUpperInvariant()
    };

    private async Task ShowViewPlansDialogAsync()
    {
        JsonArray plansArr;
        try
        {
            if (cachedPlanBreakdowns.Count == 0 || cachedSubscribers.Count == 0)
                await LoadSubscriptionsOverviewAsync();
            plansArr = await api.GetMasterPlansAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, "Failed to load subscription plans: " + ex.Message, "View Plans", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var plans = plansArr.OfType<JsonObject>().OrderBy(p => p["planId"]?.ToString()).ToList();
        if (plans.Count == 0)
        {
            MessageBox.Show(this, "No subscription plans are configured yet.", "View Plans", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dlg = new Form
        {
            Text = "Subscription Plans & Feature Catalog",
            ClientSize = new Size(1120, 680),
            MinimumSize = new Size(940, 560),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.Sizable,
            MaximizeBox = true,
            MinimizeBox = false,
            BackColor = PageBg,
            Font = new Font("Segoe UI", 9.25F)
        };

        var header = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = NavyHeader, Padding = new Padding(20, 10, 20, 10) };
        header.Controls.Add(new Label
        {
            Text = "RevCare Subscription Plans & Module Catalog",
            Location = new Point(20, 9),
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12.5F, FontStyle.Bold),
            UseMnemonic = false
        });
        header.Controls.Add(new Label
        {
            Text = "Compare plan tiers, live pricing, active tenant subscribers, and included modules.",
            Location = new Point(21, 36),
            AutoSize = true,
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.5F),
            UseMnemonic = false
        });

        var cardsTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = Math.Max(1, plans.Count),
            RowCount = 1,
            BackColor = PageBg,
            Padding = new Padding(16, 14, 16, 12)
        };
        float colPct = 100f / Math.Max(1, plans.Count);
        for (int i = 0; i < Math.Max(1, plans.Count); i++)
            cardsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, colPct));
        cardsTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        void PopulateCards()
        {
            cardsTable.SuspendLayout();
            cardsTable.Controls.Clear();

            for (int i = 0; i < plans.Count; i++)
            {
                var p = plans[i];
                string planId = p["planId"]?.ToString() ?? $"Plan{i + 1}";
                string planName = p["planName"]?.ToString() ?? planId;
                string desc = p["description"]?.ToString() ?? "";
                string rawMods = p["includedModules"]?.ToString() ?? "";
                string prettyPlan = FormatPlanBadgeLabel(planId);
                string tierTag = planId switch
                {
                    "PlanA" => "PLAN A  •  CORE",
                    "PlanB" => "PLAN B  •  POPULAR",
                    "PlanC" => "PLAN C  •  ENTERPRISE",
                    _ => prettyPlan
                };

                var breakdown = cachedPlanBreakdowns.FirstOrDefault(b =>
                    string.Equals(b["planId"]?.ToString(), planId, StringComparison.OrdinalIgnoreCase));
                decimal monthly = breakdown?["monthlyPrice"]?.GetValue<decimal>() ?? p["monthlyPrice"]?.GetValue<decimal>() ?? 0m;
                decimal annual = breakdown?["annualPrice"]?.GetValue<decimal>() ?? p["annualPrice"]?.GetValue<decimal>() ?? 0m;
                int subCount = breakdown?["subscriberCount"]?.GetValue<int>() ?? 0;
                decimal mrr = breakdown?["monthlyRevenue"]?.GetValue<decimal>() ?? 0m;
                decimal collected = breakdown?["collectedTotal"]?.GetValue<decimal>() ?? 0m;

                var tenantNames = cachedSubscribers
                    .Where(s => string.Equals(s["planId"]?.ToString(), planId, StringComparison.OrdinalIgnoreCase))
                    .Select(s => s["displayName"]?.ToString() ?? s["tenantId"]?.ToString() ?? "")
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .ToList();

                Color accent = planId switch
                {
                    "PlanA" => Color.FromArgb(37, 99, 235),
                    "PlanB" => Color.FromArgb(15, 118, 110),
                    "PlanC" => Color.FromArgb(124, 58, 237),
                    _ => NavyHeader
                };
                Color pillBg = planId switch
                {
                    "PlanA" => Color.FromArgb(239, 246, 255),
                    "PlanB" => Color.FromArgb(240, 253, 250),
                    "PlanC" => Color.FromArgb(245, 243, 255),
                    _ => Color.FromArgb(241, 245, 249)
                };

                var card = new Panel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.White,
                    Margin = new Padding(i == 0 ? 0 : 7, 0, i == plans.Count - 1 ? 0 : 7, 0),
                    Padding = new Padding(1)
                };
                card.Paint += DrawCardBorder;

                var topBar = new Panel { Dock = DockStyle.Top, Height = 5, BackColor = accent };

                var cardHead = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = Color.White, Padding = new Padding(16, 12, 16, 6) };
                var pill = new Label
                {
                    Text = tierTag,
                    AutoSize = true,
                    BackColor = pillBg,
                    ForeColor = accent,
                    Font = new Font("Segoe UI", 7.75F, FontStyle.Bold),
                    Padding = new Padding(8, 3, 8, 3),
                    Location = new Point(16, 12),
                    UseMnemonic = false
                };
                var lblName = new Label
                {
                    Text = planName,
                    Dock = DockStyle.Bottom,
                    Height = 42,
                    Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                    ForeColor = RevCareTheme.TextPrimary,
                    TextAlign = ContentAlignment.MiddleLeft,
                    UseMnemonic = false
                };
                cardHead.Controls.Add(lblName);
                cardHead.Controls.Add(pill);

                var priceBand = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(16, 8, 16, 8) };
                priceBand.Paint += (_, pe) =>
                {
                    using var pen = new Pen(CardBorder, 1);
                    pe.Graphics.DrawLine(pen, 0, 0, priceBand.Width, 0);
                    pe.Graphics.DrawLine(pen, 0, priceBand.Height - 1, priceBand.Width, priceBand.Height - 1);
                };
                var lblMonthly = new Label
                {
                    Text = $"{RevCareTheme.FormatPeso(monthly.ToString("0.00"), "₱0.00")} / mo",
                    Location = new Point(16, 8),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(15, 23, 42),
                    UseMnemonic = false
                };
                decimal fullYear = monthly * 12m;
                string annualLine = annual > 0m
                    ? (fullYear > annual ? $"Annual: {RevCareTheme.FormatPeso(annual.ToString("0.00"), "₱0.00")}  (Save {RevCareTheme.FormatPeso((fullYear - annual).ToString("0.00"), "₱0.00")})"
                                          : $"Annual: {RevCareTheme.FormatPeso(annual.ToString("0.00"), "₱0.00")}")
                    : "Annual: Custom";
                var lblAnnual = new Label
                {
                    Text = annualLine,
                    Location = new Point(17, 44),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    ForeColor = accent,
                    UseMnemonic = false
                };
                priceBand.Controls.AddRange([lblMonthly, lblAnnual]);

                var metricsBand = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = Color.White, Padding = new Padding(16, 8, 16, 6) };
                metricsBand.Paint += (_, pe) =>
                {
                    using var pen = new Pen(Color.FromArgb(241, 245, 249), 1);
                    pe.Graphics.DrawLine(pen, 16, metricsBand.Height - 1, metricsBand.Width - 16, metricsBand.Height - 1);
                };
                var lblTraction = new Label
                {
                    Text = $"{subCount} Active Subscriber(s)  •  MRR {RevCareTheme.FormatPeso(mrr.ToString("0.00"), "₱0.00")}\r\n" +
                           $"Total Collected: {RevCareTheme.FormatPeso(collected.ToString("0.00"), "₱0.00")}\r\n" +
                           $"Tenants: {(tenantNames.Count > 0 ? string.Join(", ", tenantNames) : "None")}",
                    Dock = DockStyle.Fill,
                    Font = new Font("Segoe UI", 8.25F),
                    ForeColor = RevCareTheme.TextSecondary,
                    UseMnemonic = false
                };
                metricsBand.Controls.Add(lblTraction);

                var cardFooter = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(16, 9, 16, 9) };
                cardFooter.Paint += (_, pe) =>
                {
                    using var pen = new Pen(CardBorder, 1);
                    pe.Graphics.DrawLine(pen, 0, 0, cardFooter.Width, 0);
                };
                string btnPlanLabel = planId switch
                {
                    "PlanA" => "Edit Plan A Price",
                    "PlanB" => "Edit Plan B Price",
                    "PlanC" => "Edit Plan C Price",
                    _ => $"Edit {planId} Price"
                };
                var btnEditThisPlan = CreateActionButton(btnPlanLabel, accent, Color.White);
                btnEditThisPlan.Dock = DockStyle.Fill;
                btnEditThisPlan.Click += async (_, _) =>
                {
                    if (await EditPlanPricingAsync(planId))
                    {
                        plans = (await api.GetMasterPlansAsync()).OfType<JsonObject>().OrderBy(x => x["planId"]?.ToString()).ToList();
                        PopulateCards();
                    }
                };
                cardFooter.Controls.Add(btnEditThisPlan);

                var modList = rawMods.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var modHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16, 10, 12, 10), AutoScroll = true };
                var modFlow = new TableLayoutPanel
                {
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    ColumnCount = 1,
                    Dock = DockStyle.Top,
                    BackColor = Color.White,
                    Margin = new Padding(0),
                    Padding = new Padding(0, 0, 4, 8)
                };
                modFlow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

                int rowIdx = 0;
                if (!string.IsNullOrWhiteSpace(desc))
                {
                    var lblDesc = new Label
                    {
                        Text = desc,
                        AutoSize = true,
                        MaximumSize = new Size(300, 0),
                        Font = new Font("Segoe UI", 8.5F),
                        ForeColor = RevCareTheme.TextSecondary,
                        Margin = new Padding(0, 0, 0, 10),
                        UseMnemonic = false
                    };
                    modFlow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    modFlow.Controls.Add(lblDesc, 0, rowIdx++);
                }

                var lblModHeader = new Label
                {
                    Text = $"INCLUDED MODULES ({modList.Length})",
                    AutoSize = true,
                    Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(100, 116, 139),
                    Margin = new Padding(0, 2, 0, 6),
                    UseMnemonic = false
                };
                modFlow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                modFlow.Controls.Add(lblModHeader, 0, rowIdx++);

                if (modList.Length == 0)
                {
                    modFlow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    modFlow.Controls.Add(new Label
                    {
                        Text = "• Base configuration",
                        AutoSize = true,
                        Font = new Font("Segoe UI", 8.75F),
                        ForeColor = RevCareTheme.TextPrimary,
                        Margin = new Padding(0, 2, 0, 2),
                        UseMnemonic = false
                    }, 0, rowIdx++);
                }
                else
                {
                    foreach (string m in modList)
                    {
                        var itemRow = new FlowLayoutPanel
                        {
                            AutoSize = true,
                            WrapContents = false,
                            FlowDirection = FlowDirection.LeftToRight,
                            Margin = new Padding(0, 2, 0, 3),
                            Padding = new Padding(0),
                            BackColor = Color.White
                        };
                        itemRow.Controls.Add(new Label
                        {
                            Text = "✓",
                            AutoSize = true,
                            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                            ForeColor = accent,
                            Margin = new Padding(0, 0, 6, 0),
                            UseMnemonic = false
                        });
                        itemRow.Controls.Add(new Label
                        {
                            Text = FormatModuleFriendlyName(m),
                            AutoSize = true,
                            MaximumSize = new Size(275, 0),
                            Font = new Font("Segoe UI", 8.75F),
                            ForeColor = RevCareTheme.TextPrimary,
                            Margin = new Padding(0),
                            UseMnemonic = false
                        });
                        modFlow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                        modFlow.Controls.Add(itemRow, 0, rowIdx++);
                    }
                }
                modHost.Controls.Add(modFlow);

                card.Controls.Add(modHost);
                card.Controls.Add(cardFooter);
                card.Controls.Add(metricsBand);
                card.Controls.Add(priceBand);
                card.Controls.Add(cardHead);
                card.Controls.Add(topBar);
                cardsTable.Controls.Add(card, i, 0);
            }

            cardsTable.ResumeLayout();
        }

        PopulateCards();

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.White, Padding = new Padding(16, 9, 16, 9) };
        footer.Paint += (_, pe) => { using var pen = new Pen(CardBorder, 1); pe.Graphics.DrawLine(pen, 0, 0, footer.Width, 0); };
        var btnClose = CreateActionButton("Close", Color.White, RevCareTheme.TextPrimary, true);
        btnClose.Dock = DockStyle.Right;
        btnClose.Width = 96;
        btnClose.DialogResult = DialogResult.Cancel;
        var btnReload = CreateActionButton("Refresh Plans", ActiveNavBg, Color.White);
        btnReload.Dock = DockStyle.Left;
        btnReload.Width = 132;
        btnReload.Click += async (_, _) =>
        {
            await LoadSubscriptionsOverviewAsync();
            plans = (await api.GetMasterPlansAsync()).OfType<JsonObject>().OrderBy(x => x["planId"]?.ToString()).ToList();
            PopulateCards();
        };
        footer.Controls.AddRange([btnReload, btnClose]);

        dlg.CancelButton = btnClose;
        dlg.Controls.Add(cardsTable);
        dlg.Controls.Add(footer);
        dlg.Controls.Add(header);
        dlg.ShowDialog(this);
    }

    private static string FormatModuleFriendlyName(string moduleId) => moduleId.Trim() switch
    {
        "Customers" => "Manage Customers & Vehicles",
        "Inquiries" => "Manage Leads",
        "Appointments" => "Manage Appointments",
        "Followups" => "Manage Follow-ups & Feedback",
        "Complaints" => "Complaints & Resolution",
        "Feedback" => "Customer Satisfaction Feedback",
        "JobOrders" => "Manage Job Orders",
        "JobTasks" => "Update Service Progress",
        "Payments" => "Record Payments & Balances",
        "Services" => "Service Catalog & Pricing",
        "Insurance" => "Insurance Management",
        "Staff" => "Manage Staff Accounts",
        "Terms" => "Terms & Conditions",
        "Retentions" or "CustomerRetention" => "Manage Loyalty & Promotions",
        "Analytics" or "BusinessIntelligence" => "Business Intelligence & KPIs",
        "Reports" => "Analytical & Operational Reports",
        "BusinessActions" => "BI Action Plans & Approvals",
        "Branching" => "Multi-Branch Management",
        "BranchSpecificAccess" => "Branch-Specific Staff Scoping",
        "ConsolidatedAnalytics" => "Consolidated Multi-Branch Analytics",
        _ => moduleId
    };

    private async Task LoadBackupPageAsync()
    {
        await LoadSystemConfigAsync();
        try
        {
            var history = await api.GetBackupHistoryAsync();
            if (IsDisposed) return;
            var rows = history.OfType<JsonObject>().Select(h => new
            {
                SyncedAt = h["occurredAtUtc"] != null ? DateTime.Parse(h["occurredAtUtc"]!.ToString()).ToLocalTime().ToString("g") : "",
                Actor = h["actor"]?.ToString() ?? "",
                Action = h["action"]?.ToString() ?? "",
                Summary = h["reason"]?.ToString() ?? ""
            }).ToList();
            backupHistoryGrid.DataSource = rows;
            if (rows.Count > 0)
                lblBackupResult.Text = $"Last sync ({rows[0].SyncedAt}): {rows[0].Summary}";
        }
        catch { }
    }

    private async Task LoadAuditAsync()
    {
        try
        {
            string? sel = auditTenantFilter.SelectedItem?.ToString();
            string? tenantFilter = sel == "All Tenants" ? null : sel;
            var arr = await api.GetMasterAuditAsync(tenantFilter);
            cachedAuditRows = arr.OfType<JsonObject>().Select(item => new AuditLogRow(
                item["id"]?.GetValue<long>() ?? 0,
                item["tenantId"]?.GetValue<string>() ?? "",
                item["moduleId"]?.GetValue<string>() ?? "",
                item["action"]?.GetValue<string>() ?? "",
                item["reason"]?.GetValue<string>() ?? "",
                item["actor"]?.GetValue<string>() ?? "",
                item["occurredAtUtc"] != null ? DateTime.Parse(item["occurredAtUtc"]!.ToString()).ToLocalTime().ToString("g") : ""
            )).ToList();
            ApplyAuditFilter();
        }
        catch { }
    }

    private void ApplyAuditFilter()
    {
        string q = auditSearchBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(q))
        {
            auditGrid.DataSource = cachedAuditRows;
            return;
        }
        auditGrid.DataSource = cachedAuditRows.Where(r =>
            r.TenantId.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            r.Target.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            r.Action.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            r.Reason.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            r.Actor.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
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
        hdr.Controls.Add(new Label { Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, ForeColor = Color.White, Font = new Font("Segoe UI", 9.25F, FontStyle.Bold) });
        return hdr;
    }

    private static Panel CreateKpiCard(string titleText, Color accent, out Label valueLabel, out Label titleLabel)
    {
        var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(0) };
        card.Paint += DrawCardBorder;
        var stripe = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = accent };
        titleLabel = new Label { Text = titleText, Location = new Point(14, 12), AutoSize = true, UseMnemonic = false, Font = new Font("Segoe UI", 8.25F, FontStyle.Bold), ForeColor = RevCareTheme.TextSecondary };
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
            UseMnemonic = false,
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = bordered ? 1 : 0;
        if (bordered) b.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        void SyncEnabledVisuals()
        {
            if (b.Enabled)
            {
                b.BackColor = bg;
                b.ForeColor = fg;
                b.FlatAppearance.BorderSize = bordered ? 1 : 0;
                if (bordered) b.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
                b.Cursor = Cursors.Hand;
            }
            else
            {
                b.BackColor = Color.FromArgb(241, 245, 249);
                b.ForeColor = Color.FromArgb(148, 163, 184);
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
                b.Cursor = Cursors.Default;
            }
        }
        SyncEnabledVisuals();
        b.EnabledChanged += (_, _) => SyncEnabledVisuals();
        return b;
    }

    private static Button CreateDropdownActionButton(
        string text,
        Color bg,
        Color fg,
        bool bordered,
        params (string Label, Func<Task> Handler)[] items)
    {
        var b = CreateActionButton(text, bg, fg, bordered);
        var menu = new ContextMenuStrip { ShowImageMargin = false, Font = new Font("Segoe UI", 9F) };
        foreach (var item in items)
        {
            var mi = new ToolStripMenuItem(item.Label);
            var handler = item.Handler;
            mi.Click += async (_, _) => await handler();
            menu.Items.Add(mi);
        }
        b.Tag = menu;
        b.Click += (_, _) => menu.Show(b, new Point(0, b.Height));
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
            TabStop = true;
            AccessibleRole = AccessibleRole.CheckButton;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.StandardClick, true);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (Enabled && e.KeyCode is Keys.Space or Keys.Enter)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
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

    private enum SuperAdminChartKind { HorizontalBar, VerticalColumn, Donut, Funnel, RadialGauges, LineArea }
    private sealed record ChartBarItem(string Label, double Value, Color Color);

    private Panel CreateSuperAdminChartCard(
        string title,
        SuperAdminChartKind kind,
        List<ChartBarItem> items,
        bool isCurrency,
        bool isPercent,
        out ChartCanvas canvas,
        Padding margin) =>
        CreateSuperAdminChartCard(title, kind, items, isCurrency, isPercent, out canvas, out _, margin);

    private Panel CreateSuperAdminChartCard(
        string title,
        SuperAdminChartKind kind,
        List<ChartBarItem> items,
        bool isCurrency,
        bool isPercent,
        out ChartCanvas canvas,
        out Label titleLabel,
        Padding margin)
    {
        var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1), Margin = margin };
        card.Paint += DrawCardBorder;
        var hdr = new Panel { Dock = DockStyle.Top, Height = 26, BackColor = NavyHeader, Padding = new Padding(10, 0, 10, 0) };
        titleLabel = new Label
        {
            Text = title,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            AutoEllipsis = true,
            UseMnemonic = false
        };
        hdr.Controls.Add(titleLabel);
        var localCanvas = new ChartCanvas();
        localCanvas.Paint += (_, e) => DrawSuperAdminChart(e.Graphics, localCanvas.ClientRectangle, kind, items, isCurrency, isPercent);
        canvas = localCanvas;
        card.Controls.Add(localCanvas);
        card.Controls.Add(hdr);
        return card;
    }

    private sealed class ChartCanvas : Panel
    {
        public ChartCanvas()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Dock = DockStyle.Fill;
            BackColor = Color.White;
        }
    }

    private static string FormatChartValue(double value, bool isCurrency, bool isPercent) =>
        isCurrency
            ? $"₱{Math.Round(value):N0}"
            : isPercent
                ? $"{value:0.#}%"
                : value.ToString("N0");

    private static void DrawSuperAdminChart(Graphics g, Rectangle bounds, SuperAdminChartKind kind, List<ChartBarItem> items, bool isCurrency, bool isPercent)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Color.White);

        if (items.Count == 0 || bounds.Width < 120 || bounds.Height < 60)
        {
            using var emptyFont = new Font("Segoe UI", 8.5F);
            using var emptyBr = new SolidBrush(Color.FromArgb(148, 163, 184));
            using var sfEmpty = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("No chart data available", emptyFont, emptyBr, bounds, sfEmpty);
            return;
        }

        switch (kind)
        {
            case SuperAdminChartKind.VerticalColumn:
                DrawSuperAdminColumnChart(g, bounds, items, isCurrency, isPercent);
                break;
            case SuperAdminChartKind.Donut:
                DrawSuperAdminDonutChart(g, bounds, items, isCurrency, isPercent);
                break;
            case SuperAdminChartKind.Funnel:
                DrawSuperAdminFunnelChart(g, bounds, items);
                break;
            case SuperAdminChartKind.RadialGauges:
                DrawSuperAdminRadialGauges(g, bounds, items);
                break;
            case SuperAdminChartKind.LineArea:
                DrawSuperAdminLineAreaChart(g, bounds, items, isCurrency, isPercent);
                break;
            default:
                DrawSuperAdminBarChart(g, bounds, items, isCurrency, isPercent);
                break;
        }
    }

    private static void DrawSuperAdminLineAreaChart(Graphics g, Rectangle bounds, List<ChartBarItem> items, bool isCurrency, bool isPercent)
    {
        int padL = 22, padR = 22, padT = 24, padB = 26;
        int plotW = Math.Max(40, bounds.Width - padL - padR);
        int plotH = Math.Max(30, bounds.Height - padT - padB);
        double maxVal = isPercent ? 100.0 : Math.Max(1.0, items.Max(x => x.Value) * 1.15);

        using var gridPen = new Pen(Color.FromArgb(241, 245, 249));
        using var axisPen = new Pen(Color.FromArgb(203, 213, 225));
        using var valFont = new Font("Segoe UI", 7.75F, FontStyle.Bold);
        using var lblFont = new Font("Segoe UI", 7.5F);
        using var valBr = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var lblBr = new SolidBrush(Color.FromArgb(71, 85, 105));
        using var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        for (int step = 1; step <= 3; step++)
        {
            int gy = padT + (int)Math.Round(plotH * (1.0 - step / 3.0));
            g.DrawLine(gridPen, padL, gy, padL + plotW, gy);
        }
        int baseY = padT + plotH;
        g.DrawLine(axisPen, padL, baseY, padL + plotW, baseY);

        var pts = new PointF[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            float x = items.Count == 1
                ? padL + plotW / 2f
                : padL + (plotW * i / (float)(items.Count - 1));
            float y = padT + plotH - (float)(Math.Clamp(items[i].Value / maxVal, 0.0, 1.0) * plotH);
            pts[i] = new PointF(x, y);
        }

        Color lineColor = items[0].Color;
        if (pts.Length >= 2)
        {
            var areaPts = new PointF[pts.Length + 2];
            Array.Copy(pts, areaPts, pts.Length);
            areaPts[pts.Length] = new PointF(pts[^1].X, baseY);
            areaPts[pts.Length + 1] = new PointF(pts[0].X, baseY);
            using var areaBrush = new System.Drawing.Drawing2D.LinearGradientBrush(
                new Rectangle(padL, padT, plotW, Math.Max(1, plotH)),
                Color.FromArgb(65, lineColor),
                Color.FromArgb(8, lineColor),
                System.Drawing.Drawing2D.LinearGradientMode.Vertical);
            g.FillPolygon(areaBrush, areaPts);

            using var linePen = new Pen(lineColor, 2.4f) { LineJoin = System.Drawing.Drawing2D.LineJoin.Round };
            g.DrawLines(linePen, pts);
        }

        using var ptBrush = new SolidBrush(lineColor);
        using var ringPen = new Pen(Color.White, 2f);
        for (int i = 0; i < items.Count; i++)
        {
            var pt = pts[i];
            g.FillEllipse(ptBrush, pt.X - 4.5f, pt.Y - 4.5f, 9f, 9f);
            g.DrawEllipse(ringPen, pt.X - 4.5f, pt.Y - 4.5f, 9f, 9f);

            string vText = FormatChartValue(items[i].Value, isCurrency, isPercent);
            var valRect = new RectangleF(pt.X - 38f, Math.Max(2f, pt.Y - 21f), 76f, 15f);
            g.DrawString(vText, valFont, valBr, valRect, sfCenter);

            var lblRect = new RectangleF(pt.X - 36f, baseY + 4f, 72f, 18f);
            g.DrawString(items[i].Label, lblFont, lblBr, lblRect, sfCenter);
        }
    }

    private static void DrawSuperAdminColumnChart(Graphics g, Rectangle bounds, List<ChartBarItem> items, bool isCurrency, bool isPercent)
    {
        int padL = 12, padR = 12, padT = 22, padB = 26;
        int plotW = Math.Max(40, bounds.Width - padL - padR);
        int plotH = Math.Max(30, bounds.Height - padT - padB);
        double maxVal = isPercent ? 100.0 : Math.Max(1.0, items.Max(x => x.Value));

        using var gridPen = new Pen(Color.FromArgb(241, 245, 249));
        using var axisPen = new Pen(Color.FromArgb(203, 213, 225));
        using var valFont = new Font("Segoe UI", 7.75F, FontStyle.Bold);
        using var lblFont = new Font("Segoe UI", 7.75F);
        using var valBr = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var lblBr = new SolidBrush(Color.FromArgb(71, 85, 105));
        using var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        for (int step = 1; step <= 3; step++)
        {
            int gy = padT + (int)Math.Round(plotH * (1.0 - step / 3.0));
            g.DrawLine(gridPen, padL, gy, bounds.Width - padR, gy);
        }
        int baseY = padT + plotH;
        g.DrawLine(axisPen, padL, baseY, bounds.Width - padR, baseY);

        int slotW = plotW / items.Count;
        int colW = Math.Clamp((int)(slotW * 0.52), 20, 56);

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            int cx = padL + i * slotW + slotW / 2;
            double ratio = Math.Clamp(item.Value / maxVal, 0.0, 1.0);
            int colH = item.Value > 0 ? Math.Max(6, (int)Math.Round(plotH * ratio)) : 0;
            int x = cx - colW / 2;
            int y = baseY - colH;

            if (colH > 0)
            {
                using var br = new SolidBrush(item.Color);
                g.FillRectangle(br, x, y, colW, colH);
            }

            string valTxt = FormatChartValue(item.Value, isCurrency, isPercent);
            g.DrawString(valTxt, valFont, valBr, new RectangleF(cx - slotW / 2f, Math.Max(2, y - 16), slotW, 15), sfCenter);
            g.DrawString(item.Label, lblFont, lblBr, new RectangleF(cx - slotW / 2f, baseY + 4, slotW, 18), sfCenter);
        }
    }

    private static void DrawSuperAdminDonutChart(Graphics g, Rectangle bounds, List<ChartBarItem> items, bool isCurrency, bool isPercent)
    {
        double total = items.Sum(x => Math.Max(0.0, x.Value));
        int diameter = Math.Clamp(Math.Min(bounds.Height - 20, (int)(bounds.Width * (isCurrency ? 0.37 : 0.42))), 70, 124);
        int cx = 14 + diameter / 2;
        int cy = bounds.Height / 2;
        var outerRect = new Rectangle(cx - diameter / 2, cy - diameter / 2, diameter, diameter);
        int holeD = (int)(diameter * 0.56);
        var innerRect = new Rectangle(cx - holeD / 2, cy - holeD / 2, holeD, holeD);

        if (total <= 0)
        {
            using var ringBr = new SolidBrush(Color.FromArgb(226, 232, 240));
            g.FillEllipse(ringBr, outerRect);
        }
        else
        {
            float startAngle = -90f;
            for (int i = 0; i < items.Count; i++)
            {
                double v = Math.Max(0.0, items[i].Value);
                if (v <= 0) continue;
                float sweep = (float)(v / total * 360.0);
                using var br = new SolidBrush(items[i].Color);
                g.FillPie(br, outerRect, startAngle, sweep);
                using var sepPen = new Pen(Color.White, 2f);
                g.DrawPie(sepPen, outerRect, startAngle, sweep);
                startAngle += sweep;
            }
        }

        using var holeBr = new SolidBrush(Color.White);
        g.FillEllipse(holeBr, innerRect);

        using var totalFont = new Font("Segoe UI", 10F, FontStyle.Bold);
        using var subFont = new Font("Segoe UI", 7F);
        using var totalBr = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var subBr = new SolidBrush(Color.FromArgb(100, 116, 139));
        using var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(FormatChartValue(total, isCurrency, isPercent), totalFont, totalBr, new RectangleF(innerRect.X, innerRect.Y - 6, innerRect.Width, innerRect.Height), sfCenter);
        g.DrawString("Total", subFont, subBr, new RectangleF(innerRect.X, innerRect.Y + 12, innerRect.Width, innerRect.Height), sfCenter);

        // Right-hand legend
        int legX = outerRect.Right + 14;
        int legW = Math.Max(40, bounds.Width - legX - 8);
        int rowH = Math.Min(24, Math.Max(16, (bounds.Height - 12) / Math.Max(1, items.Count)));
        int legY = Math.Max(4, (bounds.Height - rowH * items.Count) / 2);

        using var legFont = new Font("Segoe UI", 8F);
        using var legValFont = new Font("Segoe UI", 8F, FontStyle.Bold);
        using var legBr = new SolidBrush(Color.FromArgb(51, 65, 85));
        using var sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        using var sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        int legValW = isCurrency ? 90 : 64;
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            int y = legY + i * rowH;
            using var dotBr = new SolidBrush(item.Color);
            g.FillEllipse(dotBr, legX, y + (rowH - 9) / 2, 9, 9);

            double pct = total > 0 ? item.Value / total * 100.0 : 0.0;
            string valText = isCurrency ? FormatChartValue(item.Value, true, false) : $"{item.Value:N0}";
            g.DrawString(item.Label, legFont, legBr, new RectangleF(legX + 14, y, Math.Max(20, legW - legValW - 14), rowH), sfLeft);
            g.DrawString($"{valText} ({pct:0}%)", legValFont, totalBr, new RectangleF(legX + legW - legValW, y, legValW, rowH), sfRight);
        }
    }

    private static void DrawSuperAdminFunnelChart(Graphics g, Rectangle bounds, List<ChartBarItem> items)
    {
        int padX = 12, padY = 8;
        int labelW = 76;
        int valueW = 46;
        int funnelLeft = padX + labelW + 4;
        int funnelW = Math.Max(50, bounds.Width - funnelLeft - valueW - padX);
        int rowStep = Math.Max(18, Math.Min(28, (bounds.Height - padY * 2) / items.Count));
        int barH = Math.Max(12, rowStep - 6);
        double maxVal = Math.Max(1.0, items.Max(x => x.Value));

        using var lblFont = new Font("Segoe UI", 7.75F, FontStyle.Bold);
        using var valFont = new Font("Segoe UI", 8F, FontStyle.Bold);
        using var lblBr = new SolidBrush(Color.FromArgb(51, 65, 85));
        using var valBr = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        using var sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            int y = padY + i * rowStep + (rowStep - barH) / 2;
            g.DrawString(item.Label, lblFont, lblBr, new RectangleF(padX, y, labelW, barH), sfLeft);

            double ratio = Math.Clamp(item.Value / maxVal, 0.0, 1.0);
            int w = item.Value > 0 ? Math.Max(16, (int)Math.Round(funnelW * ratio)) : 8;
            int x = funnelLeft + (funnelW - w) / 2;
            using var br = new SolidBrush(item.Color);
            g.FillRectangle(br, x, y, w, barH);

            g.DrawString(item.Value.ToString("N0"), valFont, valBr, new RectangleF(funnelLeft + funnelW + 4, y, valueW, barH), sfRight);
        }
    }

    private static void DrawSuperAdminRadialGauges(Graphics g, Rectangle bounds, List<ChartBarItem> items)
    {
        int count = Math.Min(4, items.Count);
        int cols = 2, rows = 2;
        int cellW = bounds.Width / cols;
        int cellH = bounds.Height / rows;
        int ringD = Math.Clamp(Math.Min(cellW - 20, cellH - 24), 34, 54);

        using var pctFont = new Font("Segoe UI", 8F, FontStyle.Bold);
        using var lblFont = new Font("Segoe UI", 7.5F);
        using var pctBr = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var lblBr = new SolidBrush(Color.FromArgb(71, 85, 105));
        using var trackPen = new Pen(Color.FromArgb(226, 232, 240), 6f);
        using var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        for (int i = 0; i < count; i++)
        {
            var item = items[i];
            int col = i % cols, row = i / cols;
            int cx = col * cellW + cellW / 2;
            int cy = row * cellH + (cellH - 16) / 2 + 2;
            var rect = new Rectangle(cx - ringD / 2, cy - ringD / 2, ringD, ringD);

            g.DrawArc(trackPen, rect, 0, 360);
            float sweep = (float)(Math.Clamp(item.Value, 0.0, 100.0) / 100.0 * 360.0);
            if (sweep > 0.5f)
            {
                using var arcPen = new Pen(item.Color, 6f) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
                g.DrawArc(arcPen, rect, -90f, sweep);
            }

            g.DrawString($"{item.Value:0}%", pctFont, pctBr, rect, sfCenter);
            g.DrawString(item.Label, lblFont, lblBr, new RectangleF(col * cellW + 4, rect.Bottom + 2, cellW - 8, 16), sfCenter);
        }
    }

    private static void DrawSuperAdminBarChart(Graphics g, Rectangle bounds, List<ChartBarItem> items, bool isCurrency, bool isPercent)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Color.White);

        if (items.Count == 0 || bounds.Width < 120 || bounds.Height < 60)
        {
            using var emptyFont = new Font("Segoe UI", 8.5F);
            using var emptyBr = new SolidBrush(Color.FromArgb(148, 163, 184));
            using var sfEmpty = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("No chart data available", emptyFont, emptyBr, bounds, sfEmpty);
            return;
        }

        int padLeft = 10, padRight = 10, padTop = 8, padBottom = 8;
        int labelWidth = Math.Clamp((int)(bounds.Width * 0.36), 88, 145);
        int valueWidth = isCurrency ? 72 : 48;
        int barAreaLeft = padLeft + labelWidth + 6;
        int barAreaWidth = Math.Max(40, bounds.Width - barAreaLeft - valueWidth - padRight);
        int availH = Math.Max(40, bounds.Height - padTop - padBottom);
        int rowStep = Math.Max(18, Math.Min(30, availH / items.Count));
        int barH = Math.Max(10, Math.Min(16, rowStep - 8));

        double maxVal = isPercent ? 100.0 : Math.Max(1.0, items.Max(x => x.Value));

        using var labelFont = new Font("Segoe UI", 8F);
        using var valFont = new Font("Segoe UI", 8F, FontStyle.Bold);
        using var labelBr = new SolidBrush(Color.FromArgb(51, 65, 85));
        using var valBr = new SolidBrush(Color.FromArgb(15, 23, 42));
        using var trackBr = new SolidBrush(Color.FromArgb(241, 245, 249));
        using var gridPen = new Pen(Color.FromArgb(226, 232, 240));
        using var sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
        using var sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        // Subtle vertical reference lines (0%, 50%, 100%)
        g.DrawLine(gridPen, barAreaLeft, padTop, barAreaLeft, padTop + rowStep * items.Count);
        g.DrawLine(gridPen, barAreaLeft + barAreaWidth / 2, padTop, barAreaLeft + barAreaWidth / 2, padTop + rowStep * items.Count);
        g.DrawLine(gridPen, barAreaLeft + barAreaWidth, padTop, barAreaLeft + barAreaWidth, padTop + rowStep * items.Count);

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            int y = padTop + i * rowStep + (rowStep - barH) / 2;

            var lblRect = new RectangleF(padLeft, y - 2, labelWidth, barH + 4);
            g.DrawString(item.Label, labelFont, labelBr, lblRect, sfLeft);

            var trackRect = new Rectangle(barAreaLeft, y, barAreaWidth, barH);
            g.FillRectangle(trackBr, trackRect);

            double ratio = Math.Clamp(item.Value / maxVal, 0.0, 1.0);
            int fillW = item.Value > 0 ? Math.Max(4, (int)Math.Round(barAreaWidth * ratio)) : 0;
            if (fillW > 0)
            {
                using var barBr = new SolidBrush(item.Color);
                g.FillRectangle(barBr, barAreaLeft, y, fillW, barH);
            }

            string txt = isCurrency
                ? RevCareTheme.FormatPeso(Math.Round(item.Value).ToString("0"), "₱0")
                : isPercent
                    ? $"{item.Value:0.#}%"
                    : item.Value.ToString("N0");
            var valRect = new RectangleF(barAreaLeft + barAreaWidth + 4, y - 2, valueWidth, barH + 4);
            g.DrawString(txt, valFont, valBr, valRect, sfRight);
        }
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
    private readonly TextBox idBox = new(), codeBox = new(), dbBox = new(), nameBox = new(), connBox = new();
    private readonly ComboBox planCombo = new(), cycleCombo = new();
    private readonly TextBox ownerFirstBox = new(), ownerLastBox = new(), ownerUserBox = new(), ownerPassBox = new();
    private readonly CheckBox chkAutoDb = new(), chkRecordPay = new(), chkUnlockIds = new();

    public string TenantId => idBox.Text.Trim().ToLowerInvariant();
    public string CompanyCode => codeBox.Text.Trim().ToUpperInvariant();
    public string DisplayName => nameBox.Text.Trim();
    public string ConnectionKey => connBox.Text.Trim();
    public string DatabaseName => dbBox.Text.Trim();
    public string SelectedPlanId => planCombo.SelectedItem is PlanChoice pc ? pc.PlanId : "PlanA";
    public string SelectedBillingCycle => cycleCombo.SelectedItem?.ToString() ?? "Monthly";
    public string OwnerFirstName => ownerFirstBox.Text.Trim();
    public string OwnerLastName => ownerLastBox.Text.Trim();
    public string OwnerUsername => ownerUserBox.Text.Trim();
    public string OwnerPassword => ownerPassBox.Text;
    public bool AutoProvisionDatabase => chkAutoDb.Checked;
    public bool RecordInitialPayment => chkRecordPay.Checked;

    private sealed record PlanChoice(string PlanId, string Label) { public override string ToString() => Label; }

    public RegisterTenantDialogForm(JsonObject? defaults = null, JsonArray? plans = null)
    {
        Text = "Register & Onboard New Tenant";
        ClientSize = new Size(640, 610);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9.25F);

        var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.FromArgb(30, 58, 95), Padding = new Padding(20, 10, 20, 8) };
        header.Controls.Add(new Label
        {
            Text = "Register & Onboard New Tenant",
            Location = new Point(20, 10),
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            UseMnemonic = false
        });
        header.Controls.Add(new Label
        {
            Text = "Create the organization, assign a subscription plan, provision its isolated DB, and create the initial Owner login.",
            Location = new Point(21, 36),
            AutoSize = true,
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.25F),
            UseMnemonic = false
        });

        var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(20, 12, 20, 10), BackColor = Color.White };

        string defId = defaults?["tenantId"]?.ToString() ?? "tenant-d";
        string defCode = defaults?["companyCode"]?.ToString() ?? "REVC-D";
        string defConn = defaults?["connectionKey"]?.ToString() ?? "TenantD";
        string defDb = defaults?["databaseName"]?.ToString() ?? "RevCare_TenantD";

        int y = 10;
        void AddSection(string title)
        {
            body.Controls.Add(new Label
            {
                Text = title.ToUpperInvariant(),
                Location = new Point(20, y),
                AutoSize = true,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(37, 99, 235),
                UseMnemonic = false
            });
            y += 20;
        }

        void AddFullField(string label, Control ctl, string? placeholder = null)
        {
            body.Controls.Add(new Label
            {
                Text = label,
                Location = new Point(20, y),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85),
                UseMnemonic = false
            });
            ctl.SetBounds(20, y + 19, 580, 26);
            if (ctl is TextBox tb && !string.IsNullOrWhiteSpace(placeholder))
                tb.PlaceholderText = placeholder;
            body.Controls.Add(ctl);
            y += 50;
        }

        void AddHalfPair(string lblLeft, Control ctlLeft, string lblRight, Control ctlRight)
        {
            body.Controls.Add(new Label { Text = lblLeft, Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 8.75F, FontStyle.Bold), ForeColor = Color.FromArgb(51, 65, 85), UseMnemonic = false });
            body.Controls.Add(new Label { Text = lblRight, Location = new Point(316, y), AutoSize = true, Font = new Font("Segoe UI", 8.75F, FontStyle.Bold), ForeColor = Color.FromArgb(51, 65, 85), UseMnemonic = false });
            ctlLeft.SetBounds(20, y + 19, 284, 26);
            ctlRight.SetBounds(316, y + 19, 284, 26);
            body.Controls.AddRange([ctlLeft, ctlRight]);
            y += 50;
        }

        AddSection("1. Organization & Subscription Plan");
        AddFullField("Business Display Name *", nameBox, "e.g., Metro Auto Care Center");

        planCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        if (plans is { Count: > 0 })
        {
            foreach (var p in plans.OfType<JsonObject>().OrderBy(x => x["planId"]?.ToString()))
            {
                string pid = p["planId"]?.ToString() ?? "PlanA";
                string pname = p["planName"]?.ToString() ?? pid;
                decimal mo = p["monthlyPrice"]?.GetValue<decimal>() ?? 0m;
                planCombo.Items.Add(new PlanChoice(pid, $"{pid} — {pname} (₱{mo:N0}/mo)"));
            }
        }
        if (planCombo.Items.Count == 0)
        {
            planCombo.Items.Add(new PlanChoice("PlanA", "PlanA — Transactions & Data Collection"));
            planCombo.Items.Add(new PlanChoice("PlanB", "PlanB — Professional BI & Analytics"));
            planCombo.Items.Add(new PlanChoice("PlanC", "PlanC — Enterprise Multi-Branch & Analytics"));
        }
        planCombo.SelectedIndex = 0;

        cycleCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        cycleCombo.Items.AddRange(["Monthly", "Annual"]);
        cycleCombo.SelectedIndex = 0;
        AddHalfPair("Subscription Plan *", planCombo, "Billing Cycle *", cycleCombo);

        chkRecordPay.Text = "Record initial subscription payment in SuperAdmin Income Ledger";
        chkRecordPay.Checked = true;
        chkRecordPay.AutoSize = true;
        chkRecordPay.Location = new Point(20, y);
        body.Controls.Add(chkRecordPay);
        y += 28;

        AddSection("2. Auto-Generated Identifiers & Database");
        idBox.Text = defId; idBox.ReadOnly = true; idBox.BackColor = Color.FromArgb(248, 250, 252);
        codeBox.Text = defCode; codeBox.ReadOnly = true; codeBox.BackColor = Color.FromArgb(248, 250, 252);
        AddHalfPair("Tenant ID (Auto)", idBox, "Company Code (Auto)", codeBox);

        connBox.Text = defConn; connBox.ReadOnly = true; connBox.BackColor = Color.FromArgb(248, 250, 252);
        dbBox.Text = defDb; dbBox.ReadOnly = true; dbBox.BackColor = Color.FromArgb(248, 250, 252);
        AddHalfPair("Connection Key (Auto)", connBox, "Isolated Database (Auto)", dbBox);

        chkUnlockIds.Text = "Customize auto-generated IDs";
        chkUnlockIds.AutoSize = true;
        chkUnlockIds.Location = new Point(20, y);
        chkUnlockIds.ForeColor = Color.FromArgb(100, 116, 139);
        chkUnlockIds.CheckedChanged += (_, _) =>
        {
            bool ro = !chkUnlockIds.Checked;
            Color bg = ro ? Color.FromArgb(248, 250, 252) : Color.White;
            foreach (var tb in new[] { idBox, codeBox, connBox, dbBox })
            {
                tb.ReadOnly = ro;
                tb.BackColor = bg;
            }
        };
        body.Controls.Add(chkUnlockIds);
        y += 28;

        AddSection("3. Initial Owner Account (Linked Immediately)");
        ownerFirstBox.PlaceholderText = "e.g., Juan";
        ownerLastBox.PlaceholderText = "e.g., Dela Cruz";
        AddHalfPair("Owner First Name *", ownerFirstBox, "Owner Last Name *", ownerLastBox);

        ownerUserBox.PlaceholderText = $"e.g., owner_{defId.Replace("tenant-", "")}";
        ownerPassBox.PlaceholderText = "Min 12 chars (upper, lower, number, symbol)";
        ownerPassBox.UseSystemPasswordChar = true;
        AddHalfPair("Owner Username *", ownerUserBox, "Initial Password *", ownerPassBox);

        chkAutoDb.Text = "Auto-create & migrate isolated SQL database now (Tenant starts 'Ready' for login)";
        chkAutoDb.Checked = true;
        chkAutoDb.AutoSize = true;
        chkAutoDb.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
        chkAutoDb.ForeColor = Color.FromArgb(15, 118, 110);
        chkAutoDb.Location = new Point(20, y);
        body.Controls.Add(chkAutoDb);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(20, 9, 20, 9) };
        footer.Paint += (_, pe) => { using var pen = new Pen(Color.FromArgb(224, 230, 238), 1); pe.Graphics.DrawLine(pen, 0, 0, footer.Width, 0); };

        var ok = new Button
        {
            Text = "Register & Onboard Tenant",
            DialogResult = DialogResult.OK,
            Dock = DockStyle.Right,
            Width = 195,
            BackColor = Color.FromArgb(37, 99, 235),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            UseMnemonic = false
        };
        ok.FlatAppearance.BorderSize = 0;
        ok.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(nameBox.Text)
                || string.IsNullOrWhiteSpace(idBox.Text)
                || string.IsNullOrWhiteSpace(connBox.Text)
                || string.IsNullOrWhiteSpace(ownerFirstBox.Text)
                || string.IsNullOrWhiteSpace(ownerLastBox.Text)
                || string.IsNullOrWhiteSpace(ownerUserBox.Text)
                || ownerPassBox.Text.Length < 12)
            {
                MessageBox.Show(
                    this,
                    "Please complete Business Display Name, Owner First & Last Name, Owner Username, and an Initial Password (minimum 12 characters).",
                    "Validation",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
            }
        };
        var cancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Dock = DockStyle.Right,
            Width = 88,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(51, 65, 85),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9F),
            Cursor = Cursors.Hand
        };
        cancel.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        var sp = new Panel { Dock = DockStyle.Right, Width = 8, BackColor = Color.Transparent };
        footer.Controls.AddRange([cancel, sp, ok]);

        Controls.Add(body);
        Controls.Add(footer);
        Controls.Add(header);
        AcceptButton = ok;
        CancelButton = cancel;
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
    private readonly TextBox userBox = new(), passBox = new(), firstBox = new(), lastBox = new();
    public string Username => userBox.Text.Trim();
    public string Password => passBox.Text;
    public string FirstName => firstBox.Text.Trim();
    public string LastName => lastBox.Text.Trim();
    public string OwnerDisplayName => $"{FirstName} {LastName}".Trim();

    public ProvisionOwnerDialogForm(string tenantId, string displayName)
    {
        Text = $"Add / Sync Owner — {displayName}";
        ClientSize = new Size(460, 355);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9.25F);

        var hdr = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Color.FromArgb(30, 58, 95), Padding = new Padding(18, 8, 18, 8) };
        hdr.Controls.Add(new Label
        {
            Text = "Add / Sync Owner Account",
            Location = new Point(18, 8),
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            UseMnemonic = false
        });
        hdr.Controls.Add(new Label
        {
            Text = $"{displayName} ({tenantId})",
            Location = new Point(19, 32),
            AutoSize = true,
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.5F),
            UseMnemonic = false
        });

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 12, 20, 8), BackColor = Color.White };
        int y = 12;
        void AddRow(string labelText, TextBox tb, bool isPass, string placeholder = "")
        {
            var lbl = new Label { Text = labelText, Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 8.75F, FontStyle.Bold), ForeColor = Color.FromArgb(51, 65, 85), UseMnemonic = false };
            tb.Location = new Point(20, y + 19);
            tb.Size = new Size(420, 26);
            tb.PlaceholderText = placeholder;
            if (isPass) tb.UseSystemPasswordChar = true;
            body.Controls.AddRange([lbl, tb]);
            y += 52;
        }
        AddRow("Owner First Name *", firstBox, false, "e.g., Juan");
        AddRow("Owner Last Name *", lastBox, false, "e.g., Dela Cruz");
        AddRow("Owner Username *", userBox, false, "e.g., co_owner");
        AddRow("Initial Password (min 12 chars) *", passBox, true, "Min 12 characters");

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(18, 9, 18, 9) };
        footer.Paint += (_, pe) => { using var pen = new Pen(Color.FromArgb(224, 230, 238), 1); pe.Graphics.DrawLine(pen, 0, 0, footer.Width, 0); };
        var ok = new Button { Text = "Provision Owner", DialogResult = DialogResult.OK, Dock = DockStyle.Right, Width = 142, BackColor = Color.FromArgb(124, 58, 237), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Cursor = Cursors.Hand };
        ok.FlatAppearance.BorderSize = 0;
        ok.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(firstBox.Text) || string.IsNullOrWhiteSpace(lastBox.Text) || string.IsNullOrWhiteSpace(userBox.Text) || passBox.Text.Length < 12)
            {
                MessageBox.Show(this, "First Name, Last Name, Username, and a 12+ character Password are required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
            }
        };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Dock = DockStyle.Right, Width = 84, BackColor = Color.White, ForeColor = Color.FromArgb(51, 65, 85), FlatStyle = FlatStyle.Flat };
        cancel.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        var sp = new Panel { Dock = DockStyle.Right, Width = 8, BackColor = Color.Transparent };
        footer.Controls.AddRange([cancel, sp, ok]);

        Controls.Add(body);
        Controls.Add(footer);
        Controls.Add(hdr);
        AcceptButton = ok;
        CancelButton = cancel;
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
