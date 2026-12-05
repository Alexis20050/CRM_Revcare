namespace CRM_Revcare_
{
    partial class JobOrderPage
    {
        internal System.Windows.Forms.TextBox customer;
        internal System.Windows.Forms.Label customerLabel;
        internal System.Windows.Forms.Button browseCustomerButton;
        internal System.Windows.Forms.Button clearCustomerButton;
        internal System.Windows.Forms.Button searchButton;
        internal System.Windows.Forms.Button printMechanicCopyButton;
        internal System.Windows.Forms.Button assignMechanicButton;
        internal System.Windows.Forms.Button cancelJobButton;
        internal System.Windows.Forms.DataGridViewTextBoxColumn assignedMechanicColumn;
        private System.Windows.Forms.FlowLayoutPanel entryActions;
        internal System.Windows.Forms.Button viewTasksButton;
        private System.Windows.Forms.Button addRecordButton;
        private System.Windows.Forms.Button editRecordButton;
        internal System.Windows.Forms.TextBox assignedMechanic;
        internal System.Windows.Forms.Label assignedMechanicLabel;
        internal System.Windows.Forms.TextBox estimatedCost;
        private System.Windows.Forms.Label estimatedCostLabel;
        internal System.Windows.Forms.TextBox vehicleDetails;
        private System.Windows.Forms.Label vehicleDetailsLabel;
        internal System.Windows.Forms.TextBox inquiryNotes;
        private System.Windows.Forms.Label inquiryNotesLabel;
        internal System.Windows.Forms.CheckedListBox requestedServices;
        internal System.Windows.Forms.Label paymentRequirement;
        internal System.Windows.Forms.CheckBox inspectionPassed;
        internal System.Windows.Forms.Button refreshPaymentStatus;
        internal System.Windows.Forms.Button assignMechanicDialogButton;
        internal System.Windows.Forms.Button assignMechanicButtonLeft;
        internal System.Windows.Forms.Label requestedServicesLabel;
        private System.ComponentModel.IContainer components = null;
        protected override void Dispose(bool disposing)
        {
            if (disposing) components?.Dispose();
            base.Dispose(disposing);
        }
        private void InitializeComponent()
        {
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
            listPanel = new System.Windows.Forms.Panel();
            recordsGrid = new System.Windows.Forms.DataGridView();
            actionsPanel = new System.Windows.Forms.Panel();
            deleteButton = new System.Windows.Forms.Button();
            refreshButton = new System.Windows.Forms.Button();
            resultLabel = new System.Windows.Forms.Label();
            toolbar = new System.Windows.Forms.Panel();
            filterLayout = new System.Windows.Forms.TableLayoutPanel();
            search = new System.Windows.Forms.TextBox();
            searchButton = new System.Windows.Forms.Button();
            statusFilter = new System.Windows.Forms.ComboBox();
            clear = new System.Windows.Forms.Button();
            titleLabel = new System.Windows.Forms.Label();
            count = new System.Windows.Forms.Label();
            editorPanel = new System.Windows.Forms.Panel();
            modeLabel = new System.Windows.Forms.Label();
            idLabel = new System.Windows.Forms.Label();
            recordIdBox = new System.Windows.Forms.TextBox();
            newButton = new System.Windows.Forms.Button();
            customerLabel = new System.Windows.Forms.Label();
            customer = new System.Windows.Forms.TextBox();
            browseCustomerButton = new System.Windows.Forms.Button();
            clearCustomerButton = new System.Windows.Forms.Button();
            vehicleDetailsLabel = new System.Windows.Forms.Label();
            vehicleDetails = new System.Windows.Forms.TextBox();
            estimateLabel = new System.Windows.Forms.Label();
            estimate = new System.Windows.Forms.TextBox();
            estimatedCostLabel = new System.Windows.Forms.Label();
            estimatedCost = new System.Windows.Forms.TextBox();
            inquiryNotesLabel = new System.Windows.Forms.Label();
            inquiryNotes = new System.Windows.Forms.TextBox();
            statusLabel = new System.Windows.Forms.Label();
            status = new System.Windows.Forms.ComboBox();
            assignedMechanicLabel = new System.Windows.Forms.Label();
            assignedMechanic = new System.Windows.Forms.TextBox();
            assignMechanicButtonLeft = new System.Windows.Forms.Button();
            startedLabel = new System.Windows.Forms.Label();
            started = new System.Windows.Forms.DateTimePicker();
            saveButton = new System.Windows.Forms.Button();
            inspectionPassed = new System.Windows.Forms.CheckBox();
            requestedServicesLabel = new System.Windows.Forms.Label();
            requestedServices = new System.Windows.Forms.CheckedListBox();
            paymentRequirement = new System.Windows.Forms.Label();
            refreshPaymentStatus = new System.Windows.Forms.Button();
            assignMechanicDialogButton = new System.Windows.Forms.Button();
            assignMechanicButton = new System.Windows.Forms.Button();
            entryActions = new System.Windows.Forms.FlowLayoutPanel();
            addRecordButton = new System.Windows.Forms.Button();
            editRecordButton = new System.Windows.Forms.Button();
            viewTasksButton = new System.Windows.Forms.Button();
            printMechanicCopyButton = new System.Windows.Forms.Button();
            cancelJobButton = new System.Windows.Forms.Button();
            archiveJobButton = new System.Windows.Forms.Button();
            viewArchivedJobsButton = new System.Windows.Forms.Button();
            listPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)recordsGrid).BeginInit();
            actionsPanel.SuspendLayout();
            toolbar.SuspendLayout();
            filterLayout.SuspendLayout();
            editorPanel.SuspendLayout();
            entryActions.SuspendLayout();
            SuspendLayout();
            // 
            // listPanel
            // 
            listPanel.Controls.Add(recordsGrid);
            listPanel.Controls.Add(actionsPanel);
            listPanel.Controls.Add(resultLabel);
            listPanel.Controls.Add(toolbar);
            listPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            listPanel.Location = new System.Drawing.Point(9, 70);
            listPanel.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            listPanel.Name = "listPanel";
            listPanel.Size = new System.Drawing.Size(427, 792);
            listPanel.TabIndex = 0;
            // 
            // recordsGrid
            // 
            recordsGrid.AllowUserToAddRows = false;
            recordsGrid.AllowUserToDeleteRows = false;
            recordsGrid.AllowUserToResizeRows = false;
            dataGridViewCellStyle1.BackColor = System.Drawing.SystemColors.ControlLight;
            recordsGrid.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle1;
            recordsGrid.BackgroundColor = System.Drawing.SystemColors.Window;
            recordsGrid.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal;
            dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle2.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            dataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            recordsGrid.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle2;
            recordsGrid.ColumnHeadersHeight = 42;
            recordsGrid.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dataGridViewCellStyle3.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle3.BackColor = System.Drawing.SystemColors.Window;
            dataGridViewCellStyle3.Font = new System.Drawing.Font("Segoe UI", 9F);
            dataGridViewCellStyle3.ForeColor = System.Drawing.SystemColors.ControlText;
            dataGridViewCellStyle3.Padding = new System.Windows.Forms.Padding(6, 5, 6, 5);
            dataGridViewCellStyle3.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle3.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle3.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            recordsGrid.DefaultCellStyle = dataGridViewCellStyle3;
            recordsGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            recordsGrid.GridColor = System.Drawing.SystemColors.ControlLight;
            recordsGrid.Location = new System.Drawing.Point(0, 149);
            recordsGrid.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            recordsGrid.MultiSelect = false;
            recordsGrid.Name = "recordsGrid";
            recordsGrid.ReadOnly = true;
            recordsGrid.RowHeadersVisible = false;
            recordsGrid.RowHeadersWidth = 51;
            recordsGrid.RowTemplate.Height = 36;
            recordsGrid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            recordsGrid.Size = new System.Drawing.Size(427, 509);
            recordsGrid.TabIndex = 0;
            // 
            // actionsPanel
            // 
            actionsPanel.Controls.Add(deleteButton);
            actionsPanel.Controls.Add(refreshButton);
            actionsPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            actionsPanel.Location = new System.Drawing.Point(0, 658);
            actionsPanel.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            actionsPanel.Name = "actionsPanel";
            actionsPanel.Size = new System.Drawing.Size(427, 61);
            actionsPanel.TabIndex = 1;
            // 
            // deleteButton
            // 
            deleteButton.Enabled = false;
            deleteButton.Location = new System.Drawing.Point(0, 8);
            deleteButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            deleteButton.Name = "deleteButton";
            deleteButton.Size = new System.Drawing.Size(269, 43);
            deleteButton.TabIndex = 0;
            deleteButton.Text = "📦 Archive Selected Job Order";
            // 
            // refreshButton
            // 
            refreshButton.Location = new System.Drawing.Point(280, 8);
            refreshButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            refreshButton.Name = "refreshButton";
            refreshButton.Size = new System.Drawing.Size(131, 43);
            refreshButton.TabIndex = 1;
            refreshButton.Text = "Refresh List";
            // 
            // resultLabel
            // 
            resultLabel.Dock = System.Windows.Forms.DockStyle.Bottom;
            resultLabel.Location = new System.Drawing.Point(0, 719);
            resultLabel.Name = "resultLabel";
            resultLabel.Padding = new System.Windows.Forms.Padding(3, 4, 3, 4);
            resultLabel.Size = new System.Drawing.Size(427, 73);
            resultLabel.TabIndex = 2;
            resultLabel.Text = "Fill the fields and save, or select a row to edit.";
            // 
            // toolbar
            // 
            toolbar.Controls.Add(filterLayout);
            toolbar.Controls.Add(titleLabel);
            toolbar.Controls.Add(count);
            toolbar.Dock = System.Windows.Forms.DockStyle.Top;
            toolbar.Location = new System.Drawing.Point(0, 0);
            toolbar.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            toolbar.Name = "toolbar";
            toolbar.Size = new System.Drawing.Size(427, 149);
            toolbar.TabIndex = 3;
            // 
            // filterLayout
            // 
            filterLayout.ColumnCount = 4;
            filterLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            filterLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 86F));
            filterLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 177F));
            filterLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 74F));
            filterLayout.Controls.Add(search, 0, 0);
            filterLayout.Controls.Add(searchButton, 1, 0);
            filterLayout.Controls.Add(statusFilter, 2, 0);
            filterLayout.Controls.Add(clear, 3, 0);
            filterLayout.Dock = System.Windows.Forms.DockStyle.Top;
            filterLayout.Location = new System.Drawing.Point(0, 40);
            filterLayout.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            filterLayout.MaximumSize = new System.Drawing.Size(869, 0);
            filterLayout.Name = "filterLayout";
            filterLayout.RowCount = 1;
            filterLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 20F));
            filterLayout.Size = new System.Drawing.Size(427, 0);
            filterLayout.TabIndex = 0;
            // 
            // search
            // 
            search.AccessibleName = "Search job orders";
            search.Dock = System.Windows.Forms.DockStyle.Fill;
            search.Location = new System.Drawing.Point(3, 4);
            search.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            search.Name = "search";
            search.PlaceholderText = "Search job #, reference, customer or vehicle";
            search.Size = new System.Drawing.Size(84, 27);
            search.TabIndex = 0;
            // 
            // searchButton
            // 
            searchButton.Dock = System.Windows.Forms.DockStyle.Fill;
            searchButton.Location = new System.Drawing.Point(93, 4);
            searchButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            searchButton.Name = "searchButton";
            searchButton.Size = new System.Drawing.Size(80, 12);
            searchButton.TabIndex = 1;
            searchButton.Text = "Search";
            searchButton.UseVisualStyleBackColor = true;
            // 
            // statusFilter
            // 
            statusFilter.Dock = System.Windows.Forms.DockStyle.Fill;
            statusFilter.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            statusFilter.Items.AddRange(new object[] { "All jobs", "Waiting", "In Progress", "Completed", "Released" });
            statusFilter.Location = new System.Drawing.Point(179, 4);
            statusFilter.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            statusFilter.Name = "statusFilter";
            statusFilter.Size = new System.Drawing.Size(171, 28);
            statusFilter.TabIndex = 2;
            // 
            // clear
            // 
            clear.Dock = System.Windows.Forms.DockStyle.Fill;
            clear.Location = new System.Drawing.Point(356, 4);
            clear.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            clear.Name = "clear";
            clear.Size = new System.Drawing.Size(68, 12);
            clear.TabIndex = 3;
            clear.Text = "Clear";
            // 
            // titleLabel
            // 
            titleLabel.Dock = System.Windows.Forms.DockStyle.Top;
            titleLabel.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            titleLabel.Location = new System.Drawing.Point(0, 0);
            titleLabel.Name = "titleLabel";
            titleLabel.Size = new System.Drawing.Size(427, 40);
            titleLabel.TabIndex = 1;
            titleLabel.Text = "Job Orders";
            // 
            // count
            // 
            count.Dock = System.Windows.Forms.DockStyle.Bottom;
            count.Location = new System.Drawing.Point(0, 112);
            count.Name = "count";
            count.Size = new System.Drawing.Size(427, 37);
            count.TabIndex = 2;
            count.Text = "Showing 0 of 0 job orders.";
            // 
            // editorPanel
            // 
            editorPanel.AutoScroll = true;
            editorPanel.Controls.Add(modeLabel);
            editorPanel.Controls.Add(idLabel);
            editorPanel.Controls.Add(recordIdBox);
            editorPanel.Controls.Add(newButton);
            editorPanel.Controls.Add(customerLabel);
            editorPanel.Controls.Add(customer);
            editorPanel.Controls.Add(browseCustomerButton);
            editorPanel.Controls.Add(clearCustomerButton);
            editorPanel.Controls.Add(vehicleDetailsLabel);
            editorPanel.Controls.Add(vehicleDetails);
            editorPanel.Controls.Add(estimateLabel);
            editorPanel.Controls.Add(estimate);
            editorPanel.Controls.Add(estimatedCostLabel);
            editorPanel.Controls.Add(estimatedCost);
            editorPanel.Controls.Add(inquiryNotesLabel);
            editorPanel.Controls.Add(inquiryNotes);
            editorPanel.Controls.Add(statusLabel);
            editorPanel.Controls.Add(status);
            editorPanel.Controls.Add(assignedMechanicLabel);
            editorPanel.Controls.Add(assignedMechanic);
            editorPanel.Controls.Add(assignMechanicButtonLeft);
            editorPanel.Controls.Add(startedLabel);
            editorPanel.Controls.Add(started);
            editorPanel.Controls.Add(saveButton);
            editorPanel.Controls.Add(inspectionPassed);
            editorPanel.Controls.Add(requestedServicesLabel);
            editorPanel.Controls.Add(requestedServices);
            editorPanel.Controls.Add(paymentRequirement);
            editorPanel.Controls.Add(refreshPaymentStatus);
            editorPanel.Controls.Add(assignMechanicDialogButton);
            editorPanel.Dock = System.Windows.Forms.DockStyle.Right;
            editorPanel.Location = new System.Drawing.Point(436, 70);
            editorPanel.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            editorPanel.Name = "editorPanel";
            editorPanel.Padding = new System.Windows.Forms.Padding(14, 16, 14, 16);
            editorPanel.Size = new System.Drawing.Size(869, 792);
            editorPanel.TabIndex = 1;
            editorPanel.Visible = false;
            // 
            // modeLabel
            // 
            modeLabel.AutoSize = true;
            modeLabel.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            modeLabel.Location = new System.Drawing.Point(18, 16);
            modeLabel.Name = "modeLabel";
            modeLabel.Size = new System.Drawing.Size(141, 25);
            modeLabel.TabIndex = 0;
            modeLabel.Text = "New job order";
            // 
            // idLabel
            // 
            idLabel.AutoSize = true;
            idLabel.Location = new System.Drawing.Point(18, 51);
            idLabel.Name = "idLabel";
            idLabel.Size = new System.Drawing.Size(193, 20);
            idLabel.TabIndex = 1;
            idLabel.Text = "Record ID (auto-generated)";
            // 
            // recordIdBox
            // 
            recordIdBox.Location = new System.Drawing.Point(18, 77);
            recordIdBox.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            recordIdBox.Name = "recordIdBox";
            recordIdBox.ReadOnly = true;
            recordIdBox.Size = new System.Drawing.Size(388, 27);
            recordIdBox.TabIndex = 2;
            recordIdBox.TabStop = false;
            recordIdBox.Text = "Assigned on save";
            // 
            // newButton
            // 
            newButton.Location = new System.Drawing.Point(18, 125);
            newButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            newButton.Name = "newButton";
            newButton.Size = new System.Drawing.Size(143, 43);
            newButton.TabIndex = 0;
            newButton.Text = "New / Clear";
            newButton.Visible = false;
            // 
            // customerLabel
            // 
            customerLabel.AutoSize = true;
            customerLabel.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            customerLabel.Location = new System.Drawing.Point(18, 120);
            customerLabel.Name = "customerLabel";
            customerLabel.Size = new System.Drawing.Size(88, 20);
            customerLabel.TabIndex = 3;
            customerLabel.Text = "Customer *";
            // 
            // customer
            // 
            customer.BackColor = System.Drawing.Color.White;
            customer.Location = new System.Drawing.Point(18, 149);
            customer.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            customer.Name = "customer";
            customer.PlaceholderText = "Click [Browse...] to select customer...";
            customer.ReadOnly = true;
            customer.Size = new System.Drawing.Size(257, 27);
            customer.TabIndex = 0;
            // 
            // browseCustomerButton
            // 
            browseCustomerButton.Location = new System.Drawing.Point(281, 148);
            browseCustomerButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            browseCustomerButton.Name = "browseCustomerButton";
            browseCustomerButton.Size = new System.Drawing.Size(86, 37);
            browseCustomerButton.TabIndex = 1;
            browseCustomerButton.Text = "🔍 Browse";
            browseCustomerButton.UseVisualStyleBackColor = true;
            // 
            // clearCustomerButton
            // 
            clearCustomerButton.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            clearCustomerButton.Location = new System.Drawing.Point(373, 148);
            clearCustomerButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            clearCustomerButton.Name = "clearCustomerButton";
            clearCustomerButton.Size = new System.Drawing.Size(34, 37);
            clearCustomerButton.TabIndex = 2;
            clearCustomerButton.Text = "✕";
            clearCustomerButton.UseVisualStyleBackColor = true;
            // 
            // vehicleDetailsLabel
            // 
            vehicleDetailsLabel.AutoSize = true;
            vehicleDetailsLabel.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            vehicleDetailsLabel.Location = new System.Drawing.Point(18, 195);
            vehicleDetailsLabel.Name = "vehicleDetailsLabel";
            vehicleDetailsLabel.Size = new System.Drawing.Size(108, 20);
            vehicleDetailsLabel.TabIndex = 4;
            vehicleDetailsLabel.Text = "Vehicle details";
            // 
            // vehicleDetails
            // 
            vehicleDetails.Location = new System.Drawing.Point(18, 224);
            vehicleDetails.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            vehicleDetails.Name = "vehicleDetails";
            vehicleDetails.Size = new System.Drawing.Size(388, 27);
            vehicleDetails.TabIndex = 2;
            // 
            // estimateLabel
            // 
            estimateLabel.AutoSize = true;
            estimateLabel.Location = new System.Drawing.Point(18, 267);
            estimateLabel.Name = "estimateLabel";
            estimateLabel.Size = new System.Drawing.Size(239, 20);
            estimateLabel.TabIndex = 5;
            estimateLabel.Text = "Estimate number (auto-generated)";
            // 
            // estimate
            // 
            estimate.Location = new System.Drawing.Point(18, 296);
            estimate.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            estimate.MaxLength = 200;
            estimate.Name = "estimate";
            estimate.ReadOnly = true;
            estimate.Size = new System.Drawing.Size(388, 27);
            estimate.TabIndex = 3;
            // 
            // estimatedCostLabel
            // 
            estimatedCostLabel.AutoSize = true;
            estimatedCostLabel.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            estimatedCostLabel.Location = new System.Drawing.Point(446, 307);
            estimatedCostLabel.Name = "estimatedCostLabel";
            estimatedCostLabel.Size = new System.Drawing.Size(315, 20);
            estimatedCostLabel.TabIndex = 6;
            estimatedCostLabel.Text = "Total estimated cost (required before work)";
            // 
            // estimatedCost
            // 
            estimatedCost.Location = new System.Drawing.Point(446, 336);
            estimatedCost.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            estimatedCost.Name = "estimatedCost";
            estimatedCost.Size = new System.Drawing.Size(502, 27);
            estimatedCost.TabIndex = 7;
            // 
            // inquiryNotesLabel
            // 
            inquiryNotesLabel.AutoSize = true;
            inquiryNotesLabel.Location = new System.Drawing.Point(18, 483);
            inquiryNotesLabel.Name = "inquiryNotesLabel";
            inquiryNotesLabel.Size = new System.Drawing.Size(148, 20);
            inquiryNotesLabel.TabIndex = 8;
            inquiryNotesLabel.Text = "Inquiry / intake notes";
            // 
            // inquiryNotes
            // 
            inquiryNotes.Location = new System.Drawing.Point(18, 512);
            inquiryNotes.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            inquiryNotes.Multiline = true;
            inquiryNotes.Name = "inquiryNotes";
            inquiryNotes.Size = new System.Drawing.Size(388, 132);
            inquiryNotes.TabIndex = 6;
            // 
            // statusLabel
            // 
            statusLabel.AutoSize = true;
            statusLabel.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            statusLabel.Location = new System.Drawing.Point(18, 339);
            statusLabel.Name = "statusLabel";
            statusLabel.Size = new System.Drawing.Size(64, 20);
            statusLabel.TabIndex = 9;
            statusLabel.Text = "Status *";
            // 
            // status
            // 
            status.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            status.Items.AddRange(new object[] { "In Queue", "In Progress", "Completed", "Released" });
            status.Location = new System.Drawing.Point(18, 368);
            status.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            status.Name = "status";
            status.Size = new System.Drawing.Size(388, 28);
            status.TabIndex = 4;
            // 
            // assignedMechanicLabel
            // 
            assignedMechanicLabel.AutoSize = true;
            assignedMechanicLabel.Location = new System.Drawing.Point(18, 656);
            assignedMechanicLabel.Name = "assignedMechanicLabel";
            assignedMechanicLabel.Size = new System.Drawing.Size(136, 20);
            assignedMechanicLabel.TabIndex = 10;
            assignedMechanicLabel.Text = "Assigned Mechanic";
            // 
            // assignedMechanic
            // 
            assignedMechanic.BackColor = System.Drawing.Color.White;
            assignedMechanic.Location = new System.Drawing.Point(18, 685);
            assignedMechanic.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            assignedMechanic.Name = "assignedMechanic";
            assignedMechanic.PlaceholderText = "Unassigned";
            assignedMechanic.ReadOnly = true;
            assignedMechanic.Size = new System.Drawing.Size(268, 27);
            assignedMechanic.TabIndex = 11;
            // 
            // assignMechanicButtonLeft
            // 
            assignMechanicButtonLeft.BackColor = System.Drawing.Color.FromArgb(238, 242, 255);
            assignMechanicButtonLeft.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            assignMechanicButtonLeft.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            assignMechanicButtonLeft.ForeColor = System.Drawing.Color.FromArgb(67, 56, 202);
            assignMechanicButtonLeft.Location = new System.Drawing.Point(293, 684);
            assignMechanicButtonLeft.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            assignMechanicButtonLeft.Name = "assignMechanicButtonLeft";
            assignMechanicButtonLeft.Size = new System.Drawing.Size(114, 36);
            assignMechanicButtonLeft.TabIndex = 12;
            assignMechanicButtonLeft.Text = "🔧 Assign";
            assignMechanicButtonLeft.UseVisualStyleBackColor = false;
            // 
            // startedLabel
            // 
            startedLabel.AutoSize = true;
            startedLabel.Location = new System.Drawing.Point(18, 411);
            startedLabel.Name = "startedLabel";
            startedLabel.Size = new System.Drawing.Size(86, 20);
            startedLabel.TabIndex = 13;
            startedLabel.Text = "Started At *";
            // 
            // started
            // 
            started.CustomFormat = "yyyy-MM-dd HH:mm:ss";
            started.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            started.Location = new System.Drawing.Point(18, 440);
            started.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            started.Name = "started";
            started.Size = new System.Drawing.Size(388, 27);
            started.TabIndex = 5;
            // 
            // saveButton
            // 
            saveButton.BackColor = System.Drawing.Color.FromArgb(29, 78, 216);
            saveButton.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            saveButton.ForeColor = System.Drawing.Color.White;
            saveButton.Location = new System.Drawing.Point(446, 549);
            saveButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            saveButton.Name = "saveButton";
            saveButton.Size = new System.Drawing.Size(503, 59);
            saveButton.TabIndex = 8;
            saveButton.Text = "💾 Save / Update Job Order";
            saveButton.UseVisualStyleBackColor = false;
            // 
            // inspectionPassed
            // 
            inspectionPassed.Location = new System.Drawing.Point(446, 504);
            inspectionPassed.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            inspectionPassed.Name = "inspectionPassed";
            inspectionPassed.Size = new System.Drawing.Size(503, 37);
            inspectionPassed.TabIndex = 14;
            inspectionPassed.Text = "I confirm the final inspection passed";
            inspectionPassed.Visible = false;
            // 
            // requestedServicesLabel
            // 
            requestedServicesLabel.AutoSize = true;
            requestedServicesLabel.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            requestedServicesLabel.Location = new System.Drawing.Point(446, 16);
            requestedServicesLabel.Name = "requestedServicesLabel";
            requestedServicesLabel.Size = new System.Drawing.Size(334, 20);
            requestedServicesLabel.TabIndex = 15;
            requestedServicesLabel.Text = "Requested services (tasks are created on save)";
            // 
            // requestedServices
            // 
            requestedServices.CheckOnClick = true;
            requestedServices.Location = new System.Drawing.Point(446, 45);
            requestedServices.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            requestedServices.Name = "requestedServices";
            requestedServices.Size = new System.Drawing.Size(502, 224);
            requestedServices.TabIndex = 16;
            // 
            // paymentRequirement
            // 
            paymentRequirement.Location = new System.Drawing.Point(446, 419);
            paymentRequirement.Name = "paymentRequirement";
            paymentRequirement.Size = new System.Drawing.Size(503, 80);
            paymentRequirement.TabIndex = 17;
            // 
            // refreshPaymentStatus
            // 
            refreshPaymentStatus.Location = new System.Drawing.Point(446, 376);
            refreshPaymentStatus.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            refreshPaymentStatus.Name = "refreshPaymentStatus";
            refreshPaymentStatus.Size = new System.Drawing.Size(246, 37);
            refreshPaymentStatus.TabIndex = 18;
            refreshPaymentStatus.Text = "🔄 Refresh payment status";
            // 
            // assignMechanicDialogButton
            // 
            assignMechanicDialogButton.BackColor = System.Drawing.Color.FromArgb(238, 242, 255);
            assignMechanicDialogButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            assignMechanicDialogButton.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            assignMechanicDialogButton.ForeColor = System.Drawing.Color.FromArgb(67, 56, 202);
            assignMechanicDialogButton.Location = new System.Drawing.Point(703, 376);
            assignMechanicDialogButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            assignMechanicDialogButton.Name = "assignMechanicDialogButton";
            assignMechanicDialogButton.Size = new System.Drawing.Size(246, 37);
            assignMechanicDialogButton.TabIndex = 19;
            assignMechanicDialogButton.Text = "🔧 Assign Mechanic";
            assignMechanicDialogButton.UseVisualStyleBackColor = false;
            // 
            // assignMechanicButton
            // 
            assignMechanicButton.Enabled = false;
            assignMechanicButton.Location = new System.Drawing.Point(504, 8);
            assignMechanicButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            assignMechanicButton.Name = "assignMechanicButton";
            assignMechanicButton.Size = new System.Drawing.Size(183, 43);
            assignMechanicButton.TabIndex = 3;
            assignMechanicButton.Text = "🔧 Assign Mechanic";
            // 
            // entryActions
            // 
            entryActions.Controls.Add(addRecordButton);
            entryActions.Controls.Add(editRecordButton);
            entryActions.Controls.Add(viewTasksButton);
            entryActions.Controls.Add(assignMechanicButton);
            entryActions.Controls.Add(printMechanicCopyButton);
            entryActions.Controls.Add(cancelJobButton);
            entryActions.Controls.Add(archiveJobButton);
            entryActions.Controls.Add(viewArchivedJobsButton);
            entryActions.Dock = System.Windows.Forms.DockStyle.Top;
            entryActions.Location = new System.Drawing.Point(9, 11);
            entryActions.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            entryActions.Name = "entryActions";
            entryActions.Padding = new System.Windows.Forms.Padding(3, 4, 3, 4);
            entryActions.Size = new System.Drawing.Size(1296, 59);
            entryActions.TabIndex = 2;
            // 
            // addRecordButton
            // 
            addRecordButton.Location = new System.Drawing.Point(6, 8);
            addRecordButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            addRecordButton.Name = "addRecordButton";
            addRecordButton.Size = new System.Drawing.Size(171, 43);
            addRecordButton.TabIndex = 0;
            addRecordButton.Text = "+ Add Job Order";
            // 
            // editRecordButton
            // 
            editRecordButton.Location = new System.Drawing.Point(183, 8);
            editRecordButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            editRecordButton.Name = "editRecordButton";
            editRecordButton.Size = new System.Drawing.Size(143, 43);
            editRecordButton.TabIndex = 1;
            editRecordButton.Text = "Edit Selected";
            // 
            // viewTasksButton
            // 
            viewTasksButton.Location = new System.Drawing.Point(332, 8);
            viewTasksButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            viewTasksButton.Name = "viewTasksButton";
            viewTasksButton.Size = new System.Drawing.Size(166, 43);
            viewTasksButton.TabIndex = 2;
            viewTasksButton.Text = "View Job Tasks";
            // 
            // printMechanicCopyButton
            // 
            printMechanicCopyButton.Enabled = false;
            printMechanicCopyButton.Location = new System.Drawing.Point(693, 8);
            printMechanicCopyButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            printMechanicCopyButton.Name = "printMechanicCopyButton";
            printMechanicCopyButton.Size = new System.Drawing.Size(177, 43);
            printMechanicCopyButton.TabIndex = 4;
            printMechanicCopyButton.Text = "📋 Mechanic's Copy";
            // 
            // cancelJobButton
            // 
            cancelJobButton.Enabled = false;
            cancelJobButton.Location = new System.Drawing.Point(876, 8);
            cancelJobButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            cancelJobButton.Name = "cancelJobButton";
            cancelJobButton.Size = new System.Drawing.Size(143, 43);
            cancelJobButton.TabIndex = 5;
            cancelJobButton.Text = "\U0001f6d1 Cancel Job";
            // 
            // archiveJobButton
            // 
            archiveJobButton.Enabled = false;
            archiveJobButton.Location = new System.Drawing.Point(1025, 8);
            archiveJobButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            archiveJobButton.Name = "archiveJobButton";
            archiveJobButton.Size = new System.Drawing.Size(166, 43);
            archiveJobButton.TabIndex = 6;
            archiveJobButton.Text = "📦 Archive Record";
            // 
            // viewArchivedJobsButton
            // 
            viewArchivedJobsButton.Location = new System.Drawing.Point(6, 59);
            viewArchivedJobsButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            viewArchivedJobsButton.Name = "viewArchivedJobsButton";
            viewArchivedJobsButton.Size = new System.Drawing.Size(154, 43);
            viewArchivedJobsButton.TabIndex = 7;
            viewArchivedJobsButton.Text = "📁 Archived Jobs";
            // 
            // JobOrderPage
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(8F, 20F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(listPanel);
            Controls.Add(editorPanel);
            Controls.Add(entryActions);
            Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            Name = "JobOrderPage";
            Padding = new System.Windows.Forms.Padding(9, 11, 9, 11);
            Size = new System.Drawing.Size(1314, 873);
            listPanel.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)recordsGrid).EndInit();
            actionsPanel.ResumeLayout(false);
            toolbar.ResumeLayout(false);
            filterLayout.ResumeLayout(false);
            filterLayout.PerformLayout();
            editorPanel.ResumeLayout(false);
            editorPanel.PerformLayout();
            entryActions.ResumeLayout(false);
            ResumeLayout(false);
        }
        internal System.Windows.Forms.Panel listPanel;
        internal System.Windows.Forms.Panel editorPanel;
        internal System.Windows.Forms.DataGridView recordsGrid;
        internal System.Windows.Forms.Label modeLabel;
        internal System.Windows.Forms.Label idLabel;
        internal System.Windows.Forms.TextBox recordIdBox;
        internal System.Windows.Forms.Button newButton;
        internal System.Windows.Forms.Button saveButton;
        internal System.Windows.Forms.Button deleteButton;
        internal System.Windows.Forms.Button refreshButton;
        internal System.Windows.Forms.Button archiveJobButton;
        internal System.Windows.Forms.Button viewArchivedJobsButton;
        internal System.Windows.Forms.Label resultLabel;
        internal System.Windows.Forms.Panel actionsPanel;
        internal System.Windows.Forms.TextBox estimate;
        internal System.Windows.Forms.Label estimateLabel;
        internal System.Windows.Forms.ComboBox status;
        internal System.Windows.Forms.Label statusLabel;
        internal System.Windows.Forms.DateTimePicker started;
        internal System.Windows.Forms.Label startedLabel;
        internal System.Windows.Forms.Panel toolbar;
        internal System.Windows.Forms.Label titleLabel;
        internal System.Windows.Forms.TableLayoutPanel filterLayout;
        internal System.Windows.Forms.TextBox search;
        internal System.Windows.Forms.ComboBox statusFilter;
        internal System.Windows.Forms.Button clear;
        internal System.Windows.Forms.Label count;
        internal System.Windows.Forms.DataGridViewTextBoxColumn jobIdColumn;
        internal System.Windows.Forms.DataGridViewTextBoxColumn referenceColumn;
        internal System.Windows.Forms.DataGridViewTextBoxColumn statusColumn;
        internal System.Windows.Forms.DataGridViewTextBoxColumn startedColumn;
    }
}

