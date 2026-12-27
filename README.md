# ExpenseWallet

A full-stack corporate expense reimbursement and peer-to-peer wallet platform built with **.NET 10 (Clean Architecture)**, **EF Core**, **SQL Server 2022**, and **React + TypeScript (TanStack Query & Tailwind CSS)**, deployed to **Azure** via GitHub Actions.

---

## Key Features

- **JWT Authentication & Role-Based Access Control (RBAC):** Secure login/registration with `Employee` and `Manager` roles. Employees can submit claims and view their own history; Managers can review, approve, or reject team claims (self-approval is blocked).
- **Idempotent Wallet Transfers:** Peer-to-peer transfers enforce a unique `IdempotencyKey` at the database level to prevent duplicate debits/credits on retries.
- **Atomic Expense Reimbursement:** Approving an expense claim updates its status and credits the employee's wallet balance inside a single atomic database transaction.
- **Optimistic Concurrency & Audit Integrity:** Uses EF Core concurrency tokens and `DeleteBehavior.Restrict` foreign keys to protect financial records.
- **Reactive Frontend:** React + TypeScript SPA with Axios interceptors for automatic JWT injection and `401` session handling, plus TanStack Query for automatic cache invalidation.
- **Automated Testing & CI/CD:** End-to-end `xUnit` + `WebApplicationFactory` integration tests running against a real SQL Server instance, paired with GitHub Actions pipelines for CI and Azure deployment.

---

## Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Backend** | .NET 10, ASP.NET Core Web API, Clean Architecture, EF Core, FluentValidation, JWT Bearer Auth |
| **Database & Cloud** | SQL Server 2022 / Azure SQL, Azure Managed Redis, Azure Service Bus, Azure Blob Storage |
| **Frontend** | React, TypeScript, Vite, TanStack Query, Axios, Tailwind CSS v4, Lucide Icons |
| **Testing** | xUnit, `WebApplicationFactory` (integration tests against SQL Server) |
| **DevOps & Hosting** | Docker, Docker Compose, Nginx, Bicep, Azure Container Apps, Azure Static Web Apps, GitHub Actions |

---

## Architecture Overview

```text
ExpenseWallet/
├── .github/workflows/
│   ├── ci.yml                  # Automated .NET & React CI pipeline
│   ├── deploy.yml              # Builds & deploys API to Azure Container Apps
│   └── deploy-ui.yml           # Builds & deploys UI to Azure Static Web Apps
├── infra/
│   └── main.bicep              # Azure infrastructure as code (API, SQL, Redis, etc.)
├── scripts/
│   ├── azure-up.ps1            # Provisions Azure resources & updates secrets
│   └── azure-down.ps1          # Deletes resource group to stop billing
├── docker-compose.yml          # Orchestrates SQL Server, API, and Nginx/React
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
   git clone [https://github.com/aravindbadguna/ExpenseWallet.git](https://github.com/aravindbadguna/ExpenseWallet.git)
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
| `POST` | `/api/v1/expenses/{id}/