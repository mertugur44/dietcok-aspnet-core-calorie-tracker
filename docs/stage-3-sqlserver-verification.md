# DietCok Stage 3 SQL Server Verification (30 December 2026)

This document records the post-refactoring SQL Server 2022 verification results after upgrading to `.NET 10` / `EF Core 10`, switching SQL Server to EF Core Migrations, extracting the DI service layer, and adding Stage 2 security controls. The original 24 December 2026 benchmark report in [database-performance-report.md](database-performance-report.md) is preserved unchanged.

## 1. Daily and Monthly Query Performance Re-measurement

- **Environment:** SQL Server 2022 Developer (`16.0.4335.5`, Docker Linux amd64, isolated temporary database `DietCokPerfStage3`), `.NET 10.0.405` (`Release` build), EF Core `10.0.16` migrations (`InitialCreate` + `AddUserRoleAndRestrictFoodDelete`).
- **Dataset:** Identical synthetic dataset generated via `scripts/performance/seed.sql` logic — `256` users, `12` foods, `1,495,040` consumptions (`2024-01-01` to `2025-12-30`), verified checksum `SUM(CONVERT(bigint, CHECKSUM(Id,UserId,FoodId,[Date],MealType,Amount))) = -13535404243` (identical to the 24 December 2026 run).
- **Method:** Query Store (`READ_WRITE`, `QUERY_CAPTURE_MODE = ALL`). For each route, 5 warm-up HTTP requests were followed by 40 sequential HTTP requests from `perf_0001` with Query Store snapshots taken before and after.

| Query | Executions | Avg Rows | CPU (ms) | Execution Time (ms) | Logical Reads (8 KiB pages) | 24 Dec 2026 Baseline Reads |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Daily (`/day/2025-03-15`) | 40 | 8 | 0.1372 | 0.1374 | 19 | 19 |
| Monthly (`/dashboard?year=2025&month=3`) | 40 | 248 | 0.9562 | 0.9565 | 10 | 502 |

Both queries remained within the target logical-read ceilings (daily `19 <= 19`, monthly `10 <= 502`; on the monthly query SQL Server selected a Hash Match join plan against the 12-row `Foods` table). Database execution times are server-side Query Store measurements, not end-to-end HTTP latency.

## 2. SSIS 10,000-Row Deterministic Scale Test

- **Workbook generator:** [generate_scale_workbook.py](../ssis/generate_scale_workbook.py) (Python standard library only, deterministic SHA-256 `C1D0D27472A423831BA94B0D6956AB01ED1109CE4D2020BA4F37D121F22B7A2D` verified across repeated generations).
- **Pre-defined row breakdown (`10,000` source rows):** `8,500` unique valid foods, `500` duplicates (`490` in-file case/whitespace duplicates + `10` seeded food duplicates), `1,000` rejected rows (`200` `MISSING_NAME`, `200` `MISSING_CALORIES`, `200` `INVALID_CALORIES`, `150` `INVALID_PROTEIN`, `150` `INVALID_CARBS`, `100` `INVALID_FAT`).
- **Execution:** `ssis/FoodImport.dtsx` executed 3 times via 64-bit SSIS 2022 (`ManagedDTS` `16.0`) against an isolated `DietCokEtlScale` database initialized with EF Core migrations and `ssis/setup.sql`.

| Run | Source | Inserted | Rejected | Duplicate | Package Duration (ms) | Database Interval (ms) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 (Initial load) | 10,000 | 8,500 | 1,000 | 500 | 3,164.96 | 2,854 |
| 2 (Repeat) | 10,000 | 0 | 1,000 | 9,000 | 2,252.04 | 2,155 |
| 3 (Repeat) | 10,000 | 0 | 1,000 | 9,000 | 2,084.16 | 2,001 |

- `dbo.Foods` increased from `12` to `8,512` on Run 1 and stayed at `8,512` across Runs 2 and 3.
- Duplicate food names in `dbo.Foods` under `Turkish_100_CI_AS`: `0`.
- Exact Run 1 rejection breakdown matched `200 / 200 / 200 / 150 / 150 / 100`; `340` valid rows with empty protein preserved SQL `NULL`.

## 3. Extended Events Slow-Query Capture

- **Script:** [slow-query-xevents.sql](../scripts/sqlserver/slow-query-xevents.sql) (`DietCok_SlowQueries` session capturing `rpc_completed` and `sql_batch_completed` with `duration > 200000` µs into `package0.ring_buffer`).
- **Verification:** A deliberate slow batch (`WAITFOR DELAY '00:00:00.500'; SELECT COUNT(*) ...`) was captured in `sys.dm_xe_session_targets` as `sql_batch_completed` with `DurationMs = 507.21` and `LogicalReads = 1057`, then the session was stopped and dropped.

## 4. Least-Privilege SQL Server Runtime User

- **Script:** [create-app-user.sql](../scripts/sqlserver/create-app-user.sql) (`CREATE LOGIN`, `CREATE USER`, `GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::[dbo]`; password supplied via `sqlcmd` variable at runtime).
- **Verification:** On a temporary `DietCokLeastPriv` database:
  1. EF Core migrations were applied separately via `dotnet tool run dotnet-ef database update` using a privileged account.
  2. The application started under the restricted login with `Database:RunMigrationsOnStartup=false` and completed registration, login, `GET /api/FoodApi`, consumption add/delete, daily summary (`98 kcal`), and profile goal updates.
  3. Direct `DROP TABLE dbo.Foods` and `CREATE TABLE dbo.UnauthorizedTest` under the restricted login were rejected by SQL Server with permission-denied errors.
