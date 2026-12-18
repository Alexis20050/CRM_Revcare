namespace CRM_Revcare_;
partial class TenantJobOrderForm
{
    private System.Windows.Forms.Label customerIdLabel;
    private System.Windows.Forms.ComboBox customerIdInput;
    private System.Windows.Forms.Label vehicleIdLabel;
    private System.Windows.Forms.ComboBox vehicleIdInput;
    private System.Windows.Forms.Label vehicleDetailsLabel;
    private System.Windows.Forms.TextBox vehicleDetailsInput;
    private System.Windows.Forms.Label totalEstimatedCostLabel;
    private System.Windows.Forms.TextBox totalEstimatedCostInput;
    private System.Windows.Forms.Label startedAtLabel;
    private System.Windows.Forms.DateTimePicker startedAtInput;
    private System.Windows.Forms.Label inquiryNotesLabel;
    private System.Windows.Forms.TextBox inquiryNotesInput;
    private System.Windows.Forms.Label servicePlanLabel;
    private System.Windows.Forms.ComboBox servicePlanInput;
    private System.Windows.Forms.Label requestedServicesLabel;
    private System.Windows.Forms.Panel servicesContainerPanel;
    private System.Windows.Forms.Panel servicesToolbarPanel;
    private System.Windows.Forms.Panel servicesSearchPanel;
    private System.Windows.Forms.TextBox serviceSearchInput;
    private System.Windows.Forms.Label servicesSummaryLabel;
    private System.Windows.Forms.Button clearServicesButton;
    private System.Windows.Forms.CheckedListBox requestedServicesInput;
    private void InitializeComponent()
    {
        fieldsLayout.SuspendLayout();
        SuspendLayout();

        fieldsLayout.ColumnStyles.Clear();
        fieldsLayout.ColumnCount = 2;
        fieldsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 48F));
        fieldsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 52F));

        // Left Card: Customer, Vehicle & Notes
        var leftCard = new System.Windows.Forms.Panel
        {
            Dock = System.Windows.Forms.DockStyle.Top,
            Height = 390,
            BackColor = System.Drawing.Color.FromArgb(248, 250, 252),
            Padding = new System.Windows.Forms.Padding(14, 10, 14, 12),
            Margin = new System.Windows.Forms.Padding(0, 4, 10, 4),
            BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
        };
        var leftGrid = new System.Windows.Forms.TableLayoutPanel
        {
            Dock = System.Windows.Forms.DockStyle.Fill,
            ColumnCount = 2,
            BackColor = System.Drawing.Color.Transparent
        };
        leftGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 145));
        leftGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));

        var leftHeader = new System.Windows.Forms.Label
        {
            Text = "1. Customer & Vehicle Intake",
            UseMnemonic = false,
            Dock = System.Windows.Forms.DockStyle.Top,
            Height = 26,
            Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold),
            ForeColor = System.Drawing.Color.FromArgb(30, 58, 95)
        };

        customerIdLabel = new System.Windows.Forms.Label();
        customerIdInput = new System.Windows.Forms.ComboBox();
        customerIdLabel.Name = "customerIdLabel"; customerIdLabel.Text = "Customer *";
        customerIdLabel.AutoSize = true; customerIdLabel.Margin = new System.Windows.Forms.Padding(0, 9, 8, 6);
        customerIdInput.Name = "customerId"; customerIdInput.Dock = System.Windows.Forms.DockStyle.Fill;
        customerIdInput.Margin = new System.Windows.Forms.Padding(0, 5, 0, 6);
        customerIdInput.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        customerIdInput.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems; customerIdInput.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        customerIdInput.DropDownWidth = 520;
        leftGrid.Controls.Add(customerIdLabel, 0, 0); leftGrid.Controls.Add(customerIdInput, 1, 0);
        leftGrid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        vehicleIdLabel = new System.Windows.Forms.Label();
        vehicleIdInput = new System.Windows.Forms.ComboBox();
        vehicleIdLabel.Name = "vehicleIdLabel"; vehicleIdLabel.Text = "Registered vehicle";
        vehicleIdLabel.AutoSize = true; vehicleIdLabel.Margin = new System.Windows.Forms.Padding(0, 9, 8, 6);
        vehicleIdInput.Name = "vehicleId"; vehicleIdInput.Dock = System.Windows.Forms.DockStyle.Fill;
        vehicleIdInput.Margin = new System.Windows.Forms.Padding(0, 5, 0, 6);
        vehicleIdInput.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        vehicleIdInput.DropDownWidth = 520;
        leftGrid.Controls.Add(vehicleIdLabel, 0, 1); leftGrid.Controls.Add(vehicleIdInput, 1, 1);
        leftGrid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        vehicleDetailsLabel = new System.Windows.Forms.Label();
        vehicleDetailsInput = new System.Windows.Forms.TextBox();
        vehicleDetailsLabel.Name = "vehicleDetailsLabel"; vehicleDetailsLabel.Text = "Vehicle details *";
        vehicleDetailsLabel.AutoSize = true; vehicleDetailsLabel.Margin = new System.Windows.Forms.Padding(0, 9, 8, 6);
        vehicleDetailsInput.Name = "vehicleDetails"; vehicleDetailsInput.Dock = System.Windows.Forms.DockStyle.Fill;
        vehicleDetailsInput.Margin = new System.Windows.Forms.Padding(0, 5, 0, 6);
        vehicleDetailsInput.PlaceholderText = "e.g. 2022 Toyota Vios 1.3 E (NBC-1234)";
        leftGrid.Controls.Add(vehicleDetailsLabel, 0, 2); leftGrid.Controls.Add(vehicleDetailsInput, 1, 2);
        leftGrid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        totalEstimatedCostLabel = new System.Windows.Forms.Label();
        totalEstimatedCostInput = new System.Windows.Forms.TextBox();
        totalEstimatedCostLabel.Name = "totalEstimatedCostLabel"; totalEstimatedCostLabel.Text = "Approved estimate (₱)";
        totalEstimatedCostLabel.AutoSize = true; totalEstimatedCostLabel.Margin = new System.Windows.Forms.Padding(0, 9, 8, 6);
        totalEstimatedCostInput.Name = "totalEstimatedCost"; totalEstimatedCostInput.Dock = System.Windows.Forms.DockStyle.Fill;
        totalEstimatedCostInput.Margin = new System.Windows.Forms.Padding(0, 5, 0, 6);
        leftGrid.Controls.Add(totalEstimatedCostLabel, 0, 3); leftGrid.Controls.Add(totalEstimatedCostInput, 1, 3);
        leftGrid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        startedAtLabel = new System.Windows.Forms.Label();
        startedAtInput = new System.Windows.Forms.DateTimePicker();
        startedAtLabel.Name = "startedAtLabel"; startedAtLabel.Text = "Started at";
        startedAtLabel.AutoSize = true; startedAtLabel.Margin = new System.Windows.Forms.Padding(0, 9, 8, 6);
        startedAtLabel.Visible = false;
        startedAtInput.Name = "startedAt"; startedAtInput.Dock = System.Windows.Forms.DockStyle.Fill;
        startedAtInput.Margin = new System.Windows.Forms.Padding(0, 5, 0, 6);
        startedAtInput.Format = System.Windows.Forms.DateTimePickerFormat.Custom; startedAtInput.CustomFormat = "yyyy-MM-dd HH:mm";
        startedAtInput.Visible = false;
        leftGrid.Controls.Add(startedAtLabel, 0, 4); leftGrid.Controls.Add(startedAtInput, 1, 4);
        leftGrid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        inquiryNotesLabel = new System.Windows.Forms.Label();
        inquiryNotesInput = new System.Windows.Forms.TextBox();
        inquiryNotesLabel.Name = "inquiryNotesLabel"; inquiryNotesLabel.Text = "Intake notes";
        inquiryNotesLabel.AutoSize = true; inquiryNotesLabel.Margin = new System.Windows.Forms.Padding(0, 9, 8, 6);
        inquiryNotesInput.Name = "inquiryNotes"; inquiryNotesInput.Dock = System.Windows.Forms.DockStyle.Fill;
        inquiryNotesInput.Margin = new System.Windows.Forms.Padding(0, 5, 0, 6);
        inquiryNotesInput.Multiline = true; inquiryNotesInput.ScrollBars = System.Windows.Forms.ScrollBars.Vertical; inquiryNotesInput.Height = 96;
        inquiryNotesInput.PlaceholderText = "Optional: customer concern, symptoms, or bay notes...";
        leftGrid.Controls.Add(inquiryNotesLabel, 0, 5); leftGrid.Controls.Add(inquiryNotesInput, 1, 5);
        leftGrid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        leftGrid.RowCount = 6;

        leftCard.Controls.Add(leftGrid);
        leftCard.Controls.Add(leftHeader);

        // Right Card: Service Plan & Requested Services
        var rightCard = new System.Windows.Forms.Panel
        {
            Dock = System.Windows.Forms.DockStyle.Top,
            Height = 390,
            BackColor = System.Drawing.Color.FromArgb(248, 250, 252),
            Padding = new System.Windows.Forms.Padding(14, 10, 14, 12),
            Margin = new System.Windows.Forms.Padding(6, 4, 0, 4),
            BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle
        };
        var rightHeader = new System.Windows.Forms.Label
        {
            Text = "2. Services & Package Selection",
            UseMnemonic = false,
            Dock = System.Windows.Forms.DockStyle.Top,
            Height = 26,
            Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold),
            ForeColor = System.Drawing.Color.FromArgb(30, 58, 95)
        };

        var planPanel = new System.Windows.Forms.Panel { Dock = System.Windows.Forms.DockStyle.Top, Height = 54, BackColor = System.Drawing.Color.Transparent, Padding = new System.Windows.Forms.Padding(0, 4, 0, 6) };
        servicePlanLabel = new System.Windows.Forms.Label();
        servicePlanInput = new System.Windows.Forms.ComboBox();
        servicePlanLabel.Name = "servicePlanLabel"; servicePlanLabel.Text = "Service / Detailing Plan (Optional Preset)";
        servicePlanLabel.Dock = System.Windows.Forms.DockStyle.Top;
        servicePlanLabel.Height = 18;
        servicePlanLabel.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
        servicePlanLabel.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105);
        servicePlanInput.Name = "servicePlan"; servicePlanInput.Dock = System.Windows.Forms.DockStyle.Bottom;
        servicePlanInput.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        servicePlanInput.DropDownWidth = 520;
        planPanel.Controls.Add(servicePlanInput);
        planPanel.Controls.Add(servicePlanLabel);

        requestedServicesLabel = new System.Windows.Forms.Label();
        servicesContainerPanel = new System.Windows.Forms.Panel();
        servicesToolbarPanel = new System.Windows.Forms.Panel();
        servicesSearchPanel = new System.Windows.Forms.Panel();
        serviceSearchInput = new System.Windows.Forms.TextBox();
        servicesSummaryLabel = new System.Windows.Forms.Label();
        clearServicesButton = new System.Windows.Forms.Button();
        requestedServicesInput = new System.Windows.Forms.CheckedListBox();

        requestedServicesLabel.Name = "requestedServicesLabel"; requestedServicesLabel.Text = "Requested services *";
        requestedServicesLabel.Dock = System.Windows.Forms.DockStyle.Top;
        requestedServicesLabel.Height = 20;
        requestedServicesLabel.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
        requestedServicesLabel.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105);

        servicesContainerPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        servicesContainerPanel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        servicesContainerPanel.BackColor = System.Drawing.Color.White;

        servicesToolbarPanel.Dock = System.Windows.Forms.DockStyle.Top;
        servicesToolbarPanel.Height = 30;
        servicesToolbarPanel.BackColor = System.Drawing.Color.FromArgb(241, 245, 249);
        servicesToolbarPanel.Padding = new System.Windows.Forms.Padding(8, 0, 8, 0);

        servicesSummaryLabel.Dock = System.Windows.Forms.DockStyle.Fill;
        servicesSummaryLabel.Text = "0 services selected  •  Est. ₱0.00";
        servicesSummaryLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        servicesSummaryLabel.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
        servicesSummaryLabel.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);

        clearServicesButton.Dock = System.Windows.Forms.DockStyle.Right;
        clearServicesButton.Text = "Clear";
        clearServicesButton.Width = 56;
        clearServicesButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
        clearServicesButton.FlatAppearance.BorderSize = 0;
        clearServicesButton.BackColor = System.Drawing.Color.Transparent;
        clearServicesButton.ForeColor = System.Drawing.Color.FromArgb(37, 99, 235);
        clearServicesButton.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
        clearServicesButton.Cursor = System.Windows.Forms.Cursors.Hand;

        servicesToolbarPanel.Controls.Add(servicesSummaryLabel);
        servicesToolbarPanel.Controls.Add(clearServicesButton);

        servicesSearchPanel.Dock = System.Windows.Forms.DockStyle.Top;
        servicesSearchPanel.Height = 32;
        servicesSearchPanel.Padding = new System.Windows.Forms.Padding(6, 4, 6, 4);
        servicesSearchPanel.BackColor = System.Drawing.Color.White;

        serviceSearchInput.Dock = System.Windows.Forms.DockStyle.Fill;
        serviceSearchInput.PlaceholderText = "Filter services by name...";
        serviceSearchInput.Font = new System.Drawing.Font("Segoe UI", 8.75F);
        servicesSearchPanel.Controls.Add(serviceSearchInput);

        requestedServicesInput.Name = "requestedServices";
        requestedServicesInput.Dock = System.Windows.Forms.DockStyle.Fill;
        requestedServicesInput.BorderStyle = System.Windows.Forms.BorderStyle.None;
        requestedServicesInput.BackColor = System.Drawing.Color.White;
        requestedServicesInput.Font = new System.Drawing.Font("Segoe UI", 9.5F);
        requestedServicesInput.IntegralHeight = false;
        requestedServicesInput.CheckOnClick = true;

        servicesContainerPanel.Controls.Add(requestedServicesInput);
        servicesContainerPanel.Controls.Add(servicesSearchPanel);
        servicesContainerPanel.Controls.Add(servicesToolbarPanel);

        rightCard.Controls.Add(servicesContainerPanel);
        rightCard.Controls.Add(requestedServicesLabel);
        rightCard.Controls.Add(planPanel);
        rightCard.Controls.Add(rightHeader);

        fieldsLayout.Controls.Add(leftCard, 0, 0);
        fieldsLayout.Controls.Add(rightCard, 1, 0);
        fieldsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        fieldsLayout.RowCount = 1;
        Text = "RevCare Auto Hub CRM";
        fieldsLayout.ResumeLayout(false); fieldsLayout.PerformLayout();
        ResumeLayout(false);
    }
}

