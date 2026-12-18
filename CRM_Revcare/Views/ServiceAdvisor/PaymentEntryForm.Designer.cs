namespace CRM_Revcare_;
partial class TenantPaymentForm
{
    private System.Windows.Forms.Panel billingCard;
    private System.Windows.Forms.Label billingHeaderLabel;
    private System.Windows.Forms.Label billingStatusBadge;
    private System.Windows.Forms.Label billingSummary;
    private System.Windows.Forms.Button depositButton, balanceButton;
    private System.Windows.Forms.FlowLayoutPanel billingActions;
    private System.Windows.Forms.Label jobOrderIdLabel;
    private System.Windows.Forms.ComboBox jobOrderIdInput;
    private System.Windows.Forms.Label paymentTypeLabel;
    private System.Windows.Forms.ComboBox paymentTypeInput;
    private System.Windows.Forms.Label amountPaidLabel;
    private System.Windows.Forms.TextBox amountPaidInput;
    private System.Windows.Forms.Label paymentMethodLabel;
    private System.Windows.Forms.ComboBox paymentMethodInput;
    private System.Windows.Forms.Label allowCustomerCreditLabel;
    private System.Windows.Forms.CheckBox allowCustomerCreditInput;
    private void InitializeComponent()
    {
        fieldsLayout.SuspendLayout();
        SuspendLayout();
        jobOrderIdLabel = new System.Windows.Forms.Label();
        jobOrderIdInput = new System.Windows.Forms.ComboBox();
        jobOrderIdLabel.Name = "jobOrderIdLabel"; jobOrderIdLabel.Text = "Job order *";
        jobOrderIdLabel.AutoSize = true; jobOrderIdLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        jobOrderIdInput.Name = "jobOrderId"; jobOrderIdInput.Dock = System.Windows.Forms.DockStyle.Fill;
        jobOrderIdInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        jobOrderIdInput.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        jobOrderIdInput.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems; jobOrderIdInput.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        jobOrderIdInput.DropDownWidth = 650;
        fieldsLayout.Controls.Add(jobOrderIdLabel, 0, 0); fieldsLayout.Controls.Add(jobOrderIdInput, 1, 0);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        paymentTypeLabel = new System.Windows.Forms.Label();
        paymentTypeInput = new System.Windows.Forms.ComboBox();
        paymentTypeLabel.Name = "paymentTypeLabel"; paymentTypeLabel.Text = "Payment type *";
        paymentTypeLabel.AutoSize = true; paymentTypeLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        paymentTypeInput.Name = "paymentType"; paymentTypeInput.Dock = System.Windows.Forms.DockStyle.Fill;
        paymentTypeInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        paymentTypeInput.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        paymentTypeInput.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems; paymentTypeInput.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        paymentTypeInput.DropDownWidth = 650;
        fieldsLayout.Controls.Add(paymentTypeLabel, 0, 1); fieldsLayout.Controls.Add(paymentTypeInput, 1, 1);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        amountPaidLabel = new System.Windows.Forms.Label();
        amountPaidInput = new System.Windows.Forms.TextBox();
        amountPaidLabel.Name = "amountPaidLabel"; amountPaidLabel.Text = "Amount paid *";
        amountPaidLabel.AutoSize = true; amountPaidLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        amountPaidInput.Name = "amountPaid"; amountPaidInput.Dock = System.Windows.Forms.DockStyle.Fill;
        amountPaidInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        amountPaidInput.PlaceholderText = "0.00";
        fieldsLayout.Controls.Add(amountPaidLabel, 0, 2); fieldsLayout.Controls.Add(amountPaidInput, 1, 2);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        paymentMethodLabel = new System.Windows.Forms.Label();
        paymentMethodInput = new System.Windows.Forms.ComboBox();
        paymentMethodLabel.Name = "paymentMethodLabel"; paymentMethodLabel.Text = "Payment method *";
        paymentMethodLabel.AutoSize = true; paymentMethodLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        paymentMethodInput.Name = "paymentMethod"; paymentMethodInput.Dock = System.Windows.Forms.DockStyle.Fill;
        paymentMethodInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        paymentMethodInput.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        paymentMethodInput.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems; paymentMethodInput.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        paymentMethodInput.DropDownWidth = 650;
        fieldsLayout.Controls.Add(paymentMethodLabel, 0, 3); fieldsLayout.Controls.Add(paymentMethodInput, 1, 3);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        allowCustomerCreditLabel = new System.Windows.Forms.Label();
        allowCustomerCreditInput = new System.Windows.Forms.CheckBox();
        allowCustomerCreditLabel.Name = "allowCustomerCreditLabel"; allowCustomerCreditLabel.Text = "Allow customer credit";
        allowCustomerCreditLabel.AutoSize = true; allowCustomerCreditLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        allowCustomerCreditInput.Name = "allowCustomerCredit"; allowCustomerCreditInput.Dock = System.Windows.Forms.DockStyle.Fill;
        allowCustomerCreditInput.Text = "Allow overpayment as customer store credit";
        allowCustomerCreditInput.Font = new System.Drawing.Font("Segoe UI", 8.75F);
        allowCustomerCreditInput.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105);
        allowCustomerCreditInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        fieldsLayout.Controls.Add(allowCustomerCreditLabel, 0, 4); fieldsLayout.Controls.Add(allowCustomerCreditInput, 1, 4);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        billingCard = new System.Windows.Forms.Panel
        {
            Dock = System.Windows.Forms.DockStyle.Top,
            Height = 152,
            BackColor = System.Drawing.Color.FromArgb(248, 250, 252),
            BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle,
            Padding = new System.Windows.Forms.Padding(12, 10, 12, 10),
            Margin = new System.Windows.Forms.Padding(3, 8, 3, 4)
        };
        var billingHdrRow = new System.Windows.Forms.Panel { Dock = System.Windows.Forms.DockStyle.Top, Height = 26, BackColor = System.Drawing.Color.Transparent };
        billingHeaderLabel = new System.Windows.Forms.Label
        {
            Text = "Job Billing Summary",
            Dock = System.Windows.Forms.DockStyle.Fill,
            TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
            Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold),
            ForeColor = System.Drawing.Color.FromArgb(15, 23, 42)
        };
        billingStatusBadge = new System.Windows.Forms.Label
        {
            Text = "—",
            Dock = System.Windows.Forms.DockStyle.Right,
            AutoSize = true,
            Padding = new System.Windows.Forms.Padding(8, 3, 8, 3),
            TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
            Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold),
            BackColor = System.Drawing.Color.FromArgb(226, 232, 240),
            ForeColor = System.Drawing.Color.FromArgb(51, 65, 85)
        };
        billingHdrRow.Controls.Add(billingHeaderLabel);
        billingHdrRow.Controls.Add(billingStatusBadge);

        billingSummary = new System.Windows.Forms.Label
        {
            Name = "billingSummary",
            Dock = System.Windows.Forms.DockStyle.Fill,
            Padding = new System.Windows.Forms.Padding(0, 6, 0, 4),
            Font = new System.Drawing.Font("Segoe UI", 9F),
            ForeColor = System.Drawing.Color.FromArgb(51, 65, 85),
            Text = "Select a job to view its billing summary."
        };

        billingActions = new System.Windows.Forms.FlowLayoutPanel
        {
            Dock = System.Windows.Forms.DockStyle.Bottom,
            Height = 34,
            FlowDirection = System.Windows.Forms.FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = System.Drawing.Color.Transparent
        };
        depositButton = new System.Windows.Forms.Button { Text = "Fill 50% Deposit", Size = new System.Drawing.Size(136, 30), Margin = new System.Windows.Forms.Padding(0, 0, 8, 0) };
        balanceButton = new System.Windows.Forms.Button { Text = "Fill Remaining Balance", Size = new System.Drawing.Size(164, 30) };
        RevCareTheme.StyleSecondaryButton(depositButton);
        RevCareTheme.StylePrimaryButton(balanceButton);
        billingActions.Controls.Add(depositButton);
        billingActions.Controls.Add(balanceButton);

        billingCard.Controls.Add(billingSummary);
        billingCard.Controls.Add(billingActions);
        billingCard.Controls.Add(billingHdrRow);

        fieldsLayout.Controls.Add(billingCard, 0, 5);
        fieldsLayout.SetColumnSpan(billingCard, 2);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        fieldsLayout.RowCount = 6;
        Text = "RevCare Auto Hub CRM";
        fieldsLayout.ResumeLayout(false); fieldsLayout.PerformLayout();
        ResumeLayout(false);
    }
}

