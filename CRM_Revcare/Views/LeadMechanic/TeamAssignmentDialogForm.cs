#nullable enable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;
using CRM.infrastructure.services;

namespace CRM_Revcare_;

/// <summary>
/// Unified workshop dispatch dialog for assigning a Job Lead and splitting individual tasks across qualified specialists.
/// </summary>
public sealed class TeamAssignmentDialogForm : Form
{
    private readonly TenantApiClient api;
    private readonly int jobOrderId;
    private JsonNode? jobRowVersion;

    private readonly Label lblHeader = new();
    private readonly Label lblSubHeader = new();
    private readonly ComboBox cmbJobLead = new();
    private readonly Button btnAutoBalance = new();
    private readonly DataGridView tasksGrid = new();
    private readonly TextBox txtReason = new();
    private readonly Button btnSave = new();
    private readonly Button btnCancel = new();

    private readonly List<AssigneeEntry> allAssignees = new();
    private readonly List<TaskRowModel> taskRows = new();
    private bool isMixedJob;

    private sealed record AssigneeEntry(
        string UserId,
        string DisplayName,
        string Role,
        int ActiveTaskCount,
        int ActiveJobLeadCount)
    {
        public string RoleLabel => TenantAssignmentForm.FormatRoleLabel(Role);
        public string DisplayLabel => $"{DisplayName} ({RoleLabel} • {ActiveTaskCount} tasks)";
        public WorkshopRoleType RoleType => MechanicEligibilityService.NormalizeRole(Role);
    }

    private sealed class TaskRowModel
    {
        public int JobTaskId { get; init; }
        public string ServiceName { get; init; } = "";
        public string Department { get; init; } = "Mechanical";
        public string Status { get; init; } = "Pending";
        public string? AssignedUserId { get; set; }
    }

    internal TeamAssignmentDialogForm(TenantApiClient api, int jobOrderId)
    {
        this.api = api ?? throw new ArgumentNullException(nameof(api));
        this.jobOrderId = jobOrderId;

        InitializeUi();
        Load += async (_, _) => await LoadDataAsync();
    }

    private void InitializeUi()
    {
        Text = $"Assign Team & Split Tasks — JO-{jobOrderId:D5}";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(760, 560);
        Size = new Size(820, 600);
        BackColor = RevCareTheme.ContentBg;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(18)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // 1. Header
        var headerPanel = new Panel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, 0, 0, 10) };
        lblHeader.Text = $"Team Dispatch — JO-{jobOrderId:D5}";
        lblHeader.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
        lblHeader.ForeColor = RevCareTheme.TextPrimary;
        lblHeader.AutoSize = true;
        lblSubHeader.Text = "Loading job tasks and active workshop technicians...";
        lblSubHeader.ForeColor = RevCareTheme.TextSecondary;
        lblSubHeader.AutoSize = true;
        lblSubHeader.Location = new Point(0, 26);
        headerPanel.Controls.Add(lblHeader);
        headerPanel.Controls.Add(lblSubHeader);
        root.Controls.Add(headerPanel, 0, 0);

        // 2. Job Lead + Auto-Balance toolbar
        var leadBar = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 3,
            AutoSize = true,
            Margin = new Padding(0, 4, 0, 10)
        };
        leadBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        leadBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        leadBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var lblLead = new Label
        {
            Text = "Job Lead / Supervisor:",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 10, 0),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };
        cmbJobLead.Dock = DockStyle.Fill;
        cmbJobLead.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbJobLead.DisplayMember = "DisplayLabel";
        cmbJobLead.ValueMember = "UserId";
        cmbJobLead.Margin = new Padding(0, 2, 10, 2);

        btnAutoBalance.Text = "Auto-Balance by Specialty";
        btnAutoBalance.AutoSize = true;
        btnAutoBalance.Padding = new Padding(12, 6, 12, 6);
        btnAutoBalance.BackColor = RevCareTheme.Primary;
        btnAutoBalance.ForeColor = Color.White;
        btnAutoBalance.FlatStyle = FlatStyle.Flat;
        btnAutoBalance.FlatAppearance.BorderSize = 0;
        btnAutoBalance.Enabled = false;
        btnAutoBalance.Click += (_, _) => AutoBalanceBySpecialty();

        leadBar.Controls.Add(lblLead, 0, 0);
        leadBar.Controls.Add(cmbJobLead, 1, 0);
        leadBar.Controls.Add(btnAutoBalance, 2, 0);
        root.Controls.Add(leadBar, 0, 1);

        // 3. Task Split Grid
        tasksGrid.Dock = DockStyle.Fill;
        tasksGrid.AllowUserToAddRows = false;
        tasksGrid.AllowUserToDeleteRows = false;
        tasksGrid.RowHeadersVisible = false;
        tasksGrid.BackgroundColor = Color.White;
        tasksGrid.BorderStyle = BorderStyle.FixedSingle;
        tasksGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        tasksGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        tasksGrid.RowTemplate.Height = 34;
        tasksGrid.EditMode = DataGridViewEditMode.EditOnEnter;
        tasksGrid.DataError += (_, _) => { };
        root.Controls.Add(tasksGrid, 0, 2);

        // 4. Reason input
        var reasonPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            AutoSize = true,
            Margin = new Padding(0, 10, 0, 8)
        };
        reasonPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        reasonPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        reasonPanel.Controls.Add(new Label
        {
            Text = "Assignment Reason *:",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 10, 0)
        }, 0, 0);
        txtReason.Dock = DockStyle.Fill;
        txtReason.Text = "Initial workshop dispatch by specialty";
        reasonPanel.Controls.Add(txtReason, 1, 0);
        root.Controls.Add(reasonPanel, 0, 3);

        // 5. Footer buttons
        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true
        };
        btnSave.Text = "Save Team Assignments";
        btnSave.AutoSize = true;
        btnSave.Padding = new Padding(14, 7, 14, 7);
        btnSave.BackColor = RevCareTheme.Success;
        btnSave.ForeColor = Color.White;
        btnSave.FlatStyle = FlatStyle.Flat;
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Enabled = false;
        btnSave.Click += async (_, _) => await SaveAsync();

        btnCancel.Text = "Cancel";
        btnCancel.AutoSize = true;
        btnCancel.Padding = new Padding(12, 7, 12, 7);
        btnCancel.DialogResult = DialogResult.Cancel;

        footer.Controls.Add(btnSave);
        footer.Controls.Add(btnCancel);
        root.Controls.Add(footer, 0, 4);

        Controls.Add(root);
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var details = await api.Send("GET", $"crm/job-orders/{jobOrderId}/details");
            if (IsDisposed) return;

            var overview = details?["overview"];
            jobRowVersion = overview?["rowVersion"]?.DeepClone();
            string? currentLeadUserId = overview?["assignedMechanicUserId"]?.ToString();
            string vehicle = overview?["vehicleDisplay"]?.ToString() ?? "";
            int? branchId = overview?["branchId"]?.GetValue<int?>();

            string assigneesPath = branchId is > 0 ? $"crm/assignees?branchId={branchId.Value}" : "crm/assignees";
            var rawAssignees = (await api.Send("GET", assigneesPath))?.AsArray() ?? new JsonArray();
            if (IsDisposed) return;

            allAssignees.Clear();
            foreach (var node in rawAssignees.OfType<JsonObject>())
            {
                allAssignees.Add(new AssigneeEntry(
                    node["userId"]?.ToString() ?? "",
                    node["displayName"]?.ToString() ?? "Staff",
                    node["role"]?.ToString() ?? "",
                    node["activeTaskCount"]?.GetValue<int>() ?? 0,
                    node["activeJobLeadCount"]?.GetValue<int>() ?? 0));
            }

            taskRows.Clear();
            var rawTasks = details?["tasks"]?.AsArray() ?? new JsonArray();
            foreach (var t in rawTasks.OfType<JsonObject>())
            {
                string status = t["status"]?.ToString() ?? "Pending";
                if (status is "Cancelled" or "Withdrawn") continue;
                taskRows.Add(new TaskRowModel
                {
                    JobTaskId = t["jobTaskId"]?.GetValue<int>() ?? 0,
                    ServiceName = t["serviceName"]?.ToString() ?? t["serviceId"]?.ToString() ?? "",
                    Department = t["category"]?.ToString() ?? "Mechanical",
                    Status = status,
                    AssignedUserId = t["assignedUserId"]?.ToString()
                });
            }

            int mechCount = taskRows.Count(t => t.Department == "Mechanical");
            int detCount = taskRows.Count(t => t.Department == "Detailing");
            isMixedJob = mechCount > 0 && detCount > 0;

            string scopeSummary = isMixedJob
                ? $"Mixed Job ({mechCount} Mechanical, {detCount} Detailing) — Lead Mechanic required as Job Lead"
                : (detCount > 0 ? $"Detailing Job ({detCount} task(s))" : $"Mechanical Job ({mechCount} task(s))");

            lblSubHeader.Text = $"{vehicle}  •  {scopeSummary}";

            var leadCandidates = isMixedJob
                ? allAssignees.Where(a => a.RoleType == WorkshopRoleType.LeadMechanic).ToList()
                : allAssignees.Where(a => a.RoleType == WorkshopRoleType.LeadMechanic
                    || (detCount > 0 ? a.RoleType == WorkshopRoleType.DetailingTechnician : a.RoleType == WorkshopRoleType.AutomotiveMechanic)).ToList();

            cmbJobLead.DataSource = leadCandidates;
            if (!string.IsNullOrWhiteSpace(currentLeadUserId))
            {
                var match = leadCandidates.FirstOrDefault(c => c.UserId == currentLeadUserId);
                if (match != null) cmbJobLead.SelectedItem = match;
            }
            else if (leadCandidates.Count > 0)
            {
                cmbJobLead.SelectedIndex = 0;
            }

            BuildGrid();
            btnAutoBalance.Enabled = allAssignees.Count > 0 && taskRows.Count > 0;
            btnSave.Enabled = jobRowVersion != null && allAssignees.Count > 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Failed to load team assignment data: " + ex.Message, "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        }
    }

    private void BuildGrid()
    {
        tasksGrid.Columns.Clear();
        tasksGrid.Rows.Clear();

        tasksGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Service", HeaderText = "Service Task", ReadOnly = true, FillWeight = 36 });
        tasksGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Department", HeaderText = "Department", ReadOnly = true, FillWeight = 16 });
        tasksGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "Status", ReadOnly = true, FillWeight = 14 });
        tasksGrid.Columns.Add(new DataGridViewComboBoxColumn
        {
            Name = "Specialist",
            HeaderText = "Assigned Specialist",
            DisplayMember = "DisplayLabel",
            ValueMember = "UserId",
            FillWeight = 34,
            FlatStyle = FlatStyle.Flat
        });

        foreach (var row in taskRows)
        {
            int idx = tasksGrid.Rows.Add(row.ServiceName, row.Department, row.Status, "");
            var cell = (DataGridViewComboBoxCell)tasksGrid.Rows[idx].Cells["Specialist"];
            var cat = row.Department == "Detailing" ? WorkshopJobCategory.Detailing : WorkshopJobCategory.Mechanical;
            var eligible = allAssignees
                .Where(a => MechanicEligibilityService.IsRoleCompatibleWithJob(a.RoleType, cat, out _))
                .ToList();

            cell.DataSource = eligible;
            cell.DisplayMember = "DisplayLabel";
            cell.ValueMember = "UserId";
            if (!string.IsNullOrWhiteSpace(row.AssignedUserId) && eligible.Any(e => e.UserId == row.AssignedUserId))
            {
                cell.Value = row.AssignedUserId;
            }
            else if (eligible.Count > 0)
            {
                var preferred = eligible.FirstOrDefault(e => e.RoleType != WorkshopRoleType.LeadMechanic) ?? eligible[0];
                cell.Value = preferred.UserId;
                row.AssignedUserId = preferred.UserId;
            }

            if (row.Status is "Done" or "Completed")
                cell.ReadOnly = true;
        }
    }

    private void AutoBalanceBySpecialty()
    {
        var lead = allAssignees.FirstOrDefault(a => a.RoleType == WorkshopRoleType.LeadMechanic);
        if (lead != null && cmbJobLead.DataSource is List<AssigneeEntry> leads && leads.Contains(lead))
            cmbJobLead.SelectedItem = lead;

        var runningLoad = allAssignees.ToDictionary(a => a.UserId, a => a.ActiveTaskCount);

        for (int i = 0; i < taskRows.Count && i < tasksGrid.Rows.Count; i++)
        {
            var model = taskRows[i];
            if (model.Status is "Done" or "Completed") continue;

            var targetRole = model.Department == "Detailing"
                ? WorkshopRoleType.DetailingTechnician
                : WorkshopRoleType.AutomotiveMechanic;

            var pick = allAssignees
                .Where(a => a.RoleType == targetRole)
                .OrderBy(a => runningLoad[a.UserId])
                .ThenBy(a => a.DisplayName)
                .FirstOrDefault()
                ?? allAssignees.FirstOrDefault(a => a.RoleType == WorkshopRoleType.LeadMechanic);

            if (pick != null)
            {
                runningLoad[pick.UserId]++;
                model.AssignedUserId = pick.UserId;
                tasksGrid.Rows[i].Cells["Specialist"].Value = pick.UserId;
            }
        }
    }

    private async Task SaveAsync()
    {
        if (jobRowVersion == null)
        {
            MessageBox.Show(this, "Job row version missing. Please reopen this dialog.", "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (string.IsNullOrWhiteSpace(txtReason.Text))
        {
            MessageBox.Show(this, "Please enter an assignment reason.", "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var items = new JsonArray();
        for (int i = 0; i < taskRows.Count && i < tasksGrid.Rows.Count; i++)
        {
            string? uid = tasksGrid.Rows[i].Cells["Specialist"].Value?.ToString();
            if (string.IsNullOrWhiteSpace(uid))
            {
                MessageBox.Show(this, $"Select a qualified specialist for '{taskRows[i].ServiceName}'.", "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            items.Add(new JsonObject
            {
                ["jobTaskId"] = taskRows[i].JobTaskId,
                ["userId"] = uid
            });
        }

        string? leadId = (cmbJobLead.SelectedItem as AssigneeEntry)?.UserId;
        var payload = new JsonObject
        {
            ["jobLeadUserId"] = leadId != null ? JsonValue.Create(leadId) : null,
            ["reason"] = txtReason.Text.Trim(),
            ["rowVersion"] = jobRowVersion.DeepClone(),
            ["tasks"] = items
        };

        btnSave.Enabled = false;
        try
        {
            await api.Send("PUT", $"crm/job-orders/{jobOrderId}/task-assignments", payload);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not save team assignments: " + ex.Message, "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnSave.Enabled = true;
        }
    }
}
