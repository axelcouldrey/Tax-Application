# 0008. Build The Backend API With ASP.NET Core Minimal APIs On .NET 10

- **Status:** Accepted
- **Date:** 2026-11-29
- **Related:** #25, #26, #131,
  [ADR-0003](0003-separate-calculation-logic-from-ui.md),
  [ADR-0007](0007-re-sequence-roadmap-for-platform-engineering.md),
  [openapi.yaml](../../../services/nz-paye-api/openapi.yaml)

## Context

The take-home pay calculation runs in the browser.
[ADR-0007](0007-re-sequence-roadmap-for-platform-engineering.md) made a
production-ready backend API the first platform milestone, and its contract
already exists as an OpenAPI specification.

For a calculator this simple, running in the browser is a valid design. The
main reason to move the logic to a server is to learn how a service is built,
shipped and run on a platform. A server also gives future clients (another
front end, another service) one source of truth for the tax rules.

The choices made for this first service matter beyond it. They become the
defaults in the golden-path template (#134) that later services are created
from, so each one needs a clear reason.

Four decisions are needed:

1. Which framework and runtime version.
2. Which API style within that framework.
3. How the code relates to the OpenAPI contract.
4. Where the service's code lives.

## Considered Options

**1. Framework and runtime**

1. **ASP.NET Core on .NET 10 (LTS):** Long Term Support release from
   November 2025, supported until November 2028. Mature, fast, well suited
   to containers, and the most common choice for .NET services in
   enterprises.
2. **ASP.NET Core on .NET 11 (STS):** the newest release (November 2026).
   Standard Term Support is now 24 months, so its support also ends around
   November 2028, but organisations usually standardise on LTS releases.
3. **Another stack (Node.js, Go):** Node would reuse the front end's
   language, and Go is common in platform tooling. Neither builds on the
   project's C# background, and neither changes what the platform work
   teaches.

**2. API style**

1. **Minimal APIs:** endpoints defined in a few lines, with little
   boilerplate. Microsoft's recommended starting point for new services.
2. **Controllers (MVC):** the classic style with a class per resource. Very
   common in older codebases, but more ceremony for a small service.

**3. Contract and code**

1. **Hand-write the code and verify it against the contract:** readable,
   idiomatic C#. Contract tests (#131) prove the running API matches the
   specification.
2. **Generate the server code from the contract** (for example NSwag or
   OpenAPI Generator): the code starts out matching the specification, but
   generated code is harder to read, and regenerating it can overwrite
   changes.

**4. Repository layout**

1. **Keep one repository, with each service self-contained:** the service
   lives in `services/<name>/` with its own contract, solution, source,
   tests and pinned SDK. Shared standards (lint rules, formatting, branch
   protection) are configured once.
2. **A separate repository per service:** clean ownership and simple tooling
   per repository, but standards and configuration must be copied or synced
   between repositories, and a change spanning the API and front end needs
   several pull requests.

## Decision

We will build the API with **ASP.NET Core Minimal APIs on .NET 10 LTS**,
hand-write the code and verify it against the contract with contract tests,
and keep it in this repository as a self-contained service in
`services/nz-paye-api/`.

- **.NET 10 LTS**, because LTS is the usual enterprise policy and its support
  end date is known. The SDK is pinned in `global.json` so every machine and
  CI use the same version. The upgrade to the next LTS release must be
  planned before November 2028, not forced by the end of support.
- **Minimal APIs**, because they suit small services and make a lean
  template.
- **Hand-written code with contract tests**, because the code stays readable,
  and the contract tests give the same guarantee code generation aims for:
  that the code matches the specification.
- **One repository**, because with one maintainer and a few services, shared
  standards and single pull requests across the stack outweigh the tooling
  friction. Each service is self-contained, so it could move to its own
  repository later.

The service also follows these conventions, which the template will carry
forward:

- It listens on HTTP port 8080, the default for .NET containers. TLS ends at
  the gateway, not in the service.
- `/health/live` runs no checks, so it fails only when the process cannot
  respond. `/health/ready` runs every registered check, so dependency
  problems stop traffic without restarting pods.

## Consequences

**Easier**

- A familiar, well-documented stack with first-class container and
  Kubernetes support.
- The runtime version is a recorded decision with an end date, not something
  discovered when support runs out.
- Health endpoints are correct from the first commit, so the Kubernetes
  probes in #132 have something sensible to call.

**Harder, and the trade-offs accepted**

- The calculation logic will exist twice (TypeScript in the browser, C# in
  the API) until the front end calls the API (#31). The two can drift, so
  both are tested against the same examples until then.
- Hand-written code can drift from the contract between pull requests. The
  contract tests in #131 close that gap; until they exist, the contract is
  checked by review only.
- One repository with two ecosystems means tools can trip over each other's
  files (for example, the formatter scanning .NET build output). Shared
  configuration has to account for both, and CI must build only what
  changed.
- The project now depends on keeping .NET 10 and its NuGet packages
  patched, which dependency scanning (#84) will monitor.
