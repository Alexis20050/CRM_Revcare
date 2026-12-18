#nullable enable
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal sealed class TermsPolicyControl : UserControl
{
    private static readonly Color NavyHeader = Color.FromArgb(30, 58, 95);
    private static readonly Color PageBg = RevCareTheme.AppBg;
    private static readonly Color CardBorder = RevCareTheme.Border;

    private readonly TenantApiClient api;
    private readonly Label activeVersionLabel;
    private readonly Label previewStatusPill;
    private readonly DataGridView versionsGrid;
    private readonly TextBox policyPreviewBox;
    private readonly Button btnActivate, btnPrint, btnExportPdf, btnRefresh, btnPublish, btnLoadTemplate;
    private readonly Panel publishCard;
    private readonly TextBox txtVersion, txtTitle, txtClauses;
    private readonly CheckBox chkActivateImmediately;

    private List<JsonObject> versions = new();
    private bool busy;

    public TermsPolicyControl(TenantApiClient api)
    {
        this.api = api;
        Dock = DockStyle.Fill;
        BackColor = PageBg;
        Padding = new Padding(14, 10, 14, 14);

        bool canEdit = api.Has("Staff.Manage") && api.HasFeature("Btn.Terms.EditPolicy");

        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = Color.White,
            Padding = new Padding(14, 9, 14, 9)
        };
        topBar.Paint += DrawCardBorder;

        activeVersionLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Active Policy: Loading...",
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseMnemonic = false,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextPrimary
        };

        var topActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 0),
            BackColor = Color.White
        };

        btnRefresh = new Button { Text = "Refresh", Size = new Size(84, 30), Margin = new Padding(6, 0, 0, 0) };
        RevCareTheme.StyleSecondaryButton(btnRefresh);
        btnRefresh.Height = 30;
        btnRefresh.Click += async (_, _) => await LoadAsync();
        topActions.Controls.Add(btnRefresh);

        btnExportPdf = new Button { Text = "Export PDF", Size = new Size(96, 30), Margin = new Padding(6, 0, 0, 0), Enabled = false };
        RevCareTheme.StyleDangerButton(btnExportPdf);
        btnExportPdf.BackColor = Color.FromArgb(185, 28, 28);
        btnExportPdf.Height = 30;
        btnExportPdf.Click += (_, _) => ExportSelectedPolicyPdf();
        topActions.Controls.Add(btnExportPdf);

        btnPrint = new Button { Text = "Print / Preview", Size = new Size(118, 30), Margin = new Padding(6, 0, 0, 0), Enabled = false };
        RevCareTheme.StyleSecondaryButton(btnPrint);
        btnPrint.BackColor = NavyHeader;
        btnPrint.ForeColor = Color.White;
        btnPrint.FlatAppearance.BorderSize = 0;
        btnPrint.Height = 30;
        btnPrint.Click += (_, _) => PreviewSelectedPolicy();
        topActions.Controls.Add(btnPrint);

        btnActivate = new Button { Text = "Activate Selected", Size = new Size(138, 30), Margin = new Padding(0), Visible = canEdit, Enabled = false };
        RevCareTheme.StylePrimaryButton(btnActivate);
        btnActivate.Height = 30;
        btnActivate.Click += async (_, _) => await ActivateSelectedAsync();
        topActions.Controls.Add(btnActivate);

        topBar.Controls.Add(activeVersionLabel);
        topBar.Controls.Add(topActions);

        var mainSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 10,
            BackColor = PageBg,
            FixedPanel = FixedPanel.Panel2,
            Panel2Collapsed = !canEdit
        };
        void SyncMainSplit()
        {
            if (mainSplit.Panel2Collapsed || mainSplit.Width < 560) return;
            mainSplit.Panel1MinSize = 380;
            mainSplit.Panel2MinSize = 330;
            int target = Math.Clamp(mainSplit.Width - 380, mainSplit.Panel1MinSize, mainSplit.Width - mainSplit.Panel2MinSize);
            if (mainSplit.SplitterDistance != target) mainSplit.SplitterDistance = target;
        }
        mainSplit.HandleCreated += (_, _) => SyncMainSplit();
        mainSplit.SizeChanged += (_, _) => SyncMainSplit();

        var leftSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterWidth = 10,
            BackColor = PageBg
        };
        void SyncLeftSplit()
        {
            if (leftSplit.Height < 290) return;
            leftSplit.Panel1MinSize = 135;
            leftSplit.Panel2MinSize = 150;
            int desiredTop = Math.Clamp((int)(leftSplit.Height * 0.34), leftSplit.Panel1MinSize, 220);
            int target = Math.Clamp(desiredTop, leftSplit.Panel1MinSize, leftSplit.Height - leftSplit.Panel2MinSize);
            if (leftSplit.SplitterDistance != target) leftSplit.SplitterDistance = target;
        }
        leftSplit.HandleCreated += (_, _) => SyncLeftSplit();
        leftSplit.SizeChanged += (_, _) => SyncLeftSplit();

        // Top-left: Versions History Card
        var versionsCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        versionsCard.Paint += DrawCardBorder;
        var versionsHdr = CreateNavyHeader("Policy Versions & Revision History", canEdit ? "Select a version to review, print, or activate" : "Select a version to read or print");
        var versionsBody = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };

        versionsGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false
        };
        RevCareTheme.StyleEnterpriseGrid(versionsGrid);
        // Set Fill AFTER StyleEnterpriseGrid so Title spans the entire card width instead of truncating at 100px
        versionsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        versionsGrid.ScrollBars = ScrollBars.Vertical;
        versionsGrid.RowTemplate.Height = 32;
        versionsGrid.ColumnHeadersHeight = 34;
        versionsGrid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || versionsGrid.Columns[e.ColumnIndex].Name != "Status" || e.CellStyle == null) return;
            string st = e.Value?.ToString() ?? "";
            (e.CellStyle.BackColor, e.CellStyle.ForeColor) = st.Equals("Active", StringComparison.OrdinalIgnoreCase)
                ? (RevCareTheme.SuccessBg, Color.FromArgb(22, 101, 52))
                : (Color.FromArgb(241, 245, 249), RevCareTheme.TextSecondary);
            e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        };
        GridRowNumbering.Enable(versionsGrid);
        versionsGrid.SelectionChanged += (_, _) => DisplaySelectedVersion();

        versionsBody.Controls.Add(versionsGrid);
        versionsCard.Controls.AddRange([versionsBody, versionsHdr]);
        leftSplit.Panel1.Controls.Add(versionsCard);

        // Bottom-left: Clean Policy Document Preview Card
        var previewCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        previewCard.Paint += DrawCardBorder;

        var previewHdr = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = NavyHeader, Padding = new Padding(14, 0, 12, 0) };
        previewStatusPill = new Label
        {
            Text = "ACTIVE",
            Dock = DockStyle.Right,
            Width = 88,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = RevCareTheme.SuccessBg,
            ForeColor = Color.FromArgb(22, 101, 52),
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            UseMnemonic = false
        };
        previewHdr.Controls.Add(new Label
        {
            Text = "Selected Policy Clauses (Printable Document)",
            Dock = DockStyle.Fill,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.25F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        });
        previewHdr.Controls.Add(previewStatusPill);

        var previewBody = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(18, 14, 18, 14) };
        policyPreviewBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 10F),
            ForeColor = RevCareTheme.TextPrimary
        };
        previewBody.Controls.Add(policyPreviewBox);
        previewCard.Controls.AddRange([previewBody, previewHdr]);
        leftSplit.Panel2.Controls.Add(previewCard);

        mainSplit.Panel1.Controls.Add(leftSplit);

        // Right panel (Owner / Editor): Publish New Version Card
        publishCard = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(1) };
        publishCard.Paint += DrawCardBorder;
        var publishHdr = CreateNavyHeader("Publish New Terms Version", "");

        var publishBody = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 12, 14, 12), BackColor = Color.White };
        var publishLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 8,
            BackColor = Color.White
        };
        publishLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        publishLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Version lbl
        publishLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Version box
        publishLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Title lbl
        publishLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Title box
        publishLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Clauses lbl + Load Active btn
        publishLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // Clauses box
        publishLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Checkbox
        publishLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // Publish btn

        publishLayout.Controls.Add(new Label { Text = "Version (e.g. v2.0):", AutoSize = true, Margin = new Padding(0, 2, 0, 3), Font = new Font("Segoe UI", 8.75F, FontStyle.Bold) }, 0, 0);
        txtVersion = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), PlaceholderText = "e.g. v1.2", Font = new Font("Segoe UI", 9.5F) };
        publishLayout.Controls.Add(txtVersion, 0, 1);

        publishLayout.Controls.Add(new Label { Text = "Policy Title:", AutoSize = true, Margin = new Padding(0, 2, 0, 3), Font = new Font("Segoe UI", 8.75F, FontStyle.Bold) }, 0, 2);
        txtTitle = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), PlaceholderText = "Standard Workshop Terms & Cancellation Policy", Font = new Font("Segoe UI", 9.5F) };
        publishLayout.Controls.Add(txtTitle, 0, 3);

        var clausesHdrRow = new Panel { Dock = DockStyle.Fill, Height = 26, Margin = new Padding(0, 2, 0, 3) };
        btnLoadTemplate = new Button { Text = "Clone Selected", Dock = DockStyle.Right, Width = 108, Height = 24 };
        RevCareTheme.StyleSecondaryButton(btnLoadTemplate);
        btnLoadTemplate.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
        btnLoadTemplate.Click += (_, _) => PopulateDraftFromSelected();
        clausesHdrRow.Controls.Add(new Label
        {
            Text = "Clauses (one per line):",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold)
        });
        clausesHdrRow.Controls.Add(btnLoadTemplate);
        publishLayout.Controls.Add(clausesHdrRow, 0, 4);

        txtClauses = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Margin = new Padding(0, 0, 0, 8),
            Font = new Font("Segoe UI", 9.25F)
        };
        publishLayout.Controls.Add(txtClauses, 0, 5);

        chkActivateImmediately = new CheckBox
        {
            Text = "Set as active policy immediately",
            Checked = true,
            AutoSize = true,
            Margin = new Padding(0, 2, 0, 8),
            Font = new Font("Segoe UI", 9F)
        };
        publishLayout.Controls.Add(chkActivateImmediately, 0, 6);

        btnPublish = new Button { Text = "Publish New Version", Dock = DockStyle.Top, Height = 34, Margin = new Padding(0, 2, 0, 0) };
        RevCareTheme.StylePrimaryButton(btnPublish);
        btnPublish.Click += async (_, _) => await PublishAsync();
        publishLayout.Controls.Add(btnPublish, 0, 7);

        publishBody.Controls.Add(publishLayout);
        publishCard.Controls.AddRange([publishBody, publishHdr]);
        mainSplit.Panel2.Controls.Add(publishCard);

        Controls.Add(mainSplit);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 10, BackColor = PageBg });
        Controls.Add(topBar);
    }

    private static Panel CreateNavyHeader(string title, string hint)
    {
        var hdr = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = NavyHeader, Padding = new Padding(14, 0, 14, 0) };
        hdr.Controls.Add(new Label
        {
            Text = title,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.25F, FontStyle.Bold),
            UseMnemonic = false
        });
        if (!string.IsNullOrWhiteSpace(hint))
        {
            hdr.Controls.Add(new Label
            {
                Text = hint,
                Dock = DockStyle.Right,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 8.25F),
                UseMnemonic = false
            });
        }
        return hdr;
    }

    private static void DrawCardBorder(object? sender, PaintEventArgs e)
    {
        if (sender is Control c)
        {
            using var pen = new Pen(CardBorder, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, c.Width - 1, c.Height - 1);
        }
    }

    public async Task LoadAsync()
    {
        if (busy || IsDisposed) return;
        busy = true;
        try
        {
            var versionsNode = await api.Send("GET", "crm/terms/versions") as JsonArray;
            var activeNode = await api.Send("GET", "crm/terms") as JsonObject;
            if (IsDisposed) return;

            versions = versionsNode?.OfType<JsonObject>().ToList() ?? new List<JsonObject>();

            string activeVer = activeNode?["version"]?.ToString() ?? "v1.0";
            string activeTitle = activeNode?["title"]?.ToString() ?? "Workshop Terms & Conditions";
            activeVersionLabel.Text = $"Active Policy: {activeVer} — {activeTitle}";

            var dt = new DataTable();
            dt.Columns.Add("Version", typeof(string));
            dt.Columns.Add("Title", typeof(string));
            dt.Columns.Add("Status", typeof(string));
            dt.Columns.Add("Published", typeof(string));

            foreach (var v in versions)
            {
                bool isAct = v["isActive"]?.GetValue<bool>() ?? false;
                string pub = "Default Policy";
                if (DateTime.TryParse(v["publishedAtUtc"]?.ToString(), out var dtUtc))
                    pub = dtUtc.ToLocalTime().ToString("dd MMM yyyy, h:mm tt");
                dt.Rows.Add(
                    v["version"]?.ToString() ?? "",
                    v["title"]?.ToString() ?? "",
                    isAct ? "Active" : "Archived",
                    pub);
            }

            versionsGrid.DataSource = dt;
            if (versionsGrid.Columns.Contains(GridRowNumbering.RowNumberColumnName))
            {
                versionsGrid.Columns[GridRowNumbering.RowNumberColumnName]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                versionsGrid.Columns[GridRowNumbering.RowNumberColumnName]!.Width = 52;
            }
            if (versionsGrid.Columns.Contains("Version"))
            {
                versionsGrid.Columns["Version"]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                versionsGrid.Columns["Version"]!.Width = 90;
            }
            if (versionsGrid.Columns.Contains("Title"))
            {
                versionsGrid.Columns["Title"]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                versionsGrid.Columns["Title"]!.MinimumWidth = 200;
            }
            if (versionsGrid.Columns.Contains("Status"))
            {
                versionsGrid.Columns["Status"]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                versionsGrid.Columns["Status"]!.Width = 96;
            }
            if (versionsGrid.Columns.Contains("Published"))
            {
                versionsGrid.Columns["Published"]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                versionsGrid.Columns["Published"]!.Width = 175;
            }

            if (versionsGrid.Rows.Count > 0)
            {
                int activeIdx = versions.FindIndex(v => v["isActive"]?.GetValue<bool>() == true);
                versionsGrid.Rows[activeIdx >= 0 ? activeIdx : 0].Selected = true;
            }
            DisplaySelectedVersion();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, "Could not load terms policy: " + ex.Message, "Terms & Conditions", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            busy = false;
        }
    }

    private JsonObject? GetSelectedPolicy()
    {
        if (versionsGrid.SelectedRows.Count == 0)
            return versions.FirstOrDefault();
        int idx = versionsGrid.SelectedRows[0].Index;
        return idx >= 0 && idx < versions.Count ? versions[idx] : versions.FirstOrDefault();
    }

    private void DisplaySelectedVersion()
    {
        var selected = GetSelectedPolicy();
        if (selected == null)
        {
            policyPreviewBox.Text = "";
            btnActivate.Enabled = false;
            btnPrint.Enabled = false;
            btnExportPdf.Enabled = false;
            previewStatusPill.Visible = false;
            return;
        }

        string ver = selected["version"]?.ToString() ?? "";
        string title = selected["title"]?.ToString() ?? "";
        bool isAct = selected["isActive"]?.GetValue<bool>() ?? false;
        btnActivate.Enabled = !isAct && !busy;
        btnPrint.Enabled = true;
        btnExportPdf.Enabled = true;

        previewStatusPill.Visible = true;
        previewStatusPill.Text = isAct ? "ACTIVE" : "ARCHIVED";
        previewStatusPill.BackColor = isAct ? RevCareTheme.SuccessBg : Color.FromArgb(226, 232, 240);
        previewStatusPill.ForeColor = isAct ? Color.FromArgb(22, 101, 52) : RevCareTheme.TextSecondary;

        var sb = new StringBuilder();
        sb.AppendLine($"{ver} — {title}  ({(isAct ? "Active Policy" : "Archived Version")})");
        sb.AppendLine(new string('─', 72));
        sb.AppendLine();
        if (selected["terms"] is JsonArray clauses)
        {
            int n = 1;
            foreach (var c in clauses)
            {
                string text = c?.ToString() ?? "";
                sb.AppendLine(Regex.IsMatch(text.TrimStart(), @"^\d+\.") ? text : $"{n}. {text}");
                sb.AppendLine();
                n++;
            }
        }
        policyPreviewBox.Text = sb.ToString().TrimEnd();
    }

    private void PopulateDraftFromSelected()
    {
        var selected = GetSelectedPolicy();
        if (selected == null) return;
        string curVer = selected["version"]?.ToString() ?? "v1.0";
        txtVersion.Text = Regex.IsMatch(curVer, @"^v(\d+)\.(\d+)$", RegexOptions.IgnoreCase)
            ? Regex.Replace(curVer, @"^v(\d+)\.(\d+)$", m => $"v{m.Groups[1].Value}.{int.Parse(m.Groups[2].Value) + 1}")
            : $"{curVer}.1";
        txtTitle.Text = selected["title"]?.ToString() ?? "";
        var lines = (selected["terms"] as JsonArray)?
            .Select(c => c?.ToString()?.Trim() ?? "")
            .Where(s => s.Length > 0)
            .ToList() ?? [];
        txtClauses.Lines = lines.ToArray();
    }

    private void PreviewSelectedPolicy()
    {
        var selected = GetSelectedPolicy();
        if (selected == null) return;
        string companyName = string.IsNullOrWhiteSpace(api.CompanyName) ? "RevCare Auto Hub" : api.CompanyName;
        string ver = selected["version"]?.ToString() ?? "v1.0";
        string html = ReportTemplateBuilder.BuildTermsPolicyHtml(companyName, selected, api.Username);
        using var preview = new ReportPreviewDialogForm($"Terms & Conditions ({ver})", html);
        preview.ShowDialog(this);
    }

    private void ExportSelectedPolicyPdf()
    {
        var selected = GetSelectedPolicy();
        if (selected == null) return;
        string ver = (selected["version"]?.ToString() ?? "v1.0").Replace(" ", "");
        using var sfd = new SaveFileDialog
        {
            Filter = "PDF Files (*.pdf)|*.pdf",
            FileName = $"RevCare_TermsPolicy_{ver}_{DateTime.Now:yyyyMMdd}.pdf"
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        string companyName = string.IsNullOrWhiteSpace(api.CompanyName) ? "RevCare Auto Hub" : api.CompanyName;
        WriteTermsPolicyPdf(companyName, selected, sfd.FileName, api.Username);
        MessageBox.Show(this, $"Terms & Conditions PDF saved to:\n{sfd.FileName}", "PDF Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    internal static void WriteTermsPolicyPdf(string companyName, JsonObject policy, string filePath, string printedBy)
    {
        string ver = policy["version"]?.ToString() ?? "v1.0";
        string title = policy["title"]?.ToString() ?? "Standard Workshop Terms & Conditions";
        bool isAct = policy["isActive"]?.GetValue<bool>() ?? false;
        string published = "Default Policy";
        if (DateTime.TryParse(policy["publishedAtUtc"]?.ToString(), out var dtUtc))
            published = dtUtc.ToLocalTime().ToString("dd MMM yyyy, h:mm tt");

        var clauseList = (policy["terms"] as JsonArray)?.Select(c => c?.ToString() ?? "").Where(s => !string.IsNullOrWhiteSpace(s)).ToList() ?? [];
        var rows = new List<IReadOnlyList<string>>();
        for (int i = 0; i < clauseList.Count; i++)
        {
            string raw = clauseList[i].Trim();
            string cleaned = Regex.Replace(raw, @"^\d+\.\s*", "");
            rows.Add([(i + 1).ToString(), cleaned]);
        }

        var kpis = new List<PdfKpiItem>
        {
            new("Version", ver),
            new("Status", isAct ? "Active Policy" : "Archived"),
            new("Published", published),
            new("Total Clauses", rows.Count.ToString())
        };

        var sections = new List<PdfTableSection>
        {
            new("Workshop Policy Clauses", ["#", "Terms & Conditions Provision"], rows, [0.4, 5.6]),
            new("Customer Counter Acknowledgment", ["Field", "Confirmation"],
            [
                ["Customer Name & Signature", "____________________________________________"],
                ["Vehicle Plate / Job Order Ref", "____________________________________________"],
                ["Date Signed", "____________________________________________"]
            ], [2.0, 4.0])
        };

        PdfReportExporter.WriteReport(
            filePath,
            $"{companyName} - Terms & Conditions ({ver})",
            $"Policy: {title} | Printed by: {printedBy} | {DateTime.Now:yyyy-MM-dd HH:mm}",
            kpis,
            sections,
            $"Official Workshop Terms & Conditions ({ver}) | {companyName}",
            landscape: false);
    }

    private async Task ActivateSelectedAsync()
    {
        if (versionsGrid.SelectedRows.Count == 0) return;
        int idx = versionsGrid.SelectedRows[0].Index;
        if (idx < 0 || idx >= versions.Count) return;
        string ver = versions[idx]["version"]?.ToString() ?? "";
        if (string.IsNullOrWhiteSpace(ver)) return;

        try
        {
            btnActivate.Enabled = false;
            await api.Send("PUT", $"crm/terms/{Uri.EscapeDataString(ver)}/activate");
            if (IsDisposed) return;
            MessageBox.Show(this, $"Terms version '{ver}' is now active.", "Terms & Conditions", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await LoadAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Activate Terms", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task PublishAsync()
    {
        string ver = txtVersion.Text.Trim();
        string title = txtTitle.Text.Trim();
        var lines = txtClauses.Lines.Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        if (string.IsNullOrWhiteSpace(ver) || string.IsNullOrWhiteSpace(title) || lines.Count == 0)
        {
            MessageBox.Show(this, "Enter a version, title, and at least one clause.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            btnPublish.Enabled = false;
            var payload = new JsonObject
            {
                ["version"] = ver,
                ["title"] = title,
                ["terms"] = new JsonArray(lines.Select(l => (JsonNode)l).ToArray()),
                ["makeActive"] = chkActivateImmediately.Checked
            };
            await api.Send("POST", "crm/terms", payload);
            if (IsDisposed) return;
            txtVersion.Clear();
            txtTitle.Clear();
            txtClauses.Clear();
            MessageBox.Show(this, $"Terms version '{ver}' published.", "Terms & Conditions", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await LoadAsync();
        }
        catch (Exception ex)
        {
            if (!IsDisposed) MessageBox.Show(this, ex.Message, "Publish Terms", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            if (!IsDisposed) btnPublish.Enabled = true;
        }
    }
}
