#nullable enable annotations
using System;
using System.Text.Json.Nodes;

namespace CRM_Revcare_;
public partial class TenantAssignmentForm : TenantEntryForm
{
    public TenantAssignmentForm()
    {
        InitializeComponent();
        MinimumSize = new System.Drawing.Size(520, 320);
        editorHost.AutoScroll = false;
        if (fieldsLayout.ColumnStyles.Count > 0)
            fieldsLayout.ColumnStyles[0].Width = 155;
        userIdInput.SizeChanged += (_, _) =>
        {
            if (userIdInput.Width > 0)
                userIdInput.DropDownWidth = userIdInput.Width;
        };
    }

    internal static string FormatRoleLabel(string? role) => role switch
    {
        "AutomotiveMechanic" => "Automotive Mechanic",
        "LeadMechanic" => "Lead Mechanic",
        "DetailingTechnician" => "Detailing Technician",
        "ServiceAdvisor" => "Service Advisor",
        "OwnerManager" => "Owner / Manager",
        _ => string.IsNullOrWhiteSpace(role) ? "Workshop Staff" : role
    };

    internal static TenantChoice ToChoice(JsonNode s)
    {
        string displayName = s["displayName"]?.ToString()?.Trim() ?? "Staff Member";
        string roleLabel = FormatRoleLabel(s["role"]?.ToString()?.Trim());
        bool isRoleOnly = s["isRoleLabelDisplayName"]?.GetValue<bool>()
            ?? CRM.infrastructure.services.MechanicEligibilityService.IsRoleLabelName(displayName);
        string baseLabel = isRoleOnly || string.Equals(displayName, roleLabel, StringComparison.OrdinalIgnoreCase)
            ? roleLabel
            : $"{displayName} ({roleLabel})";
        int? activeTasks = s["activeTaskCount"]?.GetValue<int>();
        string label = activeTasks.HasValue ? $"{baseLabel} — {activeTasks.Value} active" : baseLabel;
        return new TenantChoice(label, s["userId"]!.DeepClone());
    }
}

