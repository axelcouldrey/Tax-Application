# NZ PAYE API

Calculates New Zealand take-home pay after PAYE (income tax and ACC levy),
student loan repayments and KiwiSaver. Built with ASP.NET Core Minimal APIs on
.NET 10 ([ADR-0008](../../docs/architecture/decisions/0008-build-the-backend-api-with-aspnet-core-minimal-apis.md)).

| What                 | Where                                                        |
| -------------------- | ------------------------------------------------------------ |
| API contract         | [openapi.yaml](openapi.yaml): the source of truth            |
| Endpoints            | [src/NzPayeApi/Api/](src/NzPayeApi/Api/)                     |
| Calculation logic    | [src/NzPayeApi/Domain/](src/NzPayeApi/Domain/)               |
| Tax rates/thresholds | [src/NzPayeApi/tax-rules.json](src/NzPayeApi/tax-rules.json) |
| Tests                | [tests/NzPayeApi.Tests/](tests/NzPayeApi.Tests/)             |

## Run it

Requires the .NET 10 SDK; [global.json](global.json) pins the version. From
this folder:

```bash
dotnet run --project src/NzPayeApi
```

The API listens on `http://localhost:8080`.

```bash
curl -i -X POST http://localhost:8080/v1/calculations \
  -H "Content-Type: application/json" \
  -d '{"annualSalary": 80000, "hasStudentLoan": false, "kiwiSaverRate": 0.035}'
```

| Endpoint                | Purpose                                           |
| ----------------------- | ------------------------------------------------- |
| `POST /v1/calculations` | Calculate take-home pay (see the contract)        |
| `GET /health/live`      | Liveness: the process can respond. Runs no checks |
| `GET /health/ready`     | Readiness: every dependency check passes          |

### Run it as a container

Requires Docker (OrbStack on a Mac). From this folder:

```bash
docker build -t nz-paye-api .
docker run --rm -p 8080:8080 nz-paye-api
```

The [Dockerfile](Dockerfile) builds in two stages: the full .NET SDK compiles
the app, and only the compiled output is copied into a minimal "chiseled"
runtime image. The image has no shell or package manager and runs as a
non-root user. It listens on port 8080 and has no `HEALTHCHECK`, because
Kubernetes uses the `/health/live` and `/health/ready` probes instead.

## Test it

```bash
dotnet test
```

- **Unit tests** (`tests/NzPayeApi.Tests/Domain/`) check the calculation
  against figures worked out by hand from the IRD rates, including the
  example in the contract.
- **Integration tests** (`tests/NzPayeApi.Tests/Api/`) start the real API in
  memory and call it over HTTP, checking status codes and response shapes
  against the contract.

### Contract tests

The tests above check the cases someone thought of. Two scripts check the
code and the contract against each other. Both need Docker and pin their
tool versions.

```bash
./contract-test.sh
```

Builds the container image and runs it with a read-only filesystem, as it
will run in Kubernetes, then runs
[Schemathesis](https://schemathesis.readthedocs.io/), which reads
[openapi.yaml](openapi.yaml), generates valid and invalid requests, and fails
if any response does not match the contract (wrong status code, wrong body
shape, invalid data accepted, or a 500). Testing the image means testing
exactly what would be deployed.

By default the generated requests are the same on every run, so the PR check
is never flaky. To hunt for new bugs with random requests:

```bash
EXPLORE=true ./contract-test.sh
```

```bash
git fetch origin master
./breaking-change-check.sh
```

Runs [oasdiff](https://www.oasdiff.com/) to compare this branch's
`openapi.yaml` with master's, and fails if the change would break existing
clients (for example a response field removed, or a request limit
tightened). A breaking change needs a new API version, not an edit to `/v1`.

CI runs the same build, tests and scripts on every pull request, in the
`Quality checks` job of [pr-checks.yml](../../.github/workflows/pr-checks.yml).

## Changing tax rules

Edit [tax-rules.json](src/NzPayeApi/tax-rules.json). The rules are validated
at startup: if they are invalid, the service refuses to start rather than
returning wrong answers. Until the front end calls this API (#31), keep them
in step with `src/config/*.json` in the front end.
