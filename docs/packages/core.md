# Niobium.AI

Provider-neutral abstractions and typed response agents for .NET 10. This package
contains the reusable library, not an application, deployment, or configured AI
provider. The OpenAI adapter is distributed separately as Niobium.AI.OpenAI.

Derive a typed response agent from `TypedResponseAgent<TInput,TOutput>` and
supply a configured `IChatClientFactory`. The caller owns input/output
validation, service policy, and model/provider selection. No provider credentials
or external calls are required simply to restore or build this package.

Source and license: https://github.com/niobium-nz/Niobium.AI
