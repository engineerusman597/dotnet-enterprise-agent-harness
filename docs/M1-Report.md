# M1 completion report

**December 12, 2026 · Enterprise AI Agent Harness · Ready for review**

## Executive summary

M1 delivers a runnable local foundation. A Blazor dashboard checks a real ASP.NET Core API, the API queries a versioned SQL Server source with a restricted login, and an independent MCP process answers a protocol-level tool call. All 11 projects compiled in Release. All 17 automated tests passed. The service-outage demonstration also passed after a SQL startup race was corrected.

## Environment findings

| Item | Observed |
| --- | --- |
| Checkout | Existing empty local Git repository on an unborn `main`. Read-only inspection of the configured GitHub remote returned no refs before initialization. |
| Toolchain | Windows x64, Git 2.55.0.windows.3, .NET SDK 10.0.403, ASP.NET Core runtime 10.0.14, MSBuild 18.9.15 |
| Containers | Docker Desktop 4.99.0, Linux amd64 engine 29.9.3, Compose 5.7.0 |
| SQL | SQL Server 2022 Developer 16.0.4305.5 verified in Compose. Windows sqlcmd and SQL Server 2025 LocalDB tooling also present. |
| Ports | 14333, 5180 and 5181 available at inspection. The local stack subsequently bound those ports on loopback. |
| Access | Initial sandbox denied the Docker pipe and GitHub DNS. Authorized host execution allowed restore, build, Docker, loopback and read-only remote checks. Hosted Actions execution requires a published ref. |

## Architecture and implemented features

Eight source projects establish the Domain, Application, Infrastructure, Runtime, Semantic, API, Web and MCP boundaries. The two test suites exercise the host and real SQL engine. A third test project reserves space for future agent evaluations.

The API validates configuration on startup, emits JSON logs, serves Problem Details with trace correlation and publishes a development-only OpenAPI document. Liveness is process-local. Readiness requires a successful query for the installed fixture version. The Blazor host independently requests both checks. The MCP host runs on stdio and offers `host_info`. The dependency graph and five design decisions are in [Architecture](Architecture.md).

M1 uses the built-in ASP.NET Core components for logging and health. Static server rendering is sufficient for the dashboard's refresh action. EF migrations, model SDKs, a vector service and runtime policy interfaces are deferred until their milestones have executable use cases.

## Database

SQL Server reported 19 tables including the version marker, 3 business views and 23 foreign keys. All 18 domain tables use the same authoritative provisioning and seeding path in Compose and Testcontainers. The identity, catalog, inventory, sales, settlement and delivery records cover two synthetic organizations.

The November fixture yielded USD 130 captured and USD 20 refunded for Northline, and USD 100 captured and USD 10 refunded for Paperfield. The validated refund percentages were 15.38% and 10.00%. Real-engine tests rejected a cross-tenant FK, denied customer-email reads for the probe login and verified fixture metrics after replay. [Schema and reference results](Database.md)

## Testing and validation

| Command or check | Actual result |
| --- | --- |
| `dotnet restore AgentHarness.slnx` | Passed for all projects after pinning a patched transitive dependency. |
| `dotnet build AgentHarness.slnx -c Release --no-restore` | Passed, 11 projects, 0 warnings and 0 errors. |
| `dotnet test --solution AgentHarness.slnx -c Release --no-build` | 17 passed, 0 failed, 0 skipped. |
| Independent test project runs with `--project` | 13 unit/host/architecture cases passed and 4 Docker integration cases passed. |
| `dotnet format AgentHarness.slnx whitespace --verify-no-changes --no-restore` | Exit 0. |
| `docker compose config --quiet` | Exit 0. Quiet mode keeps interpolated credentials out of output. |
| `docker compose up -d --build --wait --wait-timeout 240` | Exit 0. SQL, API and web healthy. One-shot initializer exited 0. |
| `database/scripts/validate.sql` via Compose sqlcmd | Exit 0. Verified seed counts, trusted tenant-aware constraints and reporting metrics. |
| `./scripts/Test-McpHost.ps1` | Exit 0. Negotiated MCP 2025-11-25, listed the single tool and checked its returned text. |
| Browser and HTTP checks | Dashboard rendered live results. System info, OpenAPI, CSS, liveness and readiness returned HTTP 200. |
| SQL stop and restart | During the outage liveness returned 200, readiness returned 503, and the dashboard displayed Degraded. After restart it returned to Operational using the same volume. |
| GitHub-hosted workflow | Configured. Remote execution unverified pending an authorized push. |

The initial validation runs caught a NuGet audit finding, sqlcmd settings required by an indexed computed column, SDK API and test-runner configuration issues, and a recovery race where SQL accepted a connection to master before the commerce catalog could open. The corrected SQL service check opens the existing sample catalog before allowing the initializer to run. The final checks above include the reruns.

## Application access

The verified local addresses are the [dashboard](http://127.0.0.1:5181/), [system info](http://127.0.0.1:5180/api/v1/system/info), [liveness](http://127.0.0.1:5180/health/live), [readiness](http://127.0.0.1:5180/health/ready) and [development OpenAPI document](http://127.0.0.1:5180/openapi/v1.json). SQL listens on `127.0.0.1,14333`.

From a fresh checkout, run `./scripts/New-LocalEnvironment.ps1`, then `docker compose up -d --build --wait`. On the existing checkout the generated credentials are already in `.env`. Run `docker compose down` for a volume-preserving shutdown. [Setup and test commands](GettingStarted.md)

## Git status and changed files

Development took place on `feat/m1-solution-foundation`. The local `main` points to the initial license and repository baseline. The configured [GitHub origin](https://github.com/engineerusman597/dotnet-enterprise-agent-harness) received no push or merge during M1. Commit identity uses the supplied author name and the owner's GitHub noreply address.

| Local revision | Change |
| --- | --- |
| `8551949` | Initialize main with the MIT license, ignore rules, attributes and project identity |
| `a1f69dc` | Commerce schema, views, seed and provisioning scripts |
| `1223521` | Solution, hosts, dashboard, unit and integration tests, MCP smoke test |
| `7346ab8` | Compose, local environment generation, pinned images and CI |
| `git log -1 --format=%h -- docs/M1-Report.md` | M1 documentation and this report |

The local handoff has a clean tracked working tree. The feature diff spans the solution and build configuration, `src/`, `tests/`, `database/`, `scripts/`, `docs/`, `.github/workflows/ci.yml`, the root README and Docker configuration. The generated local environment file and build outputs are ignored. The exact file manifest, commit hashes and current working-tree state are available from these commands.

```sh
git diff --name-status main...feat/m1-solution-foundation
git log --oneline --decorate --all
git status --short --branch
```

## Acceptance criteria

| Criterion | Status | Evidence |
| --- | --- | --- |
| Repository inspected or initialized | Completed | Inspected local checkout and remote refs before creating the baseline |
| M1 branch created | Completed | Dedicated local feature branch |
| .NET solution created | Completed | `AgentHarness.slnx` |
| Architectural project structure established | Completed | Eight source projects and three test-area projects |
| All projects compile | Completed | Release build with zero warnings and errors |
| Project references validated | Completed | Solution build and four inner-layer dependency cases |
| Central package management configured | Completed | `Directory.Packages.props` and successful restore |
| Sample SQL Server database implemented | Completed | Running SQL Server 2022 fixture |
| Synthetic multi-tenant seed implemented | Completed | Two distinct, deterministic tenant datasets |
| Relationships and constraints validated | Completed | SQL metadata checks and negative FK integration test |
| Docker Compose infrastructure configured | Completed | Config validation, persistent storage, loopback ports and health checks |
| Database provisioning verified | Completed | Initial creation, repeated provision and restart exercised |
| ASP.NET Core API implemented | Completed | System info and health routes exercised over HTTP |
| Liveness and readiness implemented | Completed | Healthy, unavailable and recovered states verified |
| OpenAPI configured | Completed | Development document and production endpoint absence tested |
| Structured logging configured | Completed | Built-in JSON console logging in the API host |
| Blazor foundation implemented | Completed | Dashboard checked in browser and against a real outage |
| MCP foundation established | Completed | Official SDK stdio handshake, discovery and invocation |
| Meaningful automated tests implemented | Completed | xUnit host, architecture and real SQL tests |
| Applicable tests pass | Completed | 17 passed with zero skipped |
| GitHub Actions configured | Completed | Read-only workflow with pinned actions, build, tests, MCP, Compose and recovery checks |
| README completed | Completed | Quick start, architecture, current scope, limitations and test instructions |
| Architecture documentation completed | Completed | Architecture, database, harness, semantic layer, roadmap and five ADRs |
| Development setup documented | Completed | Configuration, startup, tests, restart and disposable reset |
| Security foundation documented | Completed | Current identities, probe permissions and future isolation gates |
| Secrets excluded from Git | Completed | Ignore checks and credential scan of repository candidate files |
| Changes reviewed | Completed | Implementation, affected paths, package audit, formatting and local validation reviewed |
| Local commits created | Completed | Conventional local Git history |
| Completion report prepared | Completed | This report |

## Limitations and next milestone

This foundation uses a synthetic local source, plain HTTP on loopback and development SQL certificate trust. Runtime authorization and tenant-scoped reads are future capabilities. The native LocalDB setup is an additional documented path. Local acceptance used Docker SQL Server. Hosted Actions and live AWS Bedrock have no execution evidence for M1.

M2 awaits review and approval. Its first vertical slice will read source metadata with a dedicated metadata identity, persist canonical snapshots in a harness-owned store, preserve composite relationships, and detect an added nullable column in a disposable fixture. Approval and provenance will distinguish inferred descriptions from reviewed business definitions. [Semantic layer scope](SemanticLayer.md)
