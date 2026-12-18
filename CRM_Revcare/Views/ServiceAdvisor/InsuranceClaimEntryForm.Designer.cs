namespace CRM_Revcare_;
partial class TenantInsuranceClaimForm
{
    private System.Windows.Forms.Panel headerPanel;
    private System.Windows.Forms.Label titleLabel;
    private System.Windows.Forms.Label subtitleLabel;
    private System.Windows.Forms.TableLayoutPanel formLayout;
    private System.Windows.Forms.Label jobOrderLabel;
    private System.Windows.Forms.ComboBox jobOrderInput;
    private System.Windows.Forms.Label providerLabel;
    private System.Windows.Forms.ComboBox providerInput;
    private System.Windows.Forms.Label claimRefLabel;
    private System.Windows.Forms.TextBox claimRefInput;
    private System.Windows.Forms.Label requestedCoverageLabel;
    private System.Windows.Forms.TextBox requestedCoverageInput;
    private System.Windows.Forms.Label deductibleLabel;
    private System.Windows.Forms.TextBox deductibleInput;
    private System.Windows.Forms.Label notesLabel;
    private System.Windows.Forms.TextBox notesInput;
    private System.Windows.Forms.Label jobSummaryLabel;
    private System.Windows.Forms.Label errorLabel;
    private System.Windows.Forms.Panel footerPanel;
    private System.Windows.Forms.Button cancelButton;
    private System.Windows.Forms.Button saveButton;

    private void InitializeComponent()
    {
        headerPanel = new System.Windows.Forms.Panel();
        titleLabel = new System.Windows.Forms.Label();
        subtitleLabel = new System.Windows.Forms.Label();
        formLayout = new System.Windows.Forms.TableLayoutPanel();
        jobOrderLabel = new System.Windows.Forms.Label();
        jobOrderInput = new System.Windows.Forms.ComboBox();
        providerLabel = new System.Windows.Forms.Label();
        providerInput = new System.Windows.Forms.ComboBox();
        claimRefLabel = new System.Windows.Forms.Label();
        claimRefInput = new System.Windows.Forms.TextBox();
        requestedCoverageLabel = new System.Windows.Forms.Label();
        requestedCoverageInput = new System.Windows.Forms.TextBox();
        deductibleLabel = new System.Windows.Forms.Label();
        deductibleInput = new System.Windows.Forms.TextBox();
        notesLabel = new System.Windows.Forms.Label();
        notesInput = new System.Windows.Forms.TextBox();
        jobSummaryLabel = new System.Windows.Forms.Label();
        errorLabel = new System.Windows.Forms.Label();
        footerPanel = new System.Windows.Forms.Panel();
        cancelButton = new System.Windows.Forms.Button();
        saveButton = new System.Windows.Forms.Button();

        SuspendLayout();

        headerPanel.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
        headerPanel.Height = 68;
        headerPanel.Padding = new System.Windows.Forms.Padding(20, 12, 20, 10);

        titleLabel.AutoSize = true;
        titleLabel.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
        titleLabel.ForeColor = System.Drawing.Color.White;
        titleLabel.Location = new System.Drawing.Point(20, 12);
        titleLabel.Text = "File Insurance Claim";

        subtitleLabel.AutoSize = true;
        subtitleLabel.Font = new System.Drawing.Font("Segoe UI", 9F);
        subtitleLabel.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225);
        subtitleLabel.Location = new System.Drawing.Point(20, 38);
        subtitleLabel.Text = "Submit a provider claim or Letter of Authorization (LOA) for an active Job Order";

        headerPanel.Controls.Add(titleLabel);
        headerPanel.Controls.Add(subtitleLabel);

        formLayout.Dock = System.Windows.Forms.DockStyle.Fill;
        formLayout.Padding = new System.Windows.Forms.Padding(22, 16, 22, 8);
        formLayout.ColumnCount = 2;
        formLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 175F));
        formLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));

        void AddRow(int row, System.Windows.Forms.Label lbl, string labelText, System.Windows.Forms.Control ctrl)
        {
            lbl.Text = labelText;
            lbl.AutoSize = true;
            lbl.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            lbl.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
            lbl.Margin = new System.Windows.Forms.Padding(0, 9, 10, 6);
            ctrl.Dock = System.Windows.Forms.DockStyle.Fill;
            ctrl.Margin = new System.Windows.Forms.Padding(0, 6, 0, 8);
            formLayout.Controls.Add(lbl, 0, row);
            formLayout.Controls.Add(ctrl, 1, row);
            formLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        }

        jobOrderInput.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        AddRow(0, jobOrderLabel, "Job Order *", jobOrderInput);

        providerInput.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDown;
        providerInput.Items.AddRange(new object[]
        {
            "Commonwealth Insurance",
            "Malayan Insurance",
            "Standard Insurance",
            "Prudential Guarantee",
            "Pioneer Insurance",
            "FPG Insurance",
            "BPI/MS Insurance"
        });
        AddRow(1, providerLabel, "Insurance Provider *", providerInput);

        claimRefInput.PlaceholderText = "e.g., CLM-2026-0001";
        claimRefInput.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
        claimRefInput.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
        claimRefInput.MaxLength = 24;
        AddRow(2, claimRefLabel, "Claim Reference *", claimRefInput);

        requestedCoverageInput.PlaceholderText = "0.00";
        AddRow(3, requestedCoverageLabel, "Requested Coverage *", requestedCoverageInput);

        deductibleInput.Text = "0.00";
        deductibleInput.PlaceholderText = "0.00";
        AddRow(4, deductibleLabel, "Customer Deductible", deductibleInput);

        notesInput.Multiline = true;
        notesInput.Height = 76;
        notesInput.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
        notesInput.PlaceholderText = "LOA details, adjuster contact, or covered scope...";
        AddRow(5, notesLabel, "Notes", notesInput);

        jobSummaryLabel.AutoSize = true;
        jobSummaryLabel.MaximumSize = new System.Drawing.Size(560, 0);
        jobSummaryLabel.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
        jobSummaryLabel.ForeColor = System.Drawing.Color.FromArgb(30, 58, 138);
        jobSummaryLabel.BackColor = System.Drawing.Color.FromArgb(239, 246, 255);
        jobSummaryLabel.Padding = new System.Windows.Forms.Padding(10, 8, 10, 8);
        jobSummaryLabel.Margin = new System.Windows.Forms.Padding(0, 6, 0, 6);
        jobSummaryLabel.Text = "Select a Job Order to preview estimate and customer details.";
        formLayout.Controls.Add(jobSummaryLabel, 1, 6);
        formLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        errorLabel.AutoSize = true;
        errorLabel.MaximumSize = new System.Drawing.Size(560, 0);
        errorLabel.ForeColor = System.Drawing.Color.FromArgb(185, 28, 28);
        errorLabel.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
        errorLabel.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
        errorLabel.Text = "";
        formLayout.Controls.Add(errorLabel, 1, 7);
        formLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        formLayout.RowCount = 8;

        footerPanel.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
        footerPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        footerPanel.Height = 56;
        footerPanel.Padding = new System.Windows.Forms.Padding(20, 10, 22, 10);

        saveButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        saveButton.Location = new System.Drawing.Point(476, 10);
        saveButton.Size = new System.Drawing.Size(132, 36);
        saveButton.Text = "File Claim";

        cancelButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
        cancelButton.Location = new System.Drawing.Point(378, 10);
        cancelButton.Size = new System.Drawing.Size(90, 36);
        cancelButton.Text = "Cancel";

        footerPanel.Controls.Add(cancelButton);
        footerPanel.Controls.Add(saveButton);

        AcceptButton = saveButton;
        CancelButton = cancelButton;
        ClientSize = new System.Drawing.Size(640, 600);
        MinimumSize = new System.Drawing.Size(600, 560);
        FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        BackColor = System.Drawing.Color.White;
        Font = new System.Drawing.Font("Segoe UI", 9.5F);
        Name = "TenantInsuranceClaimForm";
        Text = "RevCare Auto Hub CRM — File Insurance Claim";

        Controls.Add(formLayout);
        Controls.Add(footerPanel);
        Controls.Add(headerPanel);
        ResumeLayout(false);
    }
}
