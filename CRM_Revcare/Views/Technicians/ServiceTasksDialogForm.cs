using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;
using crm.domain.entities;

namespace CRM_Revcare_;

/// <summary>
/// Modal Service Tasks dialog for viewing and updating service tasks belonging to a single Job Order.
/// </summary>
internal partial class TenantServiceTasksDialogForm : Form
{
    private readonly TenantApiClient api;
    private readonly string jobOrderId;
    private readonly Func<string, Task> openWorkOrderAction;
    private readonly bool hideQaActions;
    private List<JsonObject> jobTasks = new();
    private JsonObject currentJob;
    private string sortColumn = "";
    private bool sortAscending = true;
    private bool bindingGrid;
    private bool busy;
    private bool gridColumnsConfigured;
    public bool HasChanges { get; private set; }

    public TenantServiceTasksDialogForm()
    {
        InitializeComponent();
    }

    public TenantServiceTasksDialogForm(TenantApiClient api, string jobOrderId, Func<string, Task> openWorkOrder = null, bool hideQa = false)
    {
        InitializeComponent();
        DoubleBuffered = true;
        this.api = api ?? throw new ArgumentNullException(nameof(api));
        this.jobOrderId = jobOrderId ?? throw new ArgumentNullException(nameof(jobOrderId));
        this.openWorkOrderAction = openWorkOrder;
        this.hideQaActions = hideQa;

        RevCareTheme.StyleEnterpriseGrid(tasksGrid);
        tasksGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        tasksGrid.AutoGenerateColumns = false;
        GridRowNumbering.Enable(tasksGrid);

        TaskIdCol.DataPropertyName = "jobTaskId";
        ServiceNameCol.DataPropertyName = "serviceId";
        RemarksCol.DataPropertyName = "remarks";
        AssignedToCol.DataPropertyName = "assignedTo";
        StartedAtCol.DataPropertyName = "startedAtUtc";
        FinishedAtCol.DataPropertyName = "finishedAtUtc";
        StatusCol.DataPropertyName = "status";

        if (api.Has("Tasks.UpdateAssigned") && !api.Has("Tasks.Update"))
        {
            AssignedToCol.Visible = true;
            lblTitle.Text = "Bay Service Tasks";
            lblProgressTitle.Text = "Department service progress";
        }

        RevCareTheme.StyleSuccessButton(btnStartTask);
        RevCareTheme.StyleSecondaryButton(btnUpdateTask);
        RevCareTheme.StyleSuccessButton(btnMarkDone);
        RevCareTheme.StyleSecondaryButton(btnLockBay);
        RevCareTheme.StyleSecondaryButton(btnAssignStaff);
        RevCareTheme.StylePrimaryButton(btnViewJobOrder);
        RevCareTheme.StyleSecondaryButton(btnWorkOrder);
        RevCareTheme.StyleSecondaryButton(btnRefresh);
        RevCareTheme.StyleSecondaryButton(btnClose);

        tasksGrid.CellFormatting += (_, e) =>
        {
            if (e.ColumnIndex < 0 || e.ColumnIndex >= tasksGrid.Columns.Count) return;
            string colName = tasksGrid.Columns[e.ColumnIndex].Name;
            string raw = e.Value?.ToString() ?? "";

            if (colName == "TaskIdCol" && long.TryParse(raw, out long tid) && tid > 0)
            {
                e.Value = $"TSK-{tid:D5}";
                e.FormattingApplied = true;
            }
            else if (colName == "ServiceNameCol" && !string.IsNullOrWhiteSpace(raw))
            {
                var cat = CRM.infrastructure.services.MechanicEligibilityService.ClassifyServiceName(raw);
                string badge = cat == CRM.infrastructure.services.WorkshopJobCategory.Detailing ? "Detailing" : "Mechanical";
                e.Value = $"{raw}  [{badge}]";
                e.FormattingApplied = true;
            }
            else if (colName == "StartedAtCol")
            {
                e.Value = RevCareTheme.FormatUtcTimestamp(raw, "Not started");
                e.FormattingApplied = true;
            }
            else if (colName == "FinishedAtCol")
            {
                e.Value = RevCareTheme.FormatUtcTimestamp(raw, "—");
                e.FormattingApplied = true;
            }
            else if (colName == "StatusCol")
            {
                e.CellStyle.ForeColor = raw switch
                {
                    "Done" or "Completed" => RevCareTheme.Success,
                    "Ongoing" => RevCareTheme.Primary,
                    _ => RevCareTheme.Warning
                };
                e.CellStyle.Font = new Font("Segoe UI", 9.25F, FontStyle.Bold);
            }
        };

        tasksGrid.SelectionChanged += (_, _) => { if (!bindingGrid) UpdateButtonStates(); };
        tasksGrid.CurrentCellChanged += (_, _) => { if (!bindingGrid) UpdateButtonStates(); };
        tasksGrid.ColumnHeaderMouseClick += (_, e) =>
        {
            if (e.ColumnIndex < 0 || e.ColumnIndex >= tasksGrid.Columns.Count) return;
            string col = tasksGrid.Columns[e.ColumnIndex].DataPropertyName;
            if (string.IsNullOrWhiteSpace(col)) return;
            if (string.Equals(sortColumn, col, StringComparison.OrdinalIgnoreCase))
                sortAscending = !sortAscending;
            else
            {
                sortColumn = col;
                sortAscending = true;
            }
            RenderTasks();
        };
        tasksGrid.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && SelectedTask != null)
                ShowSelectedTaskDetails();
        };

        btnStartTask.Click += async (_, _) => await ChangeSelectedTaskStatusAsync("Ongoing");
        btnUpdateTask.Click += async (_, _) => await UpdateSelectedTaskAsync();
        btnMarkDone.Click += async (_, _) => await ChangeSelectedTaskStatusAsync("Done");
        btnLockBay.Click += (_, _) =>
        {
            BayPinSessionHelper.LockAll(api);
            UpdateButtonStates();
        };
        btnAssignStaff.Click += async (_, _) => await AssignSelectedTaskStaffAsync();
        btnViewJobOrder.Click += async (_, _) => await OpenJobOrderDetailsAsync();
        btnWorkOrder.Click += async (_, _) =>
        {
            if (openWorkOrderAction != null)
                await openWorkOrderAction(jobOrderId);
        };
        btnRefresh.Click += async (_, _) => await LoadTasksAsync();
        btnClose.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };

        Shown += async (_, _) => await LoadTasksAsync();
    }

    private JsonObject SelectedTask =>
        !bindingGrid && tasksGrid.CurrentCell != null && tasksGrid.CurrentRow?.DataBoundItem is DataRowView view
            ? jobTasks.FirstOrDefault(t => t["jobTaskId"]?.ToString() == view["jobTaskId"]?.ToString())
            : null;

    private void UpdateButtonStates()
    {
        var task = SelectedTask;
        bool hasSel = task != null;
        bool canUpdate = api.Has("Tasks.Update") || api.Has("Tasks.UpdateAssigned");

        string jobStatus = currentJob?["jobStatus"]?.ToString() ?? "";
        bool jobActive = jobStatus == "In Progress";
        string taskStatus = task?["status"]?.ToString() ?? "";

        btnStartTask.Visible = canUpdate;
        btnUpdateTask.Visible = canUpdate;
        btnMarkDone.Visible = canUpdate;
        btnLockBay.Visible = canUpdate && BayPinSessionHelper.HasUnlockedPins(api);
        btnLockBay.Enabled = !busy;
        bool canAssign = api.Has("Tasks.Assign");
        btnAssignStaff.Visible = canAssign;
        bool canViewJob = api.Has("Jobs.Manage") || api.Has("Jobs.Start");
        btnViewJobOrder.Visible = canViewJob;
        btnViewJobOrder.Enabled = canViewJob && !busy;
        btnWorkOrder.Visible = openWorkOrderAction != null;
        btnWorkOrder.Enabled = openWorkOrderAction != null && !busy;

        btnStartTask.Enabled = !busy && hasSel && jobActive && canUpdate && taskStatus == "Pending";
        btnUpdateTask.Enabled = !busy && hasSel && jobActive && canUpdate;
        btnMarkDone.Enabled = !busy && hasSel && jobActive && canUpdate && taskStatus == "Ongoing";
        bool hasPending = jobTasks.Any(t => t["status"]?.ToString() == "Pending");
        btnAssignStaff.Enabled = !busy && canAssign && hasPending && jobStatus is "In Queue" or "In Progress";
    }

    private async Task LoadTasksAsync()
    {
        if (busy) return;
        busy = true;
        UpdateButtonStates();
        try
        {
            var data = await api.Send("GET", "crm/workshop");
            var allTasks = data.AsArray().Select(n => (JsonObject)n).ToList();

            currentJob = allTasks.FirstOrDefault(t => t["jobOrderId"]?.ToString() == jobOrderId);
            jobTasks = allTasks
                .Where(t => t["jobOrderId"]?.ToString() == jobOrderId && (t["jobTaskId"]?.GetValue<long>() ?? 0) > 0)
                .ToList();

            string formattedJob = int.TryParse(jobOrderId, out int jid) ? $"JO-{jid:D5}" : $"Job Order #{jobOrderId}";
            lblJobOrderSub.Text = formattedJob;

            string cust = currentJob?["customer"]?.ToString();
            if (string.IsNullOrWhiteSpace(cust)) cust = "Not recorded";
            string vehicle = currentJob?["vehicleDetails"]?.ToString();
            if (string.IsNullOrWhiteSpace(vehicle)) vehicle = "Not recorded";
            string stage = currentJob?["jobStatus"]?.ToString() ?? "In Queue";

            lblCustomerValue.Text = cust;
            lblVehicleValue.Text = vehicle;
            string assignedMech = currentJob?["assignedTo"]?.ToString();
            if (string.IsNullOrWhiteSpace(assignedMech)) assignedMech = "Unassigned";
            lblMechanicValue.Text = assignedMech;
            lblMechanicValue.ForeColor = assignedMech == "Unassigned" || (currentJob?["isMechanicUnresolved"]?.GetValue<bool>() ?? false)
                ? RevCareTheme.Warning
                : RevCareTheme.TextPrimary;
            lblStatusValue.Text = stage;
            lblStatusValue.ForeColor = stage switch
            {
                "Completed" or "Released" => RevCareTheme.Success,
                "In Progress" => RevCareTheme.Primary,
                "Cancelled" => RevCareTheme.Danger,
                _ => RevCareTheme.Warning
            };

            int total = jobTasks.Count;
            int done = jobTasks.Count(t => t["status"]?.ToString() is "Done" or "Completed");
            UpdateProgressAndBanner(stage, total, done);

            lblTaskCount.Text = $"{total} service {(total == 1 ? "task" : "tasks")}";
            RenderTasks();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Failed to load service tasks: " + ex.Message, "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            busy = false;
            UpdateButtonStates();
        }
    }

    private void UpdateProgressAndBanner(string stage, int total, int done, JsonObject readiness = null)
    {
        lblProgressCount.Text = $"{done} of {total} completed";
        serviceProgressBar.Maximum = Math.Max(1, total);
        serviceProgressBar.Value = Math.Min(done, serviceProgressBar.Maximum);

        if (stage == "In Queue")
        {
            string prereqMsg = "ⓘ  Complete the required deposit, mechanic assignment, and other start-work requirements in Job Orders before starting service tasks.";
            if (readiness?["startWorkReadiness"]?["missingRequirements"] is JsonArray missing && missing.Count > 0)
            {
                prereqMsg = "ⓘ  Start Work Blocked:" + Environment.NewLine
                    + string.Join(Environment.NewLine, missing.Select(m => "• " + m?.ToString()).Where(s => s.Length > 2));
            }
            else if (readiness?["startWorkReadiness"]?["isPermitted"]?.GetValue<bool>() == true)
            {
                prereqMsg = "ⓘ  All Start Work requirements are met. Use View Job Order to start work before starting service tasks.";
            }
            prerequisiteBannerPanel.Visible = true;
            lblPrerequisiteInfo.Text = prereqMsg;
            progressSectionPanel.Height = 144;
        }
        else if (stage == "In Progress" && total > 0 && done == total)
        {
            prerequisiteBannerPanel.Visible = true;
            lblPrerequisiteInfo.Text = "ⓘ  All required service tasks are completed. This Job Order is ready for completion.";
            progressSectionPanel.Height = 144;
        }
        else if (stage is "Completed" or "Released" or "Cancelled")
        {
            prerequisiteBannerPanel.Visible = true;
            lblPrerequisiteInfo.Text = $"ⓘ  This job is {stage}. Service tasks are read-only.";
            progressSectionPanel.Height = 144;
        }
        else
        {
            prerequisiteBannerPanel.Visible = false;
            progressSectionPanel.Height = 58;
        }
    }

    private void RenderTasks(string preserveTaskId = null, bool preserveScroll = false)
    {
        bindingGrid = true;
        int prevFirstRow = preserveScroll && tasksGrid.FirstDisplayedScrollingRowIndex >= 0 ? tasksGrid.FirstDisplayedScrollingRowIndex : -1;
        int prevHScroll = preserveScroll ? tasksGrid.HorizontalScrollingOffset : 0;
        tasksGrid.SuspendLayout();
        try
        {
            if (!string.IsNullOrWhiteSpace(sortColumn))
            {
                jobTasks.Sort((a, b) =>
                {
                    string valA = sortColumn == "serviceId"
                        ? (a["serviceNameSnapshot"]?.ToString() ?? a["serviceId"]?.ToString() ?? "")
                        : (a[sortColumn]?.ToString() ?? "");
                    string valB = sortColumn == "serviceId"
                        ? (b["serviceNameSnapshot"]?.ToString() ?? b["serviceId"]?.ToString() ?? "")
                        : (b[sortColumn]?.ToString() ?? "");
                    int cmp = TableViewHelper.CompareValues(valA, valB);
                    return sortAscending ? cmp : -cmp;
                });
            }

            if (tasksGrid.DataSource is DataTable existingTable && existingTable.Columns.Contains("jobTaskId"))
            {
                PopulateTasksTable(existingTable, jobTasks);
            }
            else
            {
                tasksGrid.DataSource = BuildTasksTable(jobTasks);
            }

            if (!gridColumnsConfigured)
            {
                if (tasksGrid.Columns.Contains(GridRowNumbering.RowNumberColumnName))
                {
                    var numCol = tasksGrid.Columns[GridRowNumbering.RowNumberColumnName]!;
                    numCol.HeaderText = "No.";
                    numCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    numCol.Width = 52;
                    numCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                }
                gridColumnsConfigured = true;
            }

            foreach (DataGridViewColumn col in tasksGrid.Columns)
            {
                if (col.Name == GridRowNumbering.RowNumberColumnName)
                {
                    col.SortMode = DataGridViewColumnSortMode.NotSortable;
                    continue;
                }
                col.SortMode = DataGridViewColumnSortMode.Programmatic;
                col.HeaderCell.SortGlyphDirection = string.Equals(col.DataPropertyName, sortColumn, StringComparison.OrdinalIgnoreCase)
                    ? (sortAscending ? SortOrder.Ascending : SortOrder.Descending)
                    : SortOrder.None;
            }

            bool restoredSelection = false;
            if (!string.IsNullOrWhiteSpace(preserveTaskId))
            {
                foreach (DataGridViewRow r in tasksGrid.Rows)
                {
                    if (r.DataBoundItem is DataRowView v && v["jobTaskId"]?.ToString() == preserveTaskId)
                    {
                        var firstCell = r.Cells.Cast<DataGridViewCell>().FirstOrDefault(c => c.Visible && c.OwningColumn?.Name != GridRowNumbering.RowNumberColumnName)
                            ?? r.Cells.Cast<DataGridViewCell>().FirstOrDefault(c => c.Visible);
                        if (firstCell != null) tasksGrid.CurrentCell = firstCell;
                        r.Selected = true;
                        restoredSelection = true;
                        break;
                    }
                }
            }

            if (!restoredSelection)
            {
                tasksGrid.CurrentCell = null;
                tasksGrid.ClearSelection();
            }

            if (preserveScroll && tasksGrid.Rows.Count > 0)
            {
                try
                {
                    if (prevFirstRow >= 0)
                        tasksGrid.FirstDisplayedScrollingRowIndex = Math.Min(prevFirstRow, tasksGrid.Rows.Count - 1);
                    tasksGrid.HorizontalScrollingOffset = Math.Max(0, prevHScroll);
                }
                catch { }
            }
        }
        finally
        {
            tasksGrid.ResumeLayout(true);
            bindingGrid = false;
        }
        UpdateButtonStates();
    }

    private static DataTable BuildTasksTable(List<JsonObject> tasks)
    {
        var table = new DataTable();
        table.Columns.Add("jobTaskId");
        table.Columns.Add("serviceId");
        table.Columns.Add("remarks");
        table.Columns.Add("assignedTo");
        table.Columns.Add("startedAtUtc");
        table.Columns.Add("finishedAtUtc");
        table.Columns.Add("status");
        PopulateTasksTable(table, tasks);
        return table;
    }

    private static void PopulateTasksTable(DataTable table, List<JsonObject> tasks)
    {
        table.BeginLoadData();
        try
        {
            table.Rows.Clear();
            foreach (var task in tasks)
            {
                var row = table.NewRow();
                row["jobTaskId"] = task["jobTaskId"]?.ToString() ?? "";
                row["serviceId"] = task["serviceNameSnapshot"]?.ToString()
                    ?? task["serviceId"]?.ToString()
                    ?? "";
                row["remarks"] = task["remarks"]?.ToString() ?? "";
                string assigned = task["assignedTo"]?.ToString();
                row["assignedTo"] = string.IsNullOrWhiteSpace(assigned) ? "Unassigned" : assigned;
                row["startedAtUtc"] = task["startedAtUtc"]?.ToString() ?? "";
                row["finishedAtUtc"] = task["finishedAtUtc"]?.ToString() ?? "";
                row["status"] = task["status"]?.ToString() ?? "Pending";
                table.Rows.Add(row);
            }
        }
        finally
        {
            table.EndLoadData();
        }
    }

    private void ShowSelectedTaskDetails()
    {
        var task = SelectedTask;
        if (task == null) return;
        string taskRef = long.TryParse(task["jobTaskId"]?.ToString(), out long tid) ? $"TSK-{tid:D5}" : $"Task #{task["jobTaskId"]}";
        var items = new List<(string Field, string Value)>
        {
            ("Task Reference", taskRef),
            ("Job Order", $"JO-{int.Parse(jobOrderId):D5}"),
            ("Service / Task", task["serviceNameSnapshot"]?.ToString() ?? task["serviceId"]?.ToString() ?? ""),
            ("Assigned Mechanic", string.IsNullOrWhiteSpace(task["assignedTo"]?.ToString()) ? "Unassigned" : task["assignedTo"]!.ToString()),
            ("Task Status", task["status"]?.ToString() ?? "Pending"),
            ("Started At", RevCareTheme.FormatUtcTimestamp(task["startedAtUtc"]?.ToString(), "Not started")),
            ("Finished At", RevCareTheme.FormatUtcTimestamp(task["finishedAtUtc"]?.ToString(), "Not finished"))
        };
        using var details = new TenantRecordDetailsDialogForm();
        details.BindDetails("Service Task Details", $"{taskRef} — {task["serviceNameSnapshot"] ?? task["serviceId"]}", items, task["remarks"]?.ToString() ?? "");
        details.ShowDialog(this);
    }

    private void ApplyUpdatedTask(JsonObject updated)
    {
        string tid = updated["jobTaskId"]?.ToString();
        if (string.IsNullOrWhiteSpace(tid)) return;

        var existing = jobTasks.FirstOrDefault(t => t["jobTaskId"]?.ToString() == tid);
        if (existing != null)
        {
            existing["status"] = updated["status"]?.DeepClone();
            existing["remarks"] = updated["remarks"]?.DeepClone();
            if (updated["assignedUserId"] != null) existing["assignedUserId"] = updated["assignedUserId"]?.DeepClone();
            if (updated["assignedTo"] != null) existing["assignedTo"] = updated["assignedTo"]?.DeepClone();
            existing["startedAtUtc"] = updated["startedAtUtc"]?.DeepClone();
            existing["finishedAtUtc"] = updated["finishedAtUtc"]?.DeepClone();
            existing["rowVersion"] = updated["rowVersion"]?.DeepClone();
        }

        int total = jobTasks.Count;
        int done = jobTasks.Count(t => t["status"]?.ToString() is "Done" or "Completed");
        string stage = currentJob?["jobStatus"]?.ToString() ?? "In Progress";
        UpdateProgressAndBanner(stage, total, done);
        HasChanges = true;
        RenderTasks(preserveTaskId: tid, preserveScroll: true);
    }

    private async Task ChangeSelectedTaskStatusAsync(string newStatus)
    {
        if (busy) return;
        var task = SelectedTask;
        if (task == null) return;
        busy = true;
        UpdateButtonStates();
        try
        {
            if (!BayPinSessionHelper.ResolveTaskPin(this, api, task, out string pin))
                return;

            var body = new JsonObject
            {
                ["status"] = newStatus,
                ["remarks"] = task["remarks"]?.DeepClone() ?? JsonValue.Create(""),
                ["rowVersion"] = task["rowVersion"].DeepClone()
            };
            if (!string.IsNullOrEmpty(pin)) body["pin"] = pin;

            var result = await api.Send("PUT", "crm/job-tasks/" + task["jobTaskId"], body);
            if (result is JsonObject updated)
                ApplyUpdatedTask(updated);
            else
            {
                busy = false;
                await LoadTasksAsync();
            }
        }
        catch (Exception ex)
        {
            BayPinSessionHelper.Invalidate(api, task);
            MessageBox.Show(this, "Failed to update task: " + ex.Message, "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            busy = false;
            UpdateButtonStates();
        }
    }

    private async Task UpdateSelectedTaskAsync()
    {
        if (busy) return;
        var task = SelectedTask;
        if (task == null) return;

        if (!BayPinSessionHelper.ResolveTaskPin(this, api, task, out string pin))
            return;

        var clone = (JsonObject)task.DeepClone();
        JsonObject updatedTask = null;

        using var dialog = new TenantTaskForm();
        dialog.Bind("Update Service Task Notes", clone, new()
        {
            new("remarks", "Mechanic notes", "text", false)
        }, async body =>
        {
            if (!string.IsNullOrEmpty(pin)) body["pin"] = pin;
            try
            {
                updatedTask = await api.Send("PUT", "crm/job-tasks/" + task["jobTaskId"], body) as JsonObject;
            }
            catch
            {
                BayPinSessionHelper.Invalidate(api, task);
                throw;
            }
        });

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            if (updatedTask != null)
                ApplyUpdatedTask(updatedTask);
            else
                await LoadTasksAsync();
        }
        UpdateButtonStates();
    }

    private async Task AssignSelectedTaskStaffAsync()
    {
        if (busy) return;
        var task = SelectedTask ?? jobTasks.FirstOrDefault(t => t["status"]?.ToString() == "Pending");
        if (task == null) return;
        string svcName = task["serviceNameSnapshot"]?.ToString() ?? task["serviceId"]?.ToString() ?? "";
        var taskCategory = CRM.infrastructure.services.MechanicEligibilityService.ClassifyServiceName(svcName);

        busy = true;
        UpdateButtonStates();
        try
        {
            var rawAssignees = (await api.Send("GET", "crm/assignees")).AsArray();
            var eligible = rawAssignees
                .Where(s =>
                {
                    var role = CRM.infrastructure.services.MechanicEligibilityService.NormalizeRole(s["role"]?.ToString());
                    return CRM.infrastructure.services.MechanicEligibilityService.IsRoleCompatibleWithJob(role, taskCategory, out _);
                })
                .Select(TenantAssignmentForm.ToChoice)
                .ToList();

            if (eligible.Count == 0)
            {
                MessageBox.Show(this, $"No active qualified staff members are available for '{svcName}' ({taskCategory}).", "Assign Staff", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool assignedOk = false;
            using var dialog = new TenantAssignmentForm();
            string currentUid = task["assignedUserId"]?.ToString();
            string scopeTitle = taskCategory == CRM.infrastructure.services.WorkshopJobCategory.Detailing ? "All Pending Detailing Tasks" : "All Pending Mechanical Tasks";
            dialog.Bind(
                $"Assign Staff — {scopeTitle}",
                new JsonObject { ["rowVersion"] = currentJob?["jobRowVersion"]?.DeepClone() ?? task["rowVersion"].DeepClone(), ["userId"] = !string.IsNullOrWhiteSpace(currentUid) ? JsonValue.Create(currentUid) : null },
                new() { new("userId", $"Qualified Staff ({taskCategory})", Required: true, Choices: eligible), new("reason", "Assignment reason", Required: true) },
                async body =>
                {
                    string chosenUid = body["userId"]?.ToString() ?? "";
                    var chosenNode = rawAssignees.FirstOrDefault(a => string.Equals(a["userId"]?.ToString(), chosenUid, StringComparison.OrdinalIgnoreCase));
                    var chosenRole = CRM.infrastructure.services.MechanicEligibilityService.NormalizeRole(chosenNode?["role"]?.ToString());

                    var taskAssignments = new JsonArray();
                    bool hasMech = false, hasDet = false;
                    foreach (var jt in jobTasks)
                    {
                        string st = jt["status"]?.ToString() ?? "Pending";
                        if (st is "Done" or "Completed" or "Cancelled" or "Withdrawn") continue;
                        string sName = jt["serviceNameSnapshot"]?.ToString() ?? jt["serviceId"]?.ToString() ?? "";
                        var cat = CRM.infrastructure.services.MechanicEligibilityService.ClassifyServiceName(sName);
                        if (cat == CRM.infrastructure.services.WorkshopJobCategory.Detailing) hasDet = true;
                        else hasMech = true;

                        bool compatible = CRM.infrastructure.services.MechanicEligibilityService.IsRoleCompatibleWithJob(chosenRole, cat, out _);
                        string uidForTask = (st == "Pending" && compatible)
                            ? chosenUid
                            : jt["assignedUserId"]?.ToString();

                        if (!string.IsNullOrWhiteSpace(uidForTask))
                        {
                            taskAssignments.Add(new JsonObject
                            {
                                ["jobTaskId"] = jt["jobTaskId"]!.DeepClone(),
                                ["userId"] = uidForTask
                            });
                        }
                    }

                    string leadUid = chosenRole == CRM.infrastructure.services.WorkshopRoleType.LeadMechanic
                        ? chosenUid
                        : currentJob?["responsibleMechanicUserId"]?.ToString();

                    if (hasMech && hasDet)
                    {
                        var currentLeadNode = rawAssignees.FirstOrDefault(a => string.Equals(a["userId"]?.ToString(), leadUid, StringComparison.OrdinalIgnoreCase));
                        if (CRM.infrastructure.services.MechanicEligibilityService.NormalizeRole(currentLeadNode?["role"]?.ToString()) != CRM.infrastructure.services.WorkshopRoleType.LeadMechanic)
                        {
                            leadUid = rawAssignees.FirstOrDefault(a =>
                                CRM.infrastructure.services.MechanicEligibilityService.NormalizeRole(a["role"]?.ToString()) == CRM.infrastructure.services.WorkshopRoleType.LeadMechanic)?["userId"]?.ToString();
                        }
                    }

                    var batchPayload = new JsonObject
                    {
                        ["jobLeadUserId"] = !string.IsNullOrWhiteSpace(leadUid) ? JsonValue.Create(leadUid) : null,
                        ["reason"] = body["reason"]?.ToString() ?? "Assigned department tasks",
                        ["rowVersion"] = (currentJob?["jobRowVersion"] ?? task["rowVersion"]).DeepClone(),
                        ["tasks"] = taskAssignments
                    };
                    await api.Send("PUT", $"crm/job-orders/{jobOrderId}/task-assignments", batchPayload);
                    assignedOk = true;
                });

            if (dialog.ShowDialog(this) == DialogResult.OK && assignedOk)
            {
                HasChanges = true;
                await LoadTasksAsync();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Failed to assign task staff: " + ex.Message, "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            busy = false;
            UpdateButtonStates();
        }
    }

    private async Task OpenJobOrderDetailsAsync()
    {
        if (busy || !int.TryParse(jobOrderId, out int jid)) return;
        using var jobDlg = new JobOrderDetailsDialogForm(
            api,
            jid,
            openWorkOrderAction != null ? async id => await openWorkOrderAction(id.ToString()) : null,
            hideQaActions);
        jobDlg.ShowDialog(this);
        if (jobDlg.HasChanges)
        {
            HasChanges = true;
            await LoadTasksAsync();
        }
    }
}
