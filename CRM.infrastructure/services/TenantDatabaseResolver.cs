using CRM.infrastructure.data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CRM.infrastructure.services;

public sealed class TenantDatabaseResolver(PlatformMasterDbContext master) : ITenantDatabaseResolver
{
    public async Task<TenantDatabaseInfo> GetDatabaseInfoAsync(string tenantId)
    {
        var tenant = await master.Tenants.AsNoTracking().SingleOrDefaultAsync(t => t.TenantId == tenantId)
            ?? throw new InvalidOperationException($"Tenant '{tenantId}' is not registered.");

        if (!tenant.IsActive)
            throw new InvalidOperationException($"Tenant '{tenant.DisplayName}' is deactivated.");

        if (string.Equals(tenant.Status, "Provisioning", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Tenant '{tenant.DisplayName}' is currently provisioning. Database setup is pending.");

        if (string.Equals(tenant.Status, "Suspended", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Tenant '{tenant.DisplayName}' is suspended.");

        if (!string.Equals(tenant.Status, "Ready", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Tenant '{tenant.DisplayName}' is not ready for operational database access.");

        return new TenantDatabaseInfo
        {
            TenantId = tenant.TenantId,
            ConnectionKey = tenant.ConnectionKey,
            ServerName = tenant.ServerName,
            DatabaseName = tenant.DatabaseName
        };
    }

    public static string? ResolveConnectionString(
        IConfiguration configuration,
        string connectionKey,
        string? serverName,
        string? databaseName)
    {
        string? configured = configuration.GetConnectionString(connectionKey);
        if (!string.IsNullOrWhiteSpace(configured))
            return configured;

        if (string.IsNullOrWhiteSpace(databaseName))
            return null;

        string? masterConn = configuration.GetConnectionString("PlatformMaster");
        if (string.IsNullOrWhiteSpace(masterConn))
            return null;

        var builder = new SqlConnectionStringBuilder(masterConn)
        {
            InitialCatalog = databaseName.Trim()
        };
        if (!string.IsNullOrWhiteSpace(serverName)
            && builder.DataSource.Contains("localdb", StringComparison.OrdinalIgnoreCase))
        {
            builder.DataSource = serverName.Trim();
        }
        return builder.ConnectionString;
    }
}
