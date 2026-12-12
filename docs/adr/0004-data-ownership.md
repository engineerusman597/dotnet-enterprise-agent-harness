# ADR 0004 · Separate enterprise data and harness metadata

**Status** Accepted. The source fixture is implemented in M1. The metadata store is scheduled for M2.

**Context** An enterprise database has its own release cycle and owner. Allowing discovery to write catalog approvals, snapshots or session state into it would couple operating privileges and rollback procedures.

**Decision** Provision the synthetic source with a single SQL initializer. Future catalog versions, review state and execution history belong in a separate harness-owned store. A future read-only discovery identity will retrieve source facts.

**Consequence** Harness migrations can evolve independently. Metadata records will need stable references to source objects and explicit handling of renames or drops.
