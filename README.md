# ClinicBooking API 🏥

A professional **clinic & doctor appointment booking** Web API built with **.NET 10**,
**Clean Architecture** and **CQRS (MediatR)**.

Patients register, browse doctors by specialization, check a doctor's daily schedule and
book appointments. The system prevents double booking, respects each doctor's weekly
working windows, and gives doctors/admins full control over the appointment lifecycle
(confirm → complete / no-show / cancel / reschedule).

---

## ✨ Features

- **Clean Architecture** — Domain / Application / Infrastructure / API, dependencies point inward only
- **CQRS with MediatR** — every use case is a Command or Query with its own handler
- **Pipeline behaviors** — FluentValidation validation + request logging on every request
- **Result pattern** — expected failures return typed `Error`s, mapped to HTTP status codes in one place
- **JWT authentication** with role-based authorization policies (`Admin`, `Doctor`, `Patient`)
- **PBKDF2-SHA256 password hashing** (BCL only, constant-time verification)
- **EF Core** with Fluent API configurations; provider switchable: **SQL Server / SQLite / InMemory**
- **Double-booking prevention** + doctor availability (weekly schedule windows) + patient overlap checks
- **Pagination, searching, filtering and sorting** on the doctors list
- **Swagger / OpenAPI** with JWT bearer support, **health check** endpoint, CORS
- **Global exception handling** returning RFC 7807 `ProblemDetails` JSON
- **Seed data** — admin account, specializations and sample doctors with schedules
- **Unit tests** (xUnit) covering the core booking rules
- **Docker** + `docker-compose.yml` (API + SQL Server)

## 🏗️ Architecture

```mermaid
flowchart TD
    API["ClinicBooking.Api<br/>Controllers · JWT · Swagger · Middleware"]
    APP["ClinicBooking.Application<br/>CQRS handlers · Validators · DTOs · Interfaces"]
    INF["ClinicBooking.Infrastructure<br/>EF Core · Repositories · JWT · Hashing · Seed"]
    DOM["ClinicBooking.Domain<br/>Entities · Enums · Result · Domain rules"]

    API --> APP
    API --> INF
    INF --> APP
    APP --> DOM
    INF --> DOM
```

```
ClinicBooking/
├── src/
│   ├── ClinicBooking.Domain/          # Entities, enums, Result pattern, domain exceptions
│   ├── ClinicBooking.Application/     # CQRS features (Auth, Doctors, Patients,
│   │                                  #   Specializations, Appointments), behaviors, interfaces
│   ├── ClinicBooking.Infrastructure/  # EF Core DbContext + configurations, repositories,
│   │                                  #   Unit of Work, JWT generator, password hasher, seed
│   └── ClinicBooking.Api/             # Thin controllers, middleware, Program.cs (DI per layer)
└── tests/
    └── ClinicBooking.UnitTests/       # xUnit tests for handlers & business rules
```

**Dependency rule:** the Domain knows nothing; Application depends only on Domain;
Infrastructure implements Application interfaces; the API composes everything.
Business rules that must never be broken (e.g. "a completed appointment cannot be
cancelled") live inside the entities themselves.

## 🛠️ Tech Stack

| Area | Technology |
|---|---|
| Runtime | .NET 10 / ASP.NET Core Web API |
| Architecture | Clean Architecture + CQRS |
| Mediator | MediatR |
| Validation | FluentValidation |
| ORM | Entity Framework Core 10 |
| Database | SQL Server (SQLite / InMemory switchable) |
| Auth | JWT Bearer, role policies |
| Docs | Swagger (Swashbuckle) |
| Tests | xUnit |

## 🚀 Getting Started

### Option A — zero setup (SQLite, default)

```bash
dotnet run --project src/ClinicBooking.Api
```

Then open Swagger UI at `https://localhost:<port>/swagger`
(the exact URL is printed in the console). The database file and seed data
are created automatically on first run.

### Option B — Docker (API + SQL Server)

```bash
docker compose up --build
```

API: `http://localhost:8080` · Swagger: `http://localhost:8080/swagger` ·
Health: `http://localhost:8080/health`

### Option C — SQL Server locally

Set in `src/ClinicBooking.Api/appsettings.json`:

```json
"Database": { "Provider": "SqlServer" },
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=ClinicBookingDb;Trusted_Connection=True;TrustServerCertificate=True"
}
```

For production, use EF Core migrations instead of `EnsureCreated`:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate \
  --project src/ClinicBooking.Infrastructure \
  --startup-project src/ClinicBooking.Api
dotnet ef database update \
  --project src/ClinicBooking.Infrastructure \
  --startup-project src/ClinicBooking.Api
```

> ⚠️ **Security:** the JWT key in `appsettings.json` is a clearly marked
> **development placeholder**. Override it with a real secret via environment
> variables (`Jwt__Key`) or user-secrets before deploying anywhere.

## 🔑 Seeded Accounts

| Role | Email | Password |
|---|---|---|
| Admin | `admin@clinic.local` | `Admin123!` |
| Doctor | `dr.sara@clinic.local` | `Doctor123!` |
| Doctor | `dr.omar@clinic.local` | `Doctor123!` |
| Doctor | `dr.mona@clinic.local` | `Doctor123!` |

Sample doctors work Sunday–Thursday, 09:00–13:00 and 17:00–20:00 (UTC), 30-minute slots.
Patients self-register via `POST /api/auth/register`.

## 📡 API Endpoints

| Method | Endpoint | Auth | Description |
|---|---|---|---|
| POST | `/api/auth/register` | Anonymous | Register a patient, returns JWT |
| POST | `/api/auth/login` | Anonymous | Login, returns JWT |
| GET | `/api/specializations` | Anonymous | List specializations |
| GET | `/api/specializations/{id}` | Anonymous | Get specialization |
| POST | `/api/specializations` | Admin | Create specialization |
| PUT | `/api/specializations/{id}` | Admin | Update specialization |
| DELETE | `/api/specializations/{id}` | Admin | Delete specialization (if no doctors) |
| GET | `/api/doctors?search=&specializationId=&sortBy=name\|fee\|experience&pageNumber=1&pageSize=10` | Anonymous | List doctors (paged) |
| GET | `/api/doctors/{id}` | Anonymous | Get doctor |
| GET | `/api/doctors/{id}/schedule?date=2027-01-05` | Anonymous | Working windows + booked slots for a day |
| POST | `/api/doctors` | Admin | Create doctor account + profile |
| POST | `/api/doctors/{id}/schedules` | Admin | Add weekly working window |
| GET | `/api/patients/me` | Patient | My profile |
| PUT | `/api/patients/me` | Patient | Update my profile |
| POST | `/api/appointments` | Patient | Book an appointment |
| GET | `/api/appointments/my?status=&pageNumber=1&pageSize=10` | Any role | My appointments (admin: all) |
| GET | `/api/appointments/{id}` | Owner/Doctor/Admin | Get appointment |
| POST | `/api/appointments/{id}/cancel` | Owner/Doctor/Admin | Cancel appointment |
| POST | `/api/appointments/{id}/reschedule` | Owner/Doctor/Admin | Reschedule (back to Pending) |
| POST | `/api/appointments/{id}/confirm` | Doctor/Admin | Confirm appointment |
| POST | `/api/appointments/{id}/complete` | Doctor/Admin | Complete appointment |
| POST | `/api/appointments/{id}/no-show` | Doctor/Admin | Mark patient as no-show |
| GET | `/health` | Anonymous | Health check |

All appointment times are **UTC** (`startAtUtc`, ISO 8601).

### Example flow

```bash
# 1) Register a patient
curl -X POST http://localhost:8080/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"patient@test.local","password":"Patient123!","fullName":"Test Patient"}'

# 2) List doctors (copy a doctor id)
curl "http://localhost:8080/api/doctors?pageNumber=1&pageSize=10"

# 3) Book (use the token from step 1)
curl -X POST http://localhost:8080/api/appointments \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"doctorId":"<doctor-id>","startAtUtc":"2027-01-05T10:00:00Z","durationMinutes":30,"reason":"Checkup"}'
```

## 🧠 Design Decisions

- **CQRS** separates writes (Commands) from reads (Queries); each use case is a small,
  testable handler instead of a fat service class.
- **Result pattern** instead of exceptions for expected failures (not found, conflict,
  forbidden...). Controllers map `Error.Code` → HTTP status in one base class.
- **Validation behavior** runs FluentValidation before every handler, so handlers
  only contain business logic.
- **Domain-guarded transitions**: `Appointment.Confirm()/Cancel()/Complete()` throw a
  `DomainException` on invalid state changes — the rule cannot be bypassed.
- **Manual DTO mapping** (extension methods) keeps dependencies minimal and mapping explicit.
- **`IApplicationDbContext`** abstracts persistence for handlers; a generic
  `Repository<T>` + `UnitOfWork` are also provided for simple CRUD scenarios.
- **Provider switch** (`Database:Provider`) lets the same code run on SQL Server in
  production and SQLite/InMemory for local development and tests.

## ✅ Tests

```bash
dotnet test
```

Covers: successful booking, double-booking rejection, past-date rejection,
outside-working-hours rejection, cancel rules (including slot freeing),
register/login, duplicate specialization, validators and the appointment state machine.

## 🗺️ Roadmap

- Refresh tokens & email confirmation
- Doctor ratings/reviews and search by availability
- Notifications (email/SMS) on booking changes
- Integration tests with `WebApplicationFactory`
- CI pipeline (GitHub Actions)

---

Built as a portfolio project demonstrating advanced .NET concepts:
Clean Architecture, CQRS, MediatR pipeline behaviors, FluentValidation,
EF Core, JWT security and the Result pattern.

## 🖥️ Frontend (Angular)

An Angular 22 frontend lives in [`frontend/`](frontend/README.md): landing page,
doctor search/booking, patient appointments, doctor/admin management and an
admin panel. Run the API, then `cd frontend && npm install && npm start`
(http://localhost:4200). Deployment notes for MonsterASP.NET (IIS) are in
[`frontend/README.md`](frontend/README.md).
