#nullable enable
using System;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal sealed partial class InsuranceReviewDialogForm : Form
{
    private readonly TenantApiClient api;
    private readonly string claimRef;
    private bool saving;

    public string ResultMessage { get; private set; } = "";

    public InsuranceReviewDialogForm() : this(null!, new JsonObject()) { }

    public InsuranceReviewDialogForm(TenantApiClient api, JsonObject claimRow)
    {
        this.api = api;
        claimRef = claimRow["claimReference"]?.ToString() ?? "";
        InitializeComponent();

        RevCareTheme.StylePrimaryButton(submitButton);
        RevCareTheme.StyleSecondaryButton(cancelButton);

        string provider = claimRow["providerName"]?.ToString() ?? "Provider";
        string jobRef = claimRow["jobReference"]?.ToString() ?? $"JO-{claimRow["jobOrderId"]}";
        string cust = claimRow["customerName"]?.ToString() ?? "Customer";
        decimal reqCov = claimRow["requestedCoverage"]?.GetValue<decimal>() ?? 0m;
        decimal custDed = claimRow["customerResponsibility"]?.GetValue<decimal>() ?? 0m;

        titleLabel.Text = $"Review Claim {claimRef}";
        summaryLabel.Text = $"{provider}   •   {jobRef} ({cust})\r\nRequested Coverage: ₱{reqCov:N2}   •   Initial Deductible: ₱{custDed:N2}";

        approvedCovInput.Text = reqCov > 0m ? reqCov.ToString("F2", CultureInfo.InvariantCulture) : "0.00";
        customerRespInput.Text = custDed.ToString("F2", CultureInfo.InvariantCulture);
        approvalRefInput.Text = claimRef;

        NumericInputValidator.Attach(approvedCovInput, NumericInputKind.DecimalCurrency, "Approved coverage", msg => errorLabel.Text = msg ?? "");
        NumericInputValidator.Attach(customerRespInput, NumericInputKind.DecimalCurrency, "Customer deductible", msg => errorLabel.Text = msg ?? "");

        approvedCovInput.TextChanged += (_, _) => UpdateSplitPreview();
        customerRespInput.TextChanged += (_, _) => UpdateSplitPreview();
        approveRadio.CheckedChanged += (_, _) => UpdateModeUi();
        declineRadio.CheckedChanged += (_, _) => UpdateModeUi();
        submitButton.Click += async (_, _) => await SubmitReviewAsync();

        UpdateSplitPreview();
        UpdateModeUi();
    }

    private void UpdateSplitPreview()
    {
        decimal.TryParse(approvedCovInput.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal app);
        decimal.TryParse(customerRespInput.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal ded);
        decimal ins = Math.Max(0m, app - Math.Max(0m, ded));
        insurerRespValue.Text = $"₱{ins:N2}";
    }

    private void UpdateModeUi()
    {
        bool approve = approveRadio.Checked;
        approvedCovLabel.Visible = approvedCovInput.Visible = approve;
        customerRespLabel.Visible = customerRespInput.Visible = approve;
        insurerRespLabel.Visible = insurerRespValue.Visible = approve;
        approvalRefLabel.Visible = approvalRefInput.Visible = approve;
        policyNoteLabel.Visible = approve;

        reasonNotesLabel.Text = approve ? "Approval Notes" : "Decline Reason *";
        reasonNotesInput.PlaceholderText = approve
            ? "Optional approval scope or conditions..."
            : "Explain why the insurance provider declined the claim...";
        submitButton.Text = approve ? "Approve Claim" : "Decline Claim";
        if (approve) RevCareTheme.StylePrimaryButton(submitButton);
        else RevCareTheme.StyleDangerButton(submitButton);
        errorLabel.Text = "";
    }

    private async Task SubmitReviewAsync()
    {
        if (saving || api == null || string.IsNullOrWhiteSpace(claimRef)) return;
        errorLabel.Text = "";

        saving = true;
        submitButton.Enabled = false;
        try
        {
            string encodedRef = Uri.EscapeDataString(claimRef);
            if (approveRadio.Checked)
            {
                string? covErr = NumericInputValidator.GetValidationError(approvedCovInput.Text, "Approved coverage", NumericInputKind.DecimalCurrency, required: true);
                if (covErr != null) { errorLabel.Text = covErr; approvedCovInput.Focus(); return; }
                if (!decimal.TryParse(approvedCovInput.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal appCov) || appCov <= 0m)
                {
                    errorLabel.Text = "Approved coverage must be greater than zero.";
                    approvedCovInput.Focus();
                    return;
                }

                string? dedErr = NumericInputValidator.GetValidationError(customerRespInput.Text, "Customer deductible", NumericInputKind.DecimalCurrency, required: false);
                if (dedErr != null) { errorLabel.Text = dedErr; customerRespInput.Focus(); return; }
                decimal.TryParse(customerRespInput.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal ded);

                await api.Send("POST", $"crm/insurance/{encodedRef}/approve", new JsonObject
                {
                    ["approvedCoverage"] = appCov,
                    ["customerResponsibility"] = ded,
                    ["approvalReference"] = approvalRefInput.Text.Trim(),
                    ["notes"] = reasonNotesInput.Text.Trim()
                });
                ResultMessage = $"Insurance claim approved: {claimRef} (₱{appCov:N2} coverage)";
            }
            else
            {
                string reason = reasonNotesInput.Text.Trim();
                if (string.IsNullOrWhiteSpace(reason))
                {
                    errorLabel.Text = "Decline reason is required.";
                    reasonNotesInput.Focus();
                    return;
                }

                await api.Send("POST", $"crm/insurance/{encodedRef}/decline", new JsonObject
                {
                    ["reason"] = reason
                });
                ResultMessage = $"Insurance claim declined: {claimRef}";
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            errorLabel.Text = ex.Message;
        }
        finally
        {
            saving = false;
            submitButton.Enabled = true;
        }
    }
}
