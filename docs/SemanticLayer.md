# Semantic layer

The commerce source is the M1 discovery target. Its foreign keys, nullable columns, computed amount, unique constraints and reporting views provide concrete inputs for catalog tests. `AgentHarness.Semantic` is reserved for M2.

## M2 discovery contract

Read SQL Server catalog metadata through a dedicated metadata-reading identity. Capture schemas, tables, columns, types, nullability, keys and views. Preserve composite key column order and optionality when constructing the relationship graph. Separate source facts from inferred descriptions, aliases and metric definitions.

Persist snapshots and versioned catalog records in a harness-owned store. Compare normalized snapshots to detect added, removed or changed objects. Retain approval state and provenance for curated definitions. A changed definition or dropped column needs review before dependent approved metrics can be reused.

The first demonstration should establish a baseline, detect a deliberately added nullable column in a disposable copy of the source, and publish a new catalog version without changing application code. Discovery must leave the source schema and data intact. M1 includes neither the reader nor the metadata store. [Source model](Database.md) · [Ownership decision](adr/0004-data-ownership.md)
