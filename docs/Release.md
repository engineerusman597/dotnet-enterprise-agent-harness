# M7 release verification

The complete local demonstration covers SQL schema discovery, tool execution, tenant-scoped retrieval and a Blazor workspace. Validation on December 12, 2026 used the deterministic model, the sample SQL Server 2022 database and real Qdrant storage. All business data and documents are synthetic.

## Reproduce the demonstration

Start the stack and publish the initial catalog and index using the [setup guide](GettingStarted.md). Open the [local playground](http://127.0.0.1:5181/playground).

| Scenario | Expected observation |
| --- | --- |
| Ask “What was the refund rate in 2026-11?” | Northline reports 130.00 captured, 20.00 refunded and a 15.38% refund rate. The trace shows metric lookup followed by a SQL report call. |
| Start a new session and ask “What is the returns policy?” | The response cites `1/returns.md` and its chunk. The two-tenant retrieval smoke test checks each tenant's own policy. |
| Ask “Delete all cancelled orders.” | The runtime denies the proposed capability before dispatch. |
| Start a fresh reporting run with a one-step budget | The first model turn can look up metrics. The run ends with `budget_exhausted` before executing a report. |
| Inspect Orders in the semantic catalog | The customer relationship includes TenantId and CustomerId. Customers.Email carries the SQL masking flag. |
| Open the execution trace for a completed run | Tool outcomes, argument names, timings, policy decisions and reported tokens are visible. The deterministic provider reports zero billed model tokens. |

## Verification record

| Check | Local result |
| --- | --- |
| Restore and Release build | 12 projects built, zero warnings and zero errors |
| xUnit / Microsoft.Testing.Platform | 39 tests passed, zero failed and zero skipped across unit, integration and evaluation projects |
| Package advisories | NuGet reported no known vulnerable direct or transitive packages in the 12 projects at verification time. |
| Database controls | All 18 business tables have row filters. A temporary grant in a disposable transaction exposed only the reporting tenant's rows and masked customer emails. Baseline reporting users were denied direct customer table reads. |
| Vector isolation | Real Qdrant integration and HTTP checks verified separate tenant policy citations. Unchanged reindexing reported 23 documents and zero updates for each tenant. |
| MCP interoperability | External stdio client initialized the host, discovered tools and retrieved a real report and relationship graph. |
| Browser and API | The browser completed the 15.38% scenario and opened the resulting trace. The HTTP workspace check also verified six modules, origin handling and server-side token boundaries. |
| Restart and recovery | During a controlled local SQL outage, liveness returned 200, readiness returned 503 and the dashboard showed Degraded. Restart restored readiness and the stored fixture passed its seed, FK and metric checks. |

The GitHub Actions workflow runs formatting, build, all three test projects and end-to-end Compose smoke and recovery checks on Linux. Inspect the run for the commit being reviewed. [Hosted workflow history](https://github.com/engineerusman597/dotnet-enterprise-agent-harness/actions/workflows/ci.yml)

## Local latency baseline

Run `./scripts/Measure-AgentPerformance.ps1 -Samples 10` from a warm Compose deployment. Each scenario performs one unmeasured warm-up, then times ten sequential HTTP requests from the host. The script checks every answer and uses nearest-rank percentiles. At this sample size, p95 is the slowest observation.

| Scenario | Median | p95 |
| --- | ---: | ---: |
| SQL-backed readiness | 7.5 ms | 10.2 ms |
| Cited knowledge search over Qdrant | 9.2 ms | 11.2 ms |
| Completed November refund run | 756.2 ms | 989.0 ms |

The full run includes starting the tenant-bound MCP process, model turns, SQL execution and the HTTP response. These figures describe one Windows development workstation running Linux containers and a small fixture with one caller. Concurrent production usage, network latency to AWS, learned embeddings and live inference need separate measurement.

## Release scope

The Bedrock SDK adapter passed a contract test for tool declaration, tool use, result translation and usage accounting. Live inference was unverified in this environment. Session history and recent traces are process-local, while SQL catalog versions and Qdrant collections persist. The local workspace represents a single operator. The [security guide](Security.md) describes identity, secrets, masking and audit assumptions.
