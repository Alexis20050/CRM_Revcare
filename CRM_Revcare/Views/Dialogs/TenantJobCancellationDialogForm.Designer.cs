namespace CRM_Revcare_;

partial class TenantJobCancellationDialogForm
{
    private System.ComponentModel.IContainer components = null;
    private System.Windows.Forms.Panel headerPanel;
    private System.Windows.Forms.Label titleLabel;
    private System.Windows.Forms.Label subtitleLabel;
    private System.Windows.Forms.Panel bodyPanel;
    private System.Windows.Forms.Panel eligibilityBanner;
    private System.Windows.Forms.Label eligibilityLabel;
    private System.Windows.Forms.Label financialLabel;
    private System.Windows.Forms.GroupBox policyGroup;
    private System.Windows.Forms.TextBox policyBox;
    private System.Windows.Forms.Label categoryLabel;
    private System.Windows.Forms.ComboBox categoryCombo;
    private System.Windows.Forms.Label explanationLabel;
    private System.Windows.Forms.TextBox explanationBox;
    private System.Windows.Forms.Label incurredLabel;
    private System.Windows.Forms.NumericUpDown incurredInput;
    private System.Windows.Forms.Label refundLabel;
    private System.Windows.Forms.NumericUpDown proposedRefundInput;
    private System.Windows.Forms.Panel footerPanel;
    private System.Windows.Forms.Button directCancelButton;
    private System.Windows.Forms.Button submitReviewButton;
    private System.Windows.Forms.Button manageReviewButton;
    private System.Windows.Forms.Button closeButton;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null)) components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        headerPanel = new System.Windows.Forms.Panel();
        titleLabel = new System.Windows.Forms.Label();
        subtitleLabel = new System.Windows.Forms.Label();
        bodyPanel = new System.Windows.Forms.Panel();
        eligibilityBanner = new System.Windows.Forms.Panel();
        eligibilityLabel = new System.Windows.Forms.Label();
        financialLabel = new System.Windows.Forms.Label();
        policyGroup = new System.Windows.Forms.GroupBox();
        policyBox = new System.Windows.Forms.TextBox();
        categoryLabel = new System.Windows.Forms.Label();
        categoryCombo = new System.Windows.Forms.ComboBox();
        explanationLabel = new System.Windows.Forms.Label();
        explanationBox = new System.Windows.Forms.TextBox();
        incurredLabel = new System.Windows.Forms.Label();
        incurredInput = new System.Windows.Forms.NumericUpDown();
        refundLabel = new System.Windows.Forms.Label();
        proposedRefundInput = new System.Windows.Forms.NumericUpDown();
        footerPanel = new System.Windows.Forms.Panel();
        directCancelButton = new System.Windows.Forms.Button();
        submitReviewButton = new System.Windows.Forms.Button();
        manageReviewButton = new System.Windows.Forms.Button();
        closeButton = new System.Windows.Forms.Button();
        headerPanel.SuspendLayout();
        bodyPanel.SuspendLayout();
        eligibilityBanner.SuspendLayout();
        policyGroup.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)incurredInput).BeginInit();
        ((System.ComponentModel.ISupportInitialize)proposedRefundInput).BeginInit();
        footerPanel.SuspendLayout();
        SuspendLayout();

        headerPanel.BackColor = System.Drawing.Color.FromArgb(20, 34, 53);
        headerPanel.Controls.Add(subtitleLabel);
        headerPanel.Controls.Add(titleLabel);
        headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
        headerPanel.Size = new System.Drawing.Size(720, 70);

        titleLabel.AutoSize = true;
        titleLabel.UseMnemonic = false;
        titleLabel.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
        titleLabel.ForeColor = System.Drawing.Color.White;
        titleLabel.Location = new System.Drawing.Point(16, 10);
        titleLabel.Text = "Job Order Cancellation & Policy";

        subtitleLabel.AutoSize = true;
        subtitleLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F);
        subtitleLabel.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225);
        subtitleLabel.Location = new System.Drawing.Point(16, 40);
        subtitleLabel.Text = "Loading job details and cancellation policy...";

        bodyPanel.BackColor = System.Drawing.Color.White;
        bodyPanel.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            eligibilityBanner, financialLabel, policyGroup, categoryLabel, categoryCombo,
            explanationLabel, explanationBox, incurredLabel, incurredInput, refundLabel, proposedRefundInput
        });
        bodyPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        bodyPanel.Padding = new System.Windows.Forms.Padding(16);

        eligibilityBanner.BackColor = System.Drawing.Color.FromArgb(241, 245, 249);
        eligibilityBanner.Controls.Add(eligibilityLabel);
        eligibilityBanner.Location = new System.Drawing.Point(16, 12);
        eligibilityBanner.Size = new System.Drawing.Size(688, 54);

        eligibilityLabel.Dock = System.Windows.Forms.DockStyle.Fill;
        eligibilityLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        eligibilityLabel.Padding = new System.Windows.Forms.Padding(10, 6, 10, 6);
        eligibilityLabel.Text = "Evaluating cancellation eligibility...";

        financialLabel.Location = new System.Drawing.Point(16, 74);
        financialLabel.Size = new System.Drawing.Size(688, 22);
        financialLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        financialLabel.Text = "Charges & Payments:";

        policyGroup.Location = new System.Drawing.Point(16, 102);
        policyGroup.Size = new System.Drawing.Size(688, 120);
        policyGroup.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
        policyGroup.Text = "Accepted Cancellation Policy && Terms";
        policyGroup.Controls.Add(policyBox);

        policyBox.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
        policyBox.BorderStyle = System.Windows.Forms.BorderStyle.None;
        policyBox.Dock = System.Windows.Forms.DockStyle.Fill;
        policyBox.Font = new System.Drawing.Font("Segoe UI", 9F);
        policyBox.Multiline = true;
        policyBox.ReadOnly = true;
        policyBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;

        categoryLabel.Location = new System.Drawing.Point(16, 232);
        categoryLabel.Size = new System.Drawing.Size(220, 20);
        categoryLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        categoryLabel.Text = "Cancellation Reason *";

        categoryCombo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        categoryCombo.Location = new System.Drawing.Point(16, 254);
        categoryCombo.Size = new System.Drawing.Size(688, 28);

        explanationLabel.Location = new System.Drawing.Point(16, 290);
        explanationLabel.Size = new System.Drawing.Size(340, 20);
        explanationLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        explanationLabel.Text = "Detailed Reason / Explanation *";

        explanationBox.Location = new System.Drawing.Point(16, 312);
        explanationBox.Size = new System.Drawing.Size(688, 66);
        explanationBox.Multiline = true;
        explanationBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;

        incurredLabel.Location = new System.Drawing.Point(16, 388);
        incurredLabel.Size = new System.Drawing.Size(200, 20);
        incurredLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        incurredLabel.Text = "Incurred Charges (PHP)";

        incurredInput.DecimalPlaces = 2;
        incurredInput.Location = new System.Drawing.Point(16, 410);
        incurredInput.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        incurredInput.Size = new System.Drawing.Size(200, 25);

        refundLabel.Location = new System.Drawing.Point(240, 388);
        refundLabel.Size = new System.Drawing.Size(260, 20);
        refundLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        refundLabel.Text = "Proposed Refund (PHP)";

        proposedRefundInput.DecimalPlaces = 2;
        proposedRefundInput.Location = new System.Drawing.Point(240, 410);
        proposedRefundInput.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        proposedRefundInput.Size = new System.Drawing.Size(200, 25);

        footerPanel.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
        footerPanel.Controls.AddRange(new System.Windows.Forms.Control[] { directCancelButton, submitReviewButton, manageReviewButton, closeButton });
        footerPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        footerPanel.Size = new System.Drawing.Size(720, 54);

        directCancelButton.Location = new System.Drawing.Point(16, 9);
        directCancelButton.Size = new System.Drawing.Size(170, 36);
        directCancelButton.Text = "Confirm Direct Cancel";

        submitReviewButton.Location = new System.Drawing.Point(194, 9);
        submitReviewButton.Size = new System.Drawing.Size(200, 36);
        submitReviewButton.Text = "Submit Cancellation Request";

        manageReviewButton.Location = new System.Drawing.Point(402, 9);
        manageReviewButton.Size = new System.Drawing.Size(185, 36);
        manageReviewButton.Text = "Review / Refund Queue";

        closeButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        closeButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
        closeButton.Location = new System.Drawing.Point(614, 9);
        closeButton.Size = new System.Drawing.Size(90, 36);
        closeButton.Text = "Close";

        CancelButton = closeButton;
        ClientSize = new System.Drawing.Size(720, 576);
        MinimumSize = new System.Drawing.Size(680, 540);
        Controls.Add(bodyPanel);
        Controls.Add(footerPanel);
        Controls.Add(headerPanel);
        Font = new System.Drawing.Font("Segoe UI", 9.5F);
        FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "TenantJobCancellationDialogForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = "RevCare Auto Hub CRM — Job Order Cancellation & Policy";

        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        bodyPanel.ResumeLayout(false);
        bodyPanel.PerformLayout();
        eligibilityBanner.ResumeLayout(false);
        policyGroup.ResumeLayout(false);
        policyGroup.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)incurredInput).EndInit();
        ((System.ComponentModel.ISupportInitialize)proposedRefundInput).EndInit();
        footerPanel.ResumeLayout(false);
        ResumeLayout(false);
    }
}
