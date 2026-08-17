using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace Borsa_yatirim_project
{
    /// <summary>
    /// Central data-access layer for Nexus Terminal.
    /// Uses SQL Server when available and falls back to a fully interactive
    /// in-memory simulator when the database is offline.
    /// </summary>
    public class DatabaseHelper
    {
        private static readonly string _connStr;
        private static bool _dbAvailable = true;

        private static decimal _offlineCashBalance = 6725.00m;
        private static readonly object _offlineSync = new object();
        private static DataTable _offlinePortfolio;
        private static DataTable _offlineTransactions;

        static DatabaseHelper()
        {
            try
            {
                _connStr = ConfigurationManager.ConnectionStrings["NexusDB"]?.ConnectionString;
                if (string.IsNullOrWhiteSpace(_connStr))
                {
                    _dbAvailable = false;
                    LogInfo("Connection string 'NexusDB' not found. Running in offline mode.");
                }
            }
            catch (Exception ex)
            {
                _dbAvailable = false;
                LogError("Configuration read failed. Running in offline mode. " + ex.Message);
            }

            InitializeOfflineStore();
        }

        public bool IsOnline
        {
            get { return _dbAvailable; }
        }

        private SqlConnection OpenConnection()
        {
            var conn = new SqlConnection(_connStr);
            conn.Open();
            return conn;
        }

        public bool ExecuteTrade(int userId, string assetSymbol, decimal amount, string tradeType)
        {
            if (string.IsNullOrWhiteSpace(assetSymbol))
            {
                throw new ArgumentException("Asset symbol cannot be empty.", nameof(assetSymbol));
            }

            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be greater than zero.");
            }

            tradeType = (tradeType ?? string.Empty).Trim().ToUpperInvariant();
            if (tradeType != "BUY" && tradeType != "SELL")
            {
                throw new ArgumentException("tradeType must be BUY or SELL.", nameof(tradeType));
            }

            if (!_dbAvailable)
            {
                return ExecuteOfflineTrade(assetSymbol, amount, tradeType);
            }

            try
            {
                using (var connection = OpenConnection())
                using (var command = new SqlCommand("sp_VarlikIslemi", connection))
                {
                    command.CommandType = CommandType.StoredProcedure;

                    command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    command.Parameters.Add("@AssetSymbol", SqlDbType.NVarChar, 20).Value = assetSymbol;
                    command.Parameters.Add("@Amount", SqlDbType.Decimal).Value = amount;
                    command.Parameters["@Amount"].Precision = 18;
                    command.Parameters["@Amount"].Scale = 4;
                    command.Parameters.Add("@TradeType", SqlDbType.NVarChar, 10).Value = tradeType;

                    var msgParam = command.Parameters.Add("@StatusMessage", SqlDbType.NVarChar, 500);
                    msgParam.Direction = ParameterDirection.Output;

                    command.ExecuteNonQuery();

                    string statusMessage = msgParam.Value?.ToString() ?? string.Empty;
                    LogInfo(string.Format(
                        CultureInfo.InvariantCulture,
                        "Trade OK | User:{0} {1} {2} ${3:F2} | {4}",
                        userId,
                        tradeType,
                        assetSymbol,
                        amount,
                        statusMessage));
                    return true;
                }
            }
            catch (SqlException sqlEx)
            {
                LogError("SQL error during trade | Code:" + sqlEx.Number + " | " + sqlEx.Message);
                throw new ApplicationException("Trade could not be completed: " + sqlEx.Message, sqlEx);
            }
        }

        public decimal GetUserBalance(int userId)
        {
            if (!_dbAvailable)
            {
                return _offlineCashBalance;
            }

            try
            {
                const string sql = "SELECT Balance FROM Users WHERE UserId = @UserId";
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    var result = cmd.ExecuteScalar();
                    return result == DBNull.Value || result == null ? 0m : Convert.ToDecimal(result);
                }
            }
            catch (Exception ex)
            {
                LogError("GetUserBalance: " + ex.Message);
                return 0m;
            }
        }

        public string GetUserName(int userId)
        {
            if (!_dbAvailable)
            {
                return "Alex Chen";
            }

            try
            {
                const string sql = "SELECT Username FROM Users WHERE UserId = @UserId";
                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    var result = cmd.ExecuteScalar();
                    return result?.ToString() ?? "Trader";
                }
            }
            catch (Exception ex)
            {
                LogError("GetUserName: " + ex.Message);
                return "Alex Chen";
            }
        }

        public DataTable GetPortfolio(int userId)
        {
            if (!_dbAvailable)
            {
                lock (_offlineSync)
                {
                    return _offlinePortfolio.Copy();
                }
            }

            try
            {
                const string sql = @"
                    SELECT  a.Symbol        AS [Asset],
                            a.Name          AS [Asset Name],
                            p.Quantity,
                            p.AvgBuyPrice   AS [Avg. Price],
                            p.Quantity * a.CurrentPrice AS [Current Value],
                            a.Change24h     AS [24h Change]
                    FROM    Portfolio p
                    INNER JOIN Assets a ON a.Symbol = p.AssetSymbol
                    WHERE   p.UserId = @UserId
                    ORDER BY [Current Value] DESC";

                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(sql, conn))
                using (var adapter = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    var table = new DataTable();
                    adapter.Fill(table);
                    return table;
                }
            }
            catch (Exception ex)
            {
                LogError("GetPortfolio: " + ex.Message);
                lock (_offlineSync)
                {
                    return _offlinePortfolio.Copy();
                }
            }
        }

        public DataTable GetTransactionHistory(int userId, int topN = 50)
        {
            if (!_dbAvailable)
            {
                return GetOfflineTransactions(topN);
            }

            try
            {
                string sql = $@"
                    SELECT TOP {topN}
                        t.TradeDate     AS [Date],
                        t.TradeType     AS [Side],
                        t.AssetSymbol   AS [Symbol],
                        t.Quantity      AS [Quantity],
                        t.PricePerUnit  AS [Price],
                        t.TotalAmount   AS [Total]
                    FROM   dbo.Transactions t
                    WHERE  t.UserId = @UserId
                    ORDER BY t.TradeDate DESC";

                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(sql, conn))
                using (var adapter = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                    var table = new DataTable();
                    adapter.Fill(table);
                    return table;
                }
            }
            catch (Exception ex)
            {
                LogError("GetTransactionHistory: " + ex.Message);
                return GetOfflineTransactions(topN);
            }
        }

        public (decimal Invested, decimal CurrentValue) GetPortfolioStats(int userId)
        {
            if (!_dbAvailable)
            {
                lock (_offlineSync)
                {
                    decimal invested = 0m;
                    decimal currentValue = 0m;

                    foreach (DataRow row in _offlinePortfolio.Rows)
                    {
                        decimal quantity = Convert.ToDecimal(row["Quantity"], CultureInfo.InvariantCulture);
                        decimal avgPrice = Convert.ToDecimal(row["Avg. Price"], CultureInfo.InvariantCulture);
                        decimal value = Convert.ToDecimal(row["Current Value"], CultureInfo.InvariantCulture);

                        invested += quantity * avgPrice;
                        currentValue += value;
                    }

                    return (invested, currentValue);
                }
            }

            try
            {
                const string sql = @"
                    SELECT
                        SUM(p.Quantity * p.AvgBuyPrice) AS Invested,
                        SUM(p.Quantity * a.CurrentPrice) AS CurrentValue
                    FROM Portfolio p
                    INNER JOIN Assets a ON a.Symbol = p.AssetSymbol
                    WHERE p.UserId = @UserId";

                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            decimal invested = reader.IsDBNull(0) ? 0m : reader.GetDecimal(0);
                            decimal current = reader.IsDBNull(1) ? 0m : reader.GetDecimal(1);
                            return (invested, current);
                        }
                    }
                }

                return (0m, 0m);
            }
            catch (Exception ex)
            {
                LogError("GetPortfolioStats: " + ex.Message);
                lock (_offlineSync)
                {
                    decimal invested = 0m;
                    decimal currentValue = 0m;

                    foreach (DataRow row in _offlinePortfolio.Rows)
                    {
                        decimal quantity = Convert.ToDecimal(row["Quantity"], CultureInfo.InvariantCulture);
                        decimal avgPrice = Convert.ToDecimal(row["Avg. Price"], CultureInfo.InvariantCulture);
                        decimal value = Convert.ToDecimal(row["Current Value"], CultureInfo.InvariantCulture);

                        invested += quantity * avgPrice;
                        currentValue += value;
                    }

                    return (invested, currentValue);
                }
            }
        }

        public DataTable GetLeaderboard(int topN = 10)
        {
            if (!_dbAvailable)
            {
                return GetMockLeaderboard(topN);
            }

            try
            {
                string sql = $@"
                    SELECT TOP {topN}
                        ROW_NUMBER() OVER (ORDER BY
                            (u.Balance + ISNULL(SUM(p.Quantity * a.CurrentPrice),0)) DESC) AS [Rank],
                        u.Username                                AS [Trader],
                        u.Balance                                 AS [Cash],
                        ISNULL(SUM(p.Quantity * a.CurrentPrice),0) AS [Portfolio Value],
                        u.Balance + ISNULL(SUM(p.Quantity * a.CurrentPrice),0) AS [Total Wealth]
                    FROM Users u
                    LEFT JOIN Portfolio p  ON p.UserId = u.UserId
                    LEFT JOIN Assets a     ON a.Symbol = p.AssetSymbol
                    GROUP BY u.UserId, u.Username, u.Balance
                    ORDER BY [Total Wealth] DESC";

                using (var conn = OpenConnection())
                using (var cmd = new SqlCommand(sql, conn))
                using (var adapter = new SqlDataAdapter(cmd))
                {
                    var table = new DataTable();
                    adapter.Fill(table);
                    return table;
                }
            }
            catch (Exception ex)
            {
                LogError("GetLeaderboard: " + ex.Message);
                return GetMockLeaderboard(topN);
            }
        }

        private static void InitializeOfflineStore()
        {
            lock (_offlineSync)
            {
                _offlinePortfolio = new DataTable();
                _offlinePortfolio.Columns.Add("Asset");
                _offlinePortfolio.Columns.Add("Asset Name");
                _offlinePortfolio.Columns.Add("Quantity", typeof(decimal));
                _offlinePortfolio.Columns.Add("Avg. Price", typeof(decimal));
                _offlinePortfolio.Columns.Add("Current Value", typeof(decimal));
                _offlinePortfolio.Columns.Add("24h Change", typeof(decimal));

                _offlinePortfolio.Rows.Add("BTC", "Bitcoin", 1.2500m, 42100.50m, 55125.00m, 3.12m);
                _offlinePortfolio.Rows.Add("ETH", "Ethereum", 14.5000m, 2105.20m, 32625.00m, -1.45m);
                _offlinePortfolio.Rows.Add("TSLA", "Tesla Inc.", 85.00m, 195.40m, 17425.00m, 0.84m);
                _offlinePortfolio.Rows.Add("NVDA", "NVIDIA Corp.", 25.00m, 720.10m, 19325.00m, 5.12m);

                _offlineTransactions = new DataTable();
                _offlineTransactions.Columns.Add("Date", typeof(DateTime));
                _offlineTransactions.Columns.Add("Side");
                _offlineTransactions.Columns.Add("Symbol");
                _offlineTransactions.Columns.Add("Quantity", typeof(decimal));
                _offlineTransactions.Columns.Add("Price", typeof(decimal));
                _offlineTransactions.Columns.Add("Total", typeof(decimal));

                var now = DateTime.Now;
                _offlineTransactions.Rows.Add(now.AddMinutes(-30), "BUY", "BTC", 0.1200m, 44100.00m, 5292.00m);
                _offlineTransactions.Rows.Add(now.AddHours(-3), "SELL", "ETH", 1.2500m, 2245.00m, 2806.25m);
                _offlineTransactions.Rows.Add(now.AddHours(-6), "BUY", "NVDA", 10.00m, 718.50m, 7185.00m);
                _offlineTransactions.Rows.Add(now.AddDays(-1), "BUY", "TSLA", 20.00m, 193.00m, 3860.00m);
                _offlineTransactions.Rows.Add(now.AddDays(-2), "BUY", "ETH", 5.0000m, 2080.00m, 10400.00m);
                _offlineTransactions.Rows.Add(now.AddDays(-3), "BUY", "BTC", 1.0000m, 40000.00m, 40000.00m);
            }
        }

        private static bool ExecuteOfflineTrade(string assetSymbol, decimal amount, string tradeType)
        {
            lock (_offlineSync)
            {
                DataRow row = FindPortfolioRow(assetSymbol);
                if (row == null)
                {
                    row = _offlinePortfolio.NewRow();
                    row["Asset"] = assetSymbol;
                    row["Asset Name"] = GetOfflineAssetName(assetSymbol);
                    row["Quantity"] = 0m;
                    row["Avg. Price"] = GetOfflineReferencePrice(assetSymbol);
                    row["Current Value"] = 0m;
                    row["24h Change"] = 0m;
                    _offlinePortfolio.Rows.Add(row);
                }

                decimal referencePrice = GetOfflineReferencePrice(assetSymbol);
                if (referencePrice <= 0m)
                {
                    referencePrice = Convert.ToDecimal(row["Avg. Price"], CultureInfo.InvariantCulture);
                }

                decimal quantity = Convert.ToDecimal(row["Quantity"], CultureInfo.InvariantCulture);
                decimal avgPrice = Convert.ToDecimal(row["Avg. Price"], CultureInfo.InvariantCulture);
                decimal change24h = Convert.ToDecimal(row["24h Change"], CultureInfo.InvariantCulture);
                decimal tradeQuantity = amount / referencePrice;

                if (tradeType == "BUY")
                {
                    if (amount > _offlineCashBalance)
                    {
                        throw new ApplicationException("Insufficient cash balance for this buy order.");
                    }

                    decimal newQuantity = quantity + tradeQuantity;
                    decimal weightedCost = (quantity * avgPrice) + amount;
                    decimal newAvgPrice = newQuantity <= 0m ? referencePrice : weightedCost / newQuantity;

                    row["Quantity"] = newQuantity;
                    row["Avg. Price"] = Math.Round(newAvgPrice, 2);
                    row["Current Value"] = Math.Round(newQuantity * referencePrice, 2);
                    row["24h Change"] = change24h;

                    _offlineCashBalance -= amount;
                    AddOfflineTransaction("BUY", assetSymbol, tradeQuantity, referencePrice, amount);
                    return true;
                }

                if (tradeQuantity > quantity)
                {
                    throw new ApplicationException("Not enough quantity available for this sell order.");
                }

                decimal remainingQuantity = quantity - tradeQuantity;
                row["Quantity"] = remainingQuantity;
                row["Current Value"] = Math.Round(remainingQuantity * referencePrice, 2);
                row["24h Change"] = change24h;

                _offlineCashBalance += amount;
                AddOfflineTransaction("SELL", assetSymbol, tradeQuantity, referencePrice, amount);

                if (remainingQuantity <= 0.000001m)
                {
                    _offlinePortfolio.Rows.Remove(row);
                }

                return true;
            }
        }

        private static void AddOfflineTransaction(string side, string symbol, decimal quantity, decimal price, decimal total)
        {
            var row = _offlineTransactions.NewRow();
            row["Date"] = DateTime.Now;
            row["Side"] = side;
            row["Symbol"] = symbol;
            row["Quantity"] = quantity;
            row["Price"] = price;
            row["Total"] = total;
            _offlineTransactions.Rows.InsertAt(row, 0);
        }

        private static DataRow FindPortfolioRow(string symbol)
        {
            foreach (DataRow row in _offlinePortfolio.Rows)
            {
                if (string.Equals(Convert.ToString(row["Asset"]), symbol, StringComparison.OrdinalIgnoreCase))
                {
                    return row;
                }
            }

            return null;
        }

        private static decimal GetOfflineReferencePrice(string symbol)
        {
            switch ((symbol ?? string.Empty).ToUpperInvariant())
            {
                case "BTC":
                    return 44100.00m;
                case "ETH":
                    return 2250.00m;
                case "SOL":
                    return 152.40m;
                case "TSLA":
                    return 205.00m;
                case "NVDA":
                    return 773.00m;
                case "AAPL":
                    return 188.00m;
                default:
                    return 100.00m;
            }
        }

        private static string GetOfflineAssetName(string symbol)
        {
            switch ((symbol ?? string.Empty).ToUpperInvariant())
            {
                case "BTC":
                    return "Bitcoin";
                case "ETH":
                    return "Ethereum";
                case "SOL":
                    return "Solana";
                case "TSLA":
                    return "Tesla Inc.";
                case "NVDA":
                    return "NVIDIA Corp.";
                case "AAPL":
                    return "Apple Inc.";
                default:
                    return symbol;
            }
        }

        private static DataTable GetOfflineTransactions(int topN)
        {
            lock (_offlineSync)
            {
                var clone = _offlineTransactions.Clone();
                int count = Math.Min(topN, _offlineTransactions.Rows.Count);
                for (int i = 0; i < count; i++)
                {
                    clone.ImportRow(_offlineTransactions.Rows[i]);
                }

                return clone;
            }
        }

        private static DataTable GetMockLeaderboard(int topN)
        {
            var dt = new DataTable();
            dt.Columns.Add("Rank", typeof(int));
            dt.Columns.Add("Trader");
            dt.Columns.Add("Cash", typeof(decimal));
            dt.Columns.Add("Portfolio Value", typeof(decimal));
            dt.Columns.Add("Total Wealth", typeof(decimal));

            dt.Rows.Add(1, "Alex Chen", 6725.00m, 124500.00m, 131225.00m);
            dt.Rows.Add(2, "Sophia Lin", 48200.00m, 89500.00m, 137700.00m);
            dt.Rows.Add(3, "Marcus Webb", 31000.00m, 95000.00m, 126000.00m);
            dt.Rows.Add(4, "Yuki Tanaka", 55000.00m, 61000.00m, 116000.00m);
            dt.Rows.Add(5, "Ivan Petrov", 10000.00m, 99000.00m, 109000.00m);
            dt.Rows.Add(6, "Enes Yilmaz", 40000.00m, 60000.00m, 100000.00m);
            dt.Rows.Add(7, "Layla Hassan", 25000.00m, 70000.00m, 95000.00m);
            dt.Rows.Add(8, "Carlos Reyes", 15000.00m, 75000.00m, 90000.00m);
            dt.Rows.Add(9, "Emma Schmidt", 60000.00m, 25000.00m, 85000.00m);
            dt.Rows.Add(10, "Raj Patel", 50000.00m, 30000.00m, 80000.00m);

            while (dt.Rows.Count > topN)
            {
                dt.Rows.RemoveAt(dt.Rows.Count - 1);
            }

            return dt;
        }

        private static void LogInfo(string message)
        {
            Console.WriteLine("[INFO  " + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "] " + message);
        }

        private static void LogError(string message)
        {
            Console.Error.WriteLine("[ERROR " + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "] " + message);
        }
    }
}
