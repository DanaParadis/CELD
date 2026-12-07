# ADR-003: Azure SQL and Production Data Initialization

- **Status:** Implemented
- **Supersedes:** The provisional SQLite application-provider decision in
  [ADR-002](./002-profile-f-full-product.md)

## Context

The application is intended for Azure deployment and must not use a local
SQLite file or populate demo records in production. Azure SQL is a managed
relational database that supports the application's transaction and filtered
unique-index requirements.

## Decision

- Use EF Core SQL Server for Development and Production. Azure deployment uses
  Azure SQL Database; local Development uses SQL Server LocalDB.
- Keep SQLite only as the isolated integration-test provider. Tests do not
  represent production-provider validation.
- Apply reviewed EF Core migrations at startup outside Testing. Testing uses
  `EnsureCreated` on its isolated database.
- Run demo equipment and account initialization only in Development and
  Testing. Production initializes schema only and requires its `Celd`
  connection string from deployment configuration. A separate, token-protected
  one-time bootstrap may initialize the three demo accounts and six equipment
  items only when the production database is completely empty.
- Host the built React client and API together in one Azure Container Apps
  container so existing same-origin cookie and CSRF behavior is preserved.

## Consequences

- A new production database contains an empty application schema, with no demo
  accounts or equipment until an operator explicitly invokes the one-time demo
  bootstrap. There is no self-registration or ongoing production data
  management UI; real records must be provisioned through a controlled
  administrative process.
- The production application identity must have permission to apply migrations
  at startup. Configure backups and validate restore procedures for Azure SQL.
- This is a student demo, not a production security baseline. The starter
  template uses SQL authentication and an Azure-services firewall rule.
- SQLite tests continue to validate relational workflows, but concurrency,
  filtered-index, and transaction behavior must also be verified against Azure
  SQL before production acceptance.
- Deployment evidence: Azure deployment run
  [#9](https://github.com/DanaParadis/CELD/actions/runs/47007250528) succeeded
  at commit `97c0da86079ec9ba1ee48df506b21dec3be3686f`. The live application
  and catalog endpoint are available, but the Reserve -> Pickup -> Return
  workflow and persistence have not yet been executed post-deployment.
