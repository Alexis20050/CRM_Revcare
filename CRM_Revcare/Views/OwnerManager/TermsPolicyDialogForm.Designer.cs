namespace CRM_Revcare_;

partial class TenantTermsPolicyDialogForm
{
    private System.ComponentModel.IContainer components = null;
    private System.Windows.Forms.Panel headerPanel;
    private System.Windows.Forms.Label titleLabel;
    private System.Windows.Forms.Label activeVersionLabel;
    private System.Windows.Forms.TextBox policyTextBox;
    private System.Windows.Forms.GroupBox publishGroup;
    private System.Windows.Forms.TextBox newVersionInput;
    private System.Windows.Forms.TextBox newTitleInput;
    private System.Windows.Forms.TextBox newClausesInput;
    private System.Windows.Forms.Button publishButton;
    private System.Windows.Forms.Panel footerPanel;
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
        activeVersionLabel = new System.Windows.Forms.Label();
        policyTextBox = new System.Windows.Forms.TextBox();
        publishGroup = new System.Windows.Forms.GroupBox();
        newVersionInput = new System.Windows.Forms.TextBox();
        newTitleInput = new System.Windows.Forms.TextBox();
        newClausesInput = new System.Windows.Forms.TextBox();
        publishButton = new System.Windows.Forms.Button();
        footerPanel = new System.Windows.Forms.Panel();
        closeButton = new System.Windows.Forms.Button();
        headerPanel.SuspendLayout();
        publishGroup.SuspendLayout();
        footerPanel.SuspendLayout();
        SuspendLayout();

        headerPanel.BackColor = System.Drawing.Color.FromArgb(20, 34, 53);
        headerPanel.Controls.Add(activeVersionLabel);
        headerPanel.Controls.Add(titleLabel);
        headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
        headerPanel.Size = new System.Drawing.Size(740, 72);

        titleLabel.AutoSize = true;
        titleLabel.UseMnemonic = false;
        titleLabel.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
        titleLabel.ForeColor = System.Drawing.Color.White;
        titleLabel.Location = new System.Drawing.Point(16, 10);
        titleLabel.Text = "Terms & Cancellation Policy";

        activeVersionLabel.AutoSize = true;
        activeVersionLabel.UseMnemonic = false;
        activeVersionLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F);
        activeVersionLabel.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225);
        activeVersionLabel.Location = new System.Drawing.Point(16, 40);
        activeVersionLabel.Text = "Loading active policy version...";

        policyTextBox.BackColor = System.Drawing.Color.White;
        policyTextBox.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        policyTextBox.Dock = System.Windows.Forms.DockStyle.Fill;
        policyTextBox.Font = new System.Drawing.Font("Segoe UI", 10F);
        policyTextBox.Multiline = true;
        policyTextBox.ReadOnly = true;
        policyTextBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;

        publishGroup.Controls.AddRange(new System.Windows.Forms.Control[] { newVersionInput, newTitleInput, newClausesInput, publishButton });
        publishGroup.Dock = System.Windows.Forms.DockStyle.Bottom;
        publishGroup.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        publishGroup.Size = new System.Drawing.Size(740, 180);
        publishGroup.Text = "Owner / Manager: Publish New Policy Version";

        newVersionInput.Location = new System.Drawing.Point(14, 28);
        newVersionInput.Size = new System.Drawing.Size(140, 25);
        newVersionInput.PlaceholderText = "Version (e.g. v1.2)";

        newTitleInput.Location = new System.Drawing.Point(164, 28);
        newTitleInput.Size = new System.Drawing.Size(410, 25);
        newTitleInput.PlaceholderText = "Policy Title";

        publishButton.Location = new System.Drawing.Point(584, 24);
        publishButton.Size = new System.Drawing.Size(140, 34);
        publishButton.UseMnemonic = false;
        publishButton.Text = "Publish & Activate";

        newClausesInput.Location = new System.Drawing.Point(14, 64);
        newClausesInput.Size = new System.Drawing.Size(710, 102);
        newClausesInput.Multiline = true;
        newClausesInput.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
        newClausesInput.PlaceholderText = "Enter policy clauses (one per line)...";

        footerPanel.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
        footerPanel.Controls.Add(closeButton);
        footerPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        footerPanel.Size = new System.Drawing.Size(740, 50);

        closeButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        closeButton.DialogResult = System.Windows.Forms.DialogResult.OK;
        closeButton.Location = new System.Drawing.Point(634, 8);
        closeButton.Size = new System.Drawing.Size(90, 34);
        closeButton.Text = "Close";

        CancelButton = closeButton;
        ClientSize = new System.Drawing.Size(740, 560);
        MinimumSize = new System.Drawing.Size(640, 460);
        Controls.Add(policyTextBox);
        Controls.Add(publishGroup);
        Controls.Add(footerPanel);
        Controls.Add(headerPanel);
        Font = new System.Drawing.Font("Segoe UI", 9.5F);
        Name = "TenantTermsPolicyDialogForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = "RevCare Auto Hub CRM — Terms & Cancellation Policy";

        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        publishGroup.ResumeLayout(false);
        publishGroup.PerformLayout();
        footerPanel.ResumeLayout(false);
        ResumeLayout(false);
    }
}
