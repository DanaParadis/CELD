# CELD browser client

The React/TypeScript client supports the public equipment catalog and the
Student and Lending Staff reservation workflows. Protected changes are sent to
same-origin `/api` endpoints with the server-issued antiforgery token; the API
remains the authorization and availability authority.

## Run locally

Start the API from the repository root with `.\scripts\Start-CeldLocal.ps1`,
then run from this directory:

```powershell
npm.cmd install
npm.cmd audit fix
npm.cmd run dev
```

Vite serves `http://localhost:5173` and proxies `/api` to
`http://localhost:5133`.

The browser client does not store reservations in `localStorage`,
`sessionStorage`, or IndexedDB. Reservation and catalog state is persisted by
the ASP.NET Core API in its SQL Server LocalDB or SQL Server Express database,
so relaunching the API or refreshing the browser preserves reservations.
The browser cookie may expire or be removed, requiring sign-in again.

## Check the client

```powershell
npm.cmd test -- --run
npm.cmd run lint
npm.cmd run build
```

The API and relational integration test instructions are in the root
[README](../README.md); current execution evidence is in
[test-plan-and-results](../docs/test-plan-and-results.md).
