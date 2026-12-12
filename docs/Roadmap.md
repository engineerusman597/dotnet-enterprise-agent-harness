# Development roadmap

| Milestone | Deliverable | Verification gate |
| --- | --- | --- |
| M1 · Foundation | Buildable solution, synthetic SQL source, live API/dashboard, MCP identity tool, tests, Compose and CI | Local acceptance evidence in the [M1 report](M1-Report.md) |
| M2 · Semantic catalog | Discovery, ordered relationship graph, enrichment, snapshots and change history | A source column change yields a new catalog version, preserving approval history |
| M3 · Enterprise MCP tools | Typed schema, context, validation and authorized query tools | An external MCP client discovers and invokes permitted tools under enforced limits |
| M4 · Agent harness | Provider-neutral execution, policies, budgets, cancellation, mock and Bedrock adapter | Deterministic traces and real provider verification tracked separately |
| M5 · Knowledge retrieval | Document ingestion, embeddings, Qdrant and incremental indexing | Tenant-scoped results carry source attribution |
| M6 · Playground | Interactive sessions, catalog, tools, traces and consumption | UI shows actual execution events and policy outcomes |
| M7 · Security and release | Database-enforced tenant isolation, query restrictions, evaluations, release documentation | Security, performance and repeatability checks pass on a release candidate |

M2 starts after M1 review and approval. Its first dependencies are a reproducible source fixture, a metadata-only source identity, a separately owned metadata store and a canonical snapshot format. The fixture and documented metrics establish expected inputs. The identity, store and snapshot format are M2 deliverables.

Distributed execution, additional databases and providers, durable memory, human approvals and enterprise identity are future work.
