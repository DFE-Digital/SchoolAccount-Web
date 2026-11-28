# Running Locally with Aspire

## Overview

The Aspire AppHost in `src/SchoolAccount.AppHost` starts the web app and everything it needs with one command. It
also starts a dashboard where you can see each part, its logs, and the traces and metrics the apps send.

See [Use Aspire to run the app and its dependencies](../decisions/0014-use-aspire-to-run-the-app-and-its-dependencies.md)
for why we use it.

## What it starts

| Resource            | What it is                                                                             | Address                     |
|---------------------|----------------------------------------------------------------------------------------|-----------------------------|
| `web`               | The School Account web app                                                             | `https://127.0.0.1:7041`    |
| `collect-api`       | The Collect API, from your clone of SchoolAccount-CollectAPI                           | A free port                 |
| `sql`               | SQL Server with `CollectStateLedger` built and seeded, from your ledger database clone | `localhost,10301` (usually) |
| `collect-portal`    | The `COLLECTPortal` database                                                           | On `sql`                    |
| `portal-migrations` | Flyway, building and seeding `COLLECTPortal`, then exiting                             |                             |
| `storage`, `tables` | Azurite, the Azure Storage emulator, for the feedback table                            | Free ports                  |

The web app and the Collect API are given each other's addresses and their connection strings, so you don't need to
set any of them yourself.

## Before you start

You need:

- the [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), running
- [SchoolAccount-CollectAPI](https://github.com/DFE-Digital/SchoolAccount-CollectAPI) cloned next to this repository,
  as `SchoolAccount-CollectAPI`
- [SchoolAccount-CollectStateLedgerDatabase](https://github.com/DFE-Digital/SchoolAccount-CollectStateLedgerDatabase)
  cloned next to this repository, as `SchoolAccount-CollectStateLedgerDatabase`
- the web app's user secrets for DfE Sign-in, as described in the [README](../README.md#configuration)

The [Aspire CLI](https://aspire.dev/get-started/install-cli/) is optional, but it makes running in the background and
managing single resources easier. Install it with `dotnet tool install -g Aspire.Cli`, which works on macOS and
Windows, and check it's installed with `aspire --version`.

## Starting it

Pick one. Run them from the repository root.

| How                    | Command                                            | Notes                                                    |
|------------------------|----------------------------------------------------|----------------------------------------------------------|
| .NET CLI               | `dotnet run --project src/SchoolAccount.AppHost`   | Runs in the terminal until you press Ctrl+C              |
| Aspire CLI             | `aspire run`                                       | The same, through the Aspire CLI                         |
| Aspire CLI, background | `aspire start`                                     | Gives you your terminal back. Stop it with `aspire stop` |
| Rider or Visual Studio | Run the `SchoolAccount.AppHost` configuration      | Lets you debug the web app and the Collect API directly  |

Each prints a link to the dashboard. Open it to watch everything start. The first start takes a few minutes while
Docker downloads the SQL Server, Azurite and Flyway images and builds the ledger's image. After that it takes about a
minute. `sql` shows as healthy once the ledger is built and seeded, not just when SQL Server is up.

When `web` shows as healthy, the site is at `https://127.0.0.1:7041`. Use that address rather than `localhost`, as
it's the only local address DfE Sign-in sends users back to.

Only one AppHost can run at a time. Starting a second stops the first.

## Starting only the dependencies

To start SQL Server, the `COLLECTPortal` Flyway run and Azurite, but not the web app or the Collect API, use the
`dependencies-only` launch profile:

```bash
aspire start --launch-profile dependencies-only
```

Or pass the setting yourself:

```bash
aspire start -- DependenciesOnly=true
```

The web app and the Collect API then show as not started. Start either one when you want it, from the dashboard or
with:

```bash
aspire resource collect-api start
aspire resource web start
```

## Working with a running AppHost

These Aspire CLI commands work on whichever AppHost is running:

| Command                               | What it does                                           |
|---------------------------------------|--------------------------------------------------------|
| `aspire ps`                           | Shows whether an AppHost is running                    |
| `aspire describe`                     | Lists each resource with its state, health and address |
| `aspire resource <name> start`        | Starts one resource. `stop` and `restart` work too     |
| `aspire logs <name>`                  | Shows one resource's logs                              |
| `aspire wait <name>`                  | Waits until a resource is healthy                      |
| `aspire otel`                         | Shows the traces and logs the apps have sent           |
| `aspire stop`                         | Stops the AppHost                                      |

They all need an AppHost running. If none is, they say so.

## Stopping it

Press Ctrl+C, or run `aspire stop` if you used `aspire start`. The web app, the Collect API and the Flyway run stop.

SQL Server and Azurite keep running in Docker, grouped as `schoolaccount` in Docker Desktop. The next start reuses them,
with your data, which is much quicker than starting afresh.

## The data

Both databases are built and filled with test data by Flyway every time the AppHost starts. `CollectStateLedger`'s
migrations and seed data are in the `flyway` folder of your SchoolAccount-CollectStateLedgerDatabase clone, and the
AppHost builds the image from whichever branch it's on. `COLLECTPortal`'s are in
`tests/SchoolAccount.E2ETests/Databases`. The [E2E tests README](../tests/SchoolAccount.E2ETests/README.md#databases)
describes what's in them, including the schools linked to the DfE Sign-in test accounts.

The seed skips any school that already has rows, so restarting doesn't duplicate anything. Changes you make, for
example through the site, stay until you start again from clean data.

### Starting again from clean data

Stop the AppHost, then remove the containers it keeps:

```bash
docker rm -f $(docker ps -aq --filter label=com.docker.compose.project=schoolaccount)
```

The next start creates them again and seeds them from scratch.

### Connecting to SQL Server

To look at the data in a database tool such as Rider's Database window:

- **Server:** `localhost,10301`. Check the address with `aspire describe` if it doesn't connect.
- **User:** `sa`
- **Password:** run `aspire secret get Parameters:sql-password`

Aspire generates the password the first time and keeps it, along with each resource's port, in
`~/.aspire/secrets/`, so both stay the same from one run to the next.

### Azurite

Azurite emulates Azure Storage's blob, queue and table services, so it has three endpoints. The app only uses Table
Storage, for the feedback form. The AppHost creates the `SchoolAccountFeedback` table for you.

To look at the table in [Azure Storage Explorer](https://azure.microsoft.com/en-us/products/storage/storage-explorer),
connect to Azurite using the table endpoint shown on `storage` in `aspire describe`.

## Telemetry

Both apps send their logs, traces and metrics to the dashboard. Open a resource's **Console logs** to see what it
printed, or **Traces** to follow a request from the web app into the Collect API.

## The E2E tests

The E2E tests start their own AppHost, with fresh containers, and remove it all when they finish. Stop your own
AppHost before running them, as the tests need port 7041. See the
[E2E tests README](../tests/SchoolAccount.E2ETests/README.md).

## Troubleshooting

| What you see                                                     | What to do                                                                                                     |
|------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------|
| Resources stay waiting, or fail with Docker errors               | Check Docker Desktop is running                                                                                |
| "The Collect API wasn't found at …"                              | Clone SchoolAccount-CollectAPI next to this repository                                                         |
| "The ledger database's Flyway test data wasn't found in …"       | Clone SchoolAccount-CollectStateLedgerDatabase next to this repository, on a branch that builds it with Flyway |
| `sql` exits soon after starting                                  | Open its console logs. A failed ledger migration or seed stops it                                              |
| `web` fails to start, or the site won't load                     | Something else is using port 7041. Stop the web app if you're running it                                       |
| Your AppHost stopped when you started another one                | Only one can run at a time. Start yours again afterwards                                                       |
| The E2E tests fail because port 7041 is in use                   | Stop your own AppHost first                                                                                    |
| `portal-migrations` fails with "bind source path does not exist" | Docker hasn't caught up with a folder that was just recreated. Start again                                     |
| The data looks wrong, or a migration fails on old data           | Start again from clean data, as above                                                                          |
