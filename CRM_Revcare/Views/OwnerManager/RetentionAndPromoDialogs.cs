#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal static class PlanBActionDialogs
{
    private static async Task<(List<(string Name, string Label)> Items, int DefaultIndex)> LoadStaffChoicesAsync(TenantApiClient api)
    {
        var items = new List<(string Name, string Label)>();
        int defaultIdx = 0;
        try
        {
            var arr = (await api.Send("GET", "crm/staff"))?.AsArray();
            if (arr != null)
            {
                foreach (var node in arr.OfType<JsonObject>())
                {
                    if (!(node["isActive"]?.GetValue<bool>() ?? true)) continue;
                    string disp = node["displayName"]?.ToString()?.Trim() ?? "";
                    string uname = node["userName"]?.ToString()?.Trim() ?? "";
                    string role = node["role"]?.ToString()?.Trim() ?? "";
                    string name = !string.IsNullOrWhiteSpace(disp) ? disp : uname;
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    string label = string.IsNullOrWhiteSpace(role) ? name : $"{name} ({role})";
                    if (string.Equals(uname, api.Username, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(disp, api.Username, StringComparison.OrdinalIgnoreCase))
                    {
                        defaultIdx = items.Count;
                    }
                    items.Add((name, label));
                }
            }
        }
        catch
        {
        }
        if (items.Count == 0)
        {
            string fallback = string.IsNullOrWhiteSpace(api.Username) ? "Owner / Manager" : api.Username;
            items.Add((fallback, fallback));
        }
        return (items, defaultIdx);
    }

    public static async Task<bool> ShowDocumentBiActionAsync(
        IWin32Window owner,
        TenantApiClient api,
        string? defaultFinding = null,
        string? defaultAction = null,
        string? defaultTarget = null,
        string? defaultReason = null,
        Action<string, string?>? onNavigate = null)
    {
        bool isOwnerManager = api.Has("Staff.Manage");
        using var dlg = new Form
        {
            Text = isOwnerManager ? "Document BI Business Action" : "Request BI Action",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(540, 520),
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5F)
        };

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = RevCareTheme.SidebarBg,
            Padding = new Padding(20, 0, 20, 0)
        };
        header.Controls.Add(new Label
        {
            Text = isOwnerManager ? "Document BI Business Action" : "Submit BI Action Request",
            Location = new Point(20, 8),
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
            UseMnemonic = false
        });
        header.Controls.Add(new Label
        {
            Text = isOwnerManager ? "Creates a Planned action directly from BI evidence" : "Submits an evidence-based proposal for Owner / Manager review",
            Location = new Point(20, 31),
            AutoSize = true,
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.25F),
            UseMnemonic = false
        });
        var roleBadge = new Label
        {
            Text = isOwnerManager ? "OWNER ACTION" : "NEEDS APPROVAL",
            AutoSize = true,
            BackColor = isOwnerManager ? Color.FromArgb(219, 234, 254) : RevCareTheme.WarningBg,
            ForeColor = isOwnerManager ? Color.FromArgb(30, 64, 175) : Color.FromArgb(146, 64, 14),
            Font = new Font("Segoe UI", 7.75F, FontStyle.Bold),
            Padding = new Padding(8, 4, 8, 4),
            Location = new Point(406, 16),
            UseMnemonic = false
        };
        header.Controls.Add(roleBadge);
        dlg.Controls.Add(header);

        var findings = new[]
        {
            "Declining revenue",
            "Low customer retention",
            "High service demand",
            "Low inquiry conversion",
            "Recurring complaints",
            "Low satisfaction"
        };
        var actions = new[]
        {
            "Create targeted promotion",
            "Create customer follow-up",
            "Create service bundle",
            "Create inquiry follow-up",
            "Create complaint resolution action",
            "Create customer recovery action"
        };

        int y = 72;
        Label AddLbl(string text)
        {
            var l = new Label { Text = text, Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = RevCareTheme.TextPrimary };
            dlg.Controls.Add(l);
            y += 22;
            return l;
        }

        AddLbl("Source BI Finding *");
        var cmbFinding = new ComboBox { Location = new Point(20, y), Width = 498, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
        cmbFinding.Items.AddRange(findings);
        cmbFinding.SelectedItem = !string.IsNullOrWhiteSpace(defaultFinding) && Array.IndexOf(findings, defaultFinding) >= 0 ? defaultFinding : findings[0];
        dlg.Controls.Add(cmbFinding);
        y += 36;

        AddLbl("System Action *");
        var cmbAction = new ComboBox { Location = new Point(20, y), Width = 498, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
        cmbAction.Items.AddRange(actions);
        cmbAction.SelectedItem = !string.IsNullOrWhiteSpace(defaultAction) && Array.IndexOf(actions, defaultAction) >= 0 ? defaultAction : actions[0];
        dlg.Controls.Add(cmbAction);
        y += 36;

        cmbFinding.SelectedIndexChanged += (_, _) =>
        {
            if (cmbFinding.SelectedIndex >= 0 && cmbFinding.SelectedIndex < cmbAction.Items.Count)
                cmbAction.SelectedIndex = cmbFinding.SelectedIndex;
        };

        AddLbl("Affected Customer / Target Group");
        var txtTarget = new TextBox { Location = new Point(20, y), Width = 498, Text = defaultTarget ?? "", PlaceholderText = "e.g., 90-Day Inactive Customers or All Branches", Font = new Font("Segoe UI", 9.5F) };
        dlg.Controls.Add(txtTarget);
        y += 36;

        AddLbl("Responsible Staff");
        var (staffChoices, defaultStaffIdx) = await LoadStaffChoicesAsync(api);
        var cmbStaff = new ComboBox { Location = new Point(20, y), Width = 498, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
        foreach (var s in staffChoices) cmbStaff.Items.Add(s.Label);
        cmbStaff.SelectedIndex = Math.Clamp(defaultStaffIdx, 0, Math.Max(0, staffChoices.Count - 1));
        dlg.Controls.Add(cmbStaff);
        y += 36;

        AddLbl("Documented Reason (Required) *");
        var txtReason = new TextBox { Location = new Point(20, y), Width = 498, Height = 74, Multiline = true, ScrollBars = ScrollBars.Vertical, Text = defaultReason ?? "", PlaceholderText = "Explain why this action is needed and the expected operational impact...", Font = new Font("Segoe UI", 9.5F) };
        dlg.Controls.Add(txtReason);
        y += 84;

        var lblErr = new Label { Location = new Point(20, y), Width = 498, ForeColor = RevCareTheme.Danger, AutoSize = false, Height = 20, Font = new Font("Segoe UI", 8.5F) };
        dlg.Controls.Add(lblErr);
        y += 24;

        var btnSave = new Button { Text = isOwnerManager ? "Save BI Action" : "Submit Request", Location = new Point(292, y), Size = new Size(136, 36) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(436, y), Size = new Size(82, 36) };
        RevCareTheme.StylePrimaryButton(btnSave);
        RevCareTheme.StyleSecondaryButton(btnCancel);
        dlg.Controls.AddRange([btnSave, btnCancel]);
        dlg.AcceptButton = btnSave;
        dlg.CancelButton = btnCancel;

        bool saved = false;
        btnSave.Click += async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(txtReason.Text))
            {
                lblErr.Text = "A documented reason is required for every BI action.";
                return;
            }
            btnSave.Enabled = false;
            try
            {
                string chosenFinding = cmbFinding.SelectedItem?.ToString() ?? findings[0];
                string chosenAction = cmbAction.SelectedItem?.ToString() ?? actions[0];
                string targetGroup = txtTarget.Text.Trim();
                string reasonText = txtReason.Text.Trim();
                string responsibleName = (cmbStaff.SelectedIndex >= 0 && cmbStaff.SelectedIndex < staffChoices.Count)
                    ? staffChoices[cmbStaff.SelectedIndex].Name
                    : api.Username;
                var body = new JsonObject
                {
                    ["sourceFinding"] = chosenFinding,
                    ["systemAction"] = chosenAction,
                    ["targetGroup"] = targetGroup,
                    ["responsibleStaff"] = responsibleName,
                    ["reason"] = reasonText,
                    ["status"] = "Planned"
                };
                var createdRes = await api.Send("POST", "crm/bi/actions", body) as JsonObject;
                int? createdActionId = createdRes?["actionId"]?.GetValue<int>();
                string branchTag = createdRes?["branchCode"]?.ToString() ?? api.BranchCode ?? "";
                saved = true;
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();

                var summaryRows = new List<(string Label, string Value)>
                {
                    ("Reference", createdActionId.HasValue ? $"ACT-{createdActionId.Value:D6}" : "Queued"),
                    ("Source Finding", chosenFinding),
                    ("System Action", chosenAction),
                    ("Target Group", string.IsNullOrWhiteSpace(targetGroup) ? "All Active Customers" : targetGroup),
                    ("Responsible", responsibleName)
                };
                if (!string.IsNullOrWhiteSpace(branchTag))
                    summaryRows.Add(("Branch", branchTag));

                if (!isOwnerManager)
                {
                    var navChoice = RevCareTheme.ShowStatusDialog(
                        owner,
                        "BI Action Request",
                        "BI Action request submitted for Owner / Manager approval.",
                        "PENDING APPROVAL",
                        RevCareTheme.WarningBg,
                        Color.FromArgb(146, 64, 14),
                        summaryRows,
                        "Queued under BI Action Plans -> Pending Approval. Your Owner / Manager can approve or reject it from their dashboard.",
                        primaryButtonText: "Done",
                        secondaryButtonText: onNavigate != null ? "View BI Action Plans" : null);
                    if (navChoice == DialogResult.Yes && onNavigate != null)
                        onNavigate("bi-actions", null);
                    return;
                }

                if (chosenAction is "Create targeted promotion" or "Create service bundle")
                {
                    var choice = RevCareTheme.ShowStatusDialog(
                        owner,
                        "BI Action Saved",
                        "Business action recorded and moved to Planned.",
                        "PLANNED",
                        Color.FromArgb(219, 234, 254),
                        Color.FromArgb(30, 64, 175),
                        summaryRows,
                        "Would you like to create the linked promotion campaign right now?",
                        primaryButtonText: "Done",
                        secondaryButtonText: "Create Promotion Now");
                    if (choice == DialogResult.Yes)
                    {
                        await ShowCreatePromotionAsync(owner, api, createdActionId, reasonText);
                    }
                }
                else
                {
                    (string TargetPath, string? Segment, string Helper, string ActionLabel)? route = chosenAction switch
                    {
                        "Create customer follow-up" => ("retentions", "90-Day Return Eligible", "Open Manage Loyalty & Promotions to log customer outreach for this follow-up action?", "Open Loyalty & Promos"),
                        "Create customer recovery action" => ("retentions", "Low CSAT Recovery", "Open Manage Loyalty & Promotions to start low-CSAT customer recovery outreach?", "Open Recovery List"),
                        "Create inquiry follow-up" => ("inquiries", null, "Open Manage Leads now to follow up on unconverted inquiries?", "Open Manage Leads"),
                        "Create complaint resolution action" => ("complaints", null, "Open Follow-ups & Complaints now to handle open resolution items?", "Open Complaints"),
                        _ => null
                    };
                    var choice = RevCareTheme.ShowStatusDialog(
                        owner,
                        "BI Action Saved",
                        "Business action recorded and moved to Planned.",
                        "PLANNED",
                        Color.FromArgb(219, 234, 254),
                        Color.FromArgb(30, 64, 175),
                        summaryRows,
                        route?.Helper ?? "You can monitor progress and completion under BI Action Plans.",
                        primaryButtonText: "Done",
                        secondaryButtonText: (route.HasValue && onNavigate != null) ? route.Value.ActionLabel : null);
                    if (choice == DialogResult.Yes && route.HasValue && onNavigate != null)
                    {
                        onNavigate(route.Value.TargetPath, route.Value.Segment);
                    }
                }
            }
            catch (Exception ex)
            {
                lblErr.Text = ex.Message;
                btnSave.Enabled = true;
            }
        };

        dlg.ShowDialog(owner);
        return saved;
    }

    public static async Task<bool> ShowRetentionOutreachAsync(
        IWin32Window owner,
        TenantApiClient api,
        int customerId,
        string customerName,
        string segment)
    {
        using var dlg = new Form
        {
            Text = $"Manage Loyalty & Promotions — Log Outreach ({customerName})",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(500, 520),
            BackColor = Color.White
        };

        int y = 14;
        void AddLbl(string text)
        {
            dlg.Controls.Add(new Label { Text = text, Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = RevCareTheme.TextPrimary });
            y += 20;
        }

        AddLbl("Channel & Outcome");
        var cmbChannel = new ComboBox { Location = new Point(20, y), Width = 228, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbChannel.Items.AddRange(["Call", "SMS", "Email", "In-Person"]);
        cmbChannel.SelectedIndex = 0;

        var cmbOutcome = new ComboBox { Location = new Point(260, y), Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbOutcome.Items.AddRange(["Pending", "Booked", "Declined", "No Response"]);
        cmbOutcome.SelectedIndex = 0;
        dlg.Controls.AddRange([cmbChannel, cmbOutcome]);
        y += 34;

        AddLbl("Problem Identified *");
        string defaultProblem = segment switch
        {
            "90-Day Return Eligible" => "Customer has not returned within 90 days of last completed service.",
            "Due for Follow-Up" => "Customer is due for scheduled follow-up / preventive maintenance.",
            "Low CSAT Recovery" => "Customer left a low satisfaction rating (3★ or below) and needs recovery.",
            "VIP Repeat" => "High-value repeat customer eligible for loyalty appreciation.",
            _ => $"Retention follow-up needed ({segment})."
        };
        var txtProblem = new TextBox
        {
            Location = new Point(20, y),
            Width = 460,
            Height = 52,
            Multiline = true,
            Text = defaultProblem
        };
        dlg.Controls.Add(txtProblem);
        y += 60;

        AddLbl("Reason / Trigger *");
        var txtReason = new TextBox
        {
            Location = new Point(20, y),
            Width = 460,
            Height = 52,
            Multiline = true,
            Text = $"Follow-up outreach for segment: {segment}"
        };
        dlg.Controls.Add(txtReason);
        y += 60;

        AddLbl("Solution / Action Offered *");
        var txtSolution = new TextBox
        {
            Location = new Point(20, y),
            Width = 460,
            Height = 56,
            Multiline = true,
            PlaceholderText = "e.g., Offered 10% loyalty discount, free AC check, or priority service slot"
        };
        dlg.Controls.Add(txtSolution);
        y += 64;

        AddLbl("Promo Code (Optional)");
        var txtPromoCode = new TextBox { Location = new Point(20, y), Width = 460, PlaceholderText = "e.g., COMEBACK10" };
        dlg.Controls.Add(txtPromoCode);
        y += 32;

        var lblAudit = new Label
        {
            Text = $"Created by: {(string.IsNullOrWhiteSpace(api.Username) ? "Current User" : api.Username)}  •  Date: {DateTime.Now:yyyy-MM-dd hh:mm tt}",
            Location = new Point(20, y),
            Width = 460,
            Height = 18,
            Font = new Font("Segoe UI", 8.25F, FontStyle.Italic),
            ForeColor = RevCareTheme.TextSecondary
        };
        dlg.Controls.Add(lblAudit);
        y += 22;

        var lblErr = new Label { Location = new Point(20, y), Width = 460, Height = 20, ForeColor = RevCareTheme.Danger };
        dlg.Controls.Add(lblErr);
        y += 24;

        var btnSave = new Button { Text = "Save Outreach", Location = new Point(276, y), Size = new Size(112, 34) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(398, y), Size = new Size(82, 34) };
        RevCareTheme.StylePrimaryButton(btnSave);
        RevCareTheme.StyleSecondaryButton(btnCancel);
        dlg.Controls.AddRange([btnSave, btnCancel]);

        bool saved = false;
        btnSave.Click += async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(txtProblem.Text))
            {
                lblErr.Text = "Problem identified is required.";
                return;
            }
            if (string.IsNullOrWhiteSpace(txtReason.Text))
            {
                lblErr.Text = "Reason is required.";
                return;
            }
            if (string.IsNullOrWhiteSpace(txtSolution.Text))
            {
                lblErr.Text = "Solution / action offered is required.";
                return;
            }
            btnSave.Enabled = false;
            try
            {
                await api.Send("POST", "crm/retentions/outreach", new JsonObject
                {
                    ["customerId"] = customerId,
                    ["segment"] = segment,
                    ["channel"] = cmbChannel.SelectedItem?.ToString() ?? "Call",
                    ["outcome"] = cmbOutcome.SelectedItem?.ToString() ?? "Pending",
                    ["problem"] = txtProblem.Text.Trim(),
                    ["reason"] = txtReason.Text.Trim(),
                    ["solution"] = txtSolution.Text.Trim(),
                    ["offerOrNote"] = txtSolution.Text.Trim(),
                    ["linkedPromotionCode"] = string.IsNullOrWhiteSpace(txtPromoCode.Text) ? null : txtPromoCode.Text.Trim()
                });
                saved = true;
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
                if (string.Equals(cmbOutcome.SelectedItem?.ToString(), "Booked", StringComparison.OrdinalIgnoreCase) &&
                    MessageBox.Show(owner, $"Retention outreach saved as Booked for {customerName}. Schedule their appointment now?",
                        "Schedule Appointment", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    using var apptDlg = new TenantAppointmentsDialogForm(api, customerId, null, null, txtSolution.Text.Trim(), txtReason.Text.Trim());
                    apptDlg.ShowDialog(owner);
                }
            }
            catch (Exception ex)
            {
                lblErr.Text = ex.Message;
                btnSave.Enabled = true;
            }
        };

        dlg.ShowDialog(owner);
        return saved;
    }

    public static async Task<bool> ShowCreatePromotionAsync(
        IWin32Window owner,
        TenantApiClient api,
        int? linkedBusinessActionId = null,
        string? defaultReason = null)
    {
        bool isOwnerApprover = api.Has("Staff.Manage");
        using var dlg = new Form
        {
            Text = isOwnerApprover ? "Create Targeted Promotion" : "Propose Targeted Promotion (Requires Owner Approval)",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(910, 500),
            BackColor = Color.FromArgb(248, 250, 252),
            Font = new Font("Segoe UI", 9F)
        };

        var header = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Color.FromArgb(30, 58, 95) };
        header.Controls.Add(new Label
        {
            Text = isOwnerApprover ? "Create Targeted Promotion" : "Propose Targeted Promotion",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
            Location = new Point(20, 10),
            AutoSize = true
        });
        header.Controls.Add(new Label
        {
            Text = isOwnerApprover
                ? "Launch a trackable discount campaign backed by live retention evidence."
                : "Submit a promotion proposal with retention evidence — Owner/Manager approval activates it.",
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.5F),
            Location = new Point(20, 34),
            AutoSize = true
        });
        dlg.Controls.Add(header);

        var card = new Panel { Location = new Point(16, 76), Size = new Size(488, 356), BackColor = Color.White };
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(226, 232, 240));
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };
        dlg.Controls.Add(card);

        // Right Card: Retention Evidence Graph
        var evidenceCard = new Panel { Location = new Point(516, 76), Size = new Size(378, 356), BackColor = Color.White };
        evidenceCard.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(226, 232, 240));
            e.Graphics.DrawRectangle(pen, 0, 0, evidenceCard.Width - 1, evidenceCard.Height - 1);
        };
        var evHdr = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = Color.FromArgb(30, 58, 95), Padding = new Padding(12, 0, 12, 0) };
        evHdr.Controls.Add(new Label { Text = "Retention Evidence (Last 6 Months)", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.White, Font = new Font("Segoe UI", 9F, FontStyle.Bold) });
        var lblEvKpi = new Label { Dock = DockStyle.Top, Height = 42, Padding = new Padding(12, 6, 12, 4), Text = "Loading retention metrics...", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 41, 59) };
        var retChart = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(8) };
        var retPoints = new List<(string Label, double Rate)>();
        retChart.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Color.White);
            if (retPoints.Count == 0)
            {
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("Loading retention trend...", new Font("Segoe UI", 8.5F), Brushes.SlateGray, retChart.ClientRectangle, sf);
                return;
            }
            int padL = 34, padR = 30, padT = 18, padB = 26;
            int w = Math.Max(40, retChart.Width - padL - padR);
            int h = Math.Max(40, retChart.Height - padT - padB);
            using var gridPen = new Pen(Color.FromArgb(226, 232, 240));
            using var lblFont = new Font("Segoe UI", 7.25F);
            for (int pct = 0; pct <= 100; pct += 25)
            {
                int gy = padT + (int)Math.Round(h * (1.0 - pct / 100.0));
                g.DrawLine(gridPen, padL, gy, padL + w, gy);
                g.DrawString($"{pct}%", lblFont, Brushes.SlateGray, 2, gy - 6);
            }
            var pts = new PointF[retPoints.Count];
            for (int i = 0; i < retPoints.Count; i++)
            {
                float x = retPoints.Count == 1 ? padL + w / 2f : padL + (float)i / (retPoints.Count - 1) * w;
                float y = padT + (float)(h * (1.0 - Math.Clamp(retPoints[i].Rate, 0.0, 100.0) / 100.0));
                pts[i] = new PointF(x, y);
            }
            if (pts.Length >= 2)
            {
                using var linePen = new Pen(Color.FromArgb(22, 163, 74), 2.5f);
                g.DrawLines(linePen, pts);
            }
            using var valFont = new Font("Segoe UI", 7.25F, FontStyle.Bold);
            using var sfCenter = new StringFormat { Alignment = StringAlignment.Center };
            for (int i = 0; i < pts.Length; i++)
            {
                g.FillEllipse(Brushes.White, pts[i].X - 4, pts[i].Y - 4, 8, 8);
                using var dotPen = new Pen(Color.FromArgb(22, 163, 74), 2f);
                g.DrawEllipse(dotPen, pts[i].X - 4, pts[i].Y - 4, 8, 8);
                g.DrawString($"{retPoints[i].Rate:0}%", valFont, Brushes.DarkGreen, pts[i].X, Math.Max(2, pts[i].Y - 15), sfCenter);
                g.DrawString(retPoints[i].Label, lblFont, Brushes.SlateGray, pts[i].X, padT + h + 4, sfCenter);
            }
        };
        evidenceCard.Controls.Add(retChart);
        evidenceCard.Controls.Add(lblEvKpi);
        evidenceCard.Controls.Add(evHdr);
        dlg.Controls.Add(evidenceCard);

        dlg.Shown += async (_, _) =>
        {
            try
            {
                var dash = await api.Send("GET", "crm/retentions/retention-trend?days=180") as JsonObject;
                if (dash == null || dlg.IsDisposed) return;
                var kpis = dash["kpis"]?.AsObject();
                string retPct = kpis?["retentionRatePct"]?.ToString() ?? "0";
                string returned = kpis?["retentionReturned"]?.ToString() ?? "0";
                string eligible = kpis?["retentionEligible"]?.ToString() ?? "0";
                string csatPct = kpis?["csatScorePct"]?.ToString() ?? "0";
                lblEvKpi.Text = $"90-Day Return Rate: {retPct}%\r\n{returned}/{eligible} returned • CSAT {csatPct}%";
                retPoints.Clear();
                foreach (var pt in (dash["graphs"]?["retentionTrend"] as JsonArray)?.OfType<JsonObject>() ?? [])
                {
                    retPoints.Add((pt["label"]?.ToString() ?? "", pt["retentionRatePct"]?.GetValue<double>() ?? 0.0));
                }
                retChart.Invalidate();
            }
            catch
            {
                if (!dlg.IsDisposed) lblEvKpi.Text = "Retention evidence unavailable.";
            }
        };

        Label MakeLbl(string text, int x, int yPos) => new()
        {
            Text = text,
            Location = new Point(x, yPos),
            AutoSize = true,
            UseMnemonic = false,
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 41, 59)
        };

        // Row 1: Promo Code & Promotion Name
        card.Controls.Add(MakeLbl("Promo Code *", 18, 16));
        card.Controls.Add(MakeLbl("Promotion Name *", 178, 16));
        var txtCode = new TextBox { Location = new Point(18, 38), Width = 148, PlaceholderText = "e.g., SAVE15", CharacterCasing = CharacterCasing.Upper };
        var txtName = new TextBox { Location = new Point(178, 38), Width = 292, PlaceholderText = "e.g., Rainy Season PMS 15% Off" };
        card.Controls.AddRange([txtCode, txtName]);

        // Row 2: Discount Type, Discount Value, Applies To
        card.Controls.Add(MakeLbl("Discount Type", 18, 76));
        var lblValue = MakeLbl("Discount (%) *", 178, 76);
        card.Controls.Add(lblValue);
        card.Controls.Add(MakeLbl("Applies To", 322, 76));

        var cmbType = new ComboBox { Location = new Point(18, 98), Width = 148, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbType.Items.AddRange(["Percentage (%)", "Fixed Amount (₱)"]);
        cmbType.SelectedIndex = 0;
        var txtVal = new TextBox { Location = new Point(178, 98), Width = 132, Text = "10", PlaceholderText = "10" };
        var cmbScope = new ComboBox { Location = new Point(322, 98), Width = 148, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbScope.Items.AddRange(["All Services", "Mechanical Only", "Detailing Only"]);
        cmbScope.SelectedIndex = 0;
        cmbType.SelectedIndexChanged += (_, _) =>
        {
            lblValue.Text = cmbType.SelectedIndex == 1 ? "Discount (₱) *" : "Discount (%) *";
        };
        card.Controls.AddRange([cmbType, txtVal, cmbScope]);

        // Row 3: Valid From, Valid Until & Usage Limit
        card.Controls.Add(MakeLbl("Start Date", 18, 136));
        card.Controls.Add(MakeLbl("End Date", 178, 136));
        card.Controls.Add(MakeLbl("Usage Limit (0 = None)", 338, 136));
        var dtpValidFrom = new DateTimePicker { Location = new Point(18, 158), Width = 148, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
        var dtpValidTo = new DateTimePicker { Location = new Point(178, 158), Width = 148, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(30) };
        var numMaxUses = new NumericUpDown { Location = new Point(338, 158), Width = 132, Minimum = 0, Maximum = 100000, Value = 0 };
        card.Controls.AddRange([dtpValidFrom, dtpValidTo, numMaxUses]);

        // Row 4: Why This Promo?
        card.Controls.Add(MakeLbl("Why This Promo? (Business Reason)", 18, 196));
        var txtReason = new TextBox
        {
            Location = new Point(18, 218),
            Width = 452,
            Height = 68,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Text = !string.IsNullOrWhiteSpace(defaultReason) ? defaultReason : "Improve revenue during low-demand periods"
        };
        card.Controls.Add(txtReason);

        var lblErr = new Label { Location = new Point(18, 294), Width = 452, Height = 24, ForeColor = isOwnerApprover ? RevCareTheme.Danger : Color.FromArgb(180, 83, 9), Font = new Font("Segoe UI", 8.25F, FontStyle.Bold), Text = isOwnerApprover ? "" : "Pending Owner/Manager approval once submitted." };
        card.Controls.Add(lblErr);

        var btnSave = new Button { Text = isOwnerApprover ? "Create Promotion" : "Submit for Approval", Location = new Point(632, 448), Size = new Size(170, 36) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(810, 448), Size = new Size(84, 36) };
        RevCareTheme.StylePrimaryButton(btnSave);
        RevCareTheme.StyleSecondaryButton(btnCancel);
        dlg.Controls.AddRange([btnSave, btnCancel]);
        dlg.AcceptButton = btnSave;
        dlg.CancelButton = btnCancel;

        bool saved = false;
        btnSave.Click += async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(txtCode.Text) || string.IsNullOrWhiteSpace(txtName.Text) || !decimal.TryParse(txtVal.Text, out decimal val) || val <= 0)
            {
                lblErr.Text = "Please enter a promo code, promotion name, and a discount greater than 0.";
                return;
            }
            string apiDiscountType = cmbType.SelectedIndex == 1 ? "FixedPeso" : "Percent";
            string apiScope = cmbScope.SelectedIndex switch { 1 => "Mechanical", 2 => "Detailing", _ => "All" };
            if (apiDiscountType == "Percent" && val > 100)
            {
                lblErr.Text = "Percentage discount cannot exceed 100%.";
                return;
            }
            dlg.UseWaitCursor = true;
            btnSave.Enabled = false;
            btnSave.Text = isOwnerApprover ? "Creating..." : "Submitting...";
            try
            {
                var promoBody = new JsonObject
                {
                    ["code"] = txtCode.Text.Trim(),
                    ["name"] = txtName.Text.Trim(),
                    ["discountType"] = apiDiscountType,
                    ["discountValue"] = val,
                    ["scope"] = apiScope,
                    ["targetReason"] = txtReason.Text.Trim(),
                    ["validFromUtc"] = dtpValidFrom.Value.Date.ToUniversalTime().ToString("O"),
                    ["validToUtc"] = dtpValidTo.Value.Date.AddDays(1).AddSeconds(-1).ToUniversalTime().ToString("O")
                };
                if (numMaxUses.Value > 0)
                    promoBody["maxUses"] = (int)numMaxUses.Value;
                if (linkedBusinessActionId.HasValue)
                    promoBody["linkedBusinessActionId"] = linkedBusinessActionId.Value;
                await api.Send("POST", "crm/retentions/promotions", promoBody);
                saved = true;
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
                if (!isOwnerApprover)
                {
                    RevCareTheme.ShowStatusDialog(
                        owner,
                        "Promotion Request",
                        "Promotion submitted for Owner / Manager approval.",
                        "PENDING APPROVAL",
                        RevCareTheme.WarningBg,
                        Color.FromArgb(146, 64, 14),
                        new (string, string)[]
                        {
                            ("Promo Code", txtCode.Text.Trim().ToUpperInvariant()),
                            ("Campaign Name", txtName.Text.Trim()),
                            ("Discount", apiDiscountType == "FixedPeso" ? $"₱{val:N2}" : $"{val:0.##}%"),
                            ("Applies To", cmbScope.SelectedItem?.ToString() ?? "All Services"),
                            ("Validity", $"{dtpValidFrom.Value:MMM dd} – {dtpValidTo.Value:MMM dd, yyyy}")
                        },
                        "Saved as Pending / Inactive until an Owner / Manager approves and activates it under Manage Loyalty & Promotions.");
                }
            }
            catch (Exception ex)
            {
                lblErr.Text = ex.Message;
                btnSave.Enabled = true;
                btnSave.Text = "Create Promotion";
            }
            finally
            {
                dlg.UseWaitCursor = false;
            }
        };

        dlg.ShowDialog(owner);
        return saved;
    }

    public static async Task<bool> ShowUpdateOutreachOutcomeAsync(
        IWin32Window owner,
        TenantApiClient api,
        int outreachId,
        string customerName,
        string currentOutcome,
        string currentSolution)
    {
        using var dlg = new Form
        {
            Text = $"Update Outreach Outcome — {customerName}",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(460, 260),
            BackColor = Color.White
        };

        int y = 16;
        dlg.Controls.Add(new Label { Text = "Outcome", Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = RevCareTheme.TextPrimary });
        y += 22;
        var cmbOutcome = new ComboBox { Location = new Point(20, y), Width = 420, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbOutcome.Items.AddRange(["Pending", "Booked", "Declined", "No Response"]);
        int idx = cmbOutcome.Items.IndexOf(currentOutcome);
        cmbOutcome.SelectedIndex = idx >= 0 ? idx : 0;
        dlg.Controls.Add(cmbOutcome);
        y += 36;

        dlg.Controls.Add(new Label { Text = "Solution / Follow-Up Notes", Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = RevCareTheme.TextPrimary });
        y += 22;
        var txtSolution = new TextBox { Location = new Point(20, y), Width = 420, Height = 72, Multiline = true, Text = currentSolution };
        dlg.Controls.Add(txtSolution);
        y += 82;

        var lblErr = new Label { Location = new Point(20, y), Width = 420, Height = 18, ForeColor = RevCareTheme.Danger };
        dlg.Controls.Add(lblErr);
        y += 22;

        var btnSave = new Button { Text = "Save Update", Location = new Point(240, y), Size = new Size(108, 34) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(358, y), Size = new Size(82, 34) };
        RevCareTheme.StylePrimaryButton(btnSave);
        RevCareTheme.StyleSecondaryButton(btnCancel);
        dlg.Controls.AddRange([btnSave, btnCancel]);

        bool saved = false;
        btnSave.Click += async (_, _) =>
        {
            btnSave.Enabled = false;
            try
            {
                await api.Send("PUT", $"crm/retentions/outreach/{outreachId}", new JsonObject
                {
                    ["outcome"] = cmbOutcome.SelectedItem?.ToString() ?? "Pending",
                    ["solution"] = txtSolution.Text.Trim()
                });
                saved = true;
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            }
            catch (Exception ex)
            {
                lblErr.Text = ex.Message;
                btnSave.Enabled = true;
            }
        };

        dlg.ShowDialog(owner);
        return saved;
    }
}
