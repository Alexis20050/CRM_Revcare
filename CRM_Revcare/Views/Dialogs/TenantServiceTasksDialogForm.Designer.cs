namespace CRM_Revcare_;

partial class TenantServiceTasksDialogForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        headerPanel = new System.Windows.Forms.Panel();
        lblTitle = new System.Windows.Forms.Label();
        lblJobOrderSub = new System.Windows.Forms.Label();
        headerDivider = new System.Windows.Forms.Panel();
        metaPanel = new System.Windows.Forms.Panel();
        lblCustomerCaption = new System.Windows.Forms.Label();
        lblCustomerValue = new System.Windows.Forms.Label();
        lblVehicleCaption = new System.Windows.Forms.Label();
        lblVehicleValue = new System.Windows.Forms.Label();
        lblMechanicCaption = new System.Windows.Forms.Label();
        lblMechanicValue = new System.Windows.Forms.Label();
        lblStatusCaption = new System.Windows.Forms.Label();
        lblStatusValue = new System.Windows.Forms.Label();
        progressSectionPanel = new System.Windows.Forms.Panel();
        lblProgressTitle = new System.Windows.Forms.Label();
        lblProgressCount = new System.Windows.Forms.Label();
        serviceProgressBar = new System.Windows.Forms.ProgressBar();
        prerequisiteBannerPanel = new System.Windows.Forms.Panel();
        lblPrerequisiteInfo = new System.Windows.Forms.TextBox();
        actionToolbarPanel = new System.Windows.Forms.Panel();
        btnStartTask = new System.Windows.Forms.Button();
        btnUpdateTask = new System.Windows.Forms.Button();
        btnMarkDone = new System.Windows.Forms.Button();
        btnLockBay = new System.Windows.Forms.Button();
        btnAssignStaff = new System.Windows.Forms.Button();
        btnViewJobOrder = new System.Windows.Forms.Button();
        btnWorkOrder = new System.Windows.Forms.Button();
        btnRefresh = new System.Windows.Forms.Button();
        tasksGrid = new BufferedDataGridView();
        TaskIdCol = new System.Windows.Forms.DataGridViewTextBoxColumn();
        ServiceNameCol = new System.Windows.Forms.DataGridViewTextBoxColumn();
        RemarksCol = new System.Windows.Forms.DataGridViewTextBoxColumn();
        AssignedToCol = new System.Windows.Forms.DataGridViewTextBoxColumn();
        StartedAtCol = new System.Windows.Forms.DataGridViewTextBoxColumn();
        FinishedAtCol = new System.Windows.Forms.DataGridViewTextBoxColumn();
        StatusCol = new System.Windows.Forms.DataGridViewTextBoxColumn();
        footerPanel = new System.Windows.Forms.Panel();
        footerDivider = new System.Windows.Forms.Panel();
        lblTaskCount = new System.Windows.Forms.Label();
        btnClose = new System.Windows.Forms.Button();
        toolTip = new System.Windows.Forms.ToolTip(components);

        headerPanel.SuspendLayout();
        metaPanel.SuspendLayout();
        progressSectionPanel.SuspendLayout();
        prerequisiteBannerPanel.SuspendLayout();
        actionToolbarPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)tasksGrid).BeginInit();
        footerPanel.SuspendLayout();
        SuspendLayout();

        // headerPanel
        headerPanel.BackColor = System.Drawing.Color.White;
        headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
        headerPanel.Location = new System.Drawing.Point(0, 0);
        headerPanel.Name = "headerPanel";
        headerPanel.Padding = new System.Windows.Forms.Padding(24, 16, 24, 10);
        headerPanel.Size = new System.Drawing.Size(920, 74);

        lblTitle.AutoSize = true;
        lblTitle.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
        lblTitle.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
        lblTitle.Location = new System.Drawing.Point(24, 14);
        lblTitle.Name = "lblTitle";
        lblTitle.Text = "Service Tasks";

        lblJobOrderSub.AutoSize = true;
        lblJobOrderSub.Font = new System.Drawing.Font("Segoe UI", 10F);
        lblJobOrderSub.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
        lblJobOrderSub.Location = new System.Drawing.Point(26, 44);
        lblJobOrderSub.Name = "lblJobOrderSub";
        lblJobOrderSub.Text = "Job Order #";

        headerDivider.BackColor = System.Drawing.Color.FromArgb(226, 232, 240);
        headerDivider.Dock = System.Windows.Forms.DockStyle.Bottom;
        headerDivider.Height = 1;
        headerDivider.Name = "headerDivider";

        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(lblJobOrderSub);
        headerPanel.Controls.Add(headerDivider);

        // metaPanel
        metaPanel.BackColor = System.Drawing.Color.White;
        metaPanel.Dock = System.Windows.Forms.DockStyle.Top;
        metaPanel.Location = new System.Drawing.Point(0, 74);
        metaPanel.Name = "metaPanel";
        metaPanel.Size = new System.Drawing.Size(920, 62);

        lblCustomerCaption.AutoSize = true;
        lblCustomerCaption.Font = new System.Drawing.Font("Segoe UI", 9F);
        lblCustomerCaption.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
        lblCustomerCaption.Location = new System.Drawing.Point(24, 12);
        lblCustomerCaption.Name = "lblCustomerCaption";
        lblCustomerCaption.Text = "Customer";

        lblCustomerValue.AutoSize = false;
        lblCustomerValue.AutoEllipsis = true;
        lblCustomerValue.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold);
        lblCustomerValue.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
        lblCustomerValue.Location = new System.Drawing.Point(24, 32);
        lblCustomerValue.Size = new System.Drawing.Size(202, 22);
        lblCustomerValue.Name = "lblCustomerValue";
        lblCustomerValue.Text = "Loading...";

        lblVehicleCaption.AutoSize = true;
        lblVehicleCaption.Font = new System.Drawing.Font("Segoe UI", 9F);
        lblVehicleCaption.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
        lblVehicleCaption.Location = new System.Drawing.Point(236, 12);
        lblVehicleCaption.Name = "lblVehicleCaption";
        lblVehicleCaption.Text = "Vehicle";

        lblVehicleValue.AutoSize = false;
        lblVehicleValue.AutoEllipsis = true;
        lblVehicleValue.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold);
        lblVehicleValue.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
        lblVehicleValue.Location = new System.Drawing.Point(236, 32);
        lblVehicleValue.Size = new System.Drawing.Size(268, 22);
        lblVehicleValue.Name = "lblVehicleValue";
        lblVehicleValue.Text = "Loading...";

        lblMechanicCaption.AutoSize = true;
        lblMechanicCaption.Font = new System.Drawing.Font("Segoe UI", 9F);
        lblMechanicCaption.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
        lblMechanicCaption.Location = new System.Drawing.Point(516, 12);
        lblMechanicCaption.Name = "lblMechanicCaption";
        lblMechanicCaption.Text = "Assigned mechanic";

        lblMechanicValue.AutoSize = false;
        lblMechanicValue.AutoEllipsis = true;
        lblMechanicValue.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold);
        lblMechanicValue.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
        lblMechanicValue.Location = new System.Drawing.Point(516, 32);
        lblMechanicValue.Size = new System.Drawing.Size(212, 22);
        lblMechanicValue.Name = "lblMechanicValue";
        lblMechanicValue.Text = "Unassigned";

        lblStatusCaption.AutoSize = true;
        lblStatusCaption.Font = new System.Drawing.Font("Segoe UI", 9F);
        lblStatusCaption.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
        lblStatusCaption.Location = new System.Drawing.Point(740, 12);
        lblStatusCaption.Name = "lblStatusCaption";
        lblStatusCaption.Text = "Job status";

        lblStatusValue.AutoSize = false;
        lblStatusValue.AutoEllipsis = true;
        lblStatusValue.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold);
        lblStatusValue.ForeColor = System.Drawing.Color.FromArgb(180, 83, 9);
        lblStatusValue.Location = new System.Drawing.Point(740, 32);
        lblStatusValue.Size = new System.Drawing.Size(160, 22);
        lblStatusValue.Name = "lblStatusValue";
        lblStatusValue.Text = "In Queue";

        metaPanel.Controls.Add(lblCustomerCaption);
        metaPanel.Controls.Add(lblCustomerValue);
        metaPanel.Controls.Add(lblVehicleCaption);
        metaPanel.Controls.Add(lblVehicleValue);
        metaPanel.Controls.Add(lblMechanicCaption);
        metaPanel.Controls.Add(lblMechanicValue);
        metaPanel.Controls.Add(lblStatusCaption);
        metaPanel.Controls.Add(lblStatusValue);

        // progressSectionPanel
        progressSectionPanel.BackColor = System.Drawing.Color.White;
        progressSectionPanel.Dock = System.Windows.Forms.DockStyle.Top;
        progressSectionPanel.Location = new System.Drawing.Point(0, 136);
        progressSectionPanel.Name = "progressSectionPanel";
        progressSectionPanel.Size = new System.Drawing.Size(920, 144);

        lblProgressTitle.AutoSize = true;
        lblProgressTitle.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
        lblProgressTitle.ForeColor = System.Drawing.Color.FromArgb(30, 41, 59);
        lblProgressTitle.Location = new System.Drawing.Point(24, 8);
        lblProgressTitle.Name = "lblProgressTitle";
        lblProgressTitle.Text = "Service progress";

        lblProgressCount.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        lblProgressCount.AutoSize = false;
        lblProgressCount.Font = new System.Drawing.Font("Segoe UI", 9.5F);
        lblProgressCount.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
        lblProgressCount.Location = new System.Drawing.Point(680, 8);
        lblProgressCount.Name = "lblProgressCount";
        lblProgressCount.Size = new System.Drawing.Size(216, 20);
        lblProgressCount.Text = "0 of 0 completed";
        lblProgressCount.TextAlign = System.Drawing.ContentAlignment.MiddleRight;

        serviceProgressBar.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        serviceProgressBar.Location = new System.Drawing.Point(24, 34);
        serviceProgressBar.Name = "serviceProgressBar";
        serviceProgressBar.Size = new System.Drawing.Size(872, 10);
        serviceProgressBar.Style = System.Windows.Forms.ProgressBarStyle.Continuous;

        prerequisiteBannerPanel.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
        prerequisiteBannerPanel.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
        prerequisiteBannerPanel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        prerequisiteBannerPanel.Location = new System.Drawing.Point(24, 54);
        prerequisiteBannerPanel.Name = "prerequisiteBannerPanel";
        prerequisiteBannerPanel.Padding = new System.Windows.Forms.Padding(12, 8, 12, 8);
        prerequisiteBannerPanel.Size = new System.Drawing.Size(872, 80);

        lblPrerequisiteInfo.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
        lblPrerequisiteInfo.BorderStyle = System.Windows.Forms.BorderStyle.None;
        lblPrerequisiteInfo.Dock = System.Windows.Forms.DockStyle.Fill;
        lblPrerequisiteInfo.Font = new System.Drawing.Font("Segoe UI", 9.25F);
        lblPrerequisiteInfo.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
        lblPrerequisiteInfo.Multiline = true;
        lblPrerequisiteInfo.Name = "lblPrerequisiteInfo";
        lblPrerequisiteInfo.ReadOnly = true;
        lblPrerequisiteInfo.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
        lblPrerequisiteInfo.TabStop = false;
        lblPrerequisiteInfo.Text = "Complete the required deposit, mechanic assignment, and other start-work requirements in Job Orders before starting service tasks.";
        lblPrerequisiteInfo.WordWrap = true;

        prerequisiteBannerPanel.Controls.Add(lblPrerequisiteInfo);
        progressSectionPanel.Controls.Add(lblProgressTitle);
        progressSectionPanel.Controls.Add(lblProgressCount);
        progressSectionPanel.Controls.Add(serviceProgressBar);
        progressSectionPanel.Controls.Add(prerequisiteBannerPanel);

        // actionToolbarPanel
        actionToolbarPanel.BackColor = System.Drawing.Color.White;
        actionToolbarPanel.Dock = System.Windows.Forms.DockStyle.Top;
        actionToolbarPanel.Location = new System.Drawing.Point(0, 254);
        actionToolbarPanel.Name = "actionToolbarPanel";
        actionToolbarPanel.Size = new System.Drawing.Size(920, 52);

        btnStartTask.Location = new System.Drawing.Point(24, 8);
        btnStartTask.Name = "btnStartTask";
        btnStartTask.Size = new System.Drawing.Size(104, 34);
        btnStartTask.Text = "Start Task";
        btnStartTask.UseVisualStyleBackColor = true;

        btnUpdateTask.Location = new System.Drawing.Point(136, 8);
        btnUpdateTask.Name = "btnUpdateTask";
        btnUpdateTask.Size = new System.Drawing.Size(112, 34);
        btnUpdateTask.Text = "Update Task";
        btnUpdateTask.UseVisualStyleBackColor = true;

        btnMarkDone.Location = new System.Drawing.Point(256, 8);
        btnMarkDone.Name = "btnMarkDone";
        btnMarkDone.Size = new System.Drawing.Size(108, 34);
        btnMarkDone.Text = "Mark Done";
        btnMarkDone.UseVisualStyleBackColor = true;

        btnLockBay.Location = new System.Drawing.Point(488, 8);
        btnLockBay.Name = "btnLockBay";
        btnLockBay.Size = new System.Drawing.Size(96, 34);
        btnLockBay.Text = "Lock Bay";
        btnLockBay.UseVisualStyleBackColor = true;
        btnLockBay.Visible = false;

        btnAssignStaff.Location = new System.Drawing.Point(372, 8);
        btnAssignStaff.Name = "btnAssignStaff";
        btnAssignStaff.Size = new System.Drawing.Size(108, 34);
        btnAssignStaff.Text = "Assign Staff";
        btnAssignStaff.UseVisualStyleBackColor = true;
        btnAssignStaff.Visible = false;

        btnViewJobOrder.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        btnViewJobOrder.Location = new System.Drawing.Point(622, 8);
        btnViewJobOrder.Name = "btnViewJobOrder";
        btnViewJobOrder.Size = new System.Drawing.Size(122, 34);
        btnViewJobOrder.Text = "View Job Order";
        btnViewJobOrder.UseVisualStyleBackColor = true;
        btnViewJobOrder.Visible = false;

        btnWorkOrder.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        btnWorkOrder.Location = new System.Drawing.Point(752, 8);
        btnWorkOrder.Name = "btnWorkOrder";
        btnWorkOrder.Size = new System.Drawing.Size(100, 34);
        btnWorkOrder.Text = "Work Order";
        btnWorkOrder.UseVisualStyleBackColor = true;
        btnWorkOrder.Visible = false;

        btnRefresh.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        btnRefresh.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold);
        btnRefresh.Location = new System.Drawing.Point(858, 8);
        btnRefresh.Name = "btnRefresh";
        btnRefresh.Size = new System.Drawing.Size(38, 34);
        btnRefresh.Text = "↻";
        btnRefresh.UseVisualStyleBackColor = true;
        toolTip.SetToolTip(btnRefresh, "Refresh service tasks");

        actionToolbarPanel.Controls.Add(btnStartTask);
        actionToolbarPanel.Controls.Add(btnUpdateTask);
        actionToolbarPanel.Controls.Add(btnMarkDone);
        actionToolbarPanel.Controls.Add(btnLockBay);
        actionToolbarPanel.Controls.Add(btnAssignStaff);
        actionToolbarPanel.Controls.Add(btnViewJobOrder);
        actionToolbarPanel.Controls.Add(btnWorkOrder);
        actionToolbarPanel.Controls.Add(btnRefresh);

        // tasksGrid
        tasksGrid.AllowUserToAddRows = false;
        tasksGrid.AllowUserToDeleteRows = false;
        tasksGrid.AllowUserToResizeRows = false;
        tasksGrid.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
        tasksGrid.BackgroundColor = System.Drawing.Color.White;
        tasksGrid.BorderStyle = System.Windows.Forms.BorderStyle.None;
        tasksGrid.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal;
        tasksGrid.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.None;
        tasksGrid.ColumnHeadersHeight = 38;
        tasksGrid.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        tasksGrid.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[]
        {
            TaskIdCol,
            ServiceNameCol,
            RemarksCol,
            AssignedToCol,
            StartedAtCol,
            FinishedAtCol,
            StatusCol
        });
        tasksGrid.Dock = System.Windows.Forms.DockStyle.Fill;
        tasksGrid.EnableHeadersVisualStyles = false;
        tasksGrid.GridColor = System.Drawing.Color.FromArgb(226, 232, 240);
        tasksGrid.Location = new System.Drawing.Point(0, 306);
        tasksGrid.MultiSelect = false;
        tasksGrid.Name = "tasksGrid";
        tasksGrid.Padding = new System.Windows.Forms.Padding(24, 0, 24, 0);
        tasksGrid.ReadOnly = true;
        tasksGrid.RowHeadersVisible = false;
        tasksGrid.RowTemplate.Height = 36;
        tasksGrid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
        tasksGrid.Size = new System.Drawing.Size(980, 224);

        TaskIdCol.FillWeight = 12F;
        TaskIdCol.HeaderText = "Task #";
        TaskIdCol.MinimumWidth = 90;
        TaskIdCol.Name = "TaskIdCol";
        TaskIdCol.ReadOnly = true;

        ServiceNameCol.FillWeight = 24F;
        ServiceNameCol.HeaderText = "Service / Task";
        ServiceNameCol.MinimumWidth = 150;
        ServiceNameCol.Name = "ServiceNameCol";
        ServiceNameCol.ReadOnly = true;

        RemarksCol.FillWeight = 18F;
        RemarksCol.HeaderText = "Remarks";
        RemarksCol.MinimumWidth = 100;
        RemarksCol.Name = "RemarksCol";
        RemarksCol.ReadOnly = true;

        AssignedToCol.FillWeight = 16F;
        AssignedToCol.HeaderText = "Mechanic";
        AssignedToCol.MinimumWidth = 115;
        AssignedToCol.Name = "AssignedToCol";
        AssignedToCol.ReadOnly = true;

        StartedAtCol.FillWeight = 14F;
        StartedAtCol.HeaderText = "Started";
        StartedAtCol.MinimumWidth = 105;
        StartedAtCol.Name = "StartedAtCol";
        StartedAtCol.ReadOnly = true;

        FinishedAtCol.FillWeight = 14F;
        FinishedAtCol.HeaderText = "Finished";
        FinishedAtCol.MinimumWidth = 105;
        FinishedAtCol.Name = "FinishedAtCol";
        FinishedAtCol.ReadOnly = true;

        StatusCol.FillWeight = 12F;
        StatusCol.HeaderText = "Status";
        StatusCol.MinimumWidth = 85;
        StatusCol.Name = "StatusCol";
        StatusCol.ReadOnly = true;

        // footerPanel
        footerPanel.BackColor = System.Drawing.Color.White;
        footerPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        footerPanel.Location = new System.Drawing.Point(0, 530);
        footerPanel.Name = "footerPanel";
        footerPanel.Size = new System.Drawing.Size(920, 58);

        footerDivider.BackColor = System.Drawing.Color.FromArgb(226, 232, 240);
        footerDivider.Dock = System.Windows.Forms.DockStyle.Top;
        footerDivider.Height = 1;
        footerDivider.Name = "footerDivider";

        lblTaskCount.AutoSize = true;
        lblTaskCount.Font = new System.Drawing.Font("Segoe UI", 9.5F);
        lblTaskCount.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
        lblTaskCount.Location = new System.Drawing.Point(24, 19);
        lblTaskCount.Name = "lblTaskCount";
        lblTaskCount.Text = "0 service tasks";

        btnClose.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        btnClose.DialogResult = System.Windows.Forms.DialogResult.OK;
        btnClose.Location = new System.Drawing.Point(804, 12);
        btnClose.Name = "btnClose";
        btnClose.Size = new System.Drawing.Size(92, 34);
        btnClose.Text = "Close";
        btnClose.UseVisualStyleBackColor = true;

        footerPanel.Controls.Add(lblTaskCount);
        footerPanel.Controls.Add(btnClose);
        footerPanel.Controls.Add(footerDivider);

        // TenantServiceTasksDialogForm
        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        BackColor = System.Drawing.Color.White;
        ClientSize = new System.Drawing.Size(980, 610);
        Controls.Add(tasksGrid);
        Controls.Add(actionToolbarPanel);
        Controls.Add(progressSectionPanel);
        Controls.Add(metaPanel);
        Controls.Add(headerPanel);
        Controls.Add(footerPanel);
        Font = new System.Drawing.Font("Segoe UI", 9F);
        MinimumSize = new System.Drawing.Size(780, 500);
        Name = "TenantServiceTasksDialogForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = "RevCare Auto Hub — Service Tasks";

        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        metaPanel.ResumeLayout(false);
        metaPanel.PerformLayout();
        progressSectionPanel.ResumeLayout(false);
        progressSectionPanel.PerformLayout();
        prerequisiteBannerPanel.ResumeLayout(false);
        actionToolbarPanel.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)tasksGrid).EndInit();
        footerPanel.ResumeLayout(false);
        footerPanel.PerformLayout();
        ResumeLayout(false);
    }

    private System.Windows.Forms.Panel headerPanel;
    private System.Windows.Forms.Label lblTitle;
    private System.Windows.Forms.Label lblJobOrderSub;
    private System.Windows.Forms.Panel headerDivider;
    private System.Windows.Forms.Panel metaPanel;
    private System.Windows.Forms.Label lblCustomerCaption;
    private System.Windows.Forms.Label lblCustomerValue;
    private System.Windows.Forms.Label lblVehicleCaption;
    private System.Windows.Forms.Label lblVehicleValue;
    private System.Windows.Forms.Label lblMechanicCaption;
    private System.Windows.Forms.Label lblMechanicValue;
    private System.Windows.Forms.Label lblStatusCaption;
    private System.Windows.Forms.Label lblStatusValue;
    private System.Windows.Forms.Panel progressSectionPanel;
    private System.Windows.Forms.Label lblProgressTitle;
    private System.Windows.Forms.Label lblProgressCount;
    private System.Windows.Forms.ProgressBar serviceProgressBar;
    private System.Windows.Forms.Panel prerequisiteBannerPanel;
    private System.Windows.Forms.TextBox lblPrerequisiteInfo;
    private System.Windows.Forms.Panel actionToolbarPanel;
    private System.Windows.Forms.Button btnStartTask;
    private System.Windows.Forms.Button btnUpdateTask;
    private System.Windows.Forms.Button btnMarkDone;
    private System.Windows.Forms.Button btnLockBay;
    private System.Windows.Forms.Button btnAssignStaff;
    private System.Windows.Forms.Button btnViewJobOrder;
    private System.Windows.Forms.Button btnWorkOrder;
    private System.Windows.Forms.Button btnRefresh;
    private System.Windows.Forms.DataGridView tasksGrid;
    private System.Windows.Forms.DataGridViewTextBoxColumn TaskIdCol;
    private System.Windows.Forms.DataGridViewTextBoxColumn ServiceNameCol;
    private System.Windows.Forms.DataGridViewTextBoxColumn RemarksCol;
    private System.Windows.Forms.DataGridViewTextBoxColumn AssignedToCol;
    private System.Windows.Forms.DataGridViewTextBoxColumn StartedAtCol;
    private System.Windows.Forms.DataGridViewTextBoxColumn FinishedAtCol;
    private System.Windows.Forms.DataGridViewTextBoxColumn StatusCol;
    private System.Windows.Forms.Panel footerPanel;
    private System.Windows.Forms.Panel footerDivider;
    private System.Windows.Forms.Label lblTaskCount;
    private System.Windows.Forms.Button btnClose;
    private System.Windows.Forms.ToolTip toolTip;
}
