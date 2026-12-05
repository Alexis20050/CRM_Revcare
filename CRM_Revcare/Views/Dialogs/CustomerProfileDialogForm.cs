#nullable enable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Text.Json.Nodes;
using crm.domain.entities;
using CRM.infrastructure.data;
using CRM.infrastructure.services;
using Microsoft.EntityFrameworkCore;

namespace CRM_Revcare_
{
    public sealed class CustomerProfileDialogForm : Form
    {
        private readonly int customerId;
        private readonly Func<MasterCrmDbContext>? factory;
        private readonly TenantApiClient? api;

        private Label lblName = null!;
        private Label lblRef = null!;
        private Label lblContact = null!;
        private Label lblEmail = null!;
        private Label lblStatus = null!;
        private Label lblSince = null!;
        private Label lblFinancialSummary = null!;

        private TabControl tabs = null!;
        private DataGridView gridVehicles = null!;
        private DataGridView gridJobs = null!;
        private DataGridView gridPayments = null!;
        private DataGridView gridInquiries = null!;
        private DataGridView gridFeedbackComplaints = null!;

        public CustomerProfileDialogForm(int customerId, Func<MasterCrmDbContext> factory)
        {
            this.customerId = customerId;
            this.factory = factory ?? throw new ArgumentNullException(nameof(factory));

            InitializeUi();
            LoadProfileData();
        }

        internal CustomerProfileDialogForm(int customerId, TenantApiClient api)
        {
            this.customerId = customerId;
            this.api = api ?? throw new ArgumentNullException(nameof(api));

            InitializeUi();
            Shown += async (_, _) => await LoadProfileFromApiAsync();
        }

        private void InitializeUi()
        {
            Text = $"Customer 360 Profile & History — {RecordReference.Customer(customerId)}";
            Size = new Size(1080, 680);
            MinimumSize = new Size(920, 580);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = RevCareTheme.ContentBg;
            Font = new Font("Segoe UI", 9.5F);

            var headerCard = new Panel
            {
                Dock = DockStyle.Top,
                Height = 128,
                BackColor = RevCareTheme.AppBg,
                Padding = new Padding(20, 12, 20, 12)
            };
            var headerBorder = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = RevCareTheme.Border
            };

            lblRef = new Label
            {
                Location = new Point(20, 12),
                AutoSize = true,
                UseMnemonic = false,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = RevCareTheme.TextSecondary
            };

            lblName = new Label
            {
                Location = new Point(20, 32),
                AutoSize = true,
                UseMnemonic = false,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = RevCareTheme.TextPrimary
            };

            lblStatus = new Label
            {
                Location = new Point(360, 36),
                AutoSize = true,
                UseMnemonic = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Padding = new Padding(8, 3, 8, 3),
                BackColor = RevCareTheme.SuccessBg,
                ForeColor = RevCareTheme.Success
            };

            lblContact = new Label
            {
                Location = new Point(20, 68),
                AutoSize = true,
                UseMnemonic = false,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = RevCareTheme.TextPrimary
            };

            lblEmail = new Label
            {
                Location = new Point(310, 68),
                AutoSize = true,
                UseMnemonic = false,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = RevCareTheme.TextPrimary
            };

            lblSince = new Label
            {
                Location = new Point(620, 68),
                AutoSize = true,
                UseMnemonic = false,
                Font = new Font("Segoe UI", 9F),
                ForeColor = RevCareTheme.TextSecondary
            };

            lblFinancialSummary = new Label
            {
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Location = new Point(20, 98),
                Size = new Size(1040, 22),
                AutoEllipsis = true,
                UseMnemonic = false,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = RevCareTheme.TextPrimary
            };

            headerCard.Controls.AddRange(new Control[] { lblRef, lblName, lblStatus, lblContact, lblEmail, lblSince, lblFinancialSummary, headerBorder });

            var bottomBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                BackColor = RevCareTheme.AppBg,
                Padding = new Padding(16, 8, 16, 8)
            };
            var bottomBorder = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = RevCareTheme.Border
            };
            var btnClose = new Button
            {
                Text = "Close",
                DialogResult = DialogResult.OK,
                Dock = DockStyle.Right,
                Width = 96
            };
            RevCareTheme.StyleSecondaryButton(btnClose);
            bottomBar.Controls.Add(btnClose);
            bottomBar.Controls.Add(bottomBorder);
            AcceptButton = btnClose;
            CancelButton = btnClose;

            tabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Padding = new Point(14, 6),
                Font = new Font("Segoe UI", 9.5F)
            };

            // Tab 1: Job Orders
            var tabJobs = CreateTabPage("Job Orders");
            gridJobs = CreateReadOnlyGrid();
            AddGridColumn(gridJobs, "JobOrderId", "Job Order #", 88F, 82);
            AddGridColumn(gridJobs, "EstimateNumber", "Estimate #", 90F, 82);
            AddGridColumn(gridJobs, "Vehicle", "Vehicle", 155F, 95);
            AddGridColumn(gridJobs, "Status", "Status", 95F, 85);
            AddGridColumn(gridJobs, "TotalEstimatedCost", "Total Cost", 95F, 85, DataGridViewContentAlignment.MiddleRight);
            AddGridColumn(gridJobs, "TotalPaid", "Paid", 95F, 85, DataGridViewContentAlignment.MiddleRight);
            AddGridColumn(gridJobs, "OutstandingBalance", "Balance", 95F, 85, DataGridViewContentAlignment.MiddleRight);
            AddGridColumn(gridJobs, "StartedAt", "Started", 130F, 95);
            gridJobs.CellFormatting += FormatJobGridCell;
            tabJobs.Controls.Add(gridJobs);

            // Tab 2: Payments & Refunds
            var tabPayments = CreateTabPage("Payments & Refunds");
            gridPayments = CreateReadOnlyGrid();
            AddGridColumn(gridPayments, "Type", "Transaction", 88F, 80);
            AddGridColumn(gridPayments, "Reference", "Reference #", 96F, 85);
            AddGridColumn(gridPayments, "JobOrderId", "Job Order #", 90F, 82);
            AddGridColumn(gridPayments, "Amount", "Amount", 92F, 82, DataGridViewContentAlignment.MiddleRight);
            AddGridColumn(gridPayments, "Method", "Method", 90F, 78);
            AddGridColumn(gridPayments, "Date", "Date", 125F, 95);
            AddGridColumn(gridPayments, "Status", "Status", 88F, 78);
            AddGridColumn(gridPayments, "Reason", "Notes / Reason", 180F, 100);
            gridPayments.CellFormatting += FormatStatusCell;
            tabPayments.Controls.Add(gridPayments);

            // Tab 3: Registered Vehicles
            var tabVehicles = CreateTabPage("Vehicles");
            gridVehicles = CreateReadOnlyGrid();
            AddGridColumn(gridVehicles, "VehicleId", "Vehicle Ref", 92F, 82);
            AddGridColumn(gridVehicles, "PlateNumber", "Plate Number", 110F, 90);
            AddGridColumn(gridVehicles, "Make", "Make", 110F, 85);
            AddGridColumn(gridVehicles, "Model", "Model", 120F, 85);
            AddGridColumn(gridVehicles, "Year", "Year", 72F, 65, DataGridViewContentAlignment.MiddleCenter);
            AddGridColumn(gridVehicles, "Color", "Color", 88F, 75);
            AddGridColumn(gridVehicles, "Vin", "VIN / Chassis", 150F, 95);
            gridVehicles.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
                if (gridVehicles.Columns[e.ColumnIndex].Name == "VehicleId" && e.Value is int vid)
                {
                    e.Value = RecordReference.Vehicle(vid);
                    e.FormattingApplied = true;
                }
            };
            tabVehicles.Controls.Add(gridVehicles);

            // Tab 4: Inquiries & Follow-ups
            var tabInquiries = CreateTabPage("Inquiries & Follow-ups");
            gridInquiries = CreateReadOnlyGrid();
            AddGridColumn(gridInquiries, "RecordType", "Type", 88F, 78);
            AddGridColumn(gridInquiries, "Reference", "Reference #", 96F, 85);
            AddGridColumn(gridInquiries, "ScheduledOrDate", "Date", 128F, 95);
            AddGridColumn(gridInquiries, "Status", "Status", 92F, 80);
            AddGridColumn(gridInquiries, "Details", "Channel / Details", 220F, 100);
            AddGridColumn(gridInquiries, "LinkedJob", "Linked Job", 92F, 82);
            gridInquiries.CellFormatting += FormatStatusCell;
            tabInquiries.Controls.Add(gridInquiries);

            // Tab 5: Feedback & Complaints
            var tabFeedback = CreateTabPage("Feedback & Complaints");
            gridFeedbackComplaints = CreateReadOnlyGrid();
            AddGridColumn(gridFeedbackComplaints, "Category", "Category", 88F, 78);
            AddGridColumn(gridFeedbackComplaints, "Reference", "Reference #", 96F, 85);
            AddGridColumn(gridFeedbackComplaints, "RatingOrType", "Rating / Type", 118F, 90);
            AddGridColumn(gridFeedbackComplaints, "Status", "Status", 88F, 78);
            AddGridColumn(gridFeedbackComplaints, "Date", "Date", 125F, 95);
            AddGridColumn(gridFeedbackComplaints, "Remarks", "Customer Remarks / Resolution", 220F, 100);
            gridFeedbackComplaints.CellFormatting += FormatStatusCell;
            tabFeedback.Controls.Add(gridFeedbackComplaints);

            tabs.TabPages.AddRange(new[] { tabJobs, tabPayments, tabVehicles, tabInquiries, tabFeedback });

            Controls.Add(tabs);
            Controls.Add(bottomBar);
            Controls.Add(headerCard);
        }

        private static TabPage CreateTabPage(string title) => new()
        {
            Text = title,
            BackColor = RevCareTheme.ContentBg,
            Padding = new Padding(8)
        };

        private static void AddGridColumn(
            DataGridView grid,
            string propertyName,
            string headerText,
            float fillWeight,
            int minWidth,
            DataGridViewContentAlignment alignment = DataGridViewContentAlignment.MiddleLeft)
        {
            var col = new DataGridViewTextBoxColumn
            {
                Name = propertyName,
                DataPropertyName = propertyName,
                HeaderText = headerText,
                FillWeight = fillWeight,
                MinimumWidth = minWidth,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = alignment },
                HeaderCell = new DataGridViewColumnHeaderCell
                {
                    Value = headerText,
                    Style = new DataGridViewCellStyle
                    {
                        Alignment = alignment == DataGridViewContentAlignment.MiddleRight
                            ? DataGridViewContentAlignment.MiddleRight
                            : (alignment == DataGridViewContentAlignment.MiddleCenter
                                ? DataGridViewContentAlignment.MiddleCenter
                                : DataGridViewContentAlignment.MiddleLeft)
                    }
                }
            };
            grid.Columns.Add(col);
        }

        private DataGridView CreateReadOnlyGrid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = false
            };
            RevCareTheme.StyleEnterpriseGrid(g);
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            GridRowNumbering.Enable(g);
            g.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex >= 0) ShowRowDetails(g, e.RowIndex);
            };
            return g;
        }

        private void ShowRowDetails(DataGridView grid, int rowIndex)
        {
            var row = grid.Rows[rowIndex];
            var items = new List<(string, string)>();
            foreach (DataGridViewColumn col in grid.Columns)
            {
                if (col.Name == GridRowNumbering.RowNumberColumnName || !col.Visible) continue;
                string val = row.Cells[col.Index].FormattedValue?.ToString()
                    ?? row.Cells[col.Index].Value?.ToString()
                    ?? "";
                items.Add((col.HeaderText, val));
            }
            using var dlg = new TenantRecordDetailsDialogForm();
            dlg.BindDetails($"{lblRef.Text} — Record Details", lblName.Text, items);
            dlg.ShowDialog(this);
        }

        private static void FormatJobGridCell(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || sender is not DataGridView grid) return;
            string col = grid.Columns[e.ColumnIndex].Name;
            if (col == "JobOrderId" && e.Value is int jid)
            {
                e.Value = RecordReference.JobOrder(jid);
                e.FormattingApplied = true;
            }
            else if (col is "TotalEstimatedCost" or "TotalPaid" or "OutstandingBalance" && e.Value is decimal val)
            {
                e.Value = $"₱{val:N2}";
                e.FormattingApplied = true;
            }
            else if (col == "StartedAt" && e.Value is DateTime dt)
            {
                e.Value = dt > new DateTime(1900, 1, 1)
                    ? dt.ToLocalTime().ToString("d MMM yyyy, h:mm tt")
                    : "Not started";
                e.FormattingApplied = true;
            }
            else if (col == "Status")
            {
                FormatStatusCell(sender, e);
            }
        }

        private static void FormatStatusCell(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || sender is not DataGridView grid) return;
            if (grid.Columns[e.ColumnIndex].Name != "Status") return;

            string status = (e.Value?.ToString() ?? "").Trim();
            if (status.Length == 0) return;

            e.CellStyle ??= new DataGridViewCellStyle();
            if (status is "Completed" or "Released" or "Valid" or "Refunded" or "Resolved" or "Closed" or "Submitted" or "Converted")
            {
                e.CellStyle.ForeColor = RevCareTheme.Success;
                e.CellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            }
            else if (status is "In Progress" or "In Queue" or "Pending" or "Open" or "Pending Review" or "Responded")
            {
                e.CellStyle.ForeColor = RevCareTheme.Warning;
                e.CellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            }
            else if (status is "Voided" or "Cancelled" or "Escalated")
            {
                e.CellStyle.ForeColor = RevCareTheme.Danger;
                e.CellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            }
        }

        private void BindCustomerHeader(string fullName, string contactNumber, string email, bool isActive, string registeredDisplay, string inactiveLabel)
        {
            lblRef.Text = RecordReference.Customer(customerId);
            lblName.Text = fullName;
            string classification = ContactNumberHelper.Classify(contactNumber);
            lblContact.Text = $"{contactNumber} [{classification}]";
            lblEmail.Text = string.IsNullOrWhiteSpace(email) ? "No Email" : email;
            lblSince.Text = $"Registered: {registeredDisplay}";

            if (isActive)
            {
                lblStatus.Text = "Active Customer";
                lblStatus.BackColor = RevCareTheme.SuccessBg;
                lblStatus.ForeColor = RevCareTheme.Success;
            }
            else
            {
                lblStatus.Text = inactiveLabel;
                lblStatus.BackColor = RevCareTheme.DangerBg;
                lblStatus.ForeColor = RevCareTheme.Danger;
            }

            lblStatus.Left = Math.Max(280, lblName.Right + 16);
            lblEmail.Left = Math.Max(290, lblContact.Right + 24);
            lblSince.Left = Math.Max(560, lblEmail.Right + 24);
        }

        private static void ClearInitialGridSelection(params DataGridView[] grids)
        {
            foreach (var g in grids)
            {
                g.ClearSelection();
                g.CurrentCell = null;
            }
        }

        private async System.Threading.Tasks.Task LoadProfileFromApiAsync()
        {
            if (api == null) return;
            try
            {
                var root = await api.Send("GET", $"crm/customers/{customerId}/profile");
                var cust = root?["customer"];
                if (cust == null)
                {
                    MessageBox.Show(this, "Customer not found.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Close();
                    return;
                }

                string fullName = cust["fullName"]?.ToString() ?? "";
                string contact = cust["contactNumber"]?.ToString() ?? "";
                string email = cust["email"]?.ToString() ?? "";
                bool isActive = cust["isActive"]?.GetValue<bool>() ?? true;
                string createdAt = cust["createdAt"]?.ToString() ?? "";

                BindCustomerHeader(fullName, contact, email, isActive, RevCareTheme.FormatUtcTimestamp(createdAt, "Unknown"), "Archived Customer");

                var vehicles = new List<object>();
                if (root?["vehicles"] is JsonArray vArr)
                {
                    foreach (var v in vArr.OfType<JsonObject>())
                    {
                        vehicles.Add(new
                        {
                            VehicleId = v["vehicleId"]?.GetValue<int>() ?? 0,
                            PlateNumber = v["plateNumber"]?.ToString() ?? "",
                            Make = v["make"]?.ToString() ?? "",
                            Model = v["model"]?.ToString() ?? "",
                            Year = v["year"]?.ToString() ?? "",
                            Color = v["color"]?.ToString() ?? "",
                            Vin = v["vin"]?.ToString() ?? ""
                        });
                    }
                }
                gridVehicles.DataSource = vehicles;

                var jobs = new List<object>();
                if (root?["jobs"] is JsonArray jArr)
                {
                    foreach (var j in jArr.OfType<JsonObject>())
                    {
                        jobs.Add(new
                        {
                            JobOrderId = j["jobOrderId"]?.GetValue<int>() ?? 0,
                            EstimateNumber = j["estimateNumber"]?.ToString() ?? "",
                            Vehicle = j["vehicle"]?.ToString() ?? "",
                            Status = j["status"]?.ToString() ?? "",
                            TotalEstimatedCost = j["totalEstimatedCost"]?.GetValue<decimal>() ?? 0m,
                            TotalPaid = j["totalPaid"]?.GetValue<decimal>() ?? 0m,
                            OutstandingBalance = j["outstandingBalance"]?.GetValue<decimal>() ?? 0m,
                            StartedAt = RevCareTheme.FormatUtcTimestamp(j["startedAt"]?.ToString(), "Not started")
                        });
                    }
                }
                gridJobs.DataSource = jobs;

                var txRows = new List<(string DateKey, object Item)>();
                if (root?["payments"] is JsonArray pArr)
                {
                    foreach (var p in pArr.OfType<JsonObject>())
                    {
                        int pid = p["paymentId"]?.GetValue<int>() ?? 0;
                        int jid = p["jobOrderId"]?.GetValue<int>() ?? 0;
                        decimal amt = p["amountPaid"]?.GetValue<decimal>() ?? 0m;
                        bool isVoided = p["isVoided"]?.GetValue<bool>() ?? false;
                        string created = p["createdAt"]?.ToString() ?? "";
                        string payer = p["payerType"]?.ToString() ?? "Customer";
                        string method = p["paymentMethod"]?.ToString() ?? "";
                        txRows.Add((created, new
                        {
                            Type = "Payment",
                            Reference = RecordReference.Receipt(pid),
                            JobOrderId = RecordReference.JobOrder(jid),
                            Amount = $"₱{amt:N2}",
                            Method = payer == "Insurance" ? $"{method} (Insurance)" : method,
                            Date = RevCareTheme.FormatUtcTimestamp(created),
                            Status = isVoided ? "Voided" : "Valid",
                            Reason = isVoided ? $"Void Reason: {p["voidReason"]}" : (p["paymentType"]?.ToString() ?? "")
                        }));
                    }
                }
                if (root?["refunds"] is JsonArray rArr)
                {
                    foreach (var r in rArr.OfType<JsonObject>())
                    {
                        int rid = r["refundId"]?.GetValue<int>() ?? 0;
                        int jid = r["jobOrderId"]?.GetValue<int>() ?? 0;
                        decimal amt = r["amount"]?.GetValue<decimal>() ?? 0m;
                        string created = r["refundDateUtc"]?.ToString() ?? "";
                        txRows.Add((created, new
                        {
                            Type = "Refund",
                            Reference = RecordReference.Refund(rid),
                            JobOrderId = RecordReference.JobOrder(jid),
                            Amount = $"-₱{amt:N2}",
                            Method = r["refundMethod"]?.ToString() ?? "",
                            Date = RevCareTheme.FormatUtcTimestamp(created),
                            Status = "Refunded",
                            Reason = $"Recipient: {r["recipientName"]} | Reason: {r["reason"]} (Auth: {r["authorizedBy"]})"
                        }));
                    }
                }
                if (root?["insuranceClaims"] is JsonArray insClaimsArr)
                {
                    foreach (var c in insClaimsArr.OfType<JsonObject>())
                    {
                        int jid = c["jobOrderId"]?.GetValue<int>() ?? 0;
                        decimal appCov = c["approvedCoverage"]?.GetValue<decimal>() ?? 0m;
                        decimal insResp = c["insurerResponsibility"]?.GetValue<decimal>() ?? 0m;
                        decimal custResp = c["customerResponsibility"]?.GetValue<decimal>() ?? 0m;
                        decimal received = c["actualReceivedPayments"]?.GetValue<decimal>() ?? 0m;
                        string created = c["createdAtUtc"]?.ToString() ?? "";
                        txRows.Add((created, new
                        {
                            Type = "Insurance Claim",
                            Reference = c["claimReference"]?.ToString() ?? "",
                            JobOrderId = RecordReference.JobOrder(jid),
                            Amount = $"₱{appCov:N2}",
                            Method = c["providerName"]?.ToString() ?? "Insurance",
                            Date = RevCareTheme.FormatUtcTimestamp(created),
                            Status = c["settlementState"]?.ToString() ?? ($"Claim: {c["status"]}"),
                            Reason = $"Insurer: ₱{insResp:N2} | Deductible: ₱{custResp:N2} | Received: ₱{received:N2}"
                        }));
                    }
                }
                gridPayments.DataSource = txRows.OrderByDescending(x => x.DateKey).Select(x => x.Item).ToList();

                var summary = root?["summary"];
                int jobCount = summary?["jobCount"]?.GetValue<int>() ?? jobs.Count;
                decimal totalBilled = summary?["totalBilled"]?.GetValue<decimal>() ?? 0m;
                decimal totalPaidSum = summary?["totalPaid"]?.GetValue<decimal>() ?? 0m;
                decimal totalRefunded = summary?["totalRefunded"]?.GetValue<decimal>() ?? 0m;
                decimal netPaid = summary?["netPaid"]?.GetValue<decimal>() ?? 0m;
                decimal outstanding = summary?["outstanding"]?.GetValue<decimal>() ?? 0m;
                lblFinancialSummary.Text = $"Lifetime Activity:  {jobCount} Jobs  |  Total Billed: ₱{totalBilled:N2}  |  Paid: ₱{totalPaidSum:N2}  |  Refunded: ₱{totalRefunded:N2}  |  Net Collections: ₱{netPaid:N2}  |  Open Balance: ₱{outstanding:N2}";

                var inqs = new List<object>();
                if (root?["inquiries"] is JsonArray iArr)
                {
                    foreach (var i in iArr.OfType<JsonObject>())
                    {
                        int iid = i["inquiryId"]?.GetValue<int>() ?? 0;
                        int? convJob = i["convertedJobOrderId"]?.GetValue<int?>();
                        inqs.Add(new
                        {
                            RecordType = "Inquiry",
                            Reference = RecordReference.Inquiry(iid),
                            ScheduledOrDate = RevCareTheme.FormatUtcTimestamp(i["createdAt"]?.ToString(), "Unknown"),
                            Status = i["status"]?.ToString() ?? "",
                            Details = $"{i["inquiryPlatform"]}: {i["messageDetails"]}",
                            LinkedJob = convJob.HasValue ? RecordReference.JobOrder(convJob.Value) : "—"
                        });
                    }
                }
                gridInquiries.DataSource = inqs;

                var sentiment = new List<object>();
                if (root?["feedbacks"] is JsonArray fArr)
                {
                    foreach (var f in fArr.OfType<JsonObject>())
                    {
                        int fid = f["feedbackId"]?.GetValue<int>() ?? 0;
                        int score = f["ratingScore"]?.GetValue<int>() ?? 0;
                        sentiment.Add(new
                        {
                            Category = "Feedback",
                            Reference = RecordReference.Feedback(fid),
                            RatingOrType = $"{score} / 5 Stars",
                            Status = "Submitted",
                            Date = RevCareTheme.FormatUtcTimestamp(f["createdAt"]?.ToString(), "Unknown"),
                            Remarks = $"Positive: {f["positiveRemarks"]} | Improvements: {f["areasForImprovement"]}"
                        });
                    }
                }
                if (root?["complaints"] is JsonArray cArr)
                {
                    foreach (var c in cArr.OfType<JsonObject>())
                    {
                        int cid = c["complaintId"]?.GetValue<int>() ?? 0;
                        bool urgent = c["isUrgent"]?.GetValue<bool>() ?? false;
                        sentiment.Add(new
                        {
                            Category = "Complaint",
                            Reference = RecordReference.Complaint(cid),
                            RatingOrType = $"{c["complaintType"]}" + (urgent ? " [URGENT]" : ""),
                            Status = c["resolutionStatus"]?.ToString() ?? "",
                            Date = RevCareTheme.FormatUtcTimestamp(c["createdAt"]?.ToString(), "Unknown"),
                            Remarks = $"Description: {c["description"]} | Resolution: {c["actionTaken"]}"
                        });
                    }
                }
                gridFeedbackComplaints.DataSource = sentiment;
                ClearInitialGridSelection(gridJobs, gridPayments, gridVehicles, gridInquiries, gridFeedbackComplaints);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Error loading customer profile: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadProfileData()
        {
            if (factory == null) return;
            try
            {
                using var db = factory();
                var cust = db.Customers.Find(customerId);
                if (cust == null)
                {
                    MessageBox.Show(this, "Customer not found.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Close();
                    return;
                }

                BindCustomerHeader(cust.FullName, cust.ContactNumber, cust.Email ?? "", cust.IsActive, cust.CreatedAt.ToString("yyyy-MM-dd"), "Inactive Customer");

                // 1. Registered Vehicles
                var vehicles = db.Vehicles.Where(v => v.CustomerId == customerId).ToList();
                gridVehicles.DataSource = vehicles;

                // 2. Job Orders
                var jobs = db.JobOrders.Include(j => j.Payments).Where(j => j.CustomerId == customerId).OrderByDescending(j => j.JobOrderId).ToList();
                gridJobs.DataSource = jobs.Select(j => new
                {
                    j.JobOrderId,
                    j.EstimateNumber,
                    Vehicle = j.VehicleDisplay,
                    j.Status,
                    TotalEstimatedCost = j.TotalEstimatedCost ?? 0m,
                    TotalPaid = j.TotalPaid,
                    OutstandingBalance = j.Status == "Cancelled" ? 0m : (j.OutstandingBalance ?? 0m),
                    j.StartedAt
                }).ToList();

                // 3. Payments & Refunds (including Insurance Claims and Settlements)
                var jobIds = jobs.Select(j => j.JobOrderId).ToList();
                var payments = db.Payments.Where(p => jobIds.Contains(p.JobOrderId)).ToList();
                var refunds = db.Refunds.Where(r => jobIds.Contains(r.JobOrderId)).ToList();

                // Insurance claims from audit
                var insuranceAudits = db.AuditEntries
                    .Where(a => a.EntityType == "InsuranceClaim")
                    .ToList();
                var insuranceItems = new List<dynamic>();
                foreach (var a in insuranceAudits)
                {
                    try
                    {
                        using var doc = System.Text.Json.JsonDocument.Parse(a.Changes);
                        if (doc.RootElement.TryGetProperty("JobOrderId", out var jProp) && jobIds.Contains(jProp.GetInt32()))
                        {
                            string claimRef = doc.RootElement.GetProperty("ClaimReference").GetString() ?? "";
                            string provider = doc.RootElement.GetProperty("ProviderName").GetString() ?? "Insurance";
                            string status = doc.RootElement.GetProperty("Status").GetString() ?? "Pending";
                            decimal appCoverage = doc.RootElement.TryGetProperty("ApprovedCoverage", out var ac) ? ac.GetDecimal() : 0m;
                            decimal insResp = doc.RootElement.TryGetProperty("InsurerResponsibility", out var ir) ? ir.GetDecimal() : 0m;
                            decimal custResp = doc.RootElement.TryGetProperty("CustomerResponsibility", out var cr) ? cr.GetDecimal() : 0m;

                            insuranceItems.Add(new
                            {
                                Type = "Insurance Claim",
                                Reference = claimRef,
                                JobOrderId = RecordReference.JobOrder(jProp.GetInt32()),
                                Amount = $"₱{appCoverage:N2}",
                                Method = provider,
                                Date = a.OccurredAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                                Status = $"Claim: {status}",
                                Reason = $"Insurer: ₱{insResp:N2} | Deductible: ₱{custResp:N2} (Approval not payment)"
                            });
                        }
                    }
                    catch { }
                }

                var financialTxList = payments.Select(p => new
                {
                    Type = "Payment",
                    Reference = RecordReference.Receipt(p.PaymentId),
                    JobOrderId = RecordReference.JobOrder(p.JobOrderId),
                    Amount = $"₱{p.AmountPaid:N2}",
                    Method = p.PaymentMethod + (p.PayerType == "Insurance" ? " (Insurance)" : ""),
                    Date = p.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                    Status = p.IsVoided ? "Voided" : "Valid",
                    Reason = p.IsVoided ? $"Void Reason: {p.VoidReason}" : p.PaymentType
                }).Concat(refunds.Select(r => new
                {
                    Type = "Refund",
                    Reference = RecordReference.Refund(r.RefundId),
                    JobOrderId = RecordReference.JobOrder(r.JobOrderId),
                    Amount = $"-₱{r.Amount:N2}",
                    Method = r.RefundMethod,
                    Date = r.RefundDateUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                    Status = "Refunded",
                    Reason = $"Recipient: {r.RecipientName} | Reason: {r.Reason} (Auth: {r.AuthorizedBy})"
                })).Concat(insuranceItems.Cast<dynamic>()).OrderByDescending(t => t.Date).ToList();

                gridPayments.DataSource = financialTxList;

                // Financial Summary
                decimal totalBilled = jobs.Sum(j => j.TotalEstimatedCost ?? 0m);
                decimal totalValidPaid = payments.Where(p => !p.IsVoided).Sum(p => p.AmountPaid);
                decimal totalRefunded = refunds.Sum(r => r.Amount);
                decimal netPaid = Math.Max(0m, totalValidPaid - totalRefunded);
                decimal outstanding = jobs.Where(j => j.Status != "Cancelled").Sum(j => j.OutstandingBalance ?? 0m);

                lblFinancialSummary.Text = $"Lifetime Activity:  {jobs.Count} Jobs  |  Total Billed: ₱{totalBilled:N2}  |  Paid: ₱{totalValidPaid:N2}  |  Refunded: ₱{totalRefunded:N2}  |  Net Collections: ₱{netPaid:N2}  |  Open Balance: ₱{outstanding:N2}";

                // 4. Inquiries & Follow-ups
                var inqs = db.Inquiries.Where(i => i.CustomerId == customerId).ToList();

                var followUpAudits = db.AuditEntries
                    .Where(a => a.EntityType == "CustomerFollowUp")
                    .ToList();
                var followUpItems = new List<dynamic>();
                foreach (var a in followUpAudits)
                {
                    try
                    {
                        using var doc = System.Text.Json.JsonDocument.Parse(a.Changes);
                        if (doc.RootElement.TryGetProperty("CustomerId", out var cProp) && cProp.GetInt32() == customerId)
                        {
                            string reason = doc.RootElement.GetProperty("Reason").GetString() ?? "Follow-Up";
                            string status = doc.RootElement.GetProperty("Status").GetString() ?? "Pending";
                            string dateStr = doc.RootElement.GetProperty("ScheduledDate").GetString() ?? "";
                            DateTime.TryParse(dateStr, out var sDate);
                            int? jid = doc.RootElement.TryGetProperty("JobOrderId", out var jp) && jp.GetInt32() > 0 ? jp.GetInt32() : null;
                            string outcome = doc.RootElement.TryGetProperty("OutcomeNotes", out var op) ? (op.GetString() ?? "") : "";

                            followUpItems.Add(new
                            {
                                RecordType = "Follow-Up",
                                Reference = "FLW-" + doc.RootElement.GetProperty("FollowUpId").GetString()?[..8],
                                ScheduledOrDate = sDate != default ? sDate.ToString("yyyy-MM-dd") : a.OccurredAtUtc.ToString("yyyy-MM-dd"),
                                Status = status,
                                Details = $"{reason}" + (string.IsNullOrWhiteSpace(outcome) ? "" : $" | Outcome: {outcome}"),
                                LinkedJob = jid.HasValue ? RecordReference.JobOrder(jid.Value) : "—"
                            });
                        }
                    }
                    catch { }
                }

                var interactionList = inqs.Select(i => new
                {
                    RecordType = "Inquiry",
                    Reference = RecordReference.Inquiry(i.InquiryId),
                    ScheduledOrDate = i.CreatedAt.ToString("yyyy-MM-dd"),
                    i.Status,
                    Details = $"{i.InquiryPlatform}: {i.MessageDetails}",
                    LinkedJob = i.ConvertedJobOrderId.HasValue ? RecordReference.JobOrder(i.ConvertedJobOrderId.Value) : "—"
                }).Concat(followUpItems.Cast<dynamic>()).OrderByDescending(x => x.ScheduledOrDate).ToList();

                gridInquiries.DataSource = interactionList;

                // 5. Feedback & Complaints
                var feedbackList = db.Feedbacks.Where(f => jobIds.Contains(f.JobOrderId)).ToList();
                var complaintList = db.Complaints.Where(c => (c.CustomerId == customerId) || (c.JobOrderId.HasValue && jobIds.Contains(c.JobOrderId.Value))).ToList();

                var sentimentList = feedbackList.Select(f => new
                {
                    Category = "Feedback",
                    Reference = RecordReference.Feedback(f.FeedbackId),
                    RatingOrType = $"{f.RatingScore} / 5 Stars",
                    Status = "Submitted",
                    Date = f.CreatedAt.ToString("yyyy-MM-dd"),
                    Remarks = $"Positive: {f.PositiveRemarks} | Improvements: {f.AreasForImprovement}"
                }).Concat(complaintList.Select(c => new
                {
                    Category = "Complaint",
                    Reference = RecordReference.Complaint(c.ComplaintId),
                    RatingOrType = c.ComplaintType + (c.IsUrgent ? " [URGENT]" : ""),
                    Status = c.ResolutionStatus,
                    Date = c.CreatedAt.ToString("yyyy-MM-dd"),
                    Remarks = $"Description: {c.Description} | Resolution: {c.ActionTaken}"
                })).OrderByDescending(s => s.Date).ToList();

                gridFeedbackComplaints.DataSource = sentimentList;
                ClearInitialGridSelection(gridJobs, gridPayments, gridVehicles, gridInquiries, gridFeedbackComplaints);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Error loading customer profile: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}

