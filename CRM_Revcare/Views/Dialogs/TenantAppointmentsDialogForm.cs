#nullable enable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal sealed class TenantAppointmentsDialogForm : Form
{
    private readonly TenantApiClient api;
    private readonly int? prefillCustomerId;
    private readonly int? prefillVehicleId;
    private readonly int? prefillInquiryId;
    private readonly DataGridView grid = new();
    private readonly ComboBox cmbStatusFilter = new();
    private readonly ComboBox cmbCustomer = new();
    private readonly ComboBox cmbVehicle = new();
    private readonly DateTimePicker dtpStart = new();
    private readonly TextBox txtService = new();
    private readonly TextBox txtNotes = new();

    public TenantAppointmentsDialogForm(
        TenantApiClient api,
        int? prefillCustomerId = null,
        int? prefillVehicleId = null,
        int? prefillInquiryId = null,
        string? prefillService = null,
        string? prefillNotes = null)
    {
        this.api = api;
        this.prefillCustomerId = prefillCustomerId;
        this.prefillVehicleId = prefillVehicleId;
        this.prefillInquiryId = prefillInquiryId;
        Text = "Appointments & Bay Scheduling";
        Size = new Size(980, 580);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(244, 246, 250);
        Font = new Font("Segoe UI", 9F);
        if (!string.IsNullOrWhiteSpace(prefillService)) txtService.Text = prefillService;
        if (!string.IsNullOrWhiteSpace(prefillNotes)) txtNotes.Text = prefillNotes;

        var topBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, BackColor = Color.White, Padding = new Padding(12, 8, 12, 8) };
        cmbStatusFilter.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbStatusFilter.Width = 140;
        cmbStatusFilter.Items.AddRange(["All", "Scheduled", "Confirmed", "Checked-In", "Completed", "Cancelled"]);
        cmbStatusFilter.SelectedIndex = 0;
        cmbStatusFilter.SelectedIndexChanged += async (_, _) => await LoadAppointmentsAsync();

        var btnConfirm = new Button { Text = "Confirm", Size = new Size(88, 30) };
        var btnCheckIn = new Button { Text = "Check-In → Job Order", Size = new Size(165, 30) };
        var btnCancelAppt = new Button { Text = "Cancel Appt", Size = new Size(105, 30) };
        RevCareTheme.StyleSecondaryButton(btnConfirm);
        RevCareTheme.StylePrimaryButton(btnCheckIn);
        RevCareTheme.StyleDangerButton(btnCancelAppt);

        btnConfirm.Click += async (_, _) => await UpdateStatusAsync("Confirmed");
        btnCheckIn.Click += async (_, _) => await ConvertToJobOrderAsync();
        btnCancelAppt.Click += async (_, _) => await UpdateStatusAsync("Cancelled");

        topBar.Controls.AddRange([
            new Label { Text = "Filter:", AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Margin = new Padding(0, 6, 4, 0) },
            cmbStatusFilter, btnConfirm, btnCheckIn, btnCancelAppt
        ]);

        var split = new SplitContainer { Dock = DockStyle.Fill, Padding = new Padding(12) };
        bool splitInit = false;
        void EnsureSplitWidth()
        {
            if (splitInit || split.Width < 500) return;
            split.Panel1MinSize = 320;
            split.Panel2MinSize = 310;
            split.SplitterDistance = Math.Max(320, split.Width - 340);
            splitInit = true;
        }
        split.HandleCreated += (_, _) => EnsureSplitWidth();
        split.SizeChanged += (_, _) => EnsureSplitWidth();
        grid.Dock = DockStyle.Fill;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.FixedSingle;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.ReadOnly = true;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        split.Panel1.Controls.Add(grid);

        var right = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(14) };
        int y = 12;
        void AddLbl(string t)
        {
            right.Controls.Add(new Label { Text = t, Location = new Point(14, y), AutoSize = true, Font = new Font("Segoe UI", 8.75F, FontStyle.Bold) });
            y += 20;
        }

        AddLbl("Customer:");
        var custHost = new TableLayoutPanel { Location = new Point(14, y), Size = new Size(285, 32), ColumnCount = 1, RowCount = 1, Margin = new Padding(0) };
        custHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        cmbCustomer.Dock = DockStyle.Fill;
        cmbCustomer.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbCustomer.SelectedIndexChanged += async (_, _) => await LoadVehiclesForCustomerAsync();
        custHost.Controls.Add(cmbCustomer, 0, 0);
        right.Controls.Add(custHost);
        y += 40;

        AddLbl("Vehicle:");
        cmbVehicle.SetBounds(14, y, 285, 26);
        cmbVehicle.DropDownStyle = ComboBoxStyle.DropDownList;
        right.Controls.Add(cmbVehicle);
        y += 38;

        AddLbl("Scheduled Date & Time:");
        dtpStart.SetBounds(14, y, 285, 26);
        dtpStart.Format = DateTimePickerFormat.Custom;
        dtpStart.CustomFormat = "yyyy-MM-dd HH:mm";
        dtpStart.Value = DateTime.Now.AddHours(2);
        right.Controls.Add(dtpStart);
        y += 38;

        AddLbl("Requested Service:");
        txtService.SetBounds(14, y, 285, 26);
        txtService.PlaceholderText = "e.g., Preventive Maintenance + Brake Check";
        right.Controls.Add(txtService);
        y += 38;

        AddLbl("Notes:");
        txtNotes.SetBounds(14, y, 285, 64);
        txtNotes.Multiline = true;
        right.Controls.Add(txtNotes);
        y += 76;

        var btnBook = new Button { Text = "Schedule Appointment", Location = new Point(14, y), Size = new Size(285, 34) };
        RevCareTheme.StylePrimaryButton(btnBook);
        btnBook.Click += async (_, _) => await BookAsync();
        right.Controls.Add(btnBook);

        split.Panel2.Controls.Add(right);
        Controls.Add(split);
        Controls.Add(topBar);

        Shown += async (_, _) => { await LoadCustomersAsync(); await LoadAppointmentsAsync(); };
    }

    private bool customerSearchAttached;

    private async Task LoadCustomersAsync()
    {
        var arr = await api.Send("GET", "crm/customers") as JsonArray;
        if (arr == null || IsDisposed) return;
        cmbCustomer.Items.Clear();
        var choices = new List<TenantChoice>();
        foreach (var c in arr.OfType<JsonObject>())
        {
            int id = c["customerId"]?.GetValue<int>() ?? 0;
            string name = c["fullName"]?.ToString() ?? "";
            cmbCustomer.Items.Add(new ComboItem(id, name));
            choices.Add(new TenantChoice(id.ToString(), name));
        }
        if (cmbCustomer.Items.Count > 0)
        {
            int idx = 0;
            if (prefillCustomerId.HasValue)
            {
                for (int i = 0; i < cmbCustomer.Items.Count; i++)
                    if (cmbCustomer.Items[i] is ComboItem ci && ci.Id == prefillCustomerId.Value) { idx = i; break; }
            }
            cmbCustomer.SelectedIndex = idx;
        }
        if (!customerSearchAttached && choices.Count > 0)
        {
            SearchableComboBoxHelper.Attach(this, cmbCustomer, choices, "Search or select customer...");
            customerSearchAttached = true;
        }
    }

    private async Task LoadVehiclesForCustomerAsync()
    {
        if (cmbCustomer.SelectedItem is not ComboItem cust) return;
        var arr = await api.Send("GET", $"crm/customers/{cust.Id}/vehicles") as JsonArray;
        if (arr == null || IsDisposed) return;
        cmbVehicle.Items.Clear();
        foreach (var v in arr.OfType<JsonObject>())
        {
            int id = v["vehicleId"]?.GetValue<int>() ?? 0;
            string label = $"{v["plateNumber"]} - {v["make"]} {v["model"]}";
            cmbVehicle.Items.Add(new ComboItem(id, label));
        }
        if (cmbVehicle.Items.Count > 0)
        {
            int idx = 0;
            if (prefillVehicleId.HasValue)
            {
                for (int i = 0; i < cmbVehicle.Items.Count; i++)
                    if (cmbVehicle.Items[i] is ComboItem vi && vi.Id == prefillVehicleId.Value) { idx = i; break; }
            }
            cmbVehicle.SelectedIndex = idx;
        }
    }

    private async Task LoadAppointmentsAsync()
    {
        string status = cmbStatusFilter.SelectedItem?.ToString() ?? "All";
        var arr = await api.Send("GET", $"crm/appointments?status={Uri.EscapeDataString(status)}") as JsonArray;
        if (arr == null || IsDisposed) return;

        var rows = arr.OfType<JsonObject>().Select(a => new AppointmentRow(
            a["appointmentId"]?.GetValue<int>() ?? 0,
            a["customerNameSnapshot"]?.ToString() ?? "",
            a["vehicleDetailsSnapshot"]?.ToString() ?? "",
            a["serviceSummary"]?.ToString() ?? "",
            a["scheduledStartUtc"] != null ? DateTime.Parse(a["scheduledStartUtc"]!.ToString()).ToLocalTime().ToString("g") : "",
            a["status"]?.ToString() ?? "",
            a["convertedJobOrderId"]?.GetValue<int?>()
        )).ToList();
        grid.DataSource = rows;
    }

    private async Task BookAsync()
    {
        if (cmbCustomer.SelectedItem is not ComboItem cust || cmbVehicle.SelectedItem is not ComboItem veh)
        {
            MessageBox.Show(this, "Select both a customer and vehicle.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        try
        {
            var body = new JsonObject
            {
                ["customerId"] = cust.Id,
                ["vehicleId"] = veh.Id,
                ["serviceSummary"] = txtService.Text.Trim(),
                ["scheduledStartUtc"] = dtpStart.Value.ToUniversalTime().ToString("O"),
                ["notes"] = txtNotes.Text.Trim()
            };
            if (prefillInquiryId.HasValue) body["inquiryId"] = prefillInquiryId.Value;
            await api.Send("POST", "crm/appointments", body);
            txtService.Text = "";
            txtNotes.Text = "";
            await LoadAppointmentsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Appointment Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task UpdateStatusAsync(string status)
    {
        if (grid.CurrentRow?.DataBoundItem is not AppointmentRow row) return;
        try
        {
            await api.Send("PUT", $"crm/appointments/{row.AppointmentId}", new JsonObject { ["status"] = status });
            await LoadAppointmentsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Appointment Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task ConvertToJobOrderAsync()
    {
        if (grid.CurrentRow?.DataBoundItem is not AppointmentRow row) return;
        try
        {
            var res = await api.Send("POST", $"crm/appointments/{row.AppointmentId}/convert");
            int? jobId = res?["jobOrderId"]?.GetValue<int?>();
            MessageBox.Show(this, $"Checked in and created Job Order #{jobId}.", "Appointment Converted", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await LoadAppointmentsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Conversion Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private sealed record ComboItem(int Id, string Label) { public override string ToString() => Label; }
    private sealed record AppointmentRow(int AppointmentId, string Customer, string Vehicle, string Service, string Scheduled, string Status, int? JobOrderId);
}
