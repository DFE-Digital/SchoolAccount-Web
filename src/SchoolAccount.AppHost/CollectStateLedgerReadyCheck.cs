using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace SchoolAccount.AppHost;

/// <summary>
/// Healthy once the ledger image's Flyway run has finished with CollectStateLedger. SQL Server
/// accepts connections before then, so Aspire's own check would let the Collect API and the tests
/// in while Flyway is still running.
/// </summary>
internal sealed class CollectStateLedgerReadyCheck(SqlServerServerResource sql) : IHealthCheck
{
    public const string Name = "collect-state-ledger-ready";

    // Flyway's history table exists once it has started, and its session, which connects as the
    // JDBC driver, is gone once it has finished. If Flyway fails, the container stops instead.
    private const string Query = """
        SELECT CASE
            WHEN OBJECT_ID(N'CollectStateLedger.dbo.FlywaySchemaMigrations') IS NOT NULL
                AND NOT EXISTS (
                    SELECT 1
                    FROM sys.dm_exec_sessions
                    WHERE program_name = N'Microsoft JDBC Driver for SQL Server'
                        AND database_id = DB_ID(N'CollectStateLedger')
                )
            THEN 1
            ELSE 0
        END
        """;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default
    )
    {
        var connectionString = await sql.ConnectionStringExpression.GetValueAsync(
            cancellationToken
        );

        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new SqlCommand(Query, connection);
            var ready = (int)await command.ExecuteScalarAsync(cancellationToken) == 1;

            return ready
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("CollectStateLedger is still being built.");
        }
        catch (SqlException exception)
        {
            return HealthCheckResult.Unhealthy(
                "SQL Server isn't accepting queries yet.",
                exception
            );
        }
    }
}
