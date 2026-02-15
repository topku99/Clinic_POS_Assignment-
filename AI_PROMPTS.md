# AI Prompts Used

## Tool Used

- **Antigravity** (Claude Opus 4.6 with Thinking mode)

## Prompt Strategy

Chain-of-Thought, Phase-by-Phase generation with explicit architecture decisions and verification checkpoints.

## Main Prompt

The primary prompt was structured in 13 phases:

1. **Phase 0**: Architecture reasoning (domain model, tenant isolation, project structure)
2. **Phase 1**: Docker & infrastructure (docker-compose.yml, .env)
3. **Phase 2**: Database entities & DbContext with global query filters
4. **Phase 3**: JWT authentication & authorization policies
5. **Phase 4**: Patient CRUD API with tenant-safe filtering
6. **Phase 5**: Appointment API + RabbitMQ event publishing
7. **Phase 6**: Redis caching with tenant-scoped keys
8. **Phase 7**: User management & data seeder (2 tenants)
9. **Phase 8**: Backend Dockerfile (multi-stage)
10. **Phase 9**: Next.js 14 frontend with Tailwind CSS
11. **Phase 10**: Frontend Dockerfile
12. **Phase 11**: Automated tests (3 tests minimum)
13. **Phase 13**: Verification checklist (real connections to PostgreSQL, Redis, RabbitMQ)

## Key Decisions

### Accepted AI Outputs

- EF Core global query filters for tenant isolation — accepted because it provides automatic, unforgettable tenant filtering
- `PasswordHasher<User>` from ASP.NET Identity — accepted as it provides proper bcrypt-level hashing without external dependencies
- RabbitMQ fire-and-forget publishing — accepted for v1 scope (no outbox needed yet)
- Simple JWT with claims — accepted as it keeps auth simple while still enforcing real permissions

### Iterations Required

1. **Initial requirements analysis** → Created requirements summary with ER diagram and strategic recommendations
2. **Prompt drafting** → Created 13-phase Chain-of-Thought prompt with explicit file-by-file instructions
3. **User feedback round 1** → Updated to: Tailwind CSS (from plain CSS), 2 Tenants in seeder (from 1), added verification checklist
4. **User feedback round 2** → Pinned Next.js to v14, enhanced Tailwind styling guidance, verified frontend→backend API call coverage
5. **Code generation** → Generated all backend and frontend files phase by phase

### Validation Approach

- Mental trace of all imports and dependencies before generating code
- Verification that every frontend page has a working `fetch()` call to the correct backend endpoint
- Ensuring all infrastructure connections (PostgreSQL, Redis, RabbitMQ) use real connections, not mocks
- Fixed GUIDs in seeder for deterministic testing
- Three integration tests covering tenant isolation and data integrity

## Conversation History (AI Chat Sessions)

### Session 1: Initial Project Setup & Code Generation

1. **Requirements analysis** → Created requirements summary with ER diagram and strategic recommendations
2. **Prompt drafting** → Created 13-phase Chain-of-Thought prompt with explicit file-by-file instructions
3. **User feedback round 1** → Updated to: Tailwind CSS (from plain CSS), 2 Tenants in seeder (from 1), added verification checklist
4. **User feedback round 2** → Pinned Next.js to v14, enhanced Tailwind styling guidance, verified frontend→backend API call coverage
5. **Code generation** → Generated all backend and frontend files phase by phase
6. **Docker setup** → Configured docker-compose.yml with PostgreSQL, Redis, RabbitMQ, backend, and frontend containers

### Session 2: Enhancing Appointments & Patient Form

1. Updated Appointments page to display patient and branch **names** instead of raw IDs
2. Modified New Patient form so only Admin users see the branch dropdown selector

### Session 3: Dashboard Summary Page Implementation

1. **Backend**: Added `DashboardSummaryResponse` and `BranchSummary` DTOs in `DTOs.cs`
2. **Backend**: Created `DashboardController.cs` with `GET /api/dashboard/summary` endpoint
   - Queries total patients, total appointments, today's appointments
   - Per-branch breakdown with patient and appointment counts
   - Tenant isolation via JWT `TenantId` claim
3. **Frontend**: Created `/dashboard/page.tsx` with premium dark theme
   - Summary cards (Total Patients, Total Appointments, Today's Appointments)
   - Branch Breakdown table with visual distribution bars
   - Loading indicators and error handling
4. **Navigation**: Updated `Navbar.tsx` with Dashboard as first link, updated root + login redirects
5. **API Verification**: Tested all 7 endpoints (login, dashboard, patients CRUD, appointments CRUD)
6. **Tenant Isolation Verified**: Tenant 1 and Tenant 2 see completely isolated data

### Session 3 (continued): Server-Side Branch Enforcement

1. **Finding**: Staff user (assigned to Sukhumvit Branch only) could see ALL patients across all branches
2. **Fix**: Added `GetUserRole()` and `GetUserBranchIds()` helpers to all controllers
   - `PatientsController`, `AppointmentsController`, `DashboardController` updated
   - `PatientService.ListAsync()` and `AppointmentService.ListAsync()` accept `userBranchIds` parameter
   - Non-Admin users' queries auto-filtered to their assigned branches
3. **Cache fix**: Branch-scoped queries bypass Redis cache to prevent cross-role data leakage
4. **Frontend**: Branch dropdown already correctly uses `user.branches` from login response (pre-filtered)
5. **Documentation**: Updated `README.md` with Docker instructions, Architecture details, and Trade-offs
6. **Documentation**: Updated `AI_PROMPTS.md` with full conversation history
