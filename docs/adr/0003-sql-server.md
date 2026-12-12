# ADR 0003 · Start with SQL Server

**Status** Implemented in M1.

**Context** Composite keys, computed columns, hierarchical categories and reporting views give the semantic layer meaningful structures to discover. Native SQL Server behavior matters when verifying these features.

**Decision** Use a digest-pinned SQL Server 2022 Developer image for Compose and Testcontainers. Maintain the externally managed commerce fixture in versioned SQL scripts. Use SqlClient for the API readiness probe.

**Consequence** The same native SQL exercises both local and CI paths. Integration tests need a compatible Linux x86-64 Docker engine. A new source adapter will require independent metadata mapping and compatibility tests.
