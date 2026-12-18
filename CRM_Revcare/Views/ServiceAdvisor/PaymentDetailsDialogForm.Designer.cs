#nullable disable
namespace CRM_Revcare_;

internal sealed partial class PaymentDetailsDialogForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null) components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        toolTip = new System.Windows.Forms.ToolTip(components);

        headerPanel = new System.Windows.Forms.Panel();
        lblTitle = new System.Windows.Forms.Label();
        lblSubtitle = new System.Windows.Forms.Label();
        lblPaymentState = new System.Windows.Forms.Label();

        bannerPanel = new System.Windows.Forms.Panel();
        lblBanner = new System.Windows.Forms.Label();

        contentScrollPanel = new System.Windows.Forms.Panel();
        mainCardsLayout = new System.Windows.Forms.TableLayoutPanel();

        grpPaymentSummary = new System.Windows.Forms.GroupBox();
        paymentSummaryGrid = new System.Windows.Forms.TableLayoutPanel();
        lblReceiptCaption = new System.Windows.Forms.Label(); lblReceiptValue = new System.Windows.Forms.Label();
        lblStatusCaption = new System.Windows.Forms.Label(); lblStatusValue = new System.Windows.Forms.Label();
        lblAmountCaption = new System.Windows.Forms.Label(); lblAmountValue = new System.Windows.Forms.Label();
        lblTypeCaption = new System.Windows.Forms.Label(); lblTypeValue = new System.Windows.Forms.Label();
        lblPurposeCaption = new System.Windows.Forms.Label(); lblPurposeValue = new System.Windows.Forms.Label();
        lblPayerCaption = new System.Windows.Forms.Label(); lblPayerValue = new System.Windows.Forms.Label();
        lblMethodCaption = new System.Windows.Forms.Label(); lblMethodValue = new System.Windows.Forms.Label();
        lblCreditAllowedCaption = new System.Windows.Forms.Label(); lblCreditAllowedValue = new System.Windows.Forms.Label();
        lblPaymentDateCaption = new System.Windows.Forms.Label(); lblPaymentDateValue = new System.Windows.Forms.Label();
        lblBranchCaption = new System.Windows.Forms.Label(); lblBranchValue = new System.Windows.Forms.Label();

        grpRelatedTransaction = new System.Windows.Forms.GroupBox();
        relatedGrid = new System.Windows.Forms.TableLayoutPanel();
        lblCustomerCaption = new System.Windows.Forms.Label(); lblCustomerValue = new System.Windows.Forms.Label();
        lblJobOrderCaption = new System.Windows.Forms.Label(); lblJobOrderValue = new System.Windows.Forms.Label();
        lblJobStatusCaption = new System.Windows.Forms.Label(); lblJobStatusValue = new System.Windows.Forms.Label();
        lblEstimateRefCaption = new System.Windows.Forms.Label(); lblEstimateRefValue = new System.Windows.Forms.Label();
        lblVehicleCaption = new System.Windows.Forms.Label(); lblVehicleValue = new System.Windows.Forms.Label();
        lblEstCostCaption = new System.Windows.Forms.Label(); lblEstCostValue = new System.Windows.Forms.Label();
        lblReqDepositCaption = new System.Windows.Forms.Label(); lblReqDepositValue = new System.Windows.Forms.Label();
        lblGrossValidCaption = new System.Windows.Forms.Label(); lblGrossValidValue = new System.Windows.Forms.Label();
        lblRefundedCaption = new System.Windows.Forms.Label(); lblRefundedValue = new System.Windows.Forms.Label();
        lblNetPaidCaption = new System.Windows.Forms.Label(); lblNetPaidValue = new System.Windows.Forms.Label();
        lblRemDepositCaption = new System.Windows.Forms.Label(); lblRemDepositValue = new System.Windows.Forms.Label();
        lblCollectibleCaption = new System.Windows.Forms.Label(); lblCollectibleValue = new System.Windows.Forms.Label();
        lblDepositStatusCaption = new System.Windows.Forms.Label(); lblDepositStatusValue = new System.Windows.Forms.Label();
        lblSettlementCaption = new System.Windows.Forms.Label(); lblSettlementValue = new System.Windows.Forms.Label();

        grpHistoryCorrections = new System.Windows.Forms.GroupBox();
        correctionsTopGrid = new System.Windows.Forms.TableLayoutPanel();
        lblRecordedByCaption = new System.Windows.Forms.Label(); lblRecordedByValue = new System.Windows.Forms.Label();
        lblVoidStatusCaption = new System.Windows.Forms.Label(); lblVoidStatusValue = new System.Windows.Forms.Label();
        lblVoidReasonCaption = new System.Windows.Forms.Label(); lblVoidReasonValue = new System.Windows.Forms.Label();
        lblVoidedAtCaption = new System.Windows.Forms.Label(); lblVoidedAtValue = new System.Windows.Forms.Label();
        historyTabs = new System.Windows.Forms.TabControl();
        tabJobReceipts = new System.Windows.Forms.TabPage();
        tabRefundHistory = new System.Windows.Forms.TabPage();
        refundsGrid = new System.Windows.Forms.DataGridView();
        jobPaymentsGrid = new System.Windows.Forms.DataGridView();

        footerPanel = new System.Windows.Forms.Panel();
        footerDivider = new System.Windows.Forms.Panel();
        btnViewJobOrder = new System.Windows.Forms.Button();
        btnViewReceipt = new System.Windows.Forms.Button();
        btnVoidPayment = new System.Windows.Forms.Button();
        btnRefresh = new System.Windows.Forms.Button();
        btnClose = new System.Windows.Forms.Button();

        headerPanel.SuspendLayout();
        bannerPanel.SuspendLayout();
        contentScrollPanel.SuspendLayout();
        mainCardsLayout.SuspendLayout();
        grpPaymentSummary.SuspendLayout();
        paymentSummaryGrid.SuspendLayout();
        grpRelatedTransaction.SuspendLayout();
        relatedGrid.SuspendLayout();
        grpHistoryCorrections.SuspendLayout();
        correctionsTopGrid.SuspendLayout();
        historyTabs.SuspendLayout();
        tabJobReceipts.SuspendLayout();
        tabRefundHistory.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)refundsGrid).BeginInit();
        ((System.ComponentModel.ISupportInitialize)jobPaymentsGrid).BeginInit();
        footerPanel.SuspendLayout();
        SuspendLayout();

        // headerPanel
        headerPanel.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
        headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
        headerPanel.Height = 76;
        headerPanel.Padding = new System.Windows.Forms.Padding(24, 14, 24, 12);

        lblTitle.AutoSize = true;
        lblTitle.Font = new System.Drawing.Font("Segoe UI Semibold", 15F, System.Drawing.FontStyle.Bold);
        lblTitle.ForeColor = System.Drawing.Color.White;
        lblTitle.Location = new System.Drawing.Point(24, 14);
        lblTitle.Name = "lblTitle";
        lblTitle.Text = "Payment Receipt Details";

        lblSubtitle.AutoSize = true;
        lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9.5F);
        lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(203, 213, 225);
        lblSubtitle.Location = new System.Drawing.Point(25, 44);
        lblSubtitle.Name = "lblSubtitle";
        lblSubtitle.Text = "Loading payment record...";

        lblPaymentState.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        lblPaymentState.AutoSize = true;
        lblPaymentState.Font = new System.Drawing.Font("Segoe UI Semibold", 11F, System.Drawing.FontStyle.Bold);
        lblPaymentState.ForeColor = System.Drawing.Color.FromArgb(134, 239, 172);
        lblPaymentState.Location = new System.Drawing.Point(800, 24);
        lblPaymentState.Name = "lblPaymentState";
        lblPaymentState.Text = "Valid";

        headerPanel.Controls.Add(lblTitle);
        headerPanel.Controls.Add(lblSubtitle);
        headerPanel.Controls.Add(lblPaymentState);

        // bannerPanel
        bannerPanel.BackColor = System.Drawing.Color.FromArgb(254, 243, 199);
        bannerPanel.Dock = System.Windows.Forms.DockStyle.Top;
        bannerPanel.Height = 38;
        bannerPanel.Padding = new System.Windows.Forms.Padding(24, 6, 24, 6);
        bannerPanel.Visible = false;
        lblBanner.Dock = System.Windows.Forms.DockStyle.Fill;
        lblBanner.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
        lblBanner.ForeColor = System.Drawing.Color.FromArgb(146, 64, 14);
        lblBanner.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
        bannerPanel.Controls.Add(lblBanner);

        // contentScrollPanel
        contentScrollPanel.AutoScroll = true;
        contentScrollPanel.BackColor = System.Drawing.Color.FromArgb(248, 250, 252);
        contentScrollPanel.Dock = System.Windows.Forms.DockStyle.Fill;
        contentScrollPanel.Padding = new System.Windows.Forms.Padding(18, 12, 18, 12);
        contentScrollPanel.Controls.Add(mainCardsLayout);

        mainCardsLayout.ColumnCount = 2;
        mainCardsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 48F));
        mainCardsLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 52F));
        mainCardsLayout.Dock = System.Windows.Forms.DockStyle.Top;
        mainCardsLayout.AutoSize = true;
        mainCardsLayout.RowCount = 2;
        mainCardsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        mainCardsLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 300F));
        mainCardsLayout.Controls.Add(grpPaymentSummary, 0, 0);
        mainCardsLayout.Controls.Add(grpRelatedTransaction, 1, 0);
        mainCardsLayout.Controls.Add(grpHistoryCorrections, 0, 1);
        mainCardsLayout.SetColumnSpan(grpHistoryCorrections, 2);

        // A. Payment Summary
        grpPaymentSummary.AutoSize = true;
        grpPaymentSummary.BackColor = System.Drawing.Color.White;
        grpPaymentSummary.Dock = System.Windows.Forms.DockStyle.Fill;
        grpPaymentSummary.Font = new System.Drawing.Font("Segoe UI Semibold", 9.5F, System.Drawing.FontStyle.Bold);
        grpPaymentSummary.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
        grpPaymentSummary.Margin = new System.Windows.Forms.Padding(0, 0, 10, 12);
        grpPaymentSummary.Padding = new System.Windows.Forms.Padding(12);
        grpPaymentSummary.Text = "A. Payment Summary";
        grpPaymentSummary.Controls.Add(paymentSummaryGrid);

        paymentSummaryGrid.ColumnCount = 2;
        paymentSummaryGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 145F));
        paymentSummaryGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        paymentSummaryGrid.Dock = System.Windows.Forms.DockStyle.Fill;
        paymentSummaryGrid.AutoSize = true;
        paymentSummaryGrid.RowCount = 10;
        for (int i = 0; i < 10; i++)
            paymentSummaryGrid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        ConfigureGridRow(paymentSummaryGrid, 0, lblReceiptCaption, lblReceiptValue, "Receipt #");
        ConfigureGridRow(paymentSummaryGrid, 1, lblStatusCaption, lblStatusValue, "Status");
        ConfigureGridRow(paymentSummaryGrid, 2, lblAmountCaption, lblAmountValue, "Amount Paid");
        ConfigureGridRow(paymentSummaryGrid, 3, lblTypeCaption, lblTypeValue, "Payment Type");
        ConfigureGridRow(paymentSummaryGrid, 4, lblPurposeCaption, lblPurposeValue, "Payment Purpose");
        ConfigureGridRow(paymentSummaryGrid, 5, lblPayerCaption, lblPayerValue, "Payer Type");
        ConfigureGridRow(paymentSummaryGrid, 6, lblMethodCaption, lblMethodValue, "Method");
        ConfigureGridRow(paymentSummaryGrid, 7, lblCreditAllowedCaption, lblCreditAllowedValue, "Credit Policy");
        ConfigureGridRow(paymentSummaryGrid, 8, lblPaymentDateCaption, lblPaymentDateValue, "Payment Date");
        ConfigureGridRow(paymentSummaryGrid, 9, lblBranchCaption, lblBranchValue, "Branch");

        // B. Related Transaction
        grpRelatedTransaction.AutoSize = true;
        grpRelatedTransaction.BackColor = System.Drawing.Color.White;
        grpRelatedTransaction.Dock = System.Windows.Forms.DockStyle.Fill;
        grpRelatedTransaction.Font = new System.Drawing.Font("Segoe UI Semibold", 9.5F, System.Drawing.FontStyle.Bold);
        grpRelatedTransaction.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
        grpRelatedTransaction.Margin = new System.Windows.Forms.Padding(10, 0, 0, 12);
        grpRelatedTransaction.Padding = new System.Windows.Forms.Padding(12);
        grpRelatedTransaction.Text = "B. Related Job Order && Settlement";
        grpRelatedTransaction.Controls.Add(relatedGrid);

        relatedGrid.ColumnCount = 2;
        relatedGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 160F));
        relatedGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
        relatedGrid.Dock = System.Windows.Forms.DockStyle.Fill;
        relatedGrid.AutoSize = true;
        relatedGrid.RowCount = 14;
        for (int i = 0; i < 14; i++)
            relatedGrid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        ConfigureGridRow(relatedGrid, 0, lblCustomerCaption, lblCustomerValue, "Customer");
        ConfigureGridRow(relatedGrid, 1, lblJobOrderCaption, lblJobOrderValue, "Job Order #");
        ConfigureGridRow(relatedGrid, 2, lblJobStatusCaption, lblJobStatusValue, "Job Status");
        ConfigureGridRow(relatedGrid, 3, lblEstimateRefCaption, lblEstimateRefValue, "Estimate #");
        ConfigureGridRow(relatedGrid, 4, lblVehicleCaption, lblVehicleValue, "Vehicle");
        ConfigureGridRow(relatedGrid, 5, lblEstCostCaption, lblEstCostValue, "Approved Estimate");
        ConfigureGridRow(relatedGrid, 6, lblReqDepositCaption, lblReqDepositValue, "Required 50% Deposit");
        ConfigureGridRow(relatedGrid, 7, lblGrossValidCaption, lblGrossValidValue, "Total Valid Paid");
        ConfigureGridRow(relatedGrid, 8, lblRefundedCaption, lblRefundedValue, "Refunds Issued");
        ConfigureGridRow(relatedGrid, 9, lblNetPaidCaption, lblNetPaidValue, "Net Collections");
        ConfigureGridRow(relatedGrid, 10, lblRemDepositCaption, lblRemDepositValue, "Remaining Deposit");
        ConfigureGridRow(relatedGrid, 11, lblCollectibleCaption, lblCollectibleValue, "Collectible Balance");
        ConfigureGridRow(relatedGrid, 12, lblDepositStatusCaption, lblDepositStatusValue, "Deposit Status");
        ConfigureGridRow(relatedGrid, 13, lblSettlementCaption, lblSettlementValue, "Overall Settlement");

        // C. Payment History & Corrections
        grpHistoryCorrections.BackColor = System.Drawing.Color.White;
        grpHistoryCorrections.Dock = System.Windows.Forms.DockStyle.Fill;
        grpHistoryCorrections.Font = new System.Drawing.Font("Segoe UI Semibold", 9.5F, System.Drawing.FontStyle.Bold);
        grpHistoryCorrections.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
        grpHistoryCorrections.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
        grpHistoryCorrections.Padding = new System.Windows.Forms.Padding(12);
        grpHistoryCorrections.Text = "C. Payment History && Corrections";
        grpHistoryCorrections.Controls.Add(historyTabs);
        grpHistoryCorrections.Controls.Add(correctionsTopGrid);

        correctionsTopGrid.ColumnCount = 4;
        correctionsTopGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 115F));
        correctionsTopGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
        correctionsTopGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 115F));
        correctionsTopGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
        correctionsTopGrid.Dock = System.Windows.Forms.DockStyle.Top;
        correctionsTopGrid.AutoSize = true;
        correctionsTopGrid.RowCount = 2;
        correctionsTopGrid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
        correctionsTopGrid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));

        ConfigureFourColCell(correctionsTopGrid, 0, 0, lblRecordedByCaption, lblRecordedByValue, "Recorded By");
        ConfigureFourColCell(correctionsTopGrid, 0, 2, lblVoidStatusCaption, lblVoidStatusValue, "Void Status");
        ConfigureFourColCell(correctionsTopGrid, 1, 0, lblVoidReasonCaption, lblVoidReasonValue, "Void Reason");
        ConfigureFourColCell(correctionsTopGrid, 1, 2, lblVoidedAtCaption, lblVoidedAtValue, "Voided At");

        historyTabs.Dock = System.Windows.Forms.DockStyle.Fill;
        historyTabs.Font = new System.Drawing.Font("Segoe UI", 9F);
        historyTabs.Name = "historyTabs";
        historyTabs.Controls.Add(tabJobReceipts);
        historyTabs.Controls.Add(tabRefundHistory);

        tabJobReceipts.BackColor = System.Drawing.Color.White;
        tabJobReceipts.Name = "tabJobReceipts";
        tabJobReceipts.Padding = new System.Windows.Forms.Padding(4);
        tabJobReceipts.Text = "All Payment Receipts on Related Job";
        tabJobReceipts.Controls.Add(jobPaymentsGrid);

        tabRefundHistory.BackColor = System.Drawing.Color.White;
        tabRefundHistory.Name = "tabRefundHistory";
        tabRefundHistory.Padding = new System.Windows.Forms.Padding(4);
        tabRefundHistory.Text = "Refund History on Related Job";
        tabRefundHistory.Controls.Add(refundsGrid);

        jobPaymentsGrid.AllowUserToAddRows = false;
        jobPaymentsGrid.AllowUserToDeleteRows = false;
        jobPaymentsGrid.AllowUserToResizeColumns = true;
        jobPaymentsGrid.Dock = System.Windows.Forms.DockStyle.Fill;
        jobPaymentsGrid.MultiSelect = false;
        jobPaymentsGrid.ReadOnly = true;
        jobPaymentsGrid.RowHeadersVisible = false;
        jobPaymentsGrid.ScrollBars = System.Windows.Forms.ScrollBars.Both;
        jobPaymentsGrid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;

        refundsGrid.AllowUserToAddRows = false;
        refundsGrid.AllowUserToDeleteRows = false;
        refundsGrid.AllowUserToResizeColumns = true;
        refundsGrid.Dock = System.Windows.Forms.DockStyle.Fill;
        refundsGrid.MultiSelect = false;
        refundsGrid.ReadOnly = true;
        refundsGrid.RowHeadersVisible = false;
        refundsGrid.ScrollBars = System.Windows.Forms.ScrollBars.Both;
        refundsGrid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;

        // footerPanel
        footerPanel.BackColor = System.Drawing.Color.White;
        footerPanel.Dock = System.Windows.Forms.DockStyle.Bottom;
        footerPanel.Height = 56;

        footerDivider.BackColor = System.Drawing.Color.FromArgb(226, 232, 240);
        footerDivider.Dock = System.Windows.Forms.DockStyle.Top;
        footerDivider.Height = 1;

        btnViewJobOrder.Location = new System.Drawing.Point(24, 12);
        btnViewJobOrder.Name = "btnViewJobOrder";
        btnViewJobOrder.Size = new System.Drawing.Size(140, 34);
        btnViewJobOrder.Text = "View Job Order";

        btnViewReceipt.Location = new System.Drawing.Point(172, 12);
        btnViewReceipt.Name = "btnViewReceipt";
        btnViewReceipt.Size = new System.Drawing.Size(124, 34);
        btnViewReceipt.Text = "View Receipt";

        btnVoidPayment.Location = new System.Drawing.Point(304, 12);
        btnVoidPayment.Name = "btnVoidPayment";
        btnVoidPayment.Size = new System.Drawing.Size(124, 34);
        btnVoidPayment.Text = "Void Payment";

        btnRefresh.Location = new System.Drawing.Point(436, 12);
        btnRefresh.Name = "btnRefresh";
        btnRefresh.Size = new System.Drawing.Size(90, 34);
        btnRefresh.Text = "Refresh";

        btnClose.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
        btnClose.DialogResult = System.Windows.Forms.DialogResult.OK;
        btnClose.Location = new System.Drawing.Point(940, 12);
        btnClose.Name = "btnClose";
        btnClose.Size = new System.Drawing.Size(96, 34);
        btnClose.Text = "Close";

        footerPanel.Controls.Add(btnViewJobOrder);
        footerPanel.Controls.Add(btnViewReceipt);
        footerPanel.Controls.Add(btnVoidPayment);
        footerPanel.Controls.Add(btnRefresh);
        footerPanel.Controls.Add(btnClose);
        footerPanel.Controls.Add(footerDivider);

        // Form
        AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        BackColor = System.Drawing.Color.White;
        ClientSize = new System.Drawing.Size(1060, 780);
        Controls.Add(contentScrollPanel);
        Controls.Add(bannerPanel);
        Controls.Add(headerPanel);
        Controls.Add(footerPanel);
        Font = new System.Drawing.Font("Segoe UI", 9F);
        MinimumSize = new System.Drawing.Size(920, 620);
        Name = "PaymentDetailsDialogForm";
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        Text = "RevCare Auto Hub CRM — Payment Details";

        headerPanel.ResumeLayout(false);
        headerPanel.PerformLayout();
        bannerPanel.ResumeLayout(false);
        contentScrollPanel.ResumeLayout(false);
        contentScrollPanel.PerformLayout();
        mainCardsLayout.ResumeLayout(false);
        mainCardsLayout.PerformLayout();
        grpPaymentSummary.ResumeLayout(false);
        grpPaymentSummary.PerformLayout();
        paymentSummaryGrid.ResumeLayout(false);
        paymentSummaryGrid.PerformLayout();
        grpRelatedTransaction.ResumeLayout(false);
        grpRelatedTransaction.PerformLayout();
        relatedGrid.ResumeLayout(false);
        relatedGrid.PerformLayout();
        grpHistoryCorrections.ResumeLayout(false);
        grpHistoryCorrections.PerformLayout();
        correctionsTopGrid.ResumeLayout(false);
        correctionsTopGrid.PerformLayout();
        historyTabs.ResumeLayout(false);
        tabJobReceipts.ResumeLayout(false);
        tabRefundHistory.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)refundsGrid).EndInit();
        ((System.ComponentModel.ISupportInitialize)jobPaymentsGrid).EndInit();
        footerPanel.ResumeLayout(false);
        ResumeLayout(false);
    }

    private static void ConfigureGridRow(System.Windows.Forms.TableLayoutPanel panel, int row, System.Windows.Forms.Label cap, System.Windows.Forms.Label val, string captionText)
    {
        cap.AutoSize = true;
        cap.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
        cap.Font = new System.Drawing.Font("Segoe UI", 9F);
        cap.Margin = new System.Windows.Forms.Padding(0, 3, 8, 3);
        cap.Text = captionText;

        val.AutoSize = true;
        val.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
        val.Font = new System.Drawing.Font("Segoe UI Semibold", 9.25F, System.Drawing.FontStyle.Bold);
        val.Margin = new System.Windows.Forms.Padding(0, 3, 0, 3);

        panel.Controls.Add(cap, 0, row);
        panel.Controls.Add(val, 1, row);
    }

    private static void ConfigureFourColCell(System.Windows.Forms.TableLayoutPanel panel, int row, int startCol, System.Windows.Forms.Label cap, System.Windows.Forms.Label val, string captionText)
    {
        cap.AutoSize = true;
        cap.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
        cap.Font = new System.Drawing.Font("Segoe UI", 9F);
        cap.Margin = new System.Windows.Forms.Padding(0, 3, 8, 3);
        cap.Text = captionText;

        val.AutoSize = true;
        val.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
        val.Font = new System.Drawing.Font("Segoe UI Semibold", 9F, System.Drawing.FontStyle.Bold);
        val.Margin = new System.Windows.Forms.Padding(0, 3, 12, 3);

        panel.Controls.Add(cap, startCol, row);
        panel.Controls.Add(val, startCol + 1, row);
    }

    private System.Windows.Forms.ToolTip toolTip;
    private System.Windows.Forms.Panel headerPanel;
    private System.Windows.Forms.Label lblTitle;
    private System.Windows.Forms.Label lblSubtitle;
    private System.Windows.Forms.Label lblPaymentState;
    private System.Windows.Forms.Panel bannerPanel;
    private System.Windows.Forms.Label lblBanner;
    private System.Windows.Forms.Panel contentScrollPanel;
    private System.Windows.Forms.TableLayoutPanel mainCardsLayout;
    private System.Windows.Forms.GroupBox grpPaymentSummary;
    private System.Windows.Forms.TableLayoutPanel paymentSummaryGrid;
    private System.Windows.Forms.Label lblReceiptCaption, lblReceiptValue;
    private System.Windows.Forms.Label lblStatusCaption, lblStatusValue;
    private System.Windows.Forms.Label lblAmountCaption, lblAmountValue;
    private System.Windows.Forms.Label lblTypeCaption, lblTypeValue;
    private System.Windows.Forms.Label lblPurposeCaption, lblPurposeValue;
    private System.Windows.Forms.Label lblPayerCaption, lblPayerValue;
    private System.Windows.Forms.Label lblMethodCaption, lblMethodValue;
    private System.Windows.Forms.Label lblCreditAllowedCaption, lblCreditAllowedValue;
    private System.Windows.Forms.Label lblPaymentDateCaption, lblPaymentDateValue;
    private System.Windows.Forms.Label lblBranchCaption, lblBranchValue;
    private System.Windows.Forms.GroupBox grpRelatedTransaction;
    private System.Windows.Forms.TableLayoutPanel relatedGrid;
    private System.Windows.Forms.Label lblCustomerCaption, lblCustomerValue;
    private System.Windows.Forms.Label lblJobOrderCaption, lblJobOrderValue;
    private System.Windows.Forms.Label lblJobStatusCaption, lblJobStatusValue;
    private System.Windows.Forms.Label lblEstimateRefCaption, lblEstimateRefValue;
    private System.Windows.Forms.Label lblVehicleCaption, lblVehicleValue;
    private System.Windows.Forms.Label lblEstCostCaption, lblEstCostValue;
    private System.Windows.Forms.Label lblReqDepositCaption, lblReqDepositValue;
    private System.Windows.Forms.Label lblGrossValidCaption, lblGrossValidValue;
    private System.Windows.Forms.Label lblRefundedCaption, lblRefundedValue;
    private System.Windows.Forms.Label lblNetPaidCaption, lblNetPaidValue;
    private System.Windows.Forms.Label lblRemDepositCaption, lblRemDepositValue;
    private System.Windows.Forms.Label lblCollectibleCaption, lblCollectibleValue;
    private System.Windows.Forms.Label lblDepositStatusCaption, lblDepositStatusValue;
    private System.Windows.Forms.Label lblSettlementCaption, lblSettlementValue;
    private System.Windows.Forms.GroupBox grpHistoryCorrections;
    private System.Windows.Forms.TableLayoutPanel correctionsTopGrid;
    private System.Windows.Forms.Label lblRecordedByCaption, lblRecordedByValue;
    private System.Windows.Forms.Label lblVoidStatusCaption, lblVoidStatusValue;
    private System.Windows.Forms.Label lblVoidReasonCaption, lblVoidReasonValue;
    private System.Windows.Forms.Label lblVoidedAtCaption, lblVoidedAtValue;
    private System.Windows.Forms.TabControl historyTabs;
    private System.Windows.Forms.TabPage tabJobReceipts, tabRefundHistory;
    private System.Windows.Forms.DataGridView refundsGrid, jobPaymentsGrid;
    private System.Windows.Forms.Panel footerPanel;
    private System.Windows.Forms.Panel footerDivider;
    private System.Windows.Forms.Button btnViewJobOrder;
    private System.Windows.Forms.Button btnViewReceipt;
    private System.Windows.Forms.Button btnVoidPayment;
    private System.Windows.Forms.Button btnRefresh;
    private System.Windows.Forms.Button btnClose;
}
