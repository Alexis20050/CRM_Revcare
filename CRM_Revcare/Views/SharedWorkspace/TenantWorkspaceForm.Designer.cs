using System.Windows.Forms;
using System.Drawing;

namespace CRM_Revcare_;

partial class TenantWorkspaceForm
{
    private System.ComponentModel.IContainer components;
    private Label heading, sessionLabel, jobSummary, status, emptyStateLabel;
    private Label brandBadgeLabel, brandTitleLabel, brandSubtitleLabel, sidebarRoleLabel;
    private Label tenantBadgeLabel, apiStatusLabel, pageTitleLabel, pageSubtitleLabel;
    private Panel sidebarPanel, sidebarHeaderPanel, sidebarFooter, mainHostPanel, topBarPanel, pageHeaderPanel, contentOuterPanel, contentCardPanel, topBarBorderPanel, cardBorderPanel;
    private Panel workshopContentHost, readinessStripPanel;
    private TableLayoutPanel readinessStripTable;
    private Panel readinessReadyPill, readinessWaitingPill, readinessUnassignedPill, readinessCompletePill;
    private TabControl workshopTabControl;
    private TabPage tabWorkshopJobs, tabStaffWorkload;
    private FlowLayoutPanel navigation, actions, staffToolbarFlow;
    private DataGridView records, jobsOverview;
    private SplitContainer workspace;
    private TextBox search, staffSearchBox;
    private ComboBox paymentStatusFilter, billingStatusFilter, insuranceStatusFilter, archiveStatusFilter, jobStatusFilter, taskStatusFilter, workshopViewMode, staffRoleFilter, branchFilter;
    private TableLayoutPanel workshopDashboardPanel;
    private Label cardJobsValue, cardPendingValue, cardOngoingValue, cardCompletedValue, cardReadyValue, cardWaitingValue, cardUnassignedValue, cardReadyCompleteValue;
    private Panel cardJobsPanel, cardPendingPanel, cardOngoingPanel, cardCompletedPanel;
    private Button viewAssignedWorkBtn, clearStaffFilterBtn, staffRefreshBtn;
    private DataGridView staffWorkloadGrid;
    private Button clearSearch, refresh, add, edit, archive, restoreBtn, progress, assign, convert, startTask, finishTask, lockBayBtn, allJobs, previewReceipt, printWorkOrder, viewTasksPopUp, logout, termsAcceptance, moreActionsBtn;
    private Button viewDetailsBtn, viewProfileBtn, manageVehiclesBtn, termsPolicyBtn, cancelJobBtn, cancellationsRefundsBtn, operationalReportBtn, reviewInsuranceBtn, recordInsurancePaymentBtn, appointmentsBtn, servicesCatalogBtn, manageBranchesBtn;
    private ContextMenuStrip moreActionsMenu;
    private RadioButton customersMenu, inquiriesMenu, appointmentsMenu, complaintsMenu, feedbackMenu, retentionsMenu, ordersMenu, tasksMenu, paymentsMenu, insuranceMenu, biMenu, actionsMenu, termsMenu, staffMenu, branchesMenu;
    private Label customersDivider, inquiriesDivider, appointmentsDivider, complaintsDivider, feedbackDivider, retentionsDivider, ordersDivider, tasksDivider, paymentsDivider, insuranceDivider, biDivider, actionsDivider, termsDivider, staffDivider, branchesDivider;
    private Label headerCustomerRelations, headerWorkshop, headerFinancial, headerAdmin;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        heading = new Label();
        sessionLabel = new Label();
        jobSummary = new Label();
        status = new Label();
        emptyStateLabel = new Label();
        brandBadgeLabel = new Label();
        brandTitleLabel = new Label();
        brandSubtitleLabel = new Label();
        sidebarRoleLabel = new Label();
        tenantBadgeLabel = new Label();
        apiStatusLabel = new Label();
        pageTitleLabel = new Label();
        pageSubtitleLabel = new Label();

        sidebarPanel = new BufferedPanel();
        sidebarHeaderPanel = new Panel();
        sidebarFooter = new Panel();
        mainHostPanel = new BufferedPanel();
        topBarPanel = new BufferedPanel();
        topBarBorderPanel = new Panel();
        pageHeaderPanel = new Panel();
        contentOuterPanel = new Panel();
        contentCardPanel = new BufferedPanel();
        cardBorderPanel = new Panel();

        navigation = new BufferedFlowLayoutPanel();
        actions = new BufferedFlowLayoutPanel();
        records = new BufferedDataGridView();
        jobsOverview = new BufferedDataGridView();
        workspace = new SplitContainer();
        search = new TextBox();

        SuspendLayout();

        // Hidden compatibility label (keeps designer/legacy title accessible if queried)
        heading.Name = "heading";
        heading.Visible = false;
        heading.Height = 0;
        heading.Text = "REVCARE AUTO HUB CRM - Main Transactions";

        // ── Sidebar (#0A1E46) ────────────────────────────────────────────────────────
        sidebarPanel.Name = "sidebarPanel";
        sidebarPanel.Dock = DockStyle.Left;
        sidebarPanel.Width = 264;
        sidebarPanel.BackColor = RevCareTheme.SidebarBg;

        sidebarHeaderPanel.Name = "sidebarHeaderPanel";
        sidebarHeaderPanel.Dock = DockStyle.Top;
        sidebarHeaderPanel.Height = 64;
        sidebarHeaderPanel.BackColor = RevCareTheme.SidebarBg;
        sidebarHeaderPanel.Padding = new Padding(14, 10, 14, 8);

        brandBadgeLabel.Name = "brandBadgeLabel";
        brandBadgeLabel.Location = new Point(12, 12);
        brandBadgeLabel.Size = new Size(38, 38);
        RevCareLogoRenderer.AttachBrandEmblem(brandBadgeLabel);

        brandTitleLabel.Name = "brandTitleLabel";
        brandTitleLabel.Text = "RevCare";
        brandTitleLabel.Font = new Font("Segoe UI", 12.5F, FontStyle.Bold);
        brandTitleLabel.ForeColor = Color.White;
        brandTitleLabel.Location = new Point(58, 11);
        brandTitleLabel.AutoSize = true;

        brandSubtitleLabel.Name = "brandSubtitleLabel";
        brandSubtitleLabel.Text = "AUTO HUB CRM";
        brandSubtitleLabel.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        brandSubtitleLabel.ForeColor = RevCareTheme.AccentSky;
        brandSubtitleLabel.Location = new Point(59, 34);
        brandSubtitleLabel.AutoSize = true;

        sidebarHeaderPanel.Controls.Add(brandBadgeLabel);
        sidebarHeaderPanel.Controls.Add(brandTitleLabel);
        sidebarHeaderPanel.Controls.Add(brandSubtitleLabel);

        sidebarFooter.Name = "sidebarFooter";
        sidebarFooter.Dock = DockStyle.Bottom;
        sidebarFooter.Height = 76;
        sidebarFooter.BackColor = Color.FromArgb(8, 22, 52);
        sidebarFooter.Padding = new Padding(12, 8, 12, 10);

        sidebarRoleLabel.Name = "sidebarRoleLabel";
        sidebarRoleLabel.Text = "Owner / Manager";
        sidebarRoleLabel.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        sidebarRoleLabel.ForeColor = Color.White;
        sidebarRoleLabel.Dock = DockStyle.Top;
        sidebarRoleLabel.Height = 24;

        logout = new Button();
        logout.Name = "logout";
        logout.Text = "Logout / Sign Out";
        logout.FlatStyle = FlatStyle.Flat;
        logout.FlatAppearance.BorderSize = 1;
        logout.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
        logout.FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 99, 235);
        logout.BackColor = Color.FromArgb(30, 46, 68);
        logout.ForeColor = Color.White;
        logout.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        logout.TextAlign = ContentAlignment.MiddleCenter;
        logout.Dock = DockStyle.Bottom;
        logout.Height = 32;
        logout.Cursor = Cursors.Hand;

        sidebarFooter.Controls.Add(logout);
        sidebarFooter.Controls.Add(sidebarRoleLabel);

        navigation.Name = "navigation";
        navigation.Dock = DockStyle.Fill;
        navigation.BackColor = RevCareTheme.SidebarBg;
        navigation.Padding = new Padding(12, 4, 12, 6);
        navigation.FlowDirection = FlowDirection.TopDown;
        navigation.WrapContents = false;
        navigation.AutoScroll = true;

        headerCustomerRelations = new Label();
        InitSectionHeader(navigation, headerCustomerRelations, "headerCustomerRelations", "CUSTOMER RELATIONS", 4);

        customersMenu = new RadioButton(); customersDivider = new Label();
        InitNavButton(navigation, customersMenu, customersDivider, "customersMenu");

        inquiriesMenu = new RadioButton(); inquiriesDivider = new Label();
        InitNavButton(navigation, inquiriesMenu, inquiriesDivider, "inquiriesMenu");

        appointmentsMenu = new RadioButton(); appointmentsDivider = new Label();
        InitNavButton(navigation, appointmentsMenu, appointmentsDivider, "appointmentsMenu");

        complaintsMenu = new RadioButton(); complaintsDivider = new Label();
        InitNavButton(navigation, complaintsMenu, complaintsDivider, "complaintsMenu");

        feedbackMenu = new RadioButton(); feedbackDivider = new Label();
        InitNavButton(navigation, feedbackMenu, feedbackDivider, "feedbackMenu");

        retentionsMenu = new RadioButton(); retentionsDivider = new Label();
        InitNavButton(navigation, retentionsMenu, retentionsDivider, "retentionsMenu");

        headerWorkshop = new Label();
        InitSectionHeader(navigation, headerWorkshop, "headerWorkshop", "WORKSHOP", 8);

        ordersMenu = new RadioButton(); ordersDivider = new Label();
        InitNavButton(navigation, ordersMenu, ordersDivider, "ordersMenu");

        tasksMenu = new RadioButton(); tasksDivider = new Label();
        InitNavButton(navigation, tasksMenu, tasksDivider, "tasksMenu");

        headerFinancial = new Label();
        InitSectionHeader(navigation, headerFinancial, "headerFinancial", "FINANCIAL", 8);

        paymentsMenu = new RadioButton(); paymentsDivider = new Label();
        InitNavButton(navigation, paymentsMenu, paymentsDivider, "paymentsMenu");

        insuranceMenu = new RadioButton(); insuranceDivider = new Label();
        InitNavButton(navigation, insuranceMenu, insuranceDivider, "insuranceMenu");

        headerAdmin = new Label();
        InitSectionHeader(navigation, headerAdmin, "headerAdmin", "ADMINISTRATION", 8);

        biMenu = new RadioButton(); biDivider = new Label();
        InitNavButton(navigation, biMenu, biDivider, "biMenu");

        actionsMenu = new RadioButton(); actionsDivider = new Label();
        InitNavButton(navigation, actionsMenu, actionsDivider, "actionsMenu");

        termsMenu = new RadioButton(); termsDivider = new Label();
        InitNavButton(navigation, termsMenu, termsDivider, "termsMenu");

        staffMenu = new RadioButton(); staffDivider = new Label();
        InitNavButton(navigation, staffMenu, staffDivider, "staffMenu");

        branchesMenu = new RadioButton(); branchesDivider = new Label();
        InitNavButton(navigation, branchesMenu, branchesDivider, "branchesMenu");

        sidebarPanel.Controls.Add(navigation);
        sidebarPanel.Controls.Add(sidebarHeaderPanel);
        sidebarPanel.Controls.Add(sidebarFooter);

        // ── Main Host Panel (#F5F7FA) ────────────────────────────────────────────────
        mainHostPanel.Name = "mainHostPanel";
        mainHostPanel.Dock = DockStyle.Fill;
        mainHostPanel.BackColor = Color.FromArgb(245, 247, 250);

        // Top Bar (compact)
        topBarPanel.Name = "topBarPanel";
        topBarPanel.Dock = DockStyle.Top;
        topBarPanel.Height = 34;
        topBarPanel.BackColor = Color.White;
        topBarPanel.Padding = new Padding(20, 0, 20, 0);

        topBarBorderPanel.Dock = DockStyle.Bottom;
        topBarBorderPanel.Height = 1;
        topBarBorderPanel.BackColor = Color.FromArgb(220, 227, 235);

        tenantBadgeLabel.Name = "tenantBadgeLabel";
        tenantBadgeLabel.Text = "RevCare Auto Hub   |   Tenant A";
        tenantBadgeLabel.Dock = DockStyle.Left;
        tenantBadgeLabel.AutoSize = true;
        tenantBadgeLabel.TextAlign = ContentAlignment.MiddleLeft;
        tenantBadgeLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        tenantBadgeLabel.ForeColor = Color.FromArgb(30, 41, 59);
        tenantBadgeLabel.Padding = new Padding(0, 7, 0, 0);

        apiStatusLabel.Name = "apiStatusLabel";
        apiStatusLabel.Text = "●  Checking API...";
        apiStatusLabel.Dock = DockStyle.Right;
        apiStatusLabel.AutoSize = true;
        apiStatusLabel.TextAlign = ContentAlignment.MiddleRight;
        apiStatusLabel.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
        apiStatusLabel.ForeColor = Color.FromArgb(22, 128, 61);
        apiStatusLabel.Padding = new Padding(0, 8, 0, 0);

        topBarPanel.Controls.Add(apiStatusLabel);
        topBarPanel.Controls.Add(tenantBadgeLabel);
        topBarPanel.Controls.Add(topBarBorderPanel);

        // Page Header (compact)
        pageHeaderPanel.Name = "pageHeaderPanel";
        pageHeaderPanel.Dock = DockStyle.Top;
        pageHeaderPanel.Size = new Size(1008, 48);
        pageHeaderPanel.BackColor = Color.FromArgb(245, 247, 250);
        pageHeaderPanel.Padding = new Padding(20, 4, 20, 4);

        pageTitleLabel.Name = "pageTitleLabel";
        pageTitleLabel.Text = "Main Transactions";
        pageTitleLabel.UseMnemonic = false;
        pageTitleLabel.Font = new Font("Segoe UI", 16.5F, FontStyle.Bold);
        pageTitleLabel.ForeColor = Color.FromArgb(30, 41, 59);
        pageTitleLabel.Location = new Point(20, 4);
        pageTitleLabel.AutoSize = true;

        pageSubtitleLabel.Name = "pageSubtitleLabel";
        pageSubtitleLabel.Text = "Manage customer transactions and service operations.";
        pageSubtitleLabel.Font = new Font("Segoe UI", 8.75F);
        pageSubtitleLabel.ForeColor = Color.FromArgb(100, 116, 139);
        pageSubtitleLabel.Location = new Point(22, 32);
        pageSubtitleLabel.AutoSize = true;
        pageSubtitleLabel.UseMnemonic = false;

        add = new Button();
        add.Name = "add";
        add.Text = "+ New Record";
        add.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        add.Location = new Point(836, 9);
        add.Size = new Size(152, 34);
        add.BackColor = Color.FromArgb(37, 99, 235);
        add.ForeColor = Color.White;
        add.Font = new Font("Segoe UI", 9.25F, FontStyle.Bold);
        add.FlatStyle = FlatStyle.Flat;
        add.FlatAppearance.BorderSize = 0;
        add.FlatAppearance.MouseOverBackColor = Color.FromArgb(29, 78, 216);
        add.Cursor = Cursors.Hand;

        pageHeaderPanel.Controls.Add(pageTitleLabel);
        pageHeaderPanel.Controls.Add(pageSubtitleLabel);
        pageHeaderPanel.Controls.Add(add);

        // Outer content padding & white card container
        contentOuterPanel.Name = "contentOuterPanel";
        contentOuterPanel.Dock = DockStyle.Fill;
        contentOuterPanel.BackColor = Color.FromArgb(245, 247, 250);
        contentOuterPanel.Padding = new Padding(20, 4, 20, 8);

        contentCardPanel.Name = "contentCardPanel";
        contentCardPanel.Dock = DockStyle.Fill;
        contentCardPanel.BackColor = Color.White;
        contentCardPanel.Padding = new Padding(1);

        cardBorderPanel.Dock = DockStyle.Top;
        cardBorderPanel.Height = 1;
        cardBorderPanel.BackColor = Color.FromArgb(220, 227, 235);

        // Toolbar / Filter Bar
        actions.Name = "actions";
        actions.Dock = DockStyle.Top;
        actions.AutoSize = true;
        actions.Padding = new Padding(12, 8, 12, 8);
        actions.MinimumSize = new Size(0, 48);
        actions.BackColor = Color.White;

        search.Name = "search";
        search.Width = 175;
        search.Font = new Font("Segoe UI", 9.25F);
        search.Margin = new Padding(0, 4, 6, 4);
        search.PlaceholderText = "Search records...";

        clearSearch = new Button { Name = "clearSearch", Text = "Reset Filters" };
        refresh = new Button { Name = "refresh", Text = "↻" };

        paymentStatusFilter = new ComboBox { Name = "paymentStatusFilter", DropDownStyle = ComboBoxStyle.DropDownList, Width = 136, Font = new Font("Segoe UI", 9F), Margin = new Padding(2, 4, 6, 4), Visible = false };
        branchFilter = new ComboBox { Name = "branchFilter", DropDownStyle = ComboBoxStyle.DropDownList, Width = 152, Font = new Font("Segoe UI", 9F), Margin = new Padding(2, 4, 6, 4), Visible = false };
        billingStatusFilter = new ComboBox { Name = "billingStatusFilter", DropDownStyle = ComboBoxStyle.DropDownList, Width = 136, Font = new Font("Segoe UI", 9F), Margin = new Padding(2, 4, 6, 4), Visible = false };
        insuranceStatusFilter = new ComboBox { Name = "insuranceStatusFilter", DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, Font = new Font("Segoe UI", 9F), Margin = new Padding(2, 4, 6, 4), Visible = false };
        archiveStatusFilter = new ComboBox { Name = "archiveStatusFilter", DropDownStyle = ComboBoxStyle.DropDownList, Width = 122, Font = new Font("Segoe UI", 9F), Margin = new Padding(2, 4, 6, 4), Visible = false };
        archiveStatusFilter.Items.AddRange(new object[] { "Active Only", "Archived Only", "All Records" });
        archiveStatusFilter.SelectedIndex = 0;
        jobStatusFilter = new ComboBox { Name = "jobStatusFilter", DropDownStyle = ComboBoxStyle.DropDownList, Width = 124, Font = new Font("Segoe UI", 9F), Margin = new Padding(2, 4, 6, 4), Visible = false };
        taskStatusFilter = new ComboBox { Name = "taskStatusFilter", DropDownStyle = ComboBoxStyle.DropDownList, Width = 112, Font = new Font("Segoe UI", 9F), Margin = new Padding(2, 4, 6, 4), Visible = false };
        workshopViewMode = new ComboBox { Name = "workshopViewMode", DropDownStyle = ComboBoxStyle.DropDownList, Width = 112, Font = new Font("Segoe UI", 9F), Margin = new Padding(2, 4, 6, 4), Visible = false };

        edit = new Button { Name = "edit", Text = "Edit" };
        viewDetailsBtn = new Button { Name = "viewDetailsBtn", Text = "View Details", Visible = false };
        viewProfileBtn = new Button { Name = "viewProfileBtn", Text = "View Profile", Visible = false };
        manageVehiclesBtn = new Button { Name = "manageVehiclesBtn", Text = "Manage Vehicles", Visible = false };
        archive = new Button { Name = "archive", Text = "Archive" };
        restoreBtn = new Button { Name = "restoreBtn", Text = "Restore", Visible = false };
        progress = new Button { Name = "progress", Text = "Update Job" };
        assign = new Button { Name = "assign", Text = "Assign Mechanic" };
        convert = new Button { Name = "convert", Text = "Convert to Job" };
        termsPolicyBtn = new Button { Name = "termsPolicyBtn", Text = "Terms & Policy", UseMnemonic = false, Visible = false };
        termsAcceptance = new Button { Name = "termsAcceptance", Text = "Accept Terms", Visible = false };
        cancelJobBtn = new Button { Name = "cancelJobBtn", Text = "Cancel Job", Visible = false };
        cancellationsRefundsBtn = new Button { Name = "cancellationsRefundsBtn", Text = "Cancellations & Refunds", UseMnemonic = false, Visible = false };
        operationalReportBtn = new Button { Name = "operationalReportBtn", Text = "Operational Report", Visible = false };
        reviewInsuranceBtn = new Button { Name = "reviewInsuranceBtn", Text = "Review Claim", Visible = false };
        recordInsurancePaymentBtn = new Button { Name = "recordInsurancePaymentBtn", Text = "Record Insurer Payment", Visible = false };
        appointmentsBtn = new Button { Name = "appointmentsBtn", Text = "Appointments", Visible = false };
        servicesCatalogBtn = new Button { Name = "servicesCatalogBtn", Text = "Services & Pricing", UseMnemonic = false, Visible = false };
        manageBranchesBtn = new Button { Name = "manageBranchesBtn", Text = "Manage Branches", UseMnemonic = false, Visible = false };
        startTask = new Button { Name = "startTask", Text = "Start Task" };
        finishTask = new Button { Name = "finishTask", Text = "Mark Task Done" };
        lockBayBtn = new Button { Name = "lockBayBtn", Text = "Lock Bay", Visible = false };
        allJobs = new Button { Name = "allJobs", Text = "All Jobs", Visible = false };
        previewReceipt = new Button { Name = "previewReceipt", Text = "View Receipt", Visible = false };
        printWorkOrder = new Button { Name = "printWorkOrder", Text = "Work Order Copy", Visible = false };
        viewTasksPopUp = new Button { Name = "viewTasksPopUp", Text = "View Service Tasks", Visible = false };
        moreActionsBtn = new Button { Name = "moreActionsBtn", Text = "More Actions ▾", Visible = false };
        moreActionsMenu = new ContextMenuStrip(components) { Name = "moreActionsMenu" };

        SetupSecondaryButton(clearSearch, 84);
        SetupSecondaryButton(refresh, 34);
        refresh.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        refresh.Padding = new Padding(0);
        SetupSecondaryButton(viewDetailsBtn, 84);
        SetupSecondaryButton(edit, 68);
        SetupSecondaryButton(viewProfileBtn, 96);
        SetupSecondaryButton(manageVehiclesBtn, 118);
        SetupDangerButton(archive, 82);
        SetupSuccessButton(restoreBtn, 78);
        SetupSecondaryButton(progress, 90);
        SetupSecondaryButton(assign, 104);
        SetupSecondaryButton(convert, 108);
        SetupSecondaryButton(termsPolicyBtn, 110);
        SetupSecondaryButton(termsAcceptance, 100);
        SetupDangerButton(cancelJobBtn, 94);
        SetupSecondaryButton(cancellationsRefundsBtn, 154);
        SetupSecondaryButton(operationalReportBtn, 134);
        SetupSecondaryButton(reviewInsuranceBtn, 108);
        SetupSuccessButton(recordInsurancePaymentBtn, 162);
        SetupSecondaryButton(appointmentsBtn, 110);
        SetupSecondaryButton(servicesCatalogBtn, 134);
        SetupSecondaryButton(manageBranchesBtn, 130);
        SetupSuccessButton(startTask, 88);
        SetupSuccessButton(finishTask, 110);
        SetupSecondaryButton(lockBayBtn, 86);
        SetupSecondaryButton(allJobs, 76);
        SetupSecondaryButton(previewReceipt, 96);
        SetupSecondaryButton(printWorkOrder, 120);
        SetupSecondaryButton(viewTasksPopUp, 136);
        viewTasksPopUp.BackColor = Color.FromArgb(37, 99, 235);
        viewTasksPopUp.ForeColor = Color.White;
        viewTasksPopUp.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
        viewTasksPopUp.FlatAppearance.BorderSize = 0;
        viewTasksPopUp.FlatAppearance.MouseOverBackColor = Color.FromArgb(29, 78, 216);
        SetupSecondaryButton(moreActionsBtn, 112);

        actions.Controls.AddRange(new Control[]
        {
            search,
            paymentStatusFilter, billingStatusFilter, insuranceStatusFilter, archiveStatusFilter, jobStatusFilter, branchFilter,
            clearSearch, refresh,
            viewTasksPopUp, viewDetailsBtn, edit, viewProfileBtn, manageVehiclesBtn,
            archive, restoreBtn, progress, assign, convert,
            termsPolicyBtn, termsAcceptance, cancelJobBtn, cancellationsRefundsBtn, operationalReportBtn,
            reviewInsuranceBtn, recordInsurancePaymentBtn, appointmentsBtn, servicesCatalogBtn, manageBranchesBtn,
            startTask, finishTask, lockBayBtn, allJobs,
            previewReceipt, printWorkOrder, moreActionsBtn
        });

        // Workspace SplitContainer + Grids
        workspace.Name = "workspace";
        workspace.Dock = DockStyle.Fill;
        workspace.Orientation = Orientation.Horizontal;
        workspace.Panel1Collapsed = true;
        workspace.Size = new Size(920, 480);
        workspace.SplitterDistance = 150;
        workspace.Panel1MinSize = 80;
        workspace.Panel2MinSize = 140;
        workspace.BackColor = Color.FromArgb(220, 227, 235);
        workspace.SplitterWidth = 4;

        emptyStateLabel.Name = "emptyStateLabel";
        emptyStateLabel.Text = "No records found.";
        emptyStateLabel.Dock = DockStyle.Fill;
        emptyStateLabel.TextAlign = ContentAlignment.MiddleCenter;
        emptyStateLabel.Font = new Font("Segoe UI", 10.5F);
        emptyStateLabel.ForeColor = Color.FromArgb(100, 116, 139);
        emptyStateLabel.Visible = false;

        jobSummary.Name = "jobSummary";
        jobSummary.Dock = DockStyle.Top;
        jobSummary.Height = 36;
        jobSummary.Padding = new Padding(12, 8, 12, 6);
        jobSummary.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        jobSummary.ForeColor = Color.FromArgb(30, 41, 59);
        jobSummary.BackColor = Color.FromArgb(248, 250, 252);

        jobsOverview.Name = "jobsOverview";
        jobsOverview.Dock = DockStyle.Fill;
        records.Name = "records";
        records.Dock = DockStyle.Fill;

        StyleGridInit(records);
        StyleGridInit(jobsOverview);

        // 4 Compact Summary Cards (single row)
        workshopDashboardPanel = new TableLayoutPanel
        {
            Name = "workshopDashboardPanel",
            Dock = DockStyle.Top,
            Height = 64,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Color.FromArgb(245, 247, 250),
            Padding = new Padding(0, 2, 0, 6),
            Visible = false
        };
        for (int c = 0; c < 4; c++)
            workshopDashboardPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        workshopDashboardPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        cardJobsValue = new Label();
        cardPendingValue = new Label();
        cardOngoingValue = new Label();
        cardCompletedValue = new Label();
        cardReadyValue = new Label();
        cardWaitingValue = new Label();
        cardUnassignedValue = new Label();
        cardReadyCompleteValue = new Label();

        cardJobsPanel = InitDashboardCard(workshopDashboardPanel, 0, "Active Job Orders", cardJobsValue, Color.FromArgb(30, 41, 59));
        cardPendingPanel = InitDashboardCard(workshopDashboardPanel, 1, "Pending Tasks", cardPendingValue, Color.FromArgb(183, 121, 31));
        cardOngoingPanel = InitDashboardCard(workshopDashboardPanel, 2, "Ongoing Tasks", cardOngoingValue, Color.FromArgb(37, 99, 235));
        cardCompletedPanel = InitDashboardCard(workshopDashboardPanel, 3, "Completed Tasks", cardCompletedValue, Color.FromArgb(22, 128, 61));

        // Compact Readiness Indicator Strip
        readinessStripPanel = new BufferedPanel
        {
            Name = "readinessStripPanel",
            Dock = DockStyle.Top,
            Height = 32,
            BackColor = Color.FromArgb(245, 247, 250),
            Padding = new Padding(0, 0, 0, 6),
            Visible = false
        };
        var readinessCard = new BufferedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(8, 2, 8, 2)
        };
        readinessCard.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(220, 227, 235), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, readinessCard.Width - 1, readinessCard.Height - 1);
        };
        readinessStripTable = new TableLayoutPanel
        {
            Name = "readinessStripTable",
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Color.White
        };
        for (int c = 0; c < 4; c++)
            readinessStripTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        readinessStripTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        readinessReadyPill = InitReadinessPill(readinessStripTable, 0, "Ready to Start", cardReadyValue, Color.FromArgb(37, 99, 235));
        readinessWaitingPill = InitReadinessPill(readinessStripTable, 1, "Waiting for Job Start", cardWaitingValue, Color.FromArgb(183, 121, 31));
        readinessUnassignedPill = InitReadinessPill(readinessStripTable, 2, "Unassigned Required Tasks", cardUnassignedValue, Color.FromArgb(185, 28, 28));
        readinessCompletePill = InitReadinessPill(readinessStripTable, 3, "Jobs Ready for Completion", cardReadyCompleteValue, Color.FromArgb(22, 128, 61));

        readinessCard.Controls.Add(readinessStripTable);
        readinessStripPanel.Controls.Add(readinessCard);

        // Staff Workload Tab Controls (LeadMechanic only)
        workshopTabControl = new TabControl
        {
            Name = "workshopTabControl",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
            Visible = false
        };
        tabWorkshopJobs = new TabPage("Workshop Jobs") { Name = "tabWorkshopJobs", BackColor = Color.White, Padding = new Padding(0) };
        tabStaffWorkload = new TabPage("Staff Workload") { Name = "tabStaffWorkload", BackColor = Color.White, Padding = new Padding(0) };

        staffToolbarFlow = new BufferedFlowLayoutPanel
        {
            Name = "staffToolbarFlow",
            Dock = DockStyle.Top,
            Height = 46,
            BackColor = Color.White,
            Padding = new Padding(12, 6, 12, 6),
            WrapContents = false
        };
        staffSearchBox = new TextBox
        {
            Name = "staffSearchBox",
            Width = 210,
            Font = new Font("Segoe UI", 9.25F),
            Margin = new Padding(0, 4, 8, 4),
            PlaceholderText = "Search employee name..."
        };
        staffRoleFilter = new ComboBox
        {
            Name = "staffRoleFilter",
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 170,
            Font = new Font("Segoe UI", 9F),
            Margin = new Padding(0, 4, 8, 4)
        };
        staffRoleFilter.Items.AddRange(new object[] { "All Roles", "Lead Mechanic", "Automotive Mechanic", "Detailing Technician" });
        staffRoleFilter.SelectedIndex = 0;

        viewAssignedWorkBtn = new Button { Name = "viewAssignedWorkBtn", Text = "View Assigned Work" };
        SetupSecondaryButton(viewAssignedWorkBtn, 142);
        viewAssignedWorkBtn.BackColor = Color.FromArgb(37, 99, 235);
        viewAssignedWorkBtn.ForeColor = Color.White;
        viewAssignedWorkBtn.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        viewAssignedWorkBtn.FlatAppearance.BorderSize = 0;

        clearStaffFilterBtn = new Button { Name = "clearStaffFilterBtn", Text = "All Staff" };
        SetupSecondaryButton(clearStaffFilterBtn, 96);

        staffRefreshBtn = new Button { Name = "staffRefreshBtn", Text = "Refresh" };
        SetupSecondaryButton(staffRefreshBtn, 82);

        staffToolbarFlow.Controls.AddRange(new Control[] { staffSearchBox, staffRoleFilter, viewAssignedWorkBtn, clearStaffFilterBtn, staffRefreshBtn });

        staffWorkloadGrid = new BufferedDataGridView
        {
            Name = "staffWorkloadGrid",
            Dock = DockStyle.Fill
        };
        StyleGridInit(staffWorkloadGrid);

        tabStaffWorkload.Controls.Add(staffWorkloadGrid);
        tabStaffWorkload.Controls.Add(staffToolbarFlow);
        workshopTabControl.TabPages.Add(tabWorkshopJobs);
        workshopTabControl.TabPages.Add(tabStaffWorkload);

        workshopContentHost = new BufferedPanel
        {
            Name = "workshopContentHost",
            Dock = DockStyle.Fill,
            BackColor = Color.White
        };

        workspace.Panel1.Controls.Add(jobsOverview);
        workspace.Panel2.Controls.Add(records);
        workspace.Panel2.Controls.Add(emptyStateLabel);
        workspace.Panel2.Controls.Add(jobSummary);

        status.Name = "status";
        status.Dock = DockStyle.Bottom;
        status.Height = 26;
        status.Padding = new Padding(12, 4, 12, 4);
        status.Font = new Font("Segoe UI", 8.5F);
        status.BackColor = Color.FromArgb(248, 250, 252);
        status.ForeColor = Color.FromArgb(100, 116, 139);

        workshopContentHost.Controls.Add(workspace);
        workshopContentHost.Controls.Add(status);
        workshopContentHost.Controls.Add(actions);

        contentCardPanel.Controls.Add(workshopContentHost);
        contentCardPanel.Controls.Add(workshopTabControl);
        contentCardPanel.Controls.Add(cardBorderPanel);
        contentOuterPanel.Controls.Add(contentCardPanel);
        contentOuterPanel.Controls.Add(readinessStripPanel);
        contentOuterPanel.Controls.Add(workshopDashboardPanel);

        sessionLabel.Name = "sessionLabel";
        sessionLabel.Dock = DockStyle.Bottom;
        sessionLabel.Height = 32;
        sessionLabel.TextAlign = ContentAlignment.MiddleLeft;
        sessionLabel.AutoEllipsis = true;
        sessionLabel.UseMnemonic = false;
        sessionLabel.Padding = new Padding(24, 0, 24, 0);
        sessionLabel.Font = new Font("Segoe UI", 8.25F);
        sessionLabel.BackColor = Color.FromArgb(245, 247, 250);
        sessionLabel.ForeColor = Color.FromArgb(100, 116, 139);

        mainHostPanel.Controls.Add(contentOuterPanel);
        mainHostPanel.Controls.Add(pageHeaderPanel);
        mainHostPanel.Controls.Add(topBarPanel);
        mainHostPanel.Controls.Add(sessionLabel);

        Controls.Add(mainHostPanel);
        Controls.Add(sidebarPanel);
        Controls.Add(heading);

        AutoScaleMode = AutoScaleMode.Font;
        Font = new Font("Segoe UI", 9.5F);
        BackColor = Color.FromArgb(245, 247, 250);
        ClientSize = new Size(1240, 740);
        MinimumSize = new Size(980, 620);

        ResumeLayout(false);
        PerformLayout();
    }

    private static Panel InitDashboardCard(TableLayoutPanel parent, int col, string caption, Label valueLabel, Color accentColor)
    {
        var card = new BufferedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Margin = new Padding(col == 0 ? 0 : 4, 0, col == 3 ? 0 : 4, 0),
            Padding = new Padding(12, 6, 12, 6),
            Cursor = Cursors.Hand
        };
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(220, 227, 235), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };
        valueLabel.Text = "0";
        valueLabel.Dock = DockStyle.Top;
        valueLabel.Height = 30;
        valueLabel.Font = new Font("Segoe UI Semibold", 19F, FontStyle.Bold);
        valueLabel.ForeColor = accentColor;
        valueLabel.TextAlign = ContentAlignment.MiddleLeft;
        valueLabel.Cursor = Cursors.Hand;

        var title = new Label
        {
            Text = caption,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9F),
            ForeColor = Color.FromArgb(100, 116, 139),
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand
        };
        card.Controls.Add(title);
        card.Controls.Add(valueLabel);
        parent.Controls.Add(card, col, 0);
        return card;
    }

    private static Panel InitReadinessPill(TableLayoutPanel parent, int col, string caption, Label valueLabel, Color accentColor)
    {
        var pill = new BufferedPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Margin = new Padding(4, 0, 4, 0),
            Padding = new Padding(6, 0, 6, 0),
            Cursor = Cursors.Hand
        };
        var dot = new Label
        {
            Text = "●",
            Dock = DockStyle.Left,
            Width = 14,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = accentColor,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand
        };
        var textLabel = new Label
        {
            Text = caption,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 8.75F),
            ForeColor = Color.FromArgb(51, 65, 85),
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand
        };
        valueLabel.Text = "0";
        valueLabel.Dock = DockStyle.Right;
        valueLabel.Width = 36;
        valueLabel.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
        valueLabel.ForeColor = accentColor;
        valueLabel.TextAlign = ContentAlignment.MiddleRight;
        valueLabel.Cursor = Cursors.Hand;

        pill.Controls.Add(textLabel);
        pill.Controls.Add(dot);
        pill.Controls.Add(valueLabel);
        parent.Controls.Add(pill, col, 0);
        return pill;
    }

    private static void InitNavButton(FlowLayoutPanel navigation, RadioButton btn, Label div, string name)
    {
        btn.Name = name;
        btn.Appearance = Appearance.Button;
        btn.Size = new Size(246, 32);
        btn.TextAlign = ContentAlignment.MiddleLeft;
        btn.Padding = new Padding(12, 0, 8, 0);
        btn.Font = new Font("Segoe UI", 9.25F, FontStyle.Regular);
        btn.ForeColor = Color.FromArgb(226, 232, 240);
        btn.BackColor = Color.FromArgb(20, 34, 53);
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.CheckedBackColor = Color.FromArgb(37, 99, 235);
        btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(34, 53, 77);
        btn.Margin = new Padding(0, 1, 0, 1);
        btn.Cursor = Cursors.Hand;

        div.BackColor = Color.FromArgb(30, 48, 72);
        div.Size = new Size(246, 1);
        div.Margin = new Padding(0, 2, 0, 2);
        div.Visible = false;
        navigation.Controls.Add(btn);
        navigation.Controls.Add(div);
    }

    private static void InitSectionHeader(FlowLayoutPanel navigation, Label lbl, string name, string text, int topMargin)
    {
        lbl.Name = name;
        lbl.Text = text;
        lbl.Font = new Font("Segoe UI", 7.75F, FontStyle.Bold);
        lbl.ForeColor = Color.FromArgb(148, 163, 184);
        lbl.Size = new Size(206, 18);
        lbl.Margin = new Padding(6, topMargin, 0, 2);
        lbl.TextAlign = ContentAlignment.BottomLeft;
        navigation.Controls.Add(lbl);
    }

    private static void SetupSecondaryButton(Button btn, int minWidth = 72)
    {
        btn.AutoSize = true;
        btn.MinimumSize = new Size(minWidth, 34);
        btn.FlatStyle = FlatStyle.Flat;
        btn.BackColor = Color.White;
        btn.ForeColor = Color.FromArgb(51, 65, 85);
        btn.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
        btn.FlatAppearance.BorderColor = Color.FromArgb(220, 227, 235);
        btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(248, 250, 252);
        btn.Margin = new Padding(0, 2, 6, 2);
        btn.Cursor = Cursors.Hand;
    }

    private static void SetupDangerButton(Button btn, int minWidth = 84)
    {
        btn.AutoSize = true;
        btn.MinimumSize = new Size(minWidth, 34);
        btn.FlatStyle = FlatStyle.Flat;
        btn.BackColor = Color.FromArgb(254, 242, 242);
        btn.ForeColor = Color.FromArgb(220, 38, 38);
        btn.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btn.FlatAppearance.BorderColor = Color.FromArgb(252, 165, 165);
        btn.Margin = new Padding(0, 2, 6, 2);
        btn.Cursor = Cursors.Hand;
    }

    private static void SetupSuccessButton(Button btn, int minWidth = 82)
    {
        btn.AutoSize = true;
        btn.MinimumSize = new Size(minWidth, 34);
        btn.FlatStyle = FlatStyle.Flat;
        btn.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(21, 128, 61);
        btn.Margin = new Padding(0, 2, 6, 2);
        void SyncVisuals()
        {
            if (btn.Enabled)
            {
                btn.BackColor = Color.FromArgb(22, 163, 74);
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderSize = 0;
                btn.Cursor = Cursors.Hand;
            }
            else
            {
                btn.BackColor = Color.FromArgb(241, 245, 249);
                btn.ForeColor = Color.FromArgb(148, 163, 184);
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
                btn.Cursor = Cursors.Default;
            }
        }
        SyncVisuals();
        btn.EnabledChanged += (_, _) => SyncVisuals();
    }

    private static void StyleGridInit(DataGridView g)
    {
        g.ReadOnly = true;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.MultiSelect = false;
        g.TabStop = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.BackgroundColor = Color.White;
        g.RowHeadersVisible = false;
        g.BorderStyle = BorderStyle.None;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.GridColor = Color.FromArgb(220, 227, 235);
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(237, 242, 247);
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(30, 41, 59);
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(237, 242, 247);
        g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 41, 59);
        g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.25F, FontStyle.Bold);
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        g.ColumnHeadersHeight = 40;
        g.DefaultCellStyle.Font = new Font("Segoe UI", 9.25F);
        g.DefaultCellStyle.ForeColor = Color.FromArgb(30, 41, 59);
        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        g.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 41, 59);
        g.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        g.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
        g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        g.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
        g.RowTemplate.Height = 36;
    }
}
