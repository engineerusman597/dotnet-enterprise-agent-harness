# Security boundaries

M1 is intended for local development with synthetic data. The web, API and SQL ports bind to IPv4 loopback. The MCP host is a separately launched stdio process. The API exposes version information and health probes. Its SQL text is fixed in code and accepts no user-supplied query fragments.

| Identity or boundary | Current access |
| --- | --- |
| SQL bootstrap | SQL Server and the one-shot initializer receive the local administrator credential. Only the initializer creates the fixture and probe account. |
| API | `harness_probe` can connect to the demo database and read `dbo.SampleVersion`. Integration tests verify permission denial on customer emails. |
| Dashboard | Server-side HTTP requests to the configured API. The web container receives no SQL credential. |
| MCP client | May call the local `host_info` tool. The host receives no database configuration from Compose. |
| Database relationships | Composite keys prevent cross-tenant references. A privileged SQL user can read multiple tenants. |

Generate a local `.env` once. The example in Git contains blank password values. Docker operators can inspect container environments, so treat access to the Docker engine as privileged. Local TLS settings trust the development server certificate. Public hosting would require verified certificates, authentication, authorization and managed secrets.

The API returns generic dependency errors and a trace identifier. Keep SQL connection strings, prompts, retrieved sensitive content and credentials out of logs. The version endpoint intentionally returns only the product name, API version and milestone. MCP server diagnostics go to stderr.

## Gates before live queries

The M3–M7 design calls for trusted tenant context, permission-scoped tool discovery and execution, a least-privilege query identity, database-enforced row restrictions, column restrictions, resource budgets, cancellation and audit events. SQL AST validation can constrain query shape. Enforce permissions and tenant isolation at the database as well. Classify email and free-text fields before indexing business metadata. User-supplied text and retrieved documents carry no tool authorization.

No AWS account, model credential or live enterprise system is required to reproduce M1. [Local configuration](GettingStarted.md)
