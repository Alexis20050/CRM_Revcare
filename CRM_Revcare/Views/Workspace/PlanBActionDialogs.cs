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
        using var dlg = new Form
        {
            Text = "Document BI Business Action",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(520, 440),
            BackColor = Color.White
        };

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

        int y = 16;
        Label AddLbl(string text)
        {
            var l = new Label { Text = text, Location = new Point(20, y), AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = RevCareTheme.TextPrimary };
            dlg.Controls.Add(l);
            y += 20;
            return l;
        }

        AddLbl("Source BI Finding *");
        var cmbFinding = new ComboBox { Location = new Point(20, y), Width = 478, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
        cmbFinding.Items.AddRange(findings);
        cmbFinding.SelectedItem = !string.IsNullOrWhiteSpace(defaultFinding) && Array.IndexOf(findings, defaultFinding) >= 0 ? defaultFinding : findings[0];
        dlg.Controls.Add(cmbFinding);
        y += 34;

        AddLbl("System Action *");
        var cmbAction = new ComboBox { Location = new Point(20, y), Width = 478, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
        cmbAction.Items.AddRange(actions);
        cmbAction.SelectedItem = !string.IsNullOrWhiteSpace(defaultAction) && Array.IndexOf(actions, defaultAction) >= 0 ? defaultAction : actions[0];
        dlg.Controls.Add(cmbAction);
        y += 34;

        cmbFinding.SelectedIndexChanged += (_, _) =>
        {
            if (cmbFinding.SelectedIndex >= 0 && cmbFinding.SelectedIndex < cmbAction.Items.Count)
                cmbAction.SelectedIndex = cmbFinding.SelectedIndex;
        };

        AddLbl("Affected Customer / Target Group");
        var txtTarget = new TextBox { Location = new Point(20, y), Width = 478, Text = defaultTarget ?? "", Font = new Font("Segoe UI", 9.5F) };
        dlg.Controls.Add(txtTarget);
        y += 34;

        AddLbl("Responsible Staff");
        var (staffChoices, defaultStaffIdx) = await LoadStaffChoicesAsync(api);
        var cmbStaff = new ComboBox { Location = new Point(20, y), Width = 478, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5F) };
        foreach (var s in staffChoices) cmbStaff.Items.Add(s.Label);
        cmbStaff.SelectedIndex = Math.Clamp(defaultStaffIdx, 0, Math.Max(0, staffChoices.Count - 1));
        dlg.Controls.Add(cmbStaff);
        y += 34;

        AddLbl("Documented Reason (Required) *");
        var txtReason = new TextBox { Location = new Point(20, y), Width = 478, Height = 72, Multiline = true, Text = defaultReason ?? "", Font = new Font("Segoe UI", 9.5F) };
        dlg.Controls.Add(txtReason);
        y += 82;

        var lblErr = new Label { Location = new Point(20, y), Width = 478, ForeColor = RevCareTheme.Danger, AutoSize = false, Height = 20, Font = new Font("Segoe UI", 8.5F) };
        dlg.Controls.Add(lblErr);
        y += 24;

        var btnSave = new Button { Text = "Save BI Action", Location = new Point(296, y), Size = new Size(112, 34) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(416, y), Size = new Size(82, 34) };
        RevCareTheme.StylePrimaryButton(btnSave);
        RevCareTheme.StyleSecondaryButton(btnCancel);
        dlg.Controls.AddRange([btnSave, btnCancel]);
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
                string chosenAction = cmbAction.SelectedItem?.ToString() ?? actions[0];
                string responsibleName = (cmbStaff.SelectedIndex >= 0 && cmbStaff.SelectedIndex < staffChoices.Count)
                    ? staffChoices[cmbStaff.SelectedIndex].Name
                    : api.Username;
                var body = new JsonObject
                {
                    ["sourceFinding"] = cmbFinding.SelectedItem?.ToString() ?? findings[0],
                    ["systemAction"] = chosenAction,
                    ["targetGroup"] = txtTarget.Text.Trim(),
                    ["responsibleStaff"] = responsibleName,
                    ["reason"] = txtReason.Text.Trim(),
                    ["status"] = "Planned"
                };
                var createdRes = await api.Send("POST", "crm/bi/actions", body) as JsonObject;
                int? createdActionId = createdRes?["actionId"]?.GetValue<int>();
                saved = true;
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();

                if (chosenAction is "Create targeted promotion" or "Create service bundle")
                {
                    if (MessageBox.Show(owner, "BI Action saved! Would you like to create the promotion campaign now?",
                        "Follow-Through Action", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        await ShowCreatePromotionAsync(owner, api, createdActionId, txtReason.Text.Trim());
                    }
                }
                else if (onNavigate != null)
                {
                    (string TargetPath, string? Segment, string Prompt)? route = chosenAction switch
                    {
                        "Create customer follow-up" => ("retentions", "90-Day Return Eligible", "BI Action saved! Open Manage Loyalty & Promotions now to log customer outreach?"),
                        "Create customer recovery action" => ("retentions", "Low CSAT Recovery", "BI Action saved! Open Manage Loyalty & Promotions now for low-CSAT recovery outreach?"),
                        "Create inquiry follow-up" => ("inquiries", null, "BI Action saved! Open Manage Leads now to follow up on unconverted inquiries?"),
                        "Create complaint resolution action" => ("complaints", null, "BI Action saved! Open Complaints & Resolution now?"),
                        _ => null
                    };
                    if (route.HasValue && MessageBox.Show(owner, route.Value.Prompt, "Follow-Through Action", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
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
        using var dlg = new Form
        {
            Text = "Create Targeted Promotion",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(520, 468),
            BackColor = Color.FromArgb(248, 250, 252),
            Font = new Font("Segoe UI", 9F)
        };

        var header = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Color.FromArgb(30, 58, 95) };
        header.Controls.Add(new Label
        {
            Text = "Create Targeted Promotion",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
            Location = new Point(20, 10),
            AutoSize = true
        });
        header.Controls.Add(new Label
        {
            Text = "Launch a trackable discount campaign for retention or BI recovery.",
            ForeColor = Color.FromArgb(203, 213, 225),
            Font = new Font("Segoe UI", 8.5F),
            Location = new Point(20, 34),
            AutoSize = true
        });
        dlg.Controls.Add(header);

        var card = new Panel { Location = new Point(16, 76), Size = new Size(488, 326), BackColor = Color.White };
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(226, 232, 240));
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };
        dlg.Controls.Add(card);

        Label MakeLbl(string text, int x, int yPos) => new()
        {
            Text = text,
            Location = new Point(x, yPos),
            AutoSize = true,
            UseMnemonic = false,
            Font = new Font("Segoe UI", 8.75F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 41, 59)
        };

        // Row 1: Promo Code & Campaign Name
        card.Controls.Add(MakeLbl("Promo Code *", 18, 16));
        card.Controls.Add(MakeLbl("Campaign Name *", 178, 16));
        var txtCode = new TextBox { Location = new Point(18, 38), Width = 148, PlaceholderText = "e.g., SAVE15", CharacterCasing = CharacterCasing.Upper };
        var txtName = new TextBox { Location = new Point(178, 38), Width = 292, PlaceholderText = "e.g., Rainy Season PMS 15% Off" };
        card.Controls.AddRange([txtCode, txtName]);

        // Row 2: Discount Type, Value, Scope
        card.Controls.Add(MakeLbl("Discount Type", 18, 76));
        var lblValue = MakeLbl("Value (%) *", 178, 76);
        card.Controls.Add(lblValue);
        card.Controls.Add(MakeLbl("Service Scope", 322, 76));

        var cmbType = new ComboBox { Location = new Point(18, 98), Width = 148, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbType.Items.AddRange(["Percent", "FixedPeso"]);
        cmbType.SelectedIndex = 0;
        var txtVal = new TextBox { Location = new Point(178, 98), Width = 132, Text = "10", PlaceholderText = "10" };
        var cmbScope = new ComboBox { Location = new Point(322, 98), Width = 148, DropDownStyle = ComboBoxStyle.DropDownList };
        cmbScope.Items.AddRange(["All", "Mechanical", "Detailing"]);
        cmbScope.SelectedIndex = 0;
        cmbType.SelectedIndexChanged += (_, _) =>
        {
            lblValue.Text = cmbType.SelectedItem?.ToString() == "FixedPeso" ? "Amount (₱) *" : "Value (%) *";
        };
        card.Controls.AddRange([cmbType, txtVal, cmbScope]);

        // Row 3: Valid Until & Max Uses
        card.Controls.Add(MakeLbl("Valid Until", 18, 136));
        card.Controls.Add(MakeLbl("Max Uses (0 = Unlimited)", 178, 136));
        var dtpValidTo = new DateTimePicker { Location = new Point(18, 158), Width = 148, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(30) };
        var numMaxUses = new NumericUpDown { Location = new Point(178, 158), Width = 132, Minimum = 0, Maximum = 100000, Value = 0 };
        card.Controls.AddRange([dtpValidTo, numMaxUses]);

        // Row 4: Target BI Reason
        card.Controls.Add(MakeLbl("Target BI Reason", 18, 196));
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

        var lblErr = new Label { Location = new Point(18, 294), Width = 452, Height = 22, ForeColor = RevCareTheme.Danger, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) };
        card.Controls.Add(lblErr);

        var btnSave = new Button { Text = "Create Promotion", Location = new Point(282, 416), Size = new Size(134, 36) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(424, 416), Size = new Size(80, 36) };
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
                lblErr.Text = "Enter a valid promo code, campaign name, and positive discount value.";
                return;
            }
            if (cmbType.SelectedItem?.ToString() == "Percent" && val > 100)
            {
                lblErr.Text = "Percent discount cannot exceed 100%.";
                return;
            }
            dlg.UseWaitCursor = true;
            btnSave.Enabled = false;
            btnSave.Text = "Creating...";
            try
            {
                var promoBody = new JsonObject
                {
                    ["code"] = txtCode.Text.Trim(),
                    ["name"] = txtName.Text.Trim(),
                    ["discountType"] = cmbType.SelectedItem?.ToString() ?? "Percent",
                    ["discountValue"] = val,
                    ["scope"] = cmbScope.SelectedItem?.ToString() ?? "All",
                    ["targetReason"] = txtReason.Text.Trim(),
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
