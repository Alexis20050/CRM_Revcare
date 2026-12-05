#nullable enable
using System;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal sealed partial class TenantJobCancellationDialogForm : Form
{
    private readonly TenantApiClient api;
    private readonly int jobOrderId;
    private bool canDirectCancel;
    private bool requiresReview;
    private bool isBlocked;
    private decimal remainingRefundable;

    public TenantJobCancellationDialogForm() : this(null!, 0) { }

    public TenantJobCancellationDialogForm(TenantApiClient api, int jobOrderId)
    {
        InitializeComponent();
        this.api = api;
        this.jobOrderId = jobOrderId;

        RevCareTheme.StyleDangerButton(directCancelButton);
        RevCareTheme.StylePrimaryButton(submitReviewButton);
        RevCareTheme.StyleSecondaryButton(manageReviewButton);
        RevCareTheme.StyleSecondaryButton(closeButton);

        directCancelButton.Click += async (_, _) => await SubmitCancellationAsync();
        submitReviewButton.Click += async (_, _) => await SubmitCancellationAsync();
        manageReviewButton.Click += (_, _) =>
        {
            using var reviewDlg = new TenantCancellationReviewDialogForm(api);
            reviewDlg.ShowDialog(this);
            _ = LoadEligibilityAsync();
        };

        Shown += async (_, _) => await LoadEligibilityAsync();
    }

    private async Task LoadEligibilityAsync()
    {
        if (api == null || jobOrderId <= 0) return;
        try
        {
            var data = await api.Send("GET", $"crm/job-orders/{jobOrderId}/cancellation-eligibility");
            if (data == null) return;

            string jobRef = data["jobReference"]?.ToString() ?? $"JO-{jobOrderId:D6}";
            string cust = data["customerName"]?.ToString() ?? "Customer";
            string veh = data["vehicleDetails"]?.ToString() ?? "Unknown vehicle";
            string stage = data["jobStatus"]?.ToString() ?? "";

            titleLabel.Text = $"Cancellation & Policy — {jobRef}";
            subtitleLabel.Text = $"{cust}  |  {veh}  |  Status: {stage}";

            canDirectCancel = data["canDirectCancel"]?.GetValue<bool>() ?? false;
            requiresReview = data["requiresReview"]?.GetValue<bool>() ?? false;
            isBlocked = data["isBlocked"]?.GetValue<bool>() ?? false;
            decimal totalPaid = data["totalPaid"]?.GetValue<decimal>() ?? 0m;
            decimal totalRefunded = data["totalRefunded"]?.GetValue<decimal>() ?? 0m;
            remainingRefundable = data["remainingRefundable"]?.GetValue<decimal>() ?? 0m;
            string estText = data["totalEstimatedCost"] != null
                ? $"₱{data["totalEstimatedCost"]!.GetValue<decimal>():N2}"
                : "Not available";

            financialLabel.Text = $"Estimate: {estText}   |   Paid: ₱{totalPaid:N2}   |   Refunded: ₱{totalRefunded:N2}   |   Max Refundable: ₱{remainingRefundable:N2}";
            eligibilityLabel.Text = data["statusExplanation"]?.ToString() ?? "";
            eligibilityBanner.BackColor = isBlocked
                ? RevCareTheme.DangerBg
                : canDirectCancel ? RevCareTheme.SuccessBg : RevCareTheme.WarningBg;

            var policy = data["policy"];
            bool accepted = policy?["termsAccepted"]?.GetValue<bool>() ?? false;
            string ver = policy?["version"]?.ToString() ?? "v1.0";
            string pTitle = policy?["title"]?.ToString() ?? "Standard Terms & Cancellation Policy";
            var sb = new StringBuilder();
            sb.AppendLine($"Policy Version: {ver} ({pTitle})  |  Customer Acceptance: {(accepted ? "ACCEPTED" : "Pending Acceptance")}");
            if (policy?["terms"] is JsonArray clauses)
            {
                foreach (var c in clauses) sb.AppendLine($"• {c}");
            }
            policyBox.Text = sb.ToString();

            categoryCombo.Items.Clear();
            if (data["reasonCategories"] is JsonArray cats)
            {
                foreach (var c in cats) categoryCombo.Items.Add(c?.ToString() ?? "");
                if (categoryCombo.Items.Count > 0) categoryCombo.SelectedIndex = 0;
            }

            var existingReq = data["existingRequest"];
            bool hasExisting = existingReq != null;

            proposedRefundInput.Maximum = Math.Max(0m, remainingRefundable);
            proposedRefundInput.Value = Math.Min(remainingRefundable, proposedRefundInput.Maximum);

            categoryCombo.Enabled = !isBlocked && !hasExisting;
            explanationBox.Enabled = !isBlocked && !hasExisting;
            incurredLabel.Visible = incurredInput.Visible = requiresReview && !hasExisting;
            refundLabel.Visible = proposedRefundInput.Visible = requiresReview && !hasExisting;

            directCancelButton.Visible = canDirectCancel && !hasExisting;
            submitReviewButton.Visible = requiresReview && !isBlocked && !hasExisting;
            manageReviewButton.Visible = (requiresReview || hasExisting) && (api.Has("Payments.Correct") || api.Has("Jobs.Manage"));

            if (hasExisting)
            {
                string reqStatus = existingReq!["status"]?.ToString() ?? "";
                eligibilityLabel.Text += $"  (Request #{existingReq["requestId"]} — {reqStatus})";
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Failed to evaluate cancellation: " + ex.Message, "Cancellation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task SubmitCancellationAsync()
    {
        string reasonCat = categoryCombo.SelectedItem?.ToString() ?? "";
        string explanation = explanationBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(reasonCat) || explanation.Length < 4)
        {
            MessageBox.Show(this, "Please choose a cancellation reason and enter a clear explanation (at least 4 characters).", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var res = await api.Send("POST", $"crm/job-orders/{jobOrderId}/cancel", new JsonObject
            {
                ["reasonCategory"] = reasonCat,
                ["explanation"] = explanation,
                ["incurredCharges"] = incurredInput.Value,
                ["proposedRefund"] = proposedRefundInput.Value
            });

            bool direct = res?["directCancelled"]?.GetValue<bool>() ?? false;
            MessageBox.Show(this,
                direct
                    ? "Job Order has been cancelled directly and unfinished tasks closed."
                    : "Cancellation request submitted for authorized Owner / Manager review.",
                "Job Order Cancellation",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Cancellation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
