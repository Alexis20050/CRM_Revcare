#nullable enable
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;
using CRM.infrastructure.services;

namespace CRM_Revcare_;

internal sealed partial class TenantCancellationReviewDialogForm : Form
{
    private readonly TenantApiClient api;
    private List<JsonObject> requests = new();
    private List<JsonObject> refunds = new();
    private int reqPage = 1, refPage = 1, reqTotalPages = 1, refTotalPages = 1;
    private int reqPageSize = 20, refPageSize = 20;
    private string reqSortCol = "requestId", refSortCol = "refundReference";
    private bool reqSortAsc = false, refSortAsc = false;
    private Button reqFirst = null!, reqPrev = null!, reqNext = null!, reqLast = null!;
    private Label reqPageLbl = null!;
    private Button refFirst = null!, refPrev = null!, refNext = null!, refLast = null!;
    private Label refPageLbl = null!;

    public TenantCancellationReviewDialogForm() : this(null!) { }

    public TenantCancellationReviewDialogForm(TenantApiClient api)
    {
        InitializeComponent();
        this.api = api;

        RevCareTheme.StyleEnterpriseGrid(requestsGrid);
        RevCareTheme.StyleEnterpriseGrid(refundsGrid);
        requestsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        refundsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        GridRowNumbering.Enable(requestsGrid, () => (reqPage - 1) * reqPageSize);
        GridRowNumbering.Enable(refundsGrid, () => (refPage - 1) * refPageSize);

        RevCareTheme.StyleSuccessButton(approveButton);
        RevCareTheme.StyleDangerButton(rejectButton);
        RevCareTheme.StyleSecondaryButton(infoButton);
        RevCareTheme.StyleSecondaryButton(withdrawButton);
        RevCareTheme.StylePrimaryButton(recordRefundButton);
        RevCareTheme.StyleSecondaryButton(detailsButton);
        RevCareTheme.StyleSecondaryButton(closeButton);

        refundMethodCombo.Items.AddRange(CancellationRefundService.RefundMethods);
        if (refundMethodCombo.Items.Count > 0) refundMethodCombo.SelectedIndex = 0;

        var reqPager = TableViewHelper.CreatePagerBar(
            () => { if (reqPage != 1) { reqPage = 1; RenderRequests(); } },
            () => { if (reqPage > 1) { reqPage--; RenderRequests(); } },
            () => { if (reqPage < reqTotalPages) { reqPage++; RenderRequests(); } },
            () => { if (reqPage != reqTotalPages) { reqPage = reqTotalPages; RenderRequests(); } },
            out reqFirst, out reqPrev, out reqPageLbl, out reqNext, out reqLast,
            reqPageSize,
            size => { reqPageSize = size; reqPage = 1; RenderRequests(); });
        requestsTab.Controls.Add(reqPager);
        requestsGrid.BringToFront();

        var refPager = TableViewHelper.CreatePagerBar(
            () => { if (refPage != 1) { refPage = 1; RenderRefunds(); } },
            () => { if (refPage > 1) { refPage--; RenderRefunds(); } },
            () => { if (refPage < refTotalPages) { refPage++; RenderRefunds(); } },
            () => { if (refPage != refTotalPages) { refPage = refTotalPages; RenderRefunds(); } },
            out refFirst, out refPrev, out refPageLbl, out refNext, out refLast,
            refPageSize,
            size => { refPageSize = size; refPage = 1; RenderRefunds(); });
        refundsTab.Controls.Add(refPager);
        refundsGrid.BringToFront();

        requestsGrid.SelectionChanged += (_, _) => UpdateSelectionSummary();
        requestsGrid.CurrentCellChanged += (_, _) => UpdateSelectionSummary();
        refundsGrid.SelectionChanged += (_, _) => UpdateSelectionSummary();
        refundsGrid.CurrentCellChanged += (_, _) => UpdateSelectionSummary();
        tabControl.SelectedIndexChanged += (_, _) => UpdateSelectionSummary();
        requestsGrid.CellFormatting += FormatGridCell;
        refundsGrid.CellFormatting += FormatGridCell;
        requestsGrid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) ShowSelectedDetails(); };
        refundsGrid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) ShowSelectedDetails(); };
        requestsGrid.ColumnHeaderMouseClick += (_, e) => SortRequestsByColumn(requestsGrid.Columns[e.ColumnIndex]);
        refundsGrid.ColumnHeaderMouseClick += (_, e) => SortRefundsByColumn(refundsGrid.Columns[e.ColumnIndex]);

        approveButton.Click += async (_, _) => await SendDecisionAsync("Approve");
        rejectButton.Click += async (_, _) => await SendDecisionAsync("Reject");
        infoButton.Click += async (_, _) => await SendDecisionAsync("Requires Information");
        withdrawButton.Click += async (_, _) => await WithdrawAsync();
        recordRefundButton.Click += async (_, _) => await RecordRefundAsync();
        detailsButton.Click += (_, _) => ShowSelectedDetails();

        Shown += async (_, _) => await ReloadAllAsync();
    }

    private JsonObject? SelectedRequest
    {
        get
        {
            var row = requestsGrid.CurrentRow ?? (requestsGrid.SelectedRows.Count > 0 ? requestsGrid.SelectedRows[0] : null);
            if (row?.DataBoundItem is not DataRowView view) return null;
            string id = view["requestId"]?.ToString() ?? "";
            return requests.FirstOrDefault(r => (r["requestId"]?.ToString() ?? "") == id);
        }
    }

    private JsonObject? SelectedRefund
    {
        get
        {
            var row = refundsGrid.CurrentRow ?? (refundsGrid.SelectedRows.Count > 0 ? refundsGrid.SelectedRows[0] : null);
            if (row?.DataBoundItem is not DataRowView view) return null;
            string reference = view["refundReference"]?.ToString() ?? "";
            return refunds.FirstOrDefault(r => (r["refundReference"]?.ToString() ?? "") == reference);
        }
    }

    private async Task ReloadAllAsync()
    {
        if (api == null) return;
        try
        {
            requests = ((await api.Send("GET", "crm/cancellations"))?.AsArray())?.OfType<JsonObject>().ToList() ?? new();
            refunds = ((await api.Send("GET", "crm/refunds"))?.AsArray())?.OfType<JsonObject>().ToList() ?? new();
            RenderRequests();
            RenderRefunds();
            UpdateSelectionSummary();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not load cancellation queue: " + ex.Message, "Cancellation Review", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private List<JsonObject> SortedRequests()
    {
        var list = requests.ToList();
        list.Sort((a, b) =>
        {
            int cmp = TableViewHelper.CompareValues(a[reqSortCol]?.ToString(), b[reqSortCol]?.ToString());
            return reqSortAsc ? cmp : -cmp;
        });
        return list;
    }

    private List<JsonObject> SortedRefunds()
    {
        var list = refunds.ToList();
        list.Sort((a, b) =>
        {
            int cmp = TableViewHelper.CompareValues(a[refSortCol]?.ToString(), b[refSortCol]?.ToString());
            return refSortAsc ? cmp : -cmp;
        });
        return list;
    }

    private void SortRequestsByColumn(DataGridViewColumn col)
    {
        if (col.Name == GridRowNumbering.RowNumberColumnName || string.IsNullOrEmpty(col.DataPropertyName)) return;
        if (string.Equals(reqSortCol, col.Name, StringComparison.OrdinalIgnoreCase)) reqSortAsc = !reqSortAsc;
        else { reqSortCol = col.Name; reqSortAsc = true; }
        reqPage = 1;
        RenderRequests();
    }

    private void SortRefundsByColumn(DataGridViewColumn col)
    {
        if (col.Name == GridRowNumbering.RowNumberColumnName || string.IsNullOrEmpty(col.DataPropertyName)) return;
        if (string.Equals(refSortCol, col.Name, StringComparison.OrdinalIgnoreCase)) refSortAsc = !refSortAsc;
        else { refSortCol = col.Name; refSortAsc = true; }
        refPage = 1;
        RenderRefunds();
    }

    private void RenderRequests()
    {
        var sorted = SortedRequests();
        var page = TableViewHelper.SlicePage(sorted, reqPage, reqPageSize, out reqPage, out reqTotalPages);
        var table = new DataTable();
        foreach (string c in new[] { "requestId", "requestReference", "jobReference", "customerName", "status", "reasonCategory", "totalPaid", "proposedRefund", "approvedRefund" })
            table.Columns.Add(c, typeof(string));

        foreach (var r in page)
        {
            table.Rows.Add(
                r["requestId"]?.ToString() ?? "",
                r["requestReference"]?.ToString() ?? "",
                r["jobReference"]?.ToString() ?? "",
                r["customerName"]?.ToString() ?? "",
                r["status"]?.ToString() ?? "",
                r["reasonCategory"]?.ToString() ?? "",
                RevCareTheme.FormatPeso(r["totalPaid"]?.ToString()),
                RevCareTheme.FormatPeso(r["proposedRefund"]?.ToString()),
                r["approvedRefund"] != null ? RevCareTheme.FormatPeso(r["approvedRefund"]?.ToString()) : "Pending");
        }

        requestsGrid.SuspendLayout();
        requestsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        requestsGrid.DataSource = table;
        ConfigureRequestColumns();
        requestsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        requestsGrid.ResumeLayout();
        TableViewHelper.ApplySortGlyphs(requestsGrid, reqSortCol, reqSortAsc);
        TableViewHelper.UpdatePagerControls(reqFirst, reqPrev, reqPageLbl, reqNext, reqLast, reqPage, reqTotalPages, sorted.Count, reqPageSize);
        requestsGrid.ClearSelection();
        requestsGrid.CurrentCell = null;
    }

    private void ConfigureRequestColumns()
    {
        if (requestsGrid.Columns["requestId"] != null) requestsGrid.Columns["requestId"]!.Visible = false;

        SetColumn(requestsGrid, "requestReference", "Request #", 85, 95, DataGridViewContentAlignment.MiddleLeft);
        SetColumn(requestsGrid, "jobReference", "Job #", 78, 86, DataGridViewContentAlignment.MiddleLeft);
        SetColumn(requestsGrid, "customerName", "Customer", 95, 130, DataGridViewContentAlignment.MiddleLeft);
        SetColumn(requestsGrid, "status", "Status", 95, 118, DataGridViewContentAlignment.MiddleLeft);
        SetColumn(requestsGrid, "reasonCategory", "Reason", 100, 150, DataGridViewContentAlignment.MiddleLeft);
        SetColumn(requestsGrid, "totalPaid", "Total Paid", 82, 95, DataGridViewContentAlignment.MiddleRight);
        SetColumn(requestsGrid, "proposedRefund", "Proposed Refund", 95, 132, DataGridViewContentAlignment.MiddleRight);
        SetColumn(requestsGrid, "approvedRefund", "Approved Refund", 95, 132, DataGridViewContentAlignment.MiddleRight);
    }

    private void RenderRefunds()
    {
        var sorted = SortedRefunds();
        var page = TableViewHelper.SlicePage(sorted, refPage, refPageSize, out refPage, out refTotalPages);
        var table = new DataTable();
        foreach (string c in new[] { "refundReference", "jobReference", "recipientName", "amount", "refundMethod", "reason", "authorizedBy", "refundDateUtc" })
            table.Columns.Add(c, typeof(string));

        foreach (var rf in page)
        {
            table.Rows.Add(
                rf["refundReference"]?.ToString() ?? "",
                rf["jobReference"]?.ToString() ?? "",
                rf["recipientName"]?.ToString() ?? "",
                RevCareTheme.FormatPeso(rf["amount"]?.ToString()),
                rf["refundMethod"]?.ToString() ?? "",
                RevCareTheme.TruncatePreview(rf["reason"]?.ToString(), 72),
                rf["authorizedBy"]?.ToString() ?? "",
                RevCareTheme.FormatUtcTimestamp(rf["refundDateUtc"]?.ToString()));
        }

        refundsGrid.SuspendLayout();
        refundsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        refundsGrid.DataSource = table;
        ConfigureRefundColumns();
        refundsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        refundsGrid.ResumeLayout();
        TableViewHelper.ApplySortGlyphs(refundsGrid, refSortCol, refSortAsc);
        TableViewHelper.UpdatePagerControls(refFirst, refPrev, refPageLbl, refNext, refLast, refPage, refTotalPages, sorted.Count, refPageSize);
        refundsGrid.ClearSelection();
        refundsGrid.CurrentCell = null;
    }

    private void ConfigureRefundColumns()
    {
        SetColumn(refundsGrid, "refundReference", "Refund #", 85, 92, DataGridViewContentAlignment.MiddleLeft);
        SetColumn(refundsGrid, "jobReference", "Job #", 78, 86, DataGridViewContentAlignment.MiddleLeft);
        SetColumn(refundsGrid, "recipientName", "Recipient", 95, 122, DataGridViewContentAlignment.MiddleLeft);
        SetColumn(refundsGrid, "amount", "Amount", 82, 92, DataGridViewContentAlignment.MiddleRight);
        SetColumn(refundsGrid, "refundMethod", "Method", 75, 82, DataGridViewContentAlignment.MiddleLeft);
        SetColumn(refundsGrid, "reason", "Reason", 100, 148, DataGridViewContentAlignment.MiddleLeft);
        SetColumn(refundsGrid, "authorizedBy", "Authorized By", 88, 105, DataGridViewContentAlignment.MiddleLeft);
        SetColumn(refundsGrid, "refundDateUtc", "Refund Date", 100, 170, DataGridViewContentAlignment.MiddleLeft);
    }

    private static void SetColumn(DataGridView grid, string name, string headerText, int minWidth, float fillWeight, DataGridViewContentAlignment alignment)
    {
        var col = grid.Columns[name];
        if (col == null) return;
        col.HeaderText = headerText;
        col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        col.FillWeight = fillWeight;
        col.MinimumWidth = Math.Min(minWidth, Math.Max(40, col.Width));
        col.DefaultCellStyle.Alignment = alignment;
        col.HeaderCell.Style.Alignment = alignment == DataGridViewContentAlignment.MiddleRight
            ? DataGridViewContentAlignment.MiddleRight
            : DataGridViewContentAlignment.MiddleLeft;
    }

    private static void FormatGridCell(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || sender is not DataGridView grid) return;
        if (grid.Columns[e.ColumnIndex].Name != "status") return;

        string status = (e.Value?.ToString() ?? "").Trim();
        if (status.Length == 0) return;

        e.CellStyle ??= new DataGridViewCellStyle();
        if (status is "Approved" or "Refunded" or "Completed")
        {
            e.CellStyle.ForeColor = RevCareTheme.Success;
            e.CellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        }
        else if (status is "Pending Review" or "Requires Information" or "Pending Refund")
        {
            e.CellStyle.ForeColor = RevCareTheme.Warning;
            e.CellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        }
        else if (status is "Rejected")
        {
            e.CellStyle.ForeColor = RevCareTheme.Danger;
            e.CellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        }
        else if (status is "Withdrawn")
        {
            e.CellStyle.ForeColor = RevCareTheme.TextSecondary;
        }
    }

    private void UpdateSelectionSummary()
    {
        bool onRefundsTab = tabControl.SelectedTab == refundsTab;
        var req = SelectedRequest;
        var rf = SelectedRefund;
        bool hasReq = req != null;
        bool isManager = api != null && api.Has("Payments.Correct");
        string st = req?["status"]?.ToString() ?? "";

        bool canReview = !onRefundsTab && hasReq && isManager && st is "Pending Review" or "Requires Information";
        bool canRefund = !onRefundsTab && hasReq && isManager && st is "Approved" or "Pending Refund";
        bool canWithdraw = !onRefundsTab && hasReq && st is "Pending Review" or "Requires Information";

        approveButton.Visible = rejectButton.Visible = infoButton.Visible = isManager;
        recordRefundButton.Visible = isManager;
        approveButton.Enabled = rejectButton.Enabled = infoButton.Enabled = canReview;
        recordRefundButton.Enabled = canRefund;
        withdrawButton.Enabled = canWithdraw;
        approvedRefundInput.Enabled = canReview || canRefund;
        refundMethodCombo.Enabled = canRefund;
        justificationInput.Enabled = canReview || canRefund || canWithdraw;
        detailsButton.Enabled = onRefundsTab ? rf != null : req != null;

        if (onRefundsTab)
        {
            if (rf == null)
            {
                summaryLabel.Text = "Select a refund record above to inspect settlement details.";
                detailsLabel.Text = "Refund payouts can be initiated from the Cancellation Requests tab once a request is Approved.";
            }
            else
            {
                summaryLabel.Text = $"{rf["refundReference"]} ({rf["jobReference"]} — {rf["recipientName"]}) | Amount: {RevCareTheme.FormatPeso(rf["amount"]?.ToString())} | Method: {rf["refundMethod"]}";
                detailsLabel.Text = $"Authorized by {rf["authorizedBy"]} on {RevCareTheme.FormatUtcTimestamp(rf["refundDateUtc"]?.ToString())} | Reason: {RevCareTheme.TruncatePreview(rf["reason"]?.ToString(), 96)}";
            }
            return;
        }

        if (req == null)
        {
            summaryLabel.Text = "Select a cancellation request above to review or process a refund.";
            detailsLabel.Text = "Tip: Double-click any row or click View Details to inspect full reason notes, incurred charges, and audit history.";
            return;
        }

        decimal rem = req["remainingRefundable"]?.GetValue<decimal>() ?? 0m;
        decimal prop = req["proposedRefund"]?.GetValue<decimal>() ?? 0m;
        decimal app = req["approvedRefund"]?.GetValue<decimal>() ?? prop;
        decimal incurred = req["incurredCharges"]?.GetValue<decimal>() ?? 0m;
        decimal paid = req["totalPaid"]?.GetValue<decimal>() ?? 0m;
        approvedRefundInput.Maximum = Math.Max(0m, rem);
        approvedRefundInput.Value = Math.Max(0m, Math.Min(app, approvedRefundInput.Maximum));

        summaryLabel.Text = $"{req["requestReference"]} ({req["jobReference"]} — {req["customerName"]}) | Status: {st} | Paid: ₱{paid:N2} | Incurred: ₱{incurred:N2} | Max Refundable: ₱{rem:N2}";
        string explanation = RevCareTheme.TruncatePreview(req["reasonExplanation"]?.ToString(), 90);
        string requestedAt = RevCareTheme.FormatUtcTimestamp(req["requestedAtUtc"]?.ToString());
        detailsLabel.Text = $"Vehicle: {req["vehicleDetails"] ?? "Not recorded"} | Requested by {req["requestedBy"]} ({requestedAt}) | Notes: {explanation}";
    }

    private void ShowSelectedDetails()
    {
        if (tabControl.SelectedTab == refundsTab)
        {
            var rf = SelectedRefund;
            if (rf == null) return;
            using var dlg = new TenantRecordDetailsDialogForm();
            dlg.BindDetails(
                "Refund Settlement Details",
                $"{rf["refundReference"]} — {rf["jobReference"]}",
                new (string, string)[]
                {
                    ("Refund Reference", rf["refundReference"]?.ToString() ?? ""),
                    ("Job Order", rf["jobReference"]?.ToString() ?? ""),
                    ("Recipient", rf["recipientName"]?.ToString() ?? ""),
                    ("Customer", rf["customerName"]?.ToString() ?? ""),
                    ("Amount", RevCareTheme.FormatPeso(rf["amount"]?.ToString())),
                    ("Refund Method", rf["refundMethod"]?.ToString() ?? ""),
                    ("Authorized By", rf["authorizedBy"]?.ToString() ?? ""),
                    ("Refund Date", RevCareTheme.FormatUtcTimestamp(rf["refundDateUtc"]?.ToString()))
                },
                rf["reason"]?.ToString() ?? "");
            dlg.ShowDialog(this);
            return;
        }

        var req = SelectedRequest;
        if (req == null) return;
        var notes = new List<string>();
        string reasonExp = req["reasonExplanation"]?.ToString() ?? "";
        string reviewJust = req["reviewJustification"]?.ToString() ?? "";
        if (!string.IsNullOrWhiteSpace(reasonExp)) notes.Add($"Reason Explanation:\r\n{reasonExp}");
        if (!string.IsNullOrWhiteSpace(reviewJust)) notes.Add($"Review / Audit Justification:\r\n{reviewJust}");

        using var details = new TenantRecordDetailsDialogForm();
        details.BindDetails(
            "Cancellation Request Details",
            $"{req["requestReference"]} — {req["jobReference"]}",
            new (string, string)[]
            {
                ("Request Reference", req["requestReference"]?.ToString() ?? ""),
                ("Job Order", req["jobReference"]?.ToString() ?? ""),
                ("Customer", req["customerName"]?.ToString() ?? ""),
                ("Vehicle", req["vehicleDetails"]?.ToString() ?? ""),
                ("Job Status", req["jobStatus"]?.ToString() ?? ""),
                ("Request Status", req["status"]?.ToString() ?? ""),
                ("Reason Category", req["reasonCategory"]?.ToString() ?? ""),
                ("Total Paid", RevCareTheme.FormatPeso(req["totalPaid"]?.ToString())),
                ("Incurred Charges", RevCareTheme.FormatPeso(req["incurredCharges"]?.ToString())),
                ("Proposed Refund", RevCareTheme.FormatPeso(req["proposedRefund"]?.ToString())),
                ("Approved Refund", req["approvedRefund"] != null ? RevCareTheme.FormatPeso(req["approvedRefund"]?.ToString()) : "Pending"),
                ("Total Refunded", RevCareTheme.FormatPeso(req["totalRefunded"]?.ToString())),
                ("Max Refundable", RevCareTheme.FormatPeso(req["remainingRefundable"]?.ToString())),
                ("Requested By", $"{req["requestedBy"]} ({RevCareTheme.FormatUtcTimestamp(req["requestedAtUtc"]?.ToString())})"),
                ("Reviewed By", string.IsNullOrWhiteSpace(req["reviewedBy"]?.ToString()) ? "Not reviewed yet" : $"{req["reviewedBy"]} ({RevCareTheme.FormatUtcTimestamp(req["reviewedAtUtc"]?.ToString())})")
            },
            string.Join("\r\n\r\n", notes));
        details.ShowDialog(this);
    }

    private async Task SendDecisionAsync(string action)
    {
        var req = SelectedRequest;
        if (req == null) return;
        string just = justificationInput.Text.Trim();
        if (just.Length < 4)
        {
            MessageBox.Show(this, "Enter a decision justification (at least 4 characters).", "Review", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            await api.Send("POST", $"crm/cancellations/{req["requestId"]}/decision", new JsonObject
            {
                ["action"] = action,
                ["justification"] = just,
                ["approvedRefundAmount"] = approvedRefundInput.Value
            });
            justificationInput.Clear();
            await ReloadAllAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Cancellation Decision", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task WithdrawAsync()
    {
        var req = SelectedRequest;
        if (req == null) return;
        string just = justificationInput.Text.Trim();
        if (just.Length < 4) just = "Withdrawn by workshop user.";
        try
        {
            await api.Send("POST", $"crm/cancellations/{req["requestId"]}/withdraw", new JsonObject
            {
                ["action"] = "Withdraw",
                ["justification"] = just
            });
            justificationInput.Clear();
            await ReloadAllAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Withdraw Request", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task RecordRefundAsync()
    {
        var req = SelectedRequest;
        if (req == null) return;
        string reason = justificationInput.Text.Trim();
        if (reason.Length < 4)
        {
            MessageBox.Show(this, "Enter a refund reason in Justification (at least 4 characters).", "Record Refund", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            await api.Send("POST", $"crm/job-orders/{req["jobOrderId"]}/refunds", new JsonObject
            {
                ["cancellationRequestId"] = req["requestId"]?.GetValue<int>(),
                ["amount"] = approvedRefundInput.Value,
                ["refundMethod"] = refundMethodCombo.SelectedItem?.ToString() ?? "Cash",
                ["recipientName"] = req["customerName"]?.ToString() ?? "Customer",
                ["reason"] = reason,
                ["submissionId"] = Guid.NewGuid().ToString()
            });
            justificationInput.Clear();
            await ReloadAllAsync();
            MessageBox.Show(this, "Authorized refund recorded cleanly.", "Refund Recorded", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Record Refund", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
