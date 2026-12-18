#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CRM_Revcare_;

internal sealed record TenantResolutionInfo(string TenantId, string DisplayName, string Role, string Status, bool IsActive);
internal sealed record ModuleEntitlementInfo(string ModuleId, string DisplayName, string Description, bool IsImplemented, string RequiredDependencies, bool IsEnabled, string Reason, DateTime? UpdatedAtUtc, string UpdatedBy);
internal sealed record FeatureEntitlementInfo(string FeatureKey, string ModuleId, string DisplayName, string Description, bool ModuleEnabled, bool IsEnabled, string Reason, string UpdatedBy, DateTime? UpdatedAtUtc);

internal sealed class TenantApiClient : IDisposable
{
    private readonly HttpClient http;

    public string Role { get; private set; } = "";
    public string Username { get; private set; } = "";
    public string TenantId { get; private set; } = "";
    public string? CompanyName { get; set; }
    public string? BranchCode { get; private set; }
    public string? BranchId { get; private set; }
    public string TenantStatus { get; private set; } = "";
    public bool IsSuperAdmin { get; private set; }
    public string[] Permissions { get; private set; } = Array.Empty<string>();
    public string[] EnabledModules { get; private set; } = Array.Empty<string>();
    public string[] EnabledFeatures { get; private set; } = Array.Empty<string>();
    public string MaintenanceBanner { get; private set; } = "";
    public string EnvironmentDisplayName => Environment.GetEnvironmentVariable("REVCARE_ENVIRONMENT")?.ToUpperInvariant() ?? (http.BaseAddress?.Host.Contains("localhost") == true ? "LOCAL" : "CLOUD");

    public bool Has(string permission) => Permissions.Contains(permission);
    public bool HasModule(string moduleId) => EnabledModules.Contains(moduleId, StringComparer.OrdinalIgnoreCase);
    public bool HasFeature(string featureKey) => EnabledFeatures.Length == 0 || EnabledFeatures.Contains(featureKey, StringComparer.OrdinalIgnoreCase);

    public TenantApiClient(string address, HttpMessageHandler? handler = null)
    {
        var uri = new Uri(address.TrimEnd('/') + "/");
        if (uri.Scheme != "https" && !uri.IsLoopback) throw new InvalidOperationException("The API address must use HTTPS.");
        http = handler == null ? new HttpClient() : new HttpClient(handler);
        http.BaseAddress = uri;
        http.Timeout = TimeSpan.FromSeconds(60);
    }

    public async Task<bool> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(3));
            using var response = await http.GetAsync("health", cts.Token);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<(bool IsSuperAdmin, List<TenantResolutionInfo> Tenants)> ResolveTenantsAsync(string username, string password)
    {
        var body = new JsonObject { ["username"] = username, ["password"] = password };
        var res = await Send("POST", "auth/resolve-tenants", body);
        bool isSuperAdmin = res?["isSuperAdmin"]?.GetValue<bool>() ?? false;
        var tenants = new List<TenantResolutionInfo>();
        if (res?["tenants"] is JsonArray arr)
        {
            foreach (var node in arr)
            {
                if (node == null) continue;
                tenants.Add(new TenantResolutionInfo(
                    node["tenantId"]?.GetValue<string>() ?? "",
                    node["displayName"]?.GetValue<string>() ?? "",
                    node["role"]?.GetValue<string>() ?? "",
                    node["status"]?.GetValue<string>() ?? "Ready",
                    node["isActive"]?.GetValue<bool>() ?? true
                ));
            }
        }
        return (isSuperAdmin, tenants);
    }

    public async Task<bool> Login(string username, string password) => await LoginAsync(username, password, "tenant-a");

    public async Task<bool> LoginAsync(string username, string password, string? tenantId)
    {
        http.DefaultRequestHeaders.Authorization = null;
        var body = new JsonObject { ["username"] = username, ["password"] = password };
        if (!string.IsNullOrWhiteSpace(tenantId)) body["tenantId"] = tenantId;

        var result = await Send("POST", "auth/login", body);
        string token = result?["accessToken"]?.GetValue<string>() ?? "";
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var identity = await Send("GET", "auth/me");
        Username = username;
        TenantId = identity?["tenantId"]?.GetValue<string>() ?? (tenantId ?? "");
        Role = identity?["role"]?.GetValue<string>() ?? "";
        BranchCode = identity?["branchCode"]?.GetValue<string>();
        BranchId = identity?["branchId"]?.GetValue<string>();
        TenantStatus = identity?["status"]?.GetValue<string>() ?? "Ready";
        IsSuperAdmin = string.Equals(Role, "SuperAdmin", StringComparison.OrdinalIgnoreCase);

        Permissions = identity?["permissions"] is JsonArray pArr
            ? pArr.Select(n => n?.GetValue<string>() ?? "").Where(s => !string.IsNullOrEmpty(s)).ToArray()
            : Array.Empty<string>();

        EnabledModules = identity?["enabledModules"] is JsonArray mArr
            ? mArr.Select(n => n?.GetValue<string>() ?? "").Where(s => !string.IsNullOrEmpty(s)).ToArray()
            : Array.Empty<string>();

        EnabledFeatures = identity?["enabledFeatures"] is JsonArray fArr
            ? fArr.Select(n => n?.GetValue<string>() ?? "").Where(s => !string.IsNullOrEmpty(s)).ToArray()
            : Array.Empty<string>();

        MaintenanceBanner = identity?["maintenanceBanner"]?.GetValue<string>() ?? "";

        return true;
    }

    public async Task RefreshSessionAccessAsync()
    {
        if (http.DefaultRequestHeaders.Authorization == null || IsSuperAdmin) return;
        try
        {
            var identity = await Send("GET", "auth/me");
            if (identity == null) return;
            Permissions = identity["permissions"] is JsonArray pArr
                ? pArr.Select(n => n?.GetValue<string>() ?? "").Where(s => !string.IsNullOrEmpty(s)).ToArray()
                : Permissions;
            EnabledModules = identity["enabledModules"] is JsonArray mArr
                ? mArr.Select(n => n?.GetValue<string>() ?? "").Where(s => !string.IsNullOrEmpty(s)).ToArray()
                : EnabledModules;
            EnabledFeatures = identity["enabledFeatures"] is JsonArray fArr
                ? fArr.Select(n => n?.GetValue<string>() ?? "").Where(s => !string.IsNullOrEmpty(s)).ToArray()
                : EnabledFeatures;
            MaintenanceBanner = identity["maintenanceBanner"]?.GetValue<string>() ?? "";
        }
        catch { }
    }

    public void ClearSession()
    {
        http.DefaultRequestHeaders.Authorization = null;
        Role = "";
        Username = "";
        TenantId = "";
        CompanyName = null;
        BranchCode = null;
        BranchId = null;
        TenantStatus = "";
        IsSuperAdmin = false;
        Permissions = Array.Empty<string>();
        EnabledModules = Array.Empty<string>();
        EnabledFeatures = Array.Empty<string>();
    }

    // Tenant Module Metadata
    public async Task<JsonArray> GetModulesAsync()
    {
        var node = await Send("GET", "crm/modules");
        return node as JsonArray ?? new JsonArray();
    }

    // Staff Profile Retry
    public async Task<JsonNode?> RetryStaffProfileAsync(string userId) =>
        await Send("POST", $"crm/staff/{userId}/retry-profile");

    // Master Admin API
    public async Task<JsonArray> GetMasterTenantsAsync() =>
        (await Send("GET", "master/tenants")) as JsonArray ?? new JsonArray();

    public async Task<JsonObject?> GetNextTenantDefaultsAsync() =>
        await Send("GET", "master/tenants/next-defaults") as JsonObject;

    public async Task<JsonNode?> OnboardMasterTenantAsync(
        string displayName,
        string planId,
        string billingCycle,
        string ownerFirstName,
        string ownerLastName,
        string ownerUsername,
        string ownerPassword,
        string? tenantId = null,
        string? companyCode = null,
        string? connectionKey = null,
        string? databaseName = null,
        bool autoProvisionDatabase = true,
        bool recordInitialPayment = true) =>
        await Send("POST", "master/tenants/onboard", new JsonObject
        {
            ["displayName"] = displayName,
            ["planId"] = planId,
            ["billingCycle"] = billingCycle,
            ["ownerFirstName"] = ownerFirstName,
            ["ownerLastName"] = ownerLastName,
            ["ownerUsername"] = ownerUsername,
            ["ownerPassword"] = ownerPassword,
            ["tenantId"] = string.IsNullOrWhiteSpace(tenantId) ? null : tenantId,
            ["companyCode"] = string.IsNullOrWhiteSpace(companyCode) ? null : companyCode,
            ["connectionKey"] = string.IsNullOrWhiteSpace(connectionKey) ? null : connectionKey,
            ["databaseName"] = string.IsNullOrWhiteSpace(databaseName) ? null : databaseName,
            ["autoProvisionDatabase"] = autoProvisionDatabase,
            ["recordInitialPayment"] = recordInitialPayment
        });

    public async Task<JsonNode?> RegisterMasterTenantAsync(string tenantId, string displayName, string connectionKey) =>
        await Send("POST", "master/tenants", new JsonObject
        {
            ["tenantId"] = tenantId,
            ["displayName"] = displayName,
            ["connectionKey"] = connectionKey
        });

    public async Task<JsonNode?> UpdateMasterTenantStatusAsync(string tenantId, string status, bool? isActive = null)
    {
        var body = new JsonObject { ["status"] = status };
        if (isActive.HasValue) body["isActive"] = isActive.Value;
        return await Send("PUT", $"master/tenants/{tenantId}/status", body);
    }

    public async Task<JsonNode?> GetMasterTenantHealthAsync(string tenantId) =>
        await Send("GET", $"master/tenants/{tenantId}/health");

    public async Task<JsonNode?> ProvisionMasterTenantOwnerAsync(string tenantId, string username, string password, string displayName, string? firstName = null, string? lastName = null) =>
        await Send("POST", $"master/tenants/{tenantId}/owner", new JsonObject
        {
            ["username"] = username,
            ["password"] = password,
            ["displayName"] = displayName,
            ["firstName"] = string.IsNullOrWhiteSpace(firstName) ? null : firstName,
            ["lastName"] = string.IsNullOrWhiteSpace(lastName) ? null : lastName
        });

    public async Task<JsonArray> GetMasterModulesAsync() =>
        (await Send("GET", "master/modules")) as JsonArray ?? new JsonArray();

    public async Task<List<ModuleEntitlementInfo>> GetTenantModulesAsync(string tenantId)
    {
        var node = await Send("GET", $"master/tenants/{tenantId}/modules");
        var list = new List<ModuleEntitlementInfo>();
        if (node is JsonArray arr)
        {
            foreach (var item in arr)
            {
                if (item == null) continue;
                list.Add(new ModuleEntitlementInfo(
                    item["moduleId"]?.GetValue<string>() ?? "",
                    item["displayName"]?.GetValue<string>() ?? "",
                    item["description"]?.GetValue<string>() ?? "",
                    item["isImplemented"]?.GetValue<bool>() ?? false,
                    item["requiredDependencies"]?.GetValue<string>() ?? "",
                    item["isEnabled"]?.GetValue<bool>() ?? false,
                    item["reason"]?.GetValue<string>() ?? "",
                    item["updatedAtUtc"] != null ? DateTime.Parse(item["updatedAtUtc"]!.ToString()) : null,
                    item["updatedBy"]?.GetValue<string>() ?? ""
                ));
            }
        }
        return list;
    }

    public async Task<JsonNode?> UpdateTenantModuleAsync(string tenantId, string moduleId, bool isEnabled, string reason) =>
        await Send("PUT", $"master/tenants/{tenantId}/modules/{moduleId}", new JsonObject
        {
            ["isEnabled"] = isEnabled,
            ["reason"] = reason
        });

    public async Task<JsonArray> GetMasterAuditAsync(string? tenantId = null)
    {
        string path = "master/audit" + (string.IsNullOrWhiteSpace(tenantId) ? "" : $"?tenantId={Uri.EscapeDataString(tenantId)}");
        return (await Send("GET", path)) as JsonArray ?? new JsonArray();
    }

    public async Task<List<FeatureEntitlementInfo>> GetTenantFeaturesAsync(string tenantId)
    {
        var node = await Send("GET", $"master/tenants/{tenantId}/features");
        var list = new List<FeatureEntitlementInfo>();
        if (node is JsonArray arr)
        {
            foreach (var item in arr)
            {
                if (item == null) continue;
                list.Add(new FeatureEntitlementInfo(
                    item["featureKey"]?.GetValue<string>() ?? "",
                    item["moduleId"]?.GetValue<string>() ?? "",
                    item["displayName"]?.GetValue<string>() ?? "",
                    item["description"]?.GetValue<string>() ?? "",
                    item["moduleEnabled"]?.GetValue<bool>() ?? false,
                    item["isEnabled"]?.GetValue<bool>() ?? true,
                    item["reason"]?.GetValue<string>() ?? "",
                    item["updatedBy"]?.GetValue<string>() ?? "",
                    item["updatedAtUtc"] != null ? DateTime.Parse(item["updatedAtUtc"]!.ToString()) : null
                ));
            }
        }
        return list;
    }

    public async Task<JsonNode?> UpdateTenantFeatureAsync(string tenantId, string featureKey, bool isEnabled, string reason) =>
        await Send("PUT", $"master/tenants/{tenantId}/features/{Uri.EscapeDataString(featureKey)}", new JsonObject
        {
            ["isEnabled"] = isEnabled,
            ["reason"] = reason
        });

    public async Task<JsonArray> GetMasterPlansAsync() =>
        (await Send("GET", "master/plans")) as JsonArray ?? new JsonArray();

    public async Task<JsonArray> GetBranchesAsync() =>
        (await Send("GET", "crm/branches")) as JsonArray ?? new JsonArray();

    public async Task<JsonNode?> ChangeTenantSubscriptionAsync(string tenantId, string planId, string reason) =>
        await Send("PUT", $"master/tenants/{tenantId}/subscription", new JsonObject
        {
            ["planId"] = planId,
            ["reason"] = reason
        });

    public async Task<JsonObject?> GetMasterSummaryReportAsync(int days = 30, DateTime? fromUtc = null, DateTime? toUtc = null)
    {
        string q = fromUtc.HasValue && toUtc.HasValue
            ? $"fromUtc={Uri.EscapeDataString(fromUtc.Value.ToString("O"))}&toUtc={Uri.EscapeDataString(toUtc.Value.ToString("O"))}"
            : $"days={days}";
        return await Send("GET", $"master/reports/summary?{q}") as JsonObject;
    }

    public async Task<JsonObject?> GetMasterTenantReportAsync(string tenantId, int days = 30, DateTime? fromUtc = null, DateTime? toUtc = null)
    {
        string q = fromUtc.HasValue && toUtc.HasValue
            ? $"fromUtc={Uri.EscapeDataString(fromUtc.Value.ToString("O"))}&toUtc={Uri.EscapeDataString(toUtc.Value.ToString("O"))}"
            : $"days={days}";
        return await Send("GET", $"master/reports/tenants/{Uri.EscapeDataString(tenantId)}?{q}") as JsonObject;
    }

    public async Task<JsonObject?> GetSystemConfigAsync() =>
        await Send("GET", "master/system/config") as JsonObject;

    public async Task<JsonNode?> SaveSystemConfigAsync(JsonArray settings) =>
        await Send("PUT", "master/system/config", new JsonObject { ["settings"] = settings });

    public async Task<JsonArray> GetMasterPlatformTermsAsync() =>
        (await Send("GET", "master/platform-terms")) as JsonArray ?? new JsonArray();

    public async Task<JsonNode?> SaveMasterPlatformTermsAsync(string version, string title, IEnumerable<string> clauses, bool activate = true)
    {
        var arr = new JsonArray();
        foreach (var c in clauses) arr.Add(c);
        return await Send("POST", "master/platform-terms", new JsonObject
        {
            ["version"] = version,
            ["title"] = title,
            ["clauses"] = arr,
            ["activate"] = activate
        });
    }

    public async Task<JsonNode?> ActivateMasterPlatformTermsAsync(string version) =>
        await Send("POST", $"master/platform-terms/{Uri.EscapeDataString(version)}/activate");

    public async Task<JsonObject?> GetBackupStatusAsync() =>
        await Send("GET", "master/backup/status") as JsonObject;

    public async Task<JsonArray> GetBackupHistoryAsync() =>
        (await Send("GET", "master/backup/history")) as JsonArray ?? new JsonArray();

    public async Task<JsonObject?> TriggerBackupSyncAsync() =>
        await Send("POST", "master/backup/sync") as JsonObject;

    public async Task<JsonObject?> SyncTenantPlanDefaultsAsync(string tenantId) =>
        await Send("POST", $"master/tenants/{Uri.EscapeDataString(tenantId)}/sync-plan-defaults") as JsonObject;

    public async Task<JsonObject?> GetMasterSubscriptionOverviewAsync() =>
        await Send("GET", "master/subscriptions/overview") as JsonObject;

    public async Task<JsonNode?> UpdatePlanPricingAsync(
        string planId,
        decimal monthlyPrice,
        decimal? annualPrice,
        bool syncActiveSubscribers,
        string reason) =>
        await Send("PUT", $"master/plans/{Uri.EscapeDataString(planId)}/pricing", new JsonObject
        {
            ["monthlyPrice"] = monthlyPrice,
            ["annualPrice"] = annualPrice,
            ["syncActiveSubscribers"] = syncActiveSubscribers,
            ["reason"] = reason
        });

    public async Task<JsonNode?> RecordSubscriptionPaymentAsync(
        string tenantId,
        decimal amountPaid,
        string planId,
        string billingCycle,
        string paymentMethod,
        string referenceNo,
        string notes) =>
        await Send("POST", $"master/tenants/{Uri.EscapeDataString(tenantId)}/subscription-payments", new JsonObject
        {
            ["amountPaid"] = amountPaid,
            ["planId"] = planId,
            ["billingCycle"] = billingCycle,
            ["paymentMethod"] = paymentMethod,
            ["referenceNo"] = referenceNo,
            ["notes"] = notes
        });

    public async Task<JsonNode?> ReviewBusinessActionAsync(int actionId, bool approve, string? notes, JsonNode? rowVersion) =>
        await Send("POST", $"crm/bi/actions/{actionId}/review", new JsonObject
        {
            ["approve"] = approve,
            ["notes"] = notes ?? "",
            ["rowVersion"] = rowVersion?.DeepClone()
        });

    public async Task<JsonNode?> Send(string method, string path, JsonNode? body = null, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path.TrimStart('/'));
        if (body != null) request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        using var response = await http.SendAsync(request, cancellationToken);
        string text = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized) throw new InvalidOperationException("Sign-in failed or your session expired. Sign in again.");
            if (response.StatusCode == HttpStatusCode.Forbidden) throw new InvalidOperationException("Your current role does not permit this action. Sign in again if your access has changed.");
            string message = "The request could not be completed. Reload the record and try again.";
            try
            {
                var json = JsonNode.Parse(text);
                message = json is JsonValue ? json.GetValue<string>() : json?["error"]?.ToString() ?? json?["detail"]?.ToString() ?? message;
            }
            catch { }
            throw new InvalidOperationException(message);
        }
        return string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text);
    }

    public void Dispose() => http.Dispose();
}
