namespace CRM_Revcare_;

partial class TenantVehicleManagerDialogForm
{
    private System.ComponentModel.IContainer components = null;
    private System.Windows.Forms.Panel headerPanel;
    private System.Windows.Forms.Label titleLabel;
    private System.Windows.Forms.Label subtitleLabel;
    private System.Windows.Forms.Panel addPanel;
    private System.Windows.Forms.TextBox plateInput;
    private System.Windows.Forms.TextBox makeInput;
    private System.Windows.Forms.TextBox modelInput;
    private System.Windows.Forms.TextBox yearInput;
    private System.Windows.Forms.TextBox colorInput;
    private System.Windows.Forms.Button addVehicleButton;
    private System.Windows.Forms.DataGridView vehiclesGrid;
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
        addPanel = new System.Windows.Forms.Panel();
        plateInput = new System.Windows.Forms.TextBox();
        makeInput = new System.Windows.Forms.TextBox();
        modelInput = new System.Windows.Forms.TextBox();
        yearInput = new System.Windows.Forms.TextBox();
        colorInput = new System.Windows.Forms.TextBox();
        addVehicleButton = new System.Windows.Forms.Button();
        vehiclesGrid = new System.Windows.Forms.DataGridView();
        footerPanel = new System.Windows.Forms.Panel();
        closeButton = new System.Windows.Forms.Button();
        headerPanel.SuspendLayout();
        addPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)vehiclesGrid).BeginInit();
        footerPanel.SuspendLayout();
        SuspendLayout();

        headerPanel.BackColor = System.Drawing.Color.FromArgb(20, 34, 53);
        headerPanel.Controls.Add(subtitleLabel);
        headerPanel.Controls.Add(titleLabel);
        headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
        headerPanel.Size = new System.Drawing.Size(780, 68);

        titleLabel.AutoSize = true;
        titleLabel.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold);
        titleLabel.ForeColor = System.Drawing.Color.White;
        titleLabel.Location = new System.Drawing.Point(16, 10);
        titleLabel.Text = "Customer Vehicles";

        subtitleLabel.AutoSize = true;
        subtitleLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F);
        subtitleLabel.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225);
        subtitleLabel.Location = new System.Drawing.Point(16, 38);
        subtitleLabel.Text = "View registered vehicles or add a new vehicle record";

        addPanel.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
        addPanel.Controls.AddRange(new System.Windows.Forms.Control[] { plateInput, makeInput, modelInput, yearInput, colorInput, addVehicleButton });
        addPanel.Dock = System.Windows.Forms.DockStyle.Top;
        addPanel.Size = new System.Drawing.Size(780, 56);

        plateInput.Location = new System.Drawing.Point(16, 15);
        plateInput.Size = new System.Drawing.Size(125, 25);
        plateInput.PlaceholderText = "Plate * (ABC-1234)";

        makeInput.Location = new System.Drawing.Point(147, 15);
        makeInput.Size = new System.Drawing.Size(125, 25);
        makeInput.PlaceholderText = "Make (Toyota)";

        modelInput.Location = new System.Drawing.Point(278, 15);
        modelInput.Size = new System.Drawing.Size(132, 25);
        modelInput.PlaceholderText = "Model (Vios)";

        yearInput.Location = new System.Drawing.Point(416, 15);
        yearInput.Size = new System.Drawing.Size(80, 25);
        yearInput.PlaceholderText = "Year (2023)";

        colorInput.Location = new System.Drawing.Point(502, 15);
        colorInput.Size = new System.Drawing.Size(112, 25);
        colorInput.PlaceholderText = "Color (White)";

        addVehicleButton.Location = new System.Drawing.Point(622, 11);
        addVehicleButton.Size = new System.Drawing.Size(142, 34);
        addVehicleButton.Text = "+ Add Vehicle";

        vehiclesGrid.Dock = System.Windows.Forms.DockStyle.Fill;

        footerPanel.BackColor = System.Drawing.Color.FromArgb(245, 247, 250);
        footerPanel.Controls.Add(closeButton);
        footerPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        footerPanel.Size = new System.Drawing.Size(780, 50);

        closeButton.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        closeButton.DialogResult = System.Windows.Forms.DialogResult.OK;
        closeButton.Location = new System.Drawing.Point(674, 8);
        closeButton.Size = new System.Drawing.Size(90, 34);
        closeButton.Text = "Close";

        CancelButton = closeButton;
        ClientSize = new System.Drawing.Size(780, 480);
        MinimumSize = new System.Drawing.Size(700, 420);
        Controls.Add(vehiclesGrid);
        Controls.Add(addPanel);
        Controls.Add(footerPanel);
        Controls.Add(headerPanel);
        Font = new System.Drawing.Font("Segoe UI", 9.5F);
        Name = "TenantVehicleManagerDialogForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = "RevCare Auto Hub CRM — Manage Customer Vehicles";

        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        addPanel.ResumeLayout(false);
        addPanel.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)vehiclesGrid).EndInit();
        footerPanel.ResumeLayout(false);
        ResumeLayout(false);
    }
}
