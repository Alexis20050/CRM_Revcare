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
    private readonly TextBox txtSearch = new();
    private readonly TextBox txtName = new();
    private readonly NumericUpDown numPrice = new();
    private readonly CheckBox chkActive = new();
    private readonly Label lblError = new();
    private readonly Button btnSave = new();
    private readonly Button btnNew = new();

    private List<ServiceRow> allRows = new();
    private int? editingServiceId;
    private JsonNode? editingRowVersion;

    public ServiceCatalogDialogForm(TenantApiClient api)
    {
        this.api = api;
        Text = "Manage Services & Pricing Catalog";
        Size = new Size(920, 560);
        MinimumSize = new Size(820, 480);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(244, 246, 250);
        Font = new Font("Segoe UI", 9F);

        var header = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Color.FromArgb(30, 58, 95) };
        header.Controls.Add(new Label
        {
            Text = "Manage Services & Pricing Catalog",
            UseMnemonic = false,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            Location = new Point(18, 8),
            AutoSize = true
        });
        header.Controls.Add(new Label
        {
            Text = "Configure active workshop services and standard pricing for Job Orders and Estimates.",
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.5F),
            Location = new Point(18, 32),
            AutoSize = true
        });
        Controls.Add(header);

        var split = new SplitContainer { Dock = DockStyle.Fill, Padding = new Padding(14), BackColor = Color.FromArgb(244, 246, 250) };
        bool splitInit = false;
        void EnsureSplitWidth()
        {
            if (splitInit || split.Width < 700) return;
            split.Panel1MinSize = 440;
            split.Panel2MinSize = 320;
            split.SplitterDistance = Math.Max(440, split.Width - 355);
            splitInit = true;
        }
        split.HandleCreated += (_, _) => EnsureSplitWidth();
        split.SizeChanged += (_, _) => EnsureSplitWidth();

        // Left: Search bar + Services Grid
        var leftCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(12) };
        leftCard.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(226, 232, 240));
            e.Graphics.DrawRectangle(pen, 0, 0, leftCard.Width - 1, leftCard.Height - 1);
        };

        var searchBar = new Panel { Dock = DockStyle.Top, Height = 38, Padding = new Padding(0, 0, 0, 10) };
        txtSearch.Dock = DockStyle.Fill;
        txtSearch.PlaceholderText = "Search services by name...";
        txtSearch.TextChanged += (_, _) => BindFilteredGrid();
        searchBar.Controls.Add(txtSearch);

        grid.Dock = DockStyle.Fill;
        RevCareTheme.StyleEnterpriseGrid(grid);
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.ReadOnly = true;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.SelectionChanged += (_, _) => PopulateEditorFromSelection();

        leftCard.Controls.Add(grid);
        leftCard.Controls.Add(searchBar);
        split.Panel1.Controls.Add(leftCard);

        // Right: Clean Editor Card (only fields supported by /crm/services: Name, Price, IsActive)
        var editorCard = new Panel { Dock = DockStyle.Fill, Width = 340, BackColor = Color.White, Padding = new Padding(18) };
        editorCard.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(226, 232, 240));
            e.Graphics.DrawRectangle(pen, 0, 0, editorCard.Width - 1, editorCard.Height - 1);
        };

        var lblFormTitle = new Label
        {
            Text = "Service Details",
            Location = new Point(18, 16),
            AutoSize = true,
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42)
        };
        editorCard.Controls.Add(lblFormTitle);

        int y = 52;
        void AddLbl(string text)
        {
            editorCard.Controls.Add(new Label
            {
                Text = text,
                Location = new Point(18, y),
                AutoSize = true,
                UseMnemonic = false,
                Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85)
            });
            y += 22;
        }

        AddLbl("Service Name *");
        txtName.Location = new Point(18, y);
        txtName.Size = new Size(304, 28);
        txtName.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        txtName.PlaceholderText = "e.g., Preventive Maintenance Service";
        editorCard.Controls.Add(txtName);
        y += 42;

        AddLbl("Standard Price (PHP) *");
        numPrice.Location = new Point(18, y);
        numPrice.Size = new Size(200, 28);
        numPrice.Maximum = 500000;
        numPrice.DecimalPlaces = 2;
        numPrice.Increment = 100;
        numPrice.ThousandsSeparator = true;
        editorCard.Controls.Add(numPrice);
        y += 44;

        chkActive.Text = "Active (available for Job Orders & Estimates)";
        chkActive.Checked = true;
        chkActive.Location = new Point(18, y);
        chkActive.Size = new Size(editorCard.ClientSize.Width - 36, 36);
        chkActive.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        chkActive.UseMnemonic = false;
        editorCard.Controls.Add(chkActive);
        y += 42;

        lblError.Location = new Point(18, y);
        lblError.Size = new Size(editorCard.ClientSize.Width - 36, 36);
        lblError.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblError.ForeColor = RevCareTheme.Danger;
        lblError.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        editorCard.Controls.Add(lblError);
        y += 42;

        btnSave.Text = "Update Service";
        btnSave.Location = new Point(18, y);
        btnSave.Size = new Size(140, 36);
        RevCareTheme.StylePrimaryButton(btnSave);
        btnSave.Click += async (_, _) => await SaveAsync();

        btnNew.Text = "+ New Service";
        btnNew.Location = new Point(168, y);
        btnNew.Size = new Size(132, 36);
        RevCareTheme.StyleSecondaryButton(btnNew);
        btnNew.Click += (_, _) => ClearEditor();

        editorCard.Controls.AddRange([btnSave, btnNew]);
        split.Panel2.Controls.Add(editorCard);

        Controls.Add(split);
        Controls.Add(header);
        header.SendToBack();
        split.BringToFront();

        AcceptButton = btnSave;
        Shown += async (_, _) => await LoadServicesAsync();
    }

    private async Task LoadServicesAsync()
    {
        var arr = await api.Send("GET", "crm/services") as JsonArray;
        if (arr == null || IsDisposed) return;

        allRows = arr.OfType<JsonObject>().Select(s => new ServiceRow(
            s["serviceId"]?.GetValue<int>() ?? s["id"]?.GetValue<int>() ?? 0,
            s["name"]?.ToString() ?? s["serviceName"]?.ToString() ?? "",
            s["price"]?.GetValue<decimal>() ?? 0m,
            s["isActive"]?.GetValue<bool>() ?? true,
            s["rowVersion"]?.DeepClone()
        )).ToList();

        BindFilteredGrid();
    }

    private void BindFilteredGrid()
    {
        string q = txtSearch.Text.Trim();
        var visible = string.IsNullOrEmpty(q)
            ? allRows
            : allRows.Where(r => r.ServiceName.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

        grid.DataSource = visible;
        if (grid.Columns["ServiceId"] is { } colId) colId.Visible = false;
        if (grid.Columns["RowVersion"] is { } colRv) colRv.Visible = false;
        if (grid.Columns["ServiceName"] is { } colName)
        {
            colName.HeaderText = "Service Name";
            colName.FillWeight = 62;
        }
        if (grid.Columns["Price"] is { } colPrice)
        {
            colPrice.HeaderText = "Price (PHP)";
            colPrice.DefaultCellStyle.Format = "N2";
            colPrice.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colPrice.FillWeight = 22;
        }
        if (grid.Columns["IsActive"] is { } colAct)
        {
            colAct.HeaderText = "Active";
            colAct.FillWeight = 16;
        }

        if (visible.Count == 0)
            ClearEditor();
    }

    private void PopulateEditorFromSelection()
    {
        if (grid.CurrentRow?.DataBoundItem is not ServiceRow row) return;
        lblError.Text = "";
        editingServiceId = row.ServiceId;
        editingRowVersion = row.RowVersion?.DeepClone();
        txtName.Text = row.ServiceName;
        numPrice.Value = Math.Clamp(row.Price, numPrice.Minimum, numPrice.Maximum);
        chkActive.Checked = row.IsActive;
        btnSave.Text = "Update Service";
    }

    private void ClearEditor()
    {
        lblError.Text = "";
        editingServiceId = null;
        editingRowVersion = null;
        grid.ClearSelection();
        txtName.Text = "";
        numPrice.Value = 500m;
        chkActive.Checked = true;
        btnSave.Text = "Add Service";
        txtName.Focus();
    }

    private async Task SaveAsync()
    {
        lblError.Text = "";
        if (string.IsNullOrWhiteSpace(txtName.Text))
        {
            lblError.Text = "Service name is required.";
            return;
        }

        var body = new JsonObject
        {
            ["name"] = txtName.Text.Trim(),
            ["price"] = numPrice.Value,
            ["isActive"] = chkActive.Checked
        };
        if (editingServiceId.HasValue && editingRowVersion != null)
            body["rowVersion"] = editingRowVersion.DeepClone();

        UseWaitCursor = true;
        btnSave.Enabled = false;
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
            lblError.Text = ex.Message;
        }
        finally
        {
            UseWaitCursor = false;
            btnSave.Enabled = true;
        }
    }

    private sealed record ServiceRow(int ServiceId, string ServiceName, decimal Price, bool IsActive, JsonNode? RowVersion);
}
