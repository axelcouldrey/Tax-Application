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
