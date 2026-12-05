#nullable enable
using System;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal sealed partial class InsurancePaymentDialogForm : Form
{
    private readonly TenantApiClient api;
    private readonly string claimRef;
    private readonly Guid submissionId = Guid.NewGuid();
    private bool saving;

    public string ResultMessage { get; private set; } = "";

    public InsurancePaymentDialogForm() : this(null!, new JsonObject()) { }

    public InsurancePaymentDialogForm(TenantApiClient api, JsonObject claimRow)
    {
        this.api = api;
        claimRef = claimRow["claimReference"]?.ToString() ?? "";
        InitializeComponent();

        RevCareTheme.StyleCompletionButton(submitButton);
        RevCareTheme.StyleSecondaryButton(cancelButton);

        string provider = claimRow["providerName"]?.ToString() ?? "Provider";
        string jobRef = claimRow["jobReference"]?.ToString() ?? $"JO-{claimRow["jobOrderId"]}";
        decimal approvedCov = claimRow["approvedCoverage"]?.GetValue<decimal>() ?? 0m;
        decimal received = claimRow["actualReceivedPayments"]?.GetValue<decimal>() ?? 0m;
        decimal remaining = claimRow["remainingCoverage"]?.GetValue<decimal>() ?? Math.Max(0m, approvedCov - received);

        titleLabel.Text = $"Insurer Remittance — {claimRef}";
        summaryLabel.Text = $"{provider}   •   {jobRef}\r\nApproved: ₱{approvedCov:N2}   |   Received: ₱{received:N2}   |   Remaining Coverage: ₱{remaining:N2}";

        if (remaining > 0m)
            amountInput.Text = remaining.ToString("F2", CultureInfo.InvariantCulture);

        NumericInputValidator.Attach(amountInput, NumericInputKind.DecimalCurrency, "Amount paid", msg => errorLabel.Text = msg ?? "");
        submitButton.Click += async (_, _) => await SubmitPaymentAsync();
    }

    private async Task SubmitPaymentAsync()
    {
        if (saving || api == null || string.IsNullOrWhiteSpace(claimRef)) return;
        errorLabel.Text = "";

        string? amtErr = NumericInputValidator.GetValidationError(amountInput.Text, "Amount paid", NumericInputKind.DecimalCurrency, required: true);
        if (amtErr != null) { errorLabel.Text = amtErr; amountInput.Focus(); return; }
        if (!decimal.TryParse(amountInput.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amt) || amt <= 0m)
        {
            errorLabel.Text = "Amount paid must be greater than zero.";
            amountInput.Focus();
            return;
        }

        saving = true;
        submitButton.Enabled = false;
        try
        {
            var res = await api.Send("POST", $"crm/insurance/{Uri.EscapeDataString(claimRef)}/record-payment", new JsonObject
            {
                ["amountPaid"] = amt,
                ["paymentMethod"] = methodInput.SelectedItem?.ToString() ?? "Bank Transfer",
                ["referenceNotes"] = notesInput.Text.Trim(),
                ["submissionId"] = submissionId.ToString()
            }) as JsonObject;

            string receiptRef = res?["receiptReference"]?.ToString() ?? "";
            ResultMessage = $"Insurance remittance recorded: {receiptRef} (₱{amt:N2} for {claimRef})";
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
