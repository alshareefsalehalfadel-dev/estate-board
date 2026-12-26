# Blue Team Production Defense Gate — Estate Board

> Adapted from `blue-team-production-defense/templates/blue-team-gate.md` for a local-first C# / .NET 8 WinForms + embedded SQLite desktop application.

## Stack Classification

- **Application Type:** Local-First Windows Desktop Application (`.NET 8 WinForms`, `net8.0-windows`)
- **Persistence:** Embedded SQLite (`Microsoft.Data.Sqlite` + `SQLitePCLRaw.bundle_e_sqlite3 2.1.14` + `Dapper`)
- **Exports / Imports:** Local filesystem via `ClosedXML` (`.xlsx`) and `QuestPDF` (`.pdf`)
- **Network Surface:** **None** — zero HTTP listeners, zero API routes, zero cloud databases, zero analytics/telemetry, zero embedded credentials or external font CDNs.

---

## Layer 1 — Core Security, Data & Threat Controls (`01`–`05`)

| Template | Status | Summary & Evidence |
| --- | --- | --- |
| `01-security-rules.md` | **PASS** | Parameterized Dapper SQL across `Data/EstateRepository.cs`; static SQL literals only in `Data/DatabaseHelper.cs` safe migrations (`EnsureColumn`); `SqliteConnectionStringBuilder` used for all connection strings; zero secrets/tokens in repo; patching enforced via `dotnet list ... --vulnerable --include-transitive` in CI. |
| `02-login-rules.md` | **N/A (justified)** | Single-user offline desktop application with no authentication server, user accounts, passwords, or remote sessions; access control relies on the host Windows OS account. |
| `03-data-rules.md` | **PASS** | Local-only storage (`EstateBoard.db`, excluded from git via `.gitignore`); zero credit card/PCI fields; client data stays on user-controlled disk; online SQLite backup & validated restore with automatic pre-restore `*.bak.db` safety backup. |
| `04-threat-map.md` | **PASS** | Attack surface mapped: (1) SQLite query/migration paths — parameterized + static literals; (2) Excel import parsing (`ExportService.ImportUnitsFromExcel`) — numeric parsing clamped (`Math.Max`) and enum normalization (`NormalizeStatus`, `NormalizeUnitType`, currency allow-list); (3) Backup/restore file handling — existence check, read-only schema check for `Projects`/`Buildings`/`Units`, pre-restore backup; (4) Local DB leaks — `.gitignore` blocks `*.db`, `*.db-wal`, `*.db-shm`, `*.bak.db`. |
| `05-launch-checklist.md` | **PASS** | Fresh Release build (`0` warnings, `0` errors), `5/5` integration tests passing, `0` vulnerable NuGet packages, and `0` Semgrep findings (`92` rules, `29` targets). |

---

## Layer 2 — Production Defense Modules (`001`–`101`)

- **Applicable & Verified:**
  - `006` CI/CD — `.github/workflows/blue-team-scan.yml` runs Semgrep, Gitleaks, TruffleHog, Release build, and NuGet audit on push/PR.
  - `043` Thread Safety & SQLite Concurrency — `PRAGMA busy_timeout = 5000;`, `PRAGMA journal_mode = WAL;`, `PRAGMA foreign_keys = ON;`, and transactions (`BeginTransaction`) on multi-step writes.
  - `059` Logging / Audit Trail — SQLite `ActivityLogs` table records project, building, floor, unit, bulk update, payment, schedule, exchange rate, and Excel import actions.
  - `067` Secrets Management — zero hardcoded secrets, API keys, or connection credentials; verified by Semgrep `p/secrets` + CI Gitleaks/TruffleHog.
  - `078` SQL Injection — remediated both Semgrep `csharp-sqli` findings in `Data/DatabaseHelper.cs` by replacing interpolated `PRAGMA`/`ALTER TABLE` strings with static SQL literals and replacing raw `Data Source=` string interpolation with `SqliteConnectionStringBuilder`.
  - `081` / `082` Database Migrations & Schema Versioning — idempotent `CREATE TABLE IF NOT EXISTS` + `ApplySafeMigrations` (`EnsureColumn`) + legacy `PaidAmount` backfill.
  - `083` / `084` Disaster Recovery & Backups — online `SqliteConnection.BackupDatabase`, read-only schema validation prior to restore, and automatic timestamped `.bak.db` safety backup.
- **Not Applicable (`N/A (justified)`):**
  - `001`–`005`, `007`–`024`, `028`–`042`, `044`–`058`, `060`–`066`, `068`–`077`, `079`–`080`, `085`–`101` — web/HTTP edge, container/Kubernetes, distributed systems, cloud networking, auth/OAuth/JWT, TLS/WAF/DDoS/CORS/CSRF/XSS/SSRF, and RPC/webhook modules do not apply to a standalone offline single-process WinForms + embedded SQLite desktop application.
  - `072` Encryption at Rest — relies on OS-level disk encryption (e.g., Windows BitLocker) rather than bundled DB key material; documented for operator awareness.

---

## Layer 3 — Legal-Compliance Playbooks (`01`–`06`)

| Playbook | Status | Architectural Reason |
| --- | --- | --- |
| `01-coppa-age-gate.md` | **N/A (justified)** | Offline B2B real estate portfolio desktop tool; no public signup or minor-facing collection. |
| `02-gdpr-google-fonts.md` | **N/A (justified)** | Zero external font requests; uses local Windows system fonts (`Tahoma`, `Arial`, `Segoe UI`). |
| `03-cipa-session-replay.md` | **N/A (justified)** | Zero analytics, cookies, session replay, or third-party scripts. |
| `04-can-spam-emails.md` | **N/A (justified)** | Zero outbound email sending functionality. |
| `05-california-arl-checkout.md` | **N/A (justified)** | Zero subscription checkout or payment processing. |
| `06-dmca-user-uploads.md` | **N/A (justified)** | Zero public hosting or multi-user content uploads. |

---

## Layer 4 — Automated Gates & Verification Evidence

| Gate | Command | Result |
| --- | --- | --- |
| Release Build | `dotnet build EstateBoard.csproj -c Release` | **PASS — `0 Warning(s)`, `0 Error(s)` (exit `0`)** |
| Integration Tests | `dotnet run --project ..\EstateBoard.Tests\EstateBoard.Tests.csproj -c Release` | **PASS — `5 passed, 0 failed` (exit `0`)** |
| NuGet Vulnerability Audit | `dotnet list EstateBoard.csproj package --vulnerable --include-transitive` | **PASS — `no vulnerable packages given the current sources` (cleared `GHSA-2m69-gcr7-jv3q` via `SQLitePCLRaw.bundle_e_sqlite3 2.1.14`)** |
| Semgrep SAST & Secrets | `uvx semgrep scan --config p/security-audit --config p/secrets --config p/owasp-top-ten --config p/csharp --error --metrics=off .` | **PASS — `92` rules, `29` targets, `0` findings (exit `0`)** |
| CI Workflow | `.github/workflows/blue-team-scan.yml` | Added (SHA-pinned actions; executes on push/PR to `main`) |

---

## PR Checklist

- [x] Parameterized queries & static SQL literals verified for all database changes
- [x] Zero secrets, credentials, `*.db`, `*.bak.db`, `bin/`, `obj/`, or `*.lnk` files committed
- [x] `dotnet build EstateBoard.csproj -c Release` exits `0` with `0` errors
- [x] Integration tests (`EstateBoard.Tests`) pass completely (`5/5`)
- [x] `dotnet list EstateBoard.csproj package --vulnerable --include-transitive` reports zero vulnerable packages
- [x] `uvx semgrep scan --config p/security-audit --config p/secrets --config p/owasp-top-ten --config p/csharp --error --metrics=off .` reports `0` blocking findings
- [ ] `.github/workflows/blue-team-scan.yml` green on remote push/PR commit
