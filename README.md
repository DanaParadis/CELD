# Campus Equipment Lending Desk (CELD)

CELD is a small browser-based equipment lending product for visitors,
provisioned Students, and Lending Staff. It supports the public catalog,
Student reservations and cancellations, and Staff pickup/return processing.

The implementation follows Group 6's Week 1 starting profile **F**: direct
ASP.NET Core Minimal API handlers with few abstractions and emphasis on
end-to-end/provider-faithful integration checks. See
[ADR-002](docs/adr/002-profile-f-full-product.md) for the full-product decision
and [ADR-003](docs/adr/003-azure-sql-and-production-data.md) for the Azure SQL
deployment and production-data policy.

## Architecture and enforcement

```text
React + TypeScript -- same-origin /api --> ASP.NET Core Minimal API
                                               |
                                   EF Core CeldDbContext
                                               |
                     Azure SQL / SQL Server: application data
```

- Cookie authentication derives user identity and role from validated server
  claims. Role policies protect Student and Staff routes; Student detail and
  cancellation queries are scoped to the current account. Cookie-authenticated
  mutations also require an antiforgery token.
- **BR-RES-002:** a unique filtered relational index permits at most one
  `Reserved`/`CheckedOut` reservation per item. The database, not the client
  availability display, decides the winner of competing requests.
- **Active reservation quota:** each Student may hold at most 3 active
  reservations. Both `Reserved` and `CheckedOut` count toward the limit.
  `Lending:MaxActiveReservationsPerStudent` in application configuration controls
  the limit; the API enforces it transactionally and the React UI reflects it.
- **BR-RES-003:** cancellation, pickup, and return write only from their
  specified source status. The expected status is part of the update predicate.
- **BR-RES-004:** reservation creation plus its initial History Event use one
  `SaveChanges`; status changes and their History Event share a database
  transaction. Integration tests inject a SQLite trigger failure and verify
  rollback.
- The product has no record-delete route. Availability is computed from
  persisted active Reservations.

The application uses SQL Server through EF Core; Azure SQL is the production
target. SQLite is retained only as an isolated integration-test provider. The
original Week 1 catalog ADR remains in the repository as the historical
decision; ADR-002 records the full-product revision.

## Requirements baseline and traceability

Implementation is based on the user-provided CELD SRS v1.1.1
(`COMP3402 - Campus Equipment Lending Desk SRS v1.1.1.md`, provided from
Downloads). The source document labels its baseline “proposed”; the team should
retain instructor approval with its course materials. The
[Requirements Traceability Matrix](docs/requirements-traceability.md) links
each `FR`, `BR`, `NFR`, and `AC` to code/tests and records pass, unrun, or
pending evidence honestly.

## Prerequisites

- .NET SDK 10.0.4xx
- Node.js 26.1.0 and npm
- SQL Server LocalDB for local development
- Windows PowerShell (the local secure-seed helper is a `.ps1` script)

The SDK and Node versions above match the environment used for local
verification. Replace them only with the course-approved toolchain.

If SQL Server LocalDB is not installed, `scripts\Start-CeldLocal.ps1`
automatically uses SQL Server Express on `.\SQLEXPRESS` when that instance is
installed and running. Set `ConnectionStrings__Celd` in the process environment
to override the database connection string explicitly.

## Local setup and run

1. From the repository root, start the API:

   ```powershell
   .\scripts\Start-CeldLocal.ps1
   ```

   The script prompts securely for three local seed passwords (at least 6
   characters): Student 1, Student 2, and Staff. They are passed only to the
   API process, hashed before storage, and never written to source or docs.
   The account names are `student1`, `student2`, and `staff1`. The API creates
   six demo catalog items in the local SQL Server database `CELD`.

   The API listens at `http://localhost:5133`. EF Core applies database
   migrations at startup. Demo catalog and account seeding is enabled only in
   Development and Testing environments.

   Local application data is persistent, not in-memory: reservations, equipment
   availability, accounts, and history are stored in SQL Server LocalDB by
   default, or in SQL Server Express at `.\SQLEXPRESS` when the local fallback
   is used. Restarting or relaunching the API preserves data and reservations.
   Signing out or losing the browser cookie ends the login session, but does not
   delete application data. The test suite uses an isolated in-memory SQLite
   database instead and does not affect the local development database.

2. In a second terminal, start the client:

   ```powershell
   Set-Location client
   npm.cmd install
   npm.cmd audit fix
   npm.cmd run dev
   ```

   Open `http://localhost:5173`. Vite proxies `/api` requests to the API, so
   development requests use same-origin cookies.

## API contract

All JSON uses camel-case fields. Errors use `application/problem+json` (or
validation problem details) and distinguish authentication, authorization,
not-found, validation, and conflict conditions.

| Method | Route                              | Access                 | Purpose                                                    |
| ------ | ---------------------------------- | ---------------------- | ---------------------------------------------------------- |
| `GET`  | `/api/auth/csrf`                   | Public                 | Issue an antiforgery request token                         |
| `POST` | `/api/auth/login`                  | Public + CSRF          | Sign in with a provisioned account                         |
| `GET`  | `/api/auth/me`                     | Public                 | Return current display name/role, or `null` when anonymous |
| `POST` | `/api/auth/logout`                 | Signed in + CSRF       | End the session                                            |
| `GET`  | `/api/equipment?search=&category=` | Public                 | Search/filter authoritative catalog                        |
| `GET`  | `/api/equipment/{id}`              | Public                 | Get current item details/availability                      |
| `POST` | `/api/reservations`                | Student + CSRF         | Create for `{ "equipmentId": 1 }`                          |
| `GET`  | `/api/reservations`                | Student                | List only the current Student's records                    |
| `GET`  | `/api/reservations/quota`          | Student                | Return active count and configured maximum                 |
| `GET`  | `/api/reservations/{id}`           | Owner Student or Staff | Read a reservation and chronological history               |
| `POST` | `/api/reservations/{id}/cancel`    | Owner Student + CSRF   | `Reserved → Cancelled`                                     |
| `GET`  | `/api/staff/reservations?status=`  | Staff                  | List/filter the lending queue                              |
| `POST` | `/api/reservations/{id}/pickup`    | Staff + CSRF           | `Reserved → CheckedOut`                                    |
| `POST` | `/api/reservations/{id}/return`    | Staff + CSRF           | `CheckedOut → Returned`                                    |

Protected writes send the request token in `X-CSRF-TOKEN`; the browser client
fetches it from `/api/auth/csrf` before each write. Caller-supplied Student IDs
or roles are not used to authorize actions.

## Automated checks

From the repository root:

```powershell
dotnet build server\CELD.Api\CELD.Api.csproj
dotnet test server\CELD.Api.Tests\CELD.Api.Tests.csproj

Set-Location client
npm.cmd ci
npm.cmd test -- --run
npm.cmd run lint
npm.cmd run build
```

The API tests use real EF Core SQLite relational behavior in an isolated
in-memory test database; deployed and local application instances use SQL
Server. They cover concurrent reservation and status requests, ownership/role
denial, valid and invalid transitions, cookie/CSRF behavior, restart
persistence, the 3-reservation quota, and failed History Event writes. The performance test warms the
API and checks catalog and Staff list latency against the SRS's two-second
local bound with 56 items and 100 historical reservations. Client tests cover
loading/error/empty states, search/filter requests, sign-in, reservation
actions, and keyboard-operable details.

Current execution evidence and unrun acceptance items are recorded in
[test plan and evidence](docs/test-plan-and-results.md); authoring a test does
not make it a pass until the command is executed.

## Manual browser acceptance

1. Browse/search the catalog without signing in; open an item and confirm
   details and current availability.
2. Attempt an invalid sign-in, then sign in as `student1` with the password
   entered at seed time.
3. Reserve an Available item and verify it appears in **My reservations** and
   becomes Unavailable in the catalog.
   The Student limit is 3 active items (`Reserved` or `CheckedOut`); a fourth
   active reservation is rejected by the API.
4. Sign out; sign in as `staff1`. In the Staff queue, record pickup and then
   return. Confirm the chronological history and that the item becomes
   Available.
5. Sign out; sign in as `student1` and reserve the returned item again.
6. Try Student 2's view of Student 1's reservation through the API or rely on
   the executed ownership integration test: the server returns not-found
   without private record details. A Student request to the Staff queue is
   forbidden.

The automated API tests exercise the negative paths in step 6. The manual
browser procedure must be performed separately before claiming the SRS's
end-to-end acceptance evidence.

## CI

GitHub Actions is configured in
[`.github/workflows/ci.yml`](.github/workflows/ci.yml) to use pinned .NET/Node
versions, `npm ci`, and the server/client build, test, and lint checks on pushes
and pull requests. A workflow file in the repository is not evidence that a
GitHub Actions run or deliberate failing-check demonstration has executed.

## Azure deployment

The app is packaged as one container and deployed from GitHub Actions to Azure
Container Apps and Azure SQL Database in Spain Central, an allowed region for
this subscription. The API and React client share one origin. Production
applies EF Core migrations but does **not** seed demo accounts or equipment.
GitHub Actions builds the image and pushes it directly to Azure Container
Registry because this subscription doesn't allow ACR Tasks. It uses the
registry admin account for Container Apps image pulls.

The workflow is manual. One-time setup:

1. In PowerShell, with Azure CLI signed in, register the Container Apps
   providers and install its CLI extension:

   ```powershell
   az extension add --name containerapp --upgrade
   az provider register --namespace Microsoft.App --wait
   az provider register --namespace Microsoft.OperationalInsights --wait
   az provider register --namespace Microsoft.Sql --wait
   az provider register --namespace Microsoft.ContainerRegistry --wait
   ```

2. Create a GitHub Actions service-principal credential scoped to the existing
   resource group:

   ```powershell
   $subscriptionId = az account show --query id --output tsv
   az ad sp create-for-rbac `
     --name celd-github-deploy `
     --role Contributor `
     --scopes "/subscriptions/$subscriptionId/resourceGroups/celd-prod" `
     --json-auth
   ```

   Copy the JSON output directly into the repository Actions secret
   `AZURE_CREDENTIALS`. Do not paste it into chat or commit it.

3. Add these repository Actions variables:

   | Name                       | Value                |
   | -------------------------- | -------------------- |
   | `AZURE_RESOURCE_GROUP`     | `celd-prod`          |
   | `AZURE_CONTAINER_APP_NAME` | `celd851927`         |
   | `AZURE_SQL_SERVER_NAME`    | `celdserver851927sp` |
   | `AZURE_SQL_ADMIN_LOGIN`    | `celdadmin851927`    |

   Add `AZURE_SQL_ADMIN_PASSWORD` as an Actions secret. Use the same SQL admin
   password consistently; never add it as a repository variable.

4. Run **Deploy CELD to Azure Container Apps** from the repository Actions
   tab. The workflow tests the app, creates/updates Azure SQL, builds and
   deploys the container, then stores the database connection as an app secret.
   It prints the app URL when complete.

After committing these changes and deploying the updated app, provision the
same six equipment items and three demo accounts as the Development build by
running this once from PowerShell while signed in to the correct Azure
subscription:

```powershell
.\scripts\Initialize-CeldDemoData.ps1
```

The script securely prompts for three distinct passwords (12-128 characters),
temporarily enables a token-protected bootstrap endpoint, and removes the
temporary setting and secret afterward. The endpoint only works while the
database is completely empty; rerunning it against a populated database is
refused. The usernames are `student1`, `student2`, and `staff1`. This does not
enable automatic production seeding.

The workflow uses Container Apps consumption hosting and scales to zero. Azure
SQL Database and the build registry can still consume Azure for Students
credit. If the subscription blocks Container Apps or its registry, stop and
share the error; don't switch regions outside the subscription's allowed list.

## Known limitations and trade-offs

- Integration tests use SQLite while the deployed application uses SQL Server;
  verify provider-specific behavior against Azure SQL before claiming
  production acceptance.
- Profile F keeps endpoint logic direct and compact, but
  `server\CELD.Api\Program.cs` now owns many endpoint concerns. A service or
  feature split may improve navigation if the handlers continue to grow; do not
  add it without a concrete reason and an ADR update.
- Production has no self-registration or ongoing account/catalog management
  UI. Initial demo data can be loaded once through a token-protected bootstrap;
  real records require a controlled administrative process.
- This is a student demo deployment, not a production service. The starter SQL
  setup uses an admin login and broad Azure-services firewall rule.
- The Azure deployment is live at
  [https://celd851927.blackbeach-242c66ab.spaincentral.azurecontainerapps.io/](https://celd851927.blackbeach-242c66ab.spaincentral.azurecontainerapps.io/).
  Deployment [run #9](https://github.com/DanaParadis/CELD/actions/runs/47007250528)
  succeeded at commit `97c0da86079ec9ba1ee48df506b21dec3be3686f`; the app shell
  and `/api/equipment` endpoint have been smoke-tested. Reserve -> Pickup ->
  Return and persistence have not yet been verified post-deployment.

## Recent Improvements

### Frontend

- Implemented separate pages for Equipment Catalog, Equipment Details, My Reservations, Staff Reservations, and Login.
- Integrated React Router for navigation between pages.
- Added role-based navigation for Students and Staff.
- Added dedicated equipment details pages with reservation functionality.
- Improved reservation management interfaces for Students and Staff.

### Backend and Database

- Configured Azure SQL / SQL Server with Entity Framework Core migrations.
- Limited demo database initialization and seed accounts to development and tests.
- Updated development account passwords through environment variables.
- Maintained ASP.NET Core Minimal APIs for authentication, equipment, and reservation operations.

### Reservation Functionality

- Implemented equipment reservation creation.
- Added reservation cancellation for Students.
- Added equipment pickup and return operations for Staff.
- Displayed reservation status and history.

### Development and Testing

- Verified frontend and backend communication.
- Successfully tested user authentication.
- Successfully tested equipment reservations.
- Confirmed the application builds successfully with Vite and TypeScript.
