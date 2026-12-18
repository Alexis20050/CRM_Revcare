namespace CRM_Revcare_;
partial class InsuranceReviewDialogForm
{
    private System.Windows.Forms.Panel headerPanel;
    private System.Windows.Forms.Label titleLabel;
    private System.Windows.Forms.Label subtitleLabel;
    private System.Windows.Forms.Panel summaryBanner;
    private System.Windows.Forms.Label summaryLabel;
    private System.Windows.Forms.Panel modePanel;
    private System.Windows.Forms.RadioButton approveRadio;
    private System.Windows.Forms.RadioButton declineRadio;
    private System.Windows.Forms.TableLayoutPanel fieldsLayout;
    private System.Windows.Forms.Label approvedCovLabel;
    private System.Windows.Forms.TextBox approvedCovInput;
    private System.Windows.Forms.Label customerRespLabel;
    private System.Windows.Forms.TextBox customerRespInput;
    private System.Windows.Forms.Label insurerRespLabel;
    private System.Windows.Forms.Label insurerRespValue;
    private System.Windows.Forms.Label approvalRefLabel;
    private System.Windows.Forms.TextBox approvalRefInput;
    private System.Windows.Forms.Label reasonNotesLabel;
    private System.Windows.Forms.TextBox reasonNotesInput;
    private System.Windows.Forms.Label policyNoteLabel;
    private System.Windows.Forms.Label errorLabel;
    private System.Windows.Forms.Panel footerPanel;
    private System.Windows.Forms.Button cancelButton;
    private System.Windows.Forms.Button submitButton;

    private void InitializeComponent()
    {
        headerPanel = new System.Windows.Forms.Panel();
        titleLabel = new System.Windows.Forms.Label();
        subtitleLabel = new System.Windows.Forms.Label();
        summaryBanner = new System.Windows.Forms.Panel();
        summaryLabel = new System.Windows.Forms.Label();
        modePanel = new System.Windows.Forms.Panel();
        approveRadio = new System.Windows.Forms.RadioButton();
        declineRadio = new System.Windows.Forms.RadioButton();
        fieldsLayout = new System.Windows.Forms.TableLayoutPanel();
        approvedCovLabel = new System.Windows.Forms.Label();
        approvedCovInput = new System.Windows.Forms.TextBox();
        customerRespLabel = new System.Windows.Forms.Label();
        customerRespInput = new System.Windows.Forms.TextBox();
        insurerRespLabel = new System.Windows.Forms.Label();
        insurerRespValue = new System.Windows.Forms.Label();
        approvalRefLabel = new System.Windows.Forms.Label();
        approvalRefInput = new System.Windows.Forms.TextBox();
        reasonNotesLabel = new System.Windows.Forms.Label();
        reasonNotesInput = new System.Windows.Forms.TextBox();
        policyNoteLabel = new System.Windows.Forms.Label();
        errorLabel = new System.Windows.Forms.Label();
        footerPanel = new System.Windows.Forms.Panel();
        cancelButton = new System.Windows.Forms.Button();
        submitButton = new System.Windows.Forms.Button();

        SuspendLayout();

        headerPanel.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
        headerPanel.Height = 68;

        titleLabel.AutoSize = true;
        titleLabel.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
        titleLabel.ForeColor = System.Drawing.Color.White;
        titleLabel.Location = new System.Drawing.Point(20, 12);
        titleLabel.Text = "Review Insurance Claim";

        subtitleLabel.AutoSize = true;
        subtitleLabel.Font = new System.Drawing.Font("Segoe UI", 9F);
        subtitleLabel.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225);
        subtitleLabel.Location = new System.Drawing.Point(20, 38);
        subtitleLabel.Text = "Approve provider coverage limits or decline the claim with an audit reason";

        headerPanel.Controls.Add(titleLabel);
        headerPanel.Controls.Add(subtitleLabel);

        summaryBanner.Dock = System.Windows.Forms.DockStyle.Top;
        summaryBanner.Height = 56;
        summaryBanner.BackColor = System.Drawing.Color.FromArgb(241, 245, 249);
        summaryBanner.Padding = new System.Windows.Forms.Padding(20, 8, 20, 8);
        summaryLabel.Dock = System.Windows.Forms.DockStyle.Fill;
        summaryLabel.Font = new System.Drawing.Font("Segoe UI", 9.25F, System.Drawing.FontStyle.Bold);
        summaryLabel.ForeColor = System.Drawing.Color.FromArgb(30, 41, 59);
        summaryBanner.Controls.Add(summaryLabel);

        modePanel.Dock = System.Windows.Forms.DockStyle.Top;
        modePanel.Height = 42;
        modePanel.Padding = new System.Windows.Forms.Padding(20, 8, 20, 4);
        approveRadio.AutoSize = true;
        approveRadio.Checked = true;
        approveRadio.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        approveRadio.ForeColor = System.Drawing.Color.FromArgb(22, 101, 52);
        approveRadio.Location = new System.Drawing.Point(22, 10);
        approveRadio.Text = "Approve Coverage";

        declineRadio.AutoSize = true;
        declineRadio.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        declineRadio.ForeColor = System.Drawing.Color.FromArgb(185, 28, 28);
        declineRadio.Location = new System.Drawing.Point(190, 10);
        declineRadio.Text = "Decline Claim";

        modePanel.Controls.Add(approveRadio);
        modePanel.Controls.Add(declineRadio);

        fieldsLayout.Dock = System.Windows.Forms.DockStyle.Fill;
        fieldsLayout.Padding = new System.Windows.Forms.Padding(22, 10, 22, 8);
        fieldsLayout.ColumnCount = 2;
        fieldsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 185F));
        fieldsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));

        void AddRow(int row, System.Windows.Forms.Label lbl, string text, System.Windows.Forms.Control ctrl)
        {
            lbl.Text = text;
            lbl.AutoSize = true;
            lbl.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            lbl.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
            lbl.Margin = new System.Windows.Forms.Padding(0, 8, 10, 6);
            ctrl.Dock = System.Windows.Forms.DockStyle.Fill;
            ctrl.Margin = new System.Windows.Forms.Padding(0, 5, 0, 7);
            fieldsLayout.Controls.Add(lbl, 0, row);
            fieldsLayout.Controls.Add(ctrl, 1, row);
            fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        }

        AddRow(0, approvedCovLabel, "Approved Coverage *", approvedCovInput);
        AddRow(1, customerRespLabel, "Customer Deductible *", customerRespInput);

        insurerRespValue.AutoSize = true;
        insurerRespValue.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        insurerRespValue.ForeColor = System.Drawing.Color.FromArgb(30, 58, 138);
        insurerRespValue.Padding = new System.Windows.Forms.Padding(0, 8, 0, 6);
        AddRow(2, insurerRespLabel, "Insurer Responsibility", insurerRespValue);

        approvalRefInput.PlaceholderText = "Provider LOA / Approval Ref";
        approvalRefInput.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
        AddRow(3, approvalRefLabel, "Approval Reference", approvalRefInput);

        reasonNotesInput.Multiline = true;
        reasonNotesInput.Height = 76;
        reasonNotesInput.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
        AddRow(4, reasonNotesLabel, "Approval Notes", reasonNotesInput);

        policyNoteLabel.AutoSize = true;
        policyNoteLabel.MaximumSize = new System.Drawing.Size(540, 0);
        policyNoteLabel.Font = new System.Drawing.Font("Segoe UI", 8.75F, System.Drawing.FontStyle.Italic);
        policyNoteLabel.ForeColor = System.Drawing.Color.FromArgb(146, 64, 14);
        policyNoteLabel.BackColor = System.Drawing.Color.FromArgb(254, 243, 199);
        policyNoteLabel.Padding = new System.Windows.Forms.Padding(10, 7, 10, 7);
        policyNoteLabel.Text = "Note: Insurance approval authorizes coverage limits only and does NOT count as received payment.";
        fieldsLayout.Controls.Add(policyNoteLabel, 1, 5);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        errorLabel.AutoSize = true;
        errorLabel.MaximumSize = new System.Drawing.Size(540, 0);
        errorLabel.ForeColor = System.Drawing.Color.FromArgb(185, 28, 28);
        errorLabel.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
        errorLabel.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
        errorLabel.Text = "";
        fieldsLayout.Controls.Add(errorLabel, 1, 6);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        fieldsLayout.RowCount = 7;

        footerPanel.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
        footerPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        footerPanel.Height = 56;
        footerPanel.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);

        submitButton.Dock = System.Windows.Forms.DockStyle.Right;
        submitButton.Size = new System.Drawing.Size(158, 36);
        submitButton.Text = "Approve Claim";

        var btnSpacer = new System.Windows.Forms.Panel { Dock = System.Windows.Forms.DockStyle.Right, Width = 10, BackColor = System.Drawing.Color.Transparent };

        cancelButton.Dock = System.Windows.Forms.DockStyle.Right;
        cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
        cancelButton.Size = new System.Drawing.Size(90, 36);
        cancelButton.Text = "Cancel";

        footerPanel.Controls.Add(cancelButton);
        footerPanel.Controls.Add(btnSpacer);
        footerPanel.Controls.Add(submitButton);

        AcceptButton = submitButton;
        CancelButton = cancelButton;
        ClientSize = new System.Drawing.Size(640, 600);
        MinimumSize = new System.Drawing.Size(600, 580);
        FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        BackColor = System.Drawing.Color.White;
        Font = new System.Drawing.Font("Segoe UI", 9.5F);
        Name = "InsuranceReviewDialogForm";
        Text = "RevCare Auto Hub CRM — Review Insurance Claim";

        Controls.Add(fieldsLayout);
        Controls.Add(modePanel);
        Controls.Add(summaryBanner);
        Controls.Add(footerPanel);
        Controls.Add(headerPanel);
        ResumeLayout(false);
    }
}
