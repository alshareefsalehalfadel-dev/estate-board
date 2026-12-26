# Estate Board (.NET 8 WinForms)

Offline, local-first real estate portfolio, elevation board, and installment management desktop application built with **.NET 8 WinForms**, **Microsoft.Data.Sqlite**, **Dapper**, **ClosedXML**, and **QuestPDF**.

## Features

- **Bilingual EN / AR (RTL) UI & Themes**: Full English and Arabic localization with automatic right-to-left layout switching and persistent Dark/Light themes.
- **Multi-Currency Exchange Rates & Normalized KPIs**: Supports **USD (`$`)**, **EUR (`€`)**, **SYP (`ل.س`)**, and **TRY (`₺`)** with editable exchange rates persisted in SQLite (`AppSettings`) and live KPI normalization (Total Units, Occupancy %, Portfolio Value, Total Collected, Remaining Receivables, Overdue Dues).
- **Interactive Elevation Board**: Floor-by-floor building grid with custom-painted rounded unit cards, status badges (`Available`, `Reserved`, `Sold`), overdue indicators, payment progress bars, and real-time filtering by search query, status, and floor.
- **Dynamic Floor/Unit CRUD & Bulk Updates**: Create, edit, and delete Projects, Buildings, and Units; dynamically append new floors (`AppendFloorToBuilding`); and bulk-update price percentages, currency, and unit type filtered by floor and status.
- **Installments, Partial Payments & Audit Trail**: Auto-generate monthly/quarterly/custom payment schedules, record partial payments with payment method and reference number, auto-settle when fully paid, and review actions in the SQLite-backed `ActivityLogs` audit trail.
- **Portfolio Clients & Overdue Views**: Aggregated directory of buyers across all projects/buildings alongside a portfolio-wide overdue installments tracker.
- **Arabic RTL Excel & PDF Exports / Imports**:
  - Multi-sheet `ClosedXML` workbooks (Summary, Units Inventory with live `SUM` and balance formulas, Installments Schedule) with RTL sheet support and unit import round-trip.
  - Landscape executive building reports and single-unit client payment statements/receipts generated with `QuestPDF` and system Arabic-capable fonts (`Tahoma`, `Arial`, `Segoe UI`).
- **Safe SQLite Backup & Restore**: Online SQLite backup via `BackupDatabase`, read-only schema validation before restore, and automatic timestamped pre-restore safety backups (`*.bak.db`).

## Keyboard Shortcuts

| Shortcut | Action |
| --- | --- |
| `Ctrl+F` | Focus search box on Elevation Board |
| `Ctrl+N` | Open New Project dialog |
| `Ctrl+E` | Export current building to Excel (`.xlsx`) |
| `Ctrl+P` | Export current building to PDF (`.pdf`) |
| `F5` | Refresh current building data |
| `Esc` | Clear active search and status/floor filters |

## Prerequisites

- **Windows 10/11** (`net8.0-windows` WinForms runtime)
- **.NET 8 SDK** (or newer .NET SDK supporting `net8.0-windows`)

## Build, Run & Test

```powershell
# Build Release
dotnet build EstateBoard.csproj -c Release

# Run the desktop application
dotnet run --project EstateBoard.csproj -c Release

# Run integration tests (executed against an isolated temp SQLite database)
dotnet run --project ..\EstateBoard.Tests\EstateBoard.Tests.csproj -c Release
```

## Security & Data Posture

- **Offline & Local-First**: Zero web servers, API endpoints, telemetry, or cloud databases. All data resides locally in `EstateBoard.db` beside the executable.
- **SQL Safety**: Parameterized Dapper queries across `EstateRepository`, static SQL literals for safe schema migrations, and `SqliteConnectionStringBuilder` for all connection strings.
- **Automated Checks**: `.github/workflows/blue-team-scan.yml` runs Semgrep SAST, Gitleaks/TruffleHog secrets scanning, Release compilation, and transitive NuGet vulnerability auditing. See [docs/blue-team-gate.md](docs/blue-team-gate.md).
- **Local Artifacts Excluded**: `bin/`, `obj/`, `*.db`, `*.bak.db`, `*.lnk`, and IDE files are excluded via `.gitignore`.
