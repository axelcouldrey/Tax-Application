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

Starts the API with Production settings, then runs
[Schemathesis](https://schemathesis.readthedocs.io/), which reads
[openapi.yaml](openapi.yaml), generates valid and invalid requests, and fails
if any response does not match the contract (wrong status code, wrong body
shape, invalid data accepted, or a 500).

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
