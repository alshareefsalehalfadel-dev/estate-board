using System.Data;
using System.Globalization;
using Dapper;
using Microsoft.Data.Sqlite;

namespace EstateBoard.Data;

internal sealed class SqliteDecimalTypeHandler : SqlMapper.TypeHandler<decimal>
{
    public override decimal Parse(object value) => value switch
    {
        decimal d => d,
        double dbl => Convert.ToDecimal(dbl, CultureInfo.InvariantCulture),
        float flt => Convert.ToDecimal(flt, CultureInfo.InvariantCulture),
        long l => l,
        int i => i,
        string s when decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) => parsed,
        _ => Convert.ToDecimal(value, CultureInfo.InvariantCulture)
    };

    public override void SetValue(IDbDataParameter parameter, decimal value)
    {
        parameter.Value = value;
    }
}

public static class DatabaseHelper
{
    static DatabaseHelper()
    {
        SqlMapper.AddTypeHandler(new SqliteDecimalTypeHandler());
    }

    public static string DbPath { get; private set; } = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory, "EstateBoard.db");

    public static string ConnectionString => new SqliteConnectionStringBuilder
    {
        DataSource = DbPath
    }.ToString();

    public static void UseCustomDatabasePath(string customDbPath)
    {
        SqliteConnection.ClearAllPools();
        DbPath = customDbPath;
    }

    public static SqliteConnection GetConnection()
    {
        var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var pragma = connection.CreateCommand();
        pragma.CommandText = @"
            PRAGMA foreign_keys = ON;
            PRAGMA journal_mode = WAL;
            PRAGMA busy_timeout = 5000;";
        pragma.ExecuteNonQuery();

        return connection;
    }

    public static void InitializeDatabase()
    {
        using var connection = GetConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS Projects (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Location TEXT DEFAULT '',
                Description TEXT DEFAULT '',
                DateCreated TEXT NOT NULL,
                CoverColorTheme TEXT DEFAULT '#2563EB'
            );

            CREATE TABLE IF NOT EXISTS Buildings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ProjectId INTEGER NOT NULL,
                Name TEXT NOT NULL,
                NumberOfLevels INTEGER NOT NULL DEFAULT 5,
                UnitsPerLevel INTEGER NOT NULL DEFAULT 3,
                FOREIGN KEY(ProjectId) REFERENCES Projects(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS Units (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BuildingId INTEGER NOT NULL,
                Level INTEGER NOT NULL,
                UnitNumber TEXT NOT NULL,
                Status TEXT NOT NULL DEFAULT 'Available',
                UnitType TEXT NOT NULL DEFAULT 'Apartment',
                Rooms INTEGER NOT NULL DEFAULT 3,
                AreaSqm REAL NOT NULL DEFAULT 120,
                Price NUMERIC NOT NULL DEFAULT 0,
                CurrencyCode TEXT NOT NULL DEFAULT 'USD',
                BuyerName TEXT DEFAULT '',
                BuyerPhone TEXT DEFAULT '',
                SaleDate TEXT NULL,
                DownPayment NUMERIC NOT NULL DEFAULT 0,
                Notes TEXT DEFAULT '',
                FOREIGN KEY(BuildingId) REFERENCES Buildings(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS Installments (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UnitId INTEGER NOT NULL,
                InstallmentNumber INTEGER NOT NULL,
                DueDate TEXT NOT NULL,
                Amount NUMERIC NOT NULL DEFAULT 0,
                PaidAmount NUMERIC NOT NULL DEFAULT 0,
                IsPaid INTEGER NOT NULL DEFAULT 0,
                PaidDate TEXT NULL,
                PaymentMethod TEXT NOT NULL DEFAULT 'Cash',
                ReferenceNumber TEXT NOT NULL DEFAULT '',
                Notes TEXT DEFAULT '',
                FOREIGN KEY(UnitId) REFERENCES Units(Id) ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS AppSettings (
                Key TEXT PRIMARY KEY,
                Value TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS ActivityLogs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Timestamp TEXT NOT NULL,
                ActionType TEXT NOT NULL,
                EntityName TEXT NOT NULL,
                Details TEXT DEFAULT ''
            );

            CREATE INDEX IF NOT EXISTS IX_Buildings_ProjectId ON Buildings(ProjectId);
            CREATE INDEX IF NOT EXISTS IX_Units_BuildingId ON Units(BuildingId);
            CREATE INDEX IF NOT EXISTS IX_Installments_UnitId ON Installments(UnitId);
            CREATE INDEX IF NOT EXISTS IX_Installments_DueDate ON Installments(DueDate);
            CREATE INDEX IF NOT EXISTS IX_ActivityLogs_Timestamp ON ActivityLogs(Timestamp);
        ";
        command.ExecuteNonQuery();

        ApplySafeMigrations(connection);
        SeedInitialDataIfEmpty(connection);
    }

    private static void ApplySafeMigrations(SqliteConnection connection)
    {
        var unitCols = GetTableColumns(connection, "PRAGMA table_info(Units);");
        if (!unitCols.Contains("UnitType"))
        {
            using var alter = connection.CreateCommand();
            alter.CommandText = "ALTER TABLE Units ADD COLUMN UnitType TEXT NOT NULL DEFAULT 'Apartment';";
            alter.ExecuteNonQuery();
        }
        if (!unitCols.Contains("Rooms"))
        {
            using var alter = connection.CreateCommand();
            alter.CommandText = "ALTER TABLE Units ADD COLUMN Rooms INTEGER NOT NULL DEFAULT 3;";
            alter.ExecuteNonQuery();
        }

        var instCols = GetTableColumns(connection, "PRAGMA table_info(Installments);");
        if (!instCols.Contains("PaidAmount"))
        {
            using var alter = connection.CreateCommand();
            alter.CommandText = "ALTER TABLE Installments ADD COLUMN PaidAmount NUMERIC NOT NULL DEFAULT 0;";
            alter.ExecuteNonQuery();
        }
        if (!instCols.Contains("PaymentMethod"))
        {
            using var alter = connection.CreateCommand();
            alter.CommandText = "ALTER TABLE Installments ADD COLUMN PaymentMethod TEXT NOT NULL DEFAULT 'Cash';";
            alter.ExecuteNonQuery();
        }
        if (!instCols.Contains("ReferenceNumber"))
        {
            using var alter = connection.CreateCommand();
            alter.CommandText = "ALTER TABLE Installments ADD COLUMN ReferenceNumber TEXT NOT NULL DEFAULT '';";
            alter.ExecuteNonQuery();
        }

        // Backfill PaidAmount for legacy rows that were marked IsPaid = 1 before partial payments existed
        using var backfill = connection.CreateCommand();
        backfill.CommandText = "UPDATE Installments SET PaidAmount = Amount WHERE IsPaid = 1 AND PaidAmount = 0;";
        backfill.ExecuteNonQuery();
    }

    private static HashSet<string> GetTableColumns(SqliteConnection connection, string pragmaLiteral)
    {
        var existingCols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var cmd = connection.CreateCommand();
        cmd.CommandText = pragmaLiteral switch
        {
            "PRAGMA table_info(Units);" => "PRAGMA table_info(Units);",
            "PRAGMA table_info(Installments);" => "PRAGMA table_info(Installments);",
            _ => throw new ArgumentOutOfRangeException(nameof(pragmaLiteral), "Unsupported table metadata query.")
        };
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            existingCols.Add(reader.GetString(1));
        }
        return existingCols;
    }

    public static void BackupDatabase(string destinationPath)
    {
        using var source = GetConnection();
        var destConnStr = new SqliteConnectionStringBuilder { DataSource = destinationPath }.ToString();
        using var destination = new SqliteConnection(destConnStr);
        destination.Open();
        source.BackupDatabase(destination);
    }

    public static void RestoreDatabase(string sourceBackupPath)
    {
        if (!File.Exists(sourceBackupPath))
            throw new FileNotFoundException("Backup file not found.", sourceBackupPath);

        var readOnlyConnStr = new SqliteConnectionStringBuilder
        {
            DataSource = sourceBackupPath,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString();

        using (var testConn = new SqliteConnection(readOnlyConnStr))
        {
            testConn.Open();
            using var check = testConn.CreateCommand();
            check.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('Projects','Buildings','Units');";
            var tablesFound = Convert.ToInt64(check.ExecuteScalar());
            if (tablesFound < 3)
                throw new InvalidDataException("The selected file is not a valid Estate Board database backup.");
        }

        string safetyBackup = Path.Combine(
            Path.GetDirectoryName(DbPath) ?? AppDomain.CurrentDomain.BaseDirectory,
            $"EstateBoard_pre_restore_{DateTime.Now:yyyyMMdd_HHmmss}.bak.db");

        if (File.Exists(DbPath))
        {
            BackupDatabase(safetyBackup);
        }

        SqliteConnection.ClearAllPools();

        using var src = new SqliteConnection(readOnlyConnStr);
        src.Open();
        using var dst = new SqliteConnection(ConnectionString);
        dst.Open();
        src.BackupDatabase(dst);

        InitializeDatabase();
    }

    private static void SeedInitialDataIfEmpty(SqliteConnection connection)
    {
        using var countCmd = connection.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(*) FROM Projects;";
        var count = Convert.ToInt64(countCmd.ExecuteScalar());
        if (count > 0) return;

        using var tx = connection.BeginTransaction();
        using var cmd = connection.CreateCommand();
        cmd.Transaction = tx;

        cmd.CommandText = @"
            INSERT INTO Projects (Name, Location, Description, DateCreated, CoverColorTheme)
            VALUES ('Al-Yasmin Residences', 'Downtown District', 'Flagship residential development', @date, '#2563EB');
            SELECT last_insert_rowid();
        ";
        cmd.Parameters.AddWithValue("@date", DateTime.UtcNow.ToString("O"));
        var projectId = Convert.ToInt32(cmd.ExecuteScalar());

        cmd.Parameters.Clear();
        cmd.CommandText = @"
            INSERT INTO Buildings (ProjectId, Name, NumberOfLevels, UnitsPerLevel)
            VALUES (@pid, 'Tower A', 5, 3);
            SELECT last_insert_rowid();
        ";
        cmd.Parameters.AddWithValue("@pid", projectId);
        var buildingId = Convert.ToInt32(cmd.ExecuteScalar());

        var statuses = new[] { "Available", "Reserved", "Sold" };
        var buyers = new[] { "Tariq Al-Mansoor", "Lina Haddad", "Omar Khaled", "Nour Al-Din", "Sami Darwish", "Huda Kanaan" };
        var rng = new Random(42);
        int buyerIdx = 0;

        for (int level = 1; level <= 5; level++)
        {
            for (int u = 1; u <= 3; u++)
            {
                string status = statuses[(level + u) % 3];
                string unitNum = $"L{level}-A{u}";
                string unitType = level == 5 && u == 3 ? "Penthouse" : (level == 1 ? "Duplex" : "Apartment");
                int rooms = unitType == "Penthouse" ? 5 : (u + 1);
                double area = 115 + (u * 15) + (level == 5 ? 30 : 0);
                decimal price = 85000m + (level * 4000m) + (u * 5000m);
                string buyer = status == "Available" ? "" : buyers[buyerIdx++ % buyers.Length];
                string phone = status == "Available" ? "" : $"+963 9{rng.Next(30, 99)} {rng.Next(100, 999)} {rng.Next(100, 999)}";
                decimal down = status == "Sold" ? price * 0.25m : (status == "Reserved" ? 5000m : 0m);

                cmd.Parameters.Clear();
                cmd.CommandText = @"
                    INSERT INTO Units (BuildingId, Level, UnitNumber, Status, UnitType, Rooms, AreaSqm, Price, CurrencyCode, BuyerName, BuyerPhone, SaleDate, DownPayment, Notes)
                    VALUES (@bid, @lvl, @num, @st, @utype, @rooms, @area, @price, 'USD', @buyer, @phone, @sdate, @down, '');
                    SELECT last_insert_rowid();
                ";
                cmd.Parameters.AddWithValue("@bid", buildingId);
                cmd.Parameters.AddWithValue("@lvl", level);
                cmd.Parameters.AddWithValue("@num", unitNum);
                cmd.Parameters.AddWithValue("@st", status);
                cmd.Parameters.AddWithValue("@utype", unitType);
                cmd.Parameters.AddWithValue("@rooms", rooms);
                cmd.Parameters.AddWithValue("@area", area);
                cmd.Parameters.AddWithValue("@price", price);
                cmd.Parameters.AddWithValue("@buyer", buyer);
                cmd.Parameters.AddWithValue("@phone", phone);
                cmd.Parameters.AddWithValue("@sdate", status == "Sold" ? DateTime.Today.AddDays(-rng.Next(20, 90)).ToString("O") : DBNull.Value);
                cmd.Parameters.AddWithValue("@down", down);
                int unitId = Convert.ToInt32(cmd.ExecuteScalar());

                if (status == "Sold")
                {
                    decimal remaining = price - down;
                    decimal perInst = Math.Round(remaining / 4m, 2);
                    for (int k = 1; k <= 4; k++)
                    {
                        bool isPaid = k == 1;
                        decimal instAmt = k == 4 ? remaining - (perInst * 3) : perInst;
                        DateTime due = DateTime.Today.AddMonths(k - 2);
                        cmd.Parameters.Clear();
                        cmd.CommandText = @"
                            INSERT INTO Installments (UnitId, InstallmentNumber, DueDate, Amount, PaidAmount, IsPaid, PaidDate, PaymentMethod, ReferenceNumber, Notes)
                            VALUES (@uid, @inum, @due, @amt, @paidAmt, @paid, @pdate, @method, @refNo, @notes);
                        ";
                        cmd.Parameters.AddWithValue("@uid", unitId);
                        cmd.Parameters.AddWithValue("@inum", k);
                        cmd.Parameters.AddWithValue("@due", due.ToString("O"));
                        cmd.Parameters.AddWithValue("@amt", instAmt);
                        cmd.Parameters.AddWithValue("@paidAmt", isPaid ? instAmt : 0m);
                        cmd.Parameters.AddWithValue("@paid", isPaid ? 1 : 0);
                        cmd.Parameters.AddWithValue("@pdate", isPaid ? due.AddDays(-2).ToString("O") : DBNull.Value);
                        cmd.Parameters.AddWithValue("@method", isPaid ? "Bank Transfer" : "Cash");
                        cmd.Parameters.AddWithValue("@refNo", isPaid ? $"REC-{unitId:D3}-{k}" : "");
                        cmd.Parameters.AddWithValue("@notes", $"Quarterly installment #{k}");
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        tx.Commit();
    }
}
