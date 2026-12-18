#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal partial class TenantWorkspaceForm : Form
{
    private readonly TenantApiClient api;
    private readonly List<Module> modules = new();
    private List<JsonObject> rows = new();
    private List<JsonObject> visible = new();
    private bool busy;
    internal bool LogoutRequested { get; private set; }
    private Module selectedModule;
    private Module Current => selectedModule;
    private string selectedRecordId;
    private bool bindingRecords;
    private bool bindingStaffWorkload;
    private List<JsonObject> workshopAssignees = new();
    private string selectedStaffUserId;
    private string activeLeadCardFilter = "";
    private readonly ComboBox feedbackModeFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 176, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 6, 8, 0), Visible = false };
    private int pageSize = TableViewHelper.DefaultPageSize;
    private int recordsPage = 1;
    private int totalRecordPages = 1;
    private int totalFilteredRecords;
    private string recordsSortColumn = "";
    private bool recordsSortAscending = true;
    private Panel recordsPagerBar;
    private Button recordsFirstBtn, recordsPrevBtn, recordsNextBtn, recordsLastBtn;
    private Label recordsPageInfoLabel;
    private readonly ToolTip toolbarToolTip = new();
    private JsonObject Selected
    {
        get
        {
            if (Current == null) return null;
            var view = (records.CurrentCell != null ? records.CurrentRow?.DataBoundItem : null) as DataRowView
                ?? (records.SelectedRows.Count > 0 ? records.SelectedRows[0].DataBoundItem as DataRowView : null);
            string matchKey = Current.Path == "workshop" && (!IsWorkshopDashboardView() || IsGroupedMechanicView()) ? "jobOrderId" : Current.Key;
            return view != null ? visible.FirstOrDefault(r => r[matchKey]?.ToString() == view["__key"]?.ToString()) : null;
        }
    }

    private readonly System.Windows.Forms.Timer searchDebounceTimer = new() { Interval = 250 };
    private readonly System.Windows.Forms.Timer workshopPollTimer = new() { Interval = 15000 };
    private Panel welcomePanel;
    private readonly Font navRegularFont = new("Segoe UI", 9.5F, FontStyle.Regular);
    private readonly Font navBoldFont = new("Segoe UI", 9.5F, FontStyle.Bold);
    private readonly Dictionary<string, ModuleViewCache> moduleCache = new(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource navigationCts;
    private int navigationVersion;
    private bool switchingModule;
    private string lastBoundSchemaKey = "";
    private Panel actionBannerPanel;
    private Label actionBannerLabel;
    private Button actionBannerClose;
    private System.Windows.Forms.Timer actionBannerTimer;
    private BusinessIntelligenceControl biControl;
    private BiGraphDetailControl biDetailControl;
    private BusinessActionsControl biActionsControl;
    private Panel? maintenanceBannerPanel;
    private Label? maintenanceBannerLabel;
    private CustomerRetentionControl retentionControl;
    private TermsPolicyControl termsControl;
    private BranchManagementControl branchControl;
    private ManageAppointmentsControl appointmentsControl;
    private readonly System.Windows.Forms.Timer accessPollTimer = new() { Interval = 12000 };
    private bool refreshingLiveAccess;

    private sealed class ModuleViewCache
    {
        public List<JsonObject> Rows { get; set; } = new();
        public string SelectedRecordId { get; set; }
        public string SelectedJobId { get; set; }
        public string SearchText { get; set; } = "";
        public string SortColumn { get; set; } = "";
        public bool SortAscending { get; set; } = true;
        public int Page { get; set; } = 1;
        public int PaymentStatusIdx { get; set; }
        public int BillingStatusIdx { get; set; }
        public int InsuranceStatusIdx { get; set; }
        public int ArchiveStatusIdx { get; set; }
        public int JobStatusIdx { get; set; }
    }

    private sealed record Module(string Name, string Path, string Key, string Permission) { public override string ToString() => Name; }

    public TenantWorkspaceForm() { InitializeComponent(); }

    private readonly bool forceCrmModulesOnly;

    private bool IsCrmModulesOnly() => forceCrmModulesOnly || string.Equals(
        Environment.GetEnvironmentVariable("REVCARE_CRM_MODULES_ONLY"),
        "true",
        StringComparison.OrdinalIgnoreCase);

    internal TenantWorkspaceForm(TenantApiClient api) : this(api, false) { }

    internal TenantWorkspaceForm(TenantApiClient api, bool useCrmModulesOnly)
    {
        this.forceCrmModulesOnly = useCrmModulesOnly;
        InitializeComponent();
        DoubleBuffered = true;
        this.api = api;

        RevCareTheme.StylePrimaryButton(startTask);
        RevCareTheme.StyleCompletionButton(finishTask);
        RevCareTheme.StylePrimaryButton(viewTasksPopUp);
        RevCareTheme.StyleSecondaryButton(viewDetailsBtn);
        RevCareTheme.StyleSecondaryButton(edit);
        RevCareTheme.StyleSecondaryButton(clearSearch);
        RevCareTheme.StyleSecondaryButton(refresh);
        RevCareTheme.StyleSecondaryButton(assign);
        RevCareTheme.StyleSecondaryButton(progress);
        if (viewAssignedWorkBtn != null) RevCareTheme.StylePrimaryButton(viewAssignedWorkBtn);
        if (clearStaffFilterBtn != null) RevCareTheme.StyleSecondaryButton(clearStaffFilterBtn);
        InitializeActionBanner();
        if (staffRefreshBtn != null) RevCareTheme.StyleSecondaryButton(staffRefreshBtn);
        emptyStateLabel.BackColor = Color.White;
        emptyStateLabel.ForeColor = RevCareTheme.TextPrimary;
        emptyStateLabel.Font = new Font("Segoe UI", 11F);

        GridRowNumbering.Enable(records);
        GridRowNumbering.Enable(jobsOverview);

        void FormatEnterpriseGridCell(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.ColumnIndex < 0 || sender is not DataGridView grid || e.ColumnIndex >= grid.Columns.Count) return;
            string colName = grid.Columns[e.ColumnIndex].Name;
            string raw = e.Value?.ToString() ?? "";

            if (colName == GridRowNumbering.RowNumberColumnName) return;

            if (sender == records)
            {
                if (colName == "isActive" && e.Value != null)
                {
                    bool active = string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
                    e.Value = active ? "Active" : "Archived";
                    e.CellStyle.ForeColor = active ? RevCareTheme.Success : RevCareTheme.TextSecondary;
                    e.FormattingApplied = true;
                    return;
                }
                if (colName == "isArchived" && e.Value != null)
                {
                    bool archived = string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
                    e.Value = archived ? "Archived" : "Active";
                    e.CellStyle.ForeColor = archived ? RevCareTheme.TextSecondary : RevCareTheme.Success;
                    e.FormattingApplied = true;
                    return;
                }
                if (colName == "isUrgent")
                {
                    bool urgent = string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
                    e.Value = urgent ? "Urgent" : "Normal";
                    if (urgent) e.CellStyle.ForeColor = RevCareTheme.Danger;
                    e.FormattingApplied = true;
                    return;
                }
                if (colName == "underWarrantyService")
                {
                    bool warranty = string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
                    e.Value = warranty ? "Under Warranty" : "Non-Warranty";
                    e.FormattingApplied = true;
                    return;
                }
                if (colName == "isVoided")
                {
                    bool voided = string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
                    e.Value = voided ? "Voided" : "Valid";
                    e.CellStyle.ForeColor = voided ? RevCareTheme.Danger : RevCareTheme.Success;
                    e.FormattingApplied = true;
                    return;
                }
                if (colName == "hasPin" && e.Value != null)
                {
                    bool hasPin = string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
                    e.Value = hasPin ? "Set" : "Not Set";
                    e.CellStyle.ForeColor = hasPin ? RevCareTheme.Success : RevCareTheme.TextSecondary;
                    e.CellStyle.Font = new Font("Segoe UI", 9.25F, hasPin ? FontStyle.Bold : FontStyle.Regular);
                    e.FormattingApplied = true;
                    return;
                }
                if (colName == "baseRole" && Current?.Path == "staff")
                {
                    e.Value = RevCareTheme.FormatRoleDisplayName(raw);
                    e.FormattingApplied = true;
                    return;
                }
                if (colName == "branchCode" && Current?.Path == "staff")
                {
                    bool allBranches = string.IsNullOrWhiteSpace(raw);
                    e.Value = allBranches ? "All Branches" : raw;
                    e.CellStyle.ForeColor = allBranches ? RevCareTheme.TextSecondary : RevCareTheme.Primary;
                    e.CellStyle.Font = new Font("Segoe UI", 9.25F, allBranches ? FontStyle.Regular : FontStyle.Bold);
                    e.FormattingApplied = true;
                    return;
                }
                if (colName == "isActive" && Current?.Path == "staff")
                {
                    bool active = string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
                    e.Value = active ? "Active" : "Inactive";
                    e.CellStyle.ForeColor = active ? RevCareTheme.Success : RevCareTheme.Danger;
                    e.CellStyle.Font = new Font("Segoe UI", 9.25F, FontStyle.Bold);
                    e.FormattingApplied = true;
                    return;
                }
                if (colName == "hasLoginAccount" && e.Value != null)
                {
                    bool hasLogin = string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
                    e.Value = hasLogin ? "Login Account" : "Shared Bay";
                    e.CellStyle.ForeColor = hasLogin ? RevCareTheme.TextPrimary : RevCareTheme.Primary;
                    e.FormattingApplied = true;
                    return;
                }
                if (colName is "customerId" or "inquiryId" or "complaintId" or "feedbackId" or "jobOrderId" or "jobTaskId" or "paymentId"
                    && long.TryParse(raw, out long numericId) && numericId > 0)
                {
                    e.Value = colName switch
                    {
                        "customerId" => $"CUST-{numericId:D6}",
                        "inquiryId" => $"INQ-{numericId:D6}",
                        "complaintId" => $"CMP-{numericId:D6}",
                        "feedbackId" => $"FBK-{numericId:D6}",
                        "jobOrderId" => $"JO-{numericId:D5}",
                        "jobTaskId" => $"TSK-{numericId:D5}",
                        "paymentId" => $"RCP-{numericId:D6}",
                        _ => raw
                    };
                    e.FormattingApplied = true;
                    return;
                }
                if (colName == "ratingScore" && int.TryParse(raw, out int score))
                {
                    e.Value = $"{score} / 5";
                    e.FormattingApplied = true;
                    return;
                }
                if (colName is "totalEstimatedCost" or "totalPaid" or "outstandingBalance" or "amountPaid" or "jobBalance"
                    or "requestedCoverage" or "approvedCoverage" or "customerResponsibility" or "insurerResponsibility" or "actualReceivedPayments" or "remainingCoverage")
                {
                    if (colName == "outstandingBalance" && Current?.Path == "job-orders" && e.RowIndex >= 0 && e.RowIndex < grid.Rows.Count)
                    {
                        var rowObj = grid.Rows[e.RowIndex].DataBoundItem is DataRowView view
                            ? visible.FirstOrDefault(r => r[Current.Key]?.ToString() == view["__key"]?.ToString())
                            : null;
                        if (rowObj?["status"]?.ToString() == "Cancelled")
                        {
                            e.Value = "₱0.00 (Cancelled)";
                            e.CellStyle.ForeColor = RevCareTheme.TextSecondary;
                            e.FormattingApplied = true;
                            return;
                        }
                    }
                    e.Value = RevCareTheme.FormatPeso(raw, "Not available");
                    e.FormattingApplied = true;
                    return;
                }
                if (colName is "createdAt" or "startedAt" or "startedAtUtc" or "finishedAtUtc" or "createdAtUtc" or "reviewedAtUtc")
                {
                    string fallback = colName == "startedAt" ? "Not started" : colName.EndsWith("Utc", StringComparison.Ordinal) ? "Not recorded" : "Unknown";
                    e.Value = RevCareTheme.FormatUtcTimestamp(raw, fallback);
                    e.FormattingApplied = true;
                    return;
                }
                if (colName == "status" && Current?.Path == "insurance")
                {
                    e.CellStyle.ForeColor = raw switch
                    {
                        "Approved" => RevCareTheme.Success,
                        "Declined" => RevCareTheme.Danger,
                        "Pending" => RevCareTheme.Warning,
                        _ => RevCareTheme.TextPrimary
                    };
                }
                if (colName is "messageDetails" or "description" or "actionTaken" or "positiveRemarks" or "areasForImprovement" or "remarks" or "inquiryNotes")
                {
                    e.Value = RevCareTheme.TruncatePreview(raw, 56);
                    e.FormattingApplied = true;
                    return;
                }
            }

            if (e.Value is string value && value == "QA Checking")
            {
                e.Value = "In Progress";
                e.FormattingApplied = true;
            }
        }
        records.CellFormatting += FormatEnterpriseGridCell;
        records.SizeChanged += (_, _) => TableViewHelper.FitRowsToViewport(records, pageSize);
        jobsOverview.CellFormatting += FormatEnterpriseGridCell;

        recordsPagerBar = TableViewHelper.CreatePagerBar(
            () => { if (recordsPage != 1) { recordsPage = 1; selectedRecordId = null; Filter(false); } },
            () => { if (recordsPage > 1) { recordsPage--; selectedRecordId = null; Filter(false); } },
            () => { if (recordsPage < totalRecordPages) { recordsPage++; selectedRecordId = null; Filter(false); } },
            () => { if (recordsPage != totalRecordPages) { recordsPage = totalRecordPages; selectedRecordId = null; Filter(false); } },
            out recordsFirstBtn, out recordsPrevBtn, out recordsPageInfoLabel, out recordsNextBtn, out recordsLastBtn,
            pageSize,
            newSize =>
            {
                pageSize = newSize;
                recordsPage = 1;
                jobsPage = 1;
                selectedRecordId = null;
                Filter();
            });
        workspace.Panel2.Controls.Add(recordsPagerBar);
        recordsEmptyLabel = new Label
        {
            Text = "No matching records found. Try clearing or adjusting your filters.",
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 10F, FontStyle.Italic),
            ForeColor = RevCareTheme.TextSecondary,
            BackColor = Color.White,
            Visible = false
        };
        workspace.Panel2.Controls.Add(recordsEmptyLabel);
        recordsEmptyLabel.BringToFront();

        jobsPagerBar = TableViewHelper.CreatePagerBar(
            () => { if (jobsPage != 1) { jobsPage = 1; BindJobOverview(lastWorkshopMatching); } },
            () => { if (jobsPage > 1) { jobsPage--; BindJobOverview(lastWorkshopMatching); } },
            () => { if (jobsPage < totalJobPages) { jobsPage++; BindJobOverview(lastWorkshopMatching); } },
            () => { if (jobsPage != totalJobPages) { jobsPage = totalJobPages; BindJobOverview(lastWorkshopMatching); } },
            out jobsFirstBtn, out jobsPrevBtn, out jobsPageInfoLabel, out jobsNextBtn, out jobsLastBtn,
            pageSize);
        workspace.Panel1.Controls.Add(jobsPagerBar);

        string companyDisplay = !string.IsNullOrWhiteSpace(api.CompanyName) ? api.CompanyName : "RevCare Auto Hub";
        string branchDisplay = !string.IsNullOrWhiteSpace(api.BranchCode) ? api.BranchCode : (!string.IsNullOrWhiteSpace(api.TenantId) ? api.TenantId : "Tenant A");
        tenantBadgeLabel.Text = $"{companyDisplay}   |   {branchDisplay}";
        apiStatusLabel.Text = "●  API connected";
        sidebarRoleLabel.Text = !string.IsNullOrWhiteSpace(api.BranchCode)
            ? $"{RevCareTheme.FormatRoleDisplayName(api.Role)} • {api.BranchCode}"
            : RevCareTheme.FormatRoleDisplayName(api.Role);
        sessionLabel.Text = $"Company: {companyDisplay}  |  User: {api.Username}  |  Role: {api.Role}  |  Branch: {branchDisplay}  |  Env: {api.EnvironmentDisplayName}";

        RebuildModules();
        ConfigureNavigation();

        accessPollTimer.Tick += async (_, _) =>
        {
            if (busy || switchingModule || refreshingLiveAccess || searchDebounceTimer.Enabled || LogoutRequested) return;
            if (!Visible || WindowState == FormWindowState.Minimized || (!ContainsFocus && Form.ActiveForm != this)) return;
            await RefreshLiveAccessAsync();
        };
        accessPollTimer.Start();
        FormClosed += (_, _) => accessPollTimer.Stop();

        workshopPollTimer.Tick += async (_, _) =>
        {
            if (busy || switchingModule || searchDebounceTimer.Enabled || LogoutRequested) return;
            if (!Visible || WindowState == FormWindowState.Minimized || (!ContainsFocus && Form.ActiveForm != this)) return;
            if (Current?.Path is not ("workshop" or "job-orders") || !api.Has("Workshop.Read")) return;
            try { await Reload(); } catch { }
        };
        workshopPollTimer.Start();

        paymentStatusFilter.Items.AddRange(new object[] { "All Payment Statuses", "Valid Payments", "Voided Payments", "Counterfeit / Disputed" });
        paymentStatusFilter.SelectedIndex = 0;
        paymentStatusFilter.SelectedIndexChanged += (_, _) => { if (switchingModule) return; selectedRecordId = null; recordsPage = 1; Filter(); };

        billingStatusFilter.Items.AddRange(new object[] { "All Billing Statuses", "Unpaid", "Partially Paid", "Fully Paid" });
        billingStatusFilter.SelectedIndex = 0;
        billingStatusFilter.SelectedIndexChanged += (_, _) => { if (switchingModule) return; selectedRecordId = null; recordsPage = 1; Filter(); };

        insuranceStatusFilter.Items.AddRange(new object[] { "All Claim Statuses", "Pending", "Approved", "Declined" });
        insuranceStatusFilter.SelectedIndex = 0;
        insuranceStatusFilter.SelectedIndexChanged += (_, _) => { if (switchingModule) return; selectedRecordId = null; recordsPage = 1; Filter(); };

        archiveStatusFilter.SelectedIndex = 0;
        archiveStatusFilter.SelectedIndexChanged += (_, _) => { if (switchingModule) return; selectedRecordId = null; recordsPage = 1; Filter(); };

        jobStatusFilter.Items.AddRange(new object[] { "All Job Orders", "Active Jobs", "In Queue", "In Progress", "Completed", "Released", "Cancelled" });
        jobStatusFilter.SelectedIndex = 0;
        jobStatusFilter.SelectedIndexChanged += (_, _) => { if (switchingModule) return; activeLeadCardFilter = ""; selectedRecordId = null; recordsPage = 1; Filter(); };

        taskStatusFilter.Items.AddRange(new object[] { "All Tasks", "Pending", "Ongoing", "Done" });
        taskStatusFilter.SelectedIndex = 0;
        taskStatusFilter.SelectedIndexChanged += (_, _) => { if (switchingModule) return; activeLeadCardFilter = ""; selectedRecordId = null; recordsPage = 1; Filter(); };

        branchFilter.Items.Add("All Branches");
        branchFilter.SelectedIndex = 0;
        branchFilter.SelectedIndexChanged += (_, _) => { if (switchingModule) return; selectedRecordId = null; recordsPage = 1; Filter(); };
        if (api.HasModule("Branching"))
            _ = LoadBranchMetadataAsync();
        actions.Controls.Add(taskStatusFilter);

        workshopViewMode.Items.AddRange(new object[] { "By Job Order", "All Tasks" });
        workshopViewMode.SelectedIndex = 0;
        workshopViewMode.SelectedIndexChanged += (_, _) => { if (switchingModule) return; activeLeadCardFilter = ""; selectedRecordId = null; recordsPage = 1; ConfigureActions(); Filter(); };
        actions.Controls.Add(workshopViewMode);

        feedbackModeFilter.Items.AddRange(new object[] { "Customer Feedback", "Complaints & Resolution" });
        feedbackModeFilter.SelectedIndex = 0;
        feedbackModeFilter.SelectedIndexChanged += (_, _) =>
        {
            if (switchingModule) return;
            var targetBtn = feedbackModeFilter.SelectedIndex == 1 ? complaintsMenu : feedbackMenu;
            if (targetBtn.Tag != null && !targetBtn.Checked) targetBtn.Checked = true;
        };
        actions.Controls.Add(feedbackModeFilter);

        void BindCardFilter(Panel card, int modeIndex, int statusIndex, string leadCardFilter = "", int jobStatusIdx = -1)
        {
            void OnClick(object _, EventArgs __)
            {
                if (Current?.Path != "workshop" || !IsWorkshopDashboardView()) return;
                bool prev = switchingModule;
                switchingModule = true;
                try
                {
                    workshopViewMode.SelectedIndex = modeIndex;
                    if (statusIndex >= 0 && statusIndex < taskStatusFilter.Items.Count)
                        taskStatusFilter.SelectedIndex = statusIndex;
                    if (jobStatusIdx >= 0 && jobStatusIdx < jobStatusFilter.Items.Count)
                        jobStatusFilter.SelectedIndex = jobStatusIdx;
                    else if (IsLeadWorkshopView())
                        jobStatusFilter.SelectedIndex = 0;
                    activeLeadCardFilter = IsLeadWorkshopView() ? leadCardFilter : "";
                    selectedRecordId = null;
                    recordsPage = 1;
                }
                finally { switchingModule = prev; }
                if (IsLeadWorkshopView() && workshopTabControl != null && tabWorkshopJobs != null && workshopTabControl.SelectedTab != tabWorkshopJobs)
                    workshopTabControl.SelectedTab = tabWorkshopJobs;
                ConfigureActions();
                Filter();
            }
            card.Click += OnClick;
            foreach (Control c in card.Controls) c.Click += OnClick;
        }
        BindCardFilter(cardJobsPanel, 0, 0, "", 1);
        BindCardFilter(cardPendingPanel, 1, 1);
        BindCardFilter(cardOngoingPanel, 1, 2);
        BindCardFilter(cardCompletedPanel, 1, 3);
        BindCardFilter(readinessReadyPill, 1, 1, "ReadyToStart");
        BindCardFilter(readinessWaitingPill, 1, 1, "WaitingJobStart");
        BindCardFilter(readinessUnassignedPill, 1, 0, "Unassigned");
        BindCardFilter(readinessCompletePill, 0, 0, "ReadyForCompletion");

        void ApplySelectedStaffAndSwitchToJobs()
        {
            if (staffWorkloadGrid == null || staffWorkloadGrid.SelectedRows.Count == 0) return;
            string uid = staffWorkloadGrid.SelectedRows[0].Cells["userId"]?.Value?.ToString() ?? "";
            if (string.IsNullOrWhiteSpace(uid)) return;
            selectedStaffUserId = uid;
            selectedRecordId = null;
            recordsPage = 1;
            if (clearStaffFilterBtn != null) clearStaffFilterBtn.Enabled = true;
            if (workshopTabControl != null && tabWorkshopJobs != null)
                workshopTabControl.SelectedTab = tabWorkshopJobs;
            Filter();
        }

        if (staffWorkloadGrid != null)
        {
            staffWorkloadGrid.SelectionChanged += (_, _) =>
            {
                if (bindingStaffWorkload) return;
                if (viewAssignedWorkBtn != null)
                    viewAssignedWorkBtn.Enabled = staffWorkloadGrid.SelectedRows.Count > 0;
            };
            staffWorkloadGrid.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex < 0 || Current?.Path != "workshop" || !IsLeadWorkshopView()) return;
                ApplySelectedStaffAndSwitchToJobs();
            };
        }
        if (viewAssignedWorkBtn != null)
            viewAssignedWorkBtn.Click += (_, _) => ApplySelectedStaffAndSwitchToJobs();
        if (clearStaffFilterBtn != null)
        {
            clearStaffFilterBtn.Click += (_, _) =>
            {
                selectedStaffUserId = null;
                selectedRecordId = null;
                recordsPage = 1;
                if (staffSearchBox != null) staffSearchBox.Text = "";
                if (staffRoleFilter != null && staffRoleFilter.Items.Count > 0) staffRoleFilter.SelectedIndex = 0;
                clearStaffFilterBtn.Enabled = false;
                staffWorkloadGrid?.ClearSelection();
                BindStaffWorkload(rows);
                Filter();
            };
        }
        if (staffSearchBox != null)
            staffSearchBox.TextChanged += (_, _) => { if (Current?.Path == "workshop" && IsLeadWorkshopView()) BindStaffWorkload(rows); };
        if (staffRoleFilter != null)
            staffRoleFilter.SelectedIndexChanged += (_, _) => { if (Current?.Path == "workshop" && IsLeadWorkshopView()) BindStaffWorkload(rows); };
        if (staffRefreshBtn != null)
            staffRefreshBtn.Click += async (_, _) => await LoadAsync();
        if (workshopTabControl != null)
        {
            workshopTabControl.SelectedIndexChanged += (_, _) =>
            {
                if (Current?.Path == "workshop" && IsLeadWorkshopView() && workshopTabControl.SelectedTab == tabStaffWorkload)
                    BindStaffWorkload(rows);
            };
        }

        toolbarToolTip.SetToolTip(refresh, "Refresh current dataset");
        toolbarToolTip.SetToolTip(clearSearch, "Reset search and all active filters");
        toolbarToolTip.SetToolTip(search, "Type to filter or press Enter to search immediately");
        toolbarToolTip.SetToolTip(moreActionsBtn, "Additional actions for the current module");
        toolbarToolTip.SetToolTip(viewTasksPopUp, "Open Service Tasks dialog for the selected Job Order");

        records.ColumnHeaderMouseClick += (_, e) =>
        {
            if (e.ColumnIndex < 0 || e.ColumnIndex >= records.Columns.Count) return;
            string colName = records.Columns[e.ColumnIndex].Name;
            if (colName is "__key" or GridRowNumbering.RowNumberColumnName) return;
            if (string.Equals(recordsSortColumn, colName, StringComparison.OrdinalIgnoreCase))
                recordsSortAscending = !recordsSortAscending;
            else
            {
                recordsSortColumn = colName;
                recordsSortAscending = true;
            }
            recordsPage = 1;
            Filter(false);
        };

        searchDebounceTimer.Tick += (_, _) =>
        {
            searchDebounceTimer.Stop();
            selectedJobId = null;
            selectedRecordId = null;
            recordsPage = 1;
            jobsPage = 1;
            Filter();
        };

        search.TextChanged += (_, _) =>
        {
            if (switchingModule) return;
            selectedRecordId = null;
            searchDebounceTimer.Stop();
            searchDebounceTimer.Start();
        };

        search.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                searchDebounceTimer.Stop();
                selectedRecordId = null;
                selectedJobId = null;
                recordsPage = 1;
                jobsPage = 1;
                Filter();
            }
        };

        clearSearch.Click += (_, _) =>
        {
            searchDebounceTimer.Stop();
            search.Text = "";
            if (paymentStatusFilter.Items.Count > 0) paymentStatusFilter.SelectedIndex = 0;
            if (billingStatusFilter.Items.Count > 0) billingStatusFilter.SelectedIndex = 0;
            if (insuranceStatusFilter.Items.Count > 0) insuranceStatusFilter.SelectedIndex = 0;
            if (archiveStatusFilter.Items.Count > 0) archiveStatusFilter.SelectedIndex = 0;
            if (jobStatusFilter.Items.Count > 0) jobStatusFilter.SelectedIndex = 0;
            if (taskStatusFilter.Items.Count > 0) taskStatusFilter.SelectedIndex = 0;
            selectedStaffUserId = null;
            activeLeadCardFilter = "";
            if (clearStaffFilterBtn != null) clearStaffFilterBtn.Enabled = false;
            staffWorkloadGrid?.ClearSelection();
            BindStaffWorkload(rows);
            recordsPage = 1;
            jobsPage = 1;
            selectedJobId = null;
            selectedRecordId = null;
            Filter();
        };

        previewReceipt.Click += async (_, _) => await Run(OpenReceiptAsync);
        printWorkOrder.Click += async (_, _) => await Run(OpenWorkOrderAsync);
        moreActionsBtn.Click += (_, _) => ShowMoreActionsMenu();

        refresh.Click += async (_, _) => await LoadAsync();
        add.Click += async (_, _) => await Run(() => EditAsync(false));
        edit.Click += async (_, _) => await Run(() => EditAsync(true));
        viewDetailsBtn.Click += async (_, _) => await Run(OpenRecordDetailsAsync);
        viewProfileBtn.Click += async (_, _) => await Run(OpenCustomerProfileAsync);
        manageVehiclesBtn.Click += async (_, _) => await Run(ManageVehiclesAsync);
        archive.Click += async (_, _) => await Run(ArchiveAsync);
        restoreBtn.Click += async (_, _) => await Run(RestoreAsync);
        progress.Click += async (_, _) => await Run(ProgressAsync);
        assign.Click += async (_, _) => await Run(AssignAsync);
        convert.Click += async (_, _) => await Run(ConvertAsync);
        termsPolicyBtn.Click += async (_, _) => await Run(OpenTermsPolicyAsync);
        termsAcceptance.Click += async (_, _) => await Run(RecordTermsAcceptanceAsync);
        cancelJobBtn.Click += async (_, _) => await Run(OpenCancelJobDialogAsync);
        cancellationsRefundsBtn.Click += async (_, _) => await Run(OpenCancellationsRefundsDialogAsync);
        operationalReportBtn.Click += async (_, _) => await Run(() => OpenOperationalReportAsync());
        reviewInsuranceBtn.Click += async (_, _) => await Run(OpenInsuranceReviewAsync);
        recordInsurancePaymentBtn.Click += async (_, _) => await Run(OpenInsurancePaymentAsync);
        appointmentsBtn.Click += async (_, _) => await Run(async () =>
        {
            int? cid = int.TryParse(Selected?["customerId"]?.ToString(), out int cVal) ? cVal : null;
            int? vid = int.TryParse(Selected?["vehicleId"]?.ToString(), out int vVal) ? vVal : null;
            int? iid = int.TryParse(Selected?["inquiryId"]?.ToString(), out int iVal) ? iVal : null;
            string? msg = Selected?["messageDetails"]?.ToString();
            using var dlg = new TenantAppointmentsDialogForm(api, cid, vid, iid, msg);
            dlg.ShowDialog(this);
            await Reload();
        });
        servicesCatalogBtn.Click += async (_, _) => await Run(async () => { using var dlg = new ServiceCatalogDialogForm(api); dlg.ShowDialog(this); await Reload(); });
        manageBranchesBtn.Click += async (_, _) => await Run(async () => { using var dlg = new BranchManagementDialogForm(api); dlg.ShowDialog(this); await LoadBranchMetadataAsync(); await Reload(); });
        logout.Click += (_, _) => RequestLogout();

        records.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex < 0 || Current == null) return;
            if (Current.Path == "workshop" && (!IsWorkshopDashboardView() || IsGroupedMechanicView()) && Selected != null)
            {
                string jid = Selected["jobOrderId"]?.ToString();
                if (!string.IsNullOrWhiteSpace(jid))
                {
                    selectedJobId = jid;
                    using var dlg = new TenantServiceTasksDialogForm(api, jid, async id => await OpenWorkOrderAsync(), IsCrmModulesOnly());
                    dlg.ShowDialog(this);
                    if (dlg.HasChanges) await Reload();
                }
                return;
            }
            if (Selected != null)
                await Run(OpenRecordDetailsAsync);
        };

        void SyncRecordSelectionFromGrid()
        {
            if (bindingRecords) return;
            var view = (records.CurrentCell != null ? records.CurrentRow?.DataBoundItem : null) as DataRowView
                ?? (records.SelectedRows.Count > 0 ? records.SelectedRows[0].DataBoundItem as DataRowView : null);
            selectedRecordId = view?["__key"]?.ToString();
            UpdateRecordActionButtons();
            UpdateTaskButtons();
        }
        records.SelectionChanged += (_, _) => SyncRecordSelectionFromGrid();
        records.CurrentCellChanged += (_, _) => SyncRecordSelectionFromGrid();

        records.CellClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < records.Rows.Count)
            {
                if (records.Rows[e.RowIndex].DataBoundItem is DataRowView view)
                {
                    selectedRecordId = view["__key"]?.ToString();
                }
            }
            UpdateRecordActionButtons();
            UpdateTaskButtons();
        };

        records.DataBindingComplete += (_, _) =>
        {
            if (selectedRecordId == null)
            {
                records.CurrentCell = null;
                records.ClearSelection();
                UpdateRecordActionButtons();
                UpdateTaskButtons();
            }
        };

        jobsOverview.DataBindingComplete += (_, _) =>
        {
            if (selectedJobId == null)
            {
                jobsOverview.CurrentCell = null;
                jobsOverview.ClearSelection();
            }
        };

        ActiveControl = search;
        Shown += (_, _) =>
        {
            ActiveControl = search;
            selectedRecordId = null;
            records.CurrentCell = null;
            records.ClearSelection();
            UpdateRecordActionButtons();
            UpdateTaskButtons();
        };

        if (modules.Count == 0)
        {
            ShowWelcomeNoModulesView();
        }
        else
        {
            var btn = navigation.Controls.OfType<RadioButton>().FirstOrDefault(b => b.Tag is Module);
            if (btn != null) btn.Checked = true;
        }

        ConfigureWorkshopActions();
        Resize += (_, _) => AdjustWorkspaceSplitter();
        workspace.Resize += (_, _) => AdjustWorkspaceSplitter();
        FormClosing += (_, e) => { if (busy) e.Cancel = true; };
    }

    private void AdjustWorkspaceSplitter()
    {
        if (workspace.Panel1Collapsed || workspace.Height <= 0) return;
        int minP1 = workspace.Panel1MinSize;
        int minP2 = Math.Max(workspace.Panel2MinSize, 195);
        int maxP1 = Math.Max(minP1, workspace.Height - minP2);
        int target = Math.Clamp((int)(workspace.Height * 0.40), minP1, maxP1);
        if (target >= minP1 && target <= workspace.Height - workspace.Panel2MinSize && workspace.SplitterDistance != target)
            workspace.SplitterDistance = target;
        workspace.Panel1.PerformLayout();
        workspace.Panel2.PerformLayout();
    }

    private void ShowWelcomeNoModulesView()
    {
        actions.Visible = false;
        workspace.Visible = false;

        welcomePanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(40)
        };

        var welcomeTitle = new Label
        {
            Text = "RevCare Auto Hub CRM",
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            ForeColor = Color.FromArgb(28, 38, 56),
            Location = new Point(40, 40),
            AutoSize = true
        };

        var welcomeSub = new Label
        {
            Text = $"Workspace: {api.TenantId} | User: {api.Username} | Role: {api.Role}",
            Font = new Font("Segoe UI", 10.5F),
            ForeColor = Color.DimGray,
            Location = new Point(40, 75),
            AutoSize = true
        };

        bool isProvisioning = string.Equals(api.TenantStatus, "Provisioning", StringComparison.OrdinalIgnoreCase);

        var messageBox = new Label
        {
            Text = isProvisioning
                ? "⚠️ Tenant Setup Pending\n\nYour tenant workspace is currently in provisioning status.\nOperational business database access is blocked until database setup is complete.\n\nAccount provisioning in Master is permitted for administrators."
                : "ℹ️ No Modules Enabled\n\nYour account is authenticated and active, but no business modules are currently enabled for your tenant or role.\n\nPlease contact your platform administrator to enable modules for this workspace.",
            Font = new Font("Segoe UI", 11F),
            ForeColor = isProvisioning ? Color.FromArgb(160, 90, 0) : Color.FromArgb(30, 80, 140),
            Location = new Point(40, 120),
            Size = new Size(600, 150)
        };

        var btnSwitch = new Button
        {
            Text = "Switch Workspace / Sign Out",
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Location = new Point(40, 290),
            Size = new Size(220, 36),
            BackColor = Color.FromArgb(0, 120, 215),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btnSwitch.FlatAppearance.BorderSize = 0;
        btnSwitch.Click += (_, _) => RequestLogout();

        welcomePanel.Controls.Add(welcomeTitle);
        welcomePanel.Controls.Add(welcomeSub);
        welcomePanel.Controls.Add(messageBox);
        welcomePanel.Controls.Add(btnSwitch);

        Controls.Add(welcomePanel);
        welcomePanel.BringToFront();
    }

    private void RequestLogout()
    {
        searchDebounceTimer.Stop();
        workshopPollTimer.Stop();
        navigationCts?.Cancel();
        navigationCts?.Dispose();
        navigationCts = null;
        moduleCache.Clear();
        rows.Clear();
        visible.Clear();
        LogoutRequested = true;
        BayPinSessionHelper.LockAll(api);
        api.ClearSession();
        Close();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        searchDebounceTimer.Stop();
        workshopPollTimer.Stop();
        workshopPollTimer.Dispose();
        navigationCts?.Cancel();
        navigationCts?.Dispose();
        navigationCts = null;
        moduleCache.Clear();
        navRegularFont.Dispose();
        navBoldFont.Dispose();
        base.OnFormClosed(e);
    }

    private void UpdateApiConnectionStatus(bool connected)
    {
        if (apiStatusLabel == null) return;
        apiStatusLabel.Text = connected ? "●  API connected" : "●  API offline";
        apiStatusLabel.ForeColor = connected ? RevCareTheme.Success : Color.FromArgb(0xB9, 0x1C, 0x1C);
    }

    private async Task Run(Func<Task> work)
    {
        if (busy) return;
        busy = true; actions.Enabled = false;
        try
        {
            await work();
            UpdateApiConnectionStatus(true);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (ex is System.Net.Http.HttpRequestException or TimeoutException)
                UpdateApiConnectionStatus(false);
            MessageBox.Show(this, ex.Message, "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        finally
        {
            busy = false;
            if (!IsDisposed && !Disposing)
            {
                actions.Enabled = true;
                if (selectedRecordId == null)
                {
                    records.CurrentCell = null;
                    records.ClearSelection();
                }
                UpdateRecordActionButtons();
                UpdateTaskButtons();
            }
        }
    }

    private async Task LoadAsync() => await Run(() => Reload());

    private void RebuildModules()
    {
        bool ModuleIsEnabled(string path) => path switch
        {
            "customers" => api.HasModule("Customers"),
            "inquiries" => api.HasModule("Inquiries"),
            "appointments" => api.HasModule("Appointments"),
            "complaints" => api.HasModule("Complaints"),
            "feedbacks" => api.HasModule("Feedback"),
            "job-orders" => api.HasModule("JobOrders"),
            "workshop" => api.HasModule("JobTasks"),
            "payments" => api.HasModule("Payments"),
            "insurance" => api.HasModule("Payments"),
            "retentions" => api.HasModule("CustomerRetention"),
            "bi" => api.HasModule("BusinessIntelligence"),
            "bi-actions" => api.HasModule("BusinessActions"),
            "terms" => api.HasModule("Terms"),
            "staff" => true,
            "branches" => api.HasModule("Branching"),
            _ => false
        };

        var all = new[]
        {
            new Module("Manage Customers & Vehicles", "customers", "customerId", "Customers.Manage"),
            new Module("Manage Leads", "inquiries", "inquiryId", "Collection.Manage"),
            new Module("Manage Appointments", "appointments", "appointmentId", "Customers.Manage"),
            new Module("Complaints", "complaints", "complaintId", "Collection.Manage"),
            new Module("Manage Follow-ups & Feedback", "feedbacks", "feedbackId", "Collection.Manage"),
            new Module("Manage Loyalty & Promotions", "retentions", "customerId", "Customers.Manage"),
            new Module("Manage Job Orders", "job-orders", "jobOrderId", "Jobs.Manage"),
            new Module(api.Has("Tasks.UpdateAssigned") ? "My Assigned Tasks" : "Update Service Progress", "workshop", "jobTaskId", "Workshop.Read"),
            new Module("Record Payments & Balances", "payments", "paymentId", "Payments.Read"),
            new Module("Insurance Management", "insurance", "claimReference", "Payments.Read"),
            new Module("View Reports & Analytics", "bi", "tenantId", "Reports.Read"),
            new Module("Action Plans", "bi-actions", "actionId", "Customers.Manage"),
            new Module("Terms & Conditions", "terms", "version", "Workshop.Read"),
            new Module("Manage Staff Accounts", "staff", "userId", "Staff.Manage"),
            new Module("Branch Management", "branches", "branchId", "Staff.Manage")
        };

        modules.Clear();
        modules.AddRange(all.Where(m => (api.Has(m.Permission) || (m.Path == "job-orders" && api.Has("Jobs.Start"))) && ModuleIsEnabled(m.Path)));
    }

    private async Task RefreshLiveAccessAsync()
    {
        if (refreshingLiveAccess || IsDisposed || LogoutRequested) return;
        refreshingLiveAccess = true;
        try
        {
            string prevModules = string.Join(",", api.EnabledModules);
            string prevFeatures = string.Join(",", api.EnabledFeatures);
            await api.RefreshSessionAccessAsync();
            if (IsDisposed || LogoutRequested) return;

            bool changed = !string.Equals(prevModules, string.Join(",", api.EnabledModules), StringComparison.OrdinalIgnoreCase)
                || !string.Equals(prevFeatures, string.Join(",", api.EnabledFeatures), StringComparison.OrdinalIgnoreCase);
            if (!changed) return;

            RebuildModules();
            ConfigureNavigation();
            if (Current != null && !modules.Any(m => m.Path == Current.Path))
            {
                var fallback = modules.FirstOrDefault();
                if (fallback != null)
                    await SwitchModuleAsync(fallback);
            }
            else
            {
                ConfigureActions();
            }
        }
        catch { }
        finally
        {
            refreshingLiveAccess = false;
        }
    }

    private async Task Reload(CancellationToken cancellationToken = default)
    {
        if (Current == null) return;
        await RefreshLiveAccessAsync();
        if (Current == null) return;
        string targetPath = Current.Path;
        if (targetPath is "bi" or "bi-actions" or "retentions" or "terms" or "branches" or "appointments")
        {
            ConfigureActions();
            if (targetPath == "bi" && biControl != null) await biControl.LoadAsync();
            else if (targetPath == "bi-actions" && biActionsControl != null) await biActionsControl.LoadAsync();
            else if (targetPath == "retentions" && retentionControl != null) await retentionControl.LoadAsync();
            else if (targetPath == "terms" && termsControl != null) await termsControl.LoadAsync();
            else if (targetPath == "branches" && branchControl != null) await branchControl.LoadAsync();
            else if (targetPath == "appointments" && appointmentsControl != null) await appointmentsControl.LoadAsync();
            UpdateApiConnectionStatus(true);
            return;
        }
        string endpoint = targetPath == "customers" ? "crm/customers?includeArchived=true" : "crm/" + targetPath;
        var data = await api.Send("GET", endpoint, null, cancellationToken);
        if (cancellationToken.IsCancellationRequested || Current?.Path != targetPath) return;
        UpdateApiConnectionStatus(true);

        List<JsonObject> loadedRows;
        if (data is JsonArray arr)
        {
            loadedRows = arr.Select(n => (JsonObject)n).ToList();
        }
        else if (data is JsonObject obj)
        {
            loadedRows = FlattenReportToRows(obj);
        }
        else
        {
            loadedRows = new List<JsonObject>();
        }

        if (api.Has("Customers.Manage") && targetPath is "job-orders" or "inquiries" or "complaints" or "feedbacks" or "payments")
        {
            var customers = (await api.Send("GET", "crm/customers?includeArchived=true", null, cancellationToken)).AsArray().ToDictionary(c => c["customerId"].ToString());
            if (cancellationToken.IsCancellationRequested || Current?.Path != targetPath) return;
            var jobs = targetPath is "payments" or "complaints" or "feedbacks"
                ? (await api.Send("GET", "crm/job-orders", null, cancellationToken)).AsArray().ToDictionary(j => j["jobOrderId"].ToString())
                : null;
            if (cancellationToken.IsCancellationRequested || Current?.Path != targetPath) return;
            foreach (var row in loadedRows)
            {
                JsonNode job = null;
                if (jobs != null && row["jobOrderId"] != null) jobs.TryGetValue(row["jobOrderId"].ToString(), out job);
                string customerId = (row["customerId"] ?? job?["customerId"])?.ToString();
                if (customerId != null && customers.TryGetValue(customerId, out var customer))
                {
                    row["customer"] = customer["fullName"]?.DeepClone();
                    if (string.IsNullOrWhiteSpace(row["customerName"]?.ToString()))
                        row["customerName"] = customer["fullName"]?.DeepClone();
                    row["customerContact"] = customer["contactNumber"]?.DeepClone();
                }
                else if (targetPath == "inquiries")
                {
                    string prospect = row["customerName"]?.ToString();
                    row["customer"] = !string.IsNullOrWhiteSpace(prospect) ? JsonValue.Create(prospect) : JsonValue.Create("Not recorded");
                }
                if (job != null)
                {
                    row["estimateNumber"] = job["estimateNumber"]?.DeepClone();
                    row["vehicleDetails"] = job["vehicleDetails"]?.DeepClone();
                    row["jobBalance"] = job["outstandingBalance"]?.DeepClone();
                    row["totalEstimatedCost"] = job["totalEstimatedCost"]?.DeepClone();
                    row["totalPaid"] = job["totalPaid"]?.DeepClone();
                    row["billingStatus"] = job["outstandingBalance"] == null ? "Estimate required" : job["outstandingBalance"].GetValue<decimal>() == 0 ? "Fully paid" : job["totalPaid"].GetValue<decimal>() > 0 ? "Partially paid" : "Unpaid";
                }
            }
        }
        if (targetPath == "workshop" && api.Has("Tasks.Assign"))
        {
            try
            {
                var assigneesData = await api.Send("GET", "crm/assignees", null, cancellationToken);
                if (!cancellationToken.IsCancellationRequested && assigneesData is JsonArray aArr)
                    workshopAssignees = aArr.Select(n => (JsonObject)n).ToList();
            }
            catch { }
        }
        if (cancellationToken.IsCancellationRequested || Current?.Path != targetPath) return;
        rows = loadedRows;
        SaveModuleCache(targetPath);
        ConfigureActions();
        Filter();
    }

    private void EnsurePlanBControls()
    {
        if (biControl == null)
        {
            biControl = new BusinessIntelligenceControl(
                api,
                NavigateFromBi,
                (q, lbl, full) => OpenOperationalReportAsync(q, lbl, full),
                OpenBiGraphDrilldown,
                (q, lbl, full) => OpenOperationalReportAsync(q, lbl, full, exportPdfDirectly: true)) { Visible = false };
            contentCardPanel.Controls.Add(biControl);
        }
        if (biDetailControl == null)
        {
            biDetailControl = new BiGraphDetailControl(
                api,
                onBackToBi: () =>
                {
                    if (biDetailControl != null) biDetailControl.Visible = false;
                    if (biControl != null) { biControl.Visible = true; biControl.BringToFront(); }
                },
                onOpenModule: NavigateFromBi) { Visible = false };
            contentCardPanel.Controls.Add(biDetailControl);
        }
        if (biActionsControl == null)
        {
            biActionsControl = new BusinessActionsControl(api, () => NavigateFromBi("bi", null)) { Visible = false };
            contentCardPanel.Controls.Add(biActionsControl);
        }
        if (retentionControl == null)
        {
            retentionControl = new CustomerRetentionControl(api) { Visible = false };
            contentCardPanel.Controls.Add(retentionControl);
        }
        if (termsControl == null)
        {
            termsControl = new TermsPolicyControl(api) { Visible = false };
            contentCardPanel.Controls.Add(termsControl);
        }
        if (branchControl == null)
        {
            branchControl = new BranchManagementControl(api, LoadBranchMetadataAsync) { Visible = false };
            contentCardPanel.Controls.Add(branchControl);
        }
        if (appointmentsControl == null)
        {
            appointmentsControl = new ManageAppointmentsControl(api) { Visible = false };
            contentCardPanel.Controls.Add(appointmentsControl);
        }
    }

    private void UpdateMaintenanceBanner()
    {
        string text = api.MaintenanceBanner?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(text))
        {
            if (maintenanceBannerPanel != null) maintenanceBannerPanel.Visible = false;
            return;
        }
        if (maintenanceBannerPanel == null && mainHostPanel != null)
        {
            maintenanceBannerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 32,
                BackColor = Color.FromArgb(254, 243, 199),
                Padding = new Padding(18, 0, 18, 0)
            };
            maintenanceBannerLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
                ForeColor = Color.FromArgb(146, 64, 14),
                UseMnemonic = false
            };
            maintenanceBannerPanel.Controls.Add(maintenanceBannerLabel);
            mainHostPanel.Controls.Add(maintenanceBannerPanel);
            mainHostPanel.Controls.SetChildIndex(maintenanceBannerPanel, mainHostPanel.Controls.Count - 1);
        }
        if (maintenanceBannerPanel != null && maintenanceBannerLabel != null)
        {
            maintenanceBannerLabel.Text = $"Platform Notice: {text}";
            maintenanceBannerPanel.Visible = true;
        }
    }

    private void OpenBiGraphDrilldown(string graphKey, string? segment, string rangeQuery)
    {
        using var popup = new Form
        {
            Text = "Business Intelligence — Drill-Down Details",
            Size = new Size(1220, 740),
            MinimumSize = new Size(980, 620),
            StartPosition = FormStartPosition.CenterParent,
            ShowInTaskbar = false,
            BackColor = RevCareTheme.AppBg
        };

        var detail = new BiGraphDetailControl(
            api,
            onBackToBi: () => popup.Close(),
            onOpenModule: (mod, seg) =>
            {
                popup.Close();
                NavigateFromBi(mod, seg);
            });
        detail.Dock = DockStyle.Fill;
        popup.Controls.Add(detail);
        popup.Shown += async (_, _) => await detail.LoadDrilldownAsync(graphKey, segment, rangeQuery);
        popup.ShowDialog(this);
    }

    private void NavigateFromBi(string targetPath, string? segment)
    {
        RadioButton? btn = targetPath switch
        {
            "customers" => customersMenu,
            "inquiries" => inquiriesMenu,
            "appointments" => appointmentsMenu,
            "complaints" => complaintsMenu,
            "feedbacks" => feedbackMenu,
            "retentions" => retentionsMenu,
            "job-orders" => ordersMenu,
            "workshop" => tasksMenu,
            "payments" => paymentsMenu,
            "insurance" => insuranceMenu,
            "bi" => biMenu,
            "bi-actions" => actionsMenu,
            "terms" => termsMenu,
            "staff" => staffMenu,
            "branches" => branchesMenu,
            _ => null
        };
        if (btn?.Tag != null)
        {
            if (targetPath == "retentions" && !string.IsNullOrWhiteSpace(segment))
            {
                EnsurePlanBControls();
                retentionControl?.SelectSegment(segment);
            }
            else if (targetPath == "bi-actions")
            {
                EnsurePlanBControls();
                biActionsControl?.SelectBranchFilter(biControl?.SelectedBranchId);
                if (!string.IsNullOrWhiteSpace(segment))
                    biActionsControl?.SelectStatusFilter(segment);
            }
            btn.Checked = true;
        }
    }

    private void ConfigureActions()
    {
        if (Current == null) return;
        string currentPath = Current.Path;
        if (currentPath is "bi" or "bi-actions" or "retentions" or "terms" or "branches" or "appointments")
        {
            EnsurePlanBControls();
            actions.Visible = false;
            add.Visible = false;
            workspace.Visible = false;
            if (workshopContentHost != null) workshopContentHost.Visible = false;
            biControl.Visible = currentPath == "bi";
            if (biDetailControl != null) biDetailControl.Visible = false;
            biActionsControl.Visible = currentPath == "bi-actions";
            retentionControl.Visible = currentPath == "retentions";
            termsControl.Visible = currentPath == "terms";
            branchControl.Visible = currentPath == "branches";
            appointmentsControl.Visible = currentPath == "appointments";
            if (biControl.Visible) biControl.BringToFront();
            if (biActionsControl.Visible) biActionsControl.BringToFront();
            if (retentionControl.Visible) retentionControl.BringToFront();
            if (termsControl.Visible) termsControl.BringToFront();
            if (branchControl.Visible) branchControl.BringToFront();
            if (appointmentsControl.Visible) appointmentsControl.BringToFront();
            return;
        }

        if (biControl != null) biControl.Visible = false;
        if (biDetailControl != null) biDetailControl.Visible = false;
        if (biActionsControl != null) biActionsControl.Visible = false;
        UpdateMaintenanceBanner();
        if (retentionControl != null) retentionControl.Visible = false;
        if (termsControl != null) termsControl.Visible = false;
        if (branchControl != null) branchControl.Visible = false;
        if (appointmentsControl != null) appointmentsControl.Visible = false;
        actions.Visible = true;
        workspace.Visible = true;
        if (workshopContentHost != null) workshopContentHost.Visible = true;

        actions.SuspendLayout();
        try
        {
        string path = Current.Path;
        workspace.Panel1Collapsed = true;
        jobSummary.Visible = false;
        ConfigureWorkshopVisibility();
        AdjustWorkspaceSplitter();

        bool isCustomers = path == "customers";
        bool isPayments = path == "payments";
        bool isInsurance = path == "insurance";
        bool isJobs = path == "job-orders";
        bool isWorkshop = path == "workshop";
        bool mechanicView = IsAssignedMechanicView();
        bool leadView = IsLeadWorkshopView();
        bool dashView = IsWorkshopDashboardView();
        bool supportsArchiveFilter = path is "customers" or "inquiries" or "complaints" or "feedbacks" or "job-orders";

        paymentStatusFilter.Visible = isPayments;
        billingStatusFilter.Visible = isPayments;
        insuranceStatusFilter.Visible = isInsurance;
        archiveStatusFilter.Visible = supportsArchiveFilter && (!isJobs || api.Has("Jobs.Delete"));
        if (archiveStatusFilter.Items.Count > 0)
        {
            string firstLabel = isJobs ? "Non-Archived" : "Active Only";
            if (!Equals(archiveStatusFilter.Items[0], firstLabel))
            {
                bool prevSwitch = switchingModule;
                switchingModule = true;
                try { archiveStatusFilter.Items[0] = firstLabel; }
                finally { switchingModule = prevSwitch; }
            }
        }
        jobStatusFilter.Visible = isWorkshop || isJobs;
        branchFilter.Visible = string.IsNullOrWhiteSpace(api.BranchCode) && branchFilter.Items.Count > 2
            && path is "customers" or "inquiries" or "appointments" or "complaints" or "feedbacks" or "job-orders" or "payments" or "insurance" or "workshop" or "staff";
        workshopViewMode.Visible = isWorkshop && dashView;
        feedbackModeFilter.Visible = path is "feedbacks" or "complaints";
        if (feedbackModeFilter.Visible)
        {
            int targetIdx = path == "complaints" ? 1 : 0;
            if (feedbackModeFilter.SelectedIndex != targetIdx)
            {
                bool prevSwitch = switchingModule;
                switchingModule = true;
                try { feedbackModeFilter.SelectedIndex = targetIdx; }
                finally { switchingModule = prevSwitch; }
            }
        }
        workshopDashboardPanel.Visible = isWorkshop && dashView;
        if (readinessStripPanel != null) readinessStripPanel.Visible = isWorkshop && dashView;
        if (isWorkshop && dashView) ConfigureWorkshopDashboardLayout(leadView);
        else if (workshopTabControl != null && workshopContentHost != null && contentCardPanel != null)
        {
            if (workshopContentHost.Parent != contentCardPanel)
            {
                contentCardPanel.Controls.Add(workshopContentHost);
                workshopContentHost.BringToFront();
            }
            workshopTabControl.Visible = false;
        }
        search.PlaceholderText = isWorkshop
            ? (leadView ? "Search job #, customer, vehicle, task, or staff..." : "Search job #, customer, vehicle, or task...")
            : "Search records...";
        bool groupedTech = IsGroupedMechanicView();
        taskStatusFilter.Visible = isWorkshop && dashView && !groupedTech;
        clearSearch.Visible = true;
        refresh.Visible = true;

        add.Visible = !isWorkshop && (!isJobs || api.Has("Jobs.Manage")) && (!isInsurance || api.Has("Payments.Record"));
        viewDetailsBtn.Visible = !isWorkshop || dashView;
        viewProfileBtn.Visible = isCustomers;
        manageVehiclesBtn.Visible = isCustomers;

        edit.Visible = path is "inquiries" or "complaints" or "feedbacks" or "staff"
            || (isJobs && api.Has("Jobs.Manage"))
            || (isWorkshop && dashView && !groupedTech && (api.Has("Tasks.Update") || api.Has("Tasks.UpdateAssigned")));
        edit.Text = isWorkshop ? "Update Notes" : path == "staff" ? "Edit / Set PIN" : "Edit";
        edit.Width = isWorkshop || path == "staff" ? 108 : 68;

        archive.Visible = false;
        restoreBtn.Visible = false;

        progress.Visible = (isJobs || (isWorkshop && leadView)) && (api.Has("Jobs.Start") || api.Has("Jobs.Complete") || api.Has("Jobs.Release"));
        assign.Visible = (isJobs || (isWorkshop && leadView)) && api.Has("Tasks.Assign");
        assign.Text = "Assign Mechanic";

        convert.Visible = path == "inquiries" && api.HasFeature("Btn.Inquiries.Convert");
        appointmentsBtn.Visible = false;
        servicesCatalogBtn.Visible = (isJobs || isWorkshop) && api.Has("Services.Manage") && api.HasModule("Services") && api.HasFeature("Btn.Services.EditPricing");
        manageBranchesBtn.Visible = path == "staff" && api.HasModule("Branching") && api.Has("Staff.Manage");
        termsPolicyBtn.Visible = false;
        termsAcceptance.Visible = false;
        cancelJobBtn.Visible = false;
        printWorkOrder.Visible = false;

        previewReceipt.Visible = isPayments && api.HasFeature("Btn.Reports.ExportPrint");
        cancellationsRefundsBtn.Visible = isPayments && (api.HasFeature("Btn.JobOrders.Cancel") || api.HasFeature("Btn.Payments.VoidRefund"));
        operationalReportBtn.Visible = false;
        reviewInsuranceBtn.Visible = isInsurance && api.Has("Payments.Record") && api.HasFeature("Btn.Insurance.Manage");
        recordInsurancePaymentBtn.Visible = isInsurance && api.Has("Payments.Record") && api.HasFeature("Btn.Insurance.Manage");
        moreActionsBtn.Visible = !isWorkshop;

        UpdateRecordActionButtons();
        }
        finally
        {
            actions.ResumeLayout(true);
        }
    }

    private void UpdateRecordActionButtons()
    {
        bool hasSel = Selected != null;
        string path = Current?.Path ?? "";
        bool isWorkshop = path == "workshop";
        bool mechanicView = IsAssignedMechanicView();
        bool isPayments = path == "payments";
        bool isInsurance = path == "insurance";
        bool isJobs = path == "job-orders";
        bool isCustomers = path == "customers";

        string jobStatus = Selected?[isWorkshop ? "jobStatus" : "status"]?.ToString() ?? "";
        bool supportsArchiveFilter = path is "customers" or "inquiries" or "complaints" or "feedbacks" or "job-orders";
        bool isArchivedRow = hasSel && supportsArchiveFilter &&
            (isJobs ? (Selected["isArchived"]?.GetValue<bool>() ?? false) : ((Selected["isActive"]?.GetValue<bool>() ?? true) == false));

        viewDetailsBtn.Enabled = hasSel;
        viewProfileBtn.Enabled = hasSel && isCustomers;
        manageVehiclesBtn.Enabled = hasSel && isCustomers;
        string taskStatus = isWorkshop ? (Selected?["status"]?.ToString() ?? "") : "";
        edit.Enabled = hasSel && (!isJobs || (!isArchivedRow && jobStatus is not ("Completed" or "Released" or "Cancelled"))) && (!isWorkshop || (jobStatus == "In Progress" && taskStatus == "Ongoing"));
        archive.Enabled = hasSel && !isArchivedRow && (!isJobs || jobStatus is "Released" or "Cancelled");
        restoreBtn.Enabled = isArchivedRow;

        string nextPermission = JobWorkflowLabels.NextPermission(jobStatus);
        bool leadView = IsLeadWorkshopView();
        bool dashView = IsWorkshopDashboardView();
        progress.Text = (isJobs || (isWorkshop && leadView)) && !hasSel ? "Start / Complete" : JobWorkflowLabels.NextAction(jobStatus);
        progress.Enabled = hasSel && !isArchivedRow && nextPermission != null && api.Has(nextPermission);
        assign.Enabled = hasSel && (isJobs ? (!isArchivedRow && jobStatus is "In Queue" or "In Progress") : (isWorkshop && leadView && jobStatus is "In Queue" or "In Progress"));
        convert.Enabled = hasSel;

        termsPolicyBtn.Enabled = isJobs && (hasSel || api.Has("Staff.Manage"));
        termsAcceptance.Enabled = hasSel && isJobs && !isArchivedRow && jobStatus is not ("Cancelled" or "Released");
        cancelJobBtn.Enabled = hasSel && isJobs && !isArchivedRow && jobStatus is not ("Cancelled" or "Released");

        cancellationsRefundsBtn.Enabled = isPayments;
        operationalReportBtn.Enabled = isPayments && api.Has("Reports.Read");
        string claimStatus = isInsurance ? (Selected?["status"]?.ToString() ?? "") : "";
        decimal remCov = isInsurance ? (Selected?["remainingCoverage"]?.GetValue<decimal>() ?? 0m) : 0m;
        reviewInsuranceBtn.Enabled = hasSel && isInsurance && claimStatus == "Pending";
        recordInsurancePaymentBtn.Enabled = hasSel && isInsurance && claimStatus == "Approved" && remCov > 0m;
        previewReceipt.Enabled = hasSel && isPayments;
        printWorkOrder.Enabled = (isWorkshop && selectedJobId != null) || (isJobs && hasSel);
        viewTasksPopUp.Enabled = isWorkshop && (!dashView || IsGroupedMechanicView()) && hasSel;
    }

    private void ShowMoreActionsMenu()
    {
        if (Current == null) return;
        moreActionsMenu.Items.Clear();

        string path = Current.Path;
        bool hasSel = Selected != null;
        bool isJobs = path == "job-orders";
        bool isPayments = path == "payments";
        bool isInsurance = path == "insurance";
        bool supportsArchiveFilter = path is "customers" or "inquiries" or "complaints" or "feedbacks" or "job-orders";
        string jobStatus = Selected?["status"]?.ToString() ?? "";
        bool isArchivedRow = hasSel && supportsArchiveFilter &&
            (isJobs ? (Selected["isArchived"]?.GetValue<bool>() ?? false) : ((Selected["isActive"]?.GetValue<bool>() ?? true) == false));

        void AddItem(string text, bool enabled, Func<Task> action, Color? foreColor = null)
        {
            var item = new ToolStripMenuItem(text) { Enabled = enabled };
            if (foreColor.HasValue) item.ForeColor = foreColor.Value;
            item.Click += async (_, _) => await Run(action);
            moreActionsMenu.Items.Add(item);
        }

        if (isJobs)
        {
            if (api.HasModule("JobTasks") && api.Has("Workshop.Read"))
            {
                AddItem("View Service Tasks", hasSel, async () =>
                {
                    string jid = Selected?["jobOrderId"]?.ToString();
                    if (string.IsNullOrWhiteSpace(jid)) return;
                    using var dlg = new TenantServiceTasksDialogForm(api, jid, async _ => await OpenWorkOrderAsync(), IsCrmModulesOnly());
                    dlg.ShowDialog(this);
                    await Reload();
                });
            }
            if (api.Has("Jobs.Manage"))
            {
                AddItem("Terms & Policy", (hasSel || api.Has("Staff.Manage")) && api.HasFeature("Btn.Terms.EditPolicy"), OpenTermsPolicyAsync);
                AddItem("Accept Terms", hasSel && !isArchivedRow && jobStatus is not ("Cancelled" or "Released"), RecordTermsAcceptanceAsync);
            }
            AddItem("Work Order Copy", hasSel && api.HasFeature("Btn.Reports.ExportPrint"), OpenWorkOrderAsync);
            if (api.Has("Payments.Record") && api.HasModule("Payments") && api.HasFeature("Btn.Insurance.Manage"))
            {
                AddItem("File Insurance Claim...", hasSel && !isArchivedRow && jobStatus is not ("Cancelled" or "Released"), async () =>
                {
                    if (Selected?["jobOrderId"] == null || !int.TryParse(Selected["jobOrderId"].ToString(), out int jid)) return;
                    using var claimDlg = new TenantInsuranceClaimForm(api, jid);
                    if (claimDlg.ShowDialog(this) == DialogResult.OK)
                        await Reload();
                });
            }
            if (api.Has("Jobs.Manage"))
                AddItem("Cancel Job", hasSel && !isArchivedRow && jobStatus is not ("Cancelled" or "Released") && api.HasFeature("Btn.JobOrders.Cancel"), OpenCancelJobDialogAsync, RevCareTheme.Danger);
            if (api.Has("Jobs.Delete") && api.HasFeature("Btn.JobOrders.ArchiveRestore"))
            {
                moreActionsMenu.Items.Add(new ToolStripSeparator());
                AddItem("Archive Job", hasSel && !isArchivedRow && jobStatus is "Released" or "Cancelled", ArchiveAsync, RevCareTheme.Danger);
                if (archiveStatusFilter.SelectedIndex != 0 || isArchivedRow)
                    AddItem("Restore Job", isArchivedRow, RestoreAsync, RevCareTheme.Success);
            }
        }
        else if (isPayments)
        {
            if (api.Has("Reports.Read") && (api.HasModule("Reports") || api.HasModule("Payments")) && api.HasFeature("Btn.Reports.ExportPrint"))
                AddItem("Operational Report", true, () => OpenOperationalReportAsync());
            if (api.Has("Payments.Correct") && api.HasFeature("Btn.Payments.VoidRefund"))
            {
                if (moreActionsMenu.Items.Count > 0) moreActionsMenu.Items.Add(new ToolStripSeparator());
                AddItem("Void Payment", hasSel, ArchiveAsync, RevCareTheme.Danger);
            }
        }
        else if (isInsurance)
        {
            string claimStatus = Selected?["status"]?.ToString() ?? "";
            decimal remCov = Selected?["remainingCoverage"]?.GetValue<decimal>() ?? 0m;
            if (api.Has("Payments.Record") && api.HasFeature("Btn.Insurance.Manage"))
            {
                AddItem("Review (Approve / Decline)", hasSel && claimStatus == "Pending", OpenInsuranceReviewAsync);
                AddItem("Record Insurer Payment", hasSel && claimStatus == "Approved" && remCov > 0m, OpenInsurancePaymentAsync, RevCareTheme.Success);
                moreActionsMenu.Items.Add(new ToolStripSeparator());
            }
            AddItem("Open Linked Job Order", hasSel && Selected?["jobOrderId"] != null, () =>
            {
                if (Selected?["jobOrderId"] != null && int.TryParse(Selected["jobOrderId"].ToString(), out int jid))
                {
                    using var jobDlg = new JobOrderDetailsDialogForm(api, jid, async _ => await OpenWorkOrderAsync(), IsCrmModulesOnly(), async (pid, _) => await OpenReceiptByIdAsync(pid));
                    jobDlg.ShowDialog(this);
                }
                return Reload();
            });
        }
        else if (path == "staff")
        {
            if (api.Has("Staff.Manage"))
            {
                var snap = Selected?.DeepClone() as JsonObject;
                bool hasPin = snap?["hasPin"]?.GetValue<bool>() ?? false;
                bool isActive = snap?["isActive"]?.GetValue<bool>() ?? true;
                string uid = snap?["userId"]?.ToString() ?? "";
                string name = snap?["displayName"]?.ToString() ?? "this staff member";

                async Task UpdateSelectedStaffAsync(bool clearPin, bool targetActive)
                {
                    if (snap == null || string.IsNullOrWhiteSpace(uid)) return;
                    string baseRole = snap["baseRole"]?.ToString() ?? "";
                    if (string.IsNullOrWhiteSpace(baseRole))
                    {
                        string raw = snap["role"]?.ToString() ?? "";
                        int colon = raw.IndexOf(':');
                        baseRole = colon > 0 ? raw[..colon].Trim() : raw;
                    }
                    await api.Send("PUT", $"crm/staff/{Uri.EscapeDataString(uid)}", new JsonObject
                    {
                        ["displayName"] = snap["displayName"]?.ToString() ?? name,
                        ["role"] = baseRole,
                        ["branchCode"] = snap["branchCode"]?.ToString() ?? "",
                        ["isActive"] = targetActive,
                        ["clearPin"] = clearPin,
                        ["rowVersion"] = snap["rowVersion"]?.DeepClone()
                    });
                    await Reload();
                }

                AddItem("Clear Bay PIN", hasSel && hasPin, async () =>
                {
                    if (string.IsNullOrWhiteSpace(uid)) return;
                    if (MessageBox.Show(this, $"Clear the Bay PIN for {name}?", "Clear Bay PIN", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                        return;
                    await UpdateSelectedStaffAsync(clearPin: true, targetActive: isActive);
                }, RevCareTheme.Danger);

                AddItem(isActive ? "Deactivate Staff" : "Reactivate Staff", hasSel, async () =>
                {
                    if (string.IsNullOrWhiteSpace(uid)) return;
                    string verb = isActive ? "deactivate" : "reactivate";
                    if (MessageBox.Show(this, $"Are you sure you want to {verb} {name}?", "Staff Status", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                        return;
                    await UpdateSelectedStaffAsync(clearPin: false, targetActive: !isActive);
                }, isActive ? RevCareTheme.Danger : RevCareTheme.Success);
            }
            if (api.HasModule("Branching") && api.Has("Staff.Manage"))
            {
                if (moreActionsMenu.Items.Count > 0) moreActionsMenu.Items.Add(new ToolStripSeparator());
                AddItem("Manage Branches...", true, async () =>
                {
                    using var branchDlg = new BranchManagementDialogForm(api);
                    branchDlg.ShowDialog(this);
                    await LoadBranchMetadataAsync();
                });
            }
        }
        else if (supportsArchiveFilter)
        {
            if (path == "customers")
                AddItem("Edit Customer", hasSel, () => EditAsync(true));
            AddItem("Archive", hasSel && !isArchivedRow, ArchiveAsync, RevCareTheme.Danger);
            if (archiveStatusFilter.SelectedIndex != 0 || isArchivedRow)
                AddItem("Restore", isArchivedRow, RestoreAsync, RevCareTheme.Success);
        }

        if (moreActionsMenu.Items.Count > 0)
            moreActionsMenu.Show(moreActionsBtn, new Point(0, moreActionsBtn.Height));
    }

    private void Filter(bool rebuildJobs = true)
    {
        string prevFirstRowKey = null;
        if (records.FirstDisplayedScrollingRowIndex >= 0 && records.FirstDisplayedScrollingRowIndex < records.Rows.Count
            && records.Rows[records.FirstDisplayedScrollingRowIndex].DataBoundItem is DataRowView firstView
            && firstView.DataView?.Table?.Columns.Contains("__key") == true)
        {
            prevFirstRowKey = firstView["__key"]?.ToString();
        }
        int prevHScroll = records.HorizontalScrollingOffset;
        records.SuspendLayout();
        bindingRecords = true;
        try
        {
            string selectedId = selectedRecordId;
            string query = search.Text.Trim();

            IEnumerable<JsonObject> filtered = rows;
            if (branchFilter.Visible && branchFilter.SelectedItem is BranchFilterOption bOpt && bOpt.BranchId > 0)
            {
                if (Current?.Path == "staff")
                {
                    string wantedCode = branchNamesById.GetValueOrDefault(bOpt.BranchId, "");
                    filtered = filtered.Where(r => string.Equals(r["branchCode"]?.ToString(), wantedCode, StringComparison.OrdinalIgnoreCase));
                }
                else
                {
                    filtered = filtered.Where(r => int.TryParse(r["branchId"]?.ToString(), out int bid) && bid == bOpt.BranchId);
                }
            }

        if (Current?.Path == "payments")
        {
            if (query.Length > 0)
            {
                filtered = filtered.Where(r =>
                {
                    int pid = int.TryParse(r["paymentId"]?.ToString(), out var p) ? p : 0;
                    bool matchesReceipt = ReportTemplateBuilder.MatchesReceiptReference(pid, query);
                    string cust = r["customer"]?.ToString() ?? "";
                    string contact = r["customerContact"]?.ToString() ?? "";
                    string jid = r["jobOrderId"]?.ToString() ?? "";
                    string est = r["estimateNumber"]?.ToString() ?? "";
                    string ptype = r["paymentType"]?.ToString() ?? "";
                    string pmethod = r["paymentMethod"]?.ToString() ?? "";

                    return matchesReceipt ||
                           cust.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           contact.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           jid.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           est.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           ptype.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           pmethod.Contains(query, StringComparison.OrdinalIgnoreCase);
                });
            }

            if (paymentStatusFilter.SelectedIndex == 1)
                filtered = filtered.Where(r => r["isVoided"]?.GetValue<bool>() == false);
            else if (paymentStatusFilter.SelectedIndex == 2)
                filtered = filtered.Where(r => r["isVoided"]?.GetValue<bool>() == true);
            else if (paymentStatusFilter.SelectedIndex == 3)
                filtered = filtered.Where(r => r["isVoided"]?.GetValue<bool>() == true && (r["voidReason"]?.ToString()?.Contains("Counterfeit", StringComparison.OrdinalIgnoreCase) == true));

            if (billingStatusFilter.SelectedIndex == 1)
                filtered = filtered.Where(r => r["billingStatus"]?.ToString() == "Unpaid");
            else if (billingStatusFilter.SelectedIndex == 2)
                filtered = filtered.Where(r => r["billingStatus"]?.ToString() == "Partially paid");
            else if (billingStatusFilter.SelectedIndex == 3)
                filtered = filtered.Where(r => r["billingStatus"]?.ToString() == "Fully paid");
        }
        else if (Current?.Path == "insurance")
        {
            if (query.Length > 0)
            {
                filtered = filtered.Where(r =>
                {
                    string claimRef = r["claimReference"]?.ToString() ?? "";
                    string provider = r["providerName"]?.ToString() ?? "";
                    string jobRef = r["jobReference"]?.ToString() ?? "";
                    string cust = r["customerName"]?.ToString() ?? "";
                    string veh = r["vehicleDisplay"]?.ToString() ?? "";
                    string st = r["status"]?.ToString() ?? "";
                    string state = r["settlementState"]?.ToString() ?? "";

                    return claimRef.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           provider.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           jobRef.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           cust.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           veh.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           st.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           state.Contains(query, StringComparison.OrdinalIgnoreCase);
                });
            }

            if (insuranceStatusFilter.SelectedIndex > 0)
            {
                string wanted = insuranceStatusFilter.SelectedItem?.ToString() ?? "";
                filtered = filtered.Where(r => string.Equals(r["status"]?.ToString(), wanted, StringComparison.OrdinalIgnoreCase));
            }
        }
        else if (Current?.Path == "customers")
        {
            if (query.Length > 0)
            {
                filtered = filtered.Where(r =>
                {
                    string first = r["firstName"]?.ToString() ?? "";
                    string last = r["lastName"]?.ToString() ?? "";
                    string name = r["fullName"]?.ToString() ?? "";
                    string contact = r["contactNumber"]?.ToString() ?? "";
                    string email = r["email"]?.ToString() ?? "";
                    return first.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           last.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           contact.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           email.Contains(query, StringComparison.OrdinalIgnoreCase);
                });
            }
        }
        else if (Current?.Path == "workshop")
        {
            if (query.Length > 0)
            {
                filtered = filtered.Where(r =>
                {
                    string cust = r["customer"]?.ToString() ?? "";
                    string jid = r["jobOrderId"]?.ToString() ?? "";
                    string tid = r["jobTaskId"]?.ToString() ?? "";
                    string joRef = int.TryParse(jid, out int jn) ? $"JO-{jn:D5}" : "";
                    string tskRef = long.TryParse(tid, out long tn) ? $"TSK-{tn:D5}" : "";
                    string veh = r["vehicleDetails"]?.ToString() ?? "";
                    string svc = r["serviceNameSnapshot"]?.ToString() ?? r["serviceId"]?.ToString() ?? "";
                    string tech = r["assignedTo"]?.ToString() ?? "";
                    return cust.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           jid.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           tid.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           joRef.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           tskRef.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           veh.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           svc.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           tech.Contains(query, StringComparison.OrdinalIgnoreCase);
                });
            }

            if (IsWorkshopDashboardView())
            {
                bool leadView = IsLeadWorkshopView();
                var allTasks = rows.Where(r => (r["jobTaskId"]?.GetValue<long>() ?? 0) > 0).ToList();
                var requiredTasks = allTasks.Where(r => r["status"]?.ToString() is not ("Cancelled" or "Withdrawn")).ToList();

                static bool IsReadyTask(JsonObject r) =>
                    r["isReadyToStart"]?.GetValue<bool>()
                    ?? (r["status"]?.ToString() == "Pending" && r["jobStatus"]?.ToString() == "In Progress" && !(r["isPendingCancellation"]?.GetValue<bool>() ?? false));

                static bool IsWaitingTask(JsonObject r) =>
                    r["status"]?.ToString() == "Pending" && r["jobStatus"]?.ToString() == "In Queue" && !(r["isPendingCancellation"]?.GetValue<bool>() ?? false);

                if (leadView)
                {
                    cardJobsValue.Text = rows
                        .Where(r => r["jobStatus"]?.ToString() is "In Queue" or "In Progress" or "Completed")
                        .Select(r => r["jobOrderId"]?.ToString())
                        .Where(s => !string.IsNullOrEmpty(s))
                        .Distinct()
                        .Count()
                        .ToString();
                    cardPendingValue.Text = requiredTasks.Count(r => r["status"]?.ToString() == "Pending").ToString();
                    cardOngoingValue.Text = requiredTasks.Count(r => r["status"]?.ToString() == "Ongoing").ToString();
                    cardCompletedValue.Text = requiredTasks.Count(r => r["status"]?.ToString() is "Done" or "Completed").ToString();
                    cardReadyValue.Text = requiredTasks.Count(IsReadyTask).ToString();
                    cardWaitingValue.Text = requiredTasks.Count(IsWaitingTask).ToString();
                    cardUnassignedValue.Text = requiredTasks.Count(r => string.IsNullOrWhiteSpace(r["assignedUserId"]?.ToString())).ToString();
                    cardReadyCompleteValue.Text = rows
                        .Where(r => r["isJobReadyForCompletion"]?.GetValue<bool>() ?? false)
                        .Select(r => r["jobOrderId"]?.ToString())
                        .Where(s => !string.IsNullOrEmpty(s))
                        .Distinct()
                        .Count()
                        .ToString();
                    BindStaffWorkload(rows);
                }
                else
                {
                    cardJobsValue.Text = allTasks.Select(r => r["jobOrderId"]?.ToString()).Where(s => !string.IsNullOrEmpty(s)).Distinct().Count().ToString();
                    cardPendingValue.Text = allTasks.Count(r => r["status"]?.ToString() == "Pending").ToString();
                    cardOngoingValue.Text = allTasks.Count(r => r["status"]?.ToString() == "Ongoing").ToString();
                    cardCompletedValue.Text = allTasks.Count(r => r["status"]?.ToString() is "Done" or "Completed").ToString();
                    cardReadyValue.Text = allTasks.Count(IsReadyTask).ToString();
                    cardWaitingValue.Text = allTasks.Count(IsWaitingTask).ToString();
                }

                if (leadView && !string.IsNullOrWhiteSpace(selectedStaffUserId))
                {
                    filtered = filtered.Where(r => string.Equals(r["assignedUserId"]?.ToString(), selectedStaffUserId, StringComparison.OrdinalIgnoreCase));
                }

                if (jobStatusFilter.SelectedIndex > 0)
                {
                    string selectedJobStatus = jobStatusFilter.SelectedItem?.ToString() ?? "";
                    if (selectedJobStatus == "Active Jobs")
                        filtered = filtered.Where(r => r["jobStatus"]?.ToString() is "In Queue" or "In Progress" or "Completed");
                    else
                        filtered = filtered.Where(r => string.Equals(r["jobStatus"]?.ToString(), selectedJobStatus, StringComparison.OrdinalIgnoreCase));
                }

                if (leadView && !string.IsNullOrEmpty(activeLeadCardFilter))
                {
                    filtered = activeLeadCardFilter switch
                    {
                        "ReadyToStart" => filtered.Where(r => (r["jobTaskId"]?.GetValue<long>() ?? 0) > 0 && IsReadyTask(r)),
                        "WaitingJobStart" => filtered.Where(r => (r["jobTaskId"]?.GetValue<long>() ?? 0) > 0 && IsWaitingTask(r)),
                        "Unassigned" => filtered.Where(r => (r["jobTaskId"]?.GetValue<long>() ?? 0) > 0 && r["status"]?.ToString() is not ("Cancelled" or "Withdrawn") && string.IsNullOrWhiteSpace(r["assignedUserId"]?.ToString())),
                        "ReadyForCompletion" => filtered.Where(r => r["isJobReadyForCompletion"]?.GetValue<bool>() ?? false),
                        _ => filtered
                    };
                }

                if (IsGroupedMechanicView())
                {
                    var groupedJobs = new List<JsonObject>();
                    var groupSource = leadView ? filtered : filtered.Where(r => (r["jobTaskId"]?.GetValue<long>() ?? 0) > 0);
                    foreach (var group in groupSource.GroupBy(r => r["jobOrderId"]?.ToString()))
                    {
                        var first = group.First();
                        var groupTasks = group.Where(t => (t["jobTaskId"]?.GetValue<long>() ?? 0) > 0).ToList();
                        var groupRequiredTasks = groupTasks.Where(t => t["status"]?.ToString() is not ("Cancelled" or "Withdrawn")).ToList();
                        int pendingCnt = groupRequiredTasks.Count(t => t["status"]?.ToString() == "Pending");
                        int ongoingCnt = groupRequiredTasks.Count(t => t["status"]?.ToString() == "Ongoing");
                        int doneCnt = groupRequiredTasks.Count(t => t["status"]?.ToString() is "Done" or "Completed");
                        int reqTotal = leadView
                            ? (first["jobTaskCount"]?.GetValue<int>() ?? groupRequiredTasks.Count)
                            : groupTasks.Count;
                        int overallDone = leadView
                            ? (first["jobDoneCount"]?.GetValue<int>() ?? doneCnt)
                            : doneCnt;

                        var obj = new JsonObject
                        {
                            ["jobOrderId"] = first["jobOrderId"]?.DeepClone(),
                            ["customer"] = JsonValue.Create(string.IsNullOrWhiteSpace(first["customer"]?.ToString()) ? "Not recorded" : first["customer"]!.ToString()),
                            ["vehicleDetails"] = JsonValue.Create(string.IsNullOrWhiteSpace(first["vehicleDetails"]?.ToString()) ? "Not recorded" : first["vehicleDetails"]!.ToString()),
                            ["pendingCount"] = JsonValue.Create(pendingCnt),
                            ["ongoingCount"] = JsonValue.Create(ongoingCnt),
                            ["completedCount"] = JsonValue.Create(doneCnt),
                            ["jobStatus"] = JsonValue.Create(first["jobStatus"]?.ToString() ?? ""),
                            ["jobRowVersion"] = first["jobRowVersion"]?.DeepClone(),
                            ["assignedUserId"] = first["responsibleMechanicUserId"]?.DeepClone() ?? first["assignedUserId"]?.DeepClone()
                        };
                        if (leadView)
                        {
                            obj["responsibleMechanic"] = JsonValue.Create(string.IsNullOrWhiteSpace(first["responsibleMechanic"]?.ToString()) ? "Unassigned" : first["responsibleMechanic"]!.ToString());
                            obj["requiredTasks"] = JsonValue.Create(reqTotal);
                            obj["overallProgress"] = JsonValue.Create($"{overallDone} / {reqTotal} done");
                        }
                        else
                        {
                            var techNames = groupTasks
                                .Select(t => t["assignedTo"]?.ToString())
                                .Where(n => !string.IsNullOrWhiteSpace(n) && n != "Unassigned")
                                .Distinct(StringComparer.OrdinalIgnoreCase)
                                .ToList();
                            obj["assignedTo"] = JsonValue.Create(techNames.Count > 0 ? string.Join(", ", techNames) : "Unassigned");
                            obj["assignedTasks"] = JsonValue.Create(reqTotal);
                            obj["myProgress"] = JsonValue.Create($"{doneCnt} / {reqTotal} done");
                        }
                        groupedJobs.Add(obj);
                    }
                    visible = groupedJobs;
                }
                else
                {
                    var taskRows = filtered.Where(r => (r["jobTaskId"]?.GetValue<long>() ?? 0) > 0);
                    if (taskStatusFilter.SelectedIndex > 0)
                    {
                        string wanted = taskStatusFilter.SelectedItem?.ToString() ?? "";
                        taskRows = taskRows.Where(r => string.Equals(r["status"]?.ToString(), wanted, StringComparison.OrdinalIgnoreCase)
                            || (wanted == "Done" && string.Equals(r["status"]?.ToString(), "Completed", StringComparison.OrdinalIgnoreCase)));
                    }
                    visible = taskRows.ToList();
                }
            }
            else
            {
                string selectedJobStatus = jobStatusFilter.SelectedIndex > 0 ? jobStatusFilter.SelectedItem?.ToString() : null;
                var grouped = new List<JsonObject>();
                foreach (var group in filtered.GroupBy(r => r["jobOrderId"]?.ToString()))
                {
                    var first = group.First();
                    int count = first["jobTaskCount"]?.GetValue<int>() ?? group.Count(t => (t["jobTaskId"]?.GetValue<long>() ?? 0) > 0);
                    if (IsCrmModulesOnly() && count == 0) continue;
                    int done = first["jobDoneCount"]?.GetValue<int>() ?? group.Count(t => t["status"]?.ToString() is "Done" or "Completed");
                    string stage = first["jobStatus"]?.ToString() ?? "";
                    if (selectedJobStatus == "Active Jobs" && stage is not ("In Queue" or "In Progress" or "Completed"))
                        continue;
                    if (selectedJobStatus != null && selectedJobStatus != "Active Jobs" && !string.Equals(stage, selectedJobStatus, StringComparison.OrdinalIgnoreCase))
                        continue;

                    grouped.Add(new JsonObject
                    {
                        ["jobOrderId"] = first["jobOrderId"]?.DeepClone(),
                        ["jobTaskId"] = first["jobOrderId"]?.DeepClone(),
                        ["customer"] = JsonValue.Create(string.IsNullOrWhiteSpace(first["customer"]?.ToString()) ? "Not recorded" : first["customer"]!.ToString()),
                        ["vehicleDetails"] = JsonValue.Create(string.IsNullOrWhiteSpace(first["vehicleDetails"]?.ToString()) ? "Not recorded" : first["vehicleDetails"]!.ToString()),
                        ["progress"] = JsonValue.Create($"{done} / {count} done"),
                        ["jobStatus"] = JsonValue.Create(stage)
                    });
                }
                visible = grouped;
            }
        }
        else
        {
            if (query.Length > 0)
            {
                filtered = filtered.Where(r => r.Any(p => p.Key != "rowVersion" && (p.Value?.ToString() ?? "").Contains(query, StringComparison.OrdinalIgnoreCase)));
            }
        }

        if (Current?.Path is "customers" or "inquiries" or "complaints" or "feedbacks" or "job-orders")
        {
            bool isJobsModule = Current.Path == "job-orders";
            if (archiveStatusFilter.SelectedIndex == 0)
                filtered = filtered.Where(r => isJobsModule ? !(r["isArchived"]?.GetValue<bool>() ?? false) : (r["isActive"]?.GetValue<bool>() ?? true));
            else if (archiveStatusFilter.SelectedIndex == 1)
                filtered = filtered.Where(r => isJobsModule ? (r["isArchived"]?.GetValue<bool>() ?? false) : ((r["isActive"]?.GetValue<bool>() ?? true) == false));

            if (isJobsModule && jobStatusFilter.SelectedIndex > 0)
            {
                string wantedJobStage = jobStatusFilter.SelectedItem?.ToString() ?? "";
                if (wantedJobStage == "Active Jobs")
                    filtered = filtered.Where(r => r["status"]?.ToString() is "In Queue" or "In Progress" or "Completed");
                else
                    filtered = filtered.Where(r => string.Equals(r["status"]?.ToString(), wantedJobStage, StringComparison.OrdinalIgnoreCase));
            }
        }

        if (Current?.Path != "workshop")
        {
            visible = filtered.ToList();
            if (Current?.Path == "inquiries")
            {
                foreach (var r in visible)
                {
                    if (string.IsNullOrWhiteSpace(r["customer"]?.ToString()))
                    {
                        string prospect = r["customerName"]?.ToString();
                        r["customer"] = !string.IsNullOrWhiteSpace(prospect) ? JsonValue.Create(prospect) : JsonValue.Create("Not recorded");
                    }
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(recordsSortColumn))
        {
            visible.Sort((a, b) =>
            {
                int cmp = TableViewHelper.CompareValues(a[recordsSortColumn]?.ToString(), b[recordsSortColumn]?.ToString());
                return recordsSortAscending ? cmp : -cmp;
            });
        }

        totalFilteredRecords = visible.Count;
        visible = TableViewHelper.SlicePage(visible, recordsPage, pageSize, out recordsPage, out totalRecordPages);

        var available = visible.SelectMany(r => r.Select(p => p.Key)).Distinct().Where(k => !k.Contains("rowVersion", StringComparison.OrdinalIgnoreCase) && k != "tasks" && k != "payments" && k != "submissionId" && k != "passwordHash").ToList();
        var columns = Current?.Path == "workshop"
            ? (IsGroupedMechanicView()
                ? (IsLeadWorkshopView()
                    ? new[] { "jobOrderId", "customer", "vehicleDetails", "responsibleMechanic", "requiredTasks", "overallProgress", "jobStatus" }
                    : new[] { "jobOrderId", "customer", "vehicleDetails", "assignedTo", "assignedTasks", "myProgress", "jobStatus" })
                : (IsWorkshopDashboardView()
                    ? (IsLeadWorkshopView()
                        ? new[] { "jobTaskId", "jobOrderId", "vehicleDetails", "serviceId", "requiredQualification", "assignedTo", "jobStatus", "status", "startedAtUtc", "finishedAtUtc" }
                        : new[] { "jobTaskId", "jobOrderId", "vehicleDetails", "serviceId", "assignedTo", "jobStatus", "status", "startedAtUtc", "finishedAtUtc" })
                    : DisplayColumns("workshop-jobs")))
            : DisplayColumns(Current?.Path);
        var keys = columns == null ? available : columns.Where(available.Contains).ToList();
        if (Current?.Path == "job-orders" && !api.Has("Jobs.Manage"))
        {
            keys.RemoveAll(k => k is "totalEstimatedCost" or "totalPaid" or "outstandingBalance");
        }
        if (Current?.Path is "customers" or "inquiries" or "complaints" or "feedbacks"
            && archiveStatusFilter.SelectedIndex != 0
            && available.Contains("isActive")
            && !keys.Contains("isActive"))
        {
            keys.Add("isActive");
        }
        else if (Current?.Path == "job-orders"
            && archiveStatusFilter.SelectedIndex != 0
            && available.Contains("isArchived")
            && !keys.Contains("isArchived"))
        {
            keys.Add("isArchived");
        }

        string rowKeyName = Current?.Path == "workshop" && (!IsWorkshopDashboardView() || IsGroupedMechanicView()) ? "jobOrderId" : Current.Key;
        string schemaKey = $"{Current?.Path}:{IsAssignedMechanicView()}:{IsLeadWorkshopView()}:{IsGroupedMechanicView()}:{string.Join(",", keys)}";
        if (schemaKey == lastBoundSchemaKey && records.DataSource is DataTable existingTable && existingTable.Columns.Count == keys.Count + 1)
        {
            existingTable.BeginLoadData();
            try
            {
                existingTable.Rows.Clear();
                foreach (var row in visible)
                    existingTable.Rows.Add(new object[] { row[rowKeyName]?.ToString() ?? "" }.Concat(keys.Select(k => (object)FormatRecordCellValue(row, k))).ToArray());
            }
            finally
            {
                existingTable.EndLoadData();
            }
            TableViewHelper.ApplySortGlyphs(records, recordsSortColumn, recordsSortAscending);
        }
        else
        {
            var table = new DataTable();
            table.Columns.Add("__key", typeof(string));
            foreach (string key in keys) table.Columns.Add(key, typeof(string));
            foreach (var row in visible) table.Rows.Add(new object[] { row[rowKeyName]?.ToString() ?? "" }.Concat(keys.Select(k => (object)FormatRecordCellValue(row, k))).ToArray());
            records.DataSource = table;
            lastBoundSchemaKey = schemaKey;
            records.Columns["__key"].Visible = false;
            foreach (DataGridViewColumn column in records.Columns)
            {
                if (column.Name == "__key") continue;
                if (column.Name == GridRowNumbering.RowNumberColumnName)
                {
                    column.HeaderText = "No.";
                    column.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    column.Width = 50;
                    column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                    continue;
                }
                column.HeaderText = column.Name switch
                {
                    "customerId" or "inquiryId" or "complaintId" or "feedbackId" => "Reference",
                    "customer" when Current?.Path == "inquiries" => "Customer / Prospect",
                    "jobOrderId" => "Job Order #",
                    "jobTaskId" => "Task #",
                    "vehicleDetails" => "Vehicle",
                    "paymentId" => "Receipt #",
                    "serviceId" => "Service / Task",
                    "assignedTo" => "Assigned Employee",
                    "inquiryPlatform" => "Channel",
                    "messageDetails" => "Message Preview",
                    "description" => "Description Preview",
                    "positiveRemarks" => "Feedback Preview",
                    "branchId" => "Branch",
                    "areasForImprovement" => "Improvement Preview",
                    "isUrgent" => "Priority",
                    "underWarrantyService" => "Warranty",
                    "isVoided" => "Payment State",
                    "jobStatus" => "Job Status",
                    "status" when Current?.Path == "workshop" && IsWorkshopDashboardView() => "Task Status",
                    "responsibleMechanic" => "Responsible Mechanic",
                    "requiredTasks" => "Required Tasks",
                    "requiredQualification" => "Required Qualification",
                    "overallProgress" => "Overall Progress",
                    "myProgress" => "My Progress",
                    "isActive" when Current?.Path == "staff" => "Status",
                    "displayName" when Current?.Path == "staff" => "Employee Name",
                    "userName" when Current?.Path == "staff" => "Username",
                    "baseRole" when Current?.Path == "staff" => "Role",
                    "branchCode" when Current?.Path == "staff" => "Branch",
                    "hasLoginAccount" when Current?.Path == "staff" => "Access Type",
                    "hasPin" when Current?.Path == "staff" => "Bay PIN",
                    "isActive" or "isArchived" => "Record State",
                    "createdAt" => Current?.Path == "payments" ? "Payment Date" : "Created Date",
                    "startedAt" or "startedAtUtc" => "Started",
                    "finishedAtUtc" => "Finished",
                    "claimReference" => "Claim Ref",
                    "providerName" => "Insurance Provider",
                    "jobReference" => "Job Order #",
                    "customerName" when Current?.Path == "insurance" => "Customer",
                    "requestedCoverage" => "Requested",
                    "approvedCoverage" => "Approved",
                    "customerResponsibility" => "Deductible",
                    "insurerResponsibility" => "Insurer Share",
                    "actualReceivedPayments" => "Received",
                    "remainingCoverage" => "Remaining",
                    "settlementState" => "Settlement",
                    "createdAtUtc" => "Filed Date",
                    _ => System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(Regex.Replace(column.Name, "([a-z])([A-Z])", "$1 $2"))
                };
                if (column.Name is "totalEstimatedCost" or "totalPaid" or "outstandingBalance" or "amountPaid" or "jobBalance"
                    or "requestedCoverage" or "approvedCoverage" or "customerResponsibility" or "insurerResponsibility" or "actualReceivedPayments" or "remainingCoverage")
                    column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                else
                    column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            }
            ApplyModuleColumnWidths();
            TableViewHelper.ApplySortGlyphs(records, recordsSortColumn, recordsSortAscending);
            GridMetadataColumns.Hide(records);
            TableViewHelper.FitRowsToViewport(records, pageSize);
        }
        if (recordsPageInfoLabel != null)
            TableViewHelper.UpdatePagerControls(recordsFirstBtn, recordsPrevBtn, recordsPageInfoLabel, recordsNextBtn, recordsLastBtn, recordsPage, totalRecordPages, totalFilteredRecords, pageSize);
        if (recordsEmptyLabel != null)
            recordsEmptyLabel.Visible = totalFilteredRecords == 0 && !busy;

        // REMOVE AUTOMATIC RECORD SELECTION
        bool found = false;
        DataGridViewCell? FirstVisibleCell(DataGridViewRow r) =>
            r.Cells.Cast<DataGridViewCell>().FirstOrDefault(c => c.Visible && c.OwningColumn?.Name != GridRowNumbering.RowNumberColumnName)
            ?? r.Cells.Cast<DataGridViewCell>().FirstOrDefault(c => c.Visible);

        if (!string.IsNullOrEmpty(selectedId))
        {
            string matchKey = Current?.Path == "workshop" && (!IsWorkshopDashboardView() || IsGroupedMechanicView()) ? "jobOrderId" : Current.Key;
            int selectedIndex = visible.FindIndex(r => r[matchKey]?.ToString() == selectedId);
            if (selectedIndex >= 0 && selectedIndex < records.Rows.Count)
            {
                var cell = FirstVisibleCell(records.Rows[selectedIndex]);
                if (cell != null)
                {
                    records.Rows[selectedIndex].Selected = true;
                    records.CurrentCell = cell;
                    found = true;
                }
            }
        }
        if (!found)
        {
            selectedRecordId = null;
            records.CurrentCell = null;
            records.ClearSelection();
            if (IsHandleCreated)
            {
                BeginInvoke(new Action(() =>
                {
                    if (selectedRecordId == null)
                    {
                        records.CurrentCell = null;
                        records.ClearSelection();
                        UpdateRecordActionButtons();
                        UpdateTaskButtons();
                    }
                }));
            }
        }

        if (visible.Count == 0)
        {
            bool hasFilter = query.Length > 0
                || (Current?.Path == "workshop" && IsWorkshopDashboardView() && (taskStatusFilter.SelectedIndex > 0 || !string.IsNullOrWhiteSpace(selectedStaffUserId) || !string.IsNullOrEmpty(activeLeadCardFilter)))
                || (Current?.Path is "workshop" or "job-orders" && jobStatusFilter.SelectedIndex > 0);
            if (hasFilter)
            {
                emptyStateLabel.Text = "No matching records found.\r\n\r\nTry clearing your search or adjusting active filters.";
                status.Text = "No matching records found.";
            }
            else if (Current?.Path == "workshop" && IsAssignedMechanicView())
            {
                string title = string.Equals(api.Role, "DetailingTechnician", StringComparison.OrdinalIgnoreCase)
                    ? "No assigned detailing tasks"
                    : "No assigned automotive tasks";
                emptyStateLabel.Text = $"{title}\r\n\r\nTasks will appear here when your Lead Mechanic assigns work to you.";
                status.Text = title;
            }
            else
            {
                emptyStateLabel.Text = "No records to display.";
                status.Text = "No records to display.";
            }
            emptyStateLabel.Visible = true;
            emptyStateLabel.BringToFront();
        }
        else
        {
            emptyStateLabel.Visible = false;
            records.BringToFront();
            status.Text = $"Tenant: {api.TenantId}  •  Online";
        }

        if (!string.IsNullOrWhiteSpace(prevFirstRowKey) && records.Rows.Count > 0)
        {
            int scrollIdx = visible.FindIndex(r => r[rowKeyName]?.ToString() == prevFirstRowKey);
            if (scrollIdx >= 0 && scrollIdx < records.Rows.Count)
            {
                try { records.FirstDisplayedScrollingRowIndex = scrollIdx; } catch { }
            }
        }
        if (prevHScroll > 0 && records.Rows.Count > 0)
        {
            try { records.HorizontalScrollingOffset = prevHScroll; } catch { }
        }

        UpdateRecordActionButtons();
        UpdateTaskButtons();
        }
        finally
        {
            bindingRecords = false;
            records.ResumeLayout(true);
        }
    }

    private JsonObject RequireSelection() => Selected ?? throw new InvalidOperationException("Select a record first.");
    private static List<TenantChoice> Options(params string[] values) => values.Select(s => new TenantChoice(s, JsonValue.Create(s))).ToList();

    private async Task<List<TenantChoice>> Customers()
    {
        var data = (await api.Send("GET", "crm/customers")).AsArray();
        return data.Select(c => new TenantChoice($"{c["fullName"]} - {c["contactNumber"]} (#{c["customerId"]})", c["customerId"].DeepClone())).ToList();
    }

    private async Task<List<TenantChoice>> Jobs()
    {
        var customers = await Customers();
        var data = (await api.Send("GET", "crm/job-orders")).AsArray();
        return data.Select(j =>
        {
            string bal = RevCareTheme.FormatPeso(j["outstandingBalance"]?.ToString(), "N/A");
            return new TenantChoice($"JO-{int.Parse(j["jobOrderId"].ToString()):D5} - {customers.FirstOrDefault(c => c.Value.ToString() == j["customerId"]?.ToString())?.Label} - {j["vehicleDetails"]} | Balance {bal}", j["jobOrderId"].DeepClone());
        }).ToList();
    }

    private async Task EditAsync(bool existing)
    {
        string path = Current.Path;

        if (path == "insurance")
        {
            if (existing) return;
            using var claimDlg = new TenantInsuranceClaimForm(api);
            if (claimDlg.ShowDialog(this) == DialogResult.OK)
            {
                await Reload();
                ShowActionSuccess($"Insurance claim filed: {claimDlg.CreatedClaimRef}");
            }
            return;
        }

        var row = existing ? (JsonObject)RequireSelection().DeepClone() : new JsonObject { ["isActive"] = true };
        var fields = new List<TenantField>();
        void Text(string key, string label, bool required = false) => fields.Add(new(key, label, "text", required));
        void Choice(string key, string label, List<TenantChoice> choices, bool required = true) => fields.Add(new(key, label, "text", required, choices));
        string[] services = null, selectedServices = null;
        Dictionary<string, decimal> servicePrices = null;

        if (path == "customers")
        {
            if (existing && string.IsNullOrWhiteSpace(row["firstName"]?.ToString()) && !string.IsNullOrWhiteSpace(row["fullName"]?.ToString()))
            {
                var (fn, ln) = crm.domain.entities.Customer.SplitFullName(row["fullName"]?.ToString());
                row["firstName"] = fn;
                row["lastName"] = ln;
            }
            Text("firstName", "First name", true); Text("lastName", "Last name", true); Text("contactNumber", "Contact number (digits)", true); Text("email", "Email");
        }
        else if (path == "job-orders")
        {
            if (existing && (row["status"]?.ToString() is "Completed" or "Released" or "Cancelled"))
            {
                MessageBox.Show(this, $"Job #{row["jobOrderId"]} is {row["status"]} and can no longer be edited.", "Job Order Locked", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Choice("customerId", "Customer", await Customers());
            if (!existing && api.HasModule("Branching") && string.IsNullOrWhiteSpace(api.BranchCode) && branchNamesById.Count > 1)
            {
                var branchChoices = branchNamesById.OrderBy(kv => kv.Key)
                    .Select(kv => new TenantChoice(kv.Value, JsonValue.Create(kv.Key)))
                    .ToList();
                Choice("branchId", "Branch", branchChoices);
                row["branchId"] = branchFilter.SelectedItem is BranchFilterOption bo && bo.BranchId > 0
                    ? JsonValue.Create(bo.BranchId)
                    : branchChoices[0].Value.DeepClone();
            }
            Text("vehicleDetails", "Vehicle details", true);
            fields.Add(new("totalEstimatedCost", "Approved estimate", "decimal")); Text("inquiryNotes", "Intake notes");
            if (!existing) { row["status"] = "In Queue"; }
            var activeServices = (await api.Send("GET", "crm/services")).AsArray().Where(s => s["isActive"].GetValue<bool>()).ToList();
            services = activeServices.Select(s => s["name"].ToString()).ToArray();
            servicePrices = activeServices
                .GroupBy(s => s["name"].ToString(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First()["price"]?.GetValue<decimal>() ?? 0m, StringComparer.OrdinalIgnoreCase);
            selectedServices = existing ? (await api.Send("GET", "crm/job-tasks?jobOrderId=" + row["jobOrderId"])).AsArray().Select(t => t["serviceId"].ToString()).ToArray() : Array.Empty<string>();
        }
        else if (path == "workshop")
        {
            string parentJobStatus = row["jobStatus"]?.ToString() ?? "";
            if (parentJobStatus != "In Progress")
            {
                MessageBox.Show(this,
                    $"Job #{row["jobOrderId"]} is currently '{parentJobStatus}'.\n\nMove the job to 'In Progress' in Job Orders (after assigning a mechanic and recording its required 50% downpayment) before updating tasks.",
                    "Job Task Locked",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }
            Text("remarks", "Mechanic notes");
        }
        else if (path == "payments")
        {
            Choice("jobOrderId", "Job order", await Jobs()); fields.Add(new("amountPaid", "Amount paid", "decimal", true));
            Choice("paymentMethod", "Method", Options("Cash", "Card", "GCash", "Transfer"));
            Choice("paymentType", "Type", Options("Downpayment", "Progress Payment", "Balance Settlement", "Direct Retail"));
            fields.Add(new("allowCustomerCredit", "Allow customer credit balance", "bool"));
        }
        else if (path == "inquiries")
        {
            Choice("customerId", "Customer (optional)", await Customers(), false);
            Text("customerName", "Customer name (if not registered)"); Text("contactNumber", "Contact number (digits)");
            Choice("inquiryPlatform", "Platform", Options("Walk-in", "Call", "Messenger", "Facebook", "Website"));
            Text("vehicleDetails", "Vehicle details"); Text("messageDetails", "Inquiry details", true);
            Choice("status", "Status", Options("New", "Unanswered", "Responded", "Converted", "Cancelled"));
            if (!existing) row["status"] = "New";
        }
        else if (path == "complaints")
        {
            Choice("jobOrderId", "Job order", await Jobs()); Text("complaintType", "Complaint type", true); Text("description", "Description", true);
            Choice("resolutionStatus", "Resolution", Options("Open", "Investigating", "Resolved")); Text("actionTaken", "Action taken");
            fields.Add(new("isUrgent", "Urgent priority", "bool"));
            fields.Add(new("underWarrantyService", "Under warranty service", "bool"));
            if (!existing) { row["resolutionStatus"] = "Open"; row["isUrgent"] = false; row["underWarrantyService"] = false; }
        }
        else if (path == "feedbacks")
        {
            Choice("jobOrderId", "Job order", await Jobs()); Choice("ratingScore", "Rating", Enumerable.Range(1, 5).Select(i => new TenantChoice(i + " stars", JsonValue.Create(i))).ToList());
            Text("positiveRemarks", "Positive remarks"); Text("areasForImprovement", "Areas for improvement");
        }
        else if (path == "services")
        {
            Text("name", "Service name", true); fields.Add(new("price", "Reference price", "decimal", true)); fields.Add(new("isActive", "Active", "bool"));
        }
        else if (path == "staff")
        {
            if (!existing) Text("username", "Username", false);
            if (existing && string.IsNullOrWhiteSpace(row["firstName"]?.ToString()) && !string.IsNullOrWhiteSpace(row["displayName"]?.ToString()))
            {
                string full = row["displayName"]!.ToString().Trim();
                int sp = full.IndexOf(' ');
                row["firstName"] = sp > 0 ? full[..sp].Trim() : full;
                row["lastName"] = sp > 0 ? full[(sp + 1)..].Trim() : "";
            }
            Text("firstName", "First name", true);
            Text("lastName", "Last name", true);
            string currentBaseRole = row["baseRole"]?.ToString();
            if (string.IsNullOrWhiteSpace(currentBaseRole))
            {
                string rawRole = row["role"]?.ToString() ?? "";
                int colon = rawRole.IndexOf(':');
                currentBaseRole = colon > 0 ? rawRole[..colon].Trim() : rawRole;
            }
            if (existing && !string.IsNullOrWhiteSpace(currentBaseRole))
                row["role"] = currentBaseRole;

            var staffRoles = existing && string.Equals(currentBaseRole, "OwnerManager", StringComparison.OrdinalIgnoreCase)
                ? Options("OwnerManager", "ServiceAdvisor", "LeadMechanic", "AutomotiveMechanic", "DetailingTechnician")
                : Options("ServiceAdvisor", "LeadMechanic", "AutomotiveMechanic", "DetailingTechnician");
            Choice("role", "Role", staffRoles);
            if (api.HasModule("Branching") && branchNamesById.Count > 0 && !string.Equals(currentBaseRole, "OwnerManager", StringComparison.OrdinalIgnoreCase))
            {
                var branchChoices = new List<TenantChoice> { new("(Unassigned / Shared Across Branches)", JsonValue.Create("")) };
                branchChoices.AddRange(branchNamesById.OrderBy(kv => kv.Key)
                    .Select(kv => new TenantChoice(kv.Value, JsonValue.Create(kv.Value))));
                Choice("branchCode", "Branch", branchChoices, false);
                if (!existing)
                    row["branchCode"] = !string.IsNullOrWhiteSpace(api.BranchCode) ? api.BranchCode : "";
                else if (row["branchCode"] == null)
                    row["branchCode"] = "";
            }
            if (!existing) fields.Add(new("createLoginAccount", "Login account", "bool", false));
            Text("pin", existing ? "New Bay PIN (4-6 digits, blank keeps)" : "Bay PIN (4-6 digits, optional)", false);
            if (existing)
            {
                fields.Add(new("clearPin", "Clear Bay PIN", "bool"));
                fields.Add(new("isActive", "Active", "bool"));
            }
        }
        else return;

        string workshopPin = null;
        if (path == "workshop" && existing)
        {
            if (!BayPinSessionHelper.ResolveTaskPin(this, api, row, out workshopPin))
                return;
        }

        string endpoint = path == "workshop" ? "job-tasks" : path;
        using TenantEntryForm dialog = path switch
        {
            "customers" => new TenantCustomerForm(),
            "job-orders" => new TenantJobOrderForm(),
            "workshop" => new TenantTaskForm(),
            "payments" => new TenantPaymentForm(),
            "staff" => new TenantStaffForm(),
            "services" => new TenantServiceForm(),
            "inquiries" => new TenantInquiryForm(),
            "complaints" => new TenantComplaintForm(),
            "feedbacks" => new TenantFeedbackForm(),
            _ => throw new InvalidOperationException("No editor is available for this module.")
        };

        JsonObject updatedTask = null;
        JsonObject savedRecord = null;
        string extraVehicleNote = "";
        Guid? paymentSubmissionId = path == "payments" && !existing ? Guid.NewGuid() : null;
        string entryTitle = (existing ? "Edit " : "Add ") + (path == "customers" ? "Customer" : path == "inquiries" ? "Lead" : Current.Name.Replace("Manage ", ""));
        dialog.Bind(entryTitle, row, fields, async body =>
        {
            if (path == "customers")
            {
                string fn = (body["firstName"]?.ToString() ?? "").Trim();
                string ln = (body["lastName"]?.ToString() ?? "").Trim();
                body["firstName"] = fn;
                body["lastName"] = ln;
                body["fullName"] = string.IsNullOrEmpty(ln) ? fn : string.IsNullOrEmpty(fn) ? ln : $"{fn} {ln}";
            }
            else if (path == "staff")
            {
                string fn = (body["firstName"]?.ToString() ?? "").Trim();
                string ln = (body["lastName"]?.ToString() ?? "").Trim();
                body["firstName"] = fn;
                body["lastName"] = ln;
                body["displayName"] = string.IsNullOrEmpty(ln) ? fn : string.IsNullOrEmpty(fn) ? ln : $"{fn} {ln}";
            }
            if (paymentSubmissionId.HasValue)
                body["submissionId"] = paymentSubmissionId.Value.ToString();
            JsonObject pendingVehicle = null;
            if (path == "customers" && !existing && dialog is TenantCustomerForm preCustForm)
            {
                pendingVehicle = preCustForm.TryBuildVehiclePayload(1);
                if (pendingVehicle != null)
                {
                    string plate = pendingVehicle["plateNumber"]?.ToString() ?? "";
                    string normPlate = new string(plate.Where(char.IsLetterOrDigit).ToArray());
                    var allVehicles = (await api.Send("GET", "crm/vehicles"))?.AsArray();
                    if (allVehicles != null && allVehicles.OfType<JsonObject>().Any(v =>
                        new string((v["plateNumber"]?.ToString() ?? "").Where(char.IsLetterOrDigit).ToArray())
                            .Equals(normPlate, StringComparison.OrdinalIgnoreCase)))
                    {
                        throw new InvalidOperationException($"A vehicle with plate number '{plate}' is already registered.");
                    }
                }
            }
            if (path == "workshop" && !string.IsNullOrEmpty(workshopPin))
                body["pin"] = workshopPin;
            JsonNode res;
            try
            {
                res = await api.Send(existing ? "PUT" : "POST", "crm/" + endpoint + (existing ? "/" + row[Current.Key] : ""), body);
            }
            catch
            {
                if (path == "workshop")
                {
                    BayPinSessionHelper.Invalidate(api, row);
                    ConfigureWorkshopVisibility();
                }
                throw;
            }
            if (res is JsonObject jo)
                savedRecord = jo;
            if (path == "workshop" && res is JsonObject taskJo)
                updatedTask = taskJo;
            if (path == "customers" && !existing && dialog is TenantCustomerForm custForm && res is JsonObject custObj &&
                custObj["customerId"] != null && int.TryParse(custObj["customerId"].ToString(), out int newCustId))
            {
                var vehicleBody = custForm.TryBuildVehiclePayload(newCustId);
                if (vehicleBody != null)
                {
                    await api.Send("POST", "crm/vehicles", vehicleBody);
                    string plate = vehicleBody["plateNumber"]?.ToString() ?? "";
                    if (!string.IsNullOrWhiteSpace(plate))
                        extraVehicleNote = $"  •  Vehicle {plate} registered";
                }
            }
        }, services, selectedServices, path == "staff" && !existing);

        if (dialog is TenantCustomerForm customerForm)
        {
            customerForm.ConfigureOptionalVehicle(!existing);
            dialog.ValidateBeforeSave = _ => customerForm.ValidateOptionalVehicle();
        }

        if (dialog is TenantInquiryForm inquiryForm)
        {
            inquiryForm.ConfigureCustomerAutoFill(api, !existing);
            dialog.ValidateBeforeSave = body =>
                string.IsNullOrWhiteSpace(body["customerId"]?.ToString()) &&
                string.IsNullOrWhiteSpace(body["customerName"]?.ToString())
                    ? "Select an existing customer or enter a lead name."
                    : null;
        }

        if (dialog is TenantJobOrderForm jobOrderForm)
        {
            if (servicePrices != null)
                jobOrderForm.ConfigureServicePricing(servicePrices, !existing);
            int? initialVehicleId = existing && row["vehicleId"] != null && int.TryParse(row["vehicleId"].ToString(), out int vid) ? vid : null;
            jobOrderForm.ConfigureCustomerVehicles(api, initialVehicleId);
            dialog.ValidateBeforeSave = body =>
            {
                int? chosenVehicleId = jobOrderForm.SelectedVehicleId;
                body["vehicleId"] = chosenVehicleId.HasValue ? JsonValue.Create(chosenVehicleId.Value) : null;
                if (body["branchId"] != null && int.TryParse(body["branchId"]!.ToString(), out int bid))
                    body["branchId"] = bid;
                return null;
            };
        }

        if (dialog is TenantFeedbackForm feedbackForm)
        {
            feedbackForm.ConfigureEnhancedFeedback();
        }

        if (dialog is TenantStaffForm staffForm)
        {
            staffForm.ConfigureStaffMode(!existing);
            if (!existing)
            {
                dialog.ValidateBeforeSave = body =>
                {
                    if (staffForm.WantsLoginAccount && string.IsNullOrWhiteSpace(body["username"]?.ToString()))
                        return "Username is required when creating a personal login account.";
                    return null;
                };
            }
        }

        if (dialog is TenantPaymentForm billing)
            billing.ConfigureBilling((await api.Send("GET", "crm/job-orders")).AsArray(), existing ? row["jobOrderId"].ToString() : null);

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            if (path == "workshop" && updatedTask != null)
                ApplyTaskMutationInPlace(updatedTask);
            else
                await Reload();

            ShowActionSuccess(FormatSavedActionMessage(path, existing, savedRecord ?? row, extraVehicleNote));
        }
    }

    private async Task ArchiveAsync()
    {
        var row = RequireSelection(); string path = Current.Path;
        string refLabel = FormatRecordIdentifier(path, row);
        if (path == "payments")
        {
            using var dialog = new TenantEntryForm();
            string defaultPayer = row["customerName"]?.ToString() ?? "";
            dialog.Bind("Void / Flag Payment",
                new JsonObject
                {
                    ["rowVersion"] = row["rowVersion"].DeepClone(),
                    ["incidentCategory"] = "Counterfeit / Fake Cash",
                    ["paidByName"] = defaultPayer
                },
                new()
                {
                    new("incidentCategory", "Void Category", Kind: "select", Required: true, Choices: new()
                    {
                        new("Counterfeit / Fake Cash", "Counterfeit / Fake Cash"),
                        new("Data Entry Error", "Data Entry Error"),
                        new("Bounced Check", "Bounced Check"),
                        new("Reversed Digital Payment", "Reversed Digital Payment"),
                        new("Other", "Other")
                    }),
                    new("paidByName", "Tendered / Paid By", Required: false),
                    new("evidenceReference", "Bill Serial # / Evidence Ref", Required: false),
                    new("reason", "Detailed Reason for Void", Required: true)
                },
                async body => { await api.Send("POST", "crm/payments/" + row["paymentId"] + "/void", body); });
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                await Reload();
                ShowActionSuccess($"Payment voided: {refLabel}");
            }
        }
        else if (path == "job-orders")
        {
            using var dialog = new TenantVoidForm();
            dialog.Bind($"Archive Job {crm.domain.entities.RecordReference.JobOrder(int.Parse(row["jobOrderId"].ToString()))}",
                new JsonObject(),
                new() { new("reason", "Archival reason (distinct from cancellation)", Required: true) },
                async body =>
                {
                    await api.Send("POST", $"crm/job-orders/{row["jobOrderId"]}/archive", new JsonObject { ["reason"] = body["reason"]?.DeepClone() });
                });
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                await Reload();
                ShowActionSuccess($"Job Order archived: {refLabel}");
            }
        }
        else if (MessageBox.Show(this, "Confirm " + archive.Text.ToLowerInvariant() + " for the selected record?", "RevCare", MessageBoxButtons.YesNo) == DialogResult.Yes)
        {
            await api.Send("DELETE", "crm/" + path + "/" + row[Current.Key]);
            await Reload();
            ShowActionSuccess($"{Current.Name} archived: {refLabel}");
        }
    }

    private async Task RestoreAsync()
    {
        var row = RequireSelection();
        string path = Current.Path;
        if (path is not ("customers" or "inquiries" or "complaints" or "feedbacks" or "job-orders")) return;
        if (MessageBox.Show(this, "Restore this archived record back to Active?", "Restore Record", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            await api.Send("POST", $"crm/{path}/{row[Current.Key]}/restore", new JsonObject { ["reason"] = "Restored by user" });
            await Reload();
        }
    }

    private async Task OpenRecordDetailsAsync()
    {
        var row = RequireSelection();
        if (Current?.Path == "job-orders" && int.TryParse(row["jobOrderId"]?.ToString(), out int detailJobOrderId))
        {
            using var jobDetails = new JobOrderDetailsDialogForm(
                api,
                detailJobOrderId,
                async _ => await OpenWorkOrderAsync(),
                IsCrmModulesOnly(),
                async (pid, _) => await OpenReceiptByIdAsync(pid));
            jobDetails.ShowDialog(this);
            if (jobDetails.HasChanges) await Reload();
            return;
        }
        if (Current?.Path == "payments" && int.TryParse(row["paymentId"]?.ToString(), out int detailPaymentId))
        {
            using var paymentDetails = new PaymentDetailsDialogForm(
                api,
                detailPaymentId,
                async (pid, _) => await OpenReceiptByIdAsync(pid),
                async _ => await OpenWorkOrderAsync(),
                IsCrmModulesOnly());
            paymentDetails.ShowDialog(this);
            if (paymentDetails.HasChanges) await Reload();
            return;
        }
        bool isTechWorkshop = Current?.Path == "workshop" && IsAssignedMechanicView();
        var items = new List<(string Field, string Value)>();
        var notesParts = new List<string>();
        foreach (var kv in row)
        {
            if (kv.Key.Contains("rowVersion", StringComparison.OrdinalIgnoreCase)
                || kv.Key is "tasks" or "payments" or "submissionId" or "passwordHash" or "reviewStatus" or "reviewNotes" or "submittedAtUtc"
                    or "assignedUserId" or "responsibleMechanicUserId" or "assignedMechanicUserId"
                    or "hasLoginAccount" or "requiresPin" or "isRoleLabelMechanicName" or "isMechanicUnresolved"
                    or "isPendingCancellation" or "isReadyToStart" or "isPersonallyExecutable"
                    or "isOperationalAssignee" or "isJobReadyForCompletion"
                    or "serviceNameSnapshot" or "jobTaskCount" or "jobDoneCount")
                continue;
            if (isTechWorkshop && kv.Key is "customerContact" or "customerId" or "totalEstimatedCost" or "totalPaid" or "outstandingBalance" or "agreedPrice")
                continue;
            string raw = kv.Value?.ToString() ?? "";
            string val = kv.Key switch
            {
                "customerId" when int.TryParse(raw, out int cid) => $"CUST-{cid:D6}",
                "inquiryId" when int.TryParse(raw, out int iid) => $"INQ-{iid:D6}",
                "complaintId" when int.TryParse(raw, out int compId) => $"CMP-{compId:D6}",
                "feedbackId" when int.TryParse(raw, out int fid) => $"FBK-{fid:D6}",
                "jobOrderId" when int.TryParse(raw, out int jid) => $"JO-{jid:D5}",
                "jobTaskId" when int.TryParse(raw, out int tid) => $"TSK-{tid:D5}",
                "paymentId" when int.TryParse(raw, out int pid) => $"RCP-{pid:D6}",
                "ratingScore" when int.TryParse(raw, out int score) => $"{score} / 5 Stars",
                "isActive" => string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase) ? "Active" : "Archived",
                "isArchived" => string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase) ? "Archived" : "Active",
                "isUrgent" => string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase) ? "Urgent" : "Normal",
                "underWarrantyService" => string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase) ? "Under Warranty" : "Non-Warranty",
                "isVoided" => string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase) ? "Voided" : "Valid",
                "totalEstimatedCost" or "totalPaid" or "outstandingBalance" or "amountPaid" or "jobBalance"
                    or "requestedCoverage" or "approvedCoverage" or "customerResponsibility" or "insurerResponsibility" or "actualReceivedPayments" or "remainingCoverage" => RevCareTheme.FormatPeso(raw, "Not available"),
                "createdAt" or "startedAt" or "startedAtUtc" or "finishedAtUtc" or "createdAtUtc" or "reviewedAtUtc" => RevCareTheme.FormatUtcTimestamp(raw, "Not recorded"),
                _ => raw
            };
            string label = kv.Key switch
            {
                "customerId" => "Customer Ref",
                "inquiryId" => "Inquiry Ref",
                "complaintId" => "Complaint Ref",
                "feedbackId" => "Feedback Ref",
                "jobOrderId" => "Job Order Ref",
                "jobTaskId" => "Task Ref",
                "paymentId" => "Payment Ref",
                "isActive" => "Account Status",
                _ => CultureInfo.CurrentCulture.TextInfo.ToTitleCase(Regex.Replace(kv.Key, "([a-z])([A-Z])", "$1 $2"))
            };
            if (kv.Key is "messageDetails" or "description" or "actionTaken" or "positiveRemarks" or "areasForImprovement" or "remarks" or "inquiryNotes" or "voidReason")
            {
                if (!string.IsNullOrWhiteSpace(val)) notesParts.Add($"{label}: {val}");
            }
            items.Add((label, val));
        }

        if (Current.Path == "customers" && row["customerId"] != null && int.TryParse(row["customerId"].ToString(), out int custDetailsId))
        {
            try
            {
                var custVehicles = (await api.Send("GET", $"crm/vehicles?customerId={custDetailsId}"))?.AsArray();
                if (custVehicles != null && custVehicles.Count > 0)
                {
                    var vNames = custVehicles.OfType<JsonObject>()
                        .Select(v => v["displayName"]?.ToString()
                            ?? $"{v["year"]} {v["make"]} {v["model"]} ({v["plateNumber"]})".Trim())
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .ToList();
                    items.Add(("Registered Vehicles", vNames.Count > 0 ? $"{vNames.Count}: {string.Join("; ", vNames)}" : "None registered"));
                }
                else
                {
                    items.Add(("Registered Vehicles", "None registered"));
                }
            }
            catch
            {
            }
        }

        string detailTitle = Current.Path switch
        {
            "customers" => "Customer Details",
            "inquiries" => "Inquiry Details",
            "job-orders" => "Job Order Details",
            "payments" => "Payment Details",
            "insurance" => "Insurance Claim Details",
            "complaints" => "Complaint Details",
            "feedbacks" => "Feedback Details",
            "services" => "Service Details",
            "staff" => "Staff Details",
            _ => $"{Current.Name} Details"
        };
        string detailSubtitle = FormatRecordIdentifier(Current.Path, row);
        using var dialog = new TenantRecordDetailsDialogForm();
        dialog.BindDetails(detailTitle, detailSubtitle, items, string.Join(Environment.NewLine + Environment.NewLine, notesParts));
        dialog.ShowDialog(this);
    }

    private void InitializeActionBanner()
    {
        actionBannerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 38,
            Visible = false,
            BackColor = Color.FromArgb(236, 253, 245),
            Padding = new Padding(14, 0, 10, 0)
        };
        var accent = new Panel
        {
            Dock = DockStyle.Left,
            Width = 4,
            BackColor = Color.FromArgb(16, 185, 129)
        };
        actionBannerClose = new Button
        {
            Dock = DockStyle.Right,
            Width = 30,
            Text = "×",
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = Color.FromArgb(6, 95, 70),
            BackColor = Color.Transparent,
            Cursor = Cursors.Hand,
            TabStop = false
        };
        actionBannerClose.FlatAppearance.BorderSize = 0;
        actionBannerClose.Click += (_, _) => actionBannerPanel.Visible = false;

        actionBannerLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(6, 95, 70),
            AutoEllipsis = true,
            UseMnemonic = false,
            Padding = new Padding(8, 0, 0, 0)
        };

        actionBannerPanel.Controls.Add(actionBannerLabel);
        actionBannerPanel.Controls.Add(actionBannerClose);
        actionBannerPanel.Controls.Add(accent);

        contentCardPanel.Controls.Add(actionBannerPanel);
        actionBannerPanel.SendToBack();

        actionBannerTimer = new System.Windows.Forms.Timer { Interval = 7000 };
        actionBannerTimer.Tick += (_, _) =>
        {
            actionBannerTimer.Stop();
            actionBannerPanel.Visible = false;
        };
    }

    private void ShowActionSuccess(string message)
    {
        if (actionBannerPanel == null || string.IsNullOrWhiteSpace(message)) return;
        actionBannerLabel.Text = "✓  " + message;
        actionBannerPanel.Visible = true;
        actionBannerTimer.Stop();
        actionBannerTimer.Start();
    }

    private static string FormatRecordIdentifier(string path, JsonObject row)
    {
        if (row == null) return "";
        string idRaw = path switch
        {
            "customers" => row["customerId"]?.ToString(),
            "inquiries" => row["inquiryId"]?.ToString(),
            "complaints" => row["complaintId"]?.ToString(),
            "feedbacks" => row["feedbackId"]?.ToString(),
            "job-orders" => row["jobOrderId"]?.ToString(),
            "workshop" => row["jobTaskId"]?.ToString(),
            "payments" => row["paymentId"]?.ToString(),
            "services" => row["serviceCatalogId"]?.ToString() ?? row["serviceId"]?.ToString(),
            "staff" => row["staffId"]?.ToString() ?? row["userId"]?.ToString(),
            _ => null
        } ?? "";

        bool hasInt = int.TryParse(idRaw, out int numId);
        return path switch
        {
            "customers" when hasInt => $"CUST-{numId:D6}" + (string.IsNullOrWhiteSpace(row["fullName"]?.ToString()) ? "" : $"  •  {row["fullName"]}"),
            "inquiries" when hasInt => $"INQ-{numId:D6}" + (string.IsNullOrWhiteSpace(row["customerName"]?.ToString()) ? "" : $"  •  {row["customerName"]}"),
            "complaints" when hasInt => $"CMP-{numId:D6}" + (string.IsNullOrWhiteSpace(row["category"]?.ToString()) ? "" : $"  •  {row["category"]}"),
            "feedbacks" when hasInt => $"FBK-{numId:D6}" + (string.IsNullOrWhiteSpace(row["ratingScore"]?.ToString()) ? "" : $"  •  {row["ratingScore"]} / 5 Stars"),
            "job-orders" when hasInt => $"JO-{numId:D5}" + (string.IsNullOrWhiteSpace(row["vehicleDisplay"]?.ToString()) ? "" : $"  •  {row["vehicleDisplay"]}"),
            "workshop" when hasInt => $"TSK-{numId:D5}" + (string.IsNullOrWhiteSpace(row["serviceId"]?.ToString()) ? "" : $"  •  {row["serviceId"]}"),
            "payments" when hasInt => $"RCP-{numId:D6}" + (string.IsNullOrWhiteSpace(row["amountPaid"]?.ToString()) ? "" : $"  •  {RevCareTheme.FormatPeso(row["amountPaid"]?.ToString(), "")}"),
            "insurance" => $"{row["claimReference"] ?? idRaw}" + (string.IsNullOrWhiteSpace(row["providerName"]?.ToString()) ? "" : $"  •  {row["providerName"]} ({row["jobReference"]})"),
            "services" => (hasInt ? $"SVC-{numId:D4}" : idRaw) + (string.IsNullOrWhiteSpace(row["serviceName"]?.ToString()) ? "" : $"  •  {row["serviceName"]}"),
            "staff" => $"{row["displayName"] ?? idRaw}" + (string.IsNullOrWhiteSpace(row["role"]?.ToString()) ? "" : $"  •  {row["role"]}"),
            _ => idRaw
        };
    }

    private async Task OpenInsuranceReviewAsync()
    {
        var row = RequireSelection();
        using var dlg = new InsuranceReviewDialogForm(api, row);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            await Reload();
            ShowActionSuccess(dlg.ResultMessage);
        }
    }

    private async Task OpenInsurancePaymentAsync()
    {
        var row = RequireSelection();
        using var dlg = new InsurancePaymentDialogForm(api, row);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            await Reload();
            ShowActionSuccess(dlg.ResultMessage);
        }
    }

    private string FormatSavedActionMessage(string path, bool existing, JsonObject row, string extraNote = "")
    {
        string id = FormatRecordIdentifier(path, row);
        string verb = existing ? "updated" : (path == "payments" ? "succeeded" : "added");
        string noun = path switch
        {
            "customers" => "Customer",
            "inquiries" => "Inquiry",
            "complaints" => "Complaint",
            "feedbacks" => "Feedback",
            "job-orders" => "Job Order",
            "workshop" => "Job Task",
            "payments" => "Payment",
            "services" => "Service",
            "staff" => "Staff member",
            _ => Current?.Name ?? "Record"
        };
        return $"{noun} {verb}: {id}{extraNote}";
    }

    private Task OpenCustomerProfileAsync()
    {
        var row = RequireSelection();
        int customerId = int.Parse(row["customerId"].ToString());
        using var dialog = new CustomerProfileDialogForm(customerId, api);
        dialog.ShowDialog(this);
        return Task.CompletedTask;
    }

    private async Task ManageVehiclesAsync()
    {
        var row = RequireSelection();
        int customerId = int.Parse(row["customerId"].ToString());
        string fullName = row["fullName"]?.ToString() ?? $"Customer #{customerId}";
        using var dialog = new TenantVehicleManagerDialogForm(api, customerId, fullName);
        dialog.ShowDialog(this);
        await Reload();
    }

    private async Task OpenTermsPolicyAsync()
    {
        using var dialog = new TenantTermsPolicyDialogForm(api);
        if (dialog.ShowDialog(this) == DialogResult.OK)
            await Reload();
    }

    private async Task OpenCancelJobDialogAsync()
    {
        var row = RequireSelection();
        int jobId = int.Parse(row["jobOrderId"].ToString());
        using var dialog = new TenantJobCancellationDialogForm(api, jobId);
        if (dialog.ShowDialog(this) == DialogResult.OK)
            await Reload();
    }

    private async Task OpenCancellationsRefundsDialogAsync()
    {
        using var dialog = new TenantCancellationReviewDialogForm(api);
        if (dialog.ShowDialog(this) == DialogResult.OK)
            await Reload();
    }

    private async Task OpenOperationalReportAsync(string? rangeQuery = null, string? rangeLabel = null, bool fullSystem = false, bool exportPdfDirectly = false)
    {
        string basePath = fullSystem ? "crm/reports/full-system" : "crm/reports/operational-summary";
        string endpoint = string.IsNullOrWhiteSpace(rangeQuery) ? basePath : $"{basePath}?{rangeQuery}";
        var summaryNode = await api.Send("GET", endpoint);
        if (summaryNode is not JsonObject summaryObj) return;

        string bizName = summaryObj["tenantDisplayName"]?.ToString()
            ?? (!string.IsNullOrWhiteSpace(api.CompanyName) ? api.CompanyName : "RevCare Auto Hub");
        string slug = new string(bizName.Where(char.IsLetterOrDigit).ToArray());
        if (string.IsNullOrWhiteSpace(slug)) slug = "Tenant";
        string reportKindSlug = fullSystem ? "FullSystemReport" : "OperationalSummary";
        string defaultPdfName = $"RevCare_{slug}_{reportKindSlug}_{DateTime.Now:yyyyMMdd_HHmm}.pdf";

        if (exportPdfDirectly)
        {
            using var sfd = new SaveFileDialog
            {
                Title = fullSystem ? "Export Full System Report as PDF" : "Export Operational Summary as PDF",
                Filter = "PDF Document (*.pdf)|*.pdf",
                FileName = defaultPdfName
            };
            if (sfd.ShowDialog(this) != DialogResult.OK) return;

            ExportTenantReportPdf(summaryObj, sfd.FileName, fullSystem, bizName, api.Username);
            MessageBox.Show(this, $"PDF report exported successfully to:\n{sfd.FileName}", "PDF Exported", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string html = fullSystem
            ? ReportTemplateBuilder.BuildFullSystemReportHtml(summaryObj, new BusinessDetails { Name = bizName }, api.Username)
            : ReportTemplateBuilder.BuildOperationalSummaryReportHtml(summaryObj, new BusinessDetails { Name = bizName }, api.Username);
        string baseTitle = fullSystem ? "Full System Operational Report" : "Operational Executive Summary";
        string title = string.IsNullOrWhiteSpace(rangeLabel) ? baseTitle : $"{baseTitle} — {rangeLabel}";
        using var preview = new ReportPreviewDialogForm(title, html);
        preview.ConfigurePdfExport(defaultPdfName, path =>
        {
            ExportTenantReportPdf(summaryObj, path, fullSystem, bizName, api.Username);
            return Task.CompletedTask;
        });
        preview.ShowDialog(this);
    }

    internal static void ExportTenantReportPdf(
        JsonObject summaryObj,
        string filePath,
        bool fullSystem,
        string bizName,
        string generatedBy)
    {
        string rangeLabel = summaryObj["rangeLabel"]?.ToString() ?? "Last 30 Days";
        var ov = summaryObj["overview"]?.AsObject();
        var ws = summaryObj["workshopExecution"]?.AsObject();
        var fin = summaryObj["financialSummary"]?.AsObject();
        var stats = summaryObj["statistics"]?.AsObject();
        var pipe = summaryObj["crmPipeline"]?.AsObject();
        var loyalty = summaryObj["loyaltyAndExperience"]?.AsObject();
        var csat = summaryObj["customerExperience"]?.AsObject() ?? loyalty;
        var wf = summaryObj["workforce"]?.AsObject();

        static string Peso(decimal v) => $"PHP {v:N2}";

        int totalJobs = ov?["totalJobOrders"]?.GetValue<int>() ?? 0;
        int activeJobs = ov?["activeJobOrders"]?.GetValue<int>() ?? 0;
        int completedJobs = ov?["completedJobOrders"]?.GetValue<int>() ?? 0;
        decimal netCollections = fin?["netCollections"]?.GetValue<decimal>() ?? 0m;
        decimal grossCollections = fin?["grossCollections"]?.GetValue<decimal>() ?? 0m;
        decimal refundsIssued = fin?["refundsIssued"]?.GetValue<decimal>() ?? 0m;
        decimal receivables = fin?["outstandingReceivables"]?.GetValue<decimal>() ?? 0m;
        decimal totalEstActive = fin?["totalEstimatedActive"]?.GetValue<decimal>() ?? 0m;
        double avgCsat = csat?["averageCsatScore"]?.GetValue<double>() ?? 5.0;
        decimal taskPct = ws?["taskCompletionPercentage"]?.GetValue<decimal>() ?? 0m;
        double avgTat = ws?["averageTurnaroundHours"]?.GetValue<double>() ?? 0.0;

        var kpis = new List<PdfKpiItem>
        {
            new("Job Orders", $"{totalJobs} ({completedJobs} Done)"),
            new("Task Completion", $"{taskPct:0.#}%"),
            new("Net Collections", Peso(netCollections)),
            new("Avg CSAT", $"{avgCsat:0.0} / 5.0")
        };

        var sections = new List<PdfTableSection>();

        if (fullSystem && pipe != null)
        {
            sections.Add(new PdfTableSection(
                Heading: "CRM Pipeline & Appointments",
                Headers: ["Metric", "Value"],
                Rows:
                [
                    ["Active Customers", (pipe["totalCustomers"]?.GetValue<int>() ?? 0).ToString("N0")],
                    ["Registered Vehicles", (pipe["totalVehicles"]?.GetValue<int>() ?? 0).ToString("N0")],
                    ["Customer Inquiries", $"{pipe["totalInquiries"]?.GetValue<int>() ?? 0:N0} ({pipe["convertedInquiries"]?.GetValue<int>() ?? 0:N0} converted — {pipe["inquiryConversionPct"]?.GetValue<decimal>() ?? 0m:0.#}%)"],
                    ["Scheduled Appointments", $"{pipe["totalAppointments"]?.GetValue<int>() ?? 0:N0} ({pipe["checkedInAppointments"]?.GetValue<int>() ?? 0:N0} checked-in/completed)"]
                ],
                WeightHints: [0.45, 0.55]));
        }

        var overviewRows = new List<IReadOnlyList<string>>();
        if (!fullSystem && ov?["totalCustomers"] != null)
            overviewRows.Add(["Total Active Customers", (ov["totalCustomers"]!.GetValue<int>()).ToString("N0")]);
        overviewRows.Add(["Total Job Orders", totalJobs.ToString("N0")]);
        overviewRows.Add(["Active / Completed Jobs", $"{activeJobs:N0} Active  |  {completedJobs:N0} Completed"]);
        if (ov?["cancelledJobOrders"] != null)
            overviewRows.Add(["Cancelled Job Orders", (ov["cancelledJobOrders"]!.GetValue<int>()).ToString("N0")]);
        overviewRows.Add(["Tasks Completed / Total", $"{ws?["completedTasks"]?.GetValue<int>() ?? 0:N0} / {ws?["totalTasks"]?.GetValue<int>() ?? 0:N0} ({taskPct:0.#}%)"]);
        overviewRows.Add(["Average Turnaround Time", $"{avgTat:0.0} hrs"]);
        if (stats != null)
        {
            decimal ticketMean = stats["ticketMean"]?.GetValue<decimal>() ?? 0m;
            decimal ticketMedian = stats["ticketMedian"]?.GetValue<decimal>() ?? 0m;
            decimal forecast = stats["nextPeriodForecast"]?.GetValue<decimal>() ?? 0m;
            overviewRows.Add(["Ticket Mean / Median", $"{Peso(ticketMean)}  /  {Peso(ticketMedian)}"]);
            if (forecast > 0m)
                overviewRows.Add(["Next Period Revenue Forecast", Peso(forecast)]);
        }

        sections.Add(new PdfTableSection(
            Heading: "Workshop Operations & Execution",
            Headers: ["Metric", "Value"],
            Rows: overviewRows,
            WeightHints: [0.45, 0.55]));

        var finRows = new List<IReadOnlyList<string>>
        {
            new[] { "Active Estimated Cost", Peso(totalEstActive) },
            new[] { "Gross Collections", Peso(grossCollections) },
            new[] { "Refunds Issued", Peso(refundsIssued) },
            new[] { "Net Collections", Peso(netCollections) },
            new[] { "Outstanding Receivables", Peso(receivables) }
        };
        if (fullSystem && fin != null)
        {
            finRows.Add(["Insurance Claims (Approved / Total)", $"{fin["approvedInsuranceClaims"]?.GetValue<int>() ?? 0:N0} / {fin["totalInsuranceClaims"]?.GetValue<int>() ?? 0:N0}"]);
            finRows.Add(["Approved Insurer Coverage", Peso(fin["approvedInsurerCoverage"]?.GetValue<decimal>() ?? 0m)]);
        }
        sections.Add(new PdfTableSection(
            Heading: "Financial & Insurance Summary",
            Headers: ["Metric", "Amount"],
            Rows: finRows,
            WeightHints: [0.55, 0.45]));

        var expRows = new List<IReadOnlyList<string>>
        {
            new[] { "Feedback Responses", (csat?["feedbackCount"]?.GetValue<int>() ?? 0).ToString("N0") },
            new[] { "Average CSAT Score", $"{avgCsat:0.0} / 5.0" },
            new[] { "Complaints (Open / Total)", $"{csat?["openComplaints"]?.GetValue<int>() ?? 0:N0} Open  /  {csat?["totalComplaints"]?.GetValue<int>() ?? 0:N0} Total" }
        };
        if (fullSystem && loyalty != null)
        {
            expRows.Add(["Active Promotions / Redemptions", $"{loyalty["activePromotions"]?.GetValue<int>() ?? 0:N0} Active  |  {loyalty["promoRedemptions"]?.GetValue<int>() ?? 0:N0} Redeemed"]);
            expRows.Add(["Total Promo Discounts Granted", Peso(loyalty["totalPromoDiscounts"]?.GetValue<decimal>() ?? 0m)]);
        }
        if (fullSystem && wf != null)
        {
            expRows.Add(["Active Staff / Branches", $"{wf["activeStaffCount"]?.GetValue<int>() ?? 0:N0} Staff  |  {wf["activeBranchesCount"]?.GetValue<int>() ?? 0:N0} Branch(es)"]);
        }
        sections.Add(new PdfTableSection(
            Heading: fullSystem ? "Customer Experience, Loyalty & Workforce" : "Customer Experience",
            Headers: ["Metric", "Value"],
            Rows: expRows,
            WeightHints: [0.50, 0.50]));

        PdfReportExporter.WriteReport(
            filePath,
            title: $"{bizName} — {(fullSystem ? "Full System Operational Report" : "Operational Executive Summary")}",
            subtitle: $"Period: {rangeLabel}  •  Generated by {generatedBy}  •  {DateTime.Now:yyyy-MM-dd HH:mm}",
            kpis: kpis,
            sections: sections,
            footerText: $"{bizName}  •  RevCare Auto Hub CRM  •  Exported {DateTime.Now:yyyy-MM-dd HH:mm}");
    }

    private async Task RecordTermsAcceptanceAsync()
    {
        var row = RequireSelection();
        int jobId = int.Parse(row["jobOrderId"].ToString());

        if (!await TenantTermsAcceptanceHelper.PromptAndRecordAsync(this, api, jobId))
            return;

        MessageBox.Show(this, $"Terms acceptance successfully recorded for Job Order #{jobId}.", "Terms Accepted", MessageBoxButtons.OK, MessageBoxIcon.Information);
        await Reload();
    }

    private static List<JsonObject> FlattenReportToRows(JsonObject report)
    {
        var list = new List<JsonObject>();
        void AddRow(string category, string metric, object value) => list.Add(new JsonObject
        {
            ["category"] = category,
            ["metric"] = metric,
            ["value"] = value?.ToString() ?? "—"
        });

        if (report["overview"] is JsonObject ov)
        {
            AddRow("Overview", "Total Active Customers", ov["totalCustomers"]);
            AddRow("Overview", "Total Job Orders", ov["totalJobOrders"]);
            AddRow("Overview", "Active Job Orders", ov["activeJobOrders"]);
            AddRow("Overview", "Completed Job Orders", ov["completedJobOrders"]);
        }
        if (report["workshopExecution"] is JsonObject ws)
        {
            AddRow("Workshop Execution", "Total Tasks", ws["totalTasks"]);
            AddRow("Workshop Execution", "Completed Tasks", ws["completedTasks"]);
            AddRow("Workshop Execution", "Pending/Ongoing Tasks", ws["pendingOrOngoingTasks"]);
            AddRow("Workshop Execution", "Task Completion Rate", $"{ws["taskCompletionPercentage"]}%");
            AddRow("Workshop Execution", "Average Turnaround Hours", $"{ws["averageTurnaroundHours"]} hrs");
        }
        if (report["financialSummary"] is JsonObject fin)
        {
            decimal billed = fin["totalEstimatedActive"]?.GetValue<decimal>() ?? 0m;
            decimal gross = fin["grossCollections"]?.GetValue<decimal>() ?? 0m;
            decimal refund = fin["refundsIssued"]?.GetValue<decimal>() ?? 0m;
            decimal net = fin["netCollections"]?.GetValue<decimal>() ?? 0m;
            decimal recv = fin["outstandingReceivables"]?.GetValue<decimal>() ?? 0m;
            AddRow("Financial Summary", "Active Estimated Cost", $"₱{billed:N2}");
            AddRow("Financial Summary", "Gross Collections", $"₱{gross:N2}");
            AddRow("Financial Summary", "Refunds Issued", $"₱{refund:N2}");
            AddRow("Financial Summary", "Net Collections", $"₱{net:N2}");
            AddRow("Financial Summary", "Outstanding Receivables", $"₱{recv:N2}");
        }
        if (report["customerExperience"] is JsonObject csat)
        {
            AddRow("Customer Satisfaction", "Total Feedback Records", csat["feedbackCount"]);
            AddRow("Customer Satisfaction", "Average CSAT Score", $"{csat["averageCsatScore"]} / 5.0");
            AddRow("Customer Satisfaction", "Open Complaints", csat["openComplaints"]);
            AddRow("Customer Satisfaction", "Total Complaints", csat["totalComplaints"]);
        }
        return list;
    }

    private async Task ProgressAsync()
    {
        var row = RequireSelection(); bool workshop = Current.Path == "workshop";
        string current = row[workshop ? "jobStatus" : "status"].ToString();
        string next = current switch { "In Queue" => "In Progress", "In Progress" => "Completed", "Completed" => "Released", _ => null };
        string permission = next switch { "In Progress" => "Jobs.Start", "Completed" => "Jobs.Complete", "Released" => "Jobs.Release", _ => "" };
        if (next == null || !api.Has(permission)) throw new InvalidOperationException("Your role cannot advance this job from its current stage.");

        string jobIdStr = row["jobOrderId"].ToString();
        JsonObject readiness = null;
        try
        {
            readiness = await api.Send("GET", $"crm/job-orders/{jobIdStr}/readiness") as JsonObject;
        }
        catch
        {
        }

        var nextReadiness = readiness?["nextStageReadiness"] as JsonObject;
        bool? canAdvanceFlag = nextReadiness?["isPermitted"]?.GetValue<bool>()
            ?? readiness?["canAdvanceStage"]?.GetValue<bool>();
        if (readiness != null && canAdvanceFlag != true)
        {
            var missingList = ((nextReadiness?["missingRequirements"] as JsonArray)
                    ?? (readiness["missingRequirements"] as JsonArray))?
                .Select(m => "• " + m?.ToString())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList() ?? new List<string>();
            var satList = (nextReadiness?["satisfiedRequirements"] as JsonArray)?
                .Select(s => "✓ " + s?.ToString())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList() ?? new List<string>();

            string msg = $"Cannot advance Job #{jobIdStr} to '{next}' yet.\n\nMissing / Blocking Requirements:\n"
                + string.Join("\n", missingList)
                + (satList.Count > 0 ? "\n\nSatisfied Requirements:\n" + string.Join("\n", satList) : "");

            MessageBox.Show(this, msg, $"Cannot {JobWorkflowLabels.NextAction(current)}", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string explanation = next switch
        {
            "In Progress" => "All Start Work requirements are met (50% deposit, active eligible mechanic, service tasks). Start workshop work now?",
            "Completed" => "All required service tasks are completed. Mark this Job Order as Completed?",
            "Released" => "Balance is fully settled. Release this vehicle to the customer?",
            _ => $"Advance job to {next}?"
        };
        if (MessageBox.Show(this, explanation, JobWorkflowLabels.NextAction(current), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        await api.Send("POST", "crm/job-orders/" + jobIdStr + "/status", new JsonObject { ["status"] = next, ["rowVersion"] = row[workshop ? "jobRowVersion" : "rowVersion"].DeepClone() });
        await Reload();
    }

    private async Task AssignAsync()
    {
        var row = RequireSelection();
        string jobOrderId = row["jobOrderId"]?.ToString();
        if (!int.TryParse(jobOrderId, out int jid)) return;

        using var dialog = new TeamAssignmentDialogForm(api, jid);
        if (dialog.ShowDialog(this) == DialogResult.OK) await Reload();
    }

    private async Task ConvertAsync()
    {
        var row = RequireSelection();
        var customers = await Customers(); customers.Insert(0, new TenantChoice("Create from inquiry details", null));
        using var dialog = new TenantConvertForm();
        dialog.Bind("Convert inquiry to job", new JsonObject { ["customerId"] = row["customerId"]?.DeepClone() },
            new() { new("customerId", "Customer", Choices: customers), new("vehicleDetails", "Vehicle details", Required: true) },
            async body => { await api.Send("POST", "crm/inquiries/" + row["inquiryId"] + "/convert", body); });
        if (dialog.ShowDialog(this) == DialogResult.OK) await Reload();
    }

    private async Task OpenReceiptAsync()
    {
        var row = RequireSelection();
        if (Current?.Path != "payments") return;
        int paymentId = row["paymentId"]?.GetValue<int>() ?? int.Parse(row["paymentId"].ToString());
        await OpenReceiptByIdAsync(paymentId);
    }

    private async Task OpenReceiptByIdAsync(int paymentId)
    {
        var doc = await api.Send("GET", $"crm/payments/{paymentId}/receipt");
        if (doc == null)
        {
            MessageBox.Show(this, "Could not load payment receipt from server.", "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string rawDate = doc["paymentDate"]?.ToString();
        if (string.IsNullOrWhiteSpace(rawDate) || !DateTime.TryParse(rawDate, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var paymentDate))
        {
            MessageBox.Show(this, "The receipt cannot be displayed because the payment record is missing a valid transaction timestamp.", "Payment Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        string customerName = doc["customerName"]?.ToString() ?? "Valued Customer";
        int jobId = doc["jobOrderId"]?.GetValue<int>() ?? 0;
        string vehicle = doc["vehicleDetails"]?.ToString() ?? "";
        string paymentType = doc["paymentType"]?.ToString() ?? "Payment";
        string paymentMethod = doc["paymentMethod"]?.ToString() ?? "Cash";
        decimal amountReceived = doc["amountReceived"]?.GetValue<decimal>() ?? 0;
        decimal? totalEstimate = doc["totalEstimatedCost"]?.GetValue<decimal>();
        decimal totalPaid = doc["totalPaid"]?.GetValue<decimal>() ?? amountReceived;
        decimal? balance = doc["outstandingBalance"]?.GetValue<decimal>();
        decimal? customerCredit = doc["customerCredit"]?.GetValue<decimal>();
        bool isVoided = doc["isVoided"]?.GetValue<bool>() ?? false;
        string voidReason = doc["voidReason"]?.ToString() ?? "";
        DateTime? voidedAtUtc = DateTime.TryParse(doc["voidedAtUtc"]?.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var vdt) ? vdt : null;
        DateTime calculatedAtUtc = DateTime.TryParse(doc["calculatedAtUtc"]?.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var cdt) ? cdt : DateTime.UtcNow;
        string recordedBy = doc["recordedBy"]?.ToString() ?? "Not recorded";
        string printedBy = api.Username;

        var bObj = doc["businessDetails"];
        var business = bObj != null
            ? new BusinessDetails
            {
                Name = bObj["name"]?.ToString() ?? "RevCare Auto Hub",
                Tagline = bObj["tagline"]?.ToString(),
                Address = bObj["address"]?.ToString(),
                Contact = bObj["contact"]?.ToString()
            }
            : new BusinessDetails();

        var receiptData = new PaymentReceiptData
        {
            PaymentId = paymentId,
            PaymentDate = paymentDate,
            CustomerName = customerName,
            JobOrderId = jobId,
            VehicleDetails = vehicle,
            PaymentType = paymentType,
            PaymentMethod = paymentMethod,
            AmountReceived = amountReceived,
            TotalEstimatedCost = totalEstimate,
            TotalPaid = totalPaid,
            PromoDiscount = doc["promoDiscount"]?.GetValue<decimal>() ?? 0m,
            OutstandingBalance = balance,
            CustomerCredit = customerCredit,
            RecordedBy = recordedBy,
            PrintedBy = printedBy,
            IsVoided = isVoided,
            VoidReason = voidReason,
            VoidedAtUtc = voidedAtUtc,
            CalculatedAtUtc = calculatedAtUtc
        };

        string html = ReportTemplateBuilder.BuildPaymentReceiptHtml(receiptData, business);
        ReportPreviewDialogForm.ShowPreview(this, $"Payment Receipt - {receiptData.ReceiptReference}", html, false);
    }

    private async Task OpenWorkOrderAsync()
    {
        string jobId = Current?.Path == "workshop"
            ? (Selected?["jobOrderId"]?.ToString() ?? selectedJobId)
            : Selected?["jobOrderId"]?.ToString();
        if (string.IsNullOrEmpty(jobId))
        {
            MessageBox.Show(this, "Select a job first to preview the Mechanic's Job Order Copy.", "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var doc = await api.Send("GET", $"crm/workshop/jobs/{jobId}/work-order");
        if (doc == null)
        {
            MessageBox.Show(this, "Could not load the work order document.", "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int jid = doc["jobOrderId"]?.GetValue<int>() ?? int.Parse(jobId);
        string estRef = doc["estimateReference"]?.ToString() ?? $"EST-{jid:D6}";
        string customerName = doc["customerName"]?.ToString() ?? "Valued Customer";
        string vehicleDetails = doc["vehicleDetails"]?.ToString() ?? "";
        string intakeNotes = doc["intakeNotes"]?.ToString() ?? "";
        string jobStatus = doc["jobStatus"]?.ToString() ?? "In Progress";

        var bObj = doc["businessDetails"];
        var business = bObj != null
            ? new BusinessDetails
            {
                Name = bObj["name"]?.ToString() ?? "RevCare Auto Hub",
                Tagline = bObj["tagline"]?.ToString(),
                Address = bObj["address"]?.ToString(),
                Contact = bObj["contact"]?.ToString()
            }
            : new BusinessDetails();

        var taskItems = new List<MechanicTaskItem>();
        if (doc["tasks"] is JsonArray taskArray)
        {
            foreach (var node in taskArray)
            {
                if (node is JsonObject t)
                {
                    taskItems.Add(new MechanicTaskItem
                    {
                        TaskId = t["taskId"]?.GetValue<int>() ?? 0,
                        ServiceName = t["serviceName"]?.ToString() ?? "",
                        AssignedTechnician = t["assignedTechnician"]?.ToString() ?? "Unassigned",
                        Status = t["status"]?.ToString() ?? "Pending",
                        Notes = t["notes"]?.ToString() ?? ""
                    });
                }
            }
        }

        var workOrderData = new MechanicWorkOrderData
        {
            JobOrderId = jid,
            EstimateReference = estRef,
            CustomerName = customerName,
            VehicleDetails = vehicleDetails,
            JobStatus = jobStatus,
            IntakeNotes = intakeNotes,
            PrintDate = DateTime.UtcNow,
            Tasks = taskItems
        };

        string html = ReportTemplateBuilder.BuildMechanicCopyHtml(workOrderData, business);
        ReportPreviewDialogForm.ShowPreview(this, $"Mechanic's Job Order Copy - Job #{jobId}", html);
    }

    private readonly Dictionary<int, string> branchNamesById = new();
    private Label? recordsEmptyLabel;

    private string FormatRecordCellValue(JsonObject row, string key)
    {
        string raw = row[key]?.ToString() ?? "";
        if (key == "branchId" && int.TryParse(raw, out int bid) && branchNamesById.TryGetValue(bid, out string? bLabel))
            return bLabel;
        return raw;
    }

    private async Task LoadBranchMetadataAsync()
    {
        try
        {
            var branches = await api.GetBranchesAsync();
            if (IsDisposed) return;

            branchNamesById.Clear();
            bool prevSwitch = switchingModule;
            switchingModule = true;
            try
            {
                branchFilter.Items.Clear();
                branchFilter.Items.Add("All Branches");
                foreach (var node in branches)
                {
                    if (node is not JsonObject b) continue;
                    int bid = b["branchId"]?.GetValue<int>() ?? 0;
                    string code = b["branchCode"]?.ToString() ?? "";
                    string name = b["branchName"]?.ToString() ?? code;
                    if (bid <= 0 || string.IsNullOrWhiteSpace(code)) continue;
                    branchNamesById[bid] = code;
                    branchFilter.Items.Add(new BranchFilterOption(bid, $"{code} — {name}"));
                }
                int maxDrop = Math.Max(branchFilter.Width, 220);
                foreach (var it in branchFilter.Items)
                {
                    int w = TextRenderer.MeasureText(it?.ToString() ?? "", branchFilter.Font).Width + 28;
                    if (w > maxDrop) maxDrop = w;
                }
                branchFilter.Width = Math.Min(maxDrop, 210);
                branchFilter.DropDownWidth = maxDrop;
                branchFilter.SelectedIndex = 0;
                ConfigureActions();
            }
            finally
            {
                switchingModule = prevSwitch;
            }
        }
        catch
        {
            // Non-fatal when running in single-branch or offline mode
        }
    }

    private sealed record BranchFilterOption(int BranchId, string Display)
    {
        public override string ToString() => Display;
    }
}
