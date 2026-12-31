<div align="center">

# 🌟 EkubCircle (ዕቁብ)
### Next-Generation Rotating Savings & Credit Association (ROSCA) Digital Ledger

[![.NET 10](https://img.shields.io/badge/.NET%2010-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![PostgreSQL 16](https://img.shields.io/badge/PostgreSQL-16%20%2B%20Npgsql-336791?style=for-the-badge&logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Angular 21](https://img.shields.io/badge/Angular-21.2%20Signals-DD0031?style=for-the-badge&logo=angular&logoColor=white)](https://angular.dev/)
[![TypeScript](https://img.shields.io/badge/TypeScript-5.9-3178C6?style=for-the-badge&logo=typescript&logoColor=white)](https://www.typescriptlang.org/)
[![CI Pipeline](https://img.shields.io/badge/CI-DB%20%E2%80%A2%20API%20%E2%80%A2%20UI%20%E2%80%A2%20Docker-2088FF?style=for-the-badge&logo=githubactions&logoColor=white)](.github/workflows/ci.yml)
[![Vitest](https://img.shields.io/badge/Vitest-51%20Specs%20Passed-6E9F18?style=for-the-badge&logo=vitest&logoColor=white)](https://vitest.dev/)
[![Playwright](https://img.shields.io/badge/Playwright-6%20E2E%20Passed-2EAD33?style=for-the-badge&logo=playwright&logoColor=white)](https://playwright.dev/)
[![xUnit](https://img.shields.io/badge/xUnit-102%20Tests%20Passed-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://xunit.net/)
[![Clean Architecture](https://img.shields.io/badge/Architecture-Onion%20%2B%20CQRS-blueviolet?style=for-the-badge)](#-architecture--design-patterns)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg?style=for-the-badge)](LICENSE)

<br/>

**EkubCircle — Production-Ready Ethiopian Rotating Savings & Credit Ledger**

*Empowering community-driven financial solidarity through mathematical determinism, cryptographic fairness, and audit-grade immutability.*

[Quickstart](#-quickstart-guide) • [Architecture](#-architecture--design-patterns) • [Server Rules](#-enforced-business-rules) • [Testing Suite](#-testing-pyramid--verification) • [Screens](#-application-routes) • [API Docs](#-api-specification)

</div>

---

## 📖 Executive Summary

**Ekub (ዕቁብ)** is Ethiopia's centuries-old peer-to-peer rotating savings and credit system. Groups of trusted participants pool regular contributions into a central pot that is awarded to one member each cycle until everyone has received the pot once.

**EkubCircle** modernizes this cultural financial tradition into an enterprise-grade, audit-compliant digital platform. Built with **.NET 10 Onion Architecture**, **CQRS with MediatR**, **Entity Framework Core (PostgreSQL 16 + SQLite)**, and **Angular 21 (Zoneless Signals)**, EkubCircle delivers 100% server-enforced integrity, real-time contribution tracking, cryptographically verified lottery draws, and complete transparency.

> [!NOTE]
> **Single Source of Truth**: All financial rules, contribution thresholds, member locks, wallet balances, and lottery eligibilities are rigorously enforced on the server side with composite database constraints and domain validations. The client UI acts purely as a reactive presentation layer with zero fake data, mock personas, or client-side auth bypasses.

---

## 👥 Project Overview

| Attribute | Details |
|---|---|
| **Domain** | Ethiopian Rotating Savings & Credit Associations (Ekub / ROSCA) |
| **Database** | PostgreSQL 16 (production, native Npgsql migrations) & SQLite (isolated test / local fallback) |
| **Auth & Security** | HMAC-SHA256 JWT, BCrypt password hashing, rate-limited auth endpoints, security headers |
| **Target Audience** | Ethiopian savings groups, informal credit circles, cooperatives, and diaspora communities |
| **Repository** | [github.com/Merdikai/EkubCircle-Real](https://github.com/Merdikai/EkubCircle-Real) |

---

## 🏛️ Architecture & Design Patterns

The solution is architected as an enterprise **Multi-Project Onion (Clean) Architecture**. Dependencies point strictly inward toward the core domain, ensuring complete decoupling from persistence, web frameworks, and third-party libraries.

```mermaid
graph TD
    UI[Angular 21 Client Application] -->|HTTP / REST| API[EkubCircle.API - Presentation Layer]
    API -->|Commands & Queries| APP[EkubCircle.Application - Use Cases]
    INFRA[EkubCircle.Infrastructure - Persistence & Identity] -->|Implements Interfaces| APP
    APP -->|Domain Entities & Exceptions| DOM[EkubCircle.Domain - Core Business Entities]
    
    subgraph "Core Domain (Zero Dependencies)"
        DOM
    end
    subgraph "Application Core"
        APP
    end
    subgraph "External Adapters"
        INFRA
        API
    end
```

### 📁 Directory Structure

```text
EkubCircle - Real/
├── backend/
│   ├── EkubCircle.sln
│   ├── src/
│   │   ├── EkubCircle.Domain/                  # Core Layer: Pure entities, enums, exceptions
│   │   │   ├── Entities/                       # User, Circle, CircleMember, Round, Payment, JoinRequest, Notification
│   │   │   ├── Enums/                          # UserRole, CircleStatus, CircleFrequency, RoundStatus, PaymentType
│   │   │   └── Exceptions/                     # DomainException, EkubRuleViolationException
│   │   ├── EkubCircle.Application/             # Use Cases Layer: CQRS commands, queries, validators, handlers
│   │   │   ├── Commands/                       # Auth, Circles, Payments, Rounds, JoinRequests, Notifications
│   │   │   ├── Queries/                        # Read models, summaries, audit lookups
│   │   │   ├── Handlers/                       # MediatR request handlers
│   │   │   ├── Common/Services/                # EkubCalculationService (pot totals, timeliness, lottery weights)
│   │   │   └── DTOs/                           # Data Transfer Objects & AutoMapper profiles
│   │   ├── EkubCircle.Infrastructure/          # Data Access & Identity Layer
│   │   │   ├── Persistence/Context/            # EkubDbContext (SQLite) & PostgresEkubDbContext (Npgsql)
│   │   │   ├── Persistence/Migrations/         # Dual-provider EF Core migrations (SQLite + Postgres/)
│   │   │   ├── Persistence/Configurations/     # Fluent API configurations with unique composite constraints
│   │   │   ├── Identity/                       # TokenService (HMAC-SHA256 JWT) & PasswordHasher (BCrypt)
│   │   │   └── SeedData/                       # Deterministic database seeder (DbInitializer + MigrateAsync)
│   │   └── EkubCircle.API/                     # Presentation Web API: Thin controllers injecting only ISender & IMapper
│   │       ├── Controllers/                    # Auth, Circles, Rounds, Payments, JoinRequests, Notifications
│   │       ├── Middlewares/                    # Global ExceptionMiddleware (RFC 7807 ProblemDetails)
│   │       └── Program.cs                      # Composition Root & Swagger configuration
│   ├── tests/
│   │   └── EkubCircle.Tests/                   # Automated .NET 10 Test Suite (102 Tests)
│   │       ├── Unit/Services/                  # Pure calculation fact & theory boundary tests
│   │       ├── Unit/Handlers/                  # NSubstitute command handler isolation specs
│   │       ├── Integration/                    # WebApplicationFactory end-to-end API pipeline tests
│   │       └── Common/                         # CustomWebApplicationFactory with in-memory SQLite
│   └── test-api.ps1                            # 12-Suite Live API Verification Script
│
├── frontend/                                   # Modern Angular 21 Single-Page Application
│   ├── e2e/                                    # Full-Browser Playwright E2E Suite (6 Tests)
│   │   ├── auth.setup.ts                       # Shared storageState authentication setup
│   │   ├── circles-journey.spec.ts             # Dashboard & circles filter user journey
│   │   ├── resilience.spec.ts                  # API 500 error interception & recovery
│   │   └── accessibility.spec.ts               # WCAG 2.1 AA AxeBuilder accessibility audits
│   ├── src/
│   │   ├── app/
│   │   │   ├── core/                           # Guards, HTTP interceptors, services, models
│   │   │   ├── features/                       # Auth, Dashboard, Circles, Members, Rounds, Payments
│   │   │   ├── layout/                         # AppShell, Topbar, Sidebar, MobileNavigation
│   │   │   └── shared/                         # StatCard, ConfirmationModal, StatusBadge, Toast, Pipes
│   │   └── styles.css                          # Ethiopian cultural theme tokens & responsive styles
│   └── playwright.config.ts                    # Playwright multi-project runner configuration
└── README.md
```

---

## 🔒 Enforced Business Rules

EkubCircle operates under **7 Immutable Server-Side Rules** that guarantee financial fairness, tamper-proof audit trails, and strict operational integrity:

| # | Business Rule | Enforcement Mechanism | Failure Response |
|:---:|:---|:---|:---:|
| **1** | **Roster Lock on Start** | Circle members can only join or leave during `Forming` status. Starting the circle locks the roster permanently. | `HTTP 400 Bad Request` |
| **2** | **Deterministic Round Generation** | When a circle starts, exactly $N$ rounds are pre-generated for $N$ members with deterministic dates. | Database constraint & Handler |
| **3** | **One Winner per Round** | Each round allows exactly one winner/receiver. Multiple payouts for a single round are rejected. | `UNIQUE(CircleId, RoundNumber)` |
| **4** | **100% Contribution Gate** | A pot **cannot** be paid out until 100% of registered circle members have fulfilled their payment for that round. | `HTTP 400 Bad Request` |
| **5** | **Single Pot Receipt Rule** | A member can receive the pot at most once during a circle's complete lifecycle (`HasWon` / `HasReceived` flag). | `HTTP 400 Bad Request` |
| **6** | **Ongoing Payment Obligation** | Members who have already received their payout must continue contributing in all subsequent rounds. | Server validation engine |
| **7** | **Zero Duplicate Payments** | Composite index prevents members from paying multiple times for the same round. | `UNIQUE(RoundId, CircleMemberId, Type)` |

### 🔄 Circle Lifecycle State Machine

```mermaid
stateDiagram-v2
    [*] --> Forming: Organizer Creates Circle
    Forming --> Forming: Add Members / Review Join Requests
    Forming --> Active: POST /api/circles/{id}/start (Roster Locked)
    
    state Active {
        [*] --> RoundOpen: Open Round N
        RoundOpen --> Collecting: Members Submit Contributions
        Collecting --> GateCheck: Verify 100% Payment Gate
        GateCheck --> EligibleForDraw: Unpaid Members Disqualified
        EligibleForDraw --> DrawWinner: Optional Fair Lottery Draw
        DrawWinner --> PayoutPot: Execute Payout Disbursement
        PayoutPot --> NextRound: Has Next Round?
        NextRound --> RoundOpen: N = N + 1
    }
    
    NextRound --> Completed: All N Rounds Paid Out
    Completed --> [*]: Audit Summary Generated
```

---

## 🌟 Innovation & Competitive Highlights

### 🎲 1. Cryptographically Fair Lottery Draw (`POST /api/rounds/{roundId}/draw`)
- Uses .NET `RandomNumberGenerator` for cryptographically secure, non-deterministic random selection.
- **Strict Ineligibility Filtering**: Unpaid members and members who have already won a pot in prior rounds are strictly disqualified from the candidate pool.
- Audit records store the candidate pool size, timestamp (`DrawnAt`), and winning member ID.

### 📊 2. Completed Circle Audit & Performance Summary (`GET /api/circles/{id}/summary`)
- Generates a full audit trail including total pot disbursed, rotation timelines, completed round counts, and individual member performance metrics (on-time vs. late payment ratio).

### ⏱️ 3. Payment Timeliness & Grace Period Classification
- Every contribution captures timestamp and an `IsLate` flag.
- Enables organizers to track member creditworthiness and financial reliability without punitive fee collection.

### ✉️ 4. Self-Service Join Requests & Organizer Approval Workflow
- Public/forming circles allow prospective members to submit join requests with custom introductory messages.
- Organizers review, accept, or decline requests. Acceptance automatically registers the member into the circle roster.

### 🔔 5. Real-Time In-App Audit Notifications
- Automated notifications dispatched upon payment confirmation, round payout advancement, invitation arrival, and status updates.

---

## 🧪 Testing Pyramid & Verification

EkubCircle features complete, multi-tiered test coverage across the full stack:

```
              ┌────────────────────────┐
              │     Playwright E2E     │  6 Tests (Full Browser Journeys & A11y)
              ├────────────────────────┤
              │      Vitest Specs      │  51 Tests (Angular Signals & HTTP Mocks)
              ├────────────────────────┤
              │ WebApplicationFactory  │  Integration Tests (.NET HTTP Pipeline)
              ├────────────────────────┤
              │  xUnit Unit & Theories │  102 Tests (Pure Domain & Handler Mocks)
              └────────────────────────┘
```

### 1. Backend Testing Suite (.NET 10 — 102 Tests, 100% Green)

The backend test suite adheres to the enterprise testing pyramid:

```powershell
dotnet test backend/EkubCircle.sln --no-build
```

- **Tier 1: Pure Domain Logic & Theory Tests (`EkubCalculationServiceTests.cs`)**:
  - Tests zero, negative, and large pot edge cases.
  - Parameterized `[Theory]` tests for timeliness (on-time, exact deadline boundary, within grace period, late).
  - Net payout deductions and lottery ticket weight distribution.
- **Tier 2: MediatR Handler Boundary Isolation**:
  - Validates command handlers using `NSubstitute` mocks, asserting exact `Received(1)` and `DidNotReceive()` interactions.
- **Tier 3: In-Memory Integration Server (`CustomWebApplicationFactory.cs`)**:
  - Boots ASP.NET Core with isolated in-memory SQLite and test JWT tokens.
  - Executes full HTTP pipeline tests against `Auth`, `Circles`, and `Rounds` endpoints.

### 2. Frontend Unit & Component Suite (Vitest — 51 Tests, 100% Green)

Runs modern Angular zoneless signal testing and HTTP client mock verifications:

```powershell
cd frontend
npm test
```

- **Signal Inputs & Reactive Rendering**: `StatCardComponent` and `ConfirmationModalComponent` testing `setInput()`, `whenStable()`, and output event subscriptions (`confirm`, `cancel`).
- **Router Isolation & Computed Signals**: `CirclesListComponent` with `provideRouter([])`, `circles` signal, `activeFilter` signal, and `filteredCircles` computed signal.
- **HTTP Mock Boundary**: `CircleService`, `PaymentService`, and `RoundService` with `provideHttpClientTesting()` and `HttpTestingController` asserting contract shapes, query params, and mutation payloads.

### 3. Frontend End-to-End & Accessibility Suite (Playwright — 6 Tests, 100% Green)

Runs real browser automation across multi-project setup with shared authentication:

```powershell
cd frontend
npx playwright test
```

- **Shared Auth Setup (`auth.setup.ts`)**: Reusable login storing session state to `playwright/.auth/user.json` to skip re-authentication in subsequent tests.
- **Happy-Path Journey (`circles-journey.spec.ts`)**: Validates authenticated dashboard rendering, circle navigation, and status filter switching (`All`, `Active`, `Forming`).
- **API Failure Resilience (`resilience.spec.ts`)**: Intercepts `/api/circles` with HTTP 500 (`ProblemDetails`) via `page.route` to ensure graceful error handling without client crash.
- **WCAG 2.1 AA Accessibility Audits (`accessibility.spec.ts`)**: Automated scans using `@axe-core/playwright` ensuring zero critical or serious accessibility violations.

### 4. Automated 12-Suite Live API Verification Script

A comprehensive end-to-end PowerShell script testing the running server across all business rules:

```powershell
powershell -ExecutionPolicy Bypass -File backend/test-api.ps1
```

---

## 👥 Local Development Seed Accounts

> [!TIP]
> Seed accounts are intended **only for local development & automated testing**. Always create real user accounts and rotate credentials in production.

| Role | Email | Password | Full Name | Phone |
|:---|:---|:---|:---|:---|
| **Admin** | `admin@ekubcircle.local` | `Admin123!` | Platform Administrator | `+251911000000` |
| **Organizer** | `organizer@ekub.local` | `Ekub123!` | Abebe Bikila | `+251911111111` |
| **Member 1** | `member1@ekub.local` | `Ekub123!` | Hana Girma | `+251911222222` |
| **Member 2** | `member2@ekub.local` | `Ekub123!` | Dawit Tadesse | `+251911333333` |
| **Member 3** | `member3@ekub.local` | `Ekub123!` | Meron Bekele | `+251911444444` |
| **Member 4** | `member4@ekub.local` | `Ekub123!` | Selam Fikre | `+251911555555` |

---

## 🚀 Quickstart Guide

### Option A: Docker Compose (with PostgreSQL 16)
```bash
cp .env.example .env
# Edit .env and set strong values for POSTGRES_PASSWORD and JWT_SECRET_KEY (32+ chars)
docker compose up --build
```
- **Web Application**: [http://localhost:4200](http://localhost:4200)
- **Backend API & Swagger**: [http://localhost:5000/swagger](http://localhost:5000/swagger)
- **Health Check**: [http://localhost:5000/health](http://localhost:5000/health)

---

### Option B: Local Development

#### Prerequisites
- [.NET 9 / .NET 10 SDK](https://dotnet.microsoft.com/)
- [Node.js v20+ & npm](https://nodejs.org/)

#### 1. Start the Backend API
```powershell
cd "backend/src/EkubCircle.API"
dotnet run --urls "http://localhost:5000"
```
- **API Base URL**: `http://localhost:5000`
- **Swagger Documentation**: `http://localhost:5000/swagger`
- **Health Check Endpoint**: `http://localhost:5000/health`

#### 2. Start the Frontend Application
In a separate terminal:
```powershell
cd frontend
npm install
npm start
```
- **Web Application URL**: `http://localhost:4200`
- *(Requests to `/api` are automatically proxied to the backend on port 5000 via `proxy.conf.json`)*

#### 3. Database Configuration & Migrations
- **PostgreSQL 16 (Recommended / Production)**: Uses native Npgsql EF Core migrations (`Persistence/Migrations/Postgres/`) applied automatically via `MigrateAsync()`. Configure `ConnectionStrings:PostgresConnection` in your gitignored `backend/src/EkubCircle.API/appsettings.Development.json` (or via environment variable `ConnectionStrings__PostgresConnection`).
- **SQLite Fallback (Non-Production Only)**: If PostgreSQL is unavailable in Development/Testing, the backend can fall back to local SQLite (`ekubcircle.db`). Production mode enforces strict PostgreSQL availability (`Database:AllowSqliteFallback = false`).
- **Verify migrations locally**:
  ```powershell
  dotnet ef migrations has-pending-model-changes --context EkubDbContext --project backend/src/EkubCircle.Infrastructure --startup-project backend/src/EkubCircle.API --configuration Release
  dotnet ef migrations has-pending-model-changes --context PostgresEkubDbContext --project backend/src/EkubCircle.Infrastructure --startup-project backend/src/EkubCircle.API --configuration Release
  ```
  *(Note: All credentials, passwords, `appsettings.Development.json`, `*.db`, and `.env` files are strictly excluded from git tracking by `.gitignore`)*.

---

## 📱 Application Routes

| Screen | Route | Purpose & Capabilities |
|:---|:---|:---|
| **Authentication** | `/login` | Split-screen sign-in and account registration backed by real JWT auth. |
| **Circle Creation** | `/circles/create` | 3-step wizard for circle rules, fees, meeting schedule, visibility, and initial roster. |
| **Forming Circle & Roster** | `/circles/:id/members` | Add members by email, reorder payout turns, review requests, remove members while forming. |
| **Circle Overview & Activity** | `/circles/:id` | Lifecycle controls (start, pause/resume, cancel/refund, leave), invite codes, discussion board, and audit trail. |
| **Join Requests & Invites** | `/join-requests` | Self-service membership requests and organizer invitation management. |
| **Member Home Ledger** | `/dashboard` | Active round snapshot, current receiver, pot progress, contribution status/reference input, and quick shortcuts. |
| **Current Round Status** | `/circles/:id/round` | Live pot progress, member payment checklist, receipt proof links, winner draw, and payout disbursement. |
| **Round & Winner History** | `/circles/:id/history` | Filterable contribution ledger, CSV export, print view, penalties, and completed payout rounds. |
| **Audit Notifications** | `/notifications` | Live alerts for payments, payouts, invitations, refunds, and reminders with mark-all-read and smart routing. |
| **Completed Circle Summary** | `/circles/:id/summary` | Audit summary report displaying total disbursed pot, winner rotation, and member compliance. |
| **Discover Marketplace** | `/discover` | Browse open public forming circles and join private groups by invite code. |
| **Wallet Ledger** | `/wallet` | Balance summary, refund/fee metrics, destination account withdrawals, and CSV export. |
| **Financial Analytics** | `/analytics` | Live KPIs, monthly volume chart with scale labels, channel breakdown, and circle progress. |
| **Account Profile** | `/profile` | Avatar preview, reliability metrics, theme/language persistence, password change, and sign out. |

---

## 📡 API Specification

### Authentication (`/api/auth`)
- `POST /api/auth/register` — Register a new account (Member / Organizer / Admin)
- `POST /api/auth/login` — Authenticate and receive an HMAC-SHA256 JWT Bearer token
- `GET /api/auth/me` — Retrieve current authenticated user profile

### Circles (`/api/circles`)
- `POST /api/circles` — Create a new circle (creator assigned as Organizer)
- `GET /api/circles` — List user's circles (`?status=draft|forming|active|completed`)
- `GET /api/circles/{id}` — Get circle details, members roster, and active round status
- `POST /api/circles/{id}/members` — Add member by email (Forming stage only)
- `DELETE /api/circles/{id}/members/{memberId}` — Remove member (Forming stage only)
- `POST /api/circles/{id}/start` — Lock roster, assign deterministic payout order, generate rounds
- `GET /api/circles/{id}/summary` — Completed-circle audit report and member metrics

### Rounds (`/api/rounds`)
- `GET /api/circles/{id}/rounds/current` — Current open round details, receiver info, member checklist, pot calculation
- `GET /api/circles/{id}/rounds` — List all rounds and payout statuses
- `POST /api/rounds/{roundId}/payout` — Execute pot payout (enforces 100% payment gate & single receipt rule)
- `POST /api/rounds/{roundId}/draw` — Cryptographically fair winner draw (disqualifies unpaid and prior winners)

### Payments (`/api/payments`)
- `POST /api/payments` — Record member contribution (prevents duplicate payments, supports `IsLate` flag)
- `GET /api/payments?circleId={id}&roundId={id}` — Audit trail of contributions

### Join Requests (`/api/join-requests`)
- `POST /api/join-requests` — Submit request to join a circle or invite a user
- `PUT /api/join-requests/{id}/respond` — Accept or reject a join request (Organizer / Invitee)
- `GET /api/join-requests/circle/{circleId}` — Get all join requests for a circle
- `GET /api/join-requests/my` — Get all join requests sent or received by the current user

### Notifications (`/api/notifications`)
- `GET /api/notifications` — Get current user's notifications (`?unreadOnly=true|false`)
- `PUT /api/notifications/{id}/read` — Mark notification as read
- `PUT /api/notifications/read-all` — Mark all notifications as read persistently

### Digital Wallet (`/api/wallet`)
- `GET /api/wallet?type={All|Deposit|Withdrawal|Contribution|Payout}` — Real DB wallet summary & balance
- `POST /api/wallet/deposit` — Record wallet deposit (`Wallet:AllowDirectDeposits` defaults to `false` for production safety)
- `POST /api/wallet/withdraw` — Process cashout with balance protection and persisted `DestinationAccount`

### Analytics & Discovery
- `GET /api/analytics/overview` — Live KPIs, on-time payment rate, channel breakdown & monthly volume
- `GET /api/circles/discover?category=&search=` — Browse public forming Ekub circles
- `PUT /api/circles/{id}` & `DELETE /api/circles/{id}` — Update/delete forming circles (Organizer/Creator)
- `GET /api/payments/export?circleId={id}` — Export RFC 4180 CSV payment ledger

### Community Discussion, Audit Trail & Profile
- `GET /api/circles/{id}/messages` & `POST /api/circles/{id}/messages` — Circle discussion board & announcements
- `DELETE /api/circles/{id}/messages/{messageId}` — Delete message (Author/Organizer)
- `GET /api/circles/{id}/audit-logs` & `GET /api/audit-logs` — Immutable event audit trail
- `PUT /api/profile` & `POST /api/profile/change-password` — Profile management & password rotation

---

## ⚙️ Continuous Integration (GitHub Actions)

Every push to `main` / `feat/**` and every pull request runs **4 automated verification jobs** defined in [`.github/workflows/ci.yml`](.github/workflows/ci.yml):

| Job | Stack / Services | What It Verifies |
| :--- | :--- | :--- |
| **`database-migrations`** | `postgres:16-alpine` + `dotnet-ef` 10 | Zero pending model changes on **SQLite & PostgreSQL**, applies all migrations to a fresh SQLite DB and live Postgres 16 container, and validates an idempotent PostgreSQL SQL script. |
| **`backend-test`** | .NET 10 SDK | `dotnet restore`, Release build with **`-warnaserror`**, and all **102 xUnit** unit & integration tests. |
| **`frontend-test`** | Node 22 + Angular 21 | Strict `tsc --noEmit` (`tsconfig.app.json` + `tsconfig.spec.json`), production `ng build`, and all **51 Vitest** specs. |
| **`docker-build`** | Docker Compose + Buildx | Validates `docker-compose.yml` and builds hardened `backend` (non-root) and `frontend` (Nginx + gzip + security headers) container images. |

---

## ✨ Platform Enhancements (Design System 4.0 — Royal Tibeb)
- **Royal Oxblood, Antique Gold & Emerald Triad** paired with **`Sora`** display typography, `Plus Jakarta Sans`, and `Noto Sans Ethiopic`
- **Obsidian Night Dark Mode & Warm Ivory Light Mode** with frosted glass surfaces, woven *tibeb* borders, and system preference detection
- **SVG Circular Progress Rings (`<app-progress-ring>`)**, **Metallic Virtual Wallet Card**, and **55+ Crisp SVG Icons (`<app-ekub-icon>`)**
- **Ethiopian Calendar (`EthiopianDatePipe`)** alongside Gregorian dates throughout ledger views
- **Amharic (አማርኛ) / English Bilingual UI** covering navigation, dashboards, marketplace, wallet, and analytics
- **Global Topbar Search**, **Live Wallet Balance Chip**, **Floating Mobile Dock**, **CSV Exports (formula-injection hardened)**, and **Persistent Wallet Ledger**
- **Security Hardening**: Auth endpoint rate limiting, non-root backend container, `.dockerignore` secret protection, HTTP security headers (`nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`), and per-user cached summaries

---

## 🛠️ Troubleshooting

- **Windows Debug Build Lock (`MSB3061` / `MSB3026`)**: Stop any running `EkubCircle.API` process before rebuilding in Debug (`Get-Process EkubCircle.API | Stop-Process -Force`).
- **Line-Ending Warnings (LF/CRLF)**: Handled automatically by [`.gitattributes`](.gitattributes) and [`.editorconfig`](.editorconfig) across VS Code, Rider, and Visual Studio.
- **PostgreSQL Connection (`28P01` or `57P03`)**: Verify `ConnectionStrings:PostgresConnection` in your gitignored `backend/src/EkubCircle.API/appsettings.Development.json` (or `POSTGRES_CONNECTION_STRING` env var for `dotnet ef`), or use `docker compose up --build`.

---

## 📄 License & Attribution

This project is licensed under the **MIT License**. Built to showcase modern software engineering practices applied to traditional Ethiopian community finance.