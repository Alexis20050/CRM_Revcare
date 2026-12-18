namespace CRM_Revcare_;
partial class TenantInquiryForm
{
    private System.Windows.Forms.Label customerIdLabel;
    private System.Windows.Forms.ComboBox customerIdInput;
    private System.Windows.Forms.Label customerNameLabel;
    private System.Windows.Forms.TextBox customerNameInput;
    private System.Windows.Forms.Label contactNumberLabel;
    private System.Windows.Forms.TextBox contactNumberInput;
    private System.Windows.Forms.Label inquiryPlatformLabel;
    private System.Windows.Forms.ComboBox inquiryPlatformInput;
    private System.Windows.Forms.Label vehicleDetailsLabel;
    private System.Windows.Forms.TextBox vehicleDetailsInput;
    private System.Windows.Forms.Label messageDetailsLabel;
    private System.Windows.Forms.TextBox messageDetailsInput;
    private System.Windows.Forms.Label statusLabel;
    private System.Windows.Forms.ComboBox statusInput;
    private void InitializeComponent()
    {
        fieldsLayout.SuspendLayout();
        SuspendLayout();
        customerIdLabel = new System.Windows.Forms.Label();
        customerIdInput = new System.Windows.Forms.ComboBox();
        customerIdLabel.Name = "customerIdLabel"; customerIdLabel.Text = "Existing customer";
        customerIdLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold); customerIdLabel.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
        customerIdLabel.AutoSize = true; customerIdLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        customerIdInput.Name = "customerId"; customerIdInput.Dock = System.Windows.Forms.DockStyle.Fill;
        customerIdInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        customerIdInput.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        customerIdInput.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems; customerIdInput.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        customerIdInput.DropDownWidth = 650;
        fieldsLayout.Controls.Add(customerIdLabel, 0, 0); fieldsLayout.Controls.Add(customerIdInput, 1, 0);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        customerNameLabel = new System.Windows.Forms.Label();
        customerNameInput = new System.Windows.Forms.TextBox();
        customerNameLabel.Name = "customerNameLabel"; customerNameLabel.Text = "Lead / Customer name";
        customerNameLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold); customerNameLabel.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
        customerNameLabel.AutoSize = true; customerNameLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        customerNameInput.Name = "customerName"; customerNameInput.Dock = System.Windows.Forms.DockStyle.Fill;
        customerNameInput.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        customerNameInput.PlaceholderText = "Required if not selecting an existing customer";
        customerNameInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        fieldsLayout.Controls.Add(customerNameLabel, 0, 1); fieldsLayout.Controls.Add(customerNameInput, 1, 1);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        contactNumberLabel = new System.Windows.Forms.Label();
        contactNumberInput = new System.Windows.Forms.TextBox();
        contactNumberLabel.Name = "contactNumberLabel"; contactNumberLabel.Text = "Contact number";
        contactNumberLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold); contactNumberLabel.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
        contactNumberLabel.AutoSize = true; contactNumberLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        contactNumberInput.Name = "contactNumber"; contactNumberInput.Dock = System.Windows.Forms.DockStyle.Fill;
        contactNumberInput.MaxLength = 11;
        contactNumberInput.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        contactNumberInput.PlaceholderText = "e.g., 09171234567";
        contactNumberInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        fieldsLayout.Controls.Add(contactNumberLabel, 0, 2); fieldsLayout.Controls.Add(contactNumberInput, 1, 2);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        inquiryPlatformLabel = new System.Windows.Forms.Label();
        inquiryPlatformInput = new System.Windows.Forms.ComboBox();
        inquiryPlatformLabel.Name = "inquiryPlatformLabel"; inquiryPlatformLabel.Text = "Source platform *";
        inquiryPlatformLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold); inquiryPlatformLabel.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
        inquiryPlatformLabel.AutoSize = true; inquiryPlatformLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        inquiryPlatformInput.Name = "inquiryPlatform"; inquiryPlatformInput.Dock = System.Windows.Forms.DockStyle.Fill;
        inquiryPlatformInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        inquiryPlatformInput.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        inquiryPlatformInput.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems; inquiryPlatformInput.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        inquiryPlatformInput.DropDownWidth = 650;
        fieldsLayout.Controls.Add(inquiryPlatformLabel, 0, 3); fieldsLayout.Controls.Add(inquiryPlatformInput, 1, 3);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        vehicleDetailsLabel = new System.Windows.Forms.Label();
        vehicleDetailsInput = new System.Windows.Forms.TextBox();
        vehicleDetailsLabel.Name = "vehicleDetailsLabel"; vehicleDetailsLabel.Text = "Vehicle details";
        vehicleDetailsLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold); vehicleDetailsLabel.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
        vehicleDetailsLabel.AutoSize = true; vehicleDetailsLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        vehicleDetailsInput.Name = "vehicleDetails"; vehicleDetailsInput.Dock = System.Windows.Forms.DockStyle.Fill;
        vehicleDetailsInput.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        vehicleDetailsInput.PlaceholderText = "e.g., 2021 Toyota Vios (Optional)";
        vehicleDetailsInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        fieldsLayout.Controls.Add(vehicleDetailsLabel, 0, 4); fieldsLayout.Controls.Add(vehicleDetailsInput, 1, 4);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        messageDetailsLabel = new System.Windows.Forms.Label();
        messageDetailsInput = new System.Windows.Forms.TextBox();
        messageDetailsLabel.Name = "messageDetailsLabel"; messageDetailsLabel.Text = "Inquiry notes *";
        messageDetailsLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold); messageDetailsLabel.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
        messageDetailsLabel.AutoSize = true; messageDetailsLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        messageDetailsInput.Name = "messageDetails"; messageDetailsInput.Dock = System.Windows.Forms.DockStyle.Fill;
        messageDetailsInput.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        messageDetailsInput.AcceptsReturn = true;
        messageDetailsInput.PlaceholderText = "Describe the requested service or question...";
        messageDetailsInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        messageDetailsInput.Multiline = true; messageDetailsInput.ScrollBars = System.Windows.Forms.ScrollBars.Vertical; messageDetailsInput.Height = 88;
        fieldsLayout.Controls.Add(messageDetailsLabel, 0, 5); fieldsLayout.Controls.Add(messageDetailsInput, 1, 5);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        statusLabel = new System.Windows.Forms.Label();
        statusInput = new System.Windows.Forms.ComboBox();
        statusLabel.Name = "statusLabel"; statusLabel.Text = "Response status";
        statusLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold); statusLabel.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
        statusLabel.AutoSize = true; statusLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        statusInput.Name = "status"; statusInput.Dock = System.Windows.Forms.DockStyle.Fill;
        statusInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        statusInput.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        statusInput.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems; statusInput.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        statusInput.DropDownWidth = 650;
        fieldsLayout.Controls.Add(statusLabel, 0, 6); fieldsLayout.Controls.Add(statusInput, 1, 6);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        fieldsLayout.RowCount = 7;
        Text = "RevCare Auto Hub CRM";
        fieldsLayout.ResumeLayout(false); fieldsLayout.PerformLayout();
        ResumeLayout(false);
    }
}

