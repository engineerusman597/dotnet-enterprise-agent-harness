# Architecture

Four .NET 10 hosts share a synthetic SQL Server source and a Qdrant instance. The Blazor server calls the HTTP API with its local operator credential. The API authenticates a run, selects a tenant-specific database principal and starts a stdio MCP process. A bounded runtime exchanges typed tool calls and results with the active model. The catalog worker independently observes schema changes and publishes knowledge documents.

| Component | Responsibility |
| --- | --- |
| Web | Interactive playground and catalog explorer, server-rendered traces, tools, settings and health views. Holds one tenant API token. |
| Api | Authenticates bearer tokens, resolves tenant identity, opens tool sessions and exposes tenant-scoped run history. Liveness checks the process. Readiness queries the commerce version marker. |
| Runtime | Provider and tool contracts, deterministic model, bounded control loop, approval hook, cancellation and observable events. |
| McpServer | Official C# MCP SDK host. Publishes typed read-only operations over stdio and writes diagnostics to stderr. |
| Catalog | Background worker and CLI for SQL discovery, metadata review, Markdown ingestion and schema-driven reindexing. |
| Semantic | Provider-independent schema, ordered relationships, definitions and change detection. |
| Infrastructure | SQL discovery and persistence, ScriptDom validation, fixed parameterized reports, vector indexing and search. |
| Application and Domain | Shared system information and inner project boundaries. Architecture tests verify inward references. |

## Data ownership

`HarnessCommerce` contains business rows, projections, report principals and the synthetic fixture marker. `HarnessMetadata` stores append-only catalog snapshots including review provenance and change lists. Qdrant stores tenant collections with an active-source manifest. The catalog indexes descriptions and curated documents. Transactional rows are read on demand through reporting views. Named volumes retain SQL and vector state across service restarts.

API memory holds the 100 most recent runs per tenant. Each run records its model provider, reported tokens, timing, policy decisions and tool outcomes. Tool arguments in traces are represented by their names. The browser renders answer content as text. Starting a new API process clears in-memory conversations.

## Failure boundaries

A source outage makes the readiness endpoint return HTTP 503. Liveness continues to serve the process check. Catalog and vector operations have their own failure paths, so SQL readiness alone cannot establish retrieval health. The worker retries on its next poll. An MCP or provider failure ends a run with a bounded status and preserves the events collected by the runtime. The approval hook stops dispatch when a policy requests operator approval.

## Decisions

- [Custom execution runtime](adr/0001-runtime.md)
- [Provider independence](adr/0002-providers.md)
- [SQL Server as the initial source](adr/0003-sql-server.md)
- [Source and metadata ownership](adr/0004-data-ownership.md)
- [Semantic catalog, retrieval and live tools](adr/0005-context-and-tools.md)
