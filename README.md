# Zorvyn2 Finance API

> Finance Data Processing and Access Control Backend built with **ASP.NET Core (.NET 10)**, **Entity Framework Core 9**, and **MySQL**

---

## Table of Contents

- [Project Overview](#project-overview)
- [Architecture](#architecture)
- [Tech Stack](#tech-stack)
- [Prerequisites](#prerequisites)
- [Setup Instructions](#setup-instructions)
- [Default Credentials](#default-credentials)
- [API Documentation](#api-documentation)
- [Role Permissions Matrix](#role-permissions-matrix)
- [Database Schema](#database-schema)
- [Error Response Format](#error-response-format)
- [Optional Features Implemented](#optional-features-implemented)
- [Running Tests](#running-tests)
- [Assumptions & Tradeoffs](#assumptions--tradeoffs)
- [Project Structure](#project-structure)

---

## Project Overview

This is the backend for a **finance dashboard system** where different users interact with financial records based on their role. The system supports:

- **User & Role Management** — Creating users, assigning roles (Viewer/Analyst/Admin), managing status
- **Financial Records** — CRUD operations for income/expense transactions with filtering, search, and pagination
- **Dashboard Analytics** — Aggregated summaries, category breakdowns, monthly trends, recent activity
- **Access Control** — Role-based authorization enforced at the API level via JWT authentication

---

## Architecture

The project follows a **3-Layer (N-Tier) Architecture** with **strict separation of concerns** enforced at the project reference level:

```
┌─────────────────────────────────────────────────────────────┐
│                      Zorvyn2.Api                            │
│           Controllers ─ Middleware ─ Validators              │
│                   (Presentation Layer)                       │
└──────────────┬──────────────────────────────┬───────────────┘
               │ calls                        │ uses
┌──────────────▼──────────────┐  ┌────────────▼───────────────┐
│         Zorvyn2.BAL         │  │   Zorvyn2.DataContract     │
│   Services ─ Interfaces     │  │  DTOs ─ Enums ─ Common     │
│     (Business Logic)        │  │   (Shared Contracts)       │
└──────────────┬──────────────┘  └────────────────────────────┘
               │ calls                        ▲ referenced by all
┌──────────────▼──────────────┐               │
│         Zorvyn2.DAL         │───────────────┘
│  Entities ─ DbContext       │
│  Repositories               │
│     (Data Access Layer)     │
└──────────────┬──────────────┘
               │
         ┌─────▼─────┐
         │   MySQL    │
         └───────────┘
```

**Key design decision**: Controllers delegate business operations to BAL services, and DAL repositories isolate persistence logic.

---

## Tech Stack

| Component | Technology | Version |
|-----------|-----------|---------|
| Framework | ASP.NET Core | .NET 10 |
| ORM | Entity Framework Core (Pomelo MySQL provider) | 9.0.0 |
| Database | MySQL | 8.x |
| Authentication | JWT Bearer Tokens | — |
| Password Hashing | BCrypt.Net-Next | 4.1.0 |
| Validation | FluentValidation | 11.x |
| API Documentation | Swashbuckle (Swagger/OpenAPI) | 6.9.0 |
| Logging | Serilog (Console + File sinks) | 10.0.0 |
| Testing | xUnit + Moq + FluentAssertions | — |

---

## Prerequisites

1. **.NET 10 SDK** — [Download](https://dotnet.microsoft.com/download)
2. **MySQL 8.x** — Running on `localhost:3306`
3. **dotnet-ef tool** — Install with: `dotnet tool install --global dotnet-ef`

---

## Setup Instructions

### 1. Clone the project

```bash
git clone https://github.com/<your-org-or-user>/zorvyn2.git
cd zorvyn2
```

### 2. Configure database connection

Edit `src/Zorvyn2.Api/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=3306;Database=zorvyn_finance;User=root;Password=root;"
  },
  "SeedSettings": {
    "AdminEmail": "admin@local.dev",
    "AdminPassword": "StrongAdminPassword123!",
    "AdminFullName": "Local Admin"
  }
}
```

Update `Password` to match your MySQL root password.

`SeedSettings` is optional but recommended for local setup. If `AdminEmail` and `AdminPassword` are provided, the application will create/update an admin account on startup.

### 3. Restore packages

```bash
dotnet restore
```

### 4. Create/update the database schema

Migrations are already included in the project. Apply them once before first run:

```bash
dotnet ef database update --project src/Zorvyn2.DAL --startup-project src/Zorvyn2.Api
```

### 5. Build the project

```bash
cd ../..  # Back to solution root
dotnet build
```

### 6. Run the application

```bash
dotnet run --project src/Zorvyn2.Api
```

The API will start at:
- **Swagger UI**: `https://localhost:5001` (or the port shown in console)
- **API Base**: `https://localhost:5001/api`

On first startup, the database `zorvyn_finance` will be created automatically with seed data.

---

## Default Credentials

There are **no hardcoded default credentials** in source control.

Create a local bootstrap admin by setting `SeedSettings:AdminEmail` and `SeedSettings:AdminPassword` in `appsettings.json` (local/dev only) or environment variables.

---

## API Documentation

### Authentication

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| `POST` | `/api/auth/register` | Public | Register new user (default: Viewer role) |
| `POST` | `/api/auth/login` | Public | Login and receive JWT token |

### Users (Admin Only)

| Method | Endpoint | Description |
|--------|----------|-------------|
| `GET` | `/api/users?page=1&pageSize=20` | List all users (paginated) |
| `GET` | `/api/users/{id}` | Get user by ID |
| `POST` | `/api/users` | Create user with specified role |
| `PUT` | `/api/users/{id}` | Update user details |
| `PATCH` | `/api/users/{id}/role` | Change user's role |
| `PATCH` | `/api/users/{id}/status` | Activate/deactivate user |
| `DELETE` | `/api/users/{id}` | Soft-delete user |

### Financial Records

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| `GET` | `/api/financialrecords` | All roles | List records (filtered, paginated) |
| `GET` | `/api/financialrecords/{id}` | All roles | Get record by ID |
| `POST` | `/api/financialrecords` | Admin | Create record |
| `PUT` | `/api/financialrecords/{id}` | Admin | Update record |
| `DELETE` | `/api/financialrecords/{id}` | Admin | Soft-delete record |

**Filter Parameters** for `GET /api/financialrecords`:

| Parameter | Type | Example | Description |
|-----------|------|---------|-------------|
| `type` | enum | `1` (Income) or `2` (Expense) | Filter by type |
| `category` | string | `Salary` | Partial match on category |
| `startDate` | date | `2026-01-01` | Filter from date |
| `endDate` | date | `2026-12-31` | Filter to date |
| `search` | string | `bonus` | Search description & category |
| `page` | int | `1` | Page number |
| `pageSize` | int | `20` | Items per page (max 100) |

### Dashboard Analytics

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| `GET` | `/api/dashboard/summary` | All roles | Total income, expenses, net balance |
| `GET` | `/api/dashboard/category-breakdown` | Analyst, Admin | Income/expense by category |
| `GET` | `/api/dashboard/monthly-trends` | Analyst, Admin | Month-by-month trends |
| `GET` | `/api/dashboard/recent-activity?count=10` | All roles | Recent transactions |

---

## Role Permissions Matrix

| Action | Viewer | Analyst | Admin |
|--------|--------|---------|-------|
| View records | ✅ | ✅ | ✅ |
| Filter/search records | ✅ | ✅ | ✅ |
| View dashboard summary | ✅ | ✅ | ✅ |
| View recent activity | ✅ | ✅ | ✅ |
| View category breakdown | ❌ | ✅ | ✅ |
| View monthly trends | ❌ | ✅ | ✅ |
| Create records | ❌ | ❌ | ✅ |
| Update records | ❌ | ❌ | ✅ |
| Delete records (soft) | ❌ | ❌ | ✅ |
| Manage users | ❌ | ❌ | ✅ |
| Assign roles | ❌ | ❌ | ✅ |
| Activate/deactivate users | ❌ | ❌ | ✅ |

---

## Database Schema

### Tables

**Roles**
| Column | Type | Constraints |
|--------|------|-------------|
| Id | INT | PK, Auto-increment |
| Name | VARCHAR(50) | UNIQUE, NOT NULL |
| Description | VARCHAR(255) | |
| CreatedAt | DATETIME | |

**Users**
| Column | Type | Constraints |
|--------|------|-------------|
| Id | GUID | PK |
| FullName | VARCHAR(100) | NOT NULL |
| Email | VARCHAR(150) | UNIQUE, NOT NULL |
| PasswordHash | VARCHAR(255) | NOT NULL |
| RoleId | INT | FK → Roles.Id |
| IsActive | BOOLEAN | Default: true |
| IsDeleted | BOOLEAN | Default: false |
| CreatedAt | DATETIME | |
| UpdatedAt | DATETIME | |

**FinancialRecords**
| Column | Type | Constraints |
|--------|------|-------------|
| Id | GUID | PK |
| Amount | DECIMAL(18,2) | NOT NULL |
| Type | VARCHAR(20) | NOT NULL ("Income"/"Expense") |
| Category | VARCHAR(100) | NOT NULL |
| Date | DATE | Indexed |
| Description | VARCHAR(500) | Nullable |
| CreatedByUserId | GUID | FK → Users.Id |
| IsDeleted | BOOLEAN | Default: false |
| CreatedAt | DATETIME | |
| UpdatedAt | DATETIME | |

### Relationships
- **Role → Users**: One-to-Many
- **User → FinancialRecords**: One-to-Many

### Indexes
- `Users.Email` — Unique index
- `FinancialRecords.Date` — For date-range filtering
- `FinancialRecords.Type` — For type filtering
- `FinancialRecords.Category` — For category filtering

### Global Query Filters
Both `Users` and `FinancialRecords` have a global query filter `WHERE IsDeleted = false`, automatically applied to all queries. This ensures soft-deleted records are never returned unless explicitly bypassed.

---

## Error Response Format

All errors follow a consistent JSON shape:

### Validation Error (400)
```json
{
  "success": false,
  "message": "One or more validation errors occurred.",
  "data": null,
  "errors": [
    "Amount must be greater than zero.",
    "Category is required."
  ]
}
```

### Unauthorized (401)
```json
{
  "success": false,
  "message": "You are not authorized to access this resource.",
  "data": null,
  "errors": []
}
```

### Forbidden (403)
```json
{
  "success": false,
  "message": "You do not have permission to perform this action.",
  "data": null,
  "errors": []
}
```

### Not Found (404)
```json
{
  "success": false,
  "message": "Financial record not found.",
  "data": null,
  "errors": []
}
```

### Rate Limited (429)
```json
{
  "success": false,
  "message": "Too many requests. Please try again later.",
  "data": null,
  "errors": []
}
```

---

## Optional Features Implemented

| Feature | Implementation |
|---------|---------------|
| ✅ **JWT Authentication** | Full token-based auth with role claims, 24-hour expiry |
| ✅ **Runtime Role/Status Revalidation** | Each authenticated request re-checks user status and role against the database |
| ✅ **Pagination** | All list endpoints return `{ items, page, pageSize, totalCount, totalPages, hasPreviousPage, hasNextPage }` |
| ✅ **Search** | Full-text search on record descriptions and categories |
| ✅ **Soft Delete** | Both users and records use `IsDeleted` flag with EF Core global query filters |
| ✅ **Rate Limiting** | 100 requests/minute per IP using ASP.NET Core built-in rate limiter |
| ✅ **Unit Tests** | 16 xUnit tests covering AuthService, FinancialRecordService, and DashboardService |
| ✅ **API Documentation** | Interactive Swagger UI with JWT support at root URL |
| ✅ **Structured Logging** | Serilog with console + rolling file sinks |
| ✅ **Input Validation** | FluentValidation with detailed error messages for all DTOs |
| ✅ **Auto-Migration** | Database schema created/updated on application startup |

---

## Running Tests

```bash
# From solution root
dotnet test --verbosity normal
```

### Test Coverage

| Service | Tests | What's Covered |
|---------|-------|----------------|
| `AuthService` | 6 | Register (success, duplicate email), Login (success, wrong password, inactive user, non-existent) |
| `FinancialRecordService` | 6 | Create, Get by ID (found/not found), Delete (soft delete/not found), Filtered listing |
| `DashboardService` | 4 | Summary totals, Category grouping, Chronological trends, Recent activity |

---

## Assumptions & Tradeoffs

1. **Single role per user** — A user has exactly one role (Viewer, Analyst, or Admin), not multiple. This simplifies the model while meeting the requirement.

2. **Self-registration defaults to Viewer** — New users register as Viewer by default. Only an Admin can promote users to Analyst or Admin via the users management API.

3. **Soft delete everywhere** — Records and users are never physically deleted from the database. The `IsDeleted` flag with EF Core global query filters ensures they're excluded from all queries transparently.

4. **Single currency** — No multi-currency support. All amounts are assumed to be in the same currency.

5. **No refresh tokens** — JWT tokens expire after 24 hours. Users must re-authenticate. This keeps the implementation simpler while still being functional for a demo.

6. **Transaction Date vs Created Date** — Filtering uses the `Date` field (when the transaction occurred), not `CreatedAt` (when the record was entered).

7. **Bootstrap admin is configuration-driven** — Admin creation is optional and comes from `SeedSettings` at startup; no reusable password is stored in source code or migrations.

8. **Aggregations in SQL** — Dashboard analytics (category breakdown, monthly trends) use LINQ-to-SQL `GroupBy`, executing aggregations at the database level for performance.

9. **Password policy** — Minimum 6 characters, at least one uppercase letter, at least one digit. Enforced via FluentValidation.

10. **Rate limiting** — 100 requests per minute per IP address. Configurable in Program.cs.

11. **JWT invalidation behavior** — Tokens are stateless, but each authenticated request revalidates user active status and role against the database to block access immediately after deactivation or role demotion.

---

## Project Structure

```
Zorvyn2/
├── Zorvyn2.slnx
├── README.md
│
├── src/
│   ├── Zorvyn2.Api/                        # Presentation Layer
│   │   ├── Controllers/
│   │   │   ├── AuthController.cs
│   │   │   ├── UsersController.cs
│   │   │   ├── FinancialRecordsController.cs
│   │   │   └── DashboardController.cs
│   │   ├── Middleware/
│   │   │   └── ExceptionHandlingMiddleware.cs
│   │   ├── Validators/
│   │   │   ├── LoginRequestValidator.cs
│   │   │   ├── RegisterRequestValidator.cs
│   │   │   ├── CreateRecordRequestValidator.cs
│   │   │   ├── UpdateRecordRequestValidator.cs
│   │   │   ├── CreateUserRequestValidator.cs
│   │   │   ├── UpdateUserRequestValidator.cs
│   │   │   ├── UpdateRoleRequestValidator.cs
│   │   │   ├── UpdateStatusRequestValidator.cs
│   │   │   └── RecordFilterRequestValidator.cs
│   │   ├── Program.cs
│   │   └── appsettings.json
│   │
│   ├── Zorvyn2.BAL/                        # Business Logic Layer
│   │   ├── Interfaces/
│   │   │   ├── IAuthService.cs
│   │   │   ├── IUserService.cs
│   │   │   ├── IFinancialRecordService.cs
│   │   │   └── IDashboardService.cs
│   │   └── Services/
│   │       ├── AuthService.cs
│   │       ├── UserService.cs
│   │       ├── FinancialRecordService.cs
│   │       └── DashboardService.cs
│   │
│   ├── Zorvyn2.DAL/                        # Data Access Layer
│   │   ├── Entities/
│   │   │   ├── User.cs
│   │   │   ├── Role.cs
│   │   │   └── FinancialRecord.cs
│   │   ├── Data/
│   │   │   └── AppDbContext.cs
│   │   └── Repositories/
│   │       ├── Interfaces/
│   │       │   ├── IUserRepository.cs
│   │       │   └── IFinancialRecordRepository.cs
│   │       ├── UserRepository.cs
│   │       └── FinancialRecordRepository.cs
│   │
│   └── Zorvyn2.DataContract/               # Shared Contracts
│       ├── Enums/
│       │   ├── UserRole.cs
│       │   └── RecordType.cs
│       ├── Common/
│       │   ├── ApiResponse.cs
│       │   └── PaginatedResponse.cs
│       └── DTOs/
│           ├── Auth/
│           ├── Users/
│           ├── Records/
│           └── Dashboard/
│
│   └── Zorvyn2.Tests/                      # Unit Tests
│       └── Services/
│           ├── AuthServiceTests.cs
│           ├── FinancialRecordServiceTests.cs
│           └── DashboardServiceTests.cs
```
