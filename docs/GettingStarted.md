# Local development

Use Docker Compose v2 with a Linux x86-64 engine and PowerShell 7.2+. For native builds and the external MCP smoke client, install the .NET 10 SDK selected by `global.json`. The sample uses SQL Server Developer edition. [SQL container prerequisites](https://learn.microsoft.com/en-us/sql/linux/quickstart-install-connect-docker)

## Start the stack

Run from the repository root. The environment generator creates independent random credentials and appends any missing keys when upgrading. Retain the ignored `.env` alongside your existing volumes. Rotating a login on an existing SQL instance requires a separate database operation.

```powershell
./scripts/New-LocalEnvironment.ps1
docker compose config --quiet
docker compose up -d --build --wait --wait-timeout 240
docker compose exec -T catalog dotnet AgentHarness.Catalog.dll sync
docker compose exec -T catalog dotnet AgentHarness.Catalog.dll index
docker compose ps -a
```

SQL, Qdrant, catalog, API and web run continuously. The database initializer exits successfully after provisioning. The worker repeats discovery and indexing every 30 seconds. The two CLI calls make the initial dataset available immediately. View startup failures with `docker compose logs db-init`. The fully expanded Compose configuration contains secrets, so use the quiet validation command above.

| Configuration in the local environment | Purpose |
| --- | --- |
| `WEB_PORT`, `API_PORT`, `SQL_PORT` | Host loopback ports, defaulting to 5181, 5180 and 14333 |
| `MSSQL_SA_PASSWORD`, `HARNESS_PROBE_PASSWORD` | Fixture bootstrap and separate API health login |
| `HARNESS_CATALOG_PASSWORD` | Source schema discovery and metadata publication |
| `HARNESS_TENANT1_PASSWORD`, `HARNESS_TENANT2_PASSWORD` | SQL reporting identities |
| `HARNESS_TENANT1_TOKEN`, `HARNESS_TENANT2_TOKEN` | Independent bearer credentials for agent routes. The Blazor server uses tenant 1. |
| `HARNESS_VECTOR_TOKEN`, `HARNESS_VECTOR_READ_TOKEN` | Worker and query service access to Qdrant on the internal Docker network |
| `AGENT_PROVIDER`, `AWS_REGION`, `BEDROCK_MODEL_ID` | Default Mock provider or optional Bedrock deployment settings |

Compose builds the API's SQL connection strings and sets the web host's `Api__BaseUrl` and `Api__Token`. Keep generated values local. The example environment documents the keys. [Environment template](../.env.example) · [Bedrock configuration](AgentHarness.md)

## Try the workspace

Open the [playground](http://127.0.0.1:5181/playground). The [dashboard](http://127.0.0.1:5181/) shows live HTTP probes. Use the [development OpenAPI document](http://127.0.0.1:5180/openapi/v1.json) to inspect the API. The [release guide](Release.md) includes reproducible reporting, retrieval and policy scenarios.

```powershell
dotnet restore AgentHarness.slnx
dotnet build AgentHarness.slnx -c Release --no-restore
dotnet test --solution AgentHarness.slnx -c Release --no-build
./scripts/Test-McpHost.ps1
./scripts/Test-McpHost.ps1 -Commerce
./scripts/Test-AgentRun.ps1
./scripts/Test-Knowledge.ps1
./scripts/Test-Workspace.ps1
```

The unit and evaluation projects can be run individually with `dotnet test --project <project.csproj>`. The integration project provisions disposable SQL Server and Qdrant instances on random ports. The Compose checks use the local demo environment. For external MCP clients, use the Release host assembly and pass the reporting login through private process configuration. [MCP tools](McpTools.md)

## Preserve data during local upgrades

Run `docker compose down` to stop the demo and retain both named volumes. Restart with the original environment file. `docker compose run --rm db-init` reapplies the fixture version gate and provisions missing security objects. Schema and seeds are skipped for an installed fixture. Metadata versions and approvals persist in SQL. API restarts clear in-memory run history.

To exercise a local outage, stop the demo's SQL service and refresh the dashboard. The process remains live, readiness returns 503 and the dashboard shows **Degraded**. Restore the stack with `docker compose up -d --wait --wait-timeout 180`. To validate the reference fixture after recovery, run the following read-only checks.

```powershell
docker compose run --rm --no-deps --entrypoint /opt/mssql-tools18/bin/sqlcmd db-init -b -C -S sql -U sa -i /database/scripts/validate.sql
```

## Native host development

The API Development profile supports a Windows LocalDB instance for foundation health checks. Run `scripts/provision.sql` from the `database` directory against a dedicated LocalDB and launch the API with `dotnet run --project src/AgentHarness.Api --launch-profile http`. For the full multi-tenant demo, Compose wires the authenticated reporting processes, metadata worker, vector index and web workspace together.
