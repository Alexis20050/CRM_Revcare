using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Windows.Forms;

namespace CRM_Revcare_;

internal static class BayPinSessionHelper
{
    private static readonly Dictionary<string, string> UnlockedPins = new(StringComparer.OrdinalIgnoreCase);

    private static string BuildPrefix(TenantApiClient api) =>
        $"{api?.TenantId ?? ""}|{api?.Username ?? ""}|";

    private static string BuildKey(TenantApiClient api, string assigneeUserId) =>
        BuildPrefix(api) + (assigneeUserId ?? "");

    public static bool HasUnlockedPins(TenantApiClient api)
    {
        if (api == null) return false;
        string prefix = BuildPrefix(api);
        return UnlockedPins.Keys.Any(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    public static void LockAll(TenantApiClient api)
    {
        if (api == null) return;
        string prefix = BuildPrefix(api);
        foreach (string key in UnlockedPins.Keys.Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList())
            UnlockedPins.Remove(key);
    }

    public static void Invalidate(TenantApiClient api, JsonObject taskRow)
    {
        if (api == null || taskRow == null) return;
        string assigneeId = taskRow["assignedUserId"]?.ToString() ?? "";
        if (!string.IsNullOrWhiteSpace(assigneeId))
            UnlockedPins.Remove(BuildKey(api, assigneeId));
    }

    public static bool ResolveTaskPin(IWin32Window owner, TenantApiClient api, JsonObject taskRow, out string pin)
    {
        pin = null;
        if (taskRow == null || !(taskRow["requiresPin"]?.GetValue<bool>() ?? false))
            return true;

        string assigneeId = taskRow["assignedUserId"]?.ToString() ?? "";
        string techName = taskRow["assignedTo"]?.ToString() ?? "Technician";
        string key = BuildKey(api, assigneeId);

        if (!string.IsNullOrWhiteSpace(assigneeId) && UnlockedPins.TryGetValue(key, out string cachedPin) && !string.IsNullOrEmpty(cachedPin))
        {
            pin = cachedPin;
            return true;
        }

        string entered = TenantWorkspaceForm.PromptBayPin(owner, techName);
        if (string.IsNullOrEmpty(entered))
            return false;

        if (!string.IsNullOrWhiteSpace(assigneeId))
            UnlockedPins[key] = entered;

        pin = entered;
        return true;
    }
}
