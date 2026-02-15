# Clinic POS — Multi-Tenant Beauty Clinic Platform

## Architecture Overview

A multi-tenant, multi-branch B2B system for beauty clinics built with:

- **Backend**: .NET 10 / C# Web API with EF Core
- **Frontend**: Next.js 14 with Tailwind CSS
- **Database**: PostgreSQL 16
- **Cache**: Redis 7
- **Messaging**: RabbitMQ 3

### Tenant Isolation Strategy

```
┌─────────────┐     ┌───────────────┐     ┌──────────────┐
│   Frontend   │────▶│   Backend API  │────▶│  PostgreSQL   │
│   Next.js    │     │   .NET 10      │     │  (Filtered)   │
└─────────────┘     └───────┬───────┘     └──────────────┘
                            │
                    ┌───────┴───────┐
                    │  JWT Token     │
                    │  TenantId      │
                    │  Role          │
                    │  BranchIds     │
                    └───────────────┘
```

1. **TenantId Derivation**: Extracted from JWT claims on every request via `TenantMiddleware`
2. **Data Access Enforcement**: EF Core global query filters automatically append `WHERE TenantId = @current` to ALL queries on Patient, Branch, User, Appointment entities
3. **Prevention of Missing Filters**: The global query filter is configured in `ClinicDbContext.OnModelCreating()` — it cannot be accidentally bypassed unless `IgnoreQueryFilters()` is explicitly called (only used in login and seeder)
4. **Cache Isolation**: All Redis cache keys are prefixed with `tenant:{tenantId}:` to prevent cross-tenant data leakage

### Domain Model

```
Tenant (1) ──▶ (N) Branch
Tenant (1) ──▶ (N) Patient
Tenant (1) ──▶ (N) User
User   (N) ◀──▶ (N) Branch  (via UserBranch)
Patient(1) ──▶ (N) Appointment
Branch (1) ──▶ (N) Appointment
Patient(N) ──▶ (1) Branch   (PrimaryBranchId, optional)
```

**Design Choice — `PrimaryBranchId`**: Instead of a separate mapping table, patients have an optional `PrimaryBranchId`. This is simpler for v1 and avoids over-engineering. A separate `PatientBranch` table can be added later if patients need to track visits across multiple branches.

### Branch-Level Data Enforcement

Beyond tenant isolation, the system enforces **branch-level data scoping** based on user role:

| Role   | Data Visibility                          |
| ------ | ---------------------------------------- |
| Admin  | All branches within the tenant           |
| User   | Only their assigned branches             |
| Viewer | Only their assigned branches (read-only) |

This is enforced **server-side** in all controllers (Patients, Appointments, Dashboard) by extracting the `BranchIds` claim from the JWT and filtering database queries accordingly.

## Sections Implemented

| Section                             | Status      |
| ----------------------------------- | ----------- |
| A — Core Slice (Patient CRUD)       | ✅ Complete |
| B — Authorization & User Management | ✅ Complete |
| C — Appointments + RabbitMQ         | ✅ Complete |
| D — Redis Caching                   | ✅ Complete |
| E — Architecture (in this README)   | ✅ Complete |
| F — Dashboard Summary               | ✅ Complete |

## How to Run

### Prerequisites

- Docker and Docker Compose (Docker Desktop recommended on Windows)

### Quick Start

```bash
# Build and start all services
docker compose up --build

# Or run in detached mode
docker compose up --build -d

# View logs
docker compose logs -f backend

# Stop and remove everything (including database data)
docker compose down -v

# Rebuild only backend after code changes
docker compose down -v && docker compose up --build -d
```

> **Note**: Use `docker compose down -v` to reset the database when rebuilding, as the EF Core migration expects a fresh database.

This starts: PostgreSQL, Redis, RabbitMQ, Backend (port 5000), Frontend (port 3000)

### URLs

| Service             | URL                                  |
| ------------------- | ------------------------------------ |
| Frontend            | http://localhost:3000                |
| Backend API         | http://localhost:5000                |
| Swagger UI          | http://localhost:5000/swagger        |
| RabbitMQ Management | http://localhost:15672 (guest/guest) |

## Environment Variables

See `.env.example` for all configurable values. Copy to `.env` before running.

## Seeded Users

### Tenant 1: Beauty Clinic Bangkok

| Username | Password  | Role   | Branches         |
| -------- | --------- | ------ | ---------------- |
| admin    | admin123  | Admin  | Sukhumvit, Silom |
| staff    | staff123  | User   | Sukhumvit        |
| viewer   | viewer123 | Viewer | Sukhumvit, Silom |

### Tenant 2: Glow Clinic Chiang Mai

| Username | Password  | Role   | Branches         |
| -------- | --------- | ------ | ---------------- |
| admin2   | admin123  | Admin  | Nimman, Old City |
| staff2   | staff123  | User   | Nimman           |
| viewer2  | viewer123 | Viewer | Nimman, Old City |

## API Examples

### Login

```bash
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username": "admin", "password": "admin123"}'
```

### Create Patient (requires token)

```bash
TOKEN="<from_login_response>"
curl -X POST http://localhost:5000/api/patients \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"firstName": "John", "lastName": "Doe", "phoneNumber": "0912345678"}'
```

### List Patients

```bash
curl http://localhost:5000/api/patients \
  -H "Authorization: Bearer $TOKEN"
```

### List Patients (filtered by branch)

```bash
curl "http://localhost:5000/api/patients?branchId=aaaa1111-1111-1111-1111-111111111111" \
  -H "Authorization: Bearer $TOKEN"
```

### Create Appointment

```bash
curl -X POST http://localhost:5000/api/appointments \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"patientId": "<id>", "branchId": "aaaa1111-1111-1111-1111-111111111111", "startAt": "2026-03-01T10:00:00Z"}'
```

### List Appointments

```bash
curl http://localhost:5000/api/appointments \
  -H "Authorization: Bearer $TOKEN"
```

### Dashboard Summary

```bash
curl http://localhost:5000/api/dashboard/summary \
  -H "Authorization: Bearer $TOKEN"
```

## How to Run Tests

### Backend Tests

```bash
cd src/backend
dotnet test
```

### Test Coverage

1. **Tenant Scope Test**: Patient created in Tenant 1 is not visible to Tenant 2
2. **Duplicate Phone Test (same tenant)**: Returns 409 Conflict
3. **Duplicate Phone Test (cross tenant)**: Same phone in different tenants is allowed

## Assumptions & Trade-offs

1. **Simple JWT**: Using server-side token generation (no refresh tokens, no OAuth2) — sufficient for this scope
2. **PrimaryBranchId**: Single branch per patient vs. many-to-many — kept simple for v1
3. **Cache invalidation**: Key-specific invalidation (not pattern-based) due to `IDistributedCache` limitations. Branch-scoped queries bypass cache to avoid cross-role data leakage
4. **RabbitMQ**: Fire-and-forget publisher without outbox pattern — acceptable for v1, would add outbox for production
5. **Auth stubbing**: Using `PasswordHasher<T>` from ASP.NET Identity (real hashing) but simplified JWT flow
6. **No pagination**: Patient/Appointment lists don't paginate — acceptable for demo scope
7. **Branch enforcement via JWT claims**: `BranchIds` stored as comma-separated GUIDs in JWT. This avoids extra DB lookups per request but means branch assignments are fixed until re-login
8. **EF Core code-first migration**: Uses `db.Database.Migrate()` on startup, requiring a fresh database on rebuild (no incremental migrations). For production, use proper migration history
9. **Dashboard queries**: Direct EF Core queries per branch (N+1 pattern). Acceptable for small branch counts; would use raw SQL or materialized views for scale
