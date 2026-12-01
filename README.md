# Online Examination System API

A production-style **Online Examination & Assessment Platform Backend** built with **.NET 10**, **ASP.NET Core Web API**, **Entity Framework Core**, **MediatR (CQRS + Orchestrators)**, and **FluentValidation**, structured around **Vertical Slice Architecture**.

---

## Key Engineering Highlights

- **Vertical Slice Architecture + Strict CQRS:**
  - **Queries** (`IRequest<TDto>`): Read-only EF Core projections (`AsNoTracking` + `.Select(...)`), never leaking domain entities across boundaries.
  - **Commands** (`IRequest<RequestResponse<T>>`): Single-entity state mutations enforcing Single Responsibility.
  - **Orchestrators**: Coordinate multi-step business workflows and own explicit `IUnitOfWork` transactions (`Begin` / `Commit` / `Rollback`) without coupling directly to `IGenericRepository<T>`.
  - **Notifications** (`INotification`): Decoupled side effects (e.g., resilient SMTP OTP delivery with exponential backoff after DB transaction commit).
- **Security & Authentication:**
  - **BCrypt** password & OTP hashing (work factor `12`).
  - **JWT Bearer** short-lived access tokens (`15 min`) + **HttpOnly Refresh Token Rotation** (`7 days`) with replay detection and all-devices revocation on password reset.
  - **Account Lockout** (`5` failed logins -> `15 min` lockout; `5` wrong OTP attempts -> OTP lock; `30s` resend cooldown).
  - **IP Fixed-Window Rate Limiting** (`10 req/min` across auth endpoints returning `429 Too Many Requests` + `Retry-After`).
  - Strict **Role-Based Access Control (RBAC)** (`Admin` vs `Student`) and resource ownership enforcement (zero IDOR).
- **Tamper-Resistant Quiz Attempt Engine:**
  - Server-authoritative timing (`Deadline = StartTime + DurationMinutes`).
  - Unique partial index enforcing at most **one** `InProgress` attempt per `(StudentId, QuizId)` with automatic resume.
  - Per-attempt server-side question & option shuffling (stripping `IsCorrect` and `Explanation` until submission).
  - Real-time answer **UPSERT** with server deadline enforcement (`410 Gone` + transactional auto-submit & scoring on expiry, backed by a `BackgroundService` sweep).

---

## Design Patterns Applied

| Pattern | Implementation in Codebase |
| :--- | :--- |
| **Mediator** | `IMediator` decoupling thin Controllers from Commands, Queries, Orchestrators, and Notifications |
| **CQRS & Orchestrator** | Read projections vs. single-entity Commands coordinated by transactional Orchestrators |
| **Repository & Unit of Work** | `IGenericRepository<T>` + `IUnitOfWork` managing atomic multi-write transactions |
| **Decorator** | `ValidationBehavior<TRequest, TResponse>` (MediatR pipeline) & `ResilientEmailSender` (retry/backoff wrapper) |
| **Strategy** | `IPasswordHasher` (`BCryptPasswordHasher`), `ITokenService` (`JwtTokenService`), `IEmailSender` |
| **Template Method** | `EmailTemplateBase` providing reusable branded HTML + plain-text multipart email shells |
| **Observer** | MediatR `INotification` / `INotificationHandler` for post-commit transactional emails |

---

## API Overview

### Identity & Access (`/api/auth`)
| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/register` | Public (Rate-limited) | Register student account (`Pending`), create student profile, email 6-digit OTP |
| `POST` | `/api/auth/verify-otp` | Public (Rate-limited) | Verify email OTP and activate account |
| `POST` | `/api/auth/resend-otp` | Public (Rate-limited) | Resend verification OTP (`30s` cooldown) |
| `POST` | `/api/auth/login` | Public (Rate-limited) | Issue JWT access token + HttpOnly refresh cookie |
| `POST` | `/api/auth/refresh-token` | Cookie | Rotate refresh token and issue new JWT |
| `POST` | `/api/auth/logout` | Cookie | Revoke current refresh token and clear cookie |
| `POST` | `/api/auth/forgot-password` | Public (Rate-limited) | Anti-enumeration password reset OTP trigger |
| `POST` | `/api/auth/verify-reset-otp` | Public (Rate-limited) | Exchange valid reset OTP for single-use reset token |
| `POST` | `/api/auth/reset-password` | Public (Rate-limited) | Update password and revoke all active refresh sessions |

### Student Catalog, Dashboard & Exam Engine
| Method | Endpoint | Role | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/diplomas` | `Student` | Paginated published diplomas with student's completion progress |
| `GET` | `/api/diplomas/{id}` | `Student` | Diploma detail, published quizzes, attempt eligibility & resume flag |
| `POST` | `/api/diplomas/{id}/enroll` | `Student` | Enroll in a published diploma (`409` on duplicate) |
| `GET` | `/api/students/me/dashboard` | `Student` | Personal stats (avg score, pass rate, time spent), diplomas & recent attempts |
| `POST` | `/api/quizzes/{quizId}/attempts` | `Student` | Start or resume attempt with per-attempt shuffled questions/options |
| `GET` | `/api/attempts/{attemptId}/time-remaining` | `Student` | Server-computed remaining seconds (auto-submits on expiry) |
| `POST` | `/api/attempts/{attemptId}/answers` | `Student` | Real-time answer UPSERT (`410 Gone` + auto-submit if deadline passed) |
| `POST` | `/api/attempts/{attemptId}/submit` | `Student` | Transactional grading (`Score`, `Passed`) & finalization |
| `GET` | `/api/attempts/{attemptId}/results` | `Student` | Full per-question breakdown & explanations (post-submission only) |
| `GET` | `/api/students/me/attempts` | `Student` | Paginated attempt history |

### Administration & Analytics (`/api/admin`)
| Method | Endpoint | Role | Description |
| :--- | :--- | :--- | :--- |
| `POST/PUT/DELETE/GET` | `/api/admin/diplomas` | `Admin` | Diploma CRUD with active-enrollment delete guard (`409`) |
| `POST/PUT/DELETE` | `/api/admin/quizzes` | `Admin` | Quiz CRUD with published-quiz delete guard |
| `GET` | `/api/admin/quizzes/{quizId}/publish-check` | `Admin` | Read-only pre-publish readiness checklist |
| `PATCH` | `/api/admin/quizzes/{quizId}/publish` | `Admin` | Validate checklist and publish quiz |
| `PATCH` | `/api/admin/quizzes/{quizId}/unpublish` | `Admin` | Unpublish quiz (blocked with `409` if `InProgress` attempts exist) |
| `POST/GET/PUT/DELETE` | `/api/admin/questions` | `Admin` | Question & option management (`>= 2` options, `1` correct, published delete guard) |
| `GET` | `/api/admin/dashboard` | `Admin` | Cached (`5 min`) platform health snapshot |

---

## Getting Started & Running Tests

### Prerequisites
- **.NET 10 SDK**
- **SQL Server / SQL Server Express** (configured in `appsettings.Development.json`)

### Run the API
```bash
dotnet run
```
Swagger UI is available in Development at `/swagger`. Sample Admin, Student, Diploma, Quiz, Question, and Attempt seed data is provisioned automatically on startup.

- **Seed Admin:** `admin@examsystem.com` / `Admin@123456`
- **Seed Student:** `john.doe@student.com` / `Student@123456`

### Run Unit & Integration Tests
```bash
dotnet test "exam system team 7.Tests/exam system team 7.Tests.csproj"
```
Includes:
- **`AuthorizationTests`**: Role-matrix integration tests verifying `Admin` vs `Student` vs `Anonymous` (`401`/`403`) across protected endpoints.
- **`ScoringUnitTests`**: Pure unit tests verifying `FinalizeAttemptOrchestrator` grading & transaction commits using isolated `IMediator` + `IUnitOfWork` doubles.
- **`StudentExamFlowTests`**: End-to-end integration tests covering content publishing, enrollment, attempt start/resume, answer UPSERT, mid-attempt result protection (`409`), submission grading, deadline expiration (`410 Gone` + `TimedOut`), and dashboards.
