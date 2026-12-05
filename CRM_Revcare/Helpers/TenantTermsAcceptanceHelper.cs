#nullable enable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

/// <summary>
/// Displays the actual stored terms policy clauses for explicit customer acknowledgment before recording acceptance.
/// </summary>
internal static class TenantTermsAcceptanceHelper
{
    public static async Task<bool> PromptAndRecordAsync(IWin32Window owner, TenantApiClient api, int jobOrderId)
    {
        var termsDoc = await api.Send("GET", "crm/terms");
        string title = termsDoc?["title"]?.ToString() ?? "Standard Workshop Terms & Conditions";
        string version = termsDoc?["version"]?.ToString() ?? "v1.0";
        var clauses = (termsDoc?["terms"] as JsonArray)?
            .Select(n => n?.ToString() ?? "")
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToList() ?? new List<string>();

        using var dlg = new Form
        {
            Text = $"Terms & Conditions Acceptance ({version}) - Job Order #{jobOrderId}",
            Size = new Size(640, 460),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5F)
        };

        var header = new Label
        {
            Text = $"{title} ({version})",
            Dock = DockStyle.Top,
            Height = 38,
            Padding = new Padding(16, 10, 16, 4),
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextPrimary
        };

        var termsBox = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            BackColor = RevCareTheme.AltRow,
            ForeColor = RevCareTheme.TextPrimary,
            Font = new Font("Segoe UI", 9.25F),
            Text = clauses.Count > 0 ? string.Join(Environment.NewLine + Environment.NewLine, clauses) : "No clauses loaded."
        };

        var ackPanel = new Panel { Dock = DockStyle.Bottom, Height = 96, Padding = new Padding(16, 8, 16, 10), BackColor = Color.White };
        var ackCheck = new CheckBox
        {
            Text = $"Customer has reviewed and explicitly acknowledges {title} ({version}).",
            Dock = DockStyle.Top,
            Height = 28,
            Font = new Font("Segoe UI", 9.25F, FontStyle.Bold),
            ForeColor = RevCareTheme.TextPrimary
        };

        var btnConfirm = new Button { Text = "Record Acceptance", Width = 154, Height = 34, Enabled = false, Location = new Point(454, 48) };
        var btnCancel = new Button { Text = "Cancel", Width = 90, Height = 34, Location = new Point(356, 48), DialogResult = DialogResult.Cancel };
        RevCareTheme.StylePrimaryButton(btnConfirm);
        RevCareTheme.StyleSecondaryButton(btnCancel);

        ackCheck.CheckedChanged += (_, _) => btnConfirm.Enabled = ackCheck.Checked;
        btnConfirm.Click += (_, _) => { dlg.DialogResult = DialogResult.OK; dlg.Close(); };

        ackPanel.Controls.Add(ackCheck);
        ackPanel.Controls.Add(btnCancel);
        ackPanel.Controls.Add(btnConfirm);

        var bodyPad = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 4, 16, 4) };
        bodyPad.Controls.Add(termsBox);

        dlg.Controls.Add(bodyPad);
        dlg.Controls.Add(ackPanel);
        dlg.Controls.Add(header);

        if (dlg.ShowDialog(owner) != DialogResult.OK || !ackCheck.Checked)
            return false;

        var body = new JsonObject
        {
            ["termsVersion"] = version,
            ["customerAcknowledged"] = true,
            ["acceptanceMethod"] = "Digital Intake Form",
            ["notes"] = "Accepted in person by customer after reviewing applicable terms."
        };
        await api.Send("POST", $"crm/job-orders/{jobOrderId}/terms-acceptance", body);
        return true;
    }
}

