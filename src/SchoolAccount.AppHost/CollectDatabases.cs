using System.Reflection;
using Aspire.Hosting.Dotnet;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace SchoolAccount.AppHost;

/// <summary>
/// SQL Server with COLLECTPortal and CollectStateLedger on it. The server is built from
/// SchoolAccount-CollectStateLedgerDatabase, whose image creates CollectStateLedger and fills it
/// with test data. COLLECTPortal is built and filled by the Flyway folder under
/// tests/SchoolAccount.E2ETests/Databases.
/// </summary>
internal static class CollectDatabases
{
    // The iStore collation, the same as the ledger image uses, so the ledger sync procedure's
    // cross-database joins compare strings the same way.
    private const string Collation = "Latin1_General_CI_AS";

    private const string FlywayImage = "flyway/flyway";
    private const string FlywayTag = "latest";

    public static CollectDatabaseResources AddCollectDatabases(
        this IDistributedApplicationBuilder builder
    )
    {
        var portalFlyway = Path.GetFullPath(
            Path.Combine(
                builder.AppHostDirectory,
                "..",
                "..",
                "tests",
                "SchoolAccount.E2ETests",
                "Databases",
                "CollectPortal",
                "flyway"
            )
        );

        // The ledger image creates CollectStateLedger itself, then reports healthy here only once
        // its migrations and test data are in, so Aspire doesn't create that database.
        var sql = builder
            .AddSqlServer(ResourceNames.Sql)
            .WithDockerfile(FindLedgerRepository())
            .WithEnvironment("SEED_TEST_DATA", "true")
            .WithHealthCheck(CollectStateLedgerReadyCheck.Name)
            .WithLifetime(builder.GetDependencyLifetime())
            .WithDependencyGroup();

        builder
            .Services.AddHealthChecks()
            .Add(
                new HealthCheckRegistration(
                    CollectStateLedgerReadyCheck.Name,
                    _ => new CollectStateLedgerReadyCheck(sql.Resource),
                    failureStatus: null,
                    tags: null
                )
            );

        var portal = sql.AddDatabase(ResourceNames.CollectPortal, "COLLECTPortal")
            .WithCreationScript(
                $"""
                IF DB_ID(N'COLLECTPortal') IS NULL
                    CREATE DATABASE [COLLECTPortal] COLLATE {Collation};
                """
            );

        var portalMigrations = AddPortalMigrations(builder, sql, portal, portalFlyway);

        return new CollectDatabaseResources(sql, portalMigrations);
    }

    /// <summary>
    /// Gives the Collect API the server's connection string once both databases are migrated and
    /// seeded. It has no database in it, because the API names its tables in full.
    /// </summary>
    public static IResourceBuilder<DotnetProjectResource> WithCollectDatabases(
        this IResourceBuilder<DotnetProjectResource> collectApi,
        CollectDatabaseResources databases
    )
    {
        return collectApi
            .WithEnvironment("Census__ConnectionString", databases.Sql)
            .WaitFor(databases.Sql)
            .WaitForCompletion(databases.PortalMigrations);
    }

    private static IResourceBuilder<ContainerResource> AddPortalMigrations(
        IDistributedApplicationBuilder builder,
        IResourceBuilder<SqlServerServerResource> sql,
        IResourceBuilder<SqlServerDatabaseResource> database,
        string flywayDirectory
    )
    {
        var endpoint = sql.Resource.PrimaryEndpoint;

        var migrations = builder
            .AddContainer(ResourceNames.PortalMigrations, FlywayImage, FlywayTag)
            .WithDependencyGroup()
            .WithArgs("migrate")
            // conf/flyway.toml leaves the connection to these settings.
            .WithEnvironment(
                "FLYWAY_URL",
                ReferenceExpression.Create(
                    $"jdbc:sqlserver://{endpoint.Property(EndpointProperty.Host)}:{endpoint.Property(EndpointProperty.Port)};databaseName={database.Resource.DatabaseName};encrypt=true;trustServerCertificate=true;"
                )
            )
            .WithEnvironment("FLYWAY_USER", "sa")
            .WithEnvironment("FLYWAY_PASSWORD", sql.Resource.PasswordParameter)
            .WaitFor(database);

        foreach (var folder in (string[])["conf", "migrations", "seed"])
        {
            migrations.WithBindMount(
                Path.Combine(flywayDirectory, folder),
                $"/flyway/{folder}",
                isReadOnly: true
            );
        }

        return migrations;
    }

    // The path is set once, in the AppHost's project file. The seed folder only exists once the
    // ledger repository builds with Flyway, so it also catches a clone on an older branch.
    private static string FindLedgerRepository()
    {
        var repositoryPath = Path.GetFullPath(
            typeof(CollectDatabases)
                .Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .Single(attribute => attribute.Key == "CollectStateLedgerDatabasePath")
                .Value!
        );

        if (!Directory.Exists(Path.Combine(repositoryPath, "flyway", "seed")))
        {
            throw new InvalidOperationException(
                $"The ledger database's Flyway test data wasn't found in {repositoryPath}. "
                    + "Clone SchoolAccount-CollectStateLedgerDatabase next to this repository, "
                    + "on a branch that builds the ledger with Flyway."
            );
        }

        return repositoryPath;
    }
}

/// <summary>What the Collect API needs from <see cref="CollectDatabases"/>.</summary>
internal sealed record CollectDatabaseResources(
    IResourceBuilder<SqlServerServerResource> Sql,
    IResourceBuilder<ContainerResource> PortalMigrations
);
