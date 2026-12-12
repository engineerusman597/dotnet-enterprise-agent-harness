# Enterprise AI Agent Harness

**Intelligent Agents. Secure Execution. Enterprise Data.**

Ask how a business metric was calculated, retrieve its definition, and inspect the calls that produced the answer. This C# portfolio project connects a provider-independent agent runtime to a synthetic, two-tenant commerce database. It combines live reporting through MCP, versioned SQL schema discovery, and cited document retrieval. The runtime checks each proposed tool against the caller's permissions and execution budget.

## Run the playground

Use PowerShell 7.2+ and Docker Compose with Linux x86-64 containers. Run these commands from the repository root.

```powershell
./scripts/New-LocalEnvironment.ps1
docker compose up -d --build --wait --wait-timeout 240
docker compose exec -T catalog dotnet AgentHarness.Catalog.dll sync
docker compose exec -T catalog dotnet AgentHarness.Catalog.dll index
```

1. Open the [agent playground](http://127.0.0.1:5181/playground) and select **What was the refund rate in 2026-11?** The Northline fixture has 130.00 captured and 20.00 refunded, giving **15.38%**.
2. Open **View execution trace** to inspect the metric lookup, report execution, policy decisions, tool durations and model usage.
3. Ask **What is the returns policy?** to retrieve a passage with its source and chunk. Open **Semantic Catalog** and select **Orders** to inspect the tenant-aware customer relationship.

The default provider is explicitly labeled **Deterministic mock**. SQL Server executes the reports and Qdrant serves the passages. A configurable AWS Bedrock Converse adapter has automated SDK contract coverage. Live AWS inference requires an authorized account and model. [Provider configuration](docs/AgentHarness.md)

## How a request runs

```mermaid
flowchart LR
    W[Blazor workspace] --> A[Authenticated ASP.NET Core API]
    A --> R[Bounded agent runtime]
    R <--> P[Mock or Bedrock]
    R -->|Approved tool call| M[MCP stdio host]
    M -->|Tenant SQL login| S[(Commerce reports)]
    M --> V[(Catalog versions)]
    R -->|Tenant filter| Q[(Qdrant)]
    C[Catalog and indexing worker] -->|Discover schema| S
    C --> V
    C --> Q
    D[Curated Markdown] --> C
```

The source contains 18 business tables, overlapping identifiers between two tenants, and three reporting views. SQL Server filters tenant rows and limits the columns exposed to reporting principals. The catalog worker discovers keys, columns and changes through SQL metadata. Operators can review inferred definitions while retaining previous versions. [Database and fixture results](docs/Database.md) · [Architecture](docs/Architecture.md) · [Security boundaries](docs/Security.md)

## Build and test

Use the .NET 10 SDK selected by `global.json`. Unit and evaluation tests run independently of Docker. Integration tests start disposable SQL Server and Qdrant containers.

```powershell
dotnet restore AgentHarness.slnx
dotnet build AgentHarness.slnx -c Release --no-restore
dotnet format AgentHarness.slnx whitespace --verify-no-changes --no-restore
dotnet test --solution AgentHarness.slnx -c Release --no-build
./scripts/Test-McpHost.ps1 -Commerce
./scripts/Test-AgentRun.ps1
./scripts/Test-Knowledge.ps1
./scripts/Test-Workspace.ps1
```

The PowerShell smoke checks above use the running stack and its generated, Git-ignored configuration. Stop the stack with `docker compose down` to retain the database and vector volumes. [Setup and configuration](docs/GettingStarted.md)

## Repository guide

| Path | Contents |
| --- | --- |
| `src/` | API, Blazor web host, MCP host, catalog worker, runtime, semantic model and infrastructure adapters |
| `database/` | Authoritative SQL schema, synthetic seed, reporting grants, tenant policies and validation |
| `samples/business-knowledge/` | Shared and tenant-specific Markdown for retrieval |
| `tests/` | Unit, integration and agent evaluation projects |
| `scripts/` | Local environment generation, protocol and HTTP smoke checks, latency benchmark |
| `.github/workflows/` | GitHub Actions build, formatting, test, deployment and recovery checks |

## Milestones and operating limits

The repository implements milestones M1 through M7. The demo runs on loopback, gives the local browser one operator identity and retains recent session history in API memory. The bundled lexical embedding provider supports repeatable offline retrieval. Enterprise single sign-on, durable run auditing and production deployment require additional engineering. [Milestones](docs/Roadmap.md) · [Release verification and benchmark](docs/Release.md)

[Semantic catalog](docs/SemanticLayer.md) · [MCP tools](docs/McpTools.md) · [Retrieval](docs/Retrieval.md) · [Playground](docs/Playground.md) · [MIT license](LICENSE)
