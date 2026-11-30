// Runs School Account locally: `dotnet run --project src/SchoolAccount.AppHost`.
//
// What it starts
// - The web app.
// - SQL Server with COLLECTPortal and CollectStateLedger, built and seeded by the
//   Flyway folders under tests/SchoolAccount.E2ETests/Databases.
// - The Collect API, from its own repository cloned next to this one
//   (../SchoolAccount-CollectAPI). The AppHost builds it, gives it the SQL
//   Server above once both databases are seeded, and the web app waits for it
//   and is given its address.
// - Azurite, for the feedback form's Table Storage. The AppHost creates the
//   SchoolAccountFeedback table and gives the web app the connection string.
//
// Both use their own launch profiles and settings, as if they were run directly,
// so the web app's address matches the one registered with DfE Sign-in. The
// Collect API gets any free port, so one already running by hand doesn't clash.
//
// Every resource reports healthy only once it answers requests on /health.
//
// Set DependenciesOnly=true to start only SQL Server, the Flyway runs and
// Azurite. The web app and the Collect API then wait, stopped, until you start
// them from the dashboard or with `aspire resource <name> start`.
//
// Where things live
// - WebApp.cs, CollectApi.cs, CollectDatabases.cs, FeedbackStorage.cs: one file
//   per resource, each with an Add method, and a With method where another
//   resource depends on it.
// - DependencyContainers.cs, DependenciesOnly.cs: settings for how resources
//   start and live.
// - ResourceNames.cs: resource names.
using SchoolAccount.AppHost;

var builder = DistributedApplication.CreateBuilder(args);

var databases = builder.AddCollectDatabases();

var collectApi = builder
    .AddCollectApi()
    .WithCollectDatabases(databases)
    .WithStartUnlessDependenciesOnly();

var feedbackStorage = builder.AddFeedbackStorage();

builder
    .AddWebApp()
    .WithCollectApi(collectApi)
    .WithFeedbackStorage(feedbackStorage)
    .WithStartUnlessDependenciesOnly();

await builder.Build().RunAsync();
