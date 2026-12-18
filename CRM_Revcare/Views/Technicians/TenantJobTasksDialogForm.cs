using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;
using crm.domain.entities;

namespace CRM_Revcare_
{
    internal partial class TenantJobTasksDialogForm : Form
    {
        private readonly TenantApiClient api;
        private readonly string jobOrderId;
        private readonly Func<string, Task> openWorkOrderAction;
        private readonly bool hideQaActions;
        private List<JsonObject> allTasks = new();
        private List<JsonObject> jobTasks = new();
        private JsonObject currentJob;
        private int currentPage = 1;
        private int totalPages = 1;
        private string sortColumn = "";
        private bool sortAscending = true;
        private Button firstPageBtn, prevPageBtn, nextPageBtn, lastPageBtn;
        private Label pageInfoLabel;

        public TenantJobTasksDialogForm(TenantApiClient api, string jobOrderId, Func<string, Task> openWorkOrder = null, bool hideQa = false)
        {
            InitializeComponent();
            this.api = api ?? throw new ArgumentNullException(nameof(api));
            this.jobOrderId = jobOrderId ?? throw new ArgumentNullException(nameof(jobOrderId));
            this.openWorkOrderAction = openWorkOrder;
            this.hideQaActions = hideQa;

            var pagerBar = TableViewHelper.CreatePagerBar(
                () => { if (currentPage != 1) { currentPage = 1; RenderTasksPage(false); } },
                () => { if (currentPage > 1) { currentPage--; RenderTasksPage(false); } },
                () => { if (currentPage < totalPages) { currentPage++; RenderTasksPage(false); } },
                () => { if (currentPage != totalPages) { currentPage = totalPages; RenderTasksPage(false); } },
                out firstPageBtn, out prevPageBtn, out pageInfoLabel, out nextPageBtn, out lastPageBtn);
            Controls.Add(pagerBar);
            tasksGrid.BringToFront();

            tasksGrid.AutoGenerateColumns = false;
            GridRowNumbering.Enable(tasksGrid, () => (currentPage - 1) * TableViewHelper.DefaultPageSize);
            TaskIdCol.DataPropertyName = "jobTaskId";
            ServiceNameCol.DataPropertyName = "serviceId";
            StatusCol.DataPropertyName = "status";
            ReviewStatusCol.DataPropertyName = "reviewStatus";
            AssignedToCol.DataPropertyName = "assignedTo";
            RemarksCol.DataPropertyName = "remarks";

            tasksGrid.SelectionChanged += (_, _) => UpdateButtonStates();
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
                currentPage = 1;
                RenderTasksPage(false);
            };
            btnStartTask.Click += async (_, _) => await ChangeSelectedTaskStatus("Ongoing");
            btnFinishTask.Click += async (_, _) => await ChangeSelectedTaskStatus("Done");
            btnSubmitReview.Click += async (_, _) => await SubmitSelectedTaskForReview();
            btnRefresh.Click += async (_, _) => await LoadTasksAsync();
            btnPrintWorkOrder.Click += async (_, _) =>
            {
                if (openWorkOrderAction != null)
                {
                    await openWorkOrderAction(jobOrderId);
                }
            };
            btnClose.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };

            Shown += async (_, _) => await LoadTasksAsync();
        }

        private JsonObject SelectedTask =>
            tasksGrid.SelectedRows.Count > 0 && tasksGrid.SelectedRows[0].DataBoundItem is DataRowView view
                ? jobTasks.FirstOrDefault(t => t["jobTaskId"]?.ToString() == view["jobTaskId"]?.ToString())
                : null;

        private void UpdateButtonStates()
        {
            var task = SelectedTask;
            bool hasSel = task != null;
            bool canUpdate = api.Has("Tasks.Update") || api.Has("Tasks.UpdateAssigned");
            bool canQa = api.Has("Jobs.Complete");

            string jobStatus = currentJob?["jobStatus"]?.ToString() ?? "";
            bool jobActive = jobStatus == "In Progress";
            string taskStatus = task?["status"]?.ToString() ?? "";
            string reviewStatus = task?["reviewStatus"]?.ToString() ?? "Not Submitted";
            bool unlocked = reviewStatus is not ("Submitted" or "Approved");

            btnStartTask.Visible = canUpdate;
            btnFinishTask.Visible = canUpdate;
            btnSubmitReview.Visible = !hideQaActions && canUpdate;
            ReviewStatusCol.Visible = !hideQaActions;
            btnStartTask.Enabled = hasSel && jobActive && canUpdate && unlocked && taskStatus == "Pending";
            btnFinishTask.Enabled = hasSel && jobActive && canUpdate && unlocked && taskStatus == "Ongoing";
            btnSubmitReview.Enabled = hasSel && jobActive && canUpdate && unlocked && taskStatus == "Done";
            btnPrintWorkOrder.Enabled = openWorkOrderAction != null;
            btnPrintWorkOrder.Visible = openWorkOrderAction != null;
        }

        private async Task LoadTasksAsync()
        {
            try
            {
                var data = await api.Send("GET", "crm/workshop");
                allTasks = data.AsArray().Select(n => (JsonObject)n).ToList();

                // Find job metadata
                currentJob = allTasks.FirstOrDefault(t => t["jobOrderId"]?.ToString() == jobOrderId);
                jobTasks = allTasks.Where(t => t["jobOrderId"]?.ToString() == jobOrderId && (t["jobTaskId"]?.GetValue<long>() ?? 0) > 0).ToList();

                string formattedJob = int.TryParse(jobOrderId, out int jid) ? RecordReference.JobOrder(jid) : $"Job #{jobOrderId}";
                lblTitle.Text = $"{formattedJob} — Assigned Tasks ({jobTasks.Count} service(s))";
                string cust = currentJob?["customer"]?.ToString() ?? "N/A";
                string vehicle = currentJob?["vehicleDetails"]?.ToString() ?? "N/A";
                string stage = currentJob?["jobStatus"]?.ToString() ?? "In Queue";

                lblCustomer.Text = $"Customer: {cust}";
                lblVehicle.Text = $"Vehicle: {vehicle}";
                lblStatus.Text = $"Status: {stage}";

                RenderTasksPage(stage is "In Progress" or "QA Checking");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Failed to load tasks: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RenderTasksPage(bool autoSelectActive)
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

            var pageTasks = TableViewHelper.SlicePage(jobTasks, currentPage, TableViewHelper.DefaultPageSize, out currentPage, out totalPages);
            tasksGrid.DataSource = BuildTasksTable(pageTasks);

            foreach (DataGridViewColumn col in tasksGrid.Columns)
            {
                if (col.Name == GridRowNumbering.RowNumberColumnName) { col.SortMode = DataGridViewColumnSortMode.NotSortable; continue; }
                col.SortMode = DataGridViewColumnSortMode.Programmatic;
                col.HeaderCell.SortGlyphDirection = string.Equals(col.DataPropertyName, sortColumn, StringComparison.OrdinalIgnoreCase)
                    ? (sortAscending ? SortOrder.Ascending : SortOrder.Descending)
                    : SortOrder.None;
            }
            TableViewHelper.UpdatePagerControls(firstPageBtn, prevPageBtn, pageInfoLabel, nextPageBtn, lastPageBtn, currentPage, totalPages, jobTasks.Count, TableViewHelper.DefaultPageSize);

            tasksGrid.ClearSelection();
            tasksGrid.CurrentCell = null;
            if (autoSelectActive && pageTasks.Count > 0)
            {
                int defaultIdx = pageTasks.FindIndex(t => t["status"]?.ToString() is "Pending" or "Ongoing");
                if (defaultIdx < 0) defaultIdx = 0;
                var firstVisibleCol = tasksGrid.Columns.Cast<DataGridViewColumn>().FirstOrDefault(c => c.Visible);
                if (firstVisibleCol != null && defaultIdx < tasksGrid.Rows.Count)
                {
                    tasksGrid.Rows[defaultIdx].Selected = true;
                    tasksGrid.CurrentCell = tasksGrid.Rows[defaultIdx].Cells[firstVisibleCol.Index];
                }
            }
            UpdateButtonStates();
        }

        private static DataTable BuildTasksTable(List<JsonObject> tasks)
        {
            var table = new DataTable();
            table.Columns.Add("jobTaskId");
            table.Columns.Add("serviceId");
            table.Columns.Add("status");
            table.Columns.Add("reviewStatus");
            table.Columns.Add("assignedTo");
            table.Columns.Add("remarks");

            foreach (var task in tasks)
            {
                var row = table.NewRow();
                row["jobTaskId"] = task["jobTaskId"]?.ToString() ?? "";
                row["serviceId"] = task["serviceNameSnapshot"]?.ToString()
                    ?? task["serviceId"]?.ToString()
                    ?? "";
                row["status"] = task["status"]?.ToString() ?? "";
                row["reviewStatus"] = task["reviewStatus"]?.ToString() ?? "Not Submitted";
                row["assignedTo"] = task["assignedTo"]?.ToString() ?? "Unassigned";
                row["remarks"] = task["remarks"]?.ToString() ?? "";
                table.Rows.Add(row);
            }

            return table;
        }

        private async Task ChangeSelectedTaskStatus(string newStatus)
        {
            var task = SelectedTask;
            if (task == null) return;
            try
            {
                await api.Send("PUT", "crm/job-tasks/" + task["jobTaskId"], new JsonObject
                {
                    ["status"] = newStatus,
                    ["remarks"] = task["remarks"]?.DeepClone() ?? JsonValue.Create(""),
                    ["rowVersion"] = task["rowVersion"].DeepClone()
                });
                await LoadTasksAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Failed to update task: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task SubmitSelectedTaskForReview()
        {
            var task = SelectedTask;
            if (task == null) return;
            using var dialog = new TenantTaskReviewForm();
            dialog.Bind("Submit task for review",
                new JsonObject { ["rowVersion"] = task["rowVersion"].DeepClone(), ["result"] = "Submitted" },
                new() { new TenantField("notes", "Review notes", Required: false) },
                async body => { await api.Send("POST", "crm/job-tasks/" + task["jobTaskId"] + "/submit", body); });
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                await LoadTasksAsync();
            }
        }
    }
}
