# Architecture

M1 has three independently runnable hosts. The API owns its HTTP contract, the web project consumes the API over HTTP, and the MCP executable uses stdio. The sample database models an enterprise source administered outside the harness.

| Project | Direct project dependencies | Responsibility in M1 |
| --- | --- | --- |
| Domain | None | Reserved for provider-independent domain types |
| Application | Domain | Public system information contract |
| Infrastructure | Application | SQL options, validation, connectivity probe and service registration |
| Runtime, Semantic | Application | Compiling project boundaries reserved for M4 and M2 respectively |
| Api | Infrastructure | Composition root, JSON logs, health endpoints, OpenAPI and error responses |
| Web | None | Server-rendered dashboard with a typed HTTP client |
| McpServer | None | Local stdio protocol host with one read-only identity tool |
| UnitTests, IntegrationTests | Api | Fast host and dependency tests, plus a disposable real source database |
| EvaluationTests | None | Reserved project for future agent evaluations |

A health request runs a bounded query against `dbo.SampleVersion`. Liveness excludes dependency checks. The API validates its configuration at startup and uses Problem Details with a trace ID on errors. The dashboard obtains status only from the health endpoints. Unknown or unreachable endpoints have their own display state.

## Planned execution path

```mermaid
flowchart LR
    UI[Playground] --> API[API]
    API --> H[Agent runtime]
    H --> P[Provider adapter]
    P --> Model[Bedrock or deterministic mock]
    H --> C[Context assembly]
    C --> S[Versioned semantic catalog]
    C --> R[Tenant-filtered RAG]
    H --> Policy[Policy and budgets]
    Policy --> Tools[Typed tool executor]
    Tools --> MCP[Authorized MCP tools]
    MCP --> DB[(Enterprise source)]
    H --> Audit[Execution events]
```

The diagram describes M2–M7. M1 deliberately contains no model loop, SQL generator, vector index or public MCP transport. Domain and reserved libraries carry no SDK-specific interfaces. SQL scripts are authoritative for the sample source. Future harness-owned metadata can adopt a separate migration lifecycle.

## Dependency choices

.NET 10 hosts use the framework's logging, health checks, options and HTTP clients. The official MCP SDK runs independently of the web API. Package versions are centralized and stable. ASP.NET Core packages follow the 10.0 servicing line. SqlClient provides the single SQL readiness query. A central transitive pin supplies the patched Microsoft.Bcl.Cryptography dependency. EF Core, Dapper, AWS, Qdrant, Serilog, Polly and OpenTelemetry integrations can be introduced when an executing feature uses them. The test runner is Microsoft.Testing.Platform.

[Official MCP C# SDK](https://csharp.sdk.modelcontextprotocol.io/) · [ASP.NET Core OpenAPI package](https://www.nuget.org/packages/Microsoft.AspNetCore.OpenApi/10.0.16) · [SqlClient package](https://www.nuget.org/packages/Microsoft.Data.SqlClient/8.0.0) · [Cryptography servicing advisory](https://github.com/advisories/GHSA-jhxf-6qff-p2jg)

## Decision records

- [Custom execution runtime](adr/0001-runtime.md)
- [Provider independence](adr/0002-providers.md)
- [Initial source database](adr/0003-sql-server.md)
- [Source and metadata ownership](adr/0004-data-ownership.md)
- [Semantic catalog, RAG and live tools](adr/0005-context-and-tools.md)
