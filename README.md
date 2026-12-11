# V-Eval-Identity_Service

> Core **Identity, Access Control (RBAC), Academic Organization, Parent–Student Linking, and Billing** microservice for **V-Eval**.

- **Repository**: `https://github.com/Capstone-OG/v-eval-identity-service.git`
- **Default Branch**: `main`

---

## Business Domain

`V-Eval-Identity_Service` is the system of record for users, security credentials, institutional structure, and commercial access across V-Eval:

- **5-Role Governance Model**:
  - **Student**: Self-registration with email OTP verification, academic goal profile (school, target V-ACT score, target exam date, daily study hours), and class enrollment.
  - **Parent**: Account linking to one or more students via invite code/PIN or email/phone request with explicit approval workflow; read-only visibility into tuition and child progress.
  - **Teacher**: Assigned to branches and classes; authorized to review student roadmaps and class skill heatmaps.
  - **Branch Manager (Director)**: Manages branch operations, classes, teacher assignments, enrollments, and curriculum/roadmap approvals.
  - **Admin**: Platform-wide governance and role administration.
- **Authentication & Account Security**:
  - Email/password login (`BCrypt`), Google OAuth 2.0 sign-in, OTP-based email activation, and OTP password reset via Brevo SMTP.
  - Short-lived JWT access tokens paired with server-tracked refresh tokens supporting rotation and revocation.
- **Tuition & PayOS Billing Integration**:
  - Manages course packages, payment intents, PayOS webhook verification, and automatic student enrollment activation upon confirmed payment.

---

## Architecture & Technical Design

Built with **Clean Architecture** and **CQRS (`MediatR`)** over a dedicated PostgreSQL database (`DB1: Identity`):

```text
V-Eval-Identity_Service/
├── V-Eval-Identity_Service.Domain/          # Users, RefreshTokens, Branches, Classes, Enrollments, ParentLinks, Payments
├── V-Eval-Identity_Service.Application/     # CQRS commands/queries, FluentValidation pipelines, service interfaces
├── V-Eval-Identity_Service.Infrastructure/  # EF Core 9 (Npgsql), BCrypt, JWT issuer, Brevo SMTP, PayOS client
├── V-Eval-Identity_Service.API/             # REST controllers, gRPC server, global exception handling
├── Dockerfile
└── V-Eval-Identity_Service.sln
```

### Key Technical Patterns

- **Dual-Protocol Interface**:
  - **REST (HTTP/1.1)** via `V-Eval-Gateway` for authentication, profile management, parent linking, class administration, and payment webhooks.
  - **gRPC (HTTP/2)** internal server exposing high-throughput student profile, class roster, and parent-child verification lookups to `V-Eval-Practice_Service` without duplicating identity tables.
- **Token Security & Session Hygiene**:
  - Refresh tokens are persisted with expiration and revocation state so logout or password reset immediately invalidates stale sessions across web and mobile clients.
- **Database Isolation**:
  - Owns all identity and organization entities (`users`, `refresh_tokens`, `otp_codes`, `branches`, `classes`, `class_enrollments`, `parent_student_links`, `payments`); downstream services store only opaque `user_id` / `class_id` UUIDs.

---

## Tech Stack

- **Framework**: .NET 9, ASP.NET Core Web API, Clean Architecture
- **Application Layer**: MediatR (CQRS), FluentValidation
- **Persistence**: Entity Framework Core 9, `Npgsql`, Supabase PostgreSQL
- **Inter-Service**: gRPC HTTP/2 (`Grpc.AspNetCore`)
- **Integrations**: JWT Bearer, Google OAuth 2.0, Brevo SMTP, PayOS
