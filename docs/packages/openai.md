# Niobium.AI.OpenAI

The reusable OpenAI Responses adapter for Niobium.AI and .NET 10. Register
`AddOpenAI` against your service collection/host and provide your selected
response endpoint and model through your application's own protected
configuration. Named providers are explicitly configured; no example
credential, endpoint or implicit provider call is included.

Content telemetry is off by default; the application remains responsible for
validating structured outputs and protecting inputs/outputs. Opting into
sensitive telemetry changes what can be recorded. This package does not publish,
provision or deploy the Ecommerce host.

Source and license: https://github.com/niobium-nz/Niobium.AI
