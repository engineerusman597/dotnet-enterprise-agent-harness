# ADR 0002 · Keep providers outside the runtime

**Status** Accepted for future model integrations.

**Context** Local demonstrations and CI need predictable behavior without cloud credentials. A live Bedrock model and a deterministic provider have different credentials, usage reporting and failure modes.

**Decision** Keep provider request translation in adapters. Application-level contracts will carry tool proposals, results and available usage counts. Evaluate Microsoft.Extensions.AI when those contracts are implemented.

**Consequence** Policy and lifecycle tests can run against a deterministic provider. Bedrock compatibility and billing-related telemetry will require separate live verification.
