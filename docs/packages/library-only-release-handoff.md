# Library-only NuGet release handoff — NOT authorized or enabled

## Exact reviewed candidate and current state (2026-12-24 UTC)

* Repository `niobium-nz/Niobium.AI`; main `82cc96bc7b8b409931036ff7219c2f0f942f9dc5` and feature/intelliman-25-library-packaging `76fd9c55d0b32d8dc4a0f589310abf05c70b8b16` independently read from anonymous Git refs. The latter tree is `3988a57d4972eeff73f0c43cf70a015551d0d477`; its local earlier package proof `7dbf97546fdf2deecec752fe0006efc6dc3018cc` had the same library implementation.
* Actual source-branch [GitHub hosted preview 51631365400](https://github.com/niobium-nz/Niobium.AI/actions/runs/51631365400) succeeded on exact 76fd; native job readback confirms setup, two-library pack/verify and sanitized receipt, not publication. Exact planned version `1.0.0-preview.1`, **two IDs only**: `Niobium.AI`, `Niobium.AI.OpenAI`.
* Existing main `.github/workflows/azure-prod.yml` readback blob `e89c6fdae2b159f18e7a90e939186b7296b6156a` runs Ecommerce azd package/provision/deploy on push to main. Preview workflow is absent from main; its source-branch push trigger is narrow, read-only, no binary artifacts. Nothing here requires pushing main, opening a main-targeted PR, touching Ecommerce, Docker, Azure, or any host deployment. This handoff supersedes older suggestions that releasing libraries must also approve a main deploy.
* Anonymous official NuGet V3 flat container indexes and Gallery pages for **both exact IDs** returned HTTP404. Existing public [Niobium owner profile](https://www.nuget.org/profiles/Niobium) owns framework packages. This is a current existence probe, not proof of reservation/ownership or policy for unpublished IDs. Recheck before actual release, including unlisted versions via flat index. Treat unexpected existing ID/version as conflict, do not push or silently skip. NuGet owner membership/prefix rights/trusted policy cannot be established from a public 404 or public GitHub metadata; authenticated account-side readback is required. No authorized NuGet configuration connector found here, no account UI or credentials accessed.

## Minimal future flow after explicit approval

1. Approve first **public** release of exactly the two IDs/version from the immutable source above, without a main push. Choose the existing verified NuGet package owning identity/organization (not an inferred login name). If the NuGet account's trusted policies already contain the exact appropriate scope, independently verify; otherwise one authorized account-side policy creation or adjustment is required. NuGet requires repository owner `niobium-nz`, repository `Niobium.AI`, file name only `nuget-library-release.yml`, environment `nuget-library-release`. Select two exact package patterns, new package creation and new versions only as appropriate; no unrelated wildcard, deletion/unlisting, provider key, existing framework publisher credential, or Ecommerce authorization. If exact scopes cannot be represented, stop and resolve with owner rather than widen. Owner must be active member of owning org if applicable. A public 404 cannot prove a new package claim will be accepted; do not use OIDC login as speculative discovery.
2. Before making an active workflow, use native GitHub environment `nuget-library-release` restricted to **only** branch `release/ai-libraries-preview-1`, branch control limiting who can alter its workflow. Reuse existing repository protection/review practice; a separate additional reviewer is not a NuGet requirement and is not a prerequisite invented by this handoff. GitHub environment is optional in NuGet policy, but a named environment with a branch restriction is the recommended durable lightweight isolation. Verify exact policy/readback; if existing environment already matches, reuse, otherwise one separately authorized environment setup. No repo-global policy modification or unrelated deployment environment change. Current authenticated environment details were not available via the available connector; anonymous endpoint timed out. A required reviewer is optional; if already configured, respect it and do not bypass it. Actual repo permissions/rules must be checked with authorized GitHub administrator. No owner action is needed while publication is undecided. If policy setup is approved and an authorized account session with the owning rights is available, an assistant may perform the one-time configuration under that authorization; otherwise the account owner must sign in and verify/configure it, never provide their credential.
3. Prepare and independently review the full release workflow **outside active .github/workflows** first. After explicit authorization, put it on exact dedicated release branch with **only** `push.branches: [release/ai-libraries-preview-1]`, no schedule, PR, tags, main or workflow_dispatch. `workflow_dispatch` is not an option for a new workflow absent from the default branch. Set concurrency one and no cancel-in-progress; guard exact repository and GITHUB_REF. The actual workflow commit and immutable source SHA/version are independently inspected and covered by the explicit owner publication approval; respect any existing native reviewer policy. Job must contain required environment and least privilege contents: read, id-token: write only for publish job, pinned vetted action SHAs, checkout persist-credentials false; no Azure/Docker/host/provision. Actual source checkout is detached at explicit SHA `76fd9c55d0b32d8dc4a0f589310abf05c70b8b16` (not moving release branch; workflow commit review distinct from source commit), verify exact tree and clean workspace; version literal `1.0.0-preview.1`. No need to self-reference workflow commit inside itself. Native approved job should be one bounded run. Keep the old preview trigger on its feature branch untouched.
4. In the protected job run SDK10.0.405 and exact existing `scripts/pack-libraries.sh 1.0.0-preview.1 <source SHA> <new private runner directory>` with normal online dependency audit, no offline override or real provider. Existing pack script checks exact clean commit, both manifests and archives, fake provider tests and fresh package-only fixture. Independently inspect only the two explicit `.nupkg` names and manifests, matching version, repository commit and dependency graph. Compare the fresh receipt and actual hashes before upload. Historical unsigned preview hashes are evidence, **not** an assumption that rebuilding produces identical zip bytes; do not silently publish a changed implementation or graph. Do not upload raw unreleased artifacts to public GitHub. Record sanitized checks and actual same-run hashes.
5. Recheck public exact package ID/version conflict and approved policy, then only the official pinned `NuGet/login` action with the verified NuGet profile name (not email), short-lived key and SHA pinned at actual approval. Exchange only immediately before publication after all checks. Use SDK-supported `NUGET_API_KEY` environment binding or masked official output per documented login action, never print/log tokens. Publish explicit exact core file first, then exact adapter file, no wildcard, no --skip-duplicate. If first upload succeeds and second fails or status is ambiguous, report partial result and inspect official endpoints before considering any separate corrective action; no automatic retry of upload. New library versions can later use same dedicated workflow with independently reviewed pins and existing owner/repository release authorization, not unrelated main release.
6. Verify actual official NuGet package ID/version, repository signature and repository commit, owner and exact dependencies, download hash and package-only locked restore; signed bytes differ from unsigned pack output. Then separately update Intelliman pins using actual public content hashes and a normal isolated consumer PR. No real OpenAI, provider/account/group or live app activation implicit.

References: [NuGet trusted publishing](https://learn.microsoft.com/en-us/nuget/nuget-org/trusted-publishing) (specific repository/workflow/optional environment, owner and scope, temporary one-hour keys); [GitHub event trigger rules](https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows); [GitHub environment approval/branch control](https://docs.github.com/en/actions/how-tos/write-workflows/choose-when-workflows-run/trigger-a-workflow); [NuGet package ID reservation](https://learn.microsoft.com/en-us/nuget/nuget-org/id-prefix-reservation).

No active release workflow, release branch trigger, OIDC login, NuGet policy, environment, secret, public binary, main push, merge, production or release has been created by this handoff.

## Inactive workflow shape (documentation only)

The eventual workflow file is intentionally **not** added to .github/workflows. The following YAML is an inert proposal with no OIDC, no package upload, and the release job forced off. An actual version may use the exact trigger and source pins after approval; enabling publication is a deliberate reviewed change after policy verification, not an input default or a surprise side effect. In the final authorized implementation, add only the documented JIT login and explicit two-file core-first upload inside the selected release job.

~~~yaml
name: Publish exact Niobium.AI library preview (proposal)
on:
  push:
    branches: [release/ai-libraries-preview-1]
permissions:
  contents: read
concurrency:
  group: ai-library-preview-release
  cancel-in-progress: false
jobs:
  release:
    if: false # inactive proposal only
    runs-on: ubuntu-24.04
    timeout-minutes: 15
    environment: nuget-library-release
    permissions:
      contents: read
    steps:
      - uses: actions/checkout@d23441a48e516b6c34aea4fa41551a30e30af803
        with:
          ref: 76fd9c55d0b32d8dc4a0f589310abf05c70b8b16
          persist-credentials: false
          fetch-depth: 0
      - uses: actions/setup-dotnet@0f4a354dd5547a28c70b7853dbd95d5b67886e73
        with:
          dotnet-version: '10.0.405'
      - name: Verify exact immutable source and package pair
        shell: bash
        run: |
          set -euo pipefail
          test "$GITHUB_REPOSITORY" = niobium-nz/Niobium.AI
          test "$GITHUB_REF" = refs/heads/release/ai-libraries-preview-1
          test "$(git rev-parse HEAD)" = 76fd9c55d0b32d8dc4a0f589310abf05c70b8b16
          test "$(git rev-parse 'HEAD^{tree}')" = 3988a57d4972eeff73f0c43cf70a015551d0d477
          bash scripts/pack-libraries.sh 1.0.0-preview.1 76fd9c55d0b32d8dc4a0f589310abf05c70b8b16 "$RUNNER_TEMP/ai-library-release"
          test -f "$RUNNER_TEMP/ai-library-release/packages/Niobium.AI.1.0.0-preview.1.nupkg"
          test -f "$RUNNER_TEMP/ai-library-release/packages/Niobium.AI.OpenAI.1.0.0-preview.1.nupkg"
          cat "$RUNNER_TEMP/ai-library-release/receipt.json"
      # NO login, id-token permission or upload in this inactive proposal.
~~~
