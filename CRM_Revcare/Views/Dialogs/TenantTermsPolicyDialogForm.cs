#nullable enable
using System;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal sealed partial class TenantTermsPolicyDialogForm : Form
{
    private readonly TenantApiClient api;

    public TenantTermsPolicyDialogForm() : this(null!) { }

    public TenantTermsPolicyDialogForm(TenantApiClient api)
    {
        InitializeComponent();
        this.api = api;
        RevCareTheme.StylePrimaryButton(publishButton);
        RevCareTheme.StyleSecondaryButton(closeButton);

        bool canPublish = api != null && api.Has("Staff.Manage");
        publishGroup.Visible = canPublish;

        publishButton.Click += async (_, _) => await PublishPolicyAsync();
        Shown += async (_, _) => await LoadTermsAsync();
    }

    private async Task LoadTermsAsync()
    {
        if (api == null) return;
        try
        {
            var versions = (await api.Send("GET", "crm/terms/versions"))?.AsArray();
            var active = await api.Send("GET", "crm/terms");

            string activeVer = active?["version"]?.ToString() ?? "v1.0";
            string activeTitle = active?["title"]?.ToString() ?? "Standard Workshop Terms & Cancellation Policy";
            activeVersionLabel.Text = $"Active Version: {activeVer} — {activeTitle}";

            var sb = new StringBuilder();
            if (active?["terms"] is JsonArray clauses)
            {
                sb.AppendLine($"ACTIVE POLICY ({activeVer}): {activeTitle}");
                sb.AppendLine(new string('─', 64));
                int idx = 1;
                foreach (var c in clauses)
                {
                    string text = c?.ToString() ?? "";
                    sb.AppendLine(System.Text.RegularExpressions.Regex.IsMatch(text, @"^\d+\.") ? text : $"{idx}. {text}");
                    idx++;
                }
                sb.AppendLine();
            }

            if (versions != null && versions.Count > 1)
            {
                sb.AppendLine("PUBLISHED VERSION HISTORY:");
                sb.AppendLine(new string('─', 64));
                foreach (var v in versions)
                {
                    string ver = v?["version"]?.ToString() ?? "";
                    string t = v?["title"]?.ToString() ?? "";
                    bool isAct = v?["isActive"]?.GetValue<bool>() ?? false;
                    sb.AppendLine($"• {ver} {(isAct ? "[ACTIVE]" : "[ARCHIVED VERSION]")} — {t}");
                }
            }

            policyTextBox.Text = sb.ToString();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not load terms policy: " + ex.Message, "Terms & Policy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task PublishPolicyAsync()
    {
        string ver = newVersionInput.Text.Trim();
        string title = newTitleInput.Text.Trim();
        var lines = newClausesInput.Lines.Select(l => l.Trim()).Where(l => l.Length > 0).ToList();

        if (string.IsNullOrWhiteSpace(ver) || string.IsNullOrWhiteSpace(title) || lines.Count == 0)
        {
            MessageBox.Show(this, "Enter version (e.g. v1.2), policy title, and at least one policy clause.", "Publish Policy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var termsArr = new JsonArray();
            foreach (var l in lines) termsArr.Add(l);
            await api.Send("POST", "crm/terms", new JsonObject
            {
                ["version"] = ver,
                ["title"] = title,
                ["terms"] = termsArr,
                ["makeActive"] = true
            });
            newVersionInput.Clear();
            newTitleInput.Clear();
            newClausesInput.Clear();
            await LoadTermsAsync();
            MessageBox.Show(this, $"Policy version {ver} published and activated.", "Policy Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Publish Policy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
