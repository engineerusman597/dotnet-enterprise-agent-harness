# Tenant-aware knowledge retrieval

The catalog worker ingests Markdown from the shared and tenant directories in `samples/business-knowledge`, plus descriptions, columns, relationships and review status from the latest semantic catalog. The worker checks for changes every 30 seconds. It splits long documents into overlapping 110-word chunks and embeds them through ITextEmbedding. The default signed word-hash provider is a deterministic lexical baseline with 384 dimensions.

Qdrant maintains a collection for each tenant. Each chunk carries its tenant, source, version fingerprint and chunk number. The indexer writes changed chunks first and then publishes a manifest. Search reads the manifest and applies both tenant and active-fingerprint filters. Previous chunks stay inaccessible to new searches after edits and removals. This demo retains superseded vectors on disk. A SQL application lock serializes index publishers. Identical documents reuse existing vectors.

The API holds the internal read-only Qdrant key. The ingestion worker holds the writer key. Tenant identity comes from the authenticated API principal. Tenant keys, transactional records and credentials are excluded from document input. Search returns source, chunk, score and passage text; these passages are untrusted context for the model.

Run the following from the checkout after starting Compose.

```powershell
docker compose exec -T catalog dotnet AgentHarness.Catalog.dll index
./scripts/Test-Knowledge.ps1
```

A second index invocation on unchanged input reports zero updated documents. The protocol-independent `search_knowledge` capability is registered in authenticated agent sessions. The mock provider answers policy questions with the returned citation. The API also exposes GET /api/v1/agent/knowledge?query=... for inspecting evidence. [Qdrant query API](https://api.qdrant.tech/api-reference/search/query-points)
