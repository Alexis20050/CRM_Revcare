#nullable enable
using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal sealed partial class PaymentDetailsDialogForm : Form
{
    private readonly TenantApiClient? api;
    private readonly int paymentId;
    private readonly Func<int, bool, Task>? openReceiptAction;
    private readonly Func<int, Task>? openWorkOrderAction;
    private readonly bool hideQaColumns;

    private int? relatedJobOrderId;
    private JsonNode? currentRowVersion;
    private bool currentIsVoided;
    private string currentReceiptRef = "";
    private string currentCustomerName = "";
    private bool busy;

    public bool HasChanges { get; private set; }

    public PaymentDetailsDialogForm()
    {
        InitializeComponent();
    }

    public PaymentDetailsDialogForm(
        TenantApiClient api,
        int paymentId,
        Func<int, bool, Task>? openReceiptAction = null,
        Func<int, Task>? openWorkOrderAction = null,
        bool hideQaColumns = true)
    {
        this.api = api ?? throw new ArgumentNullException(nameof(api));
        this.paymentId = paymentId;
        this.openReceiptAction = openReceiptAction;
        this.openWorkOrderAction = openWorkOrderAction;
        this.hideQaColumns = hideQaColumns;

        InitializeComponent();

        RevCareTheme.StyleEnterpriseGrid(refundsGrid);
        RevCareTheme.StyleEnterpriseGrid(jobPaymentsGrid);
        GridRowNumbering.Enable(refundsGrid);
        GridRowNumbering.Enable(jobPaymentsGrid);

        void PreventInitialSelection(DataGridView grid)
        {
            grid.DataBindingComplete += (_, _) =>
            {
                grid.CurrentCell = null;
                grid.ClearSelection();
            };
        }
        PreventInitialSelection(refundsGrid);
        PreventInitialSelection(jobPaymentsGrid);

        RevCareTheme.StylePrimaryButton(btnViewJobOrder);
        RevCareTheme.StyleSecondaryButton(btnViewReceipt);
        RevCareTheme.StyleDangerButton(btnVoidPayment);
        RevCareTheme.StyleSecondaryButton(btnRefresh);
        RevCareTheme.StyleSecondaryButton(btnClose);

        btnViewJobOrder.Click += async (_, _) => await OpenRelatedJobOrderAsync();
        btnViewReceipt.Click += async (_, _) => await OpenReceiptAsync();
        btnVoidPayment.Click += async (_, _) => await VoidPaymentAsync();
        btnRefresh.Click += async (_, _) => await LoadDetailsAsync();
        btnClose.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };

        Shown += async (_, _) => await LoadDetailsAsync();
    }

    private void UpdateButtonStates()
    {
        bool canJobs = api != null && api.Has("Jobs.Manage");
        bool canVoid = api != null && api.Has("Payments.Correct");

        btnViewJobOrder.Visible = relatedJobOrderId.HasValue && canJobs;
        btnViewJobOrder.Enabled = !busy && relatedJobOrderId.HasValue && canJobs;
        btnViewReceipt.Visible = openReceiptAction != null;
        btnViewReceipt.Enabled = !busy && openReceiptAction != null;
        btnVoidPayment.Visible = canVoid;
        btnVoidPayment.Enabled = !busy && canVoid && !currentIsVoided && currentRowVersion != null;
        btnRefresh.Enabled = !busy;
        btnClose.Enabled = !busy;
    }

    internal async Task LoadDetailsAsync()
    {
        if (api == null || busy) return;
        busy = true;
        UpdateButtonStates();
        try
        {
            var root = await api.Send("GET", $"crm/payments/{paymentId}/details") as JsonObject;
            if (root == null) return;

            var summary = root["paymentSummary"] as JsonObject ?? new JsonObject();
            var rel = root["relatedTransaction"] as JsonObject;
            var hist = root["historyAndCorrections"] as JsonObject ?? new JsonObject();

            currentReceiptRef = summary["receiptReference"]?.ToString() ?? $"RCPT-{paymentId:D6}";
            currentIsVoided = hist["isVoided"]?.GetValue<bool>() ?? false;
            currentRowVersion = summary["rowVersion"]?.DeepClone();
            relatedJobOrderId = rel?["jobOrderId"]?.GetValue<int>();

            string custName = rel?["customerName"]?.ToString() ?? "Customer";
            currentCustomerName = custName;
            string jobRef = rel?["jobReference"]?.ToString() ?? "Unlinked Job";
            string amtStr = RevCareTheme.FormatPeso(summary["amountPaid"]?.ToString(), "₱0.00");

            Text = $"RevCare Auto Hub CRM — Payment {currentReceiptRef}";
            lblTitle.Text = $"Payment Receipt {currentReceiptRef}";
            lblSubtitle.Text = $"{custName}  •  {jobRef}  •  {amtStr}";
            lblPaymentState.Text = currentIsVoided ? "VOIDED" : "VALID RECEIPT";
            lblPaymentState.ForeColor = currentIsVoided ? Color.FromArgb(252, 165, 165) : Color.FromArgb(134, 239, 172);

            if (rel?["hasDepositDeficiency"]?.GetValue<bool>() == true)
            {
                bannerPanel.Visible = true;
                lblBanner.Text = $"ⓘ  Notice: Related job {jobRef} is currently below its 50% required deposit after voids/refunds.";
            }
            else if ((rel?["unknownPurposePaymentCount"]?.GetValue<int>() ?? 0) > 0)
            {
                bannerPanel.Visible = true;
                lblBanner.Text = "ⓘ  Historical payment purpose is Unknown on one or more receipts for this job; record preserved as audit truth.";
            }
            else
            {
                bannerPanel.Visible = false;
            }

            // A. Payment Summary
            lblReceiptValue.Text = currentReceiptRef;
            lblStatusValue.Text = summary["status"]?.ToString() ?? (currentIsVoided ? "Voided" : "Valid");
            lblStatusValue.ForeColor = currentIsVoided ? RevCareTheme.Danger : RevCareTheme.Success;
            lblAmountValue.Text = amtStr;
            lblTypeValue.Text = summary["paymentType"]?.ToString() ?? "Not recorded";
            lblPurposeValue.Text = string.IsNullOrWhiteSpace(summary["paymentPurpose"]?.ToString()) ? "Unknown" : summary["paymentPurpose"]!.ToString();
            lblPayerValue.Text = string.IsNullOrWhiteSpace(summary["payerType"]?.ToString()) ? "Unknown" : summary["payerType"]!.ToString();
            lblMethodValue.Text = summary["paymentMethod"]?.ToString() ?? "Not recorded";
            lblCreditAllowedValue.Text = summary["allowCustomerCredit"]?.GetValue<bool>() == true ? "Overpayment credited to customer" : "Exact settlement only";
            lblPaymentDateValue.Text = RevCareTheme.FormatUtcTimestamp(summary["createdAt"]?.ToString(), "Not recorded");
            lblBranchValue.Text = summary["branchName"]?.ToString() ?? "Main Branch";

            // B. Related Transaction
            if (rel != null)
            {
                lblCustomerValue.Text = $"{custName} ({rel["customerReference"]?.ToString() ?? "Unlinked"})";
                lblJobOrderValue.Text = jobRef;
                lblJobStatusValue.Text = rel["status"]?.ToString() ?? "";
                lblEstimateRefValue.Text = rel["estimateNumber"]?.ToString() ?? "";
                lblVehicleValue.Text = rel["vehicleDisplay"]?.ToString() ?? "Vehicle missing";
                lblEstCostValue.Text = RevCareTheme.FormatPeso(rel["totalEstimatedCost"]?.ToString(), "Not recorded");
                lblReqDepositValue.Text = RevCareTheme.FormatPeso(rel["requiredDeposit"]?.ToString(), "₱0.00");
                lblGrossValidValue.Text = RevCareTheme.FormatPeso(rel["grossValidPaid"]?.ToString(), "₱0.00");
                lblRefundedValue.Text = RevCareTheme.FormatPeso(rel["totalRefunded"]?.ToString(), "₱0.00");
                lblNetPaidValue.Text = RevCareTheme.FormatPeso(rel["netPaid"]?.ToString(), "₱0.00");
                lblRemDepositValue.Text = RevCareTheme.FormatPeso(rel["remainingDeposit"]?.ToString(), "₱0.00");
                lblCollectibleValue.Text = RevCareTheme.FormatPeso(rel["collectibleBalance"]?.ToString(), "Pending Settlement");
                decimal reqDep = rel["requiredDeposit"]?.GetValue<decimal>() ?? 0m;
                decimal remDep = rel["remainingDeposit"]?.GetValue<decimal>() ?? 0m;
                bool depDef = rel["hasDepositDeficiency"]?.GetValue<bool>() ?? false;
                if (reqDep <= 0m)
                {
                    lblDepositStatusValue.Text = "Not required";
                    lblDepositStatusValue.ForeColor = RevCareTheme.TextSecondary;
                }
                else if (remDep <= 0m && !depDef)
                {
                    lblDepositStatusValue.Text = "Satisfied";
                    lblDepositStatusValue.ForeColor = RevCareTheme.Success;
                }
                else
                {
                    lblDepositStatusValue.Text = $"Deficient (Remaining ₱{remDep:N2})";
                    lblDepositStatusValue.ForeColor = RevCareTheme.Danger;
                }
                lblSettlementValue.Text = rel["settlementStatus"]?.ToString() ?? "Unpaid";
            }
            else
            {
                lblCustomerValue.Text = "Not linked";
                lblJobOrderValue.Text = "Not linked";
                lblJobStatusValue.Text = "N/A";
                lblEstimateRefValue.Text = "N/A";
                lblVehicleValue.Text = "N/A";
                lblEstCostValue.Text = "Not recorded";
                lblReqDepositValue.Text = "₱0.00";
                lblGrossValidValue.Text = "₱0.00";
                lblRefundedValue.Text = "₱0.00";
                lblNetPaidValue.Text = "₱0.00";
                lblRemDepositValue.Text = "₱0.00";
                lblCollectibleValue.Text = "Not linked";
                lblDepositStatusValue.Text = "N/A";
                lblDepositStatusValue.ForeColor = RevCareTheme.TextSecondary;
                lblSettlementValue.Text = "Orphan / Unlinked";
            }

            // C. Payment History & Corrections
            lblRecordedByValue.Text = hist["recordedBy"]?.ToString() ?? "Not recorded";
            lblVoidStatusValue.Text = currentIsVoided ? "Voided" : "Active / Valid";
            lblVoidStatusValue.ForeColor = currentIsVoided ? RevCareTheme.Danger : RevCareTheme.Success;
            lblVoidReasonValue.Text = string.IsNullOrWhiteSpace(hist["voidReason"]?.ToString()) ? "—" : hist["voidReason"]!.ToString();
            lblVoidedAtValue.Text = currentIsVoided
                ? RevCareTheme.FormatUtcTimestamp(hist["voidedAtUtc"]?.ToString(), "Recorded")
                : "—";

            var refTable = new DataTable();
            refTable.Columns.Add("Refund #");
            refTable.Columns.Add("Date");
            refTable.Columns.Add("Amount");
            refTable.Columns.Add("Method");
            refTable.Columns.Add("Authorized By");
            refTable.Columns.Add("Reason");
            if (hist["refunds"] is JsonArray refArr)
            {
                foreach (var r in refArr.OfType<JsonObject>())
                {
                    refTable.Rows.Add(
                        r["refundReference"]?.ToString() ?? $"RFND-{r["refundId"]}",
                        RevCareTheme.FormatUtcTimestamp(r["refundedAtUtc"]?.ToString(), "Unknown"),
                        RevCareTheme.FormatPeso(r["amount"]?.ToString(), "₱0.00"),
                        r["refundMethod"]?.ToString() ?? "",
                        r["authorizedBy"]?.ToString() ?? "",
                        r["reason"]?.ToString() ?? "");
                }
            }
            refundsGrid.DataSource = refTable;
            FormatGrid(refundsGrid);

            var payTable = new DataTable();
            payTable.Columns.Add("Receipt #");
            payTable.Columns.Add("Date");
            payTable.Columns.Add("Type / Purpose");
            payTable.Columns.Add("Method");
            payTable.Columns.Add("Amount");
            payTable.Columns.Add("State");
            if (hist["jobPayments"] is JsonArray payArr)
            {
                foreach (var p in payArr.OfType<JsonObject>())
                {
                    bool v = p["isVoided"]?.GetValue<bool>() ?? false;
                    string pType = p["paymentType"]?.ToString() ?? "";
                    string pPurp = p["paymentPurpose"]?.ToString() ?? "";
                    string typeDisplay = string.IsNullOrWhiteSpace(pPurp) ? pType : $"{pType} ({pPurp})";
                    payTable.Rows.Add(
                        p["receiptReference"]?.ToString() ?? $"RCPT-{p["paymentId"]}",
                        RevCareTheme.FormatUtcTimestamp(p["createdAt"]?.ToString(), "Unknown"),
                        typeDisplay,
                        p["paymentMethod"]?.ToString() ?? "",
                        RevCareTheme.FormatPeso(p["amountPaid"]?.ToString(), "₱0.00"),
                        v ? $"Voided ({p["voidReason"]})" : "Valid");
                }
            }
            jobPaymentsGrid.DataSource = payTable;
            FormatGrid(jobPaymentsGrid);
            contentScrollPanel.AutoScrollPosition = Point.Empty;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Failed to load payment details: " + ex.Message, "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            busy = false;
            UpdateButtonStates();
        }
    }

    private static void FormatGrid(DataGridView grid)
    {
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        if (grid.Columns.Contains(GridRowNumbering.RowNumberColumnName))
        {
            var col = grid.Columns[GridRowNumbering.RowNumberColumnName]!;
            col.HeaderText = "No.";
            col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            col.MinimumWidth = 48;
            col.Width = 50;
            col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            col.DefaultCellStyle.Padding = new Padding(0);
        }
    }

    private async Task OpenRelatedJobOrderAsync()
    {
        if (api == null || busy || !relatedJobOrderId.HasValue) return;
        using var jobDlg = new JobOrderDetailsDialogForm(
            api,
            relatedJobOrderId.Value,
            openWorkOrderAction,
            hideQaColumns);
        jobDlg.ShowDialog(this);
        if (jobDlg.HasChanges) HasChanges = true;
        await LoadDetailsAsync();
    }

    private async Task OpenReceiptAsync()
    {
        if (busy || openReceiptAction == null) return;
        busy = true;
        UpdateButtonStates();
        try
        {
            await openReceiptAction(paymentId, false);
        }
        finally
        {
            busy = false;
            UpdateButtonStates();
        }
    }

    private async Task VoidPaymentAsync()
    {
        if (api == null || busy || currentIsVoided || currentRowVersion == null) return;
        using var dialog = new TenantEntryForm();
        dialog.Bind(
            $"Void / Flag Payment — {currentReceiptRef}",
            new JsonObject
            {
                ["rowVersion"] = currentRowVersion.DeepClone(),
                ["incidentCategory"] = "Counterfeit / Fake Cash",
                ["paidByName"] = currentCustomerName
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
            async body =>
            {
                await api.Send("POST", $"crm/payments/{paymentId}/void", body);
            });
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            HasChanges = true;
            await LoadDetailsAsync();
        }
    }
}
