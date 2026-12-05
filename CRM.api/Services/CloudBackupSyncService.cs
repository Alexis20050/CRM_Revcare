using System.Data;
using CRM.infrastructure.data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CRM.api;

public sealed class CloudBackupSyncService
{
    private static readonly SemaphoreSlim SyncLock = new(1, 1);
    private readonly IConfiguration configuration;
    private readonly ILogger<CloudBackupSyncService> logger;

    public CloudBackupSyncService(IConfiguration configuration, ILogger<CloudBackupSyncService> logger)
    {
        this.configuration = configuration;
        this.logger = logger;
    }

    public bool IsConfiguredAndLocalMaster()
    {
        string? env = Environment.GetEnvironmentVariable("REVCARE_ENVIRONMENT");
        if (string.Equals(env, "CLOUD", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(env, "DEMO", StringComparison.OrdinalIgnoreCase))
            return false;

        string? localMaster = configuration.GetConnectionString("PlatformMaster");
        string? cloudMaster = configuration["CloudBackup:Master"];
        string? localTenantA = configuration.GetConnectionString("TenantA");
        string? cloudTenantA = configuration["CloudBackup:TenantA"];

        if (string.IsNullOrWhiteSpace(localMaster) || string.IsNullOrWhiteSpace(cloudMaster) ||
            string.IsNullOrWhiteSpace(localTenantA) || string.IsNullOrWhiteSpace(cloudTenantA))
            return false;

        bool isLocal = localMaster.Contains("(localdb)", StringComparison.OrdinalIgnoreCase) ||
                       localMaster.Contains("localhost", StringComparison.OrdinalIgnoreCase) ||
                       localMaster.Contains("127.0.0.1", StringComparison.OrdinalIgnoreCase);
        bool cloudIsSameAsLocal = string.Equals(localMaster.Trim(), cloudMaster.Trim(), StringComparison.OrdinalIgnoreCase);
        return isLocal && !cloudIsSameAsLocal;
    }

    public async Task<IReadOnlyList<string>> SyncMasterAndTenantAAsync(CancellationToken ct = default)
    {
        if (!IsConfiguredAndLocalMaster())
            throw new InvalidOperationException("CloudBackup:Master and CloudBackup:TenantA must be configured with a local PlatformMaster source.");

        await SyncLock.WaitAsync(ct);
        try
        {
            var results = new List<string>();
            string localMaster = configuration.GetConnectionString("PlatformMaster")!;
            string cloudMaster = configuration["CloudBackup:Master"]!;
            string localTenantA = configuration.GetConnectionString("TenantA")!;
            string cloudTenantA = configuration["CloudBackup:TenantA"]!;

            await EnsureCloudMasterSchemaAsync(cloudMaster, ct);
            int masterTables = await CopyDatabaseAsync(localMaster, cloudMaster, ct);
            await PatchCloudTenantConnectionStringsAsync(cloudMaster, ct);
            results.Add($"PlatformMaster -> CloudBackup:Master ({masterTables} tables)");

            await EnsureCloudTenantSchemaAsync(cloudTenantA, ct);
            int tenantATables = await CopyDatabaseAsync(localTenantA, cloudTenantA, ct);
            results.Add($"TenantA -> CloudBackup:TenantA ({tenantATables} tables)");

            string? localTenantB = configuration.GetConnectionString("TenantB");
            string? cloudTenantB = configuration["CloudBackup:TenantB"];
            if (!string.IsNullOrWhiteSpace(localTenantB) && !string.IsNullOrWhiteSpace(cloudTenantB))
            {
                await EnsureCloudTenantSchemaAsync(cloudTenantB, ct);
                int tenantBTables = await CopyDatabaseAsync(localTenantB, cloudTenantB, ct);
                results.Add($"TenantB -> CloudBackup:TenantB ({tenantBTables} tables)");
            }

            string? localTenantC = configuration.GetConnectionString("TenantC");
            string? cloudTenantC = configuration["CloudBackup:TenantC"];
            if (!string.IsNullOrWhiteSpace(localTenantC) && !string.IsNullOrWhiteSpace(cloudTenantC))
            {
                await EnsureCloudTenantSchemaAsync(cloudTenantC, ct);
                int tenantCTables = await CopyDatabaseAsync(localTenantC, cloudTenantC, ct);
                results.Add($"TenantC -> CloudBackup:TenantC ({tenantCTables} tables)");
            }

            return results;
        }
        finally
        {
            SyncLock.Release();
        }
    }

    private async Task PatchCloudTenantConnectionStringsAsync(string cloudMasterConn, CancellationToken ct)
    {
        await using var conn = new SqlConnection(cloudMasterConn);
        await conn.OpenAsync(ct);

        var updates = new (string TenantId, string? CloudConn)[]
        {
            ("tenant-a", configuration["CloudBackup:TenantA"]),
            ("tenant-b", configuration["CloudBackup:TenantB"]),
            ("tenant-c", configuration["CloudBackup:TenantC"])
        };

        foreach (var (tenantId, cloudConn) in updates)
        {
            if (string.IsNullOrWhiteSpace(cloudConn)) continue;
            var parsed = new SqlConnectionStringBuilder(cloudConn);
            await using var cmd = new SqlCommand(
                "UPDATE dbo.Tenants SET ServerName = @srv, DatabaseName = @db WHERE TenantId = @id;", conn);
            cmd.Parameters.AddWithValue("@srv", parsed.DataSource ?? "");
            cmd.Parameters.AddWithValue("@db", parsed.InitialCatalog ?? "");
            cmd.Parameters.AddWithValue("@id", tenantId);
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    private static async Task EnsureCloudMasterSchemaAsync(string cloudConn, CancellationToken ct)
    {
        var opts = new DbContextOptionsBuilder<PlatformMasterDbContext>()
            .UseSqlServer(cloudConn)
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))
            .Options;
        await using var ctx = new PlatformMasterDbContext(opts);
        await ctx.Database.MigrateAsync(ct);
    }

    private static async Task EnsureCloudTenantSchemaAsync(string cloudConn, CancellationToken ct)
    {
        var opts = new DbContextOptionsBuilder<TenantCrmDbContext>()
            .UseSqlServer(cloudConn)
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning))
            .Options;
        await using var ctx = new TenantCrmDbContext(opts);
        await ctx.Database.MigrateAsync(ct);
    }

    private static async Task<int> CopyDatabaseAsync(string sourceConn, string targetConn, CancellationToken ct)
    {
        await using var src = new SqlConnection(sourceConn);
        await using var dst = new SqlConnection(targetConn);
        await src.OpenAsync(ct);
        await dst.OpenAsync(ct);

        var tables = await GetTopologicalTablesAsync(dst, ct);
        await using var tx = (SqlTransaction)await dst.BeginTransactionAsync(ct);
        try
        {
            // Delete child-to-parent inside transaction
            for (int i = tables.Count - 1; i >= 0; i--)
            {
                string table = tables[i];
                await using var delCmd = new SqlCommand($"DELETE FROM [dbo].[{table}];", dst, tx) { CommandTimeout = 120 };
                await delCmd.ExecuteNonQueryAsync(ct);
            }

            // Insert parent-to-child with KeepIdentity, excluding rowversion/timestamp & computed columns
            foreach (string table in tables)
            {
                var srcCols = await GetCopyableColumnsAsync(src, null, table, ct);
                var dstCols = await GetCopyableColumnsAsync(dst, tx, table, ct);
                var commonCols = srcCols.Where(c => dstCols.Contains(c, StringComparer.OrdinalIgnoreCase)).ToList();
                if (commonCols.Count == 0) continue;

                string colList = string.Join(", ", commonCols.Select(c => $"[{c}]"));
                await using var readCmd = new SqlCommand($"SELECT {colList} FROM [dbo].[{table}];", src) { CommandTimeout = 120 };
                await using var reader = await readCmd.ExecuteReaderAsync(CommandBehavior.Default, ct);

                using var bulk = new SqlBulkCopy(dst, SqlBulkCopyOptions.KeepIdentity, tx)
                {
                    DestinationTableName = $"[dbo].[{table}]",
                    BulkCopyTimeout = 120
                };
                foreach (string col in commonCols)
                    bulk.ColumnMappings.Add(col, col);

                await bulk.WriteToServerAsync(reader, ct);
            }

            await tx.CommitAsync(ct);
            return tables.Count;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    private static async Task<List<string>> GetTopologicalTablesAsync(SqlConnection conn, CancellationToken ct)
    {
        var allTables = new List<string>();
        await using (var cmd = new SqlCommand(
            "SELECT name FROM sys.tables WHERE is_ms_shipped = 0 AND name NOT IN ('sysdiagrams', '__EFMigrationsHistory') ORDER BY name;", conn))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
                allTables.Add(r.GetString(0));
        }

        var deps = allTables.ToDictionary(t => t, _ => new HashSet<string>(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
        await using (var cmd = new SqlCommand(@"
            SELECT OBJECT_NAME(fk.parent_object_id) AS ChildTable,
                   OBJECT_NAME(fk.referenced_object_id) AS ParentTable
            FROM sys.foreign_keys fk
            WHERE fk.parent_object_id <> fk.referenced_object_id;", conn))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
            {
                string child = r.GetString(0);
                string parent = r.GetString(1);
                if (deps.ContainsKey(child) && deps.ContainsKey(parent))
                    deps[child].Add(parent);
            }
        }

        var ordered = new List<string>();
        var remaining = new HashSet<string>(allTables, StringComparer.OrdinalIgnoreCase);
        while (remaining.Count > 0)
        {
            var ready = remaining.Where(t => deps[t].All(p => !remaining.Contains(p))).OrderBy(t => t).ToList();
            if (ready.Count == 0)
            {
                ordered.AddRange(remaining.OrderBy(t => t));
                break;
            }
            foreach (string t in ready)
            {
                ordered.Add(t);
                remaining.Remove(t);
            }
        }
        return ordered;
    }

    private static async Task<List<string>> GetCopyableColumnsAsync(SqlConnection conn, SqlTransaction? tx, string table, CancellationToken ct)
    {
        var cols = new List<string>();
        await using var cmd = new SqlCommand(@"
            SELECT c.name
            FROM sys.columns c
            WHERE c.object_id = OBJECT_ID(@tbl)
              AND c.system_type_id <> 189
              AND c.is_computed = 0
            ORDER BY c.column_id;", conn, tx);
        cmd.Parameters.AddWithValue("@tbl", $"dbo.{table}");
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
            cols.Add(r.GetString(0));
        return cols;
    }
}

public sealed class CloudBackupBackgroundService : BackgroundService
{
    private readonly CloudBackupSyncService sync;
    private readonly ILogger<CloudBackupBackgroundService> logger;

    public CloudBackupBackgroundService(CloudBackupSyncService sync, ILogger<CloudBackupBackgroundService> logger)
    {
        this.sync = sync;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!sync.IsConfiguredAndLocalMaster()) return;
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                var summary = await sync.SyncMasterAndTenantAAsync(stoppingToken);
                logger.LogInformation("Cloud backup sync completed: {Summary}", string.Join("; ", summary));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Scheduled cloud backup sync failed.");
            }
        }
    }
}
