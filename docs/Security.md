# Security boundaries

The Compose deployment is a **local synthetic demo**. The host publishes SQL, API and web on IPv4 loopback. The local web server uses one generated tenant token, so anyone with access to its browser endpoint acts as the Northline demo operator. Host filtering and same-origin checks protect the workspace's browser connection. The API independently authenticates tenant bearer tokens on agent routes.

| Boundary | Enforcement |
| --- | --- |
| Bootstrap | Only SQL Server and the one-shot initializer receive the administrator credential. The initializer applies the fixture and security objects transactionally. |
| Health | The API uses a separate SQL login with SELECT on the sample version marker. |
| Discovery | The worker can inspect source catalog metadata. Its metadata-store grants support reading and appending versions. |
| Reporting | The API selects the reporting login from authenticated server configuration. A child process receives only its tenant's source and metadata settings. Reporting identities can select three report views and read catalog history. |
| Row and column access | SQL Server applies a tenant filter to all 18 business tables. A schema-bound predicate maps the database user to a tenant. The fixture owner has explicit maintenance access. Report projections exclude customer email, user email and free-text return reasons. |
| Customer email | A SQL default mask returns `xxxx` for a non-null customer email if an unprivileged reader is granted that column. The catalog exposes its masking flag. A disposable transaction tests masking and row isolation together, then rolls back its temporary grant. |
| Queries | ScriptDom validates the submitted statement and the tool matches a narrow report grammar. Only fixed SQL templates run. Dates and limits are typed parameters. Query and tool deadlines bound execution. |
| Retrieval | The worker holds the vector writer key. The API uses a read-only key with tenant collections and active-version filters. Only curated Markdown and schema summaries are indexed. |
| Tools and model | The runtime checks proposed calls against its server-built registry before dispatch. Documents, prior answers and model output supply data. They cannot grant capabilities. The evaluation suite checks a model requesting an unavailable operation after reading a passage. |
| Resource use | A shared four-slot limit bounds MCP run and discovery processes. Run deadlines, turn limits, output limits and reported token accounting constrain work. Provider input charges can precede usage reporting. |
| Audit | Tenant-scoped traces record policy decisions, tool names, disposition and timings. Structured run logs record tenant, run ID, outcome and usage. Prompts and answers are retained in bounded process memory for the demo workspace. |

The SQL roles enforce read-only access through grants. The RLS policy supplies filter predicates for reads. Masking supplements the column projections and access controls. Read Microsoft's descriptions for the database behavior. [Row-level security](https://learn.microsoft.com/en-us/sql/relational-databases/security/row-level-security) · [Dynamic data masking](https://learn.microsoft.com/en-us/sql/relational-databases/security/dynamic-data-masking)

## Deployment assumptions

The generated `.env` is ignored by Git. Docker operators can inspect container environments. Local SQL clients trust the development certificate. A public service needs authenticated end-user identity, per-user authorization, verified TLS, managed secret rotation, durable audit storage and operational monitoring. Provision these demo scripts only against the project's synthetic database volumes. The API process and vector reader key are trusted across both configured tenants.

Bedrock is optional. Configure a scoped SDK identity only in the API host and restrict the model or inference profile it may invoke. Use synthetic content for the first authorized live check. The checked-in configuration contains no AWS credentials. [Runtime configuration and verification](AgentHarness.md)
