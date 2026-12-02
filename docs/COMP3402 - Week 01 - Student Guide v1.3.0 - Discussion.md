# CELD — Six Architecture Profiles

**Purpose:** Compare the six *original* starting profiles using identical logical operations and explicitly assigned responsibility for business-rule enforcement.

**Interpretation:** The SRS mandates behavior, not class names or endpoints. Every method signature, path, class and directory below is an illustrative implementation consistent with the named profile, **not** a product requirement.

## 1. A uniform operation contract

The following **twelve logical operations** appear in every profile diagram under the same names. They are explanatory contracts, not SRS-prescribed routes.

| ID | Logical operation | Actor | SRS coverage | Illustrative HTTP route |
|---|---|---|---|---|
| O01 | `SignIn` | Provisioned Student/Staff | FR‑AUT‑001 | `POST /api/auth/sign‑in` |
| O02 | `SignOut` | Signed‑in user | FR‑AUT‑002 | `POST /api/auth/sign‑out` |
| O03 | `SearchEquipment` | Everyone | UC‑001, FR‑CAT‑001/002 | `GET /api/equipment` |
| O04 | `GetEquipmentDetails` | Everyone | UC‑001, FR‑CAT‑003 | `GET /api/equipment/{id}` |
| O05 | `ReserveEquipment` | Student | UC‑002, FR‑RES‑001 | `POST /api/reservations` |
| O06 | `ListMyReservations` | Student | UC‑003, FR‑RES‑002 | `GET /api/reservations/mine` |
| O07 | `GetMyReservation` | Owning Student | UC‑003, FR‑RES‑002/007 | `GET /api/reservations/mine/{id}` |
| O08 | `CancelReservation` | Owning Student | UC‑003, FR‑RES‑003 | `POST /api/reservations/{id}/cancel` |
| O09 | `ListStaffReservations` | Staff | UC‑004/005, FR‑RES‑004 | `GET /api/staff/reservations` |
| O10 | `GetStaffReservation` | Staff | UC‑004/005, FR‑RES‑004/007 | `GET /api/staff/reservations/{id}` |
| O11 | `RecordPickup` | Staff | UC‑004, FR‑RES‑005 | `POST /api/staff/reservations/{id}/pickup` |
| O12 | `RecordReturn` | Staff | UC‑005, FR‑RES‑006 | `POST /api/staff/reservations/{id}/return` |

These routes are illustrative and do not require a particular HTTP verb/URL layout. Authenticated actor identity and roles must come from validated server sessions (e.g., auth cookie), not request-supplied user IDs.

### Common invariant interpretation

| Requirement | Application-level obligation | Database/persistence-level obligation |
|---|---|---|
| **Concurrency** | Recheck availability for each reservation; handle conflict and stale intent. | Enforce *at most one active reservation per physical item* under simultaneous requests using the approved relational provider, for example a provider-supported filtered unique index or an equivalent safe transaction/locking strategy. |
| **Transitions** | Authorize and validate the exact `Reserved → CheckedOut`, `Reserved → Cancelled`, and `CheckedOut → Returned` transitions; reject invalid/repeated/stale actions. | Avoid lost updates or accepting a transition on stale state; use appropriate conditional writes/concurrency checks. |
| **Transactions** | Coordinate reservation/status mutation and its actor/UTC history event as **one logical operation**. | Commit both changes atomically in the same transaction/EF Core unit of work; rollback on failure. |

## 2. Common domain, lifecycle and project baseline

### UML logical domain (representative, not a required physical schema)

```mermaid
classDiagram
	direction TB
	class EquipmentItem {
		+Id
		+AssetCode
		+Name
		+Category
		+Description
	}
	class UserAccount {
		+Id
		+DisplayName
		+Role
	}
	class Reservation {
		+Id
		+EquipmentItemId
		+StudentId
		+Status
		+CreatedAtUtc
	}
	class HistoryEvent {
		+Id
		+ReservationId
		+ResultingStatus
		+ActorId
		+OccurredAtUtc
	}
	class ReservationStatus {
		<<enumeration>>
		Reserved
		CheckedOut
		Cancelled
		Returned
	}
	EquipmentItem "1" --> "0..*" Reservation : associated with
	UserAccount "1" --> "0..*" Reservation : student
	Reservation "1" *-- "1..*" HistoryEvent : has a
	HistoryEvent "0..*" --> "1" UserAccount : actor
	Reservation --> ReservationStatus : current state
```

Availability can be calculated from persisted active reservations (`Reserved` or `CheckedOut`).

### UML reservation lifecycle

```mermaid
stateDiagram-v2
	[*] --> Available
	Available --> Reserved: Student reserves available item
	Reserved --> CheckedOut: Staff pickup
	Reserved --> Cancelled: Owner cancels
	CheckedOut --> Returned: Staff return
	Cancelled --> [*]
	Returned --> [*]
```

The final arrows terminate the **individual reservation lifecycle**, not its persisted record or history. No additional transitions are permitted.

### Common repository envelope

```text
celd/
├── src/
│   ├── client/                  # React + TypeScript
│   └── server/                  # Profile-specific implementation below
├── tests/
│   ├── client/
│   ├── server/
│   └── e2e/
├── docs/
│   ├── requirements/
│   ├── architecture/
│   ├── reviews/
│   ├── quality/
│   ├── operations/
│   └── ai-use.md
├── .github/
│   └── workflows/
├── README.md
└── CELD.sln
```

Each profile below shows the **server portion** and its architectural test emphasis. All also require secure cookies, CSRF protection for cookie-authenticated state changes, controlled errors, access/ownership checks, relational integration tests, CI, deployment, and executed evidence for every mandatory acceptance criterion.

---

## 3. Profile A — Controller-Centered

**Short Description:** Controllers-only.

### UML responsibility and dependency diagram

```mermaid
classDiagram
	direction TB
	class ReactClient {
		<<component>>
	}
	class AuthController {
		<<controller>>
		+SignIn()
		+SignOut()
	}
	class EquipmentController {
		<<controller>>
		+SearchEquipment()
		+GetEquipmentDetails()
	}
	class ReservationsController {
		<<controller>>
		+ReserveEquipment()
		+ListMyReservations()
		+GetMyReservation()
		+CancelReservation()
		+ValidateCancelTransition()
	}
	class LendingController {
		<<controller>>
		+ListStaffReservations()
		+GetStaffReservation()
		+RecordPickup()
		+RecordReturn()
		+ValidatePickupReturnTransition()
	}
	class SessionSecurity {
		<<shared infrastructure>>
		+ResolveActor()
		+EnforceCsrf()
	}
	class ReservationWriteSafety {
		<<shared helper>>
		+ProtectSingleActive()
		+PersistWithHistory()
	}
	class CeldDbContext {
		<<EF Core>>
	}
	class RelationalDatabase {
		<<database>>
	}
	class Concurrency {
		<<requirement>>
	}
	class Transition {
		<<requirement>>
	}
	class Transaction {
		<<requirement>>
	}
	ReactClient --> AuthController
	ReactClient --> EquipmentController
	ReactClient --> ReservationsController
	ReactClient --> LendingController
	AuthController --> SessionSecurity
	ReservationsController --> SessionSecurity : actor and owner
	LendingController --> SessionSecurity : staff role
	EquipmentController --> CeldDbContext
	ReservationsController --> CeldDbContext
	LendingController --> CeldDbContext
	ReservationsController --> ReservationWriteSafety
	LendingController --> ReservationWriteSafety
	ReservationWriteSafety --> CeldDbContext
	CeldDbContext --> RelationalDatabase
	ReservationsController ..> Concurrency : availability check
	ReservationWriteSafety ..> Concurrency : race safeguard
	RelationalDatabase ..> Concurrency : provider guarantee
	ReservationsController ..> Transition : cancel guard
	LendingController ..> Transition : pickup return guards
	ReservationWriteSafety ..> Transaction : coordinates history
	CeldDbContext ..> Transaction : atomic SaveChanges
	RelationalDatabase ..> Transaction : atomic commit
```

### Folder structure

```text
server/
├── Controllers/
│   ├── AuthController.cs                 # O01–O02
│   ├── EquipmentController.cs            # O03–O04
│   ├── ReservationsController.cs         # O05–O08; cancel guard
│   └── LendingController.cs              # O09–O12; pickup/return guards
├── Models/
│   ├── EquipmentItem.cs
│   ├── UserAccount.cs
│   ├── Reservation.cs
│   ├── HistoryEvent.cs
│   └── ReservationStatus.cs
├── Contracts/
│   ├── EquipmentResponse.cs
│   ├── ReservationRequest.cs
│   └── ReservationResponse.cs
├── Data/
│   ├── CeldDbContext.cs
│   ├── SeedData.cs
│   └── Migrations/
├── Infrastructure/
│   ├── SessionSecurity.cs
│   ├── ReservationWriteSafety.cs
│   └── ErrorHandling.cs
└── Program.cs
```

**Ownership:** Controllers own HTTP handling and workflow logic, including role/ownership decisions and legal cancellation/pickup/return state checks. `ReservationWriteSafety` centralizes only the shared write-integrity techniques: protection against a second active reservation and the orchestration of state/history persistence. The **relational provider** supplies the final concurrent-write guarantee and atomic commit. This helper is an *illustrative* addition, not a mandatory class name.

**Testing emphasis:** API integration tests plus direct persisted-state inspection.

**Risk to investigate:** duplicated legal-transition logic among controllers and hard-to-isolate controller tests.

---

## 4. Profile B — Central Application Service

**Short Description:** Controllers and central application service.

### UML responsibility and dependency diagram

```mermaid
classDiagram
	direction TB
	class ReactClient {
		<<component>>
	}
	class AuthController {
		<<controller>>
		+SignIn()
		+SignOut()
	}
	class EquipmentController {
		<<controller>>
		+SearchEquipment()
		+GetEquipmentDetails()
	}
	class ReservationsController {
		<<controller>>
		+ReserveEquipment()
		+ListMyReservations()
		+GetMyReservation()
		+CancelReservation()
	}
	class LendingController {
		<<controller>>
		+ListStaffReservations()
		+GetStaffReservation()
		+RecordPickup()
		+RecordReturn()
	}
	class CeldApplicationService {
		<<central service>>
		+SearchEquipment()
		+GetEquipmentDetails()
		+ReserveEquipment()
		+ListMyReservations()
		+GetMyReservation()
		+CancelReservation()
		+ListStaffReservations()
		+GetStaffReservation()
		+RecordPickup()
		+RecordReturn()
		+ProtectSingleActive()
		+ValidateLegalTransition()
		+PersistWithHistory()
	}
	class SessionSecurity {
		<<shared infrastructure>>
		+ResolveActor()
		+EnforceCsrf()
	}
	class CeldDbContext {
		<<EF Core>>
	}
	class RelationalDatabase {
		<<database>>
	}
	class Concurrency {
		<<requirement>>
	}
	class Transition {
		<<requirement>>
	}
	class Transaction {
		<<requirement>>
	}
	ReactClient --> AuthController
	ReactClient --> EquipmentController
	ReactClient --> ReservationsController
	ReactClient --> LendingController
	AuthController --> SessionSecurity
	EquipmentController --> CeldApplicationService
	ReservationsController --> CeldApplicationService
	LendingController --> CeldApplicationService
	CeldApplicationService --> SessionSecurity : actor owner staff
	CeldApplicationService --> CeldDbContext
	CeldDbContext --> RelationalDatabase
	CeldApplicationService ..> Concurrency : check and coordinate
	RelationalDatabase ..> Concurrency : provider guarantee
	CeldApplicationService ..> Transition : validates transitions
	CeldApplicationService ..> Transaction : pairs state and event
	CeldDbContext ..> Transaction : atomic SaveChanges
	RelationalDatabase ..> Transaction : atomic commit
```

### Folder structure

```text
server/
├── Controllers/
│   ├── AuthController.cs                 # O01–O02
│   ├── EquipmentController.cs            # O03–O04; transport only
│   ├── ReservationsController.cs         # O05–O08; transport only
│   └── LendingController.cs              # O09–O12; transport only
├── Application/
│   ├── ICeldApplicationService.cs        # Optional interface
│   └── CeldApplicationService.cs         # O03–O12; guards BR-RES-002/003/004
├── Models/
│   ├── EquipmentItem.cs
│   ├── UserAccount.cs
│   ├── Reservation.cs
│   ├── HistoryEvent.cs
│   └── ReservationStatus.cs
├── Contracts/
│   ├── EquipmentResponse.cs
│   ├── ReservationRequest.cs
│   └── ReservationResponse.cs
├── Data/
│   ├── CeldDbContext.cs
│   ├── SeedData.cs
│   └── Migrations/
├── Infrastructure/
│   ├── SessionSecurity.cs
│   └── ErrorHandling.cs
└── Program.cs
```

**Ownership:** `CeldApplicationService` now owns all application decision-making and EF Core access. It absorbs the *logical responsibilities* formerly distributed between A's controllers and `ReservationWriteSafety`; it need not contain an identically named helper. Controllers only adapt HTTP requests/responses. EF Core and the provider retain the same final persistence guarantees.

**Testing emphasis:** Service-level unit tests with provider-faithful integration tests.

**Risk to investigate:** a broad service becoming highly coupled to unrelated workflows.

---

## 5. Profile C — Abstraction-Heavy Layering

**Short Description:** Controllers, application services, interfaces, and generic repositories around EF Core.

### UML responsibility and dependency diagram

```mermaid
classDiagram
	direction TB
	class ReactClient {
		<<component>>
	}
	class AuthController {
		<<controller>>
		+SignIn()
		+SignOut()
	}
	class EquipmentController {
		<<controller>>
		+SearchEquipment()
		+GetEquipmentDetails()
	}
	class ReservationsController {
		<<controller>>
		+ReserveEquipment()
		+ListMyReservations()
		+GetMyReservation()
		+CancelReservation()
	}
	class LendingController {
		<<controller>>
		+ListStaffReservations()
		+GetStaffReservation()
		+RecordPickup()
		+RecordReturn()
	}
	class CatalogService {
		<<service>>
		+SearchEquipment()
		+GetEquipmentDetails()
	}
	class ReservationService {
		<<service>>
		+ReserveEquipment()
		+ListMyReservations()
		+GetMyReservation()
		+CancelReservation()
	}
	class LendingService {
		<<service>>
		+ListStaffReservations()
		+GetStaffReservation()
		+RecordPickup()
		+RecordReturn()
	}
	class ReservationTransitionPolicy {
		<<domain policy>>
		+EnsureLegalTransition()
	}
	class IRepository {
		<<interface>>
		+Query()
		+GetById()
		+Add()
	}
	class IReservationRepository {
		<<interface>>
		+FindActiveForItem()
		+LoadForUpdate()
	}
	class IUnitOfWork {
		<<interface>>
		+CommitReservationWithHistory()
	}
	class EfRepositories {
		<<repository implementations>>
	}
	class EfUnitOfWork {
		<<persistence implementation>>
	}
	class SessionSecurity {
		<<shared infrastructure>>
		+ResolveActor()
		+EnforceCsrf()
	}
	class CeldDbContext {
		<<EF Core>>
	}
	class RelationalDatabase {
		<<database>>
	}
	class Concurrency {
		<<requirement>>
	}
	class Transition {
		<<requirement>>
	}
	class Transaction {
		<<requirement>>
	}
	ReactClient --> AuthController
	ReactClient --> EquipmentController
	ReactClient --> ReservationsController
	ReactClient --> LendingController
	AuthController --> SessionSecurity
	EquipmentController --> CatalogService
	ReservationsController --> ReservationService
	LendingController --> LendingService
	ReservationService --> SessionSecurity : actor and ownership
	LendingService --> SessionSecurity : staff role
	CatalogService --> IRepository
	ReservationService --> IReservationRepository
	ReservationService --> IUnitOfWork
	LendingService --> IReservationRepository
	LendingService --> IUnitOfWork
	ReservationService --> ReservationTransitionPolicy
	LendingService --> ReservationTransitionPolicy
	EfRepositories ..|> IRepository
	EfRepositories ..|> IReservationRepository
	EfUnitOfWork ..|> IUnitOfWork
	EfRepositories --> CeldDbContext
	EfUnitOfWork --> CeldDbContext
	CeldDbContext --> RelationalDatabase
	ReservationService ..> Concurrency : checks and coordinates
	IReservationRepository ..> Concurrency : active lookup
	RelationalDatabase ..> Concurrency : provider guarantee
	ReservationTransitionPolicy ..> Transition : legal transition rule
	ReservationService ..> Transaction : coordinates events
	LendingService ..> Transaction : coordinates events
	EfUnitOfWork ..> Transaction : atomic boundary
	CeldDbContext ..> Transaction : atomic SaveChanges
	RelationalDatabase ..> Transaction : atomic commit
```

### Folder structure

```text
server/
├── Controllers/
│   ├── AuthController.cs                 # O01–O02
│   ├── EquipmentController.cs            # O03–O04
│   ├── ReservationsController.cs         # O05–O08
│   └── LendingController.cs              # O09–O12
├── Services/
│   ├── Interfaces/
│   │   ├── ICatalogService.cs
│   │   ├── IReservationService.cs
│   │   └── ILendingService.cs
│   ├── CatalogService.cs                 # O03–O04
│   ├── ReservationService.cs             # O05–O08
│   └── LendingService.cs                 # O09–O12
├── Domain/
│   ├── EquipmentItem.cs
│   ├── UserAccount.cs
│   ├── Reservation.cs
│   ├── HistoryEvent.cs
│   ├── ReservationStatus.cs
│   └── ReservationTransitionPolicy.cs   # BR-RES-003
├── Repositories/
│   ├── Interfaces/
│   │   ├── IRepository.cs
│   │   ├── IReservationRepository.cs
│   │   └── IUnitOfWork.cs
│   ├── EfRepository.cs
│   ├── ReservationRepository.cs          # Active lookup; provider-safe writes
│   └── EfUnitOfWork.cs                   # BR-RES-004 transaction boundary
├── Contracts/
│   ├── EquipmentResponse.cs
│   ├── ReservationRequest.cs
│   └── ReservationResponse.cs
├── Data/
│   ├── CeldDbContext.cs
│   ├── SeedData.cs
│   └── Migrations/
├── Infrastructure/
│   ├── SessionSecurity.cs
│   └── ErrorHandling.cs
└── Program.cs
```

**Ownership:** The API controllers handle HTTP; `ReservationService` and `LendingService` orchestrate decisions; `ReservationTransitionPolicy` centralizes transitions; repository interfaces/implementations own retrieval and guarded data access; `EfUnitOfWork` coordinates atomic persistence for transactions, using EF Core. **Concurrency is not implemented by `IUnitOfWork` alone:** the service, repository, and provider-backed database guarantee cooperate. `IUnitOfWork` is therefore **not the equivalent** of A's complete `ReservationWriteSafety` helper.

**Testing emphasis:** Layer/contract tests, alongside provider-faithful concurrency and atomic-history tests.

**Risk to investigate:** redundant abstractions around EF Core or interfaces that hide needed relational operations.

---

## 6. Profile D — Feature-Focused Modularity

**Short Description:** Separate Catalog, Student Reservations, and Staff Lending into feature areas, with feature-oriented commands/handlers and explicit shared invariant/transaction boundaries. Feature folders are **ownership boundaries**, not merely renamed versions of C's global technical layers.

### UML responsibility and dependency diagram

```mermaid
classDiagram
	direction TB
	class ReactClient {
		<<component>>
	}
	class AuthFeature {
		<<feature>>
		+SignIn()
		+SignOut()
	}
	class CatalogFeature {
		<<feature>>
		+SearchEquipment()
		+GetEquipmentDetails()
	}
	class StudentReservationFeature {
		<<feature handlers>>
		+ReserveEquipment()
		+ListMyReservations()
		+GetMyReservation()
		+CancelReservation()
	}
	class StaffLendingFeature {
		<<feature handlers>>
		+ListStaffReservations()
		+GetStaffReservation()
		+RecordPickup()
		+RecordReturn()
	}
	class ReservationIntegrity {
		<<narrow shared component>>
		+ProtectSingleActive()
		+EnsureLegalTransition()
		+PersistWithHistory()
	}
	class SessionSecurity {
		<<shared infrastructure>>
		+ResolveActor()
		+EnforceCsrf()
	}
	class CeldDbContext {
		<<EF Core>>
	}
	class RelationalDatabase {
		<<database>>
	}
	class Concurrency {
		<<requirement>>
	}
	class Transition {
		<<requirement>>
	}
	class Transaction {
		<<requirement>>
	}
	ReactClient --> AuthFeature
	ReactClient --> CatalogFeature
	ReactClient --> StudentReservationFeature
	ReactClient --> StaffLendingFeature
	AuthFeature --> SessionSecurity
	StudentReservationFeature --> SessionSecurity : actor and owner
	StaffLendingFeature --> SessionSecurity : staff role
	CatalogFeature --> CeldDbContext
	StudentReservationFeature --> CeldDbContext
	StaffLendingFeature --> CeldDbContext
	StudentReservationFeature --> ReservationIntegrity
	StaffLendingFeature --> ReservationIntegrity
	ReservationIntegrity --> CeldDbContext
	CeldDbContext --> RelationalDatabase
	ReservationIntegrity ..> Concurrency : shared race safeguard
	StudentReservationFeature ..> Concurrency : reserve decision
	RelationalDatabase ..> Concurrency : provider guarantee
	ReservationIntegrity ..> Transition : transition guard
	ReservationIntegrity ..> Transaction : state and event
	CeldDbContext ..> Transaction : atomic SaveChanges
	RelationalDatabase ..> Transaction : atomic commit
```

### Folder structure

```text
server/
├── Features/
│   ├── Authentication/
│   │   ├── AuthEndpoints.cs              # O01–O02
│   │   └── SessionHandlers.cs
│   ├── Catalog/
│   │   ├── CatalogEndpoints.cs           # O03–O04
│   │   ├── SearchEquipmentHandler.cs
│   │   └── GetEquipmentDetailsHandler.cs
│   ├── StudentReservations/
│   │   ├── StudentReservationEndpoints.cs # O05–O08
│   │   ├── ReserveEquipmentHandler.cs
│   │   ├── ListMyReservationsHandler.cs
│   │   ├── GetMyReservationHandler.cs
│   │   └── CancelReservationHandler.cs
│   └── StaffLending/
│       ├── StaffLendingEndpoints.cs      # O09–O12
│       ├── ListStaffReservationsHandler.cs
│       ├── GetStaffReservationHandler.cs
│       ├── RecordPickupHandler.cs
│       └── RecordReturnHandler.cs
├── Shared/
│   ├── ReservationIntegrity.cs           # BR-RES-002/003/004
│   ├── SessionSecurity.cs
│   └── ErrorHandling.cs
├── Domain/
│   ├── EquipmentItem.cs
│   ├── UserAccount.cs
│   ├── Reservation.cs
│   ├── HistoryEvent.cs
│   └── ReservationStatus.cs
├── Data/
│   ├── CeldDbContext.cs
│   ├── SeedData.cs
│   └── Migrations/
└── Program.cs
```

**Ownership:** Each feature owns its endpoint adapters and use-case handlers. The narrowly scoped `ReservationIntegrity` component owns **shared invariants and transaction coordination**, so the student and staff features do not implement incompatible lifecycle rules. This helper is *not* a broad all-use-case service: catalog queries, history views, and staff queues remain feature-owned. The relational database remains the last line of defense for competing reservations and atomic commits.

**Testing emphasis:** Feature tests and cross-feature integration.

**Risk to investigate:** features reaching across boundaries or evolving a supposedly narrow integrity component into a central application service.

---

## 7. Profile E — Data-First CRUD

**Short Description:** Organize around Equipment Item, Reservation, and History data operations, with explicit authorized lifecycle commands.

### UML responsibility and dependency diagram

```mermaid
classDiagram
	direction TB
	class ReactClient {
		<<component>>
	}
	class AuthEndpoints {
		<<HTTP adapter>>
		+SignIn()
		+SignOut()
	}
	class EquipmentEndpoints {
		<<HTTP adapter>>
		+SearchEquipment()
		+GetEquipmentDetails()
	}
	class ReservationEndpoints {
		<<HTTP adapter>>
		+ReserveEquipment()
		+ListMyReservations()
		+GetMyReservation()
		+CancelReservation()
	}
	class LendingEndpoints {
		<<HTTP adapter>>
		+ListStaffReservations()
		+GetStaffReservation()
		+RecordPickup()
		+RecordReturn()
	}
	class ItemData {
		<<entity data operations>>
		+SearchEquipment()
		+GetEquipmentDetails()
		+CheckAvailability()
	}
	class ReservationData {
		<<entity data operations>>
		+ReserveEquipment()
		+ListMyReservations()
		+GetMyReservation()
		+CancelReservation()
		+ListStaffReservations()
		+GetStaffReservation()
		+RecordPickup()
		+RecordReturn()
		+ProtectSingleActive()
		+EnsureLegalTransition()
		+CommitWithHistory()
	}
	class HistoryData {
		<<entity data operations>>
		+AppendHistoryEvent()
		+GetHistory()
	}
	class SessionSecurity {
		<<shared infrastructure>>
		+ResolveActor()
		+EnforceCsrf()
	}
	class CeldDbContext {
		<<EF Core>>
	}
	class RelationalDatabase {
		<<database>>
	}
	class Concurrency {
		<<requirement>>
	}
	class Transition {
		<<requirement>>
	}
	class Transaction {
		<<requirement>>
	}
	ReactClient --> AuthEndpoints
	ReactClient --> EquipmentEndpoints
	ReactClient --> ReservationEndpoints
	ReactClient --> LendingEndpoints
	AuthEndpoints --> SessionSecurity
	EquipmentEndpoints --> ItemData
	ReservationEndpoints --> ReservationData
	LendingEndpoints --> ReservationData
	ReservationData --> SessionSecurity : actor owner staff
	ReservationData --> ItemData : availability
	ReservationData --> HistoryData : in same transaction
	ItemData --> CeldDbContext
	ReservationData --> CeldDbContext
	HistoryData --> CeldDbContext
	CeldDbContext --> RelationalDatabase
	ReservationData ..> Concurrency : guards active records
	RelationalDatabase ..> Concurrency : provider guarantee
	ReservationData ..> Transition : authorized transitions
	ReservationData ..> Transaction : coordinates writes
	HistoryData ..> Transaction : adds history event
	CeldDbContext ..> Transaction : atomic SaveChanges
	RelationalDatabase ..> Transaction : atomic commit
```

### Folder structure

```text
server/
├── Api/
│   ├── AuthEndpoints.cs                 # O01–O02
│   ├── EquipmentEndpoints.cs            # O03–O04
│   ├── ReservationEndpoints.cs          # O05–O08
│   └── LendingEndpoints.cs              # O09–O12
├── Data/
│   ├── CeldDbContext.cs
│   ├── Items/
│   │   ├── EquipmentItem.cs
│   │   └── ItemData.cs                   # O03–O04 and availability
│   ├── Reservations/
│   │   ├── Reservation.cs
│   │   ├── ReservationStatus.cs
│   │   └── ReservationData.cs            # O05–O12; BR-RES-002/003/004
│   ├── History/
│   │   ├── HistoryEvent.cs
│   │   └── HistoryData.cs                # Event append and reads
│   ├── UserAccount.cs
│   ├── SeedData.cs
│   └── Migrations/
├── Contracts/
│   ├── EquipmentResponse.cs
│   ├── ReservationRequest.cs
│   └── ReservationResponse.cs
├── Infrastructure/
│   ├── SessionSecurity.cs
│   └── ErrorHandling.cs
└── Program.cs
```

**Ownership:** `ReservationData` owns reservation-centric reads and *explicit authorized* lifecycle operations; `ItemData` owns item-oriented reads; `HistoryData` owns history retrieval/append mechanics. A status setter or unrestricted CRUD `Update()` exposed to HTTP would **not** satisfy the SRS. Reservation and history changes share the **same `CeldDbContext`/transaction**, not separate independent saves. The database handles its final guarantees.

**Testing emphasis:** Persisted data-state, transition and API negative-path tests.

**Risk to investigate:** business invariants becoming tangled with persistence functions, or generic CRUD endpoints bypassing lifecycle authorization.

---

## 8. Profile F — Deliberately Minimal Design

**Short Description:** Start with small direct handlers and few abstractions. The example below uses ASP.NET Core Minimal APIs because they fit that intent, but the original protocol does **not** require Minimal APIs or forbid controller-based direct handlers.

### UML responsibility and dependency diagram

```mermaid
classDiagram
	direction TB
	class ReactClient {
		<<component>>
	}
	class AuthHandlers {
		<<Minimal API delegates>>
		+SignIn()
		+SignOut()
	}
	class EquipmentHandlers {
		<<Minimal API delegates>>
		+SearchEquipment()
		+GetEquipmentDetails()
	}
	class ReservationHandlers {
		<<Minimal API delegates>>
		+ReserveEquipment()
		+ListMyReservations()
		+GetMyReservation()
		+CancelReservation()
	}
	class LendingHandlers {
		<<Minimal API delegates>>
		+ListStaffReservations()
		+GetStaffReservation()
		+RecordPickup()
		+RecordReturn()
	}
	class SessionSecurity {
		<<shared infrastructure>>
		+ResolveActor()
		+EnforceCsrf()
	}
	class CeldDbContext {
		<<EF Core>>
	}
	class RelationalDatabase {
		<<database>>
	}
	class Concurrency {
		<<requirement>>
	}
	class Transition {
		<<requirement>>
	}
	class Transaction {
		<<requirement>>
	}
	ReactClient --> AuthHandlers
	ReactClient --> EquipmentHandlers
	ReactClient --> ReservationHandlers
	ReactClient --> LendingHandlers
	AuthHandlers --> SessionSecurity
	ReservationHandlers --> SessionSecurity : actor and owner
	LendingHandlers --> SessionSecurity : staff role
	EquipmentHandlers --> CeldDbContext
	ReservationHandlers --> CeldDbContext
	LendingHandlers --> CeldDbContext
	CeldDbContext --> RelationalDatabase
	ReservationHandlers ..> Concurrency : guard reservation
	RelationalDatabase ..> Concurrency : provider guarantee
	ReservationHandlers ..> Transition : cancel guard
	LendingHandlers ..> Transition : pickup return guards
	ReservationHandlers ..> Transaction : reservation event pair
	LendingHandlers ..> Transaction : status event pairs
	CeldDbContext ..> Transaction : atomic SaveChanges
	RelationalDatabase ..> Transaction : atomic commit
```

### Folder structure

```text
server/
├── Program.cs                         # Maps O01–O12; direct handlers
├── Models/
│   ├── EquipmentItem.cs
│   ├── UserAccount.cs
│   ├── Reservation.cs
│   ├── HistoryEvent.cs
│   └── ReservationStatus.cs
├── Contracts/
│   ├── EquipmentResponse.cs
│   ├── ReservationRequest.cs
│   └── ReservationResponse.cs
├── Data/
│   ├── CeldDbContext.cs
│   ├── SeedData.cs
│   └── Migrations/
└── Infrastructure/
    ├── SessionSecurity.cs
    └── ErrorHandling.cs
```

The `AuthHandlers`, `EquipmentHandlers`, `ReservationHandlers`, and `LendingHandlers` diagram nodes represent **sets of route delegates inside `Program.cs`**, not required separate classes or files. Students may later move registrations into small endpoint extension methods without fundamentally changing this profile.

**Ownership:** Each direct handler combines HTTP handling, relevant authorization/ownership decisions, business-rule checks, and EF Core access. Reservation handlers enforce reservation exclusivity and cancellation rules; staff handlers enforce pickup/return rules; each write handler coordinates its change and history within one atomic save. The database still supplies provider-backed exclusivity and atomic commits.

**Testing emphasis:** End-to-end and relational integration, with targeted units where useful.

**Risk to investigate:** repeated guards and growing endpoint bodies; extraction is evidence-driven rather than assumed at the outset.

---

## 9. Responsibility relocation across profiles

### Where all twelve logical operations appear

| Operation group | A | B | C | D | E | F |
|---|---|---|---|---|---|---|
| O01–O02 | Auth controller | Auth controller | Auth controller | Auth feature | Auth endpoints | Auth delegates |
| O03–O04 | Equipment controller | Controller → central service | Controller → catalog service | Catalog feature | API → `ItemData` | Equipment delegates |
| O05–O08 | Reservations controller | Controller → central service | Controller → reservation service | Student-reservations feature | API → `ReservationData` | Reservation delegates |
| O09–O12 | Lending controller | Controller → central service | Controller → lending service | Staff-lending feature | API → `ReservationData` | Lending delegates |

## 10. Common SRS evidence checkpoints

These are identical across the six profiles, regardless of the additional test emphasis assigned by the experiment protocol.

**Checkpoints**: equipment discovery, auth and session, reservation exclusivity, legal transitions, atomic history, user interface, tests and traceability, reproducibility and delivery, and performance.

### Architectural consistency checks for reviews

1. Trace reservation from React through handler, business decision, database concurrency protection, reservation insert, history insert, and response; identify exactly which node owns each step.
2. Trace **GetMyReservation** and **GetStaffReservation** should produce different result sets.
3. Rejected or repeated transitions must not create success history events.

## 11. Discussion — simplicity, responsibility separation, and verification

This discussion compares the **illustrative starting structures** from §§3–8 against the **same CELD SRS**. It does not establish a winner. A team may revise its starting architecture with a justified ADR.

#### Question 1 — For each use case, who owns transport, business decisions, persistence, concurrency, and history atomicity, and why?

For each use case (UC-001–UC-005), trace the request from the client to the database and back. Identify which components handle HTTP communication, enforce business rules and authorization, access the database, prevent conflicting operations, and ensure that state changes and history events are saved atomically. Distinguish between components that make decisions, coordinate operations, and guarantee data integrity. Remember that not every concern applies to every use case. Explain **why each responsibility belongs where it does**, what advantages and disadvantages this creates, and support your explanation with actual code.

#### Question 2 — What is the smallest architecture that can correctly implement and verify the SRS?

F's direct handlers with EF Core and common session/security infrastructure; A's direct controllers are a similarly small alternative. The smallest **folder tree** is not necessarily the smallest total engineering effort: a brief handler may demand more integration-test setup, contain duplicated safeguards, or become expensive to change. Correctness must be measured by the SRS acceptance criteria, not assumed from code brevity.

#### Question 3 — At what point does a separation of responsibilities pay for itself?

Do **not** treat a new class, layer, contract, or abstraction as intrinsically beneficial. It pays for itself when it offers understandability, maintainability, and reuse; it could also pay for itself by removing a *concrete* cost or risk that would otherwise appear in the CELD implementation.

Another useful check is **change impact** for a defect correction or requirement change. Count files changed, duplicated logic removed, additional wiring required, regression tests that fail, and time to diagnose. The right amount of separation is the amount that reduces that cost **without hiding the behavior that matters**.

#### Question 4 — Does a profile simplify verification of important behavior or mainly make isolated tests easier to write?

Distinguish **test isolation** (what can be called without HTTP or DB), **diagnostic precision** (how narrowly a failed test identifies the defect), and **verification strength** (whether the test really exercises the required behavior and persistence semantics). More layers often increase the first two. They do **not** automatically increase the third.

### 11.1 Profile advantages, disadvantages, and likely educational trade-offs

| Profile | Advantages in a small CELD | Disadvantages / likely failure modes | Main question to investigate |
|---|---|---|---|
| **A — Controller-centered** | Few layers; easy request-to-DB trace; a narrowly shared integrity helper can prevent duplication without full services | Controllers may mix transport/authorization/business/data concerns; difficult isolated tests; duplicated transition rules if helper remains too narrow | When does a controller become too large, and would a targeted extraction help? |
| **B — Central service** | Thin controllers; one recognizable owner of business decisions and write coordination; service-level tests accessible | One broad service can become a high-coupling change hotspot; direct EF dependency may still demand DB/provider testing; extra indirection for simple reads | Does the central service reduce duplication more than it increases coupling? |
| **C — Abstraction-heavy layering** | Explicit transport/business/persistence boundaries; small policy tests; clear interface contracts; useful illustration of layered SoC | More interfaces, files, wiring, and cross-layer tracing; generic EF repositories and custom UoW may be redundant or conceal provider capabilities | Are these additional abstractions justified by concrete CELD change/test pressures? |
| **D — Feature-focused** | Catalog, student reservation, and staff lending ownership is visible; changes can remain local; direct EF access avoids compulsory horizontal abstractions | Shared reservation integrity must be coordinated; features may couple indirectly through DB; overgrown shared component defeats modularity | Does feature organization localize changes without duplicating invariants? |
| **E — Data-first CRUD** | Straight mapping of simple requirements to Item/Reservation/History operations; persisted-state and transition checks are natural | Business/authorization rules can become entangled with data components; unconstrained CRUD helpers risk bypassing permitted lifecycle | Can data-oriented APIs keep lifecycle commands explicit and protected? |
| **F — Deliberately minimal** | Very low initial ceremony; direct request-to-DB trace; few concepts to learn | Can grow long handlers and duplicated guards; localized unit testing may be awkward; no built-in pressure to share rules early | When does another abstraction become worth its cost? |

The entries describe **expected tendencies**, not intrinsic outcomes. For this SRS, C is not automatically the most maintainable, nor are A/F automatically least testable. D and E may be similarly compact but optimize different *organizing principles*: feature ownership versus entity/data operations.

**Discussion synthesis:** CELD's limited scope makes simple controllers, minimal handlers, or modest feature modules credible starting designs. Separating services, domain policies, and repositories may improve test isolation and change boundaries, but layering also creates code and coordination costs that this product may not justify. Because CELD's hardest obligations involve security, concurrency, and transactional history, **integration evidence against authoritative persistence is indispensable for all six profiles**. The central educational question is not “Which profile has the most layers?” but “Which design makes the required behavior easiest to understand, change, and *reliably verify* at acceptable cost?”
