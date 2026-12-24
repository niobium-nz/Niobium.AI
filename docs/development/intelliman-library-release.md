# IM-119 — private reusable-library package preview

This branch prepares **only** two reusable libraries, Niobium.AI and
Niobium.AI.OpenAI, preserving the exact response-adapter implementation under
review. No host, infrastructure or runtime configuration changes are included.
The first proposed library version is `1.0.0-preview.1` for both packages,
not a change to the separately deployed host's version. The library version is
an explicit pack input; no release number is automatically inferred from an
unrelated host run. Only release after the owner chooses its visibility/version.

## Why do not merge or run a release yet?

The current main workflow `.github/workflows/azure-prod.yml` deploys the
Niobium.AI.Ecommerce.Host with `azd package/provision/deploy` on every main
push. This host directly consumes both reusable projects. A main push of this
branch can therefore deploy new host dependencies, even if the change's intent
is just packaging. No changes to that existing workflow are proposed here.
A new `workflow_dispatch` file must first exist on the default branch before
GitHub will dispatch it; see [GitHub's event reference](https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows#workflow_dispatch).

The proposed preview workflow has no push event, privileged job, provider key,
NuGet credentials, signing step, upload to NuGet, Azure login or host deployment.
It packages both libraries from an explicitly selected clean source SHA and
verifies their manifests, private local-feed restore and fictional typed response.
Its seven-day GitHub artifact is a preview, not a public NuGet release. Running
the workflow is separate from the verified local preview in this branch.

## Private preview, no public dependency or host deployment

In a clean isolated clone of this candidate, run:

```sh
bash scripts/pack-libraries.sh 1.0.0-preview.1 <exact-reviewed-commit> /absolute/new-preview-dir
```

The pack script builds only the two projects and their test project, runs the
existing intercepted provider fixtures, verifies exact archive entries and
repository commit, and restores the separate consumer against the fresh local
package feed. A generated package-source mapping allows the two selected IDs
only from this feed. The consumer has a new isolated cache and a package
reference, not a project reference. It invokes a fictional typed response
through a local fake chat client and registers the packaged OpenAI adapter
without contacting any provider. The output receipt contains package SHA-256
and actual transitive dependency constraints. No host package, credentials,
application configuration, package signing or public upload is included.

The two library projects contain their existing .NET 10 code and MIT license
notice, README and package metadata. The OpenAI library has a dependency on the
matching core version; pin both exact versions in a consuming application
where strict closure is required. Review the dependency receipt and run NuGet
security audit with official sources before actual public release. The offline
fixture mode uses cached dependencies and disables network audit, so its result
does not constitute a fresh vulnerability or package signing check.

Intelliman can avoid any public NuGet publication and main push by using its
existing private source-root build switch, checked out at an exact approved
commit, or produce these two local packages in the same authorized isolated
build and consume them with the above source mapping. This is distinct from
putting the packages on a remote registry. A remote private feed or GitHub
artifact distribution, if selected later, must have its own verified access
and retention; no new feed or package access is created here.

## If the owner selects a public NuGet release

A separate owner decision is required on two package IDs and their first
public version, plus the unrelated host deployment caused by a main push.
The actual repo is https://github.com/niobium-nz/Niobium.AI (not the
existing Niobium monorepo publisher workflow). Use an independently verified
clean source/tree commit and review only the two package files/receipt. Configure
the dedicated GitHub environment with required independent reviewer,
and NuGet.org trusted publication for this exact repository and approved
workflow, permitting new package creation only for the intended IDs as the
provider account permits. Verify prefix/ownership rights and policy scope
before publication. Do not reuse unrelated package credentials or guess that
the existing Niobium publisher policy applies. The standard Niobium repo uses
`NuGet/login@v1` to exchange GitHub OIDC for a temporary API key; official
[NuGet trusted publishing documentation](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing)
explains repository/workflow and policy scopes, including new packages.

After all separately authorized setup, prepare a reviewed release-only workflow
with `workflow_dispatch`, explicit approved version/SHA, `environment:
nuget-library-release`, job-level `id-token: write` and no host deployment.
Its publish job must consume only the exact package pair & recorded hashes
from the approved preview; a default false publication input and explicit
native approval are required. The login action obtains a transient key, and
only the two specific nupkg files are published (core first, adapter second).
Do not use a wildcard push or silently skip conflicting duplicates. Confirm
actual published package IDs, versions, signatures and dependency pin via
NuGet.org, then pin Intelliman and prove its private TEST image without any
provider request. If publication fails after the first package, record the
precise partial outcome and reconcile before any retry. No publish job is
activated by the source-only preview workflow in this branch.
