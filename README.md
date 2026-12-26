# Estate Board (.NET 8 WinForms)

Professional offline real estate portfolio, elevation board, and installment management desktop app built with **.NET 8 WinForms**, **Microsoft.Data.Sqlite**, **Dapper**, **ClosedXML**, and **QuestPDF**.

## Key Features
- **Executive Dashboard & Elevation Board**: Interactive floor-by-floor building grid with custom-painted rounded unit cards, hover highlights, color-blind-safe status pills, overdue alerts, and live payment progress bars.
- **Live KPI Strip**: Tracks Total Units & Occupancy %, Portfolio Value, Total Collected (Down Payments + Paid Installments), Remaining Receivables, and Overdue Dues.
- **Full Portfolio CRUD & Filtering**: Create, edit, and delete Projects and Buildings; filter units in real time by search query (unit #, buyer, phone, type), status, and floor.
- **Installment Plan Generator & Tracker**: Auto-split remaining balances into monthly/quarterly/custom schedules, add custom installments, toggle paid status with 1 click, and monitor building-wide overdue payments.
- **Full Bilingual EN / AR (RTL) & Multi-Currency**: Complete English/Arabic localization with automatic RTL layout and support for **USD ($)**, **EUR (€)**, **SYP (ل.س)**, and **TRY (₺)**, plus persistent Dark/Light mode.
- **Executive Exports & Safe Backups**: Multi-sheet styled Excel workbooks (Summary, Units Inventory with live `SUM` formulas, Installments Schedule), landscape QuestPDF executive reports, and safe SQLite online backup/restore.

## Build & Run
```powershell
dotnet restore
dotnet build -c Release
dotnet run -c Release
```
