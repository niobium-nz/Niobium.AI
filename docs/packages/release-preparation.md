# Reusable AI library release preparation (Intelliman #25)

The existing production Ecommerce workflow publishes when **main** is pushed.
Do not merge a library draft to main just to exercise packaging; a push to the
exact library preview branch now runs only the package/consumer verification.
The hosted preview has contents-read permission only, no publish step, no OIDC,
no Azure or provider call, no package artifact download/publication. It prints
only checked package metadata, hashes and synthetic consumer receipt. It leaves
the current Ecommerce production workflow and main untouched.

Candidate package IDs are exactly `Niobium.AI` and `Niobium.AI.OpenAI`, proposed
initial preview `1.0.0-preview.1`. The local package-only consumer uses a fresh
cache with exact source mapping and does not project-reference either library.
No installed public version has yet been established for either ID.

If a public release is later explicitly authorized, prefer a separate
library-only reviewed tag/branch-triggered publisher, so no unrelated
Ecommerce main deployment occurs. The established Niobium framework publisher
uses NuGet's OIDC login and short-lived API key. For a new repository/workflow,
register a NuGet trusted publishing policy with the owning account/organization,
repository owner `niobium-nz`, repository `Niobium.AI`, exact dedicated workflow
file name, and narrowly selected package scopes for the two exact IDs
(allow publish new packages and future versions as intended, never unrelated
Ecommerce IDs or broad wildcard). Use the same existing Niobium NuGet owner
conventions and a restricted library release workflow/environment with exact
reviewed source and version; no copy of an existing API key or provider secret.
Before any publish, verify the actual current source/metadata, exact package
manifest IDs and no unrelated package, the release trigger restrictions and
the owner-configured trusted policy. After publication verify actual signed
NuGet versions and package-only consumption, then separately pin the actual
versions in Intelliman. Actual OpenAI provider acceptance and deployment
remain separate.

Official references: [NuGet trusted publishing and scopes](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing),
[GitHub workflow push/tag events](https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows).

No public NuGet policy, tag, publisher credential, package upload, deployment
or new environment has been created by this preparation. Only the sanitized
source-only preview workflow is changed on its existing draft branch.
