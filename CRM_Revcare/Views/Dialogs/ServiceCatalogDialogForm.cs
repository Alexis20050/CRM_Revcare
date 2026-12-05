#nullable enable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal sealed class ServiceCatalogDialogForm : Form
{
    private readonly TenantApiClient api;
    private readonly DataGridView grid = new();
    private readonly TextBox txtName = new();
    private readonly ComboBox cmbCategory = new();
    private readonly NumericUpDown numPrice = new();
    private readonly NumericUpDown numHours = new();
    private readonly CheckBox chkActive = new();
    private readonly Button btnSave = new();
    private readonly Button btnNew = new();
    private int? editingServiceId;

    public ServiceCatalogDialogForm(TenantApiClient api)
    {
        this.api = api;
        Text = "Manage Services & Pricing Catalog";
        Size = new Size(860, 540);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(244, 246, 250);
        Font = new Font("Segoe UI", 9F);

        var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 510, Padding = new Padding(12) };

        grid.Dock = DockStyle.Fill;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.FixedSingle;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.ReadOnly = true;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.SelectionChanged += (_, _) => PopulateEditorFromSelection();
        split.Panel1.Controls.Add(grid);

        var editor = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(16) };
        int y = 14;
        void AddLbl(string text)
        {
            editor.Controls.Add(new Label { Text = text, Location = new Point(16, y), AutoSize = true, Font = new Font("Segoe UI", 8.75F, FontStyle.Bold) });
            y += 20;
        }

        AddLbl("Service Name:");
        txtName.SetBounds(16, y, 280, 26);
        editor.Controls.Add(txtName);
        y += 38;

        AddLbl("Category:");
        cmbCategory.SetBounds(16, y, 280, 26);
        cmbCategory.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbCategory.Items.AddRange(["Mechanical", "Detailing", "Diagnostics", "Maintenance"]);
        cmbCategory.SelectedIndex = 0;
        editor.Controls.Add(cmbCategory);
        y += 38;

        AddLbl("Standard Price (PHP):");
        numPrice.SetBounds(16, y, 160, 26);
        numPrice.Maximum = 500000;
        numPrice.DecimalPlaces = 2;
        numPrice.Increment = 100;
        editor.Controls.Add(numPrice);
        y += 38;

        AddLbl("Estimated Labor Hours:");
        numHours.SetBounds(16, y, 160, 26);
        numHours.Maximum = 100;
        numHours.DecimalPlaces = 1;
        numHours.Increment = 0.5m;
        numHours.Value = 1.0m;
        editor.Controls.Add(numHours);
        y += 38;

        chkActive.Text = "Active (available for Job Orders & Estimates)";
        chkActive.Checked = true;
        chkActive.SetBounds(16, y, 290, 24);
        editor.Controls.Add(chkActive);
        y += 40;

        btnSave.Text = "Save Service";
        btnSave.SetBounds(16, y, 135, 34);
        RevCareTheme.StylePrimaryButton(btnSave);
        btnSave.Click += async (_, _) => await SaveAsync();

        btnNew.Text = "New Service";
        btnNew.SetBounds(160, y, 135, 34);
        RevCareTheme.StyleSecondaryButton(btnNew);
        btnNew.Click += (_, _) => ClearEditor();

        editor.Controls.AddRange([btnSave, btnNew]);
        split.Panel2.Controls.Add(editor);
        Controls.Add(split);

        Shown += async (_, _) => await LoadServicesAsync();
    }

    private async Task LoadServicesAsync()
    {
        var arr = await api.Send("GET", "crm/services") as JsonArray;
        if (arr == null || IsDisposed) return;

        var rows = arr.OfType<JsonObject>().Select(s => new ServiceRow(
            s["serviceId"]?.GetValue<int>() ?? 0,
            s["serviceName"]?.ToString() ?? "",
            s["category"]?.ToString() ?? "Mechanical",
            s["price"]?.GetValue<decimal>() ?? 0m,
            s["estimatedHours"]?.GetValue<decimal>() ?? 1m,
            s["isActive"]?.GetValue<bool>() ?? true
        )).ToList();

        grid.DataSource = rows;
    }

    private void PopulateEditorFromSelection()
    {
        if (grid.CurrentRow?.DataBoundItem is not ServiceRow row) return;
        editingServiceId = row.ServiceId;
        txtName.Text = row.ServiceName;
        cmbCategory.SelectedItem = cmbCategory.Items.Contains(row.Category) ? row.Category : "Mechanical";
        numPrice.Value = Math.Clamp(row.Price, numPrice.Minimum, numPrice.Maximum);
        numHours.Value = Math.Clamp(row.EstimatedHours, numHours.Minimum, numHours.Maximum);
        chkActive.Checked = row.IsActive;
        btnSave.Text = "Update Service";
    }

    private void ClearEditor()
    {
        editingServiceId = null;
        txtName.Text = "";
        cmbCategory.SelectedIndex = 0;
        numPrice.Value = 500m;
        numHours.Value = 1.0m;
        chkActive.Checked = true;
        btnSave.Text = "Add Service";
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(txtName.Text))
        {
            MessageBox.Show(this, "Service name is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var body = new JsonObject
        {
            ["serviceName"] = txtName.Text.Trim(),
            ["category"] = cmbCategory.SelectedItem?.ToString() ?? "Mechanical",
            ["price"] = numPrice.Value,
            ["estimatedHours"] = numHours.Value,
            ["isActive"] = chkActive.Checked
        };

        try
        {
            if (editingServiceId.HasValue)
                await api.Send("PUT", $"crm/services/{editingServiceId.Value}", body);
            else
                await api.Send("POST", "crm/services", body);

            await LoadServicesAsync();
            ClearEditor();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Service Catalog Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private sealed record ServiceRow(int ServiceId, string ServiceName, string Category, decimal Price, decimal EstimatedHours, bool IsActive);
}
