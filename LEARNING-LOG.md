# Learning Log

A record of what I built in this personal project, what broke, and what I
learned. Newest entries go at the bottom. The order of work is in
[ROADMAP.md](ROADMAP.md).

## Step 0: Toolchain And Re-Sequencing (2026-11-28)

**Built**

- A local platform toolchain on macOS (Apple Silicon): OrbStack as the
  container runtime, plus `kubectl`, `kind` and `helm`.
- A throwaway local Kubernetes cluster with `kind`, created and deleted to
  prove the toolchain works.
- [ADR 0007](docs/architecture/decisions/0007-re-sequence-roadmap-for-platform-engineering.md),
  re-sequencing the roadmap around platform engineering.

**What broke**

- **Two copies of `kubectl`.** OrbStack quietly installs its own `kubectl`
  (v1.33), which shadowed the Homebrew one (v1.37) in my shell. kind runs
  Kubernetes 1.37, and `kubectl` only supports clusters within one minor
  version of itself. A new terminal picked up the right one.
- **The cluster wasn't ready when I used it.** `kind create cluster` returned
  before the node was ready, so `kubectl get nodes` showed `NotReady` and only
  the control-plane pods existed. Adding `--wait` fixes it.

**What I learned**

- Docker builds and runs containers on one machine. Kubernetes orchestrates
  them across many machines and keeps them in the state you declared.
- On a Mac, containers need a hidden Linux VM. OrbStack provides it, and
  `kind` runs a whole Kubernetes cluster as Docker containers inside it.
- In managed Kubernetes (AKS, EKS), the control plane (API server, etcd,
  scheduler, controller manager) is hidden and run by the provider. `kind`
  shows it.
- "Running" is not the same as "Ready". A container can be running but not
  yet passing its readiness check, so it gets no traffic.
- Image tags like `latest` can move. Digests (`sha256:...`) can't, which is
  why production pins versions.

**Interview talking points**

- "In my personal project, setting up a local Kubernetes toolchain took me
  about an hour of tool and version issues. That's the developer-experience
  problem a platform team's golden path is meant to remove."
- "I re-prioritised the backlog against a changed goal and recorded it as an
  ADR, with the options and costs, so the trade-off was visible rather than
  implied."
- "Running versus ready is the heart of health probes: Kubernetes only sends
  traffic to a pod once its readiness check passes."

## Step 1: API Contract, Spec First (2026-11-28)

**Built**

- An OpenAPI 3.1 contract for the API before any API code exists:
  [services/nz-paye-api/openapi.yaml](services/nz-paye-api/openapi.yaml).
  One endpoint, `POST /v1/calculations`, with validation rules, response
  fields and errors in the standard Problem Details format (RFC 9457).
- API linting with Spectral, using its standard OpenAPI rules plus the OWASP
  API Security Top 10 rules ([.spectral.yaml](.spectral.yaml)).
- A `lint:api` step in the PR checks workflow, so every pull request is
  linted and a failing spec cannot merge.

**What broke**

- `npm run lint:api` failed with "Missing script" because I ran it before
  installing Spectral and adding the script to `package.json`.
- The CI step I added wasn't on disk at first, because the file was
  unsaved in the editor. Checking `git status` caught it.
- The first draft of the spec had the wrong example figures. Checking them
  against the calculator's real tax rules found the mistake. Examples in a
  contract are documentation people trust, so they need checking too.

**What I learned**

- **Spec first:** the contract is agreed and checked before code exists, so
  front end, tests and other teams can work against it in parallel.
- **Linting vs testing:** linting checks files against rules without running
  them; tests run the code. Local checks give fast feedback; CI checks are
  the guarantee, because nobody can skip them.
- **OWASP** publishes free, vendor-neutral security guidance. The API
  Security Top 10 names the most common API risks, for example broken
  authentication (API2) and no rate limiting (API4).
- The OWASP rules found 12 problems in 4 groups. I fixed one, and turned the
  rest into documented exceptions: two temporary ones tied to backlog issues
  (#45 authentication, #85 rate limiting and HTTPS) and one permanent one
  with a written reason.
- **Exceptions are a backlog.** Each exception says why it exists and which
  issue removes it. When that work starts, deleting the exception makes the
  linter enforce the rule.
- **Versioning (`/v1`)** lets a future v2 live alongside v1 without breaking
  existing clients.
- Adding two development tools added about 5,500 lines to
  `package-lock.json`: hundreds of indirect packages. Every dependency is part
  of the software supply chain, which is why scanning comes later in CI.

**Interview talking points**

- "A strong answer to 'what makes this service production ready?' starts at
  the contract. In my personal project the OpenAPI spec lives in the repo and
  is linted against the OWASP API Security Top 10 on every pull request."
- "Lint findings are fixed, or become documented exceptions with a reason and
  a backlog item, so the exceptions list doubles as the security backlog."
- "Local checks are for developer speed; CI checks are for guarantees.
  Running the same rules in both places means nothing surprises anyone in
  the pipeline."

## Step 2a: Scaffold The API With Health Endpoints (2026-11-29)

**Built**

- An ASP.NET Core Minimal API on .NET 10 LTS in
  [services/nz-paye-api/](services/nz-paye-api/), with a test project next to
  it and the SDK pinned in `global.json`.
- Kubernetes-style health endpoints: `/health/live` and `/health/ready`.
- [ADR 0008](docs/architecture/decisions/0008-build-the-backend-api-with-aspnet-core-minimal-apis.md),
  recording the framework, version, API style, contract and repository
  decisions.
- Milestones re-pointed to the new roadmap order, and `gh next` now lists the
  current milestone's issues automatically.

**What broke**

- The first run still served "Hello World!" and returned 404 for the health
  endpoints, because `Program.cs` was never saved. A running app also needs a
  restart to pick up code changes.
- The template's launch settings used port 5188, but the contract says 8080.
  Code and contract had already drifted before any real code existed.
- `npm run format:check` would have failed CI: Prettier scanned the .NET
  build output (`bin/`, `obj/`) and reformatting was needed for the .NET
  template's JSON files. Two ecosystems in one repository trip over each
  other's files.

**What I learned**

- **REST:** URLs name things, HTTP methods say what to do, status codes say
  how it went. A "web server" is just a program that answers HTTP. Browsers
  can only talk HTTP, which is why a browser-facing back end must.
- Other back-end styles exist for other callers: gRPC between services, queue
  workers with no inbound server, serverless functions, and other protocols
  such as SMTP for mail.
- **Liveness vs readiness:** liveness asks "is the process stuck?" and a
  failure restarts the pod. Readiness asks "can it take traffic now?" and a
  failure only stops traffic. Dependency checks belong in readiness;
  otherwise a short database blip restarts every pod at once.
- **Status codes as triage:** any status code proves the server is up. 4xx
  means the caller's mistake or a wrong path, 5xx means our problem, and no
  response at all means the process, port or network.
- **TLS at the edge:** the gateway holds the certificate and services speak
  plain HTTP inside the cluster, so certificates are managed in one place.
- **Monorepo vs polyrepo** is a trade-off, not a best practice. Modularity is
  about boundaries in the code, not the number of repositories.
- **Pinning versions** (`global.json`, `.nvmrc`) makes every machine and CI
  use the same tools. LTS releases with a written end date make upgrades
  planned rather than forced.

**Interview talking points**

- "In my personal project, health endpoints were part of the service from
  the first commit: liveness runs no checks, readiness runs every dependency
  check, so a dependency outage stops traffic instead of restarting every
  pod."
- "TLS terminates at the gateway the platform team owns. App teams never
  handle certificates."
- "Monorepo or polyrepo depends on team size and how much is shared. Either
  way, the platform's templates and shared pipelines are what stop standards
  drifting."
