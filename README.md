# ExpenseWallet

A full-stack corporate expense reimbursement and peer-to-peer wallet platform built with **.NET 10 (Clean Architecture)**, **EF Core**, **SQL Server 2022**, and **React + TypeScript (TanStack Query & Tailwind CSS)**.

---

## Key Features

- **JWT Authentication & Role-Based Access Control (RBAC):** Secure login/registration with `Employee` and `Manager` roles. Employees can submit claims and view their own history; Managers can review, approve, or reject team claims (self-approval is blocked).
- **Idempotent Wallet Transfers:** Peer-to-peer transfers enforce a unique `IdempotencyKey` at the database level to prevent duplicate debits/credits on retries.
- **Atomic Expense Reimbursement:** Approving an expense claim updates its status and credits the employee's wallet balance inside a single atomic database transaction.
- **Optimistic Concurrency & Audit Integrity:** Uses EF Core concurrency tokens and `DeleteBehavior.Restrict` foreign keys to protect financial records.
- **Reactive Frontend:** React + TypeScript SPA with Axios interceptors for automatic JWT injection and `401` session handling, plus TanStack Query for automatic cache invalidation.
- **Automated Testing & CI/CD:** End-to-end `xUnit` + `WebApplicationFactory` integration tests running against a real SQL Server instance, paired with a GitHub Actions pipeline.

---

## Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Backend** | .NET 10, ASP.NET Core Web API, Clean Architecture, EF Core, FluentValidation, JWT Bearer Auth |
| **Database** | Microsoft SQL Server 2022 |
| **Frontend** | React, TypeScript, Vite, TanStack Query, Axios, Tailwind CSS v4, Lucide Icons |
| **Testing** | xUnit, `WebApplicationFactory` (integration tests against SQL Server) |
| **DevOps** | Docker, Docker Compose (3 containers), Nginx reverse proxy, GitHub Actions CI |

---

## Architecture Overview

```text
ExpenseWallet/
├── .github/workflows/ci.yml        # Automated .NET & React CI pipeline
├── docker-compose.yml              # Orchestrates SQL Server, API, and Nginx/React
├── src/
│   ├── ExpenseWallet.Domain/       # Entities, enums, and core domain rules
│   ├── ExpenseWallet.Application/  # Services, DTOs, interfaces, and validation
│   ├── ExpenseWallet.Infrastructure/ # EF Core AppDbContext, configs, and migrations
│   └── ExpenseWallet.Api/          # Controllers, middleware, JWT setup, Dockerfile
├── tests/
│   └── ExpenseWallet.Api.IntegrationTests/ # xUnit + WebApplicationFactory suite
└── client/                         # React + TypeScript + Tailwind CSS SPA
    ├── Dockerfile
    ├── nginx.conf                  # SPA routing & /api/ reverse proxy
    └── src/
```

---

## Quick Start (Docker Compose)

The entire stack (SQL Server 2022, .NET 10 API with auto-migrations, and React/Nginx frontend) launches with a single command.

1. **Clone the repository:**
   ```bash
   git clone [https://github.com/](https://github.com/)<YOUR_USERNAME>/ExpenseWallet.git
   cd ExpenseWallet
   ```

2. **Start all three containers:**
   ```bash
   docker compose up --build -d
   ```

3. **Open the application:**
   - **Frontend (React via Nginx):** [http://localhost:3000](http://localhost:3000)
   - **Backend API:** [http://localhost:8080](http://localhost:8080)

4. **Stop the stack:**
   ```bash
   docker compose down        # Preserves SQL Server data volume
   docker compose down -v     # Stops containers and wipes database volume
   ```

*(Note: Register an Employee and a Manager account directly from the login screen to test transfers and expense approvals.)*

---

## Local Development (Without Docker for App Layers)

### 1. Backend API
Ensure SQL Server is running on `localhost:1433`, then from the root directory:
```bash
dotnet ef database update --project src/ExpenseWallet.Infrastructure --startup-project src/ExpenseWallet.Api
dotnet run --project src/ExpenseWallet.Api
```

### 2. Frontend SPA
Create `client/.env` pointing to your local API port:
```env
VITE_API_BASE_URL=http://localhost:<API_PORT>/api/v1
```
Then install dependencies and start the Vite dev server:
```bash
cd client
npm install
npm run dev
```
Open [http://localhost:5173](http://localhost:5173).

---

## Running Tests & Checks

```bash
# Backend integration tests (requires SQL Server on localhost:1433)
dotnet test

# Frontend lint & production build
cd client
npm run lint
npm run build
```

---

## Core API Endpoints

| Method | Endpoint | Access | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/v1/auth/register` | Public | Register a new `Employee` or `Manager` account |
| `POST` | `/api/v1/auth/login` | Public | Authenticate and receive a JWT access token |
| `GET` | `/api/v1/wallets/me` | Authenticated | Get current wallet balance and recent ledger |
| `POST` | `/api/v1/wallets/transfer` | Authenticated | Execute an idempotent peer-to-peer transfer |
| `POST` | `/api/v1/expenses` | Authenticated | Submit a new expense claim |
| `GET` | `/api/v1/expenses` | Authenticated | List personal claims (`Employee`) or all claims (`Manager`) |
| `POST` | `/api/v1/expenses/{id}/approve` | `Manager` | Approve claim and credit employee wallet atomically |
| `POST` | `/api/v1/expenses/{id}/reject` | `Manager` | Reject a pending expense claim with a reason |

---

## CI/CD Pipeline

Every push or pull request to `main` runs `.github/workflows/ci.yml`:
1. **`.NET 10 Build & Integration Tests`:** Spins up an ephemeral SQL Server 2022 service container, builds in `Release` mode, and runs `dotnet test`.
2. **`React TypeScript Lint & Build`:** Installs dependencies with `npm ci`, runs ESLint, and verifies the Vite production bundle.