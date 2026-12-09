# AEM Enersol Technical Assessment

Repository containing the solutions for **Part 1 (.NET 8 Data Sync Tool)** and **Part 2 (SQL Query)** using .NET 8, Entity Framework Core (Code First), and SQL Server LocalDB.

## Repository Structure

- `Program.cs` - Authenticates against the API, fetches data from `GetPlatformWellActual` and `GetPlatformWellDummy`, and performs idempotent upserts into `Platform` and `Well`.
- Models & `AppDbContext` - Code First entity definitions and EF Core database context.
- `Migrations/` - EF Core migrations for creating the schema in SQL Server LocalDB (`AemEnersolDb`).
- `Part2_LastUpdatedWellPerPlatform.sql` - T-SQL query returning the latest updated well per platform.

## Prerequisites

- .NET 8 SDK
- SQL Server Express LocalDB (`(localdb)\MSSQLLocalDB`)
- `dotnet-ef` CLI tool (if running migrations manually)

## How to Run (Part 1)

1. Restore NuGet packages and build the project:
   `dotnet restore && dotnet build`

2. Ensure the database schema is applied (if not already created):
   `dotnet ef database update`

3. Run the synchronization application:
   `dotnet run`

### Key Implementation Details

- **Authentication & Sync:** Logs in with the assessment credentials to obtain a Bearer token, then syncs both `GetPlatformWellActual` and `GetPlatformWellDummy`.
- **Idempotent Upsert:** Matches existing records by `Id` - updating existing rows and inserting new ones without creating duplicates across repeated runs (`10` platforms and `15` wells).
- **Schema Resilience:** Handles payloads with missing keys or unexpected extra keys without breaking, mapping only the required fields for `Platform` and `Well`.

## Part 2: SQL Query

See `Part2_LastUpdatedWellPerPlatform.sql`. It uses a CTE with `ROW_NUMBER() OVER (PARTITION BY w.PlatformId ORDER BY w.UpdatedAt DESC, w.Id DESC)` joined with `[Platform]` to return the most recently updated well for each platform.

## Time Spent & Breakdown (5c)

- **Total Time Spent:** 3 hr
- **Why This Time Was Needed:**
  - **Environment & Git Setup (1 hr):** Configuring SQL Server LocalDB, EF Core migrations, and local Git/GitHub setup.
  - **API Integration & Idempotent Upsert (1 hr):** Implementing Bearer token authentication, resilient DTO deserialization against both `GetPlatformWellActual` and `GetPlatformWellDummy`, and `Id`-based insert/update logic.
  - **Verification & SQL Query (1 hr):** Testing repeated sync runs for duplicate prevention (`10` platforms, `15` wells) and writing/verifying `Part2_LastUpdatedWellPerPlatform.sql`.