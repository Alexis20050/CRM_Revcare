namespace CRM_Revcare_;

partial class TenantRecordDetailsDialogForm
{
    private System.ComponentModel.IContainer components = null;
    private System.Windows.Forms.Panel headerPanel;
    private System.Windows.Forms.Label titleLabel;
    private System.Windows.Forms.Label subtitleLabel;
    private System.Windows.Forms.DataGridView fieldsGrid;
    private System.Windows.Forms.DataGridViewTextBoxColumn FieldNameCol;
    private System.Windows.Forms.DataGridViewTextBoxColumn FieldValueCol;
    private System.Windows.Forms.GroupBox notesGroup;
    private System.Windows.Forms.TextBox fullNotesBox;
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
        subtitleLabel = new System.Windows.Forms.Label();
        fieldsGrid = new System.Windows.Forms.DataGridView();
        FieldNameCol = new System.Windows.Forms.DataGridViewTextBoxColumn();
        FieldValueCol = new System.Windows.Forms.DataGridViewTextBoxColumn();
        notesGroup = new System.Windows.Forms.GroupBox();
        fullNotesBox = new System.Windows.Forms.TextBox();
        footerPanel = new System.Windows.Forms.Panel();
        closeButton = new System.Windows.Forms.Button();
        headerPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)fieldsGrid).BeginInit();
        notesGroup.SuspendLayout();
        footerPanel.SuspendLayout();
        SuspendLayout();

        headerPanel.BackColor = System.Drawing.Color.FromArgb(20, 34, 53);
        headerPanel.Controls.Add(subtitleLabel);
        headerPanel.Controls.Add(titleLabel);
        headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
        headerPanel.Padding = new System.Windows.Forms.Padding(18, 12, 18, 10);
        headerPanel.Size = new System.Drawing.Size(720, 72);

        titleLabel.AutoSize = true;
        titleLabel.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
        titleLabel.ForeColor = System.Drawing.Color.White;
        titleLabel.Location = new System.Drawing.Point(18, 12);
        titleLabel.Text = "Record Details";

        subtitleLabel.AutoSize = true;
        subtitleLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F);
        subtitleLabel.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225);
        subtitleLabel.Location = new System.Drawing.Point(18, 42);
        subtitleLabel.Text = "Complete untruncated record information";

        fieldsGrid.AllowUserToAddRows = false;
        fieldsGrid.AllowUserToDeleteRows = false;
        fieldsGrid.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
        fieldsGrid.BackgroundColor = System.Drawing.Color.White;
        fieldsGrid.BorderStyle = System.Windows.Forms.BorderStyle.None;
        fieldsGrid.ColumnHeadersHeight = 36;
        fieldsGrid.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] { FieldNameCol, FieldValueCol });
        fieldsGrid.Dock = System.Windows.Forms.DockStyle.Fill;
        fieldsGrid.ReadOnly = true;
        fieldsGrid.RowHeadersVisible = false;
        fieldsGrid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;

        FieldNameCol.FillWeight = 32F;
        FieldNameCol.HeaderText = "Field";
        FieldNameCol.Name = "FieldNameCol";
        FieldNameCol.ReadOnly = true;

        FieldValueCol.FillWeight = 68F;
        FieldValueCol.HeaderText = "Value";
        FieldValueCol.Name = "FieldValueCol";
        FieldValueCol.ReadOnly = true;

        notesGroup.Controls.Add(fullNotesBox);
        notesGroup.Dock = System.Windows.Forms.DockStyle.Bottom;
        notesGroup.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        notesGroup.Padding = new System.Windows.Forms.Padding(12, 8, 12, 12);
        notesGroup.Size = new System.Drawing.Size(720, 175);
        notesGroup.Text = "Full Remarks / Details / Policy Notes";

        fullNotesBox.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
        fullNotesBox.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        fullNotesBox.Dock = System.Windows.Forms.DockStyle.Fill;
        fullNotesBox.Font = new System.Drawing.Font("Segoe UI", 9.75F);
        fullNotesBox.Multiline = true;
        fullNotesBox.ReadOnly = true;
        fullNotesBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;

        footerPanel.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
        footerPanel.Controls.Add(closeButton);
        footerPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        footerPanel.Padding = new System.Windows.Forms.Padding(16, 8, 16, 10);
        footerPanel.Size = new System.Drawing.Size(720, 52);

        closeButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        closeButton.DialogResult = System.Windows.Forms.DialogResult.OK;
        closeButton.Location = new System.Drawing.Point(614, 8);
        closeButton.Size = new System.Drawing.Size(90, 34);
        closeButton.Text = "Close";

        AcceptButton = closeButton;
        CancelButton = closeButton;
        ClientSize = new System.Drawing.Size(720, 560);
        MinimumSize = new System.Drawing.Size(600, 460);
        Controls.Add(fieldsGrid);
        Controls.Add(notesGroup);
        Controls.Add(footerPanel);
        Controls.Add(headerPanel);
        Font = new System.Drawing.Font("Segoe UI", 9.75F);
        Name = "TenantRecordDetailsDialogForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = "RevCare Auto Hub CRM — Record Details";

        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)fieldsGrid).EndInit();
        notesGroup.ResumeLayout(false);
        notesGroup.PerformLayout();
        footerPanel.ResumeLayout(false);
        ResumeLayout(false);
    }
}
