namespace CRM_Revcare_
{
    partial class JobTaskPage
    {
        private System.Windows.Forms.DataGridViewTextBoxColumn JobTaskIdColumn;
        private System.Windows.Forms.DataGridViewTextBoxColumn JobOrderIdColumn;
        private System.Windows.Forms.DataGridViewTextBoxColumn ServiceIdColumn;
        private System.Windows.Forms.DataGridViewTextBoxColumn RemarksColumn;
        private System.Windows.Forms.DataGridViewTextBoxColumn StatusColumn;
        internal System.Windows.Forms.TextBox customerInfo;
        internal System.Windows.Forms.Label customerInfoLabel;
        internal System.Windows.Forms.FlowLayoutPanel entryActions;
        internal System.Windows.Forms.Button addRecordButton;
        internal System.Windows.Forms.Button editRecordButton;
        internal System.Windows.Forms.Button printMechanicCopyButton;
        internal System.Windows.Forms.Button btnViewTasksPopUp;
        internal System.Windows.Forms.ComboBox jobFilter;
        internal System.Windows.Forms.Button clearFilter;
        internal System.Windows.Forms.Label taskCount;
        internal System.Windows.Forms.Label workflowHint;
        internal System.Windows.Forms.DataGridView jobsGrid;
        internal System.Windows.Forms.Label selectedJobLabel;
        internal System.Windows.Forms.SplitContainer workspaceSplit;
        internal System.Windows.Forms.GroupBox jobsSection;
        internal System.Windows.Forms.GroupBox tasksSection;
        internal System.Windows.Forms.Label workspaceTitle;
        internal System.Windows.Forms.FlowLayoutPanel taskActions;
        internal System.Windows.Forms.Button findJob;
        internal System.Windows.Forms.Button newestJob;
        internal System.Windows.Forms.TextBox taskSearch;
        internal System.Windows.Forms.Button searchTasksButton;
        internal System.Windows.Forms.TextBox jobDetails;
        internal System.Windows.Forms.TextBox serviceDetails;
        internal System.Windows.Forms.Panel toolbar;
        internal System.Windows.Forms.Label titleLabel;
        internal System.Windows.Forms.TableLayoutPanel filterLayout;
        internal System.Windows.Forms.ComboBox statusFilter;
        internal System.Windows.Forms.Panel pagingPanel;
        internal System.Windows.Forms.Button btnFirst;
        internal System.Windows.Forms.Button btnPrev;
        internal System.Windows.Forms.Label lblPageInfo;
        internal System.Windows.Forms.Button btnNext;
        internal System.Windows.Forms.Button btnLast;
        internal System.Windows.Forms.Label lblShow;
        internal System.Windows.Forms.ComboBox cmbPageSize;
        internal System.Windows.Forms.Label sortLabel;
        internal System.Windows.Forms.ComboBox sortCombo;
        internal System.Windows.Forms.Label workspaceSubtitle;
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
        internal System.Windows.Forms.Button btnMarkDone;
        internal System.Windows.Forms.Button btnStartTask;
        internal System.Windows.Forms.Button btnMarkAllDone;
        internal System.Windows.Forms.Label resultLabel;
        internal System.Windows.Forms.Panel actionsPanel;
        internal System.Windows.Forms.ComboBox order;
        internal System.Windows.Forms.Button browseJobButton;
        internal System.Windows.Forms.Label orderLabel;
        internal System.Windows.Forms.ComboBox service;
        internal System.Windows.Forms.Label serviceLabel;
        internal System.Windows.Forms.TextBox remarks;
        internal System.Windows.Forms.Label remarksLabel;
        internal System.Windows.Forms.ComboBox status;
        internal System.Windows.Forms.Label statusLabel;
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
            JobTaskIdColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            JobOrderIdColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            ServiceIdColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            RemarksColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            StatusColumn = new System.Windows.Forms.DataGridViewTextBoxColumn();
            editorPanel = new System.Windows.Forms.Panel();
            modeLabel = new System.Windows.Forms.Label();
            idLabel = new System.Windows.Forms.Label();
            recordIdBox = new System.Windows.Forms.TextBox();
            newButton = new System.Windows.Forms.Button();
            orderLabel = new System.Windows.Forms.Label();
            order = new System.Windows.Forms.ComboBox();
            serviceLabel = new System.Windows.Forms.Label();
            service = new System.Windows.Forms.ComboBox();
            remarksLabel = new System.Windows.Forms.Label();
            remarks = new System.Windows.Forms.TextBox();
            statusLabel = new System.Windows.Forms.Label();
            status = new System.Windows.Forms.ComboBox();
            workflowHint = new System.Windows.Forms.Label();
            jobDetails = new System.Windows.Forms.TextBox();
            serviceDetails = new System.Windows.Forms.TextBox();
            customerInfo = new System.Windows.Forms.TextBox();
            saveButton = new System.Windows.Forms.Button();
            resultLabel = new System.Windows.Forms.Label();
            deleteButton = new System.Windows.Forms.Button();
            refreshButton = new System.Windows.Forms.Button();
            actionsPanel = new System.Windows.Forms.Panel();
            entryActions = new System.Windows.Forms.FlowLayoutPanel();
            btnViewTasksPopUp = new System.Windows.Forms.Button();
            btnMarkDone = new System.Windows.Forms.Button();
            btnStartTask = new System.Windows.Forms.Button();
            btnMarkAllDone = new System.Windows.Forms.Button();
            editRecordButton = new System.Windows.Forms.Button();
            printMechanicCopyButton = new System.Windows.Forms.Button();
            newestJob = new System.Windows.Forms.Button();
            findJob = new System.Windows.Forms.Button();
            jobFilter = new System.Windows.Forms.ComboBox();
            addRecordButton = new System.Windows.Forms.Button();
            toolbar = new System.Windows.Forms.Panel();
            filterLayout = new System.Windows.Forms.TableLayoutPanel();
            taskSearch = new System.Windows.Forms.TextBox();
            searchTasksButton = new System.Windows.Forms.Button();
            statusFilter = new System.Windows.Forms.ComboBox();
            clearFilter = new System.Windows.Forms.Button();
            titleLabel = new System.Windows.Forms.Label();
            taskCount = new System.Windows.Forms.Label();
            workspaceSplit = new System.Windows.Forms.SplitContainer();
            jobsGrid = new System.Windows.Forms.DataGridView();
            selectedJobLabel = new System.Windows.Forms.Label();
            pagingPanel = new System.Windows.Forms.Panel();
            pageFlow = new System.Windows.Forms.FlowLayoutPanel();
            btnFirst = new System.Windows.Forms.Button();
            btnPrev = new System.Windows.Forms.Button();
            lblPageInfo = new System.Windows.Forms.Label();
            btnNext = new System.Windows.Forms.Button();
            btnLast = new System.Windows.Forms.Button();
            lblShow = new System.Windows.Forms.Label();
            cmbPageSize = new System.Windows.Forms.ComboBox();
            tasksSection = new System.Windows.Forms.GroupBox();
            jobsSection = new System.Windows.Forms.GroupBox();
            workspaceTitle = new System.Windows.Forms.Label();
            workspaceSubtitle = new System.Windows.Forms.Label();
            taskActions = new System.Windows.Forms.FlowLayoutPanel();
            browseJobButton = new System.Windows.Forms.Button();
            customerInfoLabel = new System.Windows.Forms.Label();
            sortLabel = new System.Windows.Forms.Label();
            sortCombo = new System.Windows.Forms.ComboBox();
            listPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)recordsGrid).BeginInit();
            editorPanel.SuspendLayout();
            actionsPanel.SuspendLayout();
            entryActions.SuspendLayout();
            toolbar.SuspendLayout();
            filterLayout.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)workspaceSplit).BeginInit();
            workspaceSplit.Panel1.SuspendLayout();
            workspaceSplit.Panel2.SuspendLayout();
            workspaceSplit.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)jobsGrid).BeginInit();
            pagingPanel.SuspendLayout();
            pageFlow.SuspendLayout();
            tasksSection.SuspendLayout();
            SuspendLayout();
            // 
            // listPanel
            // 
            listPanel.Controls.Add(recordsGrid);
            listPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            listPanel.Location = new System.Drawing.Point(3, 24);
            listPanel.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            listPanel.Name = "listPanel";
            listPanel.Size = new System.Drawing.Size(144, 18);
            listPanel.TabIndex = 0;
            // 
            // recordsGrid
            // 
            recordsGrid.AllowUserToAddRows = false;
            recordsGrid.AllowUserToDeleteRows = false;
            recordsGrid.AllowUserToResizeRows = false;
            recordsGrid.ColumnHeadersHeight = 42;
            recordsGrid.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            recordsGrid.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] { JobTaskIdColumn, JobOrderIdColumn, ServiceIdColumn, RemarksColumn, StatusColumn });
            recordsGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            recordsGrid.Location = new System.Drawing.Point(0, 0);
            recordsGrid.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            recordsGrid.MultiSelect = false;
            recordsGrid.Name = "recordsGrid";
            recordsGrid.ReadOnly = true;
            recordsGrid.RowHeadersWidth = 51;
            recordsGrid.RowTemplate.Height = 36;
            recordsGrid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            recordsGrid.Size = new System.Drawing.Size(144, 18);
            recordsGrid.TabIndex = 0;
            // 
            // JobTaskIdColumn
            // 
            JobTaskIdColumn.MinimumWidth = 6;
            JobTaskIdColumn.Name = "JobTaskIdColumn";
            JobTaskIdColumn.ReadOnly = true;
            JobTaskIdColumn.Width = 125;
            // 
            // JobOrderIdColumn
            // 
            JobOrderIdColumn.MinimumWidth = 6;
            JobOrderIdColumn.Name = "JobOrderIdColumn";
            JobOrderIdColumn.ReadOnly = true;
            JobOrderIdColumn.Width = 125;
            // 
            // ServiceIdColumn
            // 
            ServiceIdColumn.MinimumWidth = 6;
            ServiceIdColumn.Name = "ServiceIdColumn";
            ServiceIdColumn.ReadOnly = true;
            ServiceIdColumn.Width = 125;
            // 
            // RemarksColumn
            // 
            RemarksColumn.MinimumWidth = 6;
            RemarksColumn.Name = "RemarksColumn";
            RemarksColumn.ReadOnly = true;
            RemarksColumn.Width = 125;
            // 
            // StatusColumn
            // 
            StatusColumn.MinimumWidth = 6;
            StatusColumn.Name = "StatusColumn";
            StatusColumn.ReadOnly = true;
            StatusColumn.Width = 125;
            // 
            // editorPanel
            // 
            editorPanel.Controls.Add(modeLabel);
            editorPanel.Controls.Add(idLabel);
            editorPanel.Controls.Add(recordIdBox);
            editorPanel.Controls.Add(newButton);
            editorPanel.Controls.Add(orderLabel);
            editorPanel.Controls.Add(order);
            editorPanel.Controls.Add(serviceLabel);
            editorPanel.Controls.Add(service);
            editorPanel.Controls.Add(remarksLabel);
            editorPanel.Controls.Add(remarks);
            editorPanel.Controls.Add(statusLabel);
            editorPanel.Controls.Add(status);
            editorPanel.Controls.Add(workflowHint);
            editorPanel.Controls.Add(jobDetails);
            editorPanel.Controls.Add(serviceDetails);
            editorPanel.Controls.Add(customerInfo);
            editorPanel.Controls.Add(saveButton);
            editorPanel.Controls.Add(resultLabel);
            editorPanel.Dock = System.Windows.Forms.DockStyle.Right;
            editorPanel.Location = new System.Drawing.Point(905, 11);
            editorPanel.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            editorPanel.Name = "editorPanel";
            editorPanel.Size = new System.Drawing.Size(400, 851);
            editorPanel.TabIndex = 3;
            editorPanel.Visible = false;
            // 
            // modeLabel
            // 
            modeLabel.Location = new System.Drawing.Point(0, 0);
            modeLabel.Name = "modeLabel";
            modeLabel.Size = new System.Drawing.Size(114, 31);
            modeLabel.TabIndex = 0;
            // 
            // idLabel
            // 
            idLabel.Location = new System.Drawing.Point(0, 0);
            idLabel.Name = "idLabel";
            idLabel.Size = new System.Drawing.Size(114, 31);
            idLabel.TabIndex = 1;
            // 
            // recordIdBox
            // 
            recordIdBox.Location = new System.Drawing.Point(0, 0);
            recordIdBox.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            recordIdBox.Name = "recordIdBox";
            recordIdBox.Size = new System.Drawing.Size(114, 27);
            recordIdBox.TabIndex = 2;
            // 
            // newButton
            // 
            newButton.Location = new System.Drawing.Point(0, 0);
            newButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            newButton.Name = "newButton";
            newButton.Size = new System.Drawing.Size(86, 31);
            newButton.TabIndex = 3;
            newButton.Visible = false;
            // 
            // orderLabel
            // 
            orderLabel.Location = new System.Drawing.Point(0, 0);
            orderLabel.Name = "orderLabel";
            orderLabel.Size = new System.Drawing.Size(114, 31);
            orderLabel.TabIndex = 4;
            // 
            // order
            // 
            order.Location = new System.Drawing.Point(0, 0);
            order.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            order.Name = "order";
            order.Size = new System.Drawing.Size(138, 28);
            order.TabIndex = 5;
            // 
            // serviceLabel
            // 
            serviceLabel.Location = new System.Drawing.Point(0, 0);
            serviceLabel.Name = "serviceLabel";
            serviceLabel.Size = new System.Drawing.Size(114, 31);
            serviceLabel.TabIndex = 6;
            // 
            // service
            // 
            service.Location = new System.Drawing.Point(0, 0);
            service.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            service.Name = "service";
            service.Size = new System.Drawing.Size(138, 28);
            service.TabIndex = 7;
            // 
            // remarksLabel
            // 
            remarksLabel.Location = new System.Drawing.Point(0, 0);
            remarksLabel.Name = "remarksLabel";
            remarksLabel.Size = new System.Drawing.Size(114, 31);
            remarksLabel.TabIndex = 8;
            // 
            // remarks
            // 
            remarks.Location = new System.Drawing.Point(0, 0);
            remarks.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            remarks.Name = "remarks";
            remarks.Size = new System.Drawing.Size(114, 27);
            remarks.TabIndex = 9;
            // 
            // statusLabel
            // 
            statusLabel.Location = new System.Drawing.Point(0, 0);
            statusLabel.Name = "statusLabel";
            statusLabel.Size = new System.Drawing.Size(114, 31);
            statusLabel.TabIndex = 10;
            // 
            // status
            // 
            status.Location = new System.Drawing.Point(0, 0);
            status.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            status.Name = "status";
            status.Size = new System.Drawing.Size(138, 28);
            status.TabIndex = 11;
            // 
            // workflowHint
            // 
            workflowHint.Location = new System.Drawing.Point(0, 0);
            workflowHint.Name = "workflowHint";
            workflowHint.Size = new System.Drawing.Size(114, 31);
            workflowHint.TabIndex = 12;
            // 
            // jobDetails
            // 
            jobDetails.Location = new System.Drawing.Point(0, 0);
            jobDetails.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            jobDetails.Name = "jobDetails";
            jobDetails.Size = new System.Drawing.Size(114, 27);
            jobDetails.TabIndex = 13;
            // 
            // serviceDetails
            // 
            serviceDetails.Location = new System.Drawing.Point(0, 0);
            serviceDetails.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            serviceDetails.Name = "serviceDetails";
            serviceDetails.Size = new System.Drawing.Size(114, 27);
            serviceDetails.TabIndex = 14;
            // 
            // customerInfo
            // 
            customerInfo.Location = new System.Drawing.Point(0, 0);
            customerInfo.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            customerInfo.Name = "customerInfo";
            customerInfo.Size = new System.Drawing.Size(114, 27);
            customerInfo.TabIndex = 15;
            // 
            // saveButton
            // 
            saveButton.Location = new System.Drawing.Point(0, 0);
            saveButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            saveButton.Name = "saveButton";
            saveButton.Size = new System.Drawing.Size(86, 31);
            saveButton.TabIndex = 16;
            saveButton.Text = "Save / Update Task";
            // 
            // resultLabel
            // 
            resultLabel.Location = new System.Drawing.Point(0, 0);
            resultLabel.Name = "resultLabel";
            resultLabel.Size = new System.Drawing.Size(114, 31);
            resultLabel.TabIndex = 17;
            resultLabel.Text = "Fill the fields and save, or select a row to edit.";
            // 
            // deleteButton
            // 
            deleteButton.Enabled = false;
            deleteButton.Location = new System.Drawing.Point(0, 8);
            deleteButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            deleteButton.Name = "deleteButton";
            deleteButton.Size = new System.Drawing.Size(194, 43);
            deleteButton.TabIndex = 0;
            deleteButton.Text = "📦 Archive / Withdraw Task";
            deleteButton.Visible = false;
            // 
            // refreshButton
            // 
            refreshButton.Location = new System.Drawing.Point(206, 8);
            refreshButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            refreshButton.Name = "refreshButton";
            refreshButton.Size = new System.Drawing.Size(131, 43);
            refreshButton.TabIndex = 1;
            refreshButton.Text = "Refresh List";
            refreshButton.UseVisualStyleBackColor = true;
            // 
            // actionsPanel
            // 
            actionsPanel.Controls.Add(deleteButton);
            actionsPanel.Controls.Add(refreshButton);
            actionsPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            actionsPanel.Location = new System.Drawing.Point(0, 582);
            actionsPanel.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            actionsPanel.Name = "actionsPanel";
            actionsPanel.Size = new System.Drawing.Size(896, 61);
            actionsPanel.TabIndex = 3;
            // 
            // entryActions
            // 
            entryActions.Controls.Add(btnViewTasksPopUp);
            entryActions.Controls.Add(btnMarkDone);
            entryActions.Controls.Add(btnStartTask);
            entryActions.Controls.Add(btnMarkAllDone);
            entryActions.Controls.Add(editRecordButton);
            entryActions.Controls.Add(printMechanicCopyButton);
            entryActions.Controls.Add(newestJob);
            entryActions.Controls.Add(findJob);
            entryActions.Controls.Add(jobFilter);
            entryActions.Dock = System.Windows.Forms.DockStyle.Top;
            entryActions.Location = new System.Drawing.Point(9, 11);
            entryActions.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            entryActions.Name = "entryActions";
            entryActions.Padding = new System.Windows.Forms.Padding(3, 4, 3, 4);
            entryActions.Size = new System.Drawing.Size(896, 59);
            entryActions.TabIndex = 2;
            entryActions.WrapContents = false;
            // 
            // btnViewTasksPopUp
            // 
            btnViewTasksPopUp.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            btnViewTasksPopUp.Location = new System.Drawing.Point(6, 8);
            btnViewTasksPopUp.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            btnViewTasksPopUp.Name = "btnViewTasksPopUp";
            btnViewTasksPopUp.Size = new System.Drawing.Size(189, 43);
            btnViewTasksPopUp.TabIndex = 0;
            btnViewTasksPopUp.Text = "View Tasks / Update";
            btnViewTasksPopUp.UseVisualStyleBackColor = true;
            // 
            // btnMarkDone
            // 
            btnMarkDone.BackColor = System.Drawing.Color.FromArgb(22, 101, 52);
            btnMarkDone.Enabled = false;
            btnMarkDone.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnMarkDone.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            btnMarkDone.ForeColor = System.Drawing.Color.White;
            btnMarkDone.Location = new System.Drawing.Point(201, 8);
            btnMarkDone.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            btnMarkDone.Name = "btnMarkDone";
            btnMarkDone.Size = new System.Drawing.Size(131, 43);
            btnMarkDone.TabIndex = 1;
            btnMarkDone.Text = "✓ Mark Done";
            btnMarkDone.UseVisualStyleBackColor = false;
            // 
            // btnStartTask
            // 
            btnStartTask.BackColor = System.Drawing.Color.FromArgb(29, 78, 216);
            btnStartTask.Enabled = false;
            btnStartTask.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnStartTask.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            btnStartTask.ForeColor = System.Drawing.Color.White;
            btnStartTask.Location = new System.Drawing.Point(338, 8);
            btnStartTask.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            btnStartTask.Name = "btnStartTask";
            btnStartTask.Size = new System.Drawing.Size(120, 43);
            btnStartTask.TabIndex = 2;
            btnStartTask.Text = "▶ Start Task";
            btnStartTask.UseVisualStyleBackColor = false;
            // 
            // btnMarkAllDone
            // 
            btnMarkAllDone.BackColor = System.Drawing.Color.FromArgb(15, 118, 110);
            btnMarkAllDone.Enabled = false;
            btnMarkAllDone.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnMarkAllDone.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            btnMarkAllDone.ForeColor = System.Drawing.Color.White;
            btnMarkAllDone.Location = new System.Drawing.Point(464, 8);
            btnMarkAllDone.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            btnMarkAllDone.Name = "btnMarkAllDone";
            btnMarkAllDone.Size = new System.Drawing.Size(166, 43);
            btnMarkAllDone.TabIndex = 3;
            btnMarkAllDone.Text = "⚡ Mark ALL Done";
            btnMarkAllDone.UseVisualStyleBackColor = false;
            // 
            // editRecordButton
            // 
            editRecordButton.Location = new System.Drawing.Point(636, 8);
            editRecordButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            editRecordButton.Name = "editRecordButton";
            editRecordButton.Size = new System.Drawing.Size(143, 43);
            editRecordButton.TabIndex = 4;
            editRecordButton.Text = "Edit Selected";
            editRecordButton.Visible = false;
            // 
            // printMechanicCopyButton
            // 
            printMechanicCopyButton.Enabled = false;
            printMechanicCopyButton.Location = new System.Drawing.Point(785, 8);
            printMechanicCopyButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            printMechanicCopyButton.Name = "printMechanicCopyButton";
            printMechanicCopyButton.Size = new System.Drawing.Size(166, 43);
            printMechanicCopyButton.TabIndex = 5;
            printMechanicCopyButton.Text = "🖹 Mechanic's Copy";
            printMechanicCopyButton.UseVisualStyleBackColor = true;
            // 
            // newestJob
            // 
            newestJob.Location = new System.Drawing.Point(957, 8);
            newestJob.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            newestJob.Name = "newestJob";
            newestJob.Size = new System.Drawing.Size(126, 43);
            newestJob.TabIndex = 6;
            newestJob.Text = "⚡ Newest job";
            newestJob.UseVisualStyleBackColor = true;
            // 
            // findJob
            // 
            findJob.Location = new System.Drawing.Point(1089, 8);
            findJob.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            findJob.Name = "findJob";
            findJob.Size = new System.Drawing.Size(86, 31);
            findJob.TabIndex = 7;
            findJob.Visible = false;
            // 
            // jobFilter
            // 
            jobFilter.Location = new System.Drawing.Point(1181, 8);
            jobFilter.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            jobFilter.Name = "jobFilter";
            jobFilter.Size = new System.Drawing.Size(138, 28);
            jobFilter.TabIndex = 8;
            jobFilter.Visible = false;
            // 
            // addRecordButton
            // 
            addRecordButton.Location = new System.Drawing.Point(0, 0);
            addRecordButton.Name = "addRecordButton";
            addRecordButton.Size = new System.Drawing.Size(75, 23);
            addRecordButton.TabIndex = 0;
            // 
            // toolbar
            // 
            toolbar.Controls.Add(filterLayout);
            toolbar.Controls.Add(titleLabel);
            toolbar.Controls.Add(taskCount);
            toolbar.Dock = System.Windows.Forms.DockStyle.Top;
            toolbar.Location = new System.Drawing.Point(9, 70);
            toolbar.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            toolbar.Name = "toolbar";
            toolbar.Size = new System.Drawing.Size(896, 149);
            toolbar.TabIndex = 1;
            // 
            // filterLayout
            // 
            filterLayout.ColumnCount = 4;
            filterLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            filterLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 86F));
            filterLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 177F));
            filterLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 74F));
            filterLayout.Controls.Add(taskSearch, 0, 0);
            filterLayout.Controls.Add(searchTasksButton, 1, 0);
            filterLayout.Controls.Add(statusFilter, 2, 0);
            filterLayout.Controls.Add(clearFilter, 3, 0);
            filterLayout.Dock = System.Windows.Forms.DockStyle.Top;
            filterLayout.Location = new System.Drawing.Point(0, 40);
            filterLayout.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            filterLayout.MaximumSize = new System.Drawing.Size(869, 0);
            filterLayout.Name = "filterLayout";
            filterLayout.RowCount = 1;
            filterLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 20F));
            filterLayout.Size = new System.Drawing.Size(869, 0);
            filterLayout.TabIndex = 0;
            // 
            // taskSearch
            // 
            taskSearch.Dock = System.Windows.Forms.DockStyle.Fill;
            taskSearch.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            taskSearch.Location = new System.Drawing.Point(3, 4);
            taskSearch.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            taskSearch.Name = "taskSearch";
            taskSearch.PlaceholderText = "Search job #, reference, customer or vehicle";
            taskSearch.Size = new System.Drawing.Size(526, 29);
            taskSearch.TabIndex = 0;
            // 
            // searchTasksButton
            // 
            searchTasksButton.Dock = System.Windows.Forms.DockStyle.Fill;
            searchTasksButton.Location = new System.Drawing.Point(535, 4);
            searchTasksButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            searchTasksButton.Name = "searchTasksButton";
            searchTasksButton.Size = new System.Drawing.Size(80, 12);
            searchTasksButton.TabIndex = 1;
            searchTasksButton.Text = "Search";
            searchTasksButton.UseVisualStyleBackColor = true;
            // 
            // statusFilter
            // 
            statusFilter.Dock = System.Windows.Forms.DockStyle.Fill;
            statusFilter.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            statusFilter.Items.AddRange(new object[] { "All jobs", "Waiting", "In Progress", "Completed", "Released" });
            statusFilter.Location = new System.Drawing.Point(621, 4);
            statusFilter.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            statusFilter.Name = "statusFilter";
            statusFilter.Size = new System.Drawing.Size(171, 28);
            statusFilter.TabIndex = 2;
            // 
            // clearFilter
            // 
            clearFilter.Dock = System.Windows.Forms.DockStyle.Fill;
            clearFilter.Location = new System.Drawing.Point(798, 4);
            clearFilter.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            clearFilter.Name = "clearFilter";
            clearFilter.Size = new System.Drawing.Size(68, 12);
            clearFilter.TabIndex = 3;
            clearFilter.Text = "Clear";
            clearFilter.UseVisualStyleBackColor = true;
            // 
            // titleLabel
            // 
            titleLabel.Dock = System.Windows.Forms.DockStyle.Top;
            titleLabel.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            titleLabel.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            titleLabel.Location = new System.Drawing.Point(0, 0);
            titleLabel.Name = "titleLabel";
            titleLabel.Size = new System.Drawing.Size(896, 40);
            titleLabel.TabIndex = 1;
            titleLabel.Text = "Job Tasks";
            // 
            // taskCount
            // 
            taskCount.Dock = System.Windows.Forms.DockStyle.Bottom;
            taskCount.Font = new System.Drawing.Font("Segoe UI", 9F);
            taskCount.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105);
            taskCount.Location = new System.Drawing.Point(0, 112);
            taskCount.Name = "taskCount";
            taskCount.Size = new System.Drawing.Size(896, 37);
            taskCount.TabIndex = 2;
            taskCount.Text = "Showing 0 of 0 job orders. Select a row to view or edit.";
            // 
            // workspaceSplit
            // 
            workspaceSplit.Dock = System.Windows.Forms.DockStyle.Fill;
            workspaceSplit.IsSplitterFixed = true;
            workspaceSplit.Location = new System.Drawing.Point(9, 219);
            workspaceSplit.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            workspaceSplit.Name = "workspaceSplit";
            workspaceSplit.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // workspaceSplit.Panel1
            // 
            workspaceSplit.Panel1.Controls.Add(jobsGrid);
            workspaceSplit.Panel1.Controls.Add(selectedJobLabel);
            workspaceSplit.Panel1.Controls.Add(pagingPanel);
            workspaceSplit.Panel1.Controls.Add(actionsPanel);
            // 
            // workspaceSplit.Panel2
            // 
            workspaceSplit.Panel2.Controls.Add(tasksSection);
            workspaceSplit.Panel2Collapsed = true;
            workspaceSplit.Size = new System.Drawing.Size(896, 643);
            workspaceSplit.SplitterDistance = 95;
            workspaceSplit.SplitterWidth = 5;
            workspaceSplit.TabIndex = 0;
            // 
            // jobsGrid
            // 
            jobsGrid.AllowUserToAddRows = false;
            jobsGrid.AllowUserToDeleteRows = false;
            jobsGrid.AllowUserToResizeRows = false;
            dataGridViewCellStyle1.BackColor = System.Drawing.Color.FromArgb(243, 244, 246);
            jobsGrid.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle1;
            jobsGrid.BackgroundColor = System.Drawing.Color.White;
            jobsGrid.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal;
            dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle2.BackColor = System.Drawing.Color.FromArgb(241, 245, 249);
            dataGridViewCellStyle2.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            dataGridViewCellStyle2.ForeColor = System.Drawing.Color.FromArgb(30, 41, 59);
            dataGridViewCellStyle2.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle2.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            jobsGrid.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle2;
            jobsGrid.ColumnHeadersHeight = 42;
            jobsGrid.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dataGridViewCellStyle3.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle3.BackColor = System.Drawing.SystemColors.Window;
            dataGridViewCellStyle3.Font = new System.Drawing.Font("Segoe UI", 9.5F);
            dataGridViewCellStyle3.ForeColor = System.Drawing.SystemColors.ControlText;
            dataGridViewCellStyle3.Padding = new System.Windows.Forms.Padding(8, 4, 8, 4);
            dataGridViewCellStyle3.SelectionBackColor = System.Drawing.Color.FromArgb(224, 242, 254);
            dataGridViewCellStyle3.SelectionForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            dataGridViewCellStyle3.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            jobsGrid.DefaultCellStyle = dataGridViewCellStyle3;
            jobsGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            jobsGrid.EnableHeadersVisualStyles = false;
            jobsGrid.GridColor = System.Drawing.Color.FromArgb(226, 232, 240);
            jobsGrid.Location = new System.Drawing.Point(0, 0);
            jobsGrid.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            jobsGrid.MultiSelect = false;
            jobsGrid.Name = "jobsGrid";
            jobsGrid.ReadOnly = true;
            jobsGrid.RowHeadersVisible = false;
            jobsGrid.RowHeadersWidth = 51;
            jobsGrid.RowTemplate.Height = 36;
            jobsGrid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            jobsGrid.Size = new System.Drawing.Size(896, 497);
            jobsGrid.TabIndex = 0;
            // 
            // selectedJobLabel
            // 
            selectedJobLabel.BackColor = System.Drawing.Color.White;
            selectedJobLabel.Dock = System.Windows.Forms.DockStyle.Bottom;
            selectedJobLabel.Font = new System.Drawing.Font("Segoe UI", 9F);
            selectedJobLabel.ForeColor = System.Drawing.Color.FromArgb(71, 85, 105);
            selectedJobLabel.Location = new System.Drawing.Point(0, 497);
            selectedJobLabel.Name = "selectedJobLabel";
            selectedJobLabel.Padding = new System.Windows.Forms.Padding(5, 5, 5, 3);
            selectedJobLabel.Size = new System.Drawing.Size(896, 37);
            selectedJobLabel.TabIndex = 1;
            selectedJobLabel.Text = "Select a row to edit or view details.";
            // 
            // pagingPanel
            // 
            pagingPanel.BackColor = System.Drawing.Color.FromArgb(246, 248, 250);
            pagingPanel.Controls.Add(pageFlow);
            pagingPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
            pagingPanel.Location = new System.Drawing.Point(0, 534);
            pagingPanel.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            pagingPanel.Name = "pagingPanel";
            pagingPanel.Padding = new System.Windows.Forms.Padding(9, 5, 9, 5);
            pagingPanel.Size = new System.Drawing.Size(896, 48);
            pagingPanel.TabIndex = 2;
            // 
            // pageFlow
            // 
            pageFlow.Controls.Add(btnFirst);
            pageFlow.Controls.Add(btnPrev);
            pageFlow.Controls.Add(lblPageInfo);
            pageFlow.Controls.Add(btnNext);
            pageFlow.Controls.Add(btnLast);
            pageFlow.Controls.Add(lblShow);
            pageFlow.Controls.Add(cmbPageSize);
            pageFlow.Location = new System.Drawing.Point(0, 0);
            pageFlow.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            pageFlow.Name = "pageFlow";
            pageFlow.Size = new System.Drawing.Size(229, 133);
            pageFlow.TabIndex = 0;
            // 
            // btnFirst
            // 
            btnFirst.Cursor = System.Windows.Forms.Cursors.Hand;
            btnFirst.FlatStyle = System.Windows.Forms.FlatStyle.System;
            btnFirst.Location = new System.Drawing.Point(3, 4);
            btnFirst.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            btnFirst.Name = "btnFirst";
            btnFirst.Size = new System.Drawing.Size(69, 35);
            btnFirst.TabIndex = 0;
            btnFirst.Text = "« First";
            // 
            // btnPrev
            // 
            btnPrev.Cursor = System.Windows.Forms.Cursors.Hand;
            btnPrev.FlatStyle = System.Windows.Forms.FlatStyle.System;
            btnPrev.Location = new System.Drawing.Point(78, 4);
            btnPrev.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            btnPrev.Name = "btnPrev";
            btnPrev.Size = new System.Drawing.Size(69, 35);
            btnPrev.TabIndex = 1;
            btnPrev.Text = "‹ Prev";
            // 
            // lblPageInfo
            // 
            lblPageInfo.AutoSize = true;
            lblPageInfo.Font = new System.Drawing.Font("Segoe UI", 9F);
            lblPageInfo.Location = new System.Drawing.Point(3, 43);
            lblPageInfo.Name = "lblPageInfo";
            lblPageInfo.Padding = new System.Windows.Forms.Padding(9, 7, 9, 0);
            lblPageInfo.Size = new System.Drawing.Size(176, 27);
            lblPageInfo.TabIndex = 2;
            lblPageInfo.Text = "Page 1 of 1 (0 records)";
            lblPageInfo.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // btnNext
            // 
            btnNext.Cursor = System.Windows.Forms.Cursors.Hand;
            btnNext.FlatStyle = System.Windows.Forms.FlatStyle.System;
            btnNext.Location = new System.Drawing.Point(3, 74);
            btnNext.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            btnNext.Name = "btnNext";
            btnNext.Size = new System.Drawing.Size(69, 35);
            btnNext.TabIndex = 3;
            btnNext.Text = "Next ›";
            // 
            // btnLast
            // 
            btnLast.Cursor = System.Windows.Forms.Cursors.Hand;
            btnLast.FlatStyle = System.Windows.Forms.FlatStyle.System;
            btnLast.Location = new System.Drawing.Point(78, 74);
            btnLast.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            btnLast.Name = "btnLast";
            btnLast.Size = new System.Drawing.Size(69, 35);
            btnLast.TabIndex = 4;
            btnLast.Text = "Last »";
            // 
            // lblShow
            // 
            lblShow.AutoSize = true;
            lblShow.Font = new System.Drawing.Font("Segoe UI", 9F);
            lblShow.Location = new System.Drawing.Point(153, 70);
            lblShow.Name = "lblShow";
            lblShow.Padding = new System.Windows.Forms.Padding(14, 7, 5, 0);
            lblShow.Size = new System.Drawing.Size(67, 27);
            lblShow.TabIndex = 5;
            lblShow.Text = "Show:";
            // 
            // cmbPageSize
            // 
            cmbPageSize.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            cmbPageSize.Font = new System.Drawing.Font("Segoe UI", 8.5F);
            cmbPageSize.Items.AddRange(new object[] { 10, 20, 50, 100 });
            cmbPageSize.Location = new System.Drawing.Point(3, 117);
            cmbPageSize.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            cmbPageSize.Name = "cmbPageSize";
            cmbPageSize.Size = new System.Drawing.Size(68, 27);
            cmbPageSize.TabIndex = 6;
            // 
            // tasksSection
            // 
            tasksSection.Controls.Add(listPanel);
            tasksSection.Dock = System.Windows.Forms.DockStyle.Fill;
            tasksSection.Location = new System.Drawing.Point(0, 0);
            tasksSection.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            tasksSection.Name = "tasksSection";
            tasksSection.Padding = new System.Windows.Forms.Padding(3, 4, 3, 4);
            tasksSection.Size = new System.Drawing.Size(150, 46);
            tasksSection.TabIndex = 0;
            tasksSection.TabStop = false;
            // 
            // jobsSection
            // 
            jobsSection.Location = new System.Drawing.Point(0, 0);
            jobsSection.Name = "jobsSection";
            jobsSection.Size = new System.Drawing.Size(200, 100);
            jobsSection.TabIndex = 0;
            jobsSection.TabStop = false;
            // 
            // workspaceTitle
            // 
            workspaceTitle.Location = new System.Drawing.Point(0, 0);
            workspaceTitle.Name = "workspaceTitle";
            workspaceTitle.Size = new System.Drawing.Size(100, 23);
            workspaceTitle.TabIndex = 0;
            // 
            // workspaceSubtitle
            // 
            workspaceSubtitle.Location = new System.Drawing.Point(0, 0);
            workspaceSubtitle.Name = "workspaceSubtitle";
            workspaceSubtitle.Size = new System.Drawing.Size(100, 23);
            workspaceSubtitle.TabIndex = 0;
            // 
            // taskActions
            // 
            taskActions.Location = new System.Drawing.Point(0, 0);
            taskActions.Name = "taskActions";
            taskActions.Size = new System.Drawing.Size(200, 100);
            taskActions.TabIndex = 0;
            // 
            // browseJobButton
            // 
            browseJobButton.Location = new System.Drawing.Point(0, 0);
            browseJobButton.Name = "browseJobButton";
            browseJobButton.Size = new System.Drawing.Size(75, 23);
            browseJobButton.TabIndex = 0;
            // 
            // customerInfoLabel
            // 
            customerInfoLabel.Location = new System.Drawing.Point(0, 0);
            customerInfoLabel.Name = "customerInfoLabel";
            customerInfoLabel.Size = new System.Drawing.Size(100, 23);
            customerInfoLabel.TabIndex = 0;
            // 
            // sortLabel
            // 
            sortLabel.Location = new System.Drawing.Point(0, 0);
            sortLabel.Name = "sortLabel";
            sortLabel.Size = new System.Drawing.Size(100, 23);
            sortLabel.TabIndex = 0;
            // 
            // sortCombo
            // 
            sortCombo.Location = new System.Drawing.Point(0, 0);
            sortCombo.Name = "sortCombo";
            sortCombo.Size = new System.Drawing.Size(121, 28);
            sortCombo.TabIndex = 0;
            // 
            // JobTaskPage
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(8F, 20F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(workspaceSplit);
            Controls.Add(toolbar);
            Controls.Add(entryActions);
            Controls.Add(editorPanel);
            Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            Name = "JobTaskPage";
            Padding = new System.Windows.Forms.Padding(9, 11, 9, 11);
            Size = new System.Drawing.Size(1314, 873);
            listPanel.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)recordsGrid).EndInit();
            editorPanel.ResumeLayout(false);
            editorPanel.PerformLayout();
            actionsPanel.ResumeLayout(false);
            entryActions.ResumeLayout(false);
            toolbar.ResumeLayout(false);
            filterLayout.ResumeLayout(false);
            filterLayout.PerformLayout();
            workspaceSplit.Panel1.ResumeLayout(false);
            workspaceSplit.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)workspaceSplit).EndInit();
            workspaceSplit.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)jobsGrid).EndInit();
            pagingPanel.ResumeLayout(false);
            pageFlow.ResumeLayout(false);
            pageFlow.PerformLayout();
            tasksSection.ResumeLayout(false);
            ResumeLayout(false);
        }

        private System.Windows.Forms.FlowLayoutPanel pageFlow;
    }
}
