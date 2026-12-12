# Agent execution runtime

M1 reserves `AgentHarness.Runtime` as a provider-independent assembly. It has a single inward project reference to Application. The local MCP `host_info` smoke test verifies protocol compatibility. Its output is fixed host identification and is distinct from inference.

## Proposed M4 lifecycle

1. Resolve a trusted caller, tenant and execution budget when accepting a request.
2. Assemble catalog context and expose only tools permitted for that execution.
3. Ask a provider adapter for a model response or typed tool invocation.
4. Validate inputs, evaluate policy, reserve remaining budget and invoke a tool with cancellation and a deadline.
5. Record observable tool results, policy decisions, timings and available token counts. Return the result or iterate within the remaining budget.

A deterministic mock will allow reproducible lifecycle and policy tests without cloud access. A separate Bedrock adapter will translate provider messages and tool calls. Transport failures and exhausted budgets need distinct terminal outcomes. Retries will require idempotency rules. No model client, provider adapter or agent session is active in M1. [Runtime decision](adr/0001-runtime.md) · [Provider decision](adr/0002-providers.md)
