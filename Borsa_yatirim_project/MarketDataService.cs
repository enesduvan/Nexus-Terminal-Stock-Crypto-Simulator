using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Borsa_yatirim_project
{
    public class MarketData
    {
        public string Symbol        { get; set; }
        public string Name          { get; set; }
        public decimal Price        { get; set; }
        public decimal ChangePercent{ get; set; }
        public bool IsCrypto        { get; set; }
    }

    public static class MarketDataService
    {
        private static readonly HttpClient _httpClient = new HttpClient();
        private static readonly Random _random = new Random();

        // ── Simüle edilen hisse senedi başlangıç cache'i ────────────────
        private static readonly Dictionary<string, MarketData> _stockCache =
            new Dictionary<string, MarketData>
            {
                { "TSLA", new MarketData { Symbol = "TSLA", Name = "Tesla",           Price = 195.40m,  ChangePercent = 0.84m,  IsCrypto = false } },
                { "NVDA", new MarketData { Symbol = "NVDA", Name = "NVIDIA",          Price = 720.10m,  ChangePercent = 5.12m,  IsCrypto = false } },
                { "AAPL", new MarketData { Symbol = "AAPL", Name = "Apple",           Price = 183.50m,  ChangePercent = -0.32m, IsCrypto = false } },
                { "MSFT", new MarketData { Symbol = "MSFT", Name = "Microsoft",       Price = 415.20m,  ChangePercent = 1.15m,  IsCrypto = false } },
                { "AMZN", new MarketData { Symbol = "AMZN", Name = "Amazon",          Price = 185.90m,  ChangePercent = 2.30m,  IsCrypto = false } },
                { "GOOGL",new MarketData { Symbol = "GOOGL",Name = "Alphabet",        Price = 170.40m,  ChangePercent = 0.55m,  IsCrypto = false } },
            };

        // ── Crypto name map ─────────────────────────────────────────────
        private static readonly Dictionary<string, string> _cryptoNames =
            new Dictionary<string, string>
            {
                { "BTC",  "Bitcoin"  },
                { "ETH",  "Ethereum" },
                { "SOL",  "Solana"   },
                { "BNB",  "BNB"      },
                { "XRP",  "XRP"      },
                { "ADA",  "Cardano"  },
            };

        /// <summary>
        /// Binance API'den canlı kripto fiyatlarını çeker ve simüle edilmiş hisse
        /// fiyatlarını birleştirerek döner. API hata verirse fallback değerler kullanılır.
        /// </summary>
        public static async Task<List<MarketData>> GetLivePricesAsync()
        {
            var results = new List<MarketData>();

            try
            {
                System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
                _httpClient.Timeout = TimeSpan.FromSeconds(8);

                // BTC, ETH, SOL, BNB, XRP, ADA
                string url = "https://api.binance.com/api/v3/ticker/24hr?symbols=%5B%22BTCUSDT%22,%22ETHUSDT%22,%22SOLUSDT%22,%22BNBUSDT%22,%22XRPUSDT%22,%22ADAUSDT%22%5D";
                string json = await _httpClient.GetStringAsync(url);

                // Regex parse – Newtonsoft bağımlılığı olmadan
                var matches = Regex.Matches(json,
                    "\"symbol\":\"(?<symbol>[^\"]+)\".*?\"lastPrice\":\"(?<price>[^\"]+)\".*?\"priceChangePercent\":\"(?<change>[^\"]+)\"");

                foreach (Match m in matches)
                {
                    string rawSym = m.Groups["symbol"].Value;
                    string sym    = rawSym.Replace("USDT", "");

                    if (decimal.TryParse(m.Groups["price"].Value,  NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price) &&
                        decimal.TryParse(m.Groups["change"].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal change))
                    {
                        results.Add(new MarketData
                        {
                            Symbol        = sym,
                            Name          = _cryptoNames.TryGetValue(sym, out string nm) ? nm : sym,
                            Price         = price,
                            ChangePercent = change,
                            IsCrypto      = true
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("[MarketData] API Error: " + ex.Message + " – using fallback prices.");
                // Fallback kripto fiyatları – rastgele hafif dalgalanma ekle
                results.Add(RandomFuzz(new MarketData { Symbol = "BTC",  Name = "Bitcoin",  Price = 62100.50m, ChangePercent = 3.12m,  IsCrypto = true }));
                results.Add(RandomFuzz(new MarketData { Symbol = "ETH",  Name = "Ethereum", Price = 2997.20m,  ChangePercent = -1.45m, IsCrypto = true }));
                results.Add(RandomFuzz(new MarketData { Symbol = "SOL",  Name = "Solana",   Price = 143.80m,   ChangePercent = 5.22m,  IsCrypto = true }));
                results.Add(RandomFuzz(new MarketData { Symbol = "BNB",  Name = "BNB",      Price = 598.40m,   ChangePercent = 0.88m,  IsCrypto = true }));
                results.Add(RandomFuzz(new MarketData { Symbol = "XRP",  Name = "XRP",      Price = 0.5120m,   ChangePercent = -0.40m, IsCrypto = true }));
                results.Add(RandomFuzz(new MarketData { Symbol = "ADA",  Name = "Cardano",  Price = 0.4450m,   ChangePercent = 1.10m,  IsCrypto = true }));
            }

            // Hisse senetleri – her güncellemede ±0.5% simüle et
            foreach (var kvp in _stockCache)
            {
                var s = kvp.Value;
                decimal vol = (decimal)(_random.NextDouble() * 0.01 - 0.005);
                s.Price         = Math.Max(s.Price + s.Price * vol, 1m);
                s.ChangePercent = Math.Round(s.ChangePercent + vol * 100, 2);

                results.Add(new MarketData
                {
                    Symbol        = s.Symbol,
                    Name          = s.Name,
                    Price         = Math.Round(s.Price, 2),
                    ChangePercent = s.ChangePercent,
                    IsCrypto      = false
                });
            }

            return results;
        }

        // ── Fallback verilerine küçük rastgele dalgalanma ekler ─────────
        private static MarketData RandomFuzz(MarketData d)
        {
            decimal vol = (decimal)(_random.NextDouble() * 0.006 - 0.003);
            d.Price         = Math.Round(d.Price * (1 + vol), 2);
            d.ChangePercent = Math.Round(d.ChangePercent + vol * 100, 2);
            return d;
        }
    }
}
