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
