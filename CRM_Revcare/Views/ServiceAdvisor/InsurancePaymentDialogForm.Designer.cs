namespace CRM_Revcare_;
partial class InsurancePaymentDialogForm
{
    private System.Windows.Forms.Panel headerPanel;
    private System.Windows.Forms.Label titleLabel;
    private System.Windows.Forms.Label subtitleLabel;
    private System.Windows.Forms.Panel summaryBanner;
    private System.Windows.Forms.Label summaryLabel;
    private System.Windows.Forms.TableLayoutPanel fieldsLayout;
    private System.Windows.Forms.Label amountLabel;
    private System.Windows.Forms.TextBox amountInput;
    private System.Windows.Forms.Label methodLabel;
    private System.Windows.Forms.ComboBox methodInput;
    private System.Windows.Forms.Label notesLabel;
    private System.Windows.Forms.TextBox notesInput;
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
        fieldsLayout = new System.Windows.Forms.TableLayoutPanel();
        amountLabel = new System.Windows.Forms.Label();
        amountInput = new System.Windows.Forms.TextBox();
        methodLabel = new System.Windows.Forms.Label();
        methodInput = new System.Windows.Forms.ComboBox();
        notesLabel = new System.Windows.Forms.Label();
        notesInput = new System.Windows.Forms.TextBox();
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
        titleLabel.Text = "Record Insurer Remittance";

        subtitleLabel.AutoSize = true;
        subtitleLabel.Font = new System.Drawing.Font("Segoe UI", 9F);
        subtitleLabel.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225);
        subtitleLabel.Location = new System.Drawing.Point(20, 38);
        subtitleLabel.Text = "Post actual insurer settlement funds against an approved claim";

        headerPanel.Controls.Add(titleLabel);
        headerPanel.Controls.Add(subtitleLabel);

        summaryBanner.Dock = System.Windows.Forms.DockStyle.Top;
        summaryBanner.Height = 64;
        summaryBanner.BackColor = System.Drawing.Color.FromArgb(236, 253, 245);
        summaryBanner.Padding = new System.Windows.Forms.Padding(20, 10, 20, 10);
        summaryLabel.Dock = System.Windows.Forms.DockStyle.Fill;
        summaryLabel.Font = new System.Drawing.Font("Segoe UI", 9.25F, System.Drawing.FontStyle.Bold);
        summaryLabel.ForeColor = System.Drawing.Color.FromArgb(6, 95, 70);
        summaryBanner.Controls.Add(summaryLabel);

        fieldsLayout.Dock = System.Windows.Forms.DockStyle.Fill;
        fieldsLayout.Padding = new System.Windows.Forms.Padding(22, 16, 22, 8);
        fieldsLayout.ColumnCount = 2;
        fieldsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 165F));
        fieldsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));

        void AddRow(int row, System.Windows.Forms.Label lbl, string text, System.Windows.Forms.Control ctrl)
        {
            lbl.Text = text;
            lbl.AutoSize = true;
            lbl.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            lbl.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
            lbl.Margin = new System.Windows.Forms.Padding(0, 8, 10, 6);
            ctrl.Dock = System.Windows.Forms.DockStyle.Fill;
            ctrl.Margin = new System.Windows.Forms.Padding(0, 5, 0, 8);
            fieldsLayout.Controls.Add(lbl, 0, row);
            fieldsLayout.Controls.Add(ctrl, 1, row);
            fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        }

        amountInput.PlaceholderText = "0.00";
        AddRow(0, amountLabel, "Amount Paid *", amountInput);

        methodInput.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        methodInput.Items.AddRange(new object[] { "Bank Transfer", "Check", "GCash", "Card", "Cash" });
        methodInput.SelectedIndex = 0;
        AddRow(1, methodLabel, "Payment Method *", methodInput);

        notesInput.Multiline = true;
        notesInput.Height = 76;
        notesInput.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
        notesInput.PlaceholderText = "Bank reference #, check number, or remittance batch...";
        AddRow(2, notesLabel, "Reference Notes", notesInput);

        errorLabel.AutoSize = true;
        errorLabel.MaximumSize = new System.Drawing.Size(520, 0);
        errorLabel.ForeColor = System.Drawing.Color.FromArgb(185, 28, 28);
        errorLabel.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
        errorLabel.Padding = new System.Windows.Forms.Padding(0, 6, 0, 0);
        errorLabel.Text = "";
        fieldsLayout.Controls.Add(errorLabel, 1, 3);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        fieldsLayout.RowCount = 4;

        footerPanel.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
        footerPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        footerPanel.Height = 56;
        footerPanel.Padding = new System.Windows.Forms.Padding(16, 10, 16, 10);

        submitButton.Dock = System.Windows.Forms.DockStyle.Right;
        submitButton.Size = new System.Drawing.Size(172, 36);
        submitButton.Text = "Record Remittance";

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
        ClientSize = new System.Drawing.Size(600, 420);
        MinimumSize = new System.Drawing.Size(560, 400);
        FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        BackColor = System.Drawing.Color.White;
        Font = new System.Drawing.Font("Segoe UI", 9.5F);
        Name = "InsurancePaymentDialogForm";
        Text = "RevCare Auto Hub CRM — Record Insurer Payment";

        Controls.Add(fieldsLayout);
        Controls.Add(summaryBanner);
        Controls.Add(footerPanel);
        Controls.Add(headerPanel);
        ResumeLayout(false);
    }
}
