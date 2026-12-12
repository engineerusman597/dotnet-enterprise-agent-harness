# Local development

## Start the Compose stack

Use a Linux x86-64 Docker engine with Compose v2 or newer, enough memory for SQL Server and the application builds, and PowerShell 7.2+. Native development and MCP also require the .NET 10 SDK selected by `global.json`. The database container runs SQL Server Developer edition for development and tests. [Microsoft container prerequisites](https://learn.microsoft.com/en-us/sql/linux/quickstart-install-connect-docker)

Run these commands in the repository root.

```powershell
./scripts/New-LocalEnvironment.ps1
docker compose config --quiet
docker compose up -d --build --wait
docker compose ps -a
```

Run the generator once per checkout. It creates two independent random credentials in Git-ignored `.env` and refuses to replace an existing file. Keep that file while reusing a volume. Use `.env.example` to see the variables. For manual setup use distinct long random passwords, using the generator's letters, digits and hyphen format. The SQL image reads its administrator password on first initialization. Changing the environment file alone does not rotate an existing database login.

| Setting | Purpose | Default location |
| --- | --- | --- |
| `SQL_PORT` | SQL Server TCP, host only | `127.0.0.1,14333` |
| `API_PORT` | Public system info, health, development OpenAPI | `http://127.0.0.1:5180` |
| `WEB_PORT` | Blazor dashboard | `http://127.0.0.1:5181` |
| `MSSQL_SA_PASSWORD` | Database bootstrap credential | Local SQL and initializer only |
| `HARNESS_PROBE_PASSWORD` | Login granted SELECT on the version marker | Initializer and API |
| `SourceDatabase__ConnectionString` | API source connection, must specify server and database | Supplied by Compose |
| `Api__BaseUrl` | Absolute HTTP(S) API origin used by the web server | `http://api:8080` in Compose |

A successful startup leaves `db-init` exited with code 0. SQL, API and web have ongoing health checks. If a host port is busy, edit its port variable in `.env` and rerun Compose. Internal service names and ports stay consistent. Use `docker compose logs db-init` for SQL setup errors. Use `docker compose config --quiet` for validation because the expanded configuration contains credentials.

## Exercise the running system

1. Open the [dashboard](http://127.0.0.1:5181/) and verify both checks. Refresh to see a new UTC observation.
2. Open [liveness](http://127.0.0.1:5180/health/live), [readiness](http://127.0.0.1:5180/health/ready) and [system info](http://127.0.0.1:5180/api/v1/system/info). Development also serves [OpenAPI](http://127.0.0.1:5180/openapi/v1.json).
3. Validate the sample with the command below. It uses the initializer's local credentials and prints fixture validation results.
4. For a dependency-outage demo on this local stack, run `docker compose stop sql` and refresh the dashboard. Liveness stays healthy and readiness returns HTTP 503. Run `docker compose start sql`, wait for SQL health and refresh again.

```powershell
docker compose run --rm --no-deps --entrypoint /opt/mssql-tools18/bin/sqlcmd db-init -b -C -S sql -U sa -i /database/scripts/validate.sql
```

## Reinitialize, stop or reset

- `docker compose run --rm db-init` reapplies the version gate and checks the probe login. The initializer skips installed schema and seed versions. A failed DDL/seed transaction can be retried.
- `docker compose down` stops the stack and keeps the named database volume. Start again with `docker compose up -d --wait`.
- **Disposable fixture reset** removes all changes in this project's local volume. Only when that is the intended result, run `docker compose down --volumes` followed by `docker compose up -d --build --wait`. Routine startup and CI test execution do not reset a developer volume.

## Native .NET development

On Windows with a dedicated local SQL Server LocalDB instance, provision the same source scripts from the `database` working directory. The API Development profile uses Windows integrated authentication for that local catalog. Compose is the tested least-privilege demonstration path.

```powershell
Push-Location database
sqlcmd -b -S '(localdb)\MSSQLLocalDB' -E -i scripts/provision.sql
Pop-Location
dotnet run --project src/AgentHarness.Api --launch-profile http
# In a second terminal
dotnet run --project src/AgentHarness.Web --launch-profile http
```

For another SQL instance, configure `SourceDatabase__ConnectionString` through the launching process. The web host accepts `Api__BaseUrl`. Production requires explicit settings. Use a dedicated least-privilege identity and trusted certificates outside the local fixture.

## Tests and MCP

```powershell
dotnet restore AgentHarness.slnx
dotnet build AgentHarness.slnx -c Release --no-restore
dotnet test --project tests/AgentHarness.UnitTests/AgentHarness.UnitTests.csproj -c Release --no-build
dotnet test --project tests/AgentHarness.IntegrationTests/AgentHarness.IntegrationTests.csproj -c Release --no-build
./scripts/Test-McpHost.ps1
```

The second test project copies the authoritative SQL into a disposable Testcontainers instance on a random port. It verifies provisioning twice, foreign key rejection, business metrics, probe permissions and API readiness. Run both projects together with `dotnet test --solution AgentHarness.slnx -c Release --no-build`. See the [Testcontainers SQL Server module](https://dotnet.testcontainers.org/modules/mssql/) and [xUnit native test runner setup](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform).

To connect an external stdio client, set its executable to `dotnet` and its sole argument to the **absolute path** of `src/AgentHarness.McpServer/bin/Release/net10.0/AgentHarness.McpServer.dll`. Clients can initialize, list tools and invoke `host_info` with `{}`. Protocol frames use stdout and logs use stderr. The smoke script exercises all three operations with bounded response waits.
