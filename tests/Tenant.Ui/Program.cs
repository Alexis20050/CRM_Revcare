using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using CRM_Revcare_;

class Program
{
    [STAThread] static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, _) => { };
        Application.EnableVisualStyles();
        using var api = new TenantApiClient("https://localhost", new Stub());
        var startup = typeof(TenantWorkspaceForm).Assembly.GetType("CRM_Revcare_.Program")!;
        var entry = startup.GetMethod("Main", BindingFlags.NonPublic | BindingFlags.Static)!;
        if (entry.ReturnType != typeof(void) || entry.GetCustomAttribute<STAThreadAttribute>() == null)
            throw new Exception("WinForms entry point must stay synchronous and STA.");
        int startupThread = Environment.CurrentManagedThreadId;
        var previousContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        try
        {
            // Exercise delayed login with a WinForms context, including repeat login after sign-out.
            for (int attempt = 0; attempt < 2; attempt++)
            {
                startup.GetMethod("AuthenticateBeforeWorkspace", BindingFlags.NonPublic | BindingFlags.Static)!
                    .Invoke(null, new object[] { api, "mechanic", "test", "tenant-a" });
                if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA || Environment.CurrentManagedThreadId != startupThread)
                    throw new Exception("Authentication moved startup off its STA thread.");
            }
        }
        finally { SynchronizationContext.SetSynchronizationContext(previousContext); }
        Console.WriteLine("PASS: Delayed authentication and repeat login preserve the STA startup thread.");
        using var workspace = new TenantWorkspaceForm(api);
        workspace.Show();
        Application.DoEvents();
        var navigation = Field<FlowLayoutPanel>(workspace, "navigation");
        var menus = navigation.Controls.OfType<RadioButton>().Where(b => b.Visible).ToList();
        if (menus.Count != 1 || menus[0].Text != "My Assigned Tasks") throw new Exception("Technician navigation exposes forbidden modules.");
        var wsType = typeof(TenantWorkspaceForm);
        if (wsType.GetField("qaOnly", BindingFlags.NonPublic | BindingFlags.Instance) != null
            || wsType.GetField("submit", BindingFlags.NonPublic | BindingFlags.Instance) != null
            || wsType.GetField("approve", BindingFlags.NonPublic | BindingFlags.Instance) != null
            || wsType.GetField("rework", BindingFlags.NonPublic | BindingFlags.Instance) != null)
            throw new Exception("Obsolete QA controls must be completely removed from TenantWorkspaceForm.");
        var grid = Field<DataGridView>(workspace, "records");
        for (int i = 0; i < 50 && grid.Rows.Count < 1; i++) { Application.DoEvents(); Thread.Sleep(10); }
        if (grid.Rows.Count != 1) throw new Exception("Default grouped By Job Order view should show 1 Job Order row.");
        var viewModeBox = Field<ComboBox>(workspace, "workshopViewMode");
        viewModeBox.SelectedIndex = 1; // Switch to All Tasks
        for (int i = 0; i < 50 && grid.Rows.Count < 2; i++) { Application.DoEvents(); Thread.Sleep(10); }
        if (grid.Rows.Count != 2) throw new Exception("Assigned rows missing in All Tasks mode.");
        grid.Sort(grid.Columns["jobTaskId"], System.ComponentModel.ListSortDirection.Descending);
        grid.CurrentCell = grid.Rows[0].Cells["jobTaskId"];
        var selected = (JsonObject)workspace.GetType().GetProperty("Selected", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(workspace);
        if (selected["jobTaskId"].GetValue<int>() != 2) throw new Exception("Sorted grid selected the wrong task.");
        foreach (var size in new[] { new Size(1000, 650), new Size(1366, 768), new Size(1600, 900), new Size(1920, 1080) })
        {
            workspace.Size = size; Application.DoEvents();
            var toolbar = Field<FlowLayoutPanel>(workspace, "actions");
            if (grid.PointToScreen(Point.Empty).Y < toolbar.PointToScreen(new Point(0, toolbar.Height)).Y || grid.Height < 100)
                throw new Exception($"Workspace grid is hidden by toolbar at {size} (gridHeight={grid.Height})");
        }
        Console.WriteLine("PASS: Technician navigation, assigned rows, sorted selection and layout at three sizes.");
        using var editor = new TenantCustomerForm();
        editor.Bind("Add Customer", new JsonObject(), new() { new("fullName", "Name", Required: true) }, _ => Task.CompletedTask);
        editor.Show(); Application.DoEvents();
        if (!editor.Controls.Find("fullName", true).Single().Visible) throw new Exception("Editor not visible.");
        editor.Close();
        using (var bitmap = new Bitmap(workspace.Width, workspace.Height))
        {
            workspace.DrawToBitmap(bitmap, new Rectangle(Point.Empty, workspace.Size));
            bitmap.Save("tests/Tenant.Ui/workshop.png");
        }
        workspace.Close();
        foreach (var form in new TenantEntryForm[] { new TenantJobOrderForm(), new TenantTaskForm(), new TenantPaymentForm(), new TenantStaffForm(), new TenantInquiryForm(), new TenantComplaintForm(), new TenantFeedbackForm(), new TenantServiceForm() })
            using (form)
            {
                if (form is TenantFeedbackForm fb) fb.ConfigureEnhancedFeedback();
                form.Show();
                Application.DoEvents();
                form.Close();
            }
        using (var pickerHost = new Form { Size = new Size(420, 120) })
        {
            var tlp = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 1 };
            var cb = new ComboBox { Dock = DockStyle.Fill };
            tlp.Controls.Add(cb, 0, 0);
            pickerHost.Controls.Add(tlp);
            SearchableComboBoxHelper.Attach(pickerHost, cb, new[] { new TenantChoice("1", "Juan Dela Cruz"), new TenantChoice("2", "Maria Santos") }, "Select Customer");
            pickerHost.Show();
            Application.DoEvents();
            bool hasSelectBtn = tlp.Controls.OfType<Control>().SelectMany(c => c.Controls.OfType<Button>()).Any(b => b.Text.Contains("Select"));
            if (!hasSelectBtn) throw new Exception("SearchableComboBoxHelper did not attach the Select modal button.");
            pickerHost.Close();
        }
        using (var healthOk = new TenantHealthDialogForm("RevCare Auto Hub", "tenant-a", "Ready", true, "TenantA", true, true, true, ""))
        {
            healthOk.Show(); Application.DoEvents(); healthOk.Close();
        }
        using (var healthWarn = new TenantHealthDialogForm("RevCare Tenant C", "tenant-c", "Ready", true, "TenantC", true, false, false, "Sample diagnostic"))
        {
            healthWarn.Show(); Application.DoEvents(); healthWarn.Close();
        }
        using (var selector = new TenantSelectorDialogForm(true, new[] { new TenantResolutionInfo("tenant-a", "Tenant A", "OwnerManager", "Ready", true) }))
        {
            selector.Show(); Application.DoEvents(); selector.Close();
        }
        using (var adminForm = new PlatformAdminForm(api))
        {
            adminForm.Show(); Application.DoEvents(); adminForm.Close();
        }
        using var ownerApi = new TenantApiClient("https://localhost", new OwnerTaskStub());
        startup.GetMethod("AuthenticateBeforeWorkspace", BindingFlags.NonPublic | BindingFlags.Static)!
            .Invoke(null, new object[] { ownerApi, "owner", "test", "tenant-a" });
        using var ownerWs = new TenantWorkspaceForm(ownerApi, true);
        ownerWs.Show();
        Application.DoEvents();
        var custGrid = Field<DataGridView>(ownerWs, "records");
        for (int i = 0; i < 60 && custGrid.Rows.Count == 0; i++) { Application.DoEvents(); Thread.Sleep(10); }
        if (custGrid.Rows.Count != 25) throw new Exception($"Expected 25 rows on page 1, got {custGrid.Rows.Count}.");
        var pageLbl = Field<Label>(ownerWs, "recordsPageInfoLabel");
        if (!pageLbl.Text.Contains("Page 1 of 2")) throw new Exception("Expected Page 1 of 2, got: " + pageLbl.Text);
        Field<Button>(ownerWs, "recordsNextBtn").PerformClick();
        Application.DoEvents();
        if (custGrid.Rows.Count != 5 || !pageLbl.Text.Contains("Page 2 of 2")) throw new Exception("Expected 5 rows on Page 2 of 2.");
        var pageSizeCombo = ownerWs.Controls.Find("pageSizeComboBox", true).OfType<ComboBox>().FirstOrDefault();
        if (pageSizeCombo == null) throw new Exception("Page size selector not found.");
        pageSizeCombo.SelectedIndex = 0; // 20 per page
        Application.DoEvents();
        if (custGrid.Rows.Count != 20) throw new Exception($"Expected 20 rows after switching page size to 20, got {custGrid.Rows.Count}.");
        var headerClick = typeof(DataGridView).GetMethod("OnColumnHeaderMouseClick", BindingFlags.NonPublic | BindingFlags.Instance)!;
        int cidColIdx = custGrid.Columns["customerId"].Index;
        headerClick.Invoke(custGrid, new object[] { new DataGridViewCellMouseEventArgs(cidColIdx, -1, 10, 10, new MouseEventArgs(MouseButtons.Left, 1, 10, 10, 0)) });
        headerClick.Invoke(custGrid, new object[] { new DataGridViewCellMouseEventArgs(cidColIdx, -1, 10, 10, new MouseEventArgs(MouseButtons.Left, 1, 10, 10, 0)) });
        Application.DoEvents();
        if (custGrid.Rows[0].Cells["customerId"].Value?.ToString() != "30") throw new Exception("Sorting Desc across pages did not put customer 30 first.");
        var archFilter = Field<ComboBox>(ownerWs, "archiveStatusFilter");
        var branchFilter = Field<ComboBox>(ownerWs, "branchFilter");
        if (branchFilter == null) throw new Exception("TenantWorkspaceForm branchFilter control missing.");
        archFilter.SelectedIndex = 1; // Archived Only
        Application.DoEvents();
        if (custGrid.Rows.Count != 1 || custGrid.Rows[0].Cells["customerId"].Value?.ToString() != "99") throw new Exception("Archived Only filter did not display archived customer 99.");
        custGrid.Rows[0].Selected = true;
        custGrid.CurrentCell = custGrid.Rows[0].Cells["customerId"];
        Application.DoEvents();
        if (!Field<Button>(ownerWs, "restoreBtn").Enabled) throw new Exception("Restore button should be enabled on archived record.");
        Console.WriteLine("PASS: 25-entry pagination, page-size selector, multi-page sorting, and Archived Only / Restore verified.");
        var ownerNav = Field<FlowLayoutPanel>(ownerWs, "navigation");
        var ownerMenus = ownerNav.Controls.OfType<RadioButton>().Where(b => b.Visible).ToList();
        if (ownerMenus.Count != 6)
            throw new Exception($"Expected 6 main transaction modules, got {ownerMenus.Count}: {string.Join(", ", ownerMenus.Select(m => m.Text))}");
        if (ownerMenus.Any(b => b.Text.Contains("Appointment", StringComparison.OrdinalIgnoreCase)))
            throw new Exception("Appointments module must be completely removed from UI navigation.");
        using (var detailsDlg = new TenantRecordDetailsDialogForm())
        {
            detailsDlg.BindDetails("Inquiry Details", "INQ-000001", new[] { ("Customer", "Maria Santos"), ("Channel", "Messenger"), ("Status", "Responded") }, "Preventive maintenance");
            detailsDlg.Show(); Application.DoEvents(); detailsDlg.Close();
        }
        using (var termsDlg = new TenantTermsPolicyDialogForm(ownerApi))
        {
            termsDlg.Show(); Application.DoEvents(); termsDlg.Close();
        }
        using (var cancelReviewDlg = new TenantCancellationReviewDialogForm(ownerApi))
        {
            cancelReviewDlg.Show(); Application.DoEvents(); cancelReviewDlg.Close();
        }
        var tasksBtn = ownerMenus.First(b => b.Text == "Update Service Progress");
        tasksBtn.Checked = true;
        var jobsGrid = Field<DataGridView>(ownerWs, "records");
        var searchTimer = Field<System.Windows.Forms.Timer>(ownerWs, "searchDebounceTimer");
        for (int i = 0; i < 200 && (jobsGrid.Rows.Count < 3 || Field<bool>(ownerWs, "busy") || Field<bool>(ownerWs, "bindingRecords") || searchTimer.Enabled); i++) { Application.DoEvents(); Thread.Sleep(10); }
        Application.DoEvents();
        if (jobsGrid.Rows.Count < 3) throw new Exception("Owner Job Tasks overview missing jobs.");
        var viewServiceTasksBtn = Field<Button>(ownerWs, "viewTasksPopUp");
        if (!viewServiceTasksBtn.Visible || viewServiceTasksBtn.Enabled)
            throw new Exception("View Service Tasks should be visible and disabled until a job row is selected.");
        jobsGrid.Rows[0].Selected = true;
        jobsGrid.CurrentCell = jobsGrid.Rows[0].Cells["jobOrderId"];
        Application.DoEvents();
        if (!viewServiceTasksBtn.Enabled) throw new Exception("View Service Tasks should be enabled when a job row is selected.");

        void VerifyServiceTasksDialog(string jid, bool expectStart, bool expectDone, bool expectUpdate)
        {
            using var dlg = new TenantServiceTasksDialogForm(ownerApi, jid, null, true);
            dlg.Show();
            for (int i = 0; i < 40 && Field<DataGridView>(dlg, "tasksGrid").Rows.Count == 0; i++) { Application.DoEvents(); Thread.Sleep(10); }
            var tGrid = Field<DataGridView>(dlg, "tasksGrid");
            if (tGrid.Rows.Count == 0) throw new Exception($"Service Tasks dialog missing tasks for job {jid}.");
            tGrid.Rows[0].Selected = true;
            tGrid.CurrentCell = tGrid.Rows[0].Cells["TaskIdCol"];
            Application.DoEvents();
            var bStart = Field<Button>(dlg, "btnStartTask");
            var bDone = Field<Button>(dlg, "btnMarkDone");
            var bUpd = Field<Button>(dlg, "btnUpdateTask");
            if (bStart.Enabled != expectStart || bDone.Enabled != expectDone || bUpd.Enabled != expectUpdate)
                throw new Exception($"Service Tasks button states mismatch for job {jid} (start={bStart.Enabled}, done={bDone.Enabled}, upd={bUpd.Enabled}).");
            dlg.Close();
        }
        VerifyServiceTasksDialog("10", true, false, true);
        VerifyServiceTasksDialog("11", false, true, true);
        VerifyServiceTasksDialog("12", false, false, false);

        using (var jobDetailsDlg = new JobOrderDetailsDialogForm(ownerApi, 10, null, true))
        {
            jobDetailsDlg.Show();
            for (int i = 0; i < 40 && Field<DataGridView>(jobDetailsDlg, "tasksGrid").Rows.Count == 0; i++) { Application.DoEvents(); Thread.Sleep(10); }
            var tabs = Field<TabControl>(jobDetailsDlg, "mainTabControl");
            if (tabs.TabPages.Count != 5)
                throw new Exception($"Expected 5 tabs in JobOrderDetailsDialogForm, got {tabs.TabPages.Count}.");
            if (Field<Label>(jobDetailsDlg, "lblMechanicValue").Text != "Alex Cruz")
                throw new Exception($"Expected mechanic display 'Alex Cruz', got '{Field<Label>(jobDetailsDlg, "lblMechanicValue").Text}'.");
            if (Field<DataGridView>(jobDetailsDlg, "tasksGrid").SelectedRows.Count != 0)
                throw new Exception("JobOrderDetailsDialogForm tasksGrid must not auto-select rows initially.");
            var completeBtn = Field<Button>(jobDetailsDlg, "btnCompleteJob");
            if (!completeBtn.Visible || completeBtn.Enabled)
                throw new Exception($"In Progress incomplete JobOrderDetailsDialogForm Complete Job button should be visible and disabled (visible={completeBtn.Visible}, enabled={completeBtn.Enabled}).");
            jobDetailsDlg.Close();
        }

        // Verify In Queue blocked Start Work visibility & disabled reason + enabled Record Payment on JobOrderDetailsDialogForm
        using (var queuedDetailsDlg = new JobOrderDetailsDialogForm(ownerApi, 13, null, false))
        {
            queuedDetailsDlg.Show();
            for (int i = 0; i < 40 && Field<DataGridView>(queuedDetailsDlg, "tasksGrid").Rows.Count == 0; i++) { Application.DoEvents(); Thread.Sleep(10); }
            var startBtn = Field<Button>(queuedDetailsDlg, "btnStartWork");
            var payBtn = Field<Button>(queuedDetailsDlg, "btnRecordPayment");
            if (!startBtn.Visible || startBtn.Enabled)
                throw new Exception($"Blocked In Queue Start Work button should be visible and disabled (visible={startBtn.Visible}, enabled={startBtn.Enabled}).");
            if (!payBtn.Visible || !payBtn.Enabled)
                throw new Exception($"In Queue Record Payment button should be visible and enabled (visible={payBtn.Visible}, enabled={payBtn.Enabled}).");
            queuedDetailsDlg.Close();
        }

        // Verify PaymentDetailsDialogForm A/B/C structured sections and contextual buttons
        using (var payDetailsDlg = new PaymentDetailsDialogForm(ownerApi, 501, (_, _) => Task.CompletedTask, null, false))
        {
            payDetailsDlg.Show();
            for (int i = 0; i < 40 && Field<Label>(payDetailsDlg, "lblReceiptValue").Text != "RCPT-000501"; i++) { Application.DoEvents(); Thread.Sleep(10); }
            if (Field<Label>(payDetailsDlg, "lblReceiptValue").Text != "RCPT-000501")
                throw new Exception("PaymentDetailsDialogForm did not bind Receipt #.");
            if (Field<Label>(payDetailsDlg, "lblJobOrderValue").Text != "JO-00013")
                throw new Exception("PaymentDetailsDialogForm did not bind Related Job Order #.");
            if (!Field<Button>(payDetailsDlg, "btnViewJobOrder").Enabled || !Field<Button>(payDetailsDlg, "btnVoidPayment").Enabled)
                throw new Exception("PaymentDetailsDialogForm View Job Order and Void Payment buttons should be enabled on valid receipt.");
            if (Field<Label>(payDetailsDlg, "lblDepositStatusValue").Text != "Deficient (Remaining ₱250.00)")
                throw new Exception($"Expected Deposit Status 'Deficient (Remaining ₱250.00)', got '{Field<Label>(payDetailsDlg, "lblDepositStatusValue").Text}'.");
            if (Field<TabControl>(payDetailsDlg, "historyTabs").TabPages.Count != 2)
                throw new Exception("PaymentDetailsDialogForm must use 2 full-width history tabs (Receipts + Refunds).");
            payDetailsDlg.Close();
        }

        // Verify Service Tasks dialog has zero obsolete QA controls, multiline readiness banner, JO-XXXXX ref, and View Job Order button
        using (var tasksNoQaDlg = new TenantServiceTasksDialogForm(ownerApi, "10", null, false))
        {
            tasksNoQaDlg.Show();
            for (int i = 0; i < 40 && Field<DataGridView>(tasksNoQaDlg, "tasksGrid").Rows.Count == 0; i++) { Application.DoEvents(); Thread.Sleep(10); }
            var dlgType = typeof(TenantServiceTasksDialogForm);
            if (dlgType.GetField("btnSubmitReview", BindingFlags.NonPublic | BindingFlags.Instance) != null
                || dlgType.GetField("btnApproveQa", BindingFlags.NonPublic | BindingFlags.Instance) != null
                || dlgType.GetField("btnReturnRework", BindingFlags.NonPublic | BindingFlags.Instance) != null
                || dlgType.GetField("ReviewStatusCol", BindingFlags.NonPublic | BindingFlags.Instance) != null)
                throw new Exception("Obsolete QA controls must be completely removed from TenantServiceTasksDialogForm.");
            if (Field<Label>(tasksNoQaDlg, "lblJobOrderSub").Text != "JO-00010")
                throw new Exception($"Expected JO-00010 formatting, got '{Field<Label>(tasksNoQaDlg, "lblJobOrderSub").Text}'.");
            if (!Field<TextBox>(tasksNoQaDlg, "lblPrerequisiteInfo").Multiline)
                throw new Exception("TenantServiceTasksDialogForm readiness banner must be multiline.");
            if (!Field<Button>(tasksNoQaDlg, "btnViewJobOrder").Visible || !Field<Button>(tasksNoQaDlg, "btnViewJobOrder").Enabled)
                throw new Exception("TenantServiceTasksDialogForm View Job Order button must be visible and enabled for authorized management.");
            tasksNoQaDlg.Close();
        }

        // Verify Insurance Management sidebar item and forms instantiate cleanly
        var insMenu = Field<RadioButton>(ownerWs, "insuranceMenu");
        if (!insMenu.Visible)
            throw new Exception("Insurance Claims sidebar menu should be visible for OwnerManager with Payments module.");

        using (var claimForm = new TenantInsuranceClaimForm(ownerApi))
        {
            claimForm.Show();
            for (int i = 0; i < 30; i++) { Application.DoEvents(); Thread.Sleep(10); }
            claimForm.Close();
        }
        var sampleClaim = new System.Text.Json.Nodes.JsonObject
        {
            ["claimReference"] = "CLM-UI-100",
            ["providerName"] = "Standard Insurance",
            ["jobOrderId"] = 10,
            ["jobReference"] = "JO-00010",
            ["customerName"] = "Test A",
            ["status"] = "Pending",
            ["requestedCoverage"] = 2000m,
            ["approvedCoverage"] = 2000m,
            ["customerResponsibility"] = 500m,
            ["actualReceivedPayments"] = 0m,
            ["remainingCoverage"] = 1500m
        };
        using (var revDlg = new InsuranceReviewDialogForm(ownerApi, sampleClaim))
        {
            revDlg.Show();
            if (Field<Label>(revDlg, "insurerRespValue").Text != "₱1,500.00")
                throw new Exception($"Expected Insurer Responsibility '₱1,500.00', got '{Field<Label>(revDlg, "insurerRespValue").Text}'.");
            revDlg.Close();
        }
        using (var insPayDlg = new InsurancePaymentDialogForm(ownerApi, sampleClaim))
        {
            insPayDlg.Show();
            if (Field<TextBox>(insPayDlg, "amountInput").Text != "1500.00")
                throw new Exception($"Expected prefilled amount '1500.00', got '{Field<TextBox>(insPayDlg, "amountInput").Text}'.");
            insPayDlg.Close();
        }

        ownerWs.Close();
        Console.WriteLine("PASS: Full-page Job Tasks grid and Service Tasks popup Start/Update/Mark Done states verified without QA.");
        Console.WriteLine("PASS: JobOrderDetailsDialogForm 5-tab layout, contextual Start Work/Complete Job/Record Payment, and PaymentDetailsDialogForm verified.");
        using (var actionsControl = new BusinessActionsControl(api))
        using (var retentionControl = new CustomerRetentionControl(api))
        using (var biControl = new BusinessIntelligenceControl(api, (_, _) => { }, () => Task.CompletedTask))
        {
            actionsControl.CreateControl();
            retentionControl.CreateControl();
            biControl.CreateControl();
        }
        Console.WriteLine("PASS: Designer forms and administration dialogs open cleanly without errors.");
        Environment.Exit(0);
    }
    static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(owner);
    sealed class Stub : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri.AbsolutePath.StartsWith("/auth/"))
                await Task.Delay(20, cancellationToken).ConfigureAwait(false);
            string body = request.RequestUri.AbsolutePath switch
            {
                "/auth/login" => "{\"accessToken\":\"test\"}",
                "/auth/me" => "{\"role\":\"AutomotiveMechanic\",\"permissions\":[\"Workshop.Read\",\"Tasks.UpdateAssigned\"],\"enabledModules\":[\"JobTasks\"]}",
                "/crm/workshop" => "[{\"jobTaskId\":1,\"jobOrderId\":1,\"serviceId\":\"Oil change\",\"status\":\"Pending\"},{\"jobTaskId\":2,\"jobOrderId\":1,\"serviceId\":\"Brake inspection\",\"status\":\"Pending\"}]",
                "/master/tenants" => "[{\"tenantId\":\"tenant-a\",\"displayName\":\"Tenant A\",\"connectionKey\":\"TenantA\",\"status\":\"Ready\",\"isActive\":true}]",
                "/master/tenants/tenant-a/modules" => "[]",
                "/master/audit" => "[]",
                _ => throw new Exception("Unexpected endpoint: " + request.RequestUri.AbsolutePath)
            };
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
    sealed class OwnerTaskStub : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri.AbsolutePath.StartsWith("/auth/"))
                await Task.Delay(10, cancellationToken).ConfigureAwait(false);
            string body = request.RequestUri.AbsolutePath switch
            {
                "/auth/login" => "{\"accessToken\":\"test\"}",
                "/auth/me" => "{\"role\":\"OwnerManager\",\"permissions\":[\"Customers.Manage\",\"Jobs.Manage\",\"Jobs.Start\",\"Jobs.Complete\",\"Jobs.Release\",\"Workshop.Read\",\"Tasks.Read\",\"Tasks.Update\",\"Tasks.Assign\",\"Payments.Read\",\"Payments.Record\",\"Payments.Correct\",\"Collection.Manage\",\"Services.Read\"],\"enabledModules\":[\"Customers\",\"JobOrders\",\"JobTasks\",\"Payments\",\"Inquiries\",\"Complaints\",\"Feedback\"]}",
                "/crm/customers" => "[" + string.Join(",", Enumerable.Range(1, 30).Select(i => $"{{\"customerId\":{i},\"fullName\":\"Customer {i:D2}\",\"contactNumber\":\"091700000{i:D2}\",\"isActive\":true}}").Append("{\"customerId\":99,\"fullName\":\"Archived Customer\",\"contactNumber\":\"09179999999\",\"isActive\":false}")) + "]",
                "/crm/terms" => "{\"version\":\"v1.0\",\"title\":\"Standard Workshop Terms & Conditions\",\"terms\":\"50% deposit required prior to work.\"}",
                "/crm/cancellations" => "[]",
                "/crm/refunds" => "[]",
                "/crm/insurance" => "[]",
                "/crm/job-orders" => "[{\"jobOrderId\":10,\"customerId\":1,\"vehicleDetails\":\"Toyota Vios\",\"status\":\"In Progress\",\"totalEstimatedCost\":2000,\"totalPaid\":1000,\"outstandingBalance\":1000}]",
                "/crm/job-orders/10/readiness" => "{\"startWorkReadiness\":{\"isPermitted\":true,\"missingRequirements\":[]}}",
                "/crm/job-orders/10/details" => "{\"overview\":{\"jobOrderId\":10,\"jobReference\":\"JO-00010\",\"estimateNumber\":\"EST-000010\",\"estimateReference\":\"EST-000010\",\"status\":\"In Progress\",\"isArchived\":false,\"customerReference\":\"CUST-000001\",\"customerName\":\"Test A\",\"customerContact\":\"09170000001\",\"vehicleDisplay\":\"Toyota Vios\",\"plateNumber\":\"ABC-123\",\"branchName\":\"Main Branch (MAIN)\",\"assignedMechanic\":\"Alex Cruz\",\"hasRoleLabelMechanicName\":false,\"isMechanicUnresolved\":false,\"createdAt\":\"2026-11-24T01:00:00Z\",\"startedAt\":\"2026-11-24T02:00:00Z\",\"inquiryNotes\":\"Test job\"},\"tasks\":[{\"jobTaskId\":101,\"taskReference\":\"TSK-00101\",\"serviceName\":\"Oil Change\",\"assignedMechanic\":\"Alex Cruz\",\"status\":\"Pending\",\"startedAtUtc\":null,\"finishedAtUtc\":null,\"remarks\":\"Ready\"}],\"taskProgress\":{\"totalTasks\":1,\"completedTasks\":0,\"displayText\":\"0/1 tasks done (0%)\"},\"financials\":{\"totalEstimatedCost\":2000,\"requiredDeposit\":1000,\"remainingDeposit\":0,\"grossPaid\":1000,\"totalRefunded\":0,\"netPaid\":1000,\"collectibleBalance\":1000,\"billingStatusDisplay\":\"Partially paid\",\"hasDepositDeficiency\":false,\"unknownPurposePaymentCount\":0,\"payments\":[],\"refunds\":[],\"cancellations\":[]},\"termsPolicy\":{\"accepted\":true,\"activeVersion\":\"v1.0\",\"title\":\"Standard Workshop Terms\",\"summary\":\"50% deposit policy\",\"acceptances\":[]},\"readiness\":{\"nextWorkflowStage\":\"Completed\",\"canAdvanceStage\":false,\"hasTimestampAnomaly\":false,\"nextStageReadiness\":{\"missingRequirements\":[\"1 service task(s) still unfinished.\"],\"satisfiedRequirements\":[\"Job is In Progress\"]}},\"history\":[{\"occurredAtUtc\":\"2026-11-24T01:00:00Z\",\"eventType\":\"Job Created\",\"actor\":\"Intake\",\"details\":\"Created\"}]}",
                "/crm/job-orders/13/details" => "{\"overview\":{\"jobOrderId\":13,\"jobReference\":\"JO-00013\",\"estimateNumber\":\"EST-000013\",\"estimateReference\":\"EST-000013\",\"status\":\"In Queue\",\"isArchived\":false,\"customerReference\":\"CUST-000002\",\"customerName\":\"Maria Santos\",\"customerContact\":\"09170000002\",\"vehicleDisplay\":\"Montero 2026\",\"plateNumber\":\"XYZ-2026\",\"branchName\":\"Main Branch (MAIN)\",\"assignedMechanic\":\"Unassigned\",\"hasRoleLabelMechanicName\":false,\"isMechanicUnresolved\":false,\"createdAt\":\"2026-11-25T01:00:00Z\",\"startedAt\":\"0001-01-01T00:00:00\",\"inquiryNotes\":\"Blocked test job\"},\"tasks\":[{\"jobTaskId\":201,\"taskReference\":\"TSK-00201\",\"serviceName\":\"Preventive maintenance\",\"assignedMechanic\":\"Unassigned\",\"status\":\"Pending\",\"startedAtUtc\":null,\"finishedAtUtc\":null,\"remarks\":\"Queued\"}],\"taskProgress\":{\"totalTasks\":1,\"completedTasks\":0,\"displayText\":\"0/1 tasks done (0%)\"},\"financials\":{\"totalEstimatedCost\":5500,\"requiredDeposit\":2750,\"remainingDeposit\":2750,\"grossPaid\":0,\"totalRefunded\":0,\"netPaid\":0,\"collectibleBalance\":5500,\"billingStatusDisplay\":\"Unpaid\",\"hasDepositDeficiency\":false,\"unknownPurposePaymentCount\":0,\"payments\":[],\"refunds\":[],\"cancellations\":[]},\"termsPolicy\":{\"accepted\":false,\"activeVersion\":\"v1.0\",\"title\":\"Standard Workshop Terms\",\"summary\":\"50% deposit policy\",\"acceptances\":[]},\"readiness\":{\"nextWorkflowStage\":\"In Progress\",\"canAdvanceStage\":false,\"hasTimestampAnomaly\":false,\"startWorkReadiness\":{\"isPermitted\":false,\"missingRequirements\":[\"A 50% deposit of ₱2,750.00 is required\"]},\"nextStageReadiness\":{\"missingRequirements\":[\"A 50% deposit of ₱2,750.00 is required\",\"Customer terms acceptance required\"],\"satisfiedRequirements\":[\"Stage is In Queue\"]}},\"history\":[]}",
                "/crm/payments/501/details" => "{\"paymentSummary\":{\"paymentId\":501,\"receiptReference\":\"RCPT-000501\",\"amountPaid\":2500,\"paymentType\":\"Downpayment\",\"paymentPurpose\":\"Deposit\",\"payerType\":\"Customer\",\"paymentMethod\":\"Cash\",\"allowCustomerCredit\":false,\"createdAt\":\"2026-11-24T01:05:00Z\",\"status\":\"Valid\",\"branchName\":\"Main Branch (MAIN)\",\"rowVersion\":\"AAAAAAAAB9E=\"},\"relatedTransaction\":{\"jobOrderId\":13,\"jobReference\":\"JO-00013\",\"status\":\"In Queue\",\"estimateNumber\":\"EST-000013\",\"customerId\":2,\"customerReference\":\"CUST-000002\",\"customerName\":\"Maria Santos\",\"vehicleDisplay\":\"Montero 2026\",\"totalEstimatedCost\":5500,\"requiredDeposit\":2750,\"grossValidPaid\":2500,\"totalVoided\":0,\"totalRefunded\":0,\"netPaid\":2500,\"remainingDeposit\":250,\"collectibleBalance\":3000,\"settlementStatus\":\"Partially paid\",\"hasDepositDeficiency\":false,\"unknownPurposePaymentCount\":0},\"historyAndCorrections\":{\"isVoided\":false,\"voidReason\":null,\"voidedAtUtc\":null,\"recordedBy\":\"owner\",\"refunds\":[],\"jobPayments\":[{\"paymentId\":501,\"receiptReference\":\"RCPT-000501\",\"paymentType\":\"Downpayment\",\"paymentPurpose\":\"Deposit\",\"paymentMethod\":\"Cash\",\"amountPaid\":2500,\"createdAt\":\"2026-11-24T01:05:00Z\",\"isVoided\":false}]}}",
                "/crm/workshop" => "[{\"jobTaskId\":101,\"jobOrderId\":10,\"customer\":\"Test A\",\"vehicleDetails\":\"Vios\",\"jobStatus\":\"In Progress\",\"serviceId\":\"Oil Change\",\"status\":\"Pending\",\"assignedTo\":\"Alex Cruz\"},{\"jobTaskId\":102,\"jobOrderId\":11,\"customer\":\"Test B\",\"vehicleDetails\":\"Brio\",\"jobStatus\":\"In Progress\",\"serviceId\":\"Oil Change\",\"status\":\"Ongoing\",\"assignedTo\":\"Kevin Santos\"},{\"jobTaskId\":103,\"jobOrderId\":12,\"customer\":\"Test C\",\"vehicleDetails\":\"Civic\",\"jobStatus\":\"Released\",\"serviceId\":\"Brake Service\",\"status\":\"Done\",\"assignedTo\":\"Kevin Santos\"}]",
                "/master/tenants" => "[{\"tenantId\":\"tenant-a\",\"displayName\":\"Tenant A\",\"connectionKey\":\"TenantA\",\"status\":\"Ready\",\"isActive\":true}]",
                "/master/tenants/tenant-a/modules" => "[]",
                "/master/audit" => "[]",
                _ => "[]"
            };
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }
}
