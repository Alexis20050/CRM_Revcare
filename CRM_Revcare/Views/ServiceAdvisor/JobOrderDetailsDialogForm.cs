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

internal sealed partial class JobOrderDetailsDialogForm : Form
{
    private readonly TenantApiClient? api;
    private readonly int jobOrderId;
    private readonly Func<int, Task>? openWorkOrderAction;
    private readonly Func<int, bool, Task>? openReceiptAction;
    private readonly bool hideQaColumns;
    private readonly List<int> listedPaymentIds = new();

    private JsonObject? currentOverview;
    private JsonObject? currentFinancials;
    private JsonObject? currentReadiness;
    private JsonObject? currentTerms;
    private bool busy;

    public bool HasChanges { get; private set; }

    public JobOrderDetailsDialogForm()
    {
        InitializeComponent();
    }

    public JobOrderDetailsDialogForm(
        TenantApiClient api,
        int jobOrderId,
        Func<int, Task>? openWorkOrderAction = null,
        bool hideQaColumns = true,
        Func<int, bool, Task>? openReceiptAction = null)
    {
        this.api = api ?? throw new ArgumentNullException(nameof(api));
        this.jobOrderId = jobOrderId;
        this.openWorkOrderAction = openWorkOrderAction;
        this.hideQaColumns = hideQaColumns;
        this.openReceiptAction = openReceiptAction;

        InitializeComponent();

        RevCareTheme.StyleEnterpriseGrid(tasksGrid);
        RevCareTheme.StyleEnterpriseGrid(paymentsGrid);
        RevCareTheme.StyleEnterpriseGrid(refundsGrid);
        RevCareTheme.StyleEnterpriseGrid(termsAcceptancesGrid);
        RevCareTheme.StyleEnterpriseGrid(historyGrid);

        GridRowNumbering.Enable(tasksGrid);
        GridRowNumbering.Enable(paymentsGrid);
        GridRowNumbering.Enable(refundsGrid);
        GridRowNumbering.Enable(termsAcceptancesGrid);
        GridRowNumbering.Enable(historyGrid);

        RevCareTheme.StyleSuccessButton(btnRecordPayment);
        RevCareTheme.StyleSecondaryButton(btnAssignMechanic);
        RevCareTheme.StyleSecondaryButton(btnAcceptTerms);
        RevCareTheme.StylePrimaryButton(btnStartWork);
        RevCareTheme.StylePrimaryButton(btnCompleteJob);
        RevCareTheme.StyleSuccessButton(btnReleaseVehicle);
        RevCareTheme.StyleSecondaryButton(btnViewServiceTasks);
        RevCareTheme.StyleSecondaryButton(btnWorkOrderCopy);
        RevCareTheme.StyleSecondaryButton(btnRefreshDetails);
        RevCareTheme.StyleSecondaryButton(btnClose);

        btnViewServiceTasks.Visible = api.HasModule("JobTasks") && api.Has("Workshop.Read");
        btnWorkOrderCopy.Visible = openWorkOrderAction != null;

        void PreventInitialSelection(DataGridView grid)
        {
            grid.DataBindingComplete += (_, _) =>
            {
                grid.CurrentCell = null;
                grid.ClearSelection();
            };
        }

        PreventInitialSelection(tasksGrid);
        PreventInitialSelection(paymentsGrid);
        PreventInitialSelection(refundsGrid);
        PreventInitialSelection(termsAcceptancesGrid);
        PreventInitialSelection(historyGrid);

        paymentsGrid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex >= 0 && e.RowIndex < listedPaymentIds.Count)
                await OpenPaymentDetailsAsync(listedPaymentIds[e.RowIndex]);
        };

        btnRecordPayment.Click += async (_, _) => await RecordPaymentAsync();
        btnApplyPromo.Click += async (_, _) => await ApplyPromoCodeAsync();
        btnAssignMechanic.Click += async (_, _) => await AssignMechanicAsync();
        btnAcceptTerms.Click += async (_, _) => await AcceptTermsAsync();
        btnStartWork.Click += async (_, _) => await AdvanceJobStatusAsync(
            "In Progress",
            "Start Work",
            "All Start Work requirements are satisfied. Transition this Job Order to 'In Progress' and record the workshop start time?");
        btnCompleteJob.Click += async (_, _) => await AdvanceJobStatusAsync(
            "Completed",
            "Complete Job",
            "All required service tasks are completed. Mark this Job Order as Completed?");
        btnReleaseVehicle.Click += async (_, _) => await AdvanceJobStatusAsync(
            "Released",
            "Release Vehicle",
            "Balance is fully settled. Release this vehicle to the customer?");
        btnViewServiceTasks.Click += async (_, _) => await OpenServiceTasksAsync();
        btnWorkOrderCopy.Click += async (_, _) =>
        {
            if (openWorkOrderAction != null && !busy)
                await openWorkOrderAction(jobOrderId);
        };
        btnRefreshDetails.Click += async (_, _) => await LoadDetailsAsync();
        btnClose.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };

        Shown += async (_, _) => await LoadDetailsAsync();
    }

    private void UpdateActionButtons()
    {
        if (api == null) return;
        string status = currentOverview?["status"]?.ToString() ?? "In Queue";
        bool archived = currentOverview?["isArchived"]?.GetValue<bool>() ?? false;
        bool hasPendingCancel = currentReadiness?["hasPendingCancellation"]?.GetValue<bool>() ?? false;
        bool termsAccepted = currentTerms?["accepted"]?.GetValue<bool>() ?? false;
        bool canAdvance = currentReadiness?["canAdvanceStage"]?.GetValue<bool>() ?? false;
        string? nextStage = currentReadiness?["nextWorkflowStage"]?.ToString();

        decimal? estTotal = currentFinancials?["totalEstimatedCost"]?.GetValue<decimal>();
        decimal? collectible = currentFinancials?["collectibleBalance"]?.GetValue<decimal>();
        decimal remDeposit = currentFinancials?["remainingDeposit"]?.GetValue<decimal>() ?? 0m;

        bool canRecordPayment = api.Has("Payments.Record") && status is not ("Cancelled" or "Released") && !archived;
        btnRecordPayment.Visible = canRecordPayment;
        btnApplyPromo.Visible = canRecordPayment && api.HasModule("CustomerRetention");
        btnApplyPromo.Enabled = !busy && btnApplyPromo.Visible && !hasPendingCancel;
        RevCareTheme.StyleSecondaryButton(btnApplyPromo);
        bool hasCollectibleDebt = estTotal == null || estTotal <= 0m || collectible == null || collectible > 0m || remDeposit > 0m;
        btnRecordPayment.Enabled = !busy && canRecordPayment && !hasPendingCancel && hasCollectibleDebt;
        toolTip.SetToolTip(btnRecordPayment, btnRecordPayment.Enabled
            ? "Record a downpayment or settlement directly against this Job Order"
            : (hasPendingCancel ? "Disabled while cancellation request is pending review." : "Job balance is already settled."));

        bool canAssign = api.Has("Tasks.Assign") && status is not ("Completed" or "Released" or "Cancelled") && !archived;
        btnAssignMechanic.Visible = canAssign;
        btnAssignMechanic.Enabled = !busy && canAssign && !hasPendingCancel;

        bool canTerms = api.Has("Jobs.Manage") && !termsAccepted && status is not ("Cancelled" or "Released") && !archived;
        btnAcceptTerms.Visible = canTerms;
        btnAcceptTerms.Enabled = !busy && canTerms && !hasPendingCancel;

        bool showStartWork = status == "In Queue" && api.Has("Jobs.Start") && !archived;
        btnStartWork.Visible = showStartWork;
        btnStartWork.Enabled = !busy && showStartWork && nextStage == "In Progress" && canAdvance;
        SetTransitionTooltip(btnStartWork, showStartWork, canAdvance, "startWorkReadiness",
            "All start work requirements are satisfied. Click to move job to In Progress.",
            "Start Work blocked: ",
            "Start Work is currently blocked. Review Workflow Readiness requirements above.");

        bool showCompleteJob = status == "In Progress" && api.Has("Jobs.Complete") && !archived;
        btnCompleteJob.Visible = showCompleteJob;
        btnCompleteJob.Enabled = !busy && showCompleteJob && nextStage == "Completed" && canAdvance;
        SetTransitionTooltip(btnCompleteJob, showCompleteJob, canAdvance, "completeJobReadiness",
            "All required service tasks are completed. Click to mark this Job Order Completed.",
            "Complete Job blocked: ",
            "Finish all active service tasks before completing this Job Order.");

        bool showReleaseVehicle = status == "Completed" && api.Has("Jobs.Release") && !archived;
        btnReleaseVehicle.Visible = showReleaseVehicle;
        btnReleaseVehicle.Enabled = !busy && showReleaseVehicle && nextStage == "Released" && canAdvance;
        SetTransitionTooltip(btnReleaseVehicle, showReleaseVehicle, canAdvance, "releaseVehicleReadiness",
            "Balance is settled. Click to release vehicle to the customer.",
            "Release Vehicle blocked: ",
            "Full financial settlement is required before releasing this vehicle.");

        btnViewServiceTasks.Enabled = !busy && btnViewServiceTasks.Visible;
        btnWorkOrderCopy.Enabled = !busy && openWorkOrderAction != null;
        btnRefreshDetails.Enabled = !busy;
        btnClose.Enabled = true;
    }

    private void SetTransitionTooltip(Button btn, bool visible, bool canAdvance, string readinessKey, string readyText, string blockedPrefix, string fallbackBlocked)
    {
        if (!visible) return;
        if (canAdvance)
        {
            toolTip.SetToolTip(btn, readyText);
        }
        else if (currentReadiness?[readinessKey]?["missingRequirements"] is JsonArray missing && missing.Count > 0)
        {
            toolTip.SetToolTip(btn, blockedPrefix + string.Join(" | ", missing.Select(m => m?.ToString()).Where(s => !string.IsNullOrWhiteSpace(s))));
        }
        else
        {
            toolTip.SetToolTip(btn, fallbackBlocked);
        }
    }

    internal async Task LoadDetailsAsync()
    {
        if (api == null || busy) return;
        busy = true;
        UpdateActionButtons();
        try
        {
            var root = await api.Send("GET", $"crm/job-orders/{jobOrderId}/details") as JsonObject;
            if (root == null) return;

            var ov = root["overview"] as JsonObject ?? new JsonObject();
            var readiness = root["readiness"] as JsonObject ?? new JsonObject();
            var fin = root["financials"] as JsonObject ?? new JsonObject();
            var terms = root["termsPolicy"] as JsonObject ?? new JsonObject();
            var taskProgress = root["taskProgress"] as JsonObject ?? new JsonObject();

            currentOverview = ov;
            currentFinancials = fin;
            currentReadiness = readiness;
            currentTerms = terms;

            string jobRef = ov["jobReference"]?.ToString() ?? $"JO-{jobOrderId:D5}";
            string estRef = ov["estimateNumber"]?.ToString() ?? ov["estimateReference"]?.ToString() ?? "";
            string status = ov["status"]?.ToString() ?? "In Queue";
            bool archived = ov["isArchived"]?.GetValue<bool>() ?? false;

            Text = $"RevCare Auto Hub CRM — Job Order {jobRef}";
            lblTitle.Text = $"Job Order {jobRef}" + (archived ? "  [Archived]" : "");
            lblSubtitle.Text = $"{ov["customerName"]?.ToString() ?? "Customer"}  •  {ov["vehicleDisplay"]?.ToString() ?? "Vehicle missing"}  •  {estRef}";
            lblHeaderStatus.Text = status;
            lblHeaderStatus.ForeColor = status switch
            {
                "Completed" or "Released" => Color.FromArgb(134, 239, 172),
                "Cancelled" => Color.FromArgb(252, 165, 165),
                "In Progress" => Color.FromArgb(147, 197, 253),
                _ => Color.FromArgb(253, 224, 71)
            };

            // Warnings banner (honest historical / staff integrity notes)
            var warnings = new List<string>();
            if (readiness["hasTimestampAnomaly"]?.GetValue<bool>() == true)
            {
                string? msg = readiness["timestampAnomalyMessage"]?.ToString();
                if (!string.IsNullOrWhiteSpace(msg)) warnings.Add(msg);
            }
            if (ov["hasRoleLabelMechanicName"]?.GetValue<bool>() == true)
            {
                warnings.Add($"Staff account display name is currently a role title ('{ov["assignedMechanic"]}'). Configure an employee name in Staff Management.");
            }
            if (ov["isMechanicUnresolved"]?.GetValue<bool>() == true)
            {
                warnings.Add($"Historical mechanic identifier '{ov["assignedMechanicUserId"]}' is not present in the active tenant directory.");
            }
            if (fin["hasDepositDeficiency"]?.GetValue<bool>() == true)
            {
                warnings.Add("Deposit deficiency: Valid net collections are below the required 50% deposit after voids or refunds.");
            }
            if ((fin["unknownPurposePaymentCount"]?.GetValue<int>() ?? 0) > 0)
            {
                warnings.Add("Historical payment purpose on at least one receipt is Unknown and preserved verbatim.");
            }
            if (warnings.Count > 0)
            {
                warningBannerPanel.Visible = true;
                lblWarningBanner.Text = "ⓘ  " + string.Join("   |   ", warnings);
            }
            else
            {
                warningBannerPanel.Visible = false;
            }

            // Overview — Customer & Vehicle (single unified Vehicle field, no VehicleDetails/VehicleDisplay duplication)
            lblCustomerValue.Text = $"{ov["customerName"]?.ToString() ?? "Not recorded"} ({ov["customerReference"]?.ToString() ?? "Unlinked"})";
            lblContactValue.Text = ov["customerContact"]?.ToString() ?? "Not recorded";
            string plate = ov["plateNumber"]?.ToString() ?? "";
            string vehicleDisp = ov["vehicleDisplay"]?.ToString() ?? "Vehicle details missing";
            lblVehicleValue.Text = string.IsNullOrWhiteSpace(plate) || vehicleDisp.Contains(plate, StringComparison.OrdinalIgnoreCase)
                ? vehicleDisp
                : $"{vehicleDisp} ({plate})";
            lblBranchValue.Text = ov["branchName"]?.ToString() ?? "Main Branch";
            lblEstimateRefValue.Text = ov["estimateReference"]?.ToString() ?? estRef;
            txtIntakeNotes.Text = string.IsNullOrWhiteSpace(ov["inquiryNotes"]?.ToString()) ? "No intake notes recorded." : ov["inquiryNotes"]!.ToString();

            // Overview — Workshop Execution
            lblJobStatusValue.Text = status + (archived ? " (Archived)" : "");
            lblJobStatusValue.ForeColor = status switch
            {
                "Completed" or "Released" => RevCareTheme.Success,
                "Cancelled" => RevCareTheme.Danger,
                "In Progress" => RevCareTheme.Primary,
                _ => RevCareTheme.Warning
            };
            lblMechanicValue.Text = ov["assignedMechanic"]?.ToString() ?? "Unassigned";
            lblCreatedAtValue.Text = RevCareTheme.FormatUtcTimestamp(ov["createdAt"]?.ToString(), "Not recorded");
            lblStartedAtValue.Text = status == "In Queue" && readiness["hasTimestampAnomaly"]?.GetValue<bool>() != true
                ? "Not started"
                : RevCareTheme.FormatUtcTimestamp(ov["startedAt"]?.ToString(), "Not started");
            lblCompletedAtValue.Text = ov["completedAt"] == null
                ? (status == "Cancelled" ? "N/A (Cancelled)" : "Not completed")
                : RevCareTheme.FormatUtcTimestamp(ov["completedAt"]?.ToString(), "Not completed");

            if (status == "Cancelled" || ov["cancelledAtUtc"] != null)
            {
                string cancelledAt = RevCareTheme.FormatUtcTimestamp(ov["cancelledAtUtc"]?.ToString(), "");
                string by = ov["cancelledBy"]?.ToString() ?? "";
                string reason = ov["cancellationReason"]?.ToString() ?? "Cancelled";
                lblCancellationValue.Text = $"{reason}" + (string.IsNullOrWhiteSpace(cancelledAt) ? "" : $" ({cancelledAt}" + (string.IsNullOrWhiteSpace(by) ? ")" : $" by {by})"));
                lblCancellationValue.ForeColor = RevCareTheme.Danger;
            }
            else
            {
                lblCancellationValue.Text = readiness["hasPendingCancellation"]?.GetValue<bool>() == true
                    ? "Pending cancellation review"
                    : "None";
                lblCancellationValue.ForeColor = RevCareTheme.TextSecondary;
            }

            // Readiness checklist
            string? nextStage = readiness["nextWorkflowStage"]?.ToString();
            bool canAdvance = readiness["canAdvanceStage"]?.GetValue<bool>() ?? false;
            lblNextStageValue.Text = string.IsNullOrWhiteSpace(nextStage)
                ? $"Final / Closed ({status})"
                : canAdvance ? $"{nextStage} — Ready to advance" : $"{nextStage} — Blocked (missing requirements)";
            lblNextStageValue.ForeColor = string.IsNullOrWhiteSpace(nextStage)
                ? RevCareTheme.TextSecondary
                : canAdvance ? RevCareTheme.Success : RevCareTheme.Warning;

            var lines = new List<string>();
            if (readiness["nextStageReadiness"] is JsonObject nr)
            {
                if (nr["missingRequirements"] is JsonArray missingArr)
                {
                    foreach (var m in missingArr)
                        lines.Add($"[Blocked] {m}");
                }
                if (nr["satisfiedRequirements"] is JsonArray satArr)
                {
                    foreach (var s in satArr)
                        lines.Add($"[Ready]   {s}");
                }
            }
            if (lines.Count == 0)
            {
                lines.Add(readiness["nextStageReadiness"]?["message"]?.ToString() ?? "No additional workflow transitions apply.");
            }
            readinessChecksBox.Text = string.Join(Environment.NewLine, lines);

            // Tasks tab
            int totalTasks = taskProgress["totalTasks"]?.GetValue<int>() ?? 0;
            int doneTasks = taskProgress["completedTasks"]?.GetValue<int>() ?? 0;
            lblTasksProgressCount.Text = taskProgress["displayText"]?.ToString() ?? $"{doneTasks} of {totalTasks} completed";
            tasksProgressBar.Maximum = Math.Max(1, totalTasks);
            tasksProgressBar.Value = Math.Min(doneTasks, tasksProgressBar.Maximum);

            var taskTable = new DataTable();
            taskTable.Columns.Add("Task #");
            taskTable.Columns.Add("Service / Task");
            taskTable.Columns.Add("Assigned Mechanic");
            taskTable.Columns.Add("Status");
            taskTable.Columns.Add("Started");
            taskTable.Columns.Add("Finished");
            taskTable.Columns.Add("Remarks");

            if (root["tasks"] is JsonArray taskArr)
            {
                foreach (var n in taskArr.OfType<JsonObject>())
                {
                    var row = taskTable.NewRow();
                    row["Task #"] = n["taskReference"]?.ToString() ?? $"TSK-{n["jobTaskId"]}";
                    row["Service / Task"] = n["serviceName"]?.ToString() ?? n["serviceId"]?.ToString() ?? "";
                    row["Assigned Mechanic"] = n["assignedMechanic"]?.ToString() ?? "Unassigned";
                    row["Status"] = n["status"]?.ToString() ?? "Pending";
                    row["Started"] = RevCareTheme.FormatUtcTimestamp(n["startedAtUtc"]?.ToString(), "Not started");
                    row["Finished"] = RevCareTheme.FormatUtcTimestamp(n["finishedAtUtc"]?.ToString(), "—");
                    row["Remarks"] = n["remarks"]?.ToString() ?? "";
                    taskTable.Rows.Add(row);
                }
            }
            tasksGrid.DataSource = taskTable;
            FormatGridRowNumberCol(tasksGrid);

            // Financials tab
            decimal promoDisc = fin["promoDiscount"]?.GetValue<decimal>() ?? 0m;
            string estFormatted = RevCareTheme.FormatPeso(fin["totalEstimatedCost"]?.ToString(), "Not recorded");
            lblEstTotalValue.Text = promoDisc > 0m ? $"{estFormatted}  (Promo: -₱{promoDisc:N2})" : estFormatted;
            lblGrossPaidValue.Text = RevCareTheme.FormatPeso(fin["grossPaid"]?.ToString(), "₱0.00");
            lblRefundedValue.Text = RevCareTheme.FormatPeso(fin["totalRefunded"]?.ToString(), "₱0.00");
            lblNetPaidValue.Text = RevCareTheme.FormatPeso(fin["netPaid"]?.ToString(), "₱0.00");
            decimal? balVal = fin["collectibleBalance"]?.GetValue<decimal>();
            string billingDisplay = fin["billingStatusDisplay"]?.ToString() ?? "Unpaid";
            if (promoDisc > 0m) billingDisplay = $"{billingDisplay} • Promo Applied";
            lblBalanceValue.Text = balVal.HasValue
                ? (status == "Cancelled" && balVal.Value == 0m
                    ? "₱0.00 (Noncollectible)"
                    : RevCareTheme.FormatPeso(balVal.Value.ToString(System.Globalization.CultureInfo.InvariantCulture), "₱0.00"))
                : (status == "Cancelled" ? "Pending Settlement" : "Estimate Required");
            lblBalanceValue.ForeColor = !balVal.HasValue || balVal.Value > 0m
                ? RevCareTheme.Warning
                : (status == "Cancelled" ? RevCareTheme.TextSecondary : RevCareTheme.Success);
            lblBillingStatusValue.Text = billingDisplay;

            var payTable = new DataTable();
            payTable.Columns.Add("Receipt #");
            payTable.Columns.Add("Payment Date");
            payTable.Columns.Add("Type");
            payTable.Columns.Add("Method");
            payTable.Columns.Add("Amount");
            payTable.Columns.Add("State");
            listedPaymentIds.Clear();
            if (fin["payments"] is JsonArray payArr)
            {
                foreach (var p in payArr.OfType<JsonObject>())
                {
                    bool voided = p["isVoided"]?.GetValue<bool>() ?? false;
                    if (int.TryParse(p["paymentId"]?.ToString(), out int pid))
                        listedPaymentIds.Add(pid);
                    payTable.Rows.Add(
                        p["receiptReference"]?.ToString() ?? $"RCP-{p["paymentId"]}",
                        RevCareTheme.FormatUtcTimestamp(p["createdAt"]?.ToString(), "Unknown"),
                        p["paymentType"]?.ToString() ?? "",
                        p["paymentMethod"]?.ToString() ?? "",
                        RevCareTheme.FormatPeso(p["amountPaid"]?.ToString(), "₱0.00"),
                        voided ? $"Voided ({p["voidReason"]})" : "Valid");
                }
            }
            paymentsGrid.DataSource = payTable;
            FormatGridRowNumberCol(paymentsGrid);

            var refTable = new DataTable();
            refTable.Columns.Add("Reference");
            refTable.Columns.Add("Kind");
            refTable.Columns.Add("Date");
            refTable.Columns.Add("Amount");
            refTable.Columns.Add("Status / Method");
            refTable.Columns.Add("Authorized / Reviewed By");
            refTable.Columns.Add("Reason / Details");
            if (fin["cancellations"] is JsonArray canArr)
            {
                foreach (var c in canArr.OfType<JsonObject>())
                {
                    refTable.Rows.Add(
                        c["requestReference"]?.ToString() ?? $"REQ-{c["requestId"]}",
                        "Cancellation",
                        RevCareTheme.FormatUtcTimestamp(c["requestedAtUtc"]?.ToString(), "Unknown"),
                        RevCareTheme.FormatPeso((c["approvedRefund"] ?? c["proposedRefund"])?.ToString(), "₱0.00"),
                        c["status"]?.ToString() ?? "",
                        c["reviewedBy"]?.ToString() ?? c["requestedBy"]?.ToString() ?? "",
                        $"{c["reasonCategory"]}: {c["reasonExplanation"]}");
                }
            }
            if (fin["refunds"] is JsonArray refArr)
            {
                foreach (var r in refArr.OfType<JsonObject>())
                {
                    refTable.Rows.Add(
                        r["refundReference"]?.ToString() ?? $"RFND-{r["refundId"]}",
                        "Refund Payout",
                        RevCareTheme.FormatUtcTimestamp(r["refundedAtUtc"]?.ToString(), "Unknown"),
                        RevCareTheme.FormatPeso(r["amount"]?.ToString(), "₱0.00"),
                        r["refundMethod"]?.ToString() ?? "",
                        r["authorizedBy"]?.ToString() ?? "",
                        r["reason"]?.ToString() ?? "");
                }
            }
            if (fin["insuranceClaims"] is JsonArray insArr)
            {
                foreach (var ins in insArr.OfType<JsonObject>())
                {
                    decimal appCov = ins["approvedCoverage"]?.GetValue<decimal>() ?? 0m;
                    decimal reqCov = ins["requestedCoverage"]?.GetValue<decimal>() ?? 0m;
                    decimal received = ins["actualReceivedPayments"]?.GetValue<decimal>() ?? 0m;
                    decimal dispAmt = appCov > 0m ? appCov : reqCov;
                    refTable.Rows.Add(
                        ins["claimReference"]?.ToString() ?? "",
                        "Insurance Claim",
                        RevCareTheme.FormatUtcTimestamp(ins["createdAtUtc"]?.ToString(), "Unknown"),
                        RevCareTheme.FormatPeso(dispAmt.ToString(System.Globalization.CultureInfo.InvariantCulture), "₱0.00"),
                        ins["settlementState"]?.ToString() ?? ins["status"]?.ToString() ?? "",
                        ins["reviewedBy"]?.ToString() ?? "Pending review",
                        $"{ins["providerName"]} | Insurer Share: {RevCareTheme.FormatPeso(ins["insurerResponsibility"]?.ToString(), "₱0.00")} | Received: {RevCareTheme.FormatPeso(received.ToString(System.Globalization.CultureInfo.InvariantCulture), "₱0.00")}");
                }
            }
            refundsGrid.DataSource = refTable;
            FormatGridRowNumberCol(refundsGrid);

            // Terms tab
            bool termsAccepted = terms["accepted"]?.GetValue<bool>() ?? false;
            lblTermsStatusValue.Text = termsAccepted ? "Accepted by Customer" : "Pending Customer Acceptance";
            lblTermsStatusValue.ForeColor = termsAccepted ? RevCareTheme.Success : RevCareTheme.Warning;
            lblTermsTitleValue.Text = $"{terms["title"]} ({terms["activeVersion"]})";
            txtTermsContent.Text = terms["summary"]?.ToString() ?? "";

            var accTable = new DataTable();
            accTable.Columns.Add("Version");
            accTable.Columns.Add("Accepted At");
            accTable.Columns.Add("Method");
            accTable.Columns.Add("Recorded By");
            accTable.Columns.Add("Notes");
            if (terms["acceptances"] is JsonArray accArr)
            {
                foreach (var a in accArr.OfType<JsonObject>())
                {
                    accTable.Rows.Add(
                        a["termsVersion"]?.ToString() ?? "",
                        RevCareTheme.FormatUtcTimestamp(a["acceptedAtUtc"]?.ToString(), "Unknown"),
                        a["acceptanceMethod"]?.ToString() ?? "",
                        a["recordedBy"]?.ToString() ?? "",
                        a["notes"]?.ToString() ?? "");
                }
            }
            termsAcceptancesGrid.DataSource = accTable;
            FormatGridRowNumberCol(termsAcceptancesGrid);

            // History tab
            var histTable = new DataTable();
            histTable.Columns.Add("Timestamp");
            histTable.Columns.Add("Event");
            histTable.Columns.Add("Actor");
            histTable.Columns.Add("Details");
            if (root["history"] is JsonArray histArr)
            {
                foreach (var h in histArr.OfType<JsonObject>())
                {
                    histTable.Rows.Add(
                        RevCareTheme.FormatUtcTimestamp(h["occurredAtUtc"]?.ToString(), "Unknown"),
                        h["eventType"]?.ToString() ?? "",
                        h["actor"]?.ToString() ?? "",
                        h["details"]?.ToString() ?? "");
                }
            }
            historyGrid.DataSource = histTable;
            FormatGridRowNumberCol(historyGrid);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Failed to load Job Order details: " + ex.Message, "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            busy = false;
            UpdateActionButtons();
        }
    }

    private static void FormatGridRowNumberCol(DataGridView grid)
    {
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        if (grid.Columns.Contains(GridRowNumbering.RowNumberColumnName))
        {
            var col = grid.Columns[GridRowNumbering.RowNumberColumnName]!;
            col.HeaderText = "No.";
            col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            col.MinimumWidth = 54;
            col.Width = 56;
            col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            col.DefaultCellStyle.Padding = new Padding(0);
        }
    }

    private async Task RecordPaymentAsync()
    {
        if (api == null || busy) return;
        busy = true;
        UpdateActionButtons();
        try
        {
            var jobsArr = (await api.Send("GET", "crm/job-orders"))?.AsArray() ?? new JsonArray();
            string jobLabel = $"JO-{jobOrderId:D5} - {currentOverview?["customerName"]?.ToString() ?? "Customer"} - {currentOverview?["vehicleDisplay"]?.ToString() ?? ""}";
            var jobChoices = new List<TenantChoice> { new(jobLabel, JsonValue.Create(jobOrderId)) };
            var methodChoices = new[] { "Cash", "Card", "GCash", "Transfer" }.Select(s => new TenantChoice(s, JsonValue.Create(s))).ToList();
            var typeChoices = new[] { "Downpayment", "Progress Payment", "Balance Settlement", "Direct Retail" }.Select(s => new TenantChoice(s, JsonValue.Create(s))).ToList();

            var fields = new List<TenantField>
            {
                new("jobOrderId", "Job order", "text", true, jobChoices),
                new("amountPaid", "Amount paid", "decimal", true),
                new("paymentMethod", "Method", "text", true, methodChoices),
                new("paymentType", "Type", "text", true, typeChoices),
                new("allowCustomerCredit", "Allow customer credit balance", "bool")
            };

            decimal? remDeposit = currentFinancials?["remainingDeposit"]?.GetValue<decimal>();
            var initial = new JsonObject
            {
                ["jobOrderId"] = jobOrderId,
                ["isActive"] = true,
                ["submissionId"] = Guid.NewGuid().ToString()
            };

            using var billing = new TenantPaymentForm();
            billing.Bind($"Record Payment — JO-{jobOrderId:D5}", initial, fields, async body =>
            {
                await api.Send("POST", "crm/payments", body);
            });
            billing.ConfigureBilling(jobsArr, jobOrderId.ToString(), lockJobSelectorOnly: true, prefillDepositAmount: remDeposit);

            busy = false;
            UpdateActionButtons();
            if (billing.ShowDialog(this) == DialogResult.OK)
            {
                HasChanges = true;
                await LoadDetailsAsync();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not prepare payment dialog: " + ex.Message, "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            busy = false;
            UpdateActionButtons();
        }
    }

    private async Task AssignMechanicAsync()
    {
        if (api == null || busy) return;
        using var dialog = new TeamAssignmentDialogForm(api, jobOrderId);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            HasChanges = true;
            await LoadDetailsAsync();
        }
    }

    private async Task AcceptTermsAsync()
    {
        if (api == null || busy) return;
        busy = true;
        UpdateActionButtons();
        try
        {
            if (!await TenantTermsAcceptanceHelper.PromptAndRecordAsync(this, api, jobOrderId))
                return;
            HasChanges = true;
            busy = false;
            await LoadDetailsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Failed to record terms acceptance: " + ex.Message, "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            busy = false;
            UpdateActionButtons();
        }
    }

    private async Task AdvanceJobStatusAsync(string targetStatus, string actionTitle, string confirmPrompt)
    {
        if (api == null || busy) return;
        var rv = currentOverview?["rowVersion"]?.DeepClone();
        if (rv == null) return;
        if (MessageBox.Show(this, confirmPrompt, actionTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        busy = true;
        UpdateActionButtons();
        try
        {
            await api.Send("POST", $"crm/job-orders/{jobOrderId}/status", new JsonObject
            {
                ["status"] = targetStatus,
                ["rowVersion"] = rv
            });
            HasChanges = true;
            busy = false;
            await LoadDetailsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Cannot {actionTitle.ToLowerInvariant()}: " + ex.Message, $"{actionTitle} Blocked", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            busy = false;
            UpdateActionButtons();
        }
    }

    private async Task OpenPaymentDetailsAsync(int pid)
    {
        if (api == null || busy) return;
        using var payDlg = new PaymentDetailsDialogForm(api, pid, openReceiptAction, openWorkOrderAction, hideQaColumns);
        payDlg.ShowDialog(this);
        if (payDlg.HasChanges)
        {
            HasChanges = true;
            await LoadDetailsAsync();
        }
    }

    private async Task OpenServiceTasksAsync()
    {
        if (api == null || busy) return;
        using var dlg = new TenantServiceTasksDialogForm(
            api,
            jobOrderId.ToString(),
            openWorkOrderAction != null ? async id => await openWorkOrderAction(int.Parse(id)) : null,
            hideQaColumns);
        dlg.ShowDialog(this);
        HasChanges = true;
        await LoadDetailsAsync();
    }

    private async Task ApplyPromoCodeAsync()
    {
        if (api == null || busy) return;

        var activePromos = new List<(string Code, string Label)>();
        try
        {
            var retData = await api.Send("GET", "crm/retentions") as JsonObject;
            foreach (var p in (retData?["promotions"] as JsonArray)?.OfType<JsonObject>() ?? [])
            {
                if (!(p["isActive"]?.GetValue<bool>() ?? false)) continue;
                string c = p["code"]?.ToString() ?? "";
                string n = p["name"]?.ToString() ?? "";
                string d = p["discountType"]?.ToString() == "Percent" ? $"{p["discountValue"]}%" : $"₱{p["discountValue"]}";
                if (!string.IsNullOrWhiteSpace(c))
                    activePromos.Add((c, $"{c} — {n} ({d})"));
            }
        }
        catch { }

        using var dlg = new Form
        {
            Text = $"Apply Promo Code — JO-{jobOrderId:D5}",
            Size = new Size(440, 250),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = Color.White
        };

        var lblPick = new Label { Text = "Active Promotions (Optional Quick Select):", Location = new Point(18, 16), AutoSize = true, Font = new Font("Segoe UI", 8.75F, FontStyle.Bold) };
        var cmbPick = new ComboBox { Location = new Point(18, 38), Width = 388, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbPick.Items.Add("-- Enter code manually below --");
        foreach (var item in activePromos) cmbPick.Items.Add(item.Label);
        cmbPick.SelectedIndex = 0;

        var lblCode = new Label { Text = "Promo Code *:", Location = new Point(18, 76), AutoSize = true, Font = new Font("Segoe UI", 8.75F, FontStyle.Bold) };
        var txtCode = new TextBox { Location = new Point(18, 98), Width = 388, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "e.g. RAINY15" };

        cmbPick.SelectedIndexChanged += (_, _) =>
        {
            int idx = cmbPick.SelectedIndex - 1;
            if (idx >= 0 && idx < activePromos.Count)
                txtCode.Text = activePromos[idx].Code;
        };

        var btnApply = new Button { Text = "Apply Promo", Location = new Point(286, 152), Size = new Size(120, 34) };
        var btnCancel = new Button { Text = "Cancel", Location = new Point(190, 152), Size = new Size(88, 34), DialogResult = DialogResult.Cancel };
        RevCareTheme.StylePrimaryButton(btnApply);
        RevCareTheme.StyleSecondaryButton(btnCancel);
        dlg.AcceptButton = btnApply;
        dlg.CancelButton = btnCancel;
        dlg.Controls.AddRange([lblPick, cmbPick, lblCode, txtCode, btnCancel, btnApply]);

        btnApply.Click += async (_, _) =>
        {
            string code = txtCode.Text.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(code))
            {
                MessageBox.Show(dlg, "Enter or select a Promo Code.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                btnApply.Enabled = false;
                var res = await api.Send("POST", "crm/retentions/promotions/apply", new JsonObject
                {
                    ["code"] = code,
                    ["jobOrderId"] = jobOrderId
                }) as JsonObject;
                decimal disc = res?["discountAmount"]?.GetValue<decimal>() ?? 0m;
                MessageBox.Show(dlg, $"Promo '{code}' applied!\nDiscount Recorded: ₱{disc:N2}", "Promo Applied", MessageBoxButtons.OK, MessageBoxIcon.Information);
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex)
            {
                btnApply.Enabled = true;
                MessageBox.Show(dlg, ex.Message, "Apply Promo Code", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };

        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            HasChanges = true;
            await LoadDetailsAsync();
        }
    }
}
