# Core Banking System

An educational, synthetic-data-only core banking simulation built with ASP.NET Core, PostgreSQL, Entity Framework Core, Angular, and Docker. It is not production banking software and must never connect to real accounts, payment networks, or funds.

## What is implemented

- Staff sign-in with ASP.NET Core Identity, short-lived JWTs, lockout, and role-based API policies.
- Customer registration/search and account opening, balances, freeze/unfreeze, and statements.
- Account closure only after a zero balance; deposits, withdrawals, internal transfers, and manager-authorized reversals use database transactions, idempotency keys, account concurrency control, and balanced double-entry journals.
- Synthetic KYC document metadata and a manager review workflow. Only reference codes beginning with `SYNTH-` are accepted; document images and real identity numbers are never stored.
- Append-only application audit records for customer, account, staff, and posting actions.
- Role-restricted trial-balance, daily transaction, and audit-log query APIs.
- Angular staff sign-in and role-aware workspace for customer/account creation, deposits, withdrawals, transfers, KYC metadata review, manager reversals, zero-balance closure, balances, statements, and recent transactions.
- PostgreSQL migrations, Docker Compose, OpenAPI/Swagger, health checks, and domain tests.

## Prerequisites

- .NET 10 SDK
- Node.js 22.22.3 or later (Angular 22 requirement)
- Docker Desktop
- Git

## Run with Docker Compose

1. Copy `.env.example` to `.env` and replace every example value with local development values. Do not commit `.env`.
2. Start the stack from the repository root:

   ```powershell
   docker compose -f docker/docker-compose.yml up --build
   ```

3. Open the staff UI at `http://localhost:8081` and API health at `http://localhost:5294/health`. Swagger is enabled only when running the API in Development mode.

The first bootstrap user is a System Administrator. Create a Teller via `POST /api/v1/staff/users` (using the admin bearer token) to perform financial postings; administrators are intentionally not granted teller posting permissions by default.

## Run locally

Start PostgreSQL with `docker compose -f docker/docker-compose.yml up -d cbs-db`, then set the API's connection string, bootstrap administrator email/password, and JWT signing key through environment variables (`ConnectionStrings__BankingDatabase`, `BootstrapAdmin__Email`, `BootstrapAdmin__Password`, and `Jwt__SigningKey`). Never commit local secrets.

```powershell
dotnet restore CoreBankingSystem.slnx
dotnet test CoreBankingSystem.slnx
dotnet run --project backend/CBS.API/CBS.API.csproj
```

In another terminal:

```powershell
Set-Location frontend/cbs-web
npm ci
npm start
```

The Angular dev server proxies `/api` requests to the local API. The staff UI is then available at `http://localhost:4200`. The Vite dev server has a known limitation with `#` characters in Windows workspace paths; move the checkout to a path without `#` or use the Docker-served UI at `http://localhost:8081`.

Run the frontend checks from `frontend/cbs-web`:

```powershell
npm test -- --watch=false
npm run build
```

## Core API routes

- `POST /api/v1/auth/login`
- `POST /api/v1/staff/users` (System Administrator)
- `GET|POST /api/v1/customers`
- `GET|POST /api/v1/accounts`
- `GET /api/v1/accounts/{id}/statement`
- `POST /api/v1/accounts/{id}/close` (System Administrator or Branch Manager; account must have a zero balance)
- `POST /api/v1/transactions/deposits`
- `POST /api/v1/transactions/withdrawals`
- `POST /api/v1/transactions/transfers`
- `POST /api/v1/transactions/{id}/reverse` (System Administrator or Branch Manager; requires an idempotency key and reason)
- `GET /api/v1/ledger/journals/{transactionId}`
- `POST|GET /api/v1/customers/{id}/kyc-documents`
- `POST /api/v1/kyc-documents/{id}/review` (System Administrator or Branch Manager)
- `GET /api/v1/reports/trial-balance`
- `GET /api/v1/reports/daily-transactions`
- `GET /api/v1/audit-logs` (System Administrator or Auditor)

Financial posting requests require an `Idempotency-Key` header and an authorized staff bearer token. Business-rule, missing-resource, and conflict errors use Problem Details responses.

## Solution structure

- `backend/CBS.API` - ASP.NET Core API, JWT auth, policies, and controllers
- `backend/CBS.Application` - use-case contracts and DTOs
- `backend/CBS.Domain` - banking entities and financial invariants
- `backend/CBS.Infrastructure` - EF Core, PostgreSQL, Identity, and posting services
- `backend/CBS.Tests` - automated domain tests
- `frontend/cbs-web` - Angular staff application
- `docs` - project proposal, architecture decisions, and database notes
- `docker` - Dockerfiles, reverse-proxy config, and Compose

## Current learning-project scope

This is an educational MVP foundation, not production banking software. Broader database-backed integration/concurrency and browser end-to-end coverage remain to be implemented. Advanced lending, fees, interest, multi-currency conversion, and production deployment are out of scope until the core is complete and reviewed.
