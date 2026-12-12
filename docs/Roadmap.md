# Milestone history

Each feature branch was created from the preceding milestone on main. The repository retains each milestone branch for review.

| Milestone | Delivered capability | Verification |
| --- | --- | --- |
| M1 · Foundation | .NET solution, synthetic commerce schema, Compose, public health API and dashboard | [Foundation acceptance report](M1-Report.md) |
| M2 · Semantic catalog | Metadata discovery, composite keys, definitions, approvals and immutable history | Disposable SQL Server test adds, alters and removes a column, checks historical reviews and concurrent synchronization. [Catalog guide](SemanticLayer.md) |
| M3 · MCP tools | Typed schema, context, SQL validation and authorized reporting over stdio | External protocol client invokes real reporting and relationship tools. [Tool contracts](McpTools.md) |
| M4 · Agent harness | Provider-neutral runtime, budgets, cancellation, retry, policy checks and approval hook | Local mock exercises the real MCP path. The Bedrock adapter is covered by an SDK contract double. [Provider verification](AgentHarness.md) |
| M5 · Retrieval | Incremental indexing, Qdrant tenant collections, active manifests and source attribution | Real vector-store tests cover edits, removals and tenant separation. [Retrieval guide](Retrieval.md) |
| M6 · Playground | Interactive agent sessions, catalog, relationships, tool schemas, execution traces, provider settings and change history | Browser-run seeded question and linked trace, plus six workspace route checks. [Workspace guide](Playground.md) |
| M7 · Security and release | SQL row filtering and masking, browser origin checks, agent evaluations and repeatable latency measurements | [Security model](Security.md) · [Release verification](Release.md) |

Live Bedrock verification requires a configured account, model and region. Enterprise identity, durable conversations and operational audit retention remain future work.
