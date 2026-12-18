namespace CRM_Revcare_;

public partial class TenantPaymentForm : TenantEntryForm
{
    public TenantPaymentForm()
    {
        InitializeComponent();
        amountPaidInput.KeyPress += (s, e) =>
        {
            if (char.IsControl(e.KeyChar)) return;
            if (char.IsDigit(e.KeyChar)) return;
            if (e.KeyChar == '.' && !amountPaidInput.Text.Contains('.')) return;
            e.Handled = true;
        };
    }

    internal void ConfigureBilling(
        System.Text.Json.Nodes.JsonArray jobs,
        string existingJobId = null,
        bool lockJobSelectorOnly = false,
        decimal? prefillDepositAmount = null)
    {
        bool readOnlyMode = existingJobId != null && !lockJobSelectorOnly;
        if (readOnlyMode)
        {
            amountPaidInput.ReadOnly = true;
            jobOrderIdInput.Enabled = paymentTypeInput.Enabled = paymentMethodInput.Enabled = false;
            allowCustomerCreditInput.Enabled = false;
            ShowReadOnlyReceipt();
        }
        else if (existingJobId != null && lockJobSelectorOnly)
        {
            jobOrderIdInput.Enabled = false;
        }

        System.Text.Json.Nodes.JsonNode SelectedJob()
        {
            var choice = jobOrderIdInput.SelectedItem as TenantChoice;
            string id = existingJobId ?? choice?.Value?.ToString();
            foreach (var job in jobs) if (job["jobOrderId"]?.ToString() == id) return job;
            return null;
        }

        void RefreshSummary()
        {
            var job = SelectedJob();
            bool hasEstimate = job?["totalEstimatedCost"] != null && (job["totalEstimatedCost"]?.GetValue<decimal>() ?? 0m) > 0m;
            bool isCancelled = string.Equals(job?["status"]?.ToString(), "Cancelled", System.StringComparison.OrdinalIgnoreCase);
            decimal? balance = job?["collectibleBalance"]?.GetValue<decimal>() ?? job?["outstandingBalance"]?.GetValue<decimal>();
            depositButton.Enabled = !readOnlyMode && !isCancelled && hasEstimate && (balance ?? 0m) > 0m;
            balanceButton.Enabled = !readOnlyMode && !isCancelled && hasEstimate && (balance ?? 0m) > 0m;

            if (job == null)
            {
                billingHeaderLabel.Text = "Job Billing Summary";
                billingStatusBadge.Text = "No Job Selected";
                billingStatusBadge.BackColor = System.Drawing.Color.FromArgb(226, 232, 240);
                billingStatusBadge.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105);
                billingSummary.Text = "Select a job order above to view estimate, required deposit, and collectible balance.";
                return;
            }
            var total = job["totalEstimatedCost"]?.GetValue<decimal>();
            decimal validPaid = job["totalPaid"]?.GetValue<decimal>() ?? 0m;
            decimal netPaid = job["netPaid"]?.GetValue<decimal>() ?? validPaid;
            decimal requiredDep = job["requiredDeposit"]?.GetValue<decimal>()
                ?? (total.HasValue ? System.Math.Round(total.Value * 0.5m, 2, System.MidpointRounding.AwayFromZero) : 0m);
            decimal remainingDep = job["remainingDeposit"]?.GetValue<decimal>()
                ?? System.Math.Max(0m, requiredDep - netPaid);
            string state = job["billingStatusDisplay"]?.ToString()
                ?? (total == null ? "Estimate required" : balance == 0 ? "Fully paid" : netPaid > 0 ? "Partially paid" : "Unpaid");
            string balText = balance.HasValue ? $"₱{balance.Value:N2}" : "Estimate required";

            billingHeaderLabel.Text = $"Job Order #{job["jobOrderId"]} ({job["status"]})";
            billingStatusBadge.Text = state;
            bool isSettled = string.Equals(state, "Fully paid", System.StringComparison.OrdinalIgnoreCase) || string.Equals(state, "Paid in Full", System.StringComparison.OrdinalIgnoreCase) || balance == 0m;
            billingStatusBadge.BackColor = isCancelled
                ? System.Drawing.Color.FromArgb(254, 226, 226)
                : isSettled
                    ? System.Drawing.Color.FromArgb(220, 252, 231)
                    : System.Drawing.Color.FromArgb(254, 243, 199);
            billingStatusBadge.ForeColor = isCancelled
                ? System.Drawing.Color.FromArgb(185, 28, 28)
                : isSettled
                    ? System.Drawing.Color.FromArgb(21, 128, 61)
                    : System.Drawing.Color.FromArgb(180, 83, 9);

            billingSummary.Text = $"Estimate: ₱{total ?? 0m:N2}   •   Required 50% Deposit: ₱{requiredDep:N2}   •   Net Paid: ₱{netPaid:N2}\n"
                + $"Remaining Deposit: ₱{remainingDep:N2}   •   Collectible Balance: {balText}";

            if (isCancelled || balance == 0m) depositButton.Enabled = balanceButton.Enabled = false;
            else if (remainingDep <= 0m) depositButton.Enabled = false;
        }

        jobOrderIdInput.SelectedIndexChanged += (_, _) => RefreshSummary();
        depositButton.Click += (_, _) =>
        {
            var job = SelectedJob(); if (job?["totalEstimatedCost"] == null) return;
            decimal netPaid = job["netPaid"]?.GetValue<decimal>() ?? job["totalPaid"]?.GetValue<decimal>() ?? 0m;
            decimal required = System.Math.Max(0, decimal.Round(job["totalEstimatedCost"].GetValue<decimal>() * .5m, 2, System.MidpointRounding.AwayFromZero) - netPaid);
            amountPaidInput.Text = required.ToString("F2");
            paymentTypeInput.Text = "Downpayment";
        };
        balanceButton.Click += (_, _) =>
        {
            var job = SelectedJob();
            var bal = job?["collectibleBalance"]?.GetValue<decimal>() ?? job?["outstandingBalance"]?.GetValue<decimal>();
            if (bal.HasValue)
            {
                amountPaidInput.Text = bal.Value.ToString("F2");
                paymentTypeInput.Text = "Balance Settlement";
            }
        };
        RefreshSummary();

        if (!readOnlyMode && prefillDepositAmount.HasValue && prefillDepositAmount.Value > 0m)
        {
            amountPaidInput.Text = prefillDepositAmount.Value.ToString("F2");
            if (string.IsNullOrWhiteSpace(paymentTypeInput.Text))
                paymentTypeInput.Text = "Downpayment";
            if (string.IsNullOrWhiteSpace(paymentMethodInput.Text) && paymentMethodInput.Items.Count > 0)
                paymentMethodInput.SelectedIndex = 0;
        }
    }
}
