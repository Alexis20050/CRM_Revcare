namespace CRM_Revcare_;

partial class TenantCancellationReviewDialogForm
{
    private System.ComponentModel.IContainer components = null;
    private System.Windows.Forms.Panel headerPanel;
    private System.Windows.Forms.Label titleLabel;
    private System.Windows.Forms.Label subtitleLabel;
    private System.Windows.Forms.TabControl tabControl;
    private System.Windows.Forms.TabPage requestsTab;
    private System.Windows.Forms.TabPage refundsTab;
    private System.Windows.Forms.DataGridView requestsGrid;
    private System.Windows.Forms.DataGridView refundsGrid;
    private System.Windows.Forms.Panel decisionPanel;
    private System.Windows.Forms.Panel decisionBorder;
    private System.Windows.Forms.Label summaryLabel;
    private System.Windows.Forms.Label detailsLabel;
    private System.Windows.Forms.Label approvedRefundLabel;
    private System.Windows.Forms.NumericUpDown approvedRefundInput;
    private System.Windows.Forms.Label justificationLabel;
    private System.Windows.Forms.TextBox justificationInput;
    private System.Windows.Forms.Label refundMethodLabel;
    private System.Windows.Forms.ComboBox refundMethodCombo;
    private System.Windows.Forms.Button approveButton;
    private System.Windows.Forms.Button rejectButton;
    private System.Windows.Forms.Button infoButton;
    private System.Windows.Forms.Button withdrawButton;
    private System.Windows.Forms.Button recordRefundButton;
    private System.Windows.Forms.Button detailsButton;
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
        tabControl = new System.Windows.Forms.TabControl();
        requestsTab = new System.Windows.Forms.TabPage("Cancellation Requests");
        refundsTab = new System.Windows.Forms.TabPage("Refund History");
        requestsGrid = new System.Windows.Forms.DataGridView();
        refundsGrid = new System.Windows.Forms.DataGridView();
        decisionPanel = new System.Windows.Forms.Panel();
        decisionBorder = new System.Windows.Forms.Panel();
        summaryLabel = new System.Windows.Forms.Label();
        detailsLabel = new System.Windows.Forms.Label();
        approvedRefundLabel = new System.Windows.Forms.Label();
        approvedRefundInput = new System.Windows.Forms.NumericUpDown();
        justificationLabel = new System.Windows.Forms.Label();
        justificationInput = new System.Windows.Forms.TextBox();
        refundMethodLabel = new System.Windows.Forms.Label();
        refundMethodCombo = new System.Windows.Forms.ComboBox();
        approveButton = new System.Windows.Forms.Button();
        rejectButton = new System.Windows.Forms.Button();
        infoButton = new System.Windows.Forms.Button();
        withdrawButton = new System.Windows.Forms.Button();
        recordRefundButton = new System.Windows.Forms.Button();
        detailsButton = new System.Windows.Forms.Button();
        closeButton = new System.Windows.Forms.Button();
        headerPanel.SuspendLayout();
        tabControl.SuspendLayout();
        requestsTab.SuspendLayout();
        refundsTab.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)requestsGrid).BeginInit();
        ((System.ComponentModel.ISupportInitialize)refundsGrid).BeginInit();
        decisionPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)approvedRefundInput).BeginInit();
        SuspendLayout();

        headerPanel.BackColor = System.Drawing.Color.FromArgb(20, 34, 53);
        headerPanel.Controls.Add(subtitleLabel);
        headerPanel.Controls.Add(titleLabel);
        headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
        headerPanel.Size = new System.Drawing.Size(1060, 72);

        titleLabel.AutoSize = true;
        titleLabel.UseMnemonic = false;
        titleLabel.Font = new System.Drawing.Font("Segoe UI", 13.5F, System.Drawing.FontStyle.Bold);
        titleLabel.ForeColor = System.Drawing.Color.White;
        titleLabel.Location = new System.Drawing.Point(18, 12);
        titleLabel.Text = "Cancellation Requests & Refund Processing";

        subtitleLabel.AutoSize = true;
        subtitleLabel.UseMnemonic = false;
        subtitleLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F);
        subtitleLabel.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225);
        subtitleLabel.Location = new System.Drawing.Point(18, 41);
        subtitleLabel.Text = "Authorized financial review, cancellation approval workflow, and refund settlement";

        tabControl.Dock = System.Windows.Forms.DockStyle.Fill;
        tabControl.Font = new System.Drawing.Font("Segoe UI", 9.5F);
        tabControl.Controls.Add(requestsTab);
        tabControl.Controls.Add(refundsTab);

        requestsTab.BackColor = System.Drawing.Color.White;
        requestsTab.Padding = new System.Windows.Forms.Padding(8, 8, 8, 0);
        requestsGrid.Dock = System.Windows.Forms.DockStyle.Fill;
        requestsTab.Controls.Add(requestsGrid);

        refundsTab.BackColor = System.Drawing.Color.White;
        refundsTab.Padding = new System.Windows.Forms.Padding(8, 8, 8, 0);
        refundsGrid.Dock = System.Windows.Forms.DockStyle.Fill;
        refundsTab.Controls.Add(refundsGrid);

        decisionPanel.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
        decisionPanel.Controls.AddRange(new System.Windows.Forms.Control[]
        {
            decisionBorder, summaryLabel, detailsLabel, approvedRefundLabel, approvedRefundInput,
            refundMethodLabel, refundMethodCombo, justificationLabel, justificationInput,
            approveButton, rejectButton, infoButton, withdrawButton, recordRefundButton,
            detailsButton, closeButton
        });
        decisionPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        decisionPanel.Size = new System.Drawing.Size(1060, 166);

        decisionBorder.BackColor = System.Drawing.Color.FromArgb(220, 227, 235);
        decisionBorder.Dock = System.Windows.Forms.DockStyle.Top;
        decisionBorder.Size = new System.Drawing.Size(1060, 1);

        summaryLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        summaryLabel.AutoEllipsis = true;
        summaryLabel.UseMnemonic = false;
        summaryLabel.Location = new System.Drawing.Point(16, 12);
        summaryLabel.Size = new System.Drawing.Size(1028, 22);
        summaryLabel.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
        summaryLabel.ForeColor = System.Drawing.Color.FromArgb(30, 41, 59);
        summaryLabel.Text = "Select a cancellation request above to review or process a refund.";

        detailsLabel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        detailsLabel.AutoEllipsis = true;
        detailsLabel.UseMnemonic = false;
        detailsLabel.Location = new System.Drawing.Point(16, 36);
        detailsLabel.Size = new System.Drawing.Size(1028, 20);
        detailsLabel.Font = new System.Drawing.Font("Segoe UI", 9F);
        detailsLabel.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
        detailsLabel.Text = "Tip: Double-click any row or click View Details to inspect full reason notes, incurred charges, and audit history.";

        approvedRefundLabel.AutoSize = true;
        approvedRefundLabel.UseMnemonic = false;
        approvedRefundLabel.Location = new System.Drawing.Point(16, 70);
        approvedRefundLabel.ForeColor = System.Drawing.Color.FromArgb(30, 41, 59);
        approvedRefundLabel.Text = "Approved / Refund (₱):";

        approvedRefundInput.DecimalPlaces = 2;
        approvedRefundInput.ThousandsSeparator = true;
        approvedRefundInput.Location = new System.Drawing.Point(168, 67);
        approvedRefundInput.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
        approvedRefundInput.Size = new System.Drawing.Size(124, 25);

        refundMethodLabel.AutoSize = true;
        refundMethodLabel.UseMnemonic = false;
        refundMethodLabel.Location = new System.Drawing.Point(310, 70);
        refundMethodLabel.ForeColor = System.Drawing.Color.FromArgb(30, 41, 59);
        refundMethodLabel.Text = "Refund Method:";

        refundMethodCombo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        refundMethodCombo.Location = new System.Drawing.Point(416, 66);
        refundMethodCombo.Size = new System.Drawing.Size(142, 26);

        justificationLabel.AutoSize = true;
        justificationLabel.UseMnemonic = false;
        justificationLabel.Location = new System.Drawing.Point(574, 70);
        justificationLabel.ForeColor = System.Drawing.Color.FromArgb(30, 41, 59);
        justificationLabel.Text = "Justification *:";

        justificationInput.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        justificationInput.Location = new System.Drawing.Point(674, 67);
        justificationInput.PlaceholderText = "Enter decision justification or refund reason...";
        justificationInput.Size = new System.Drawing.Size(370, 25);

        approveButton.Location = new System.Drawing.Point(16, 112);
        approveButton.Size = new System.Drawing.Size(162, 36);
        approveButton.Text = "Approve Cancellation";

        rejectButton.Location = new System.Drawing.Point(186, 112);
        rejectButton.Size = new System.Drawing.Size(96, 36);
        rejectButton.Text = "Reject";

        infoButton.Location = new System.Drawing.Point(290, 112);
        infoButton.Size = new System.Drawing.Size(118, 36);
        infoButton.Text = "Request Info";

        withdrawButton.Location = new System.Drawing.Point(416, 112);
        withdrawButton.Size = new System.Drawing.Size(102, 36);
        withdrawButton.Text = "Withdraw";

        recordRefundButton.Location = new System.Drawing.Point(526, 112);
        recordRefundButton.Size = new System.Drawing.Size(172, 36);
        recordRefundButton.Text = "Record Refund Payout";

        detailsButton.Location = new System.Drawing.Point(706, 112);
        detailsButton.Size = new System.Drawing.Size(112, 36);
        detailsButton.Text = "View Details";

        closeButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        closeButton.DialogResult = System.Windows.Forms.DialogResult.OK;
        closeButton.Location = new System.Drawing.Point(952, 112);
        closeButton.Size = new System.Drawing.Size(92, 36);
        closeButton.Text = "Close";

        CancelButton = closeButton;
        ClientSize = new System.Drawing.Size(1060, 660);
        MinimumSize = new System.Drawing.Size(980, 600);
        Controls.Add(tabControl);
        Controls.Add(decisionPanel);
        Controls.Add(headerPanel);
        Font = new System.Drawing.Font("Segoe UI", 9.5F);
        Name = "TenantCancellationReviewDialogForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = "RevCare Auto Hub CRM — Cancellation & Refund Review";

        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        tabControl.ResumeLayout(false);
        requestsTab.ResumeLayout(false);
        refundsTab.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)requestsGrid).EndInit();
        ((System.ComponentModel.ISupportInitialize)refundsGrid).EndInit();
        decisionPanel.ResumeLayout(false);
        decisionPanel.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)approvedRefundInput).EndInit();
        ResumeLayout(false);
    }
}
