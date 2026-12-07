# CELD Test Plan and Execution Evidence

## Executable checks

Run from the repository root in PowerShell:

```powershell
dotnet build server\CELD.Api\CELD.Api.csproj
dotnet test server\CELD.Api.Tests\CELD.Api.Tests.csproj

Push-Location client
npm.cmd ci
npm.cmd test -- --run
npm.cmd run lint
npm.cmd run build
Pop-Location
```

The API tests use EF Core with Microsoft.Data.Sqlite, a relational SQLite
provider, against an isolated shared in-memory SQLite database per test. This
preserves relational indexes, transactions, foreign keys, and concurrent-write
behavior; EF InMemory and mocked repositories are not used. A trigger forces
History Event insertion failures for both creation and transition rollback
checks. Test-only account passwords are randomly generated at runtime and
passed only through in-memory test configuration.

The performance check in `ApiWorkflowTests` warms catalog and Staff list
requests, creates 56 equipment items and 100 historical reservations, times
both list requests, and fails if either reaches two seconds. It prints observed
durations when run with a detailed test logger:

```powershell
dotnet test server\CELD.Api.Tests\CELD.Api.Tests.csproj `
  --filter "FullyQualifiedName~Warmed_catalog_and_reservation_lists" `
  --logger "console;verbosity=detailed"
```

## Browser acceptance procedure

Use the running app at `http://localhost:5173` after starting the API with
`.\scripts\Start-CeldLocal.ps1`:

1. As a Visitor, search by partial name and category, open details, and verify
   the visible availability matches the catalog.
2. Submit an invalid password; verify a generic sign-in error and no session.
3. Sign in as `student1`, reserve an Available item, and verify the reservation
   and updated Unavailable catalog state.
4. Reserve up to the Student limit of 3 active items. Verify the fourth
   reservation is blocked and that cancellation or return releases quota
   capacity.
5. Sign out and sign in as `staff1`; record pickup, inspect the event history,
   record return, and verify availability returns.
6. Sign out and sign in as `student1`; reserve the returned item again.
7. Confirm protected Staff actions are not offered to Students. Attempting to
   bypass the UI remains a server-side check covered by the API integration
   tests, including cross-Student detail/cancel and Student-to-Staff attempts.

The browser procedure was performed and recorded below. API authorization
negative paths remain covered by the provider-faithful integration tests.

## Execution record

| Check | Command | Result | Environment / revision |
|---|---|---|---|
| API build | `dotnet build server\CELD.Api\CELD.Api.csproj` | Pass; 0 warnings, 0 errors | Windows; .NET SDK 10.0.401 |
| Provider-faithful API suite | `dotnet test server\CELD.Api.Tests\CELD.Api.Tests.csproj` | Pass; 12 passed, 0 failed | SQLite relational provider |
| Frontend tests | `npm.cmd test -- --run` in `client` | Pass; 13 passed | Vitest/jsdom |
| Frontend lint | `npm.cmd run lint` in `client` | Pass | ESLint |
| Frontend production build | `npm.cmd run build` in `client` | Pass; TypeScript check and Vite production build | TypeScript + Vite |
| Active reservation quota | Filtered API workflow test `Student_cannot_exceed_active_reservation_limit` | Pass; 3 creations succeed and fourth returns 409 Conflict | Local SQLite / TestServer |
| Warmed 56/100 performance check | filtered `dotnet test` command above | Pass; catalog 2 ms, Staff list 5 ms (both below 2-second bound) | Local SQLite / TestServer |
| Manual browser workflow | procedure above | Pass; results recorded below | Local browser, isolated SQLite, revision `9497bc2070facdcff92daa06a15a111905a611cf` |
| GitHub Actions CI | CELD CI run [#8](https://github.com/DanaParadis/CELD/actions/runs/46311261265) | Pass; all verification steps succeeded | `main`, revision `9497bc2070facdcff92daa06a15a111905a611cf` |
| Deliberate failing-check demonstration | Force a CI check to fail, then correct it and show a successful run (AC-14) | Unrun | No deliberate failure demonstration recorded |
| Azure deployment | Run [#9](https://github.com/DanaParadis/CELD/actions/runs/47007250528) | Pass; deployment completed successfully | Commit `97c0da86079ec9ba1ee48df506b21dec3be3686f` |
| Deployed smoke check | Load app and `GET /api/equipment` | Pass; app shell and six catalog items returned | [Azure deployment](https://celd851927.blackbeach-242c66ab.spaincentral.azurecontainerapps.io/) |
| Deployed business workflow | Reserve, pickup, return, re-reserve, and persistence in Azure | Unverified | No post-deployment browser evidence recorded |

The API/client build, automated test, lint, and performance rows above were
recorded on working-tree changes based on
`72390fe40bbed99974e6436630af4e2a35a272c9`; that SHA identifies the base
revision, not a commit containing those changes. The browser acceptance and
GitHub Actions evidence below were subsequently verified on `main` at
`9497bc2070facdcff92daa06a15a111905a611cf`.

## Manual browser acceptance record

Executed 2026-11-30 against revision
`9497bc2070facdcff92daa06a15a111905a611cf` using the local Vite client, local
ASP.NET Core API, and an isolated SQLite database. Temporary test passwords
were supplied through process environment variables and are not recorded.

- Visitor search for “Dell” and the Computers category returned the Dell
  Latitude; its details showed Available.
- Invalid Student credentials displayed the generic “Invalid username or
  password” message and did not create a signed-in session.
- Student 1 reserved the Dell Latitude. It appeared in My Reservations and
  catalog/detail availability changed to Unavailable.
- Staff signed in, saw the reservation in the queue, recorded pickup
  (`CheckedOut`), then return (`Returned`). Both actions appeared in history
  with the staff actor.
- Student 1 signed back in, saw the returned item as Available, and reserved
  it again; availability changed back to Unavailable.
- Student navigation exposed no Staff queue or Staff actions. Direct
  unauthorized API attempts are covered by the API integration tests.

## GitHub Actions run evidence

CELD CI run [#8](https://github.com/DanaParadis/CELD/actions/runs/46311261265)
completed successfully on `main` for the same repository `HEAD` used in the
browser run: `9497bc2070facdcff92daa06a15a111905a611cf`. Client dependency
installation, lint, frontend tests, production build, SQLite API tests,
and API build all succeeded. The run reports a Node.js 20 deprecation warning
from the pinned GitHub Actions; it did not fail the workflow. No deliberate
failing-check demonstration was performed.

## Azure deployment evidence

Deployment run [#9](https://github.com/DanaParadis/CELD/actions/runs/47007250528)
completed successfully at commit
`97c0da86079ec9ba1ee48df506b21dec3be3686f`.

- Deployment URL: [https://celd851927.blackbeach-242c66ab.spaincentral.azurecontainerapps.io/](https://celd851927.blackbeach-242c66ab.spaincentral.azurecontainerapps.io/)
- Smoke result: the app shell loaded and `GET /api/equipment` returned six
  equipment items.
- Scope: this verifies infrastructure and catalog availability. It does not
  verify deployed sign-in, Reserve → Pickup → Return, re-reservation, or
  persistence across restart.

## Findings and design trade-offs

- **Active-reservation quota:** the maximum is approved at 3 and configured
  under `Lending:MaxActiveReservationsPerStudent`. Both `Reserved` and
  `CheckedOut` count. Cancellation and return release quota capacity. The
  Student quota endpoint is informational; `/api/reservations` remains
  authoritative and the POST handler performs the server-side limit check.
- **Quota concurrency:** SQL Server uses account-row locking to serialize
  competing requests for the same Student. Provider-faithful concurrency tests
  should cover simultaneous distinct-item quota attempts before production
  rollout; the current boundary test verifies the persisted count and 409
  response sequentially.
- **Profile-F trade-off:** direct endpoint handlers avoid adding unassigned
  service/repository layers, but `Program.cs` is now the main navigation point
  for many HTTP and policy decisions. Revisit only if review shows concrete
  comprehension or change-locality problems.
- **Provider-specific invariant:** the filtered unique index is SQLite syntax.
  It is effective and exercised here, but the instructor's provider sheet was
  unavailable; the equivalent constraint and tests must be confirmed if the
  approved provider differs.
- **Schema lifecycle:** Testing uses `EnsureCreated` for its isolated SQLite
  database. Development and production apply reviewed EF Core migrations,
  preserving persisted SQL Server data across API launches and schema updates.
- **Local/deployment boundary:** Vite uses a same-origin API proxy. A deployed
  client/API topology must preserve same-origin cookie/antiforgery behavior or
  add a separately reviewed CORS/CSRF configuration.
- **Authentication scope:** accounts are provisioned only through seed
  configuration. There is no registration, password recovery, or login
  throttling; those remain product/security limitations, not implemented
  requirements in this slice.
- **Unverified release claims:** The deliberate failing-check demonstration,
  the complete deployed business workflow, and post-deployment persistence
  acceptance are not inferred from source files or local tests. The Azure
  deployment itself is supported by a successful run, a live URL, and a
  catalog endpoint smoke check.
