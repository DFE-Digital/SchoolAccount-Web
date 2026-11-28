# Introduction

SchoolAccount-Web is an MVC presentation application for the DfE School Account service built on .NET 10. It
uses a minimal clean architecture solution, with CQRS abstractions, structured logging, error handling, and
architecture tests.

## Documentation

- [Clean Architecture](docs/clean-architecture.md) - layers, dependency rules, and code organisation
- [Coding Standards](docs/coding-standards.md) - formatting, code analysis, naming, and style conventions
- [Contributing](docs/contributing.md) - guidance on repository branching strategies
- [Testing Standards](docs/testing-standards.md) - conventions and practices for writing tests
- [Integration Testing](docs/integration-testing.md) - guidance on integration testing of the controller endpoints
- [Feature Flags](docs/feature-flags.md) - adding, gating, testing, switching and removing feature flags
- [E2E Tests](tests/SchoolAccount.E2ETests/README.md) - running the Playwright tests, and the test data the databases are seeded with

Architecture decisions are recorded as ADRs in the [decisions](decisions) folder:

- [Use Markdown Architectural Decision Records](decisions/0001-record-architecture-decisions.md) - why and how we record decisions
- [Structure the solution using clean architecture](decisions/0002-use-clean-architecture.md) - layers, dependency rules, and code organisation
- [Strip the imported template to a minimal core](decisions/0003-strip-imported-template-to-minimal-core.md) - what was removed from the original template and why
- [Run tests on the Microsoft Testing Platform](decisions/0004-microsoft-testing-platform-and-ci-reporting.md) - testing platform and how results and coverage are reported in CI
- [Format code with CSharpier](decisions/0005-format-code-with-csharpier.md) - why formatting is automated and enforced in the build
- [Enforce code quality with Roslyn analysers](decisions/0006-enforce-code-quality-with-roslyn-analysers.md) - why SonarAnalyzer.CSharp and strict analysis are enforced in the build
- [Supporting SASS within GDS Styles](decisions/0007-supporting-sass-within-gds-styles.md) - why SASS support has been enabled
- [Use feature structure](decisions/0008-use-feature-structure.md) - why the feature structure has been adopted
- [Authentication using DSI](decisions/0009-authenticate-using-dsi.md) - why we authenticate with DfE Sign-In
- [Use containerisation to publish code](decisions/0010-use-containerisation-to-publish-code.md) - why we have chosen to use containerisation and push to the github container registry
- [Integrate with the Academies API](decisions/0011-use-academies-api.md) - why we have used the Academies API
- [Use the Azure Monitor OpenTelemetry distro for telemetry](decisions/0012-use-azure-monitor-opentelemetry-distro.md) - how logs, traces and metrics reach Azure Monitor and Rider
- [Use feature flags from Azure App Configuration](decisions/0013-use-feature-flags-from-azure-app-configuration.md) - how features are switched on and off per environment without a release
- [Use Aspire to run the app and its dependencies](decisions/0014-use-aspire-to-run-the-app-and-its-dependencies.md) - how the app, the Collect API, the databases and Azurite start together locally and in the E2E tests

New decisions should follow the [ADR template](decisions/0000-adr-template.md).

# Getting Started

Follow these steps to start the MVC locally.

**Note:** Windows users can use the `git bash` command prompt to run the project's `.sh` bash scripts.

1. Install prerequisites:
    - [.NET 10 SDK](https://dotnet.microsoft.com/download)
    - [Docker Desktop](https://www.docker.com/products/docker-desktop/)
    - Rider, Visual Studio, or Visual Studio Code
    - Clone the [Collect API repository](https://github.com/DFE-Digital/SchoolAccount-CollectAPI) next to this one,
      as `SchoolAccount-CollectAPI`
    - Clone the [ledger database repository](https://github.com/DFE-Digital/SchoolAccount-CollectStateLedgerDatabase)
      next to this one, as `SchoolAccount-CollectStateLedgerDatabase`

2. Run the setup script from the repository root to restore the dotnet tools and enable the git hooks:

   ```bash
   ./init.sh
   ```

3. Run the MVC using one of the following:

   | Method         | Command                                            | Outcome                                                                                      |
   |----------------|----------------------------------------------------|----------------------------------------------------------------------------------------------|
   | Aspire         | `dotnet run --project src/SchoolAccount.AppHost`   | Starts the MVC, the Collect API, SQL Server with seeded test data, and Azurite, with the Aspire dashboard |
   | .NET CLI       | `dotnet run --project src/SchoolAccount.Web.Mvc`   | Runs the MVC on its own using the `https` launch profile                                      |
   | Docker Compose | `docker compose up --build`                        | Starts the MVC in a container                                                                |

   Aspire is the simplest way to run everything. It prints a link to its dashboard, which shows each resource, its
   logs, and the traces and metrics both apps send. SQL Server and Azurite keep running after you stop it and are
   reused next time. See [ADR 0014](decisions/0014-use-aspire-to-run-the-app-and-its-dependencies.md) for how it fits
   together. Only one AppHost can run at a time, and starting a second stops the first.

   To start only the dependencies (SQL Server, the Flyway runs and Azurite), use the `dependencies-only` launch profile,
   or `aspire start -- DependenciesOnly=true`. The web app and the Collect API then wait, stopped, until you start them
   from the dashboard or with `aspire resource web start` and `aspire resource collect-api start`.

   The [Aspire CLI](https://aspire.dev) can also run the AppHost in the background and manage single resources, from
   the repository root:

   ```bash
   aspire start                        # start the AppHost in the background
   aspire describe                     # list resources with their state and addresses
   aspire resource collect-api restart # start, stop or restart one resource
   aspire logs ledger-migrations       # show one resource's logs
   aspire stop                         # stop the AppHost
   ```

   In Rider or Visual Studio you can use the equivalent `SchoolAccount.AppHost`, `https` or `docker-compose` run
   configurations from the toolbar.

4. If you're not using Aspire, launch the Collect API yourself.

5. Once running, the presentation is available at `https://127.0.0.1:7041`. Use that address rather than
   `localhost`, as it's the only local address DfE Sign-in sends users back to.

6. Debugging guidance:
   - Set breakpoints in your C# files under `src/` and start any of the run configurations with debugging enabled.

### Feedback Component

To ensure the feedback component is functional locally, there are tools that can be used to see this journey.

When you run the app through Aspire, Azurite is started for you with the `SchoolAccountFeedback` table already created,
and the app is given its connection string. Find Azurite's table port on the `storage` resource in the Aspire
dashboard, and skip to step 3. Otherwise:

1. Install prerequisites:
    - [Azure Storage Explorer](https://azure.microsoft.com/en-us/products/storage/storage-explorer)
    - Pull [SchoolAccount-LocalDevTools repository](https://github.com/DFE-Digital/SchoolAccount-LocalDevTools)

2. Go to the root of the LocalDevTools repository and run this command to start Azurite and seed an initial table:
```
docker compose up
```

3. Open Azure Storage Explorer and connect to the Azurite instance running on `http://127.0.0.1:10002/devstoreaccount1/`

4. To set your own `TableStorageConnectionString` use the .NET user secrets

5. Use the feedback component and check Azure Storage Explorer to see your new data

## Configuration

The project requires the following app configuration values to be overridden, ideally using [User Secrets](https://docs.microsoft.com/en-us/aspnet/core/security/app-secrets?view=aspnetcore-6.0&tabs=windows):
```json
{
  "OpenIDConnectSettings": {
    "ClientSecret": "<DSI-CLIENT-SECRET>"
  },
  "AcademiesApiClient": {
    "ApiKey": "<ACADEMIES-API-KEY>"
  }
}
```

The development values are in the team's Azure Key Vault. If you don't have access, ask a team member.

To set them with the .NET CLI, run these from the repository root:

```bash
dotnet user-secrets set "OpenIDConnectSettings:ClientSecret" "<DSI-CLIENT-SECRET>" --project src/SchoolAccount.Web.Mvc
dotnet user-secrets set "AcademiesApiClient:ApiKey" "<ACADEMIES-API-KEY>" --project src/SchoolAccount.Web.Mvc
```

To check what's set:

```bash
dotnet user-secrets list --project src/SchoolAccount.Web.Mvc
```

### Client-side Analytics

Client-side analytics uses the Application Insights JavaScript SDK and Click Analytics extension to capture
page views and user interactions.

To enable client-side analytics locally, configure the following values:

```json
{
  "ClientAnalytics": {
    "Enabled": true
  },
  "APPLICATIONINSIGHTS_CONNECTION_STRING": "<APPLICATION-INSIGHTS-CONNECTION-STRING>"
}
```

The development connection string is available in the team's Azure Key Vault under
`app-insights-connection-string`. If you don't have access, ask a team member.

To configure these values using .NET User Secrets, run the following commands from the repository root:

```bash
dotnet user-secrets set "APPLICATIONINSIGHTS_CONNECTION_STRING" "<APPLICATION-INSIGHTS-CONNECTION-STRING>" --project src/SchoolAccount.Web.Mvc
dotnet user-secrets set "ClientAnalytics:Enabled" "true" --project src/SchoolAccount.Web.Mvc
```

Client-side analytics is disabled by default and must be explicitly enabled. Individual pages must also
opt in to analytics tracking.

If `ClientAnalytics:Enabled` is configured in `launchSettings.json`, ensure the selected launch profile
does not override the User Secrets value with `false`. Environment variables take precedence over User Secrets.

When disabled, the Application Insights JavaScript SDK and Click Analytics extension are not loaded.
The JavaScript SDK does not require a separate client secret.

# Build and Test

Use the .NET CLI to build or test the solution.

- To build locally:

  ```bash
  dotnet build
  ```

- To run all tests:

  ```bash
  dotnet test
  ```

  This includes the Playwright E2E tests, which start the Aspire AppHost themselves and stop it when they finish. They
  need Docker running, the Collect API and the ledger database cloned next to this repository, port 7041 free, and a
  DfE Sign-in test account in user secrets. CI builds them but doesn't run them. See the [E2E tests README](tests/SchoolAccount.E2ETests/README.md).

Architecture tests under `tests/SchoolAccount.ArchitectureTests` enforce the clean architecture dependency rules between layers.

### Formatting

Code is formatted with [CSharpier](https://csharpier.com/), installed as a local dotnet tool and enforced by the
"Check formatting" step in the [build workflow](.github/workflows/build.yml). To format the solution locally:

```bash
dotnet csharpier format .
```

A pre-commit hook, managed by [Husky.NET](https://alirezanet.github.io/Husky.Net/) and configured in
[.husky/task-runner.json](.husky/task-runner.json), formats staged C# files automatically before each commit;
[init.sh](init.sh) installs it and restores the tools on a fresh clone. To format on save, install the
[Rider plugin](https://plugins.jetbrains.com/plugin/18243-csharpier) or the
[VS Code extension](https://marketplace.visualstudio.com/items?itemName=csharpier.csharpier-vscode); the
[editors documentation](https://csharpier.com/docs/Editors) covers setup for these and other IDEs. See
[Format code with CSharpier](decisions/0005-format-code-with-csharpier.md) for the reasoning.

### Code Analysis

The build runs with the full set of .NET/Roslyn analyzers (`AnalysisLevel=latest`, `AnalysisMode=All`) plus
[SonarAnalyzer.CSharp](https://www.sonarsource.com/products/sonarlint/), configured in
[Directory.Build.props](Directory.Build.props). `TreatWarningsAsErrors` means any violation fails `dotnet build`,
locally and in the [build workflow](.github/workflows/build.yml), rather than being left as a warning. Rules that
don't fit this codebase are suppressed by ID in [.editorconfig](.editorconfig). See
[Coding Standards](docs/coding-standards.md) and
[Enforce code quality with Roslyn analysers](decisions/0006-enforce-code-quality-with-roslyn-analysers.md) for the
conventions and the reasoning.

### Code Coverage

The [build workflow](.github/workflows/build.yml) collects code coverage on every run, posts a summary to the pull
request, and fails the build if line coverage drops below the minimum threshold. The threshold is defined by the
`MIN_LINE_COVERAGE` variable at the top of [build.yml](.github/workflows/build.yml). Which files are included is
controlled by [coverage.config](coverage.config).

To generate the same report locally, run [coverage.sh](coverage.sh) from the repository root:

```bash
./coverage.sh
```

To ensure that the same report is generated locally, ensure you have the latest version of dotnet installed.

The script runs all tests with coverage enabled, merges the per-project results with ReportGenerator, and writes an
HTML report to `TestResults/CoverageReport/index.html`. Pass `--open` to open the report in your browser when it
finishes:

```bash
./coverage.sh --open
```

## Architecture

The solution follows a clean architecture pattern with vertical slice features:

| Project                        | Purpose                                                        |
|--------------------------------|----------------------------------------------------------------|
| `SchoolAccount.Web.Mvc`        | ASP.NET Core Web MVC - controllers, middleware, error handling |
| `SchoolAccount.Application`    | CQRS handlers and feature logic, organised by feature folder   |
| `SchoolAccount.Domain`         | Domain entities and business rules                             |
| `SchoolAccount.Infrastructure` | External concerns - time, data access, integrations            |
| `SchoolAccount.SharedKernel`   | Shared primitives - `Result<T>`, `Error`, `ValidationError`    |

## Logging

Logs are written through Serilog, which writes to the console and forwards each event to
OpenTelemetry so logs line up with their traces. Where telemetry (logs, traces and metrics) goes is
set by `Telemetry:Destination`:

| Environment       | Destination    | Where it goes                     |
|-------------------|----------------|-----------------------------------|
| Deployed          | `AzureMonitor` | Application Insights              |
| Development       | `Otlp`         | The Aspire dashboard, or Rider's OpenTelemetry tool window |
| Integration tests | `None`         | Nowhere                           |

Application Insights is reached using `APPLICATIONINSIGHTS_CONNECTION_STRING`, and OTLP using
`OTEL_EXPORTER_OTLP_ENDPOINT`, which Aspire and Rider set. A deployed app fails at startup if its
connection string is missing. In development, running without an OTLP endpoint, for example
outside Aspire or Rider, just leaves telemetry off.

Serilog's request logging is off, because Application Insights already records each request.

See [ADR 0012](decisions/0012-use-azure-monitor-opentelemetry-distro.md) for the reasoning.

## Published Docker Image

The Web project is published to the [GitHub Container Registry](https://github.com/DFE-Digital/SchoolAccount-Web/pkgs/container/schoolaccount-web)
as a Docker image that can be pulled down and run.
The image is created on every push to the `main` branch and tagged with the current commit SHA, the latest tag and
its version (see [Deployments](#deployments)).

To verify the image locally, you can run:
```
docker run --platform linux/amd64 --name web -e OpenIDConnectSettings__ClientId=SA_TEST_CLIENT -e OpenIDConnectSettings__Authority=https://localhost:7041 -e ASPNETCORE_ENVIRONMENT=development -p 5100:8080 -d --pull=always ghcr.io/dfe-digital/schoolaccount-web:latest
```

You can then test the Web project by visiting http://localhost:5100.

To stop and delete the container, you can run:
```
docker stop web
docker rm web
```

## Deployments

### Versions

Every push to `main` gets a version, `vYYYY.MM.DD.N`, where `N` counts up through the day (UTC), for example
`v2026.11.18.2`. The version is a git tag and an image tag, and it appears in the Container Apps revision name.

### How a version is deployed

The build starts the **Web Deploy** workflow for dev from the new version tag. Each successful deploy starts the next:
dev, then preprod, then prod. Preprod and prod wait for approval from `school-account-maintainers`. Each environment is
its own run, so a failed deploy can be re-run on its own.

### What's deployed where

- **GitHub:** the [Environments page](https://github.com/DFE-Digital/SchoolAccount-Web/deployments) shows the version
  in each environment.
- **Prod:** [Releases](https://github.com/DFE-Digital/SchoolAccount-Web/releases) lists every version that has reached
  prod, with the PRs since the previous release. Redeploys and rollbacks don't create a release.
- **Azure:** the active revision's name includes the version.

### Redeploy or roll back

1. Go to **Actions → Web Deploy → Run workflow**.
2. In **Use workflow from**, pick the version tag under **Tags**.
3. Pick the environment, leave **promote** unticked, and run it.

To roll back, pick an older version. After fixing App Configuration or another setting, redeploy the same version:
settings are read at startup, and every deploy creates a new revision, so the app restarts with the new values.

Only commits on `main` can be deployed.

### Reading a revision name

```
schoolaccount-web-app--v2026-11-18-1-r283-1
\___________________/  \___________/ \__/ |
       app name           version    run   attempt
```

The version's dots become dashes. The run is the Web Deploy run number (its `#283` in Actions), and the attempt goes up
when a run is re-run. Azure limits the whole name to 54 characters, which is why it's the run number and not the longer
run ID.

## Dependency Updates

[Dependabot](.github/dependabot.yml) checks NuGet packages and GitHub Actions weekly, and groups updates to keep the
number of pull requests down. A NuGet package goes in the first group it matches:

| Group              | What's in it                                                                         | Update types |
|--------------------|--------------------------------------------------------------------------------------|--------------|
| `test-tooling`     | Test libraries                                                                       | All          |
| `dotnet`           | Packages released with each version of .NET, such as `Microsoft.AspNetCore.*`        | All          |
| `azure`            | Azure SDK packages, which all build on `Azure.Core`                                  | All          |
| `serilog`          | Serilog and its sinks                                                                | All          |
| `fluentvalidation` | FluentValidation and its DI extensions                                               | All          |
| `opentelemetry`    | OpenTelemetry exporters and instrumentation                                          | All          |
| `minor-and-patch`  | Every other package, except `SonarAnalyzer.CSharp`                                   | Minor, patch |
| _(no group)_       | Major updates to other packages, and every `SonarAnalyzer.CSharp` update             | One PR each  |

`SonarAnalyzer.CSharp` gets its own pull requests because a new release can add rules that fail the build, which would
hold up every other update in a group. GitHub Actions minor and patch updates arrive together in one pull request.

[Directory.Packages.props](Directory.Packages.props) has one labelled `ItemGroup` per group, so the grouping is visible
where versions are set. When you add a package:

1. Add its version to the `ItemGroup` for its group, or to `other` if none fits.
2. If it went into a named group, check that a pattern in that group in [dependabot.yml](.github/dependabot.yml)
   matches its name, and add one if not. Packages in `other` need no change, because `minor-and-patch` covers them.

Use the exact package name for a single package (for example `"Shouldly"`), or end it with `*` to match a family of
packages (for example `"Microsoft.Testing.*"`).

## Contributing

1. Branch from `main` using the convention `task/<short-description>` or `feature/<short-description>`.
2. Open a [pull request](https://github.com/DFE-Digital/SchoolAccount-Web/pulls) against `main`.
3. The [build workflow](.github/workflows/build.yml) must pass before merging.

# Third-Party Libraries

Some components within the solution are third-party libraries, which **cannot** be managed via NuGet packages. These 
will be self-managed; listed below and are located within the solution under a `lib` folder.

| Name                    | Version / Date Added | Source |
|--------------------------|------------------------|--------|
| Step By Step Navigation | Thu 3rd Sep 2026        | https://github.com/alphagov/govuk-prototype-kit-step-by-step |

_Support for npm packages may be added in the future._
