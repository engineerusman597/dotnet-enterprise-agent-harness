# Enterprise AI Agent Harness

**Intelligent Agents. Secure Execution. Enterprise Data.**

Enterprise databases encode meaning in keys, constraints, views and business definitions. An agent that only sees table names has too little context to interpret revenue, follow tenant boundaries or explain a result. This independent C# portfolio project builds toward a provider-independent runtime that can discover those structures, retrieve approved definitions and authorize each tool call.

**Current milestone — M6, interactive playground.** Explore live catalog records, run tenant-scoped questions, and inspect each tool and policy event in the Blazor workspace. [Playground guide](docs/Playground.md)

 Qdrant serves cited, tenant-filtered passages from business documents and the versioned schema catalog. [Retrieval and indexing](docs/Retrieval.md)

 The authenticated API runs a bounded tool loop with the deterministic provider or a configurable AWS Bedrock adapter. [Runtime and verification](docs/AgentHarness.md)

 A local stdio client can invoke eight typed catalog and reporting tools under a restricted SQL identity. [MCP setup and contracts](docs/McpTools.md)

 The catalog worker discovers real SQL Server metadata and publishes immutable versions in a separate database. Review business definitions, inspect ordered relationships, and compare recorded schema changes. [Catalog demonstration](docs/SemanticLayer.md)

## Run the demo

From the repository root, use Docker Compose with Linux x86-64 containers and PowerShell 7.2 or later. The first command generates the local `.env` once.

```powershell
./scripts/New-LocalEnvironment.ps1
docker compose config --quiet
docker compose up -d --build --wait
```

Open the [dashboard](http://127.0.0.1:5181/) and use **Refresh status** to query the API again. The two rows represent independent HTTP checks. Readiness also requires a successful database query. Inspect the [public system information](http://127.0.0.1:5180/api/v1/system/info) or the [development OpenAPI document](http://127.0.0.1:5180/openapi/v1.json). Run `docker compose down` to stop the stack and retain the sample volume.

## Running architecture

```mermaid
flowchart LR
    B[Browser] --> W[Blazor Web]
    W -->|HTTP health probes| A[ASP.NET Core API]
    A -->|Read schema version| S[(HarnessCommerce)]
    I[One-shot SQL initializer] -->|Schema, seed and probe grant| S
    C[Local MCP client] -->|stdio| M[MCP host_info]
```

| Component | M1 implementation |
| --- | --- |
| Runtime and hosts | .NET 10 LTS, ASP.NET Core minimal API, Blazor static server rendering, built-in JSON logging and Problem Details |
| Database | SQL Server 2022 Developer, Microsoft.Data.SqlClient, versioned T-SQL provisioning |
| MCP | Official C# SDK, stdio transport, local host identification |
| Delivery and validation | Docker Compose, xUnit.net v3, Microsoft.Testing.Platform, Testcontainers for SQL Server, GitHub Actions |

The database models 18 commerce entities across two fictional tenants. Composite foreign keys carry the tenant ID through the sales, payments and fulfillment graphs. Three views expose monthly category sales, cash movements and low stock. November 2026 is the fixed demonstration month. [Database model and expected metrics](docs/Database.md)

## Repository map

```text
src/          Domain, Application, Infrastructure, Runtime, Semantic, McpServer, Api, Web
tests/        UnitTests, IntegrationTests and the future EvaluationTests project
database/     Authoritative schema, seed, initializer and validation scripts
scripts/      Local environment generation, HTTP health check and MCP protocol smoke test
docs/         Architecture, setup, security boundaries, decisions and milestone reports
.github/      Build, test and Compose verification workflow
```

## Build and test

Install the .NET 10 SDK in the 10.0.4xx feature band, patch 403 or newer. The full suite starts its own disposable SQL container. The unit project runs independently of Docker.

```powershell
dotnet restore AgentHarness.slnx
dotnet build AgentHarness.slnx -c Release --no-restore
dotnet test --project tests/AgentHarness.UnitTests/AgentHarness.UnitTests.csproj -c Release --no-build
dotnet test --solution AgentHarness.slnx -c Release --no-build
./scripts/Test-McpHost.ps1
```

## Roadmap and limits

M2 delivers versioned semantic discovery. M3 delivers typed MCP tools. M4 delivers the execution runtime and Bedrock adapter. M5 adds retrieval, M6 the interactive playground, and M7 security and release validation. M1 exposes public health and version information on loopback ports. Tenant-aware relationships protect link integrity. User authentication, database row-level isolation, arbitrary-query execution, model inference and tool policy enforcement belong to later milestones.

- [Getting started and configuration](docs/GettingStarted.md)
- [Architecture and dependency boundaries](docs/Architecture.md)
- [Roadmap and milestone gates](docs/Roadmap.md)
- [Security and trust boundaries](docs/Security.md)
- [M1 verification report](docs/M1-Report.md)

Released under the [MIT license](LICENSE).
