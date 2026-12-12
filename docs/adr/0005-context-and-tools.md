# ADR 0005 · Give catalog, retrieval and tools distinct responsibilities

**Status** Accepted for M2–M5.

**Context** Approved definitions, retrieved passages and current business facts have different authority, freshness and confidentiality requirements.

**Decision** The semantic catalog will record structure, business meaning, provenance and review state. RAG will select relevant documents under tenant and source filters. Authorized MCP tools will obtain live facts with separately enforced access and resource limits.

**Consequence** An answer can cite the approved definition, the retrieved policy document and the tool result independently. Index updates can follow source changes without copying transactional customer records into a vector store.
