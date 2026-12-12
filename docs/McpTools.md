# Enterprise MCP tools

Run the local stack, build the solution in Release and run the protocol smoke test from the checkout.

```powershell
./scripts/New-LocalEnvironment.ps1
docker compose up -d --build --wait
dotnet build AgentHarness.slnx -c Release
./scripts/Test-McpHost.ps1 -Commerce
```

For an external MCP client, launch `dotnet` with the absolute path to `AgentHarness.McpServer.dll`. Supply `Tools__Source` and `Tools__Store` as private process environment settings. Use the matching harness_tenant1 or harness_tenant2 SQL login for HarnessCommerce and HarnessMetadata. The smoke script shows how to assemble the settings locally. An unconfigured process lists only host_info. Access to the configured process is the stdio trust boundary.

| Tool | Input and result |
| --- | --- |
| discover_schema | Current business tables and views with reviewed or inferred descriptions |
| get_entity_metadata | Qualified entity such as [dbo].[Orders] to columns, keys and provenance |
| find_relationships | Qualified entity to incoming and outgoing ordered FK edges |
| search_business_context | A search term to matching catalog descriptions and aliases |
| get_business_metrics | Candidate and approved metric definitions with review state |
| get_schema_changes | Optional immutable version to change entries |
| validate_sql | SQL text to a parser and allowlist decision |
| execute_readonly_query | Approved report SELECT, optional YYYY-MM month and row limit to typed report rows |

The reporting grammar accepts one `SELECT * FROM report.MonthlyCashflow`, `report.CategorySales` or `report.LowStock` statement, with an optional trailing semicolon. ScriptDom parses the full input before the tool selects a fixed parameterized query. SQL Server maps the authenticated database user to a tenant inside the reporting views. Only those three views and the read-only catalog history are granted. The caller supplies no tenant identifier. The maximum is 100 rows, with a five-second SQL command timeout and an eight-second tool deadline.

The tool status and result are returned as structured MCP content. Per-call logs on stderr record tool name, outcome and elapsed time. November 2026 yields captured amounts of 130 and 100 for the two principals. Tests exercise independent identities and verify that base-table customer emails are inaccessible.
