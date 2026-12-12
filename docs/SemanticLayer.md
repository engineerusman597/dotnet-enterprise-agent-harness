# Automated semantic catalog

The catalog worker polls SQL Server every 30 seconds. It reads system catalogs through a login with VIEW DEFINITION on the source. In HarnessMetadata the same login can select and append catalog versions. Discovery never reads transactional rows. The API readiness identity retains its original privileges.

Each snapshot includes qualified tables and views, ordered column definitions, type, length, precision, scale, nullability, identity and computed flags, ordered primary and unique keys and directed foreign-key edges. The target table and corresponding source/target column pairs describe each edge. View definitions and computed/default expressions contribute fingerprints. The worker derives aliases and descriptions from discovered names and proposes metric definitions for the three commerce views. Definitions start as inferred.

## Run and inspect

Run the environment generator on existing checkouts to add the catalog credential, then rebuild. The named volume preserves the original commerce fixture and stores the separate metadata database.

```powershell
./scripts/New-LocalEnvironment.ps1
docker compose up -d --build --wait
docker compose exec -T catalog dotnet AgentHarness.Catalog.dll sync
docker compose exec -T catalog dotnet AgentHarness.Catalog.dll show
docker compose exec -T catalog dotnet AgentHarness.Catalog.dll show 1
```

The operator CLI can approve a description, synonyms and an optional metric using the version just inspected. For example, a fresh baseline can approve the refund definition as follows.

```powershell
docker compose exec -T catalog dotnet AgentHarness.Catalog.dll review 1 '[dbo].[MonthlyCashflow]' 'Monthly cash movements by posting date.' 'cash flow,refund rate' 'Refunded / captured amount multiplied by 100.' 'demo-reviewer'
```

Review requires access to the worker container and rejects stale versions. The reviewer label records the operator's supplied attribution. Schema changes invalidate affected entity approvals and conservatively flag approved metrics for review. Every revision remains readable by number. Unchanged polls retain the current version. Concurrent workers and reviewers serialize publication using a transaction-owned lock in HarnessMetadata.

## Verify a schema change

The integration suite creates a disposable SQL Server, captures a baseline, reviews Products, and adds a nullable ShelfLabel column. Two concurrent refreshes must publish exactly one new revision. The test changes its length and drops the test column, verifies all three change types and reloads the original approval. It also verifies a composite relationship and confirms the discovery login cannot read customer emails.

```powershell
dotnet test --project tests/AgentHarness.IntegrationTests/AgentHarness.IntegrationTests.csproj -c Release
```

Rename events appear as removal and addition. Each store currently tracks one source. Keep the source and metadata configuration paired. A source outage retains the last published version. Review requires an operator with local access. The MCP server and Blazor workspace read the same persisted snapshots. Snapshots produced by M7 also record SQL column masking.

[SQL Server catalog visibility](https://learn.microsoft.com/en-us/sql/relational-databases/security/metadata-visibility-configuration) · [Foreign key column ordering](https://learn.microsoft.com/en-us/sql/relational-databases/system-catalog-views/sys-foreign-key-columns-transact-sql)
