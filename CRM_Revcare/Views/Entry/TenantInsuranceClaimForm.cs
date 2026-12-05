#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;
using crm.domain.entities;

namespace CRM_Revcare_;

internal sealed partial class TenantInsuranceClaimForm : Form
{
    private readonly TenantApiClient api;
    private readonly int? initialJobOrderId;
    private readonly Dictionary<string, JsonObject> jobMap = new(StringComparer.Ordinal);
    private bool saving;

    public string? CreatedClaimRef { get; private set; }

    public TenantInsuranceClaimForm() : this(null!, null) { }

    public TenantInsuranceClaimForm(TenantApiClient api, int? initialJobOrderId = null)
    {
        this.api = api;
        this.initialJobOrderId = initialJobOrderId;
        InitializeComponent();

        RevCareTheme.StylePrimaryButton(saveButton);
        RevCareTheme.StyleSecondaryButton(cancelButton);

        NumericInputValidator.Attach(requestedCoverageInput, NumericInputKind.DecimalCurrency, "Requested coverage", msg => errorLabel.Text = msg ?? "");
        NumericInputValidator.Attach(deductibleInput, NumericInputKind.DecimalCurrency, "Customer deductible", msg => errorLabel.Text = msg ?? "");

        jobOrderInput.SelectedIndexChanged += (_, _) => OnJobSelected();
        saveButton.Click += async (_, _) => await SaveClaimAsync();
        Shown += async (_, _) => await LoadJobsAsync();
    }

    private async Task LoadJobsAsync()
    {
        if (api == null) return;
        try
        {
            var jobs = (await api.Send("GET", "crm/job-orders"))?.AsArray();
            var customers = (await api.Send("GET", "crm/customers?includeArchived=true"))?.AsArray()
                ?.OfType<JsonObject>()
                .ToDictionary(c => c["customerId"]?.ToString() ?? "", c => c["fullName"]?.ToString() ?? "Customer")
                ?? new Dictionary<string, string>();

            var choices = new List<TenantChoice> { new("-- Select an active Job Order --", null) };
            jobMap.Clear();

            if (jobs != null)
            {
                foreach (var j in jobs.OfType<JsonObject>())
                {
                    string status = j["status"]?.ToString() ?? "";
                    if (string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase)) continue;
                    string jid = j["jobOrderId"]?.ToString() ?? "";
                    if (string.IsNullOrWhiteSpace(jid)) continue;

                    jobMap[jid] = j;
                    string cid = j["customerId"]?.ToString() ?? "";
                    string custName = customers.TryGetValue(cid, out var nm) ? nm : "Customer";
                    string veh = j["vehicleDisplay"]?.ToString() ?? j["vehicleDetails"]?.ToString() ?? "";
                    decimal est = j["totalEstimatedCost"]?.GetValue<decimal>() ?? 0m;
                    string jobRef = int.TryParse(jid, out int jnum) ? RecordReference.JobOrder(jnum) : $"JO-{jid}";
                    choices.Add(new TenantChoice($"{jobRef} - {custName} - {veh} (Est: ₱{est:N2})", JsonValue.Create(int.Parse(jid))));
                }
            }

            jobOrderInput.DisplayMember = "Label";
            jobOrderInput.DataSource = choices;
            if (!initialJobOrderId.HasValue)
                SearchableComboBoxHelper.Attach(this, jobOrderInput, choices, "Search by job reference, customer, or vehicle...");

            if (initialJobOrderId.HasValue)
            {
                var match = choices.FirstOrDefault(c => c.Value?.ToString() == initialJobOrderId.Value.ToString());
                if (match != null) jobOrderInput.SelectedItem = match;
                jobOrderInput.Enabled = false;
            }
            else if (choices.Count > 0)
            {
                jobOrderInput.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            errorLabel.Text = "Could not load Job Orders: " + ex.Message;
        }
    }

    private void OnJobSelected()
    {
        var choice = jobOrderInput.SelectedItem as TenantChoice;
        string jid = choice?.Value?.ToString() ?? "";
        if (string.IsNullOrWhiteSpace(jid) || !jobMap.TryGetValue(jid, out var job))
        {
            jobSummaryLabel.Text = "Select a Job Order to preview estimate and customer details.";
            return;
        }

        decimal est = job["totalEstimatedCost"]?.GetValue<decimal>() ?? 0m;
        decimal paid = job["totalPaid"]?.GetValue<decimal>() ?? 0m;
        decimal bal = job["outstandingBalance"]?.GetValue<decimal>() ?? Math.Max(0m, est - paid);
        string status = job["status"]?.ToString() ?? "";
        jobSummaryLabel.Text = $"Status: {status}  |  Estimate: ₱{est:N2}  |  Paid: ₱{paid:N2}  |  Open Balance: ₱{bal:N2}";

        if (string.IsNullOrWhiteSpace(requestedCoverageInput.Text) && est > 0m)
            requestedCoverageInput.Text = est.ToString("F2", CultureInfo.InvariantCulture);
    }

    private async Task SaveClaimAsync()
    {
        if (saving || api == null) return;
        errorLabel.Text = "";

        var choice = jobOrderInput.SelectedItem as TenantChoice;
        if (choice?.Value == null || !int.TryParse(choice.Value.ToString(), out int jobOrderId))
        {
            errorLabel.Text = "Please select an active Job Order.";
            return;
        }

        string provider = providerInput.Text.Trim();
        string claimRef = claimRefInput.Text.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(provider))
        {
            errorLabel.Text = "Insurance provider name is required.";
            providerInput.Focus();
            return;
        }
        if (string.IsNullOrWhiteSpace(claimRef))
        {
            errorLabel.Text = "Claim reference is required.";
            claimRefInput.Focus();
            return;
        }

        string? covErr = NumericInputValidator.GetValidationError(requestedCoverageInput.Text, "Requested coverage", NumericInputKind.DecimalCurrency, required: true);
        if (covErr != null) { errorLabel.Text = covErr; requestedCoverageInput.Focus(); return; }
        if (!decimal.TryParse(requestedCoverageInput.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal requestedCov) || requestedCov <= 0m)
        {
            errorLabel.Text = "Requested coverage must be greater than zero.";
            requestedCoverageInput.Focus();
            return;
        }

        decimal deductible = 0m;
        if (!string.IsNullOrWhiteSpace(deductibleInput.Text))
        {
            string? dedErr = NumericInputValidator.GetValidationError(deductibleInput.Text, "Customer deductible", NumericInputKind.DecimalCurrency, required: false);
            if (dedErr != null) { errorLabel.Text = dedErr; deductibleInput.Focus(); return; }
            decimal.TryParse(deductibleInput.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out deductible);
        }

        saving = true;
        saveButton.Enabled = false;
        try
        {
            await api.Send("POST", "crm/insurance", new JsonObject
            {
                ["providerName"] = provider,
                ["claimReference"] = claimRef,
                ["jobOrderId"] = jobOrderId,
                ["requestedCoverage"] = requestedCov,
                ["customerDeductible"] = deductible,
                ["notes"] = notesInput.Text.Trim()
            });

            CreatedClaimRef = claimRef;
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
            saveButton.Enabled = true;
        }
    }
}
