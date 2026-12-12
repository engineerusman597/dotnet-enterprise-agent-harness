# ADR 0001 · Own the agent execution loop

**Status** Accepted as an architectural direction for M4.

**Context** Enterprise tool calls need a trusted execution deadline, tenant context, an authorization decision and an observable result. A model can request an action before those checks have happened.

**Decision** The harness will own step accounting, cancellation, policy evaluation and the transition into tool execution. A framework may supply adapters or orchestration helpers when its behavior fits these boundaries.

**Consequence** The runtime needs deterministic tests for denied calls, retries and exhausted budgets. M1 establishes the project boundary. The execution loop begins in M4.
