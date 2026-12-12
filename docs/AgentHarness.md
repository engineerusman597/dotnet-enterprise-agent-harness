# Agent execution runtime

An authenticated request starts a tenant-bound MCP subprocess. The runtime discovers tools, applies its read-only allowlist, asks a provider for a response, checks policy, invokes the authorized tool and returns structured data to the next provider turn. A bounded session history supplies the previous answer for follow-up questions. An approval gate can suspend a tool call before dispatch. Audit events contain tool names, policy decisions, outcomes and elapsed time.

Use `./scripts/Test-AgentRun.ps1` against the running Compose stack. It exercises the deterministic provider through the API and actual MCP process, verifies a November refund-rate result, denial of a write request, a step limit and isolation of run history. This provider reports zero billed model tokens.

| Authenticated route | Purpose |
| --- | --- |
| POST /api/v1/agent/runs | Supply prompt, optional sessionId and optional budget with steps, tokens and seconds |
| GET /api/v1/agent/runs | Retrieve the caller's latest executions and events |
| GET /api/v1/agent/settings | Inspect the active provider and default budget |

Use the tenant's generated token as a bearer credential. Default limits are six model turns, 16,000 total reported tokens and 40 seconds. Output token limits are passed into provider requests. Actual input usage arrives with the response, so the total-token check cannot guarantee a pre-billing spending cap. A four-run concurrency limit protects the local host. History retains the latest 100 runs per tenant in process memory.

## Bedrock adapter

Set `AGENT_PROVIDER=Bedrock`, `BEDROCK_MODEL_ID` to an authorized Converse-capable model or inference profile, and `AWS_REGION` to the corresponding region. Provide the API process with a scoped AWS SDK credential source. Use an IAM role in AWS. The MCP subprocess receives only its own tenant settings. Use the default Mock setting for the credential-free demo.

The AWS.Bedrock.MEAI adapter translates Microsoft.Extensions.AI messages, tool declarations, tool results and usage into the AWS SDK Converse contract. Automated tests exercise both directions against a recorded SDK response and enforce runtime policy independently. Live account access, inference entitlement and billing require a separate live call. [AWS Bedrock adapter](https://www.nuget.org/packages/AWS.Bedrock.MEAI/1.1.3) · [Converse API](https://docs.aws.amazon.com/bedrock/latest/userguide/tool-use-inference-call.html)
