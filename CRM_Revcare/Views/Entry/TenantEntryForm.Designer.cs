namespace CRM_Revcare_;
partial class TenantEntryForm
{
    private System.ComponentModel.IContainer components;
    protected System.Windows.Forms.TableLayoutPanel fieldsLayout;
    protected System.Windows.Forms.Panel editorHost;
    private System.Windows.Forms.Label titleLabel, recordLabel, resultLabel;
    private System.Windows.Forms.Button saveButton, cancelButton;
    private System.Windows.Forms.FlowLayoutPanel footer;
    protected override void Dispose(bool disposing) { if (disposing) components?.Dispose(); base.Dispose(disposing); }
    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        fieldsLayout = new System.Windows.Forms.TableLayoutPanel(); editorHost = new System.Windows.Forms.Panel();
        titleLabel = new System.Windows.Forms.Label(); recordLabel = new System.Windows.Forms.Label(); resultLabel = new System.Windows.Forms.Label();
        saveButton = new System.Windows.Forms.Button(); cancelButton = new System.Windows.Forms.Button(); footer = new System.Windows.Forms.FlowLayoutPanel();
        SuspendLayout();
        titleLabel.Dock = System.Windows.Forms.DockStyle.Top; titleLabel.Height = 56; titleLabel.Padding = new System.Windows.Forms.Padding(18, 14, 18, 10);
        titleLabel.BackColor = System.Drawing.Color.FromArgb(15, 23, 42); titleLabel.ForeColor = System.Drawing.Color.White;
        titleLabel.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold); titleLabel.Text = "RevCare Auto Hub CRM"; titleLabel.UseMnemonic = false;
        recordLabel.Dock = System.Windows.Forms.DockStyle.Top; recordLabel.Height = 30; recordLabel.Padding = new System.Windows.Forms.Padding(18, 6, 18, 4);
        recordLabel.BackColor = System.Drawing.Color.FromArgb(241, 245, 249); recordLabel.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105);
        editorHost.Dock = System.Windows.Forms.DockStyle.Fill; editorHost.AutoScroll = true; editorHost.Padding = new System.Windows.Forms.Padding(18, 10, 18, 6);
        editorHost.BackColor = System.Drawing.Color.White;
        fieldsLayout.Dock = System.Windows.Forms.DockStyle.Top; fieldsLayout.AutoSize = true; fieldsLayout.ColumnCount = 2;
        fieldsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 195));
        fieldsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100));
        editorHost.Controls.Add(fieldsLayout);
        resultLabel.Dock = System.Windows.Forms.DockStyle.Bottom; resultLabel.Height = 36; resultLabel.Padding = new System.Windows.Forms.Padding(18, 4, 18, 4);
        resultLabel.BackColor = System.Drawing.Color.White; resultLabel.ForeColor = System.Drawing.Color.FromArgb(185, 28, 28);
        footer.Dock = System.Windows.Forms.DockStyle.Bottom; footer.Height = 54; footer.Padding = new System.Windows.Forms.Padding(14, 8, 14, 8); footer.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
        footer.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
        saveButton.Text = "Save"; saveButton.Size = new System.Drawing.Size(125, 36); saveButton.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        saveButton.BackColor = System.Drawing.Color.FromArgb(0, 120, 212); saveButton.ForeColor = System.Drawing.Color.White;
        saveButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat; saveButton.FlatAppearance.BorderSize = 0;
        cancelButton.Text = "Cancel"; cancelButton.Size = new System.Drawing.Size(100, 36); cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
        cancelButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat; cancelButton.BackColor = System.Drawing.Color.White;
        cancelButton.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(203, 213, 225);
        footer.Controls.Add(saveButton); footer.Controls.Add(cancelButton);
        Controls.Add(editorHost); Controls.Add(recordLabel); Controls.Add(titleLabel); Controls.Add(resultLabel); Controls.Add(footer);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font; Font = new System.Drawing.Font("Segoe UI", 10F); BackColor = System.Drawing.Color.White;
        ClientSize = new System.Drawing.Size(760, 460); MinimumSize = new System.Drawing.Size(560, 320);
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent; AcceptButton = saveButton; CancelButton = cancelButton;
        ResumeLayout(false);
    }
}
