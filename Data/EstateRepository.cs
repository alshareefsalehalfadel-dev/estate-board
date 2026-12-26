using System.Globalization;
using Dapper;
using EstateBoard.Models;
using EstateBoard.Services;

namespace EstateBoard.Data;

public class BuildingStats
{
    public int TotalUnits { get; set; }
    public int AvailableCount { get; set; }
    public int ReservedCount { get; set; }
    public int SoldCount { get; set; }
    public decimal TotalPortfolioValue { get; set; }
    public decimal CollectedDownPayments { get; set; }
    public decimal PaidInstallments { get; set; }
    public int OverdueInstallmentsCount { get; set; }
    public decimal OverdueAmount { get; set; }
    public string PrimaryCurrency { get; set; } = "USD";

    public decimal TotalCollected => CollectedDownPayments + PaidInstallments;
    public decimal RemainingReceivables => Math.Max(0m, TotalPortfolioValue - TotalCollected);
    public double OccupancyPercent => TotalUnits > 0 ? ((double)(SoldCount + ReservedCount) / TotalUnits) * 100.0 : 0.0;
}

public class EstateRepository
{
    // --- Settings & Exchange Rates ---
    public string GetSetting(string key, string defaultValue = "")
    {
        using var conn = DatabaseHelper.GetConnection();
        return conn.ExecuteScalar<string?>("SELECT Value FROM AppSettings WHERE Key = @Key", new { Key = key }) ?? defaultValue;
    }

    public void SetSetting(string key, string value)
    {
        using var conn = DatabaseHelper.GetConnection();
        conn.Execute(@"
            INSERT INTO AppSettings (Key, Value) VALUES (@Key, @Value)
            ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value;",
            new { Key = key, Value = value });
    }

    public void LoadExchangeRatesIntoService()
    {
        CurrencyService.DisplayCurrency = GetSetting("DisplayCurrency", "USD");
        foreach (var code in CurrencyService.SupportedCurrencies)
        {
            if (code == "USD") continue;
            string saved = GetSetting($"Rate_{code}");
            if (decimal.TryParse(saved, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal rate) && rate > 0)
            {
                CurrencyService.SetRatePerUsd(code, rate);
            }
        }
    }

    public void SaveExchangeRatesFromService()
    {
        SetSetting("DisplayCurrency", CurrencyService.DisplayCurrency);
        foreach (var code in CurrencyService.SupportedCurrencies)
        {
            if (code == "USD") continue;
            SetSetting($"Rate_{code}", CurrencyService.GetRatePerUsd(code).ToString(CultureInfo.InvariantCulture));
        }
        LogActivity("Settings", "Exchange Rates", $"Display={CurrencyService.DisplayCurrency}, EUR={CurrencyService.GetRatePerUsd("EUR")}, SYP={CurrencyService.GetRatePerUsd("SYP")}, TRY={CurrencyService.GetRatePerUsd("TRY")}");
    }

    // --- Activity Log ---
    public void LogActivity(string actionType, string entityName, string details)
    {
        using var conn = DatabaseHelper.GetConnection();
        conn.Execute(@"
            INSERT INTO ActivityLogs (Timestamp, ActionType, EntityName, Details)
            VALUES (@Timestamp, @ActionType, @EntityName, @Details);",
            new
            {
                Timestamp = DateTime.Now.ToString("O"),
                ActionType = actionType,
                EntityName = entityName,
                Details = details
            });
    }

    public List<ActivityLog> GetRecentActivity(int limit = 250)
    {
        using var conn = DatabaseHelper.GetConnection();
        return conn.Query<ActivityLog>(
            "SELECT * FROM ActivityLogs ORDER BY Id DESC LIMIT @Limit",
            new { Limit = limit }).ToList();
    }

    // --- Projects ---
    public List<Project> GetAllProjects()
    {
        using var conn = DatabaseHelper.GetConnection();
        return conn.Query<Project>("SELECT * FROM Projects ORDER BY Id DESC").ToList();
    }

    public int CreateProject(Project project)
    {
        using var conn = DatabaseHelper.GetConnection();
        const string sql = @"
            INSERT INTO Projects (Name, Location, Description, DateCreated, CoverColorTheme)
            VALUES (@Name, @Location, @Description, @DateCreated, @CoverColorTheme);
            SELECT last_insert_rowid();";
        int id = conn.ExecuteScalar<int>(sql, new
        {
            project.Name,
            project.Location,
            project.Description,
            DateCreated = project.DateCreated.ToString("O"),
            project.CoverColorTheme
        });
        LogActivity("Create Project", project.Name, $"Location: {project.Location}");
        return id;
    }

    public void UpdateProject(Project project)
    {
        using var conn = DatabaseHelper.GetConnection();
        const string sql = @"
            UPDATE Projects SET
                Name = @Name,
                Location = @Location,
                Description = @Description,
                CoverColorTheme = @CoverColorTheme
            WHERE Id = @Id;";
        conn.Execute(sql, project);
        LogActivity("Edit Project", project.Name, $"Location: {project.Location}");
    }

    public void DeleteProject(int projectId)
    {
        using var conn = DatabaseHelper.GetConnection();
        string name = conn.ExecuteScalar<string?>("SELECT Name FROM Projects WHERE Id = @Id", new { Id = projectId }) ?? $"#{projectId}";
        conn.Execute("DELETE FROM Projects WHERE Id = @Id", new { Id = projectId });
        LogActivity("Delete Project", name, "Project and all nested buildings/units removed");
    }

    // --- Buildings ---
    public List<Building> GetBuildingsByProject(int projectId)
    {
        using var conn = DatabaseHelper.GetConnection();
        return conn.Query<Building>(
            "SELECT * FROM Buildings WHERE ProjectId = @ProjectId ORDER BY Id ASC",
            new { ProjectId = projectId }).ToList();
    }

    public Building? GetBuildingById(int buildingId)
    {
        using var conn = DatabaseHelper.GetConnection();
        return conn.QueryFirstOrDefault<Building>("SELECT * FROM Buildings WHERE Id = @Id", new { Id = buildingId });
    }

    public Project? GetProjectById(int projectId)
    {
        using var conn = DatabaseHelper.GetConnection();
        return conn.QueryFirstOrDefault<Project>("SELECT * FROM Projects WHERE Id = @Id", new { Id = projectId });
    }

    public int CreateBuildingWithUnits(
        Building building,
        double defaultAreaSqm = 120,
        decimal defaultPrice = 95000m,
        string currencyCode = "USD",
        string unitPrefix = "A")
    {
        using var conn = DatabaseHelper.GetConnection();
        using var tx = conn.BeginTransaction();

        const string bSql = @"
            INSERT INTO Buildings (ProjectId, Name, NumberOfLevels, UnitsPerLevel)
            VALUES (@ProjectId, @Name, @NumberOfLevels, @UnitsPerLevel);
            SELECT last_insert_rowid();";

        int buildingId = conn.ExecuteScalar<int>(bSql, building, tx);

        const string uSql = @"
            INSERT INTO Units (BuildingId, Level, UnitNumber, Status, UnitType, Rooms, AreaSqm, Price, CurrencyCode, BuyerName, BuyerPhone, DownPayment, Notes)
            VALUES (@BuildingId, @Level, @UnitNumber, 'Available', 'Apartment', 3, @AreaSqm, @Price, @CurrencyCode, '', '', 0, '');";

        string prefix = string.IsNullOrWhiteSpace(unitPrefix) ? "A" : unitPrefix.Trim();
        for (int level = 1; level <= building.NumberOfLevels; level++)
        {
            for (int u = 1; u <= building.UnitsPerLevel; u++)
            {
                conn.Execute(uSql, new
                {
                    BuildingId = buildingId,
                    Level = level,
                    UnitNumber = $"L{level}-{prefix}{u}",
                    AreaSqm = defaultAreaSqm,
                    Price = defaultPrice + (level - 1) * 2500m,
                    CurrencyCode = currencyCode
                }, tx);
            }
        }

        tx.Commit();
        LogActivity("Create Building", building.Name, $"{building.NumberOfLevels} floors × {building.UnitsPerLevel} units ({currencyCode})");
        return buildingId;
    }

    public void UpdateBuilding(Building building)
    {
        using var conn = DatabaseHelper.GetConnection();
        conn.Execute("UPDATE Buildings SET Name = @Name WHERE Id = @Id", new { building.Id, building.Name });
        LogActivity("Edit Building", building.Name, "Renamed building");
    }

    public void DeleteBuilding(int buildingId)
    {
        using var conn = DatabaseHelper.GetConnection();
        string name = conn.ExecuteScalar<string?>("SELECT Name FROM Buildings WHERE Id = @Id", new { Id = buildingId }) ?? $"#{buildingId}";
        conn.Execute("DELETE FROM Buildings WHERE Id = @Id", new { Id = buildingId });
        LogActivity("Delete Building", name, "Building and all its units removed");
    }

    public int AppendFloorToBuilding(
        int buildingId,
        int unitsCount,
        double defaultAreaSqm,
        decimal defaultPrice,
        string currencyCode,
        string unitPrefix = "A")
    {
        using var conn = DatabaseHelper.GetConnection();
        using var tx = conn.BeginTransaction();

        var building = conn.QueryFirstOrDefault<Building>("SELECT * FROM Buildings WHERE Id = @Id", new { Id = buildingId }, tx)
            ?? throw new InvalidOperationException("Building not found.");

        int newLevel = building.NumberOfLevels + 1;
        int newUnitsPerLevel = Math.Max(building.UnitsPerLevel, unitsCount);

        conn.Execute(
            "UPDATE Buildings SET NumberOfLevels = @Levels, UnitsPerLevel = @Upl WHERE Id = @Id",
            new { Levels = newLevel, Upl = newUnitsPerLevel, Id = buildingId }, tx);

        const string uSql = @"
            INSERT INTO Units (BuildingId, Level, UnitNumber, Status, UnitType, Rooms, AreaSqm, Price, CurrencyCode, BuyerName, BuyerPhone, DownPayment, Notes)
            VALUES (@BuildingId, @Level, @UnitNumber, 'Available', 'Apartment', 3, @AreaSqm, @Price, @CurrencyCode, '', '', 0, '');";

        string prefix = string.IsNullOrWhiteSpace(unitPrefix) ? "A" : unitPrefix.Trim();
        for (int u = 1; u <= unitsCount; u++)
        {
            conn.Execute(uSql, new
            {
                BuildingId = buildingId,
                Level = newLevel,
                UnitNumber = $"L{newLevel}-{prefix}{u}",
                AreaSqm = defaultAreaSqm,
                Price = defaultPrice,
                CurrencyCode = currencyCode
            }, tx);
        }

        tx.Commit();
        LogActivity("Add Floor", building.Name, $"Added Floor {newLevel} with {unitsCount} unit(s)");
        return newLevel;
    }

    // --- Units ---
    public List<Unit> GetUnitsByBuilding(int buildingId)
    {
        using var conn = DatabaseHelper.GetConnection();
        const string sql = @"
            SELECT
                u.*,
                COALESCE((SELECT SUM(CASE WHEN i.IsPaid = 1 AND i.PaidAmount = 0 THEN i.Amount ELSE i.PaidAmount END) FROM Installments i WHERE i.UnitId = u.Id), 0) AS PaidInstallmentsTotal,
                COALESCE((SELECT COUNT(*) FROM Installments i WHERE i.UnitId = u.Id AND i.IsPaid = 0 AND date(i.DueDate) < date('now', 'localtime')), 0) AS OverdueInstallmentsCount
            FROM Units u
            WHERE u.BuildingId = @BuildingId
            ORDER BY u.Level DESC, u.Id ASC;";
        return conn.Query<Unit>(sql, new { BuildingId = buildingId }).ToList();
    }

    public Unit? GetUnitById(int unitId)
    {
        using var conn = DatabaseHelper.GetConnection();
        const string sql = @"
            SELECT
                u.*,
                COALESCE((SELECT SUM(CASE WHEN i.IsPaid = 1 AND i.PaidAmount = 0 THEN i.Amount ELSE i.PaidAmount END) FROM Installments i WHERE i.UnitId = u.Id), 0) AS PaidInstallmentsTotal,
                COALESCE((SELECT COUNT(*) FROM Installments i WHERE i.UnitId = u.Id AND i.IsPaid = 0 AND date(i.DueDate) < date('now', 'localtime')), 0) AS OverdueInstallmentsCount
            FROM Units u
            WHERE u.Id = @UnitId;";
        return conn.QueryFirstOrDefault<Unit>(sql, new { UnitId = unitId });
    }

    public int AddUnit(Unit unit)
    {
        using var conn = DatabaseHelper.GetConnection();
        using var tx = conn.BeginTransaction();

        const string sql = @"
            INSERT INTO Units (BuildingId, Level, UnitNumber, Status, UnitType, Rooms, AreaSqm, Price, CurrencyCode, BuyerName, BuyerPhone, SaleDate, DownPayment, Notes)
            VALUES (@BuildingId, @Level, @UnitNumber, @Status, @UnitType, @Rooms, @AreaSqm, @Price, @CurrencyCode, @BuyerName, @BuyerPhone, @SaleDate, @DownPayment, @Notes);
            SELECT last_insert_rowid();";

        int id = conn.ExecuteScalar<int>(sql, new
        {
            unit.BuildingId,
            unit.Level,
            unit.UnitNumber,
            unit.Status,
            unit.UnitType,
            unit.Rooms,
            unit.AreaSqm,
            unit.Price,
            unit.CurrencyCode,
            unit.BuyerName,
            unit.BuyerPhone,
            SaleDate = unit.SaleDate?.ToString("O"),
            unit.DownPayment,
            unit.Notes
        }, tx);

        // Expand building bounds automatically if unit is on a higher floor or exceeds units-per-level
        int countOnFloor = conn.ExecuteScalar<int>(
            "SELECT COUNT(*) FROM Units WHERE BuildingId = @Bid AND Level = @Lvl",
            new { Bid = unit.BuildingId, Lvl = unit.Level }, tx);

        conn.Execute(@"
            UPDATE Buildings
            SET NumberOfLevels = MAX(NumberOfLevels, @Lvl),
                UnitsPerLevel = MAX(UnitsPerLevel, @CountOnFloor)
            WHERE Id = @Bid;",
            new { Lvl = unit.Level, CountOnFloor = countOnFloor, Bid = unit.BuildingId }, tx);

        tx.Commit();
        LogActivity("Add Unit", unit.UnitNumber, $"Floor {unit.Level}, {unit.UnitType}, {CurrencyService.Format(unit.Price, unit.CurrencyCode)}");
        return id;
    }

    public void UpdateUnit(Unit unit)
    {
        using var conn = DatabaseHelper.GetConnection();
        const string sql = @"
            UPDATE Units SET
                UnitNumber = @UnitNumber,
                Status = @Status,
                UnitType = @UnitType,
                Rooms = @Rooms,
                AreaSqm = @AreaSqm,
                Price = @Price,
                CurrencyCode = @CurrencyCode,
                BuyerName = @BuyerName,
                BuyerPhone = @BuyerPhone,
                SaleDate = @SaleDate,
                DownPayment = @DownPayment,
                Notes = @Notes
            WHERE Id = @Id;";

        conn.Execute(sql, new
        {
            unit.Id,
            unit.UnitNumber,
            unit.Status,
            unit.UnitType,
            unit.Rooms,
            unit.AreaSqm,
            unit.Price,
            unit.CurrencyCode,
            unit.BuyerName,
            unit.BuyerPhone,
            SaleDate = unit.SaleDate?.ToString("O"),
            unit.DownPayment,
            unit.Notes
        });
        LogActivity("Update Unit", unit.UnitNumber, $"Status={unit.Status}, Price={CurrencyService.Format(unit.Price, unit.CurrencyCode)}, Buyer={unit.BuyerName}");
    }

    public void DeleteUnit(int unitId)
    {
        using var conn = DatabaseHelper.GetConnection();
        string num = conn.ExecuteScalar<string?>("SELECT UnitNumber FROM Units WHERE Id = @Id", new { Id = unitId }) ?? $"#{unitId}";
        conn.Execute("DELETE FROM Units WHERE Id = @Id", new { Id = unitId });
        LogActivity("Delete Unit", num, "Unit and its installments removed");
    }

    public int BulkUpdateUnits(
        int buildingId,
        int? floorFilter,
        string? statusFilter,
        decimal pricePercentChange,
        string? newCurrency,
        string? newUnitType)
    {
        var units = GetUnitsByBuilding(buildingId);
        var targets = units.Where(u =>
            (!floorFilter.HasValue || u.Level == floorFilter.Value) &&
            (string.IsNullOrEmpty(statusFilter) || statusFilter == "All" || u.Status.Equals(statusFilter, StringComparison.OrdinalIgnoreCase))
        ).ToList();

        if (targets.Count == 0) return 0;

        using var conn = DatabaseHelper.GetConnection();
        using var tx = conn.BeginTransaction();

        foreach (var u in targets)
        {
            decimal updatedPrice = u.Price;
            if (pricePercentChange != 0m)
            {
                updatedPrice = Math.Max(0m, Math.Round(u.Price * (1m + pricePercentChange / 100m), 2));
            }

            string updatedCurrency = string.IsNullOrEmpty(newCurrency) ? u.CurrencyCode : newCurrency;
            string updatedType = string.IsNullOrEmpty(newUnitType) ? u.UnitType : newUnitType;

            conn.Execute(
                "UPDATE Units SET Price = @Price, CurrencyCode = @Curr, UnitType = @Type WHERE Id = @Id",
                new { Price = updatedPrice, Curr = updatedCurrency, Type = updatedType, u.Id }, tx);
        }

        tx.Commit();
        LogActivity("Bulk Update", $"Building #{buildingId}", $"Updated {targets.Count} units (Price {pricePercentChange:+0.##;-0.##;0}%, Currency={newCurrency ?? "unchanged"}, Type={newUnitType ?? "unchanged"})");
        return targets.Count;
    }

    // --- Installments & Partial Payments ---
    public List<Installment> GetInstallmentsByUnit(int unitId)
    {
        using var conn = DatabaseHelper.GetConnection();
        return conn.Query<Installment>(
            "SELECT * FROM Installments WHERE UnitId = @UnitId ORDER BY InstallmentNumber ASC, DueDate ASC",
            new { UnitId = unitId }).ToList();
    }

    public List<Installment> GetInstallmentsByBuilding(int buildingId)
    {
        using var conn = DatabaseHelper.GetConnection();
        const string sql = @"
            SELECT
                i.*,
                u.UnitNumber,
                u.BuyerName,
                u.BuyerPhone,
                u.CurrencyCode
            FROM Installments i
            INNER JOIN Units u ON u.Id = i.UnitId
            WHERE u.BuildingId = @BuildingId
            ORDER BY i.IsPaid ASC, date(i.DueDate) ASC, u.UnitNumber ASC;";
        return conn.Query<Installment>(sql, new { BuildingId = buildingId }).ToList();
    }

    public List<Installment> GetPortfolioOverdueInstallments()
    {
        using var conn = DatabaseHelper.GetConnection();
        const string sql = @"
            SELECT
                i.*,
                p.Name AS ProjectName,
                b.Name AS BuildingName,
                u.UnitNumber,
                u.BuyerName,
                u.BuyerPhone,
                u.CurrencyCode
            FROM Installments i
            INNER JOIN Units u ON u.Id = i.UnitId
            INNER JOIN Buildings b ON b.Id = u.BuildingId
            INNER JOIN Projects p ON p.Id = b.ProjectId
            WHERE i.IsPaid = 0 AND date(i.DueDate) < date('now', 'localtime')
            ORDER BY date(i.DueDate) ASC;";
        return conn.Query<Installment>(sql).ToList();
    }

    public int AddInstallment(Installment installment)
    {
        using var conn = DatabaseHelper.GetConnection();
        const string sql = @"
            INSERT INTO Installments (UnitId, InstallmentNumber, DueDate, Amount, PaidAmount, IsPaid, PaidDate, PaymentMethod, ReferenceNumber, Notes)
            VALUES (@UnitId, @InstallmentNumber, @DueDate, @Amount, @PaidAmount, @IsPaid, @PaidDate, @PaymentMethod, @ReferenceNumber, @Notes);
            SELECT last_insert_rowid();";

        decimal paidAmt = installment.IsPaid ? installment.Amount : installment.PaidAmount;
        return conn.ExecuteScalar<int>(sql, new
        {
            installment.UnitId,
            installment.InstallmentNumber,
            DueDate = installment.DueDate.ToString("O"),
            installment.Amount,
            PaidAmount = paidAmt,
            IsPaid = installment.IsPaid ? 1 : 0,
            PaidDate = installment.PaidDate?.ToString("O"),
            installment.PaymentMethod,
            installment.ReferenceNumber,
            installment.Notes
        });
    }

    public void AddInstallmentsBatch(IEnumerable<Installment> installments)
    {
        var list = installments.ToList();
        if (list.Count == 0) return;

        using var conn = DatabaseHelper.GetConnection();
        using var tx = conn.BeginTransaction();
        const string sql = @"
            INSERT INTO Installments (UnitId, InstallmentNumber, DueDate, Amount, PaidAmount, IsPaid, PaidDate, PaymentMethod, ReferenceNumber, Notes)
            VALUES (@UnitId, @InstallmentNumber, @DueDate, @Amount, @PaidAmount, @IsPaid, @PaidDate, @PaymentMethod, @ReferenceNumber, @Notes);";

        foreach (var inst in list)
        {
            conn.Execute(sql, new
            {
                inst.UnitId,
                inst.InstallmentNumber,
                DueDate = inst.DueDate.ToString("O"),
                inst.Amount,
                PaidAmount = inst.IsPaid ? inst.Amount : inst.PaidAmount,
                IsPaid = inst.IsPaid ? 1 : 0,
                PaidDate = inst.PaidDate?.ToString("O"),
                inst.PaymentMethod,
                inst.ReferenceNumber,
                inst.Notes
            }, tx);
        }

        tx.Commit();
        LogActivity("Create Schedule", $"Unit #{list[0].UnitId}", $"Generated {list.Count} installment(s)");
    }

    public void RecordInstallmentPayment(int installmentId, decimal paymentAmount, string method, string referenceNumber, string notes)
    {
        using var conn = DatabaseHelper.GetConnection();
        var inst = conn.QueryFirstOrDefault<Installment>("SELECT * FROM Installments WHERE Id = @Id", new { Id = installmentId })
            ?? throw new InvalidOperationException("Installment not found.");

        decimal newPaid = Math.Min(inst.Amount, inst.EffectivePaidAmount + Math.Max(0m, paymentAmount));
        bool fullyPaid = newPaid >= inst.Amount - 0.005m;
        if (fullyPaid) newPaid = inst.Amount;

        string mergedNotes = string.IsNullOrWhiteSpace(notes) ? inst.Notes : notes.Trim();

        conn.Execute(@"
            UPDATE Installments
            SET PaidAmount = @PaidAmount,
                IsPaid = @IsPaid,
                PaidDate = @PaidDate,
                PaymentMethod = @Method,
                ReferenceNumber = @RefNo,
                Notes = @Notes
            WHERE Id = @Id;",
            new
            {
                Id = installmentId,
                PaidAmount = newPaid,
                IsPaid = fullyPaid ? 1 : 0,
                PaidDate = DateTime.Today.ToString("O"),
                Method = string.IsNullOrWhiteSpace(method) ? "Cash" : method,
                RefNo = referenceNumber?.Trim() ?? "",
                Notes = mergedNotes
            });

        LogActivity("Record Payment", $"Installment #{inst.InstallmentNumber}", $"Paid {paymentAmount:N2} via {method} (Ref: {referenceNumber})");
    }

    public void ToggleInstallmentPaid(int installmentId, bool isPaid)
    {
        using var conn = DatabaseHelper.GetConnection();
        var inst = conn.QueryFirstOrDefault<Installment>("SELECT * FROM Installments WHERE Id = @Id", new { Id = installmentId });
        if (inst == null) return;

        const string sql = @"
            UPDATE Installments
            SET IsPaid = @IsPaid,
                PaidAmount = @PaidAmount,
                PaidDate = @PaidDate
            WHERE Id = @Id;";
        conn.Execute(sql, new
        {
            Id = installmentId,
            IsPaid = isPaid ? 1 : 0,
            PaidAmount = isPaid ? inst.Amount : 0m,
            PaidDate = isPaid ? DateTime.Today.ToString("O") : null
        });
        LogActivity(isPaid ? "Mark Paid" : "Mark Unpaid", $"Installment #{inst.InstallmentNumber}", $"Unit #{inst.UnitId}, Amount={inst.Amount:N2}");
    }

    public void DeleteInstallment(int installmentId)
    {
        using var conn = DatabaseHelper.GetConnection();
        conn.Execute("DELETE FROM Installments WHERE Id = @Id", new { Id = installmentId });
        LogActivity("Delete Installment", $"#{installmentId}", "Removed installment record");
    }

    // --- Normalized Multi-Currency Stats ---
    public BuildingStats GetBuildingStats(int buildingId)
    {
        var units = GetUnitsByBuilding(buildingId);
        var installments = GetInstallmentsByBuilding(buildingId);
        var overdue = installments.Where(i => i.IsOverdue).ToList();

        string displayCurrency = CurrencyService.DisplayCurrency;

        decimal totalPortfolio = units.Sum(u => CurrencyService.Convert(u.Price, u.CurrencyCode, displayCurrency));
        decimal totalDown = units.Sum(u => CurrencyService.Convert(u.DownPayment, u.CurrencyCode, displayCurrency));
        decimal totalPaidInst = installments.Sum(i => CurrencyService.Convert(i.EffectivePaidAmount, i.CurrencyCode, displayCurrency));
        decimal totalOverdueAmt = overdue.Sum(i => CurrencyService.Convert(i.RemainingAmount, i.CurrencyCode, displayCurrency));

        return new BuildingStats
        {
            TotalUnits = units.Count,
            AvailableCount = units.Count(u => u.Status == "Available"),
            ReservedCount = units.Count(u => u.Status == "Reserved"),
            SoldCount = units.Count(u => u.Status == "Sold"),
            TotalPortfolioValue = totalPortfolio,
            CollectedDownPayments = totalDown,
            PaidInstallments = totalPaidInst,
            OverdueInstallmentsCount = overdue.Count,
            OverdueAmount = totalOverdueAmt,
            PrimaryCurrency = displayCurrency
        };
    }

    // --- Portfolio-Wide Clients Directory ---
    public List<ClientSummary> GetAllClientsSummary()
    {
        using var conn = DatabaseHelper.GetConnection();
        const string sql = @"
            SELECT
                u.*,
                COALESCE((SELECT SUM(CASE WHEN i.IsPaid = 1 AND i.PaidAmount = 0 THEN i.Amount ELSE i.PaidAmount END) FROM Installments i WHERE i.UnitId = u.Id), 0) AS PaidInstallmentsTotal,
                COALESCE((SELECT COUNT(*) FROM Installments i WHERE i.UnitId = u.Id AND i.IsPaid = 0 AND date(i.DueDate) < date('now', 'localtime')), 0) AS OverdueInstallmentsCount
            FROM Units u
            WHERE TRIM(COALESCE(u.BuyerName, '')) <> '';";

        var units = conn.Query<Unit>(sql).ToList();
        string displayCurrency = CurrencyService.DisplayCurrency;

        return units
            .GroupBy(u => u.BuyerName.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                decimal totalVal = g.Sum(u => CurrencyService.Convert(u.Price, u.CurrencyCode, displayCurrency));
                decimal totalCol = g.Sum(u => CurrencyService.Convert(u.TotalCollected, u.CurrencyCode, displayCurrency));
                string phone = g.Select(u => u.BuyerPhone).FirstOrDefault(p => !string.IsNullOrWhiteSpace(p)) ?? "";
                return new ClientSummary
                {
                    BuyerName = g.First().BuyerName.Trim(),
                    BuyerPhone = phone,
                    UnitsCount = g.Count(),
                    UnitsList = string.Join(", ", g.Select(u => u.UnitNumber)),
                    TotalValueDisplay = totalVal,
                    TotalCollectedDisplay = totalCol,
                    RemainingBalanceDisplay = Math.Max(0m, totalVal - totalCol),
                    OverdueCount = g.Sum(u => u.OverdueInstallmentsCount),
                    DisplayCurrency = displayCurrency
                };
            })
            .OrderByDescending(c => c.OverdueCount)
            .ThenByDescending(c => c.TotalValueDisplay)
            .ToList();
    }
}
