namespace CRM_Revcare_;
partial class TenantAssignmentForm
{
    private System.Windows.Forms.ComboBox userIdInput;
    private System.Windows.Forms.Label userIdLabel;
    private System.Windows.Forms.TextBox reasonInput;
    private System.Windows.Forms.Label reasonLabel;
    private void InitializeComponent()
    {
        fieldsLayout.SuspendLayout();
        SuspendLayout();
        userIdLabel = new System.Windows.Forms.Label();
        userIdInput = new System.Windows.Forms.ComboBox();
        userIdLabel.Name = "userIdLabel"; userIdLabel.Text = "Staff member *";
        userIdLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        userIdLabel.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
        userIdLabel.AutoSize = true; userIdLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        userIdInput.Name = "userId"; userIdInput.Dock = System.Windows.Forms.DockStyle.Fill;
        userIdInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        userIdInput.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        userIdInput.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        userIdInput.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        userIdInput.IntegralHeight = false;
        userIdInput.MaxDropDownItems = 8;
        fieldsLayout.Controls.Add(userIdLabel, 0, 0); fieldsLayout.Controls.Add(userIdInput, 1, 0);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        reasonLabel = new System.Windows.Forms.Label();
        reasonInput = new System.Windows.Forms.TextBox();
        reasonLabel.Name = "reasonLabel"; reasonLabel.Text = "Assignment reason *";
        reasonLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
        reasonLabel.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
        reasonLabel.AutoSize = true; reasonLabel.Margin = new System.Windows.Forms.Padding(3, 10, 10, 8);
        reasonInput.Name = "reason"; reasonInput.Dock = System.Windows.Forms.DockStyle.Fill;
        reasonInput.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        reasonInput.PlaceholderText = "Enter assignment reason (required for audit log)...";
        reasonInput.AcceptsReturn = true;
        reasonInput.Margin = new System.Windows.Forms.Padding(3, 6, 3, 8);
        reasonInput.Multiline = true; reasonInput.ScrollBars = System.Windows.Forms.ScrollBars.Vertical; reasonInput.Height = 84;
        fieldsLayout.Controls.Add(reasonLabel, 0, 1); fieldsLayout.Controls.Add(reasonInput, 1, 1);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        fieldsLayout.RowCount = 2;
        Text = "RevCare Auto Hub CRM";
        fieldsLayout.ResumeLayout(false); fieldsLayout.PerformLayout();
        ResumeLayout(false);
    }
}
