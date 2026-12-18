using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal partial class TenantWorkspaceForm
{
    private string selectedJobId;
    private bool bindingJobs;
    private List<JsonObject> lastWorkshopMatching = new();
    private int jobsPage = 1;
    private int totalJobPages = 1;
    private string jobsSortColumn = "";
    private bool jobsSortAscending = true;
    private Panel jobsPagerBar;
    private Button jobsFirstBtn, jobsPrevBtn, jobsNextBtn, jobsLastBtn;
    private Label jobsPageInfoLabel;

    private bool IsAssignedMechanicView() =>
        Current?.Path == "workshop" && api.Has("Tasks.UpdateAssigned") && !api.Has("Tasks.Update");

    private bool IsLeadWorkshopView() =>
        Current?.Path == "workshop" && api.Has("Tasks.Update") && api.Has("Tasks.Assign") && !api.Has("Jobs.Manage");

    private bool IsWorkshopDashboardView() =>
        IsAssignedMechanicView() || IsLeadWorkshopView();

    private bool IsGroupedMechanicView() =>
        IsWorkshopDashboardView() && workshopViewMode != null && workshopViewMode.SelectedIndex == 0;

    private string[] DisplayColumns(string path) => path switch
    {
        "customers" => api.HasModule("Branching")
            ? new[] { "customerId", "firstName", "lastName", "contactNumber", "email", "branchId", "createdAt" }
            : new[] { "customerId", "firstName", "lastName", "contactNumber", "email", "createdAt" },
        "inquiries" => api.HasModule("Branching")
            ? new[] { "inquiryId", "customer", "contactNumber", "inquiryPlatform", "vehicleDetails", "messageDetails", "status", "branchId", "createdAt" }
            : new[] { "inquiryId", "customer", "contactNumber", "inquiryPlatform", "vehicleDetails", "messageDetails", "status", "createdAt" },
        "complaints" => api.HasModule("Branching")
            ? new[] { "complaintId", "jobOrderId", "customer", "complaintType", "description", "resolutionStatus", "actionTaken", "branchId", "isUrgent", "underWarrantyService", "createdAt" }
            : new[] { "complaintId", "jobOrderId", "customer", "complaintType", "description", "resolutionStatus", "actionTaken", "isUrgent", "underWarrantyService", "createdAt" },
        "feedbacks" => api.HasModule("Branching")
            ? new[] { "feedbackId", "jobOrderId", "ratingScore", "positiveRemarks", "areasForImprovement", "branchId", "createdAt" }
            : new[] { "feedbackId", "jobOrderId", "ratingScore", "positiveRemarks", "areasForImprovement", "createdAt" },
        "job-orders" => api.HasModule("Branching")
            ? new[] { "jobOrderId", "customer", "vehicleDisplay", "estimateNumber", "branchId", "status", "assignedMechanic", "totalEstimatedCost", "totalPaid", "outstandingBalance", "startedAt" }
            : new[] { "jobOrderId", "customer", "vehicleDisplay", "estimateNumber", "status", "assignedMechanic", "totalEstimatedCost", "totalPaid", "outstandingBalance", "startedAt" },
        "workshop-jobs" => new[] { "jobOrderId", "customer", "vehicleDetails", "progress", "jobStatus" },
        "workshop" => new[] { "jobTaskId", "serviceId", "remarks", "status", "assignedTo", "startedAtUtc", "finishedAtUtc" },
        "payments" => api.HasModule("Branching")
            ? new[] { "paymentId", "customer", "jobOrderId", "branchId", "paymentType", "amountPaid", "paymentMethod", "billingStatus", "jobBalance", "isVoided", "createdAt" }
            : new[] { "paymentId", "customer", "jobOrderId", "paymentType", "amountPaid", "paymentMethod", "billingStatus", "jobBalance", "isVoided", "createdAt" },
        "insurance" => new[] { "claimReference", "providerName", "jobReference", "customerName", "vehicleDisplay", "status", "requestedCoverage", "approvedCoverage", "customerResponsibility", "insurerResponsibility", "actualReceivedPayments", "remainingCoverage", "settlementState", "createdAtUtc" },
        "staff" => api.HasModule("Branching")
            ? new[] { "displayName", "userName", "baseRole", "branchCode", "hasLoginAccount", "hasPin", "isActive" }
            : new[] { "displayName", "userName", "baseRole", "hasLoginAccount", "hasPin", "isActive" },
        _ => null
    };

    private static (string Title, string Subtitle, string AddButtonText) GetModulePresentation(string path, string defaultName) => path switch
    {
        "customers" => ("Customers & Vehicles", "Manage registered customers, contact numbers, vehicle records, and full 360 service history.", "+ New Customer"),
        "inquiries" => ("Inquiry Management", "Track customer inquiries, service leads, channel details, and direct job conversions.", "+ New Inquiry"),
        "complaints" => ("Complaints Management", "Log customer issues, urgency flags, warranty eligibility, and resolution progress.", "+ New Complaint"),
        "feedbacks" => ("Feedback & Satisfaction", "Review post-service customer ratings, positive highlights, and improvement opportunities.", "+ New Feedback"),
        "appointments" => ("Manage Appointments", "Schedule customer service appointments, confirm slots, and check in arriving vehicles.", ""),
        "job-orders" => ("Job Orders", "Manage job lifecycle from queue to release, terms policy, mechanic assignment, and cancellations.", "+ New Job Order"),
        "workshop" => (defaultName, "Track assigned vehicle service tasks, mechanic progress, and task completion notes.", ""),
        "payments" => ("Billing & Payments", "Record customer payments, review job balances, receipts, cancellations, and authorized refunds.", "+ Record Payment"),
        "insurance" => ("Insurance Claims", "File insurance claims, manage provider approvals and deductibles, and record insurer remittances.", "+ File Claim"),
        "retentions" => ("Customer Retentions", "Track 90-day return eligibility, due follow-ups, low-CSAT recovery, and targeted promotions.", ""),
        "bi" => ("Business Intelligence", "Executive KPIs, DataFrame statistical insights, trend forecasting, outlier alerts, 7 clickable BI graphs, and reports.", ""),
        "bi-actions" => ("Documented BI Actions", "Track BI-driven corrective and growth actions with mandatory documented reasons and outcomes.", ""),
        "terms" => ("Terms & Conditions", "Manage workshop terms policy versions, activate policies, and review clauses.", ""),
        "staff" => ("Manage Staff Accounts", "Manage staff accounts, roles, directory technicians, and Bay PINs.", "+ New Staff"),
        "branches" => ("Branch Management", "Create tenant branches, assign branch managers, and assign, transfer, or remove branch employees.", ""),
        _ => (defaultName, "Manage customer transactions and service operations.", "+ New Record")
    };

    private bool navHandlersAttached;

    private void ConfigureNavigation()
    {
        RadioButton[] buttons =
        {
            customersMenu,
            inquiriesMenu,
            appointmentsMenu,
            complaintsMenu,
            feedbackMenu,
            retentionsMenu,
            ordersMenu,
            tasksMenu,
            paymentsMenu,
            insuranceMenu,
            biMenu,
            actionsMenu,
            termsMenu,
            staffMenu,
            branchesMenu
        };
        string[] paths =
        {
            "customers",
            "inquiries",
            "appointments",
            "complaints",
            "feedbacks",
            "retentions",
            "job-orders",
            "workshop",
            "payments",
            "insurance",
            "bi",
            "bi-actions",
            "terms",
            "staff",
            "branches"
        };

        void UpdateNavButtonVisuals()
        {
            foreach (var btn in buttons)
            {
                bool active = btn.Checked;
                Color targetBg = active ? RevCareTheme.ActiveNav : RevCareTheme.SidebarBg;
                Color targetFg = active ? Color.White : Color.FromArgb(226, 232, 240);
                Font targetFont = active ? navBoldFont : navRegularFont;
                if (btn.BackColor != targetBg) btn.BackColor = targetBg;
                if (btn.ForeColor != targetFg) btn.ForeColor = targetFg;
                if (!ReferenceEquals(btn.Font, targetFont)) btn.Font = targetFont;
            }
        }

        for (int i = 0; i < paths.Length; i++)
        {
            var module = modules.FirstOrDefault(m => m.Path == paths[i]);
            var button = buttons[i];
            button.Tag = module;
            bool showBiActionsForStaff = paths[i] == "bi-actions" && !api.Has("Reports.Read");
            button.Visible = module != null && (paths[i] is not ("bi-actions" or "complaints") || showBiActionsForStaff);
            button.UseMnemonic = false;

            int divIndex = navigation.Controls.IndexOf(button) + 1;
            if (divIndex >= 0 && divIndex < navigation.Controls.Count)
                navigation.Controls[divIndex].Visible = false;

            if (!navHandlersAttached)
            {
                button.CheckedChanged += async (_, _) =>
                {
                    UpdateNavButtonVisuals();
                    if (!button.Checked || button.Tag is not Module target) return;
                    if (selectedModule?.Path == target.Path) return;

                    await SwitchModuleAsync(target);
                };
            }

            if (module == null) continue;
            button.Text = module.Name;
        }
        navHandlersAttached = true;

        headerCustomerRelations.Visible = customersMenu.Tag != null || inquiriesMenu.Tag != null || appointmentsMenu.Tag != null || complaintsMenu.Tag != null || feedbackMenu.Tag != null || retentionsMenu.Tag != null;
        headerWorkshop.Visible = ordersMenu.Tag != null || tasksMenu.Tag != null;
        headerFinancial.Visible = paymentsMenu.Tag != null || insuranceMenu.Tag != null;
        headerAdmin.Visible = biMenu.Tag != null || termsMenu.Tag != null || staffMenu.Tag != null || branchesMenu.Tag != null;
        UpdateNavButtonVisuals();
    }

    private string GetCacheKey(string path) => $"{api.TenantId}:{api.Username}:{path}";

    private void SaveModuleCache(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        moduleCache[GetCacheKey(path)] = new ModuleViewCache
        {
            Rows = rows.ToList(),
            SelectedRecordId = selectedRecordId,
            SelectedJobId = selectedJobId,
            SearchText = search.Text,
            SortColumn = recordsSortColumn,
            SortAscending = recordsSortAscending,
            Page = recordsPage,
            PaymentStatusIdx = paymentStatusFilter.SelectedIndex,
            BillingStatusIdx = billingStatusFilter.SelectedIndex,
            InsuranceStatusIdx = insuranceStatusFilter.SelectedIndex,
            ArchiveStatusIdx = archiveStatusFilter.SelectedIndex,
            JobStatusIdx = jobStatusFilter.SelectedIndex
        };
    }

    private async Task SwitchModuleAsync(Module target)
    {
        if (selectedModule != null)
            SaveModuleCache(selectedModule.Path);

        await api.RefreshSessionAccessAsync();
        if (IsDisposed || Disposing) return;

        navigationCts?.Cancel();
        navigationCts?.Dispose();
        navigationCts = new CancellationTokenSource();
        var token = navigationCts.Token;
        int version = ++navigationVersion;

        selectedModule = target;
        var presentation = GetModulePresentation(target.Path, target.Name);
        pageTitleLabel.Text = presentation.Title;
        pageSubtitleLabel.Text = presentation.Subtitle;
        add.Text = presentation.AddButtonText;

        searchDebounceTimer.Stop();
        switchingModule = true;
        try
        {
            if (moduleCache.TryGetValue(GetCacheKey(target.Path), out var cached))
            {
                rows = cached.Rows.ToList();
                selectedRecordId = cached.SelectedRecordId;
                selectedJobId = cached.SelectedJobId;
                search.Text = cached.SearchText;
                recordsSortColumn = cached.SortColumn;
                recordsSortAscending = cached.SortAscending;
                recordsPage = cached.Page;
                if (cached.PaymentStatusIdx >= 0 && cached.PaymentStatusIdx < paymentStatusFilter.Items.Count) paymentStatusFilter.SelectedIndex = cached.PaymentStatusIdx;
                if (cached.BillingStatusIdx >= 0 && cached.BillingStatusIdx < billingStatusFilter.Items.Count) billingStatusFilter.SelectedIndex = cached.BillingStatusIdx;
                if (cached.InsuranceStatusIdx >= 0 && cached.InsuranceStatusIdx < insuranceStatusFilter.Items.Count) insuranceStatusFilter.SelectedIndex = cached.InsuranceStatusIdx;
                if (cached.ArchiveStatusIdx >= 0 && cached.ArchiveStatusIdx < archiveStatusFilter.Items.Count) archiveStatusFilter.SelectedIndex = cached.ArchiveStatusIdx;
                if (cached.JobStatusIdx >= 0 && cached.JobStatusIdx < jobStatusFilter.Items.Count) jobStatusFilter.SelectedIndex = cached.JobStatusIdx;
            }
            else
            {
                rows = new List<JsonObject>();
                selectedJobId = null;
                selectedRecordId = null;
                search.Clear();
                recordsPage = 1;
                jobsPage = 1;
                recordsSortColumn = "";
                recordsSortAscending = true;
                jobsSortColumn = "";
                jobsSortAscending = true;
                if (paymentStatusFilter.Items.Count > 0) paymentStatusFilter.SelectedIndex = 0;
                if (billingStatusFilter.Items.Count > 0) billingStatusFilter.SelectedIndex = 0;
                if (insuranceStatusFilter.Items.Count > 0) insuranceStatusFilter.SelectedIndex = 0;
                if (archiveStatusFilter.Items.Count > 0) archiveStatusFilter.SelectedIndex = 0;
                if (jobStatusFilter.Items.Count > 0) jobStatusFilter.SelectedIndex = 0;
            }
        }
        finally
        {
            switchingModule = false;
        }

        ConfigureActions();
        if (rows.Count > 0)
            Filter();

        try
        {
            await Reload(token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !Disposing && version == navigationVersion && !token.IsCancellationRequested)
                MessageBox.Show(this, ex.Message, "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        finally
        {
            if (!IsDisposed && !Disposing && version == navigationVersion && !token.IsCancellationRequested && selectedRecordId == null)
            {
                records.CurrentCell = null;
                records.ClearSelection();
                UpdateRecordActionButtons();
                UpdateTaskButtons();
            }
        }
    }

    private void ConfigureWorkshopActions()
    {
        records.SelectionChanged += (_, _) => UpdateTaskButtons();
        startTask.Click += async (_, _) => await Run(() => ChangeTask("Ongoing"));
        finishTask.Click += async (_, _) => await Run(() => ChangeTask("Done"));
        lockBayBtn.Click += (_, _) =>
        {
            BayPinSessionHelper.LockAll(api);
            ConfigureWorkshopVisibility();
            status.Text = "Bay PIN session locked. The next task action will prompt for a technician PIN.";
        };
        allJobs.Click += (_, _) =>
        {
            selectedJobId = null;
            bindingJobs = true;
            jobsOverview.ClearSelection();
            jobsOverview.CurrentCell = null;
            bindingJobs = false;
            Filter(false);
            ConfigureWorkshopVisibility();
            jobSummary.Text = "Select a job to view its service tasks.";
        };

        async Task OpenWorkshopTasksPopUp(string jid)
        {
            if (string.IsNullOrWhiteSpace(jid)) return;
            selectedJobId = jid;
            using var dlg = new TenantServiceTasksDialogForm(api, jid, async id => await OpenWorkOrderAsync(), IsCrmModulesOnly());
            dlg.ShowDialog(this);
            if (dlg.HasChanges)
                await Reload();
        }

        viewTasksPopUp.Click += async (_, _) =>
        {
            string jid = Selected?["jobOrderId"]?.ToString() ?? selectedJobId;
            if (!string.IsNullOrWhiteSpace(jid))
                await OpenWorkshopTasksPopUp(jid);
        };

        jobsOverview.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < jobsOverview.Rows.Count &&
                jobsOverview.Rows[e.RowIndex].DataBoundItem is DataRowView row)
            {
                string jid = row["Job"].ToString();
                await OpenWorkshopTasksPopUp(jid);
            }
        };

        jobsOverview.SelectionChanged += (_, _) =>
        {
            if (bindingJobs || Current?.Path != "workshop") return;
            if (jobsOverview.SelectedRows.Count == 0)
            {
                selectedJobId = null;
                jobSummary.Text = "Select a job to view its service tasks.";
                Filter(false);
                return;
            }
            var row = jobsOverview.SelectedRows[0].DataBoundItem as DataRowView;
            if (row == null)
            {
                selectedJobId = null;
                jobSummary.Text = "Select a job to view its service tasks.";
                Filter(false);
                return;
            }
            selectedJobId = row["Job"].ToString();
            Filter(false);
            ConfigureWorkshopVisibility();
        };

        jobsOverview.CellClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < jobsOverview.Rows.Count)
            {
                if (jobsOverview.Rows[e.RowIndex].DataBoundItem is DataRowView row)
                {
                    selectedJobId = row["Job"].ToString();
                    Filter(false);
                }
            }
        };

        jobsOverview.ColumnHeaderMouseClick += (_, e) =>
        {
            if (e.ColumnIndex < 0 || e.ColumnIndex >= jobsOverview.Columns.Count) return;
            string colName = jobsOverview.Columns[e.ColumnIndex].Name;
            if (string.Equals(jobsSortColumn, colName, StringComparison.OrdinalIgnoreCase))
                jobsSortAscending = !jobsSortAscending;
            else
            {
                jobsSortColumn = colName;
                jobsSortAscending = true;
            }
            jobsPage = 1;
            BindJobOverview(lastWorkshopMatching);
        };
        ConfigureWorkshopVisibility();
    }

    private void ConfigureWorkshopVisibility()
    {
        bool work = Current?.Path == "workshop";
        bool dashView = IsWorkshopDashboardView();
        bool grouped = IsGroupedMechanicView();
        bool update = api.Has("Tasks.Update") || api.Has("Tasks.UpdateAssigned");
        startTask.Visible = finishTask.Visible = work && dashView && !grouped && update;
        lockBayBtn.Visible = work && update && BayPinSessionHelper.HasUnlockedPins(api);
        allJobs.Visible = false;
        viewTasksPopUp.Visible = work && (!dashView || grouped || IsLeadWorkshopView());
    }

    private void ConfigureWorkshopDashboardLayout(bool leadView)
    {
        if (workshopDashboardPanel == null) return;
        workshopDashboardPanel.SuspendLayout();
        readinessStripPanel?.SuspendLayout();
        try
        {
            static void SetCardCaption(Panel card, string text)
            {
                var lbl = card.Controls.OfType<Label>().FirstOrDefault(l => l.Dock == DockStyle.Fill);
                if (lbl != null && lbl.Text != text) lbl.Text = text;
            }

            SetCardCaption(cardJobsPanel, leadView ? "Active Job Orders" : "Assigned Job Orders");

            if (readinessStripTable != null)
            {
                readinessStripTable.ColumnStyles.Clear();
                if (leadView)
                {
                    readinessStripTable.ColumnCount = 4;
                    for (int c = 0; c < 4; c++)
                        readinessStripTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
                    readinessUnassignedPill.Visible = true;
                    readinessCompletePill.Visible = true;
                }
                else
                {
                    readinessStripTable.ColumnCount = 2;
                    readinessStripTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                    readinessStripTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                    readinessUnassignedPill.Visible = false;
                    readinessCompletePill.Visible = false;
                }
            }

            if (workshopTabControl != null && workshopContentHost != null && tabWorkshopJobs != null && contentCardPanel != null)
            {
                if (leadView)
                {
                    if (workshopContentHost.Parent != tabWorkshopJobs)
                    {
                        tabWorkshopJobs.Controls.Add(workshopContentHost);
                    }
                    workshopTabControl.Visible = true;
                }
                else
                {
                    if (workshopContentHost.Parent != contentCardPanel)
                    {
                        contentCardPanel.Controls.Add(workshopContentHost);
                        workshopContentHost.BringToFront();
                    }
                    workshopTabControl.Visible = false;
                }
            }
        }
        finally
        {
            readinessStripPanel?.ResumeLayout(true);
            workshopDashboardPanel.ResumeLayout(true);
        }
    }

    private void BindStaffWorkload(List<JsonObject> allWorkshopRows)
    {
        if (staffWorkloadGrid == null || !IsLeadWorkshopView()) return;

        var taskRows = allWorkshopRows
            .Where(r => (r["jobTaskId"]?.GetValue<long>() ?? 0) > 0 && r["status"]?.ToString() is not ("Cancelled" or "Withdrawn"))
            .ToList();

        var table = new DataTable();
        table.Columns.Add("userId", typeof(string));
        table.Columns.Add("employee", typeof(string));
        table.Columns.Add("role", typeof(string));
        table.Columns.Add("assignedJobs", typeof(int));
        table.Columns.Add("pending", typeof(int));
        table.Columns.Add("ongoing", typeof(int));
        table.Columns.Add("completed", typeof(int));
        table.Columns.Add("workloadSummary", typeof(string));

        string searchText = staffSearchBox?.Text?.Trim() ?? "";
        string selectedRole = staffRoleFilter?.SelectedIndex > 0 ? staffRoleFilter.SelectedItem?.ToString() ?? "" : "";

        var roster = workshopAssignees
            .Select(a => new
            {
                UserId = a["userId"]?.ToString() ?? "",
                DisplayName = a["displayName"]?.ToString() ?? "Staff Member",
                Role = TenantAssignmentForm.FormatRoleLabel(a["role"]?.ToString())
            })
            .Where(a => !string.IsNullOrWhiteSpace(a.UserId))
            .Where(a => string.IsNullOrEmpty(searchText) || a.DisplayName.Contains(searchText, StringComparison.OrdinalIgnoreCase))
            .Where(a => string.IsNullOrEmpty(selectedRole) || string.Equals(a.Role, selectedRole, StringComparison.OrdinalIgnoreCase))
            .OrderBy(a => a.DisplayName)
            .ToList();

        foreach (var emp in roster)
        {
            var empTasks = taskRows.Where(r => string.Equals(r["assignedUserId"]?.ToString(), emp.UserId, StringComparison.OrdinalIgnoreCase)).ToList();
            int jobCount = empTasks.Select(r => r["jobOrderId"]?.ToString()).Where(s => !string.IsNullOrEmpty(s)).Distinct().Count();
            int pending = empTasks.Count(r => r["status"]?.ToString() == "Pending");
            int ongoing = empTasks.Count(r => r["status"]?.ToString() == "Ongoing");
            int done = empTasks.Count(r => r["status"]?.ToString() is "Done" or "Completed");
            int active = pending + ongoing;
            string workloadLabel = active == 0
                ? "Idle (0 active)"
                : $"{active} active ({ongoing} ongoing, {pending} pending)";
            table.Rows.Add(emp.UserId, emp.DisplayName, emp.Role, jobCount, pending, ongoing, done, workloadLabel);
        }

        bindingStaffWorkload = true;
        try
        {
            staffWorkloadGrid.DataSource = table;
            if (staffWorkloadGrid.Columns.Contains("userId")) staffWorkloadGrid.Columns["userId"]!.Visible = false;
            if (staffWorkloadGrid.Columns.Contains("employee")) { staffWorkloadGrid.Columns["employee"]!.HeaderText = "Employee Name"; staffWorkloadGrid.Columns["employee"]!.FillWeight = 160F; }
            if (staffWorkloadGrid.Columns.Contains("role")) { staffWorkloadGrid.Columns["role"]!.HeaderText = "Role or Specialty"; staffWorkloadGrid.Columns["role"]!.FillWeight = 150F; }
            if (staffWorkloadGrid.Columns.Contains("assignedJobs")) { staffWorkloadGrid.Columns["assignedJobs"]!.HeaderText = "Assigned Jobs"; staffWorkloadGrid.Columns["assignedJobs"]!.FillWeight = 95F; }
            if (staffWorkloadGrid.Columns.Contains("pending")) { staffWorkloadGrid.Columns["pending"]!.HeaderText = "Pending Tasks"; staffWorkloadGrid.Columns["pending"]!.FillWeight = 95F; }
            if (staffWorkloadGrid.Columns.Contains("ongoing")) { staffWorkloadGrid.Columns["ongoing"]!.HeaderText = "Ongoing Tasks"; staffWorkloadGrid.Columns["ongoing"]!.FillWeight = 95F; }
            if (staffWorkloadGrid.Columns.Contains("completed")) { staffWorkloadGrid.Columns["completed"]!.HeaderText = "Completed Tasks"; staffWorkloadGrid.Columns["completed"]!.FillWeight = 105F; }
            if (staffWorkloadGrid.Columns.Contains("workloadSummary")) { staffWorkloadGrid.Columns["workloadSummary"]!.HeaderText = "Current Workload"; staffWorkloadGrid.Columns["workloadSummary"]!.FillWeight = 190F; }

            staffWorkloadGrid.ClearSelection();
            if (!string.IsNullOrWhiteSpace(selectedStaffUserId))
            {
                foreach (DataGridViewRow row in staffWorkloadGrid.Rows)
                {
                    if (string.Equals(row.Cells["userId"]?.Value?.ToString(), selectedStaffUserId, StringComparison.OrdinalIgnoreCase))
                    {
                        row.Selected = true;
                        break;
                    }
                }
            }
        }
        finally
        {
            bindingStaffWorkload = false;
        }

        if (clearStaffFilterBtn != null)
            clearStaffFilterBtn.Enabled = !string.IsNullOrWhiteSpace(selectedStaffUserId);
        if (viewAssignedWorkBtn != null)
            viewAssignedWorkBtn.Enabled = staffWorkloadGrid.SelectedRows.Count > 0;
    }

    private void ApplyModuleColumnWidths()
    {
        if (records.Columns.Count == 0) return;

        records.SuspendLayout();
        records.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        try
        {
            void SetCol(string name, int minWidth, float fillWeight, bool fixedWidth = false)
            {
                if (!records.Columns.Contains(name)) return;
                var col = records.Columns[name]!;
                if (records.IsHandleCreated)
                    col.MinimumWidth = Math.Max(30, minWidth);
                if (fixedWidth)
                {
                    col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    col.Width = minWidth;
                }
                else
                {
                    col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    col.FillWeight = fillWeight;
                }
            }

        SetCol(GridRowNumbering.RowNumberColumnName, 50, 50F, fixedWidth: true);

        switch (Current?.Path)
        {
            case "inquiries":
                SetCol("inquiryId", 110, 125F);
                SetCol("customer", 160, 210F);
                SetCol("contactNumber", 120, 145F);
                SetCol("inquiryPlatform", 85, 100F);
                SetCol("vehicleDetails", 140, 180F);
                SetCol("messageDetails", 180, 260F);
                SetCol("status", 90, 110F);
                SetCol("createdAt", 130, 155F);
                SetCol("isActive", 85, 95F);
                break;
            case "customers":
                SetCol("customerId", 110, 125F);
                SetCol("fullName", 180, 240F);
                SetCol("contactNumber", 130, 155F);
                SetCol("email", 170, 230F);
                SetCol("createdAt", 140, 165F);
                SetCol("isActive", 85, 95F);
                break;
            case "complaints":
                SetCol("complaintId", 80, 115F);
                SetCol("jobOrderId", 75, 105F);
                SetCol("customer", 100, 190F);
                SetCol("complaintType", 85, 145F);
                SetCol("description", 110, 230F);
                SetCol("resolutionStatus", 80, 120F);
                SetCol("actionTaken", 95, 180F);
                SetCol("isUrgent", 65, 90F);
                SetCol("underWarrantyService", 80, 120F);
                SetCol("createdAt", 95, 155F);
                SetCol("isActive", 65, 95F);
                break;
            case "feedbacks":
                SetCol("feedbackId", 90, 125F);
                SetCol("jobOrderId", 85, 115F);
                SetCol("ratingScore", 75, 100F);
                SetCol("positiveRemarks", 140, 260F);
                SetCol("areasForImprovement", 140, 260F);
                SetCol("createdAt", 110, 165F);
                SetCol("isActive", 75, 95F);
                break;
            case "job-orders":
                SetCol("jobOrderId", 80, 95F);
                SetCol("customer", 140, 175F);
                SetCol("vehicleDisplay", 220, 275F);
                SetCol("estimateNumber", 80, 95F);
                SetCol("status", 80, 95F);
                SetCol("assignedMechanic", 120, 150F);
                SetCol("totalEstimatedCost", 85, 105F);
                SetCol("totalPaid", 80, 95F);
                SetCol("outstandingBalance", 95, 115F);
                SetCol("startedAt", 110, 125F);
                SetCol("isArchived", 65, 75F);
                break;
            case "workshop":
                if (!IsWorkshopDashboardView())
                {
                    SetCol("jobOrderId", 105, 120F);
                    SetCol("customer", 170, 220F);
                    SetCol("vehicleDetails", 170, 220F);
                    SetCol("progress", 120, 145F);
                    SetCol("jobStatus", 115, 135F);
                }
                else if (IsGroupedMechanicView())
                {
                    SetCol("jobOrderId", 90, 105F);
                    SetCol("customer", 150, 210F);
                    SetCol("vehicleDetails", 160, 220F);
                    SetCol("responsibleMechanic", 130, 165F);
                    SetCol("assignedTo", 130, 165F);
                    SetCol("requiredTasks", 85, 95F);
                    SetCol("assignedTasks", 85, 95F);
                    SetCol("overallProgress", 115, 140F);
                    SetCol("myProgress", 115, 140F);
                    SetCol("jobStatus", 95, 115F);
                }
                else
                {
                    SetCol("jobTaskId", 80, 90F);
                    SetCol("jobOrderId", 80, 90F);
                    SetCol("vehicleDetails", 140, 185F);
                    SetCol("serviceId", 145, 200F);
                    SetCol("requiredQualification", 100, 115F);
                    SetCol("assignedTo", 120, 150F);
                    SetCol("jobStatus", 90, 105F);
                    SetCol("status", 80, 95F);
                    SetCol("startedAtUtc", 145, 165F);
                    SetCol("finishedAtUtc", 145, 165F);
                }
                break;
            case "staff":
                if (records.Columns.Contains("userId")) records.Columns["userId"]!.Visible = false;
                if (records.Columns.Contains("provisioningFailureReason")) records.Columns["provisioningFailureReason"]!.Visible = false;
                SetCol("displayName", 150, 200F);
                SetCol("userName", 145, 190F);
                SetCol("role", 140, 175F);
                SetCol("hasLoginAccount", 110, 130F);
                SetCol("hasPin", 85, 100F);
                SetCol("isActive", 80, 95F);
                SetCol("profileProvisioningStatus", 105, 120F);
                break;
            case "payments":
                SetCol("paymentId", 85, 125F);
                SetCol("customer", 105, 195F);
                SetCol("jobOrderId", 75, 105F);
                SetCol("paymentType", 85, 135F);
                SetCol("amountPaid", 80, 120F);
                SetCol("paymentMethod", 75, 110F);
                SetCol("billingStatus", 85, 130F);
                SetCol("jobBalance", 80, 120F);
                SetCol("isVoided", 70, 105F);
                SetCol("createdAt", 100, 155F);
                break;
        }
        }
        finally
        {
            records.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            records.ResumeLayout();
        }
    }

    private void UpdateTaskButtons()
    {
        if (Current?.Path != "workshop") return;
        var row = Selected;
        string jobStage = row?["jobStatus"]?.ToString() ?? "";
        string taskStage = row?["status"]?.ToString() ?? "";
        bool active = jobStage == "In Progress";
        startTask.Enabled = active && taskStage == "Pending";
        finishTask.Enabled = active && taskStage == "Ongoing";
        lockBayBtn.Visible = (api.Has("Tasks.Update") || api.Has("Tasks.UpdateAssigned")) && BayPinSessionHelper.HasUnlockedPins(api);

        if (row != null && IsAssignedMechanicView())
        {
            if (jobStage == "Released")
                status.Text = "This Job Order has been released. Service history is read-only.";
            else if (taskStage is "Done" or "Completed")
                status.Text = "This task is completed and is read-only.";
            else if (jobStage == "In Queue")
                status.Text = "Waiting for the Lead Mechanic or OwnerManager to start the Job Order.";
            else if (!active)
                status.Text = $"This Job Order is {jobStage} and service tasks are read-only.";
        }
    }

    private void BindJobOverview(List<JsonObject> matching)
    {
        lastWorkshopMatching = matching ?? new List<JsonObject>();
        bindingJobs = true;
        try
        {
            bool hideEmptyJobs = IsCrmModulesOnly();
            var overviewEntries = new List<(string Job, string Customer, string Vehicle, string Progress, string Status, int Done, int Count)>();
            foreach (var group in lastWorkshopMatching.GroupBy(r => r["jobOrderId"]?.ToString()))
            {
                var row = group.First();
                int count = row["jobTaskCount"]?.GetValue<int>() ?? group.Count(t => (t["jobTaskId"]?.GetValue<long>() ?? 0) > 0);
                if (hideEmptyJobs && count == 0) continue;
                int done = row["jobDoneCount"]?.GetValue<int>() ?? group.Count(t => t["status"]?.ToString() is "Done" or "Completed");
                string stage = row["jobStatus"]?.ToString() ?? "";
                overviewEntries.Add((group.Key ?? "", row["customer"]?.ToString() ?? "", row["vehicleDetails"]?.ToString() ?? "", $"{done} / {count} done", stage, done, count));
            }

            if (!string.IsNullOrWhiteSpace(jobsSortColumn))
            {
                overviewEntries.Sort((a, b) =>
                {
                    int cmp = jobsSortColumn switch
                    {
                        "Job" => TableViewHelper.CompareValues(a.Job, b.Job),
                        "Customer" => TableViewHelper.CompareValues(a.Customer, b.Customer),
                        "Vehicle" => TableViewHelper.CompareValues(a.Vehicle, b.Vehicle),
                        "Progress" => a.Done != b.Done ? a.Done.CompareTo(b.Done) : a.Count.CompareTo(b.Count),
                        "Status" => TableViewHelper.CompareValues(a.Status, b.Status),
                        _ => 0
                    };
                    return jobsSortAscending ? cmp : -cmp;
                });
            }

            var pageEntries = TableViewHelper.SlicePage(overviewEntries, jobsPage, pageSize, out jobsPage, out totalJobPages);

            var table = new DataTable();
            var cols = new[] { "Job", "Customer", "Vehicle", "Progress", "Status" };
            foreach (string name in cols) table.Columns.Add(name);
            foreach (var e in pageEntries)
            {
                table.Rows.Add(e.Job, e.Customer, e.Vehicle, e.Progress, e.Status);
            }

            jobsOverview.DataSource = table;
            if (jobsOverview.Columns.Contains(GridRowNumbering.RowNumberColumnName))
            {
                var numCol = jobsOverview.Columns[GridRowNumbering.RowNumberColumnName]!;
                numCol.HeaderText = "No.";
                numCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                numCol.Width = 48;
                numCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
            TableViewHelper.ApplySortGlyphs(jobsOverview, jobsSortColumn, jobsSortAscending);
            if (jobsPageInfoLabel != null)
                TableViewHelper.UpdatePagerControls(jobsFirstBtn, jobsPrevBtn, jobsPageInfoLabel, jobsNextBtn, jobsLastBtn, jobsPage, totalJobPages, overviewEntries.Count, pageSize);

            jobsOverview.ClearSelection();
            jobsOverview.CurrentCell = null;
            if (selectedJobId != null)
            {
                foreach (DataGridViewRow row in jobsOverview.Rows)
                    if (row.Cells["Job"].Value?.ToString() == selectedJobId)
                    {
                        var visibleCell = row.Cells.Cast<DataGridViewCell>().FirstOrDefault(c => c.Visible);
                        if (visibleCell != null) jobsOverview.CurrentCell = visibleCell;
                        row.Selected = true;
                        break;
                    }
            }
            if (selectedJobId == null)
            {
                jobSummary.Text = "Select a job to view its service tasks.";
            }
            else
            {
                var selJobTasks = lastWorkshopMatching.Where(r => r["jobOrderId"]?.ToString() == selectedJobId && (r["jobTaskId"]?.GetValue<long>() ?? 0) > 0).ToList();
                if (selJobTasks.Count == 0)
                    jobSummary.Text = $"Job #{selectedJobId} has zero service tasks. Requested services must be added through Job Orders.";
                else if (selJobTasks[0]["jobStatus"]?.ToString() == "In Queue")
                    jobSummary.Text = $"Tasks for Job #{selectedJobId} ({selJobTasks.Count} task(s)) — In Queue: Assign Mechanic, record 50% downpayment, and Start Job in Job Orders first.";
                else
                    jobSummary.Text = $"Tasks for Job #{selectedJobId} ({selJobTasks.Count} task(s))";
            }
        }
        finally { bindingJobs = false; }
    }

    private void ApplyTaskMutationInPlace(JsonObject updated)
    {
        string tid = updated["jobTaskId"]?.ToString();
        if (string.IsNullOrWhiteSpace(tid)) return;

        var existing = rows.FirstOrDefault(r => r["jobTaskId"]?.ToString() == tid);
        if (existing != null)
        {
            string newStatus = updated["status"]?.ToString() ?? "";
            existing["status"] = updated["status"]?.DeepClone();
            existing["remarks"] = updated["remarks"]?.DeepClone();
            existing["startedAtUtc"] = updated["startedAtUtc"]?.DeepClone();
            existing["finishedAtUtc"] = updated["finishedAtUtc"]?.DeepClone();
            existing["rowVersion"] = updated["rowVersion"]?.DeepClone();
            if (newStatus != "Pending")
            {
                existing["isReadyToStart"] = false;
                existing["isPersonallyExecutable"] = false;
            }
            string jid = existing["jobOrderId"]?.ToString();
            if (!string.IsNullOrEmpty(jid))
            {
                var jobTasks = rows.Where(r => r["jobOrderId"]?.ToString() == jid && (r["jobTaskId"]?.GetValue<long>() ?? 0) > 0 && r["status"]?.ToString() is not ("Cancelled" or "Withdrawn")).ToList();
                int reqCount = jobTasks.Count;
                int doneCount = jobTasks.Count(r => r["status"]?.ToString() is "Done" or "Completed");
                foreach (var r in rows.Where(r => r["jobOrderId"]?.ToString() == jid))
                {
                    r["jobTaskCount"] = reqCount;
                    r["jobDoneCount"] = doneCount;
                    bool pendingCancel = r["isPendingCancellation"]?.GetValue<bool>() ?? false;
                    r["isJobReadyForCompletion"] = string.Equals(r["jobStatus"]?.ToString(), "In Progress", StringComparison.OrdinalIgnoreCase)
                        && !pendingCancel && reqCount > 0 && doneCount >= reqCount;
                }
            }
            selectedRecordId = tid;
            SaveModuleCache("workshop");
            Filter(false);
        }
    }

    internal static string PromptBayPin(IWin32Window owner, string technicianName)
    {
        using var form = new Form
        {
            Text = "Verify Bay Technician PIN",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(340, 145),
            BackColor = RevCareTheme.ContentBg
        };
        var lbl = new Label
        {
            Text = $"Enter Bay PIN for {technicianName}:",
            Location = new Point(16, 16),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };
        var txt = new TextBox
        {
            Location = new Point(16, 44),
            Width = 306,
            UseSystemPasswordChar = true,
            MaxLength = 6
        };
        var ok = new Button
        {
            Text = "Verify",
            DialogResult = DialogResult.OK,
            Location = new Point(156, 88),
            Size = new Size(80, 32)
        };
        var cancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(242, 88),
            Size = new Size(80, 32)
        };
        RevCareTheme.StylePrimaryButton(ok);
        RevCareTheme.StyleSecondaryButton(cancel);
        form.Controls.AddRange([lbl, txt, ok, cancel]);
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        return form.ShowDialog(owner) == DialogResult.OK ? txt.Text.Trim() : null;
    }

    private async Task ChangeTask(string statusValue)
    {
        var row = RequireSelection();
        if (!BayPinSessionHelper.ResolveTaskPin(this, api, row, out string pin))
            return;

        var payload = new JsonObject
        {
            ["status"] = statusValue,
            ["remarks"] = row["remarks"]?.DeepClone() ?? JsonValue.Create(""),
            ["rowVersion"] = row["rowVersion"].DeepClone()
        };
        if (!string.IsNullOrEmpty(pin))
            payload["pin"] = pin;

        try
        {
            var res = await api.Send("PUT", "crm/job-tasks/" + row["jobTaskId"], payload);
            if (res is JsonObject updated)
                ApplyTaskMutationInPlace(updated);
            else
                await Reload();
        }
        catch
        {
            BayPinSessionHelper.Invalidate(api, row);
            throw;
        }
        finally
        {
            ConfigureWorkshopVisibility();
        }
    }
}
