# Blazor agent playground

Open the [local dashboard](http://127.0.0.1:5181/) and choose **Agent Playground**. Select a sample question or enter your own. Run the agent, continue the session or open its execution trace. The step limit is editable for each run. The default mock supports November 2026 reporting questions, low stock, order relationships, and cited returns-policy questions.

The local web host acts as the Northline demo operator. Its server-side HTTP client holds one tenant credential. Tenant selection and credentials are never accepted from browser inputs. The API independently authenticates each call. Session history is bounded and in memory.

- **Semantic Catalog** filters real tables and views, shows column types and nullability, and navigates incoming and outgoing composite relationships.
- **MCP Tools** queries the registered stdio host and shows each input schema and description.
- **Execution Traces** shows the selected run, policy decisions, tool outcomes, elapsed time, reported tokens and tool duration.
- **Schema Changes** lists up to 100 persisted revisions with added, changed, removed and reviewed objects.
- **Settings** shows the configured provider and execution defaults. Deployment settings control live provider access.

The web app uses interactive server components for the playground and catalog. Other pages use server rendering. Run `./scripts/Test-Workspace.ps1` after Compose startup to check all six module routes.
