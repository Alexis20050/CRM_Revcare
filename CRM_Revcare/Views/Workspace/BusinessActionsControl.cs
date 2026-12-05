#nullable enable
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal sealed class BusinessActionsControl : UserControl
{
    private static readonly Color NavyHeader = Color.FromArgb(30, 58, 95);
    private static readonly Color PageBg = Color.FromArgb(244, 246, 250);
    private static readonly Color CardBorder = Color.FromArgb(224, 230, 238);

    private readonly TenantApiClient api;
    private readonly ComboBox statusFilter;
    private readonly DataGridView grid;
    private readonly Button btnAdd, btnUpdateStatus, btnPromo, btnRefresh;
    private readonly Label[] kpiValues = new Label[4];
    private List<JsonObject> actions = new();

    public BusinessActionsControl(TenantApiClient api, Action? onBackToBi = null)
    {
        this.api = api;
        Dock = DockStyle.Fill;
        BackColor = PageBg;
        Padding = new Padding(14, 10, 14, 14);

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 48,
            Padding = new Padding(10, 8, 10, 6),
            BackColor = Color.White,
            WrapContents = false
        };
        toolbar.Paint += DrawBorder;

        statusFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 4, 8, 4) };
        statusFilter.Items.AddRange(["All Statuses", "Planned", "In Progress", "Completed"]);
        statusFilter.SelectedIndex = 0;

        if (onBackToBi != null)
        {
            var btnBack = new Button { Text = "← Back to BI", Size = new Size(106, 32), Margin = new Padding(0, 2, 10, 2) };
            RevCareTheme.StyleSecondaryButton(btnBack);
            btnBack.Click += (_, _) => onBackToBi();
            toolbar.Controls.Add(btnBack);
        }

        btnAdd = new Button { Text = "+ Document BI Action", Size = new Size(154, 32), Margin = new Padding(0, 2, 8, 2), Visible = api.HasFeature("Btn.Bi.CreateAction") };
        btnUpdateStatus = new Button { Text = "Update Status / Outcome", Size = new Size(164, 32), Margin = new Padding(0, 2, 8, 2), Enabled = false };
        btnPromo = new Button { Text = "+ Targeted Promotion", Size = new Size(150, 32), Margin = new Padding(0, 2, 8, 2), Visible = api.Has("Staff.Manage") && api.HasFeature("Btn.Bi.CreateAction") };
        btnRefresh = new Button { Text = "Refresh", Size = new Size(80, 32), Margin = new Padding(0, 2, 8, 2) };

        RevCareTheme.StylePrimaryButton(btnAdd);
        RevCareTheme.StyleSecondaryButton(btnUpdateStatus);
        RevCareTheme.StyleSecondaryButton(btnPromo);
        RevCareTheme.StyleSecondaryButton(btnRefresh);

        toolbar.Controls.AddRange([statusFilter, btnAdd, btnUpdateStatus, btnPromo, btnRefresh]);

        var kpiRow = new TableLayoutPanel { Dock = DockStyle.Top, Height = 82, ColumnCount = 4, Padding = new Padding(0, 10, 0, 10), BackColor = PageBg };
        for (int i = 0; i < 4; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        var kpiDefs = new (string Title, Color Accent)[]
        {
            ("Total Logged Actions", NavyHeader),
            ("Planned", Color.FromArgb(217, 119, 6)),
            ("In Progress", Color.FromArgb(37, 99, 235)),
            ("Completed", Color.FromArgb(22, 163, 74))
        };
        for (int i = 0; i < 4; i++)
        {
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(i == 0 ? 0 : 5, 0, i == 3 ? 0 : 5, 0) };
            card.Paint += DrawBorder;
            var stripe = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = kpiDefs[i].Accent };
            var lblT = new Label { Text = kpiDefs[i].Title, Location = new Point(14, 10), AutoSize = true, Font = new Font("Segoe UI", 8.25F, FontStyle.Bold), ForeColor = RevCareTheme.TextSecondary };
            var lblV = new Label { Text = "0", Location = new Point(14, 30), AutoSize = true, Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = Color.FromArgb(15, 23, 42) };
            kpiValues[i] = lblV;
            card.Controls.AddRange([lblV, lblT, stripe]);
            kpiRow.Controls.Add(card, i, 0);
        }

        var gridCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        gridCard.Paint += DrawBorder;
        var cardHdr = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = NavyHeader, Padding = new Padding(12, 0, 10, 0) };
        cardHdr.Controls.Add(new Label { Text = "Documented Business Intelligence Actions", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.White, Font = new Font("Segoe UI", 9.25F, FontStyle.Bold) });

        grid = new BufferedDataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            RowHeadersVisible = false,
            BorderStyle = BorderStyle.None,
            EnableHeadersVisualStyles = false,
            GridColor = Color.FromArgb(236, 240, 246),
            ColumnHeadersHeight = 34,
            RowTemplate = { Height = 32 }
        };
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = NavyHeader;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(15, 23, 42);

        gridCard.Controls.Add(grid);
        gridCard.Controls.Add(cardHdr);

        Controls.Add(gridCard);
        Controls.Add(kpiRow);
        Controls.Add(toolbar);

        statusFilter.SelectedIndexChanged += (_, _) => RenderGrid();
        grid.SelectionChanged += (_, _) => btnUpdateStatus.Enabled = SelectedAction != null;
        btnRefresh.Click += async (_, _) => await LoadAsync();
        btnAdd.Click += async (_, _) =>
        {
            if (await PlanBActionDialogs.ShowDocumentBiActionAsync(this, api))
                await LoadAsync();
        };
        btnPromo.Click += async (_, _) =>
        {
            if (await PlanBActionDialogs.ShowCreatePromotionAsync(this, api))
                MessageBox.Show(this, "Targeted promotion created and available in Retentions.", "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };
        btnUpdateStatus.Click += async (_, _) => await UpdateSelectedOutcomeAsync();
    }

    private JsonObject? SelectedAction
    {
        get
        {
            if (grid.CurrentRow?.DataBoundItem is DataRowView drv && int.TryParse(drv["ActionId"]?.ToString(), out int id))
                return actions.FirstOrDefault(a => a["actionId"]?.GetValue<int>() == id);
            return null;
        }
    }

    public async Task LoadAsync()
    {
        var node = await api.Send("GET", "crm/bi/actions");
        actions = node is JsonArray arr ? arr.OfType<JsonObject>().ToList() : new();
        RenderGrid();
    }

    private void RenderGrid()
    {
        string filter = statusFilter.SelectedIndex > 0 ? statusFilter.SelectedItem?.ToString() ?? "" : "";
        var filtered = string.IsNullOrEmpty(filter) ? actions : actions.Where(a => string.Equals(a["status"]?.ToString(), filter, StringComparison.OrdinalIgnoreCase)).ToList();

        var dt = new DataTable();
        dt.Columns.Add("ActionId", typeof(int));
        dt.Columns.Add("Source Finding", typeof(string));
        dt.Columns.Add("System Action", typeof(string));
        dt.Columns.Add("Target Group", typeof(string));
        dt.Columns.Add("Documented Reason", typeof(string));
        dt.Columns.Add("Responsible", typeof(string));
        dt.Columns.Add("Status", typeof(string));
        dt.Columns.Add("Actual Outcome", typeof(string));
        dt.Columns.Add("Created", typeof(string));

        foreach (var a in filtered)
        {
            dt.Rows.Add(
                a["actionId"]?.GetValue<int>() ?? 0,
                a["sourceFinding"]?.ToString() ?? "",
                a["systemAction"]?.ToString() ?? "",
                a["targetGroup"]?.ToString() ?? "",
                a["reason"]?.ToString() ?? "",
                a["responsibleStaff"]?.ToString() ?? "",
                a["status"]?.ToString() ?? "",
                a["actualOutcome"]?.ToString() ?? "",
                RevCareTheme.FormatUtcTimestamp(a["createdAtUtc"]?.ToString(), ""));
        }

        grid.DataSource = dt;
        if (grid.Columns.Contains("ActionId")) grid.Columns["ActionId"]!.Width = 70;
        if (grid.Columns.Contains("Status")) grid.Columns["Status"]!.Width = 95;
        kpiValues[0].Text = actions.Count.ToString();
        kpiValues[1].Text = actions.Count(a => string.Equals(a["status"]?.ToString(), "Planned", StringComparison.OrdinalIgnoreCase)).ToString();
        kpiValues[2].Text = actions.Count(a => string.Equals(a["status"]?.ToString(), "In Progress", StringComparison.OrdinalIgnoreCase)).ToString();
        kpiValues[3].Text = actions.Count(a => string.Equals(a["status"]?.ToString(), "Completed", StringComparison.OrdinalIgnoreCase)).ToString();
        btnUpdateStatus.Enabled = SelectedAction != null;
    }

    private static void DrawBorder(object? sender, PaintEventArgs e)
    {
        if (sender is Control c)
        {
            using var pen = new Pen(CardBorder, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, c.Width - 1, c.Height - 1);
        }
    }

    private async Task UpdateSelectedOutcomeAsync()
    {
        var act = SelectedAction;
        if (act == null) return;

        using var dlg = new Form
        {
            Text = $"Update BI Action #{act["actionId"]}",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(440, 250),
            BackColor = Color.White
        };
        var cmb = new ComboBox { Location = new Point(20, 36), Width = 396, DropDownStyle = ComboBoxStyle.DropDownList };
        cmb.Items.AddRange(["Planned", "In Progress", "Completed"]);
        cmb.SelectedItem = act["status"]?.ToString() ?? "Planned";
        var txtOutcome = new TextBox { Location = new Point(20, 92), Width = 396, Height = 72, Multiline = true, Text = act["actualOutcome"]?.ToString() ?? "" };
        var btnSave = new Button { Text = "Save Update", Location = new Point(220, 186), Size = new Size(106, 34) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(334, 186), Size = new Size(82, 34) };
        RevCareTheme.StylePrimaryButton(btnSave);
        RevCareTheme.StyleSecondaryButton(btnCancel);

        dlg.Controls.AddRange([
            new Label { Text = "Status", Location = new Point(20, 14), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) },
            cmb,
            new Label { Text = "Actual Outcome", Location = new Point(20, 70), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) },
            txtOutcome,
            btnSave, btnCancel
        ]);

        btnSave.Click += async (_, _) =>
        {
            btnSave.Enabled = false;
            try
            {
                await api.Send("PUT", $"crm/bi/actions/{act["actionId"]}/status", new JsonObject
                {
                    ["status"] = cmb.SelectedItem?.ToString() ?? "In Progress",
                    ["actualOutcome"] = txtOutcome.Text.Trim(),
                    ["rowVersion"] = act["rowVersion"]?.DeepClone()
                });
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(dlg, ex.Message, "RevCare", MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnSave.Enabled = true;
            }
        };

        if (dlg.ShowDialog(this) == DialogResult.OK)
            await LoadAsync();
    }
}
