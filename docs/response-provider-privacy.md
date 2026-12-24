# Responses provider configuration and private typed output (Intelliman IM-119)

Source baseline [82cc96bc](https://github.com/niobium-nz/Niobium.AI/commit/82cc96bc7b8b409931036ff7219c2f0f942f9dc5).
This is a pre-release reusable source change for the separate preprocessor,
not a new provider, new AI framework, a deployment, or a live model test.
Current public NuGet index lookups for `Niobium.AI` and `Niobium.AI.OpenAI`
returned HTTP 404; no public package version was verified for either.
The original project builds from source and already references the Microsoft
Agent Framework. A later reviewed publication must establish the actual
package names/versions and consuming lockfile; no version is invented here.

## Existing contract is sufficient

Keep the existing `IChatClientFactory.CreateChatClient(model, provider)` and
`TypedResponseAgent<TInput,TOutput>` API. The latter uses the existing
`GenericResponseAgent.ResponseType` and `ChatResponseFormat.ForJsonSchema`
to bind a structured result. A synthetic typed response with
`rewritten_text` passed through the actual Responses SDK and was deserialized
by the existing typed-agent implementation. No new generic rewrite API is
needed. The business application owns its typed output contract and validation
(including whether rewritten text may differ, and retaining source images
unchanged); the AI library owns provider transport. The caller must select an
explicit model/deployment and provider supported by its actual endpoint,
not assume a default model or infer compatibility from the name. The old
`gpt-` prefix check incorrectly rejected deployment aliases. The provider
now decides supported model names after the caller chooses one; empty names
are still rejected.

Use the same existing configuration names for default and named response
endpoint/key. The `OpenAIClientFactory` keeps at most one current SDK client
per normalized provider and replaces it when endpoint or key changes.
It compares the endpoint and private SHA-256 credential digest, never exposes
key/digest in logs, keeps the same 15-minute per-operation SDK timeout,
and binds each selected model on a fresh Responses chat adapter. In separate
service collections `AddOpenAI` registers its own configuration and factory
idempotently; it no longer uses a global registration flag. The
`GenericResponseAgent` still caches its own initialized agent as in the
existing contract; a consumer switching immutable route/model/provider
configuration must build a fresh agent or chat client rather than mutate
an already-created agent's virtual properties. No old client is repurposed.

For a simple preprocessor that does not need Durable Task orchestration, register
the existing `IServiceCollection.AddOpenAI` overload with preprocessor-only
options and the application's own typed response agent; the
`IHostApplicationBuilder.AddOpenAI` overload retains its existing
`AddAI` / Durable Task dependency. No credentials should be registered or
loaded by a Direct watcher or Dispatcher. Do not configure tools, autonomous
agents or generated images for rewriting. No image generation or video paths
were changed by this response-only slice.

## Privacy

`OpenAIOptions.EnableSensitiveDataTelemetry` defaults to false for Responses.
A deliberate opt-in may be used only with a separately reviewed, non-private
diagnostic workload. Explicitly disable HTTP request/response body logging in
the SDK regardless of that flag. Preserve operational metadata (latency,
selected model, usage, status) rather than emitting input text, image data,
structured output or credentials.

Synthetic testing exposed a second problem: Microsoft.Extensions.AI's
non-sensitive mode still used the original provider exception message as the
Activity status description. A provider may echo the input. The narrow
`ResponseTelemetry` boundary supplies a fixed message (and numeric HTTP
status where available) to the inherited activity instrumentation when content
logging is off; after the activity completes, it rethrows the original SDK
exception through ExceptionDispatchInfo to the caller. Both ordinary and
streaming errors preserve the caller's exception type, status and original
diagnostic content, but not in the telemetry status/events. This does not
authorize the consumer to log the raw exception; the preprocessor must
log only safe classifications and identifiers, and not add content through
other logging/exporter configuration. No guarantee is made about unrelated
third-party telemetry collectors or provider-side handling of real content.

## Reproducible offline evidence

Restored pinned repository project packages using the public NuGet feed.
Exact dependency graph used Microsoft.Agents.AI and Microsoft.Agents.AI.OpenAI
1.22.0, Microsoft.Extensions.AI 10.10.0, OpenAI 2.13.0,
System.ClientModel 1.15.0; .NET SDK 10.0.405. Release build of the two reviewed
library projects and new test project succeeded with no warnings/errors.
The five tests passed using the real SDK and synthetic HTTP transport only:
default/named endpoints, independent key then endpoint rotation, distinct
model/deployment aliases, independent DI service collections, actual typed JSON
schema response contract, synthetic vision input, and echoed-provider-error
privacy including streaming failure. Test assertions inspect request paths,
synthetic authentication headers, schema flag, and captured Activity tags,
events and status descriptions; no prompt, image, response or key markers are
present in default telemetry. Network access was used only to obtain public
build dependencies, not to call any provider. No real key or business post
was accessed.

Run the dedicated project without credentials:

```sh
dotnet test tests/Niobium.AI.OpenAI.Tests/Niobium.AI.OpenAI.Tests.csproj -c Release
```

Current repository production workflow publishes/deploys its host on main
push; this source change has not triggered it. Review and independently
verify the future shared-library publishing setup before merging or releasing.
The exact published packages, verified consuming pin, actual TEST provider
configuration and separated preprocessor credential scope remain IM-119
acceptance work, not claims of this isolated fixture.
