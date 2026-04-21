using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Linq;
using Newtonsoft.Json.Linq;
using Microsoft.Data.SqlClient;
using AssetPerformanceManager.Data;

namespace AssetPerformanceManager.Services
{
    public class ApiService
    {
        private static readonly HttpClient client = new HttpClient();
        private readonly string[] usStocks = { "AAPL", "TSLA", "NVDA", "MSFT", "AMZN", "GOOGL", "META" };

        private decimal _usdToByn = 3.20m;
        private decimal _rubToByn = 3.50m;

        public async Task UpdateAllPricesFromWeb()
        {
            await UpdateBynRates();
            var dt = DbHelper.ExecuteQuery("SELECT AssetID, Ticker, Category FROM Assets");

            foreach (System.Data.DataRow row in dt.Rows)
            {
                int id = Convert.ToInt32(row["AssetID"]);
                string ticker = row["Ticker"].ToString().Trim();
                string category = row["Category"].ToString().Trim();
                decimal finalPriceInByn = 0;

                try
                {
                    if (category.Equals("Криптовалюта", StringComparison.OrdinalIgnoreCase))
                    {
                        decimal priceInUsd = await GetCryptoPrice(ticker);
                        finalPriceInByn = priceInUsd * _usdToByn;
                    }
                    else if (usStocks.Contains(ticker.ToUpper()))
                    {
                        decimal priceInUsd = await GetYahooPrice(ticker);
                        finalPriceInByn = priceInUsd * _usdToByn;
                    }
                    else
                    {
                        decimal priceInRub = await GetMoexPrice(ticker, category);
                        finalPriceInByn = (priceInRub / 100) * _rubToByn;
                    }

                    if (finalPriceInByn > 0)
                    {
                        string sql = "UPDATE Assets SET CurrentPrice = @p WHERE AssetID = @id";
                        DbHelper.ExecuteNonQuery(sql, new SqlParameter[] {
                            new SqlParameter("@p", Math.Round(finalPriceInByn, 4)),
                            new SqlParameter("@id", id)
                        });
                    }
                }
                catch { }
            }
        }

        public async Task UpdateBynRates()
        {
            try
            {
                string usdUrl = "https://api.nbrb.by/exrates/rates/431";
                string rubUrl = "https://api.nbrb.by/exrates/rates/451";

                var usdResponse = await client.GetStringAsync(usdUrl);
                _usdToByn = Convert.ToDecimal(JObject.Parse(usdResponse)["Cur_OfficialRate"]);

                var rubResponse = await client.GetStringAsync(rubUrl);
                _rubToByn = Convert.ToDecimal(JObject.Parse(rubResponse)["Cur_OfficialRate"]);
            }
            catch { }
        }

        private async Task<decimal> GetMoexPrice(string ticker, string category)
        {
            try
            {
                string market = category.Equals("Облигации", StringComparison.OrdinalIgnoreCase) ? "bonds" : "shares";
                string board = category.Equals("Облигации", StringComparison.OrdinalIgnoreCase) ? (ticker.ToUpper().StartsWith("SU") ? "TQOB" : "TQCB") : "TQBR";
                string url = $"https://iss.moex.com/iss/engines/stock/markets/{market}/boards/{board}/securities/{ticker}.json?iss.meta=off&iss.only=marketdata&marketdata.columns=LAST";

                var response = await client.GetStringAsync(url);
                var data = JObject.Parse(response)["marketdata"]["data"];
                if (data != null && data.Count() > 0 && data[0][0] != null)
                {
                    decimal raw = Convert.ToDecimal(data[0][0]);
                    return category.Equals("Облигации", StringComparison.OrdinalIgnoreCase) ? raw * 10 : raw;
                }
            }
            catch { }
            return 0;
        }

        private async Task<decimal> GetYahooPrice(string ticker)
        {
            try
            {
                client.DefaultRequestHeaders.Clear();
                client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0");
                var response = await client.GetStringAsync($"https://query1.finance.yahoo.com/v8/finance/chart/{ticker}");
                return Convert.ToDecimal(JObject.Parse(response)["chart"]["result"][0]["meta"]["regularMarketPrice"]);
            }
            catch { return 0; }
        }

        private async Task<decimal> GetCryptoPrice(string ticker)
        {
            try
            {
                string coinId = ticker.ToLower() == "btc" ? "bitcoin" : (ticker.ToLower() == "eth" ? "ethereum" : ticker.ToLower());
                var response = await client.GetStringAsync($"https://api.coingecko.com/api/v3/simple/price?ids={coinId}&vs_currencies=usd");
                return Convert.ToDecimal(JObject.Parse(response)[coinId]["usd"]);
            }
            catch { return 0; }
        }

        // ==================== НОВЫЙ МЕТОД ДЛЯ ЗАГРУЗКИ ИСТОРИИ ====================
        public async Task<bool> DownloadHistoricalPricesForAsset(int assetId, string ticker, DateTime from, DateTime to)
        {
            try
            {
                string market = "shares";
                string board = "TQBR";
                // Для индекса IMOEX используем специальный URL
                if (ticker.Equals("IMOEX", StringComparison.OrdinalIgnoreCase))
                {
                    // Индекс МосБиржи
                    string indexUrl = $"https://iss.moex.com/iss/history/engines/stock/markets/index/securities/IMOEX.json?from={from:yyyy-MM-dd}&till={to:yyyy-MM-dd}";
                    var indexResponse = await client.GetStringAsync(indexUrl);
                    var indexJson = JObject.Parse(indexResponse);
                    var historyData = indexJson["history"]?["data"];
                    if (historyData == null || !historyData.Any()) return false;

                    await UpdateBynRates();
                    decimal rubRate = _rubToByn / 100m;

                    foreach (var row in historyData)
                    {
                        // Структура history.data для индекса: [0]=SECID, [1]=TRADEDATE, [2]=NUMTRADES, [3]=OPEN, [4]=LOW, [5]=HIGH, [6]=CLOSE, ...
                        DateTime date = row[1].Value<DateTime>();
                        decimal open = row[3].Value<decimal>() * rubRate;
                        decimal low = row[4].Value<decimal>() * rubRate;
                        decimal high = row[5].Value<decimal>() * rubRate;
                        decimal close = row[6].Value<decimal>() * rubRate;

                        string sql = @"
                            MERGE INTO dbo.AssetPrices AS target
                            USING (SELECT @AssetID AS AssetID, @Date AS Date) AS source
                            ON target.AssetID = source.AssetID AND target.Date = source.Date
                            WHEN MATCHED THEN
                                UPDATE SET [Open]=@Open, High=@High, Low=@Low, [Close]=@Close, Volume=0
                            WHEN NOT MATCHED THEN
                                INSERT (AssetID, Date, [Open], High, Low, [Close], Volume)
                                VALUES (@AssetID, @Date, @Open, @High, @Low, @Close, 0);";

                        DbHelper.ExecuteNonQuery(sql, new SqlParameter[] {
                            new SqlParameter("@AssetID", assetId),
                            new SqlParameter("@Date", date.Date),
                            new SqlParameter("@Open", Math.Round(open, 4)),
                            new SqlParameter("@High", Math.Round(high, 4)),
                            new SqlParameter("@Low", Math.Round(low, 4)),
                            new SqlParameter("@Close", Math.Round(close, 4))
                        });
                    }
                    return true;
                }
                else
                {
                    // Обычные акции через свечи
                    string url = $"https://iss.moex.com/iss/engines/stock/markets/{market}/boards/{board}/securities/{ticker}/candles.json?from={from:yyyy-MM-dd}&till={to:yyyy-MM-dd}&interval=24";
                    var response = await client.GetStringAsync(url);
                    var json = JObject.Parse(response);
                    var candles = json["candles"]?["data"];
                    if (candles == null || !candles.Any()) return false;

                    await UpdateBynRates();
                    decimal rubRate = _rubToByn / 100m;

                    foreach (var candle in candles)
                    {
                        DateTime date = candle[6].Value<DateTime>();
                        decimal open = candle[0].Value<decimal>() * rubRate;
                        decimal close = candle[1].Value<decimal>() * rubRate;
                        decimal high = candle[2].Value<decimal>() * rubRate;
                        decimal low = candle[3].Value<decimal>() * rubRate;
                        long volume = candle[5].Value<long>();

                        string sql = @"
                            MERGE INTO dbo.AssetPrices AS target
                            USING (SELECT @AssetID AS AssetID, @Date AS Date) AS source
                            ON target.AssetID = source.AssetID AND target.Date = source.Date
                            WHEN MATCHED THEN
                                UPDATE SET [Open]=@Open, High=@High, Low=@Low, [Close]=@Close, Volume=@Volume
                            WHEN NOT MATCHED THEN
                                INSERT (AssetID, Date, [Open], High, Low, [Close], Volume)
                                VALUES (@AssetID, @Date, @Open, @High, @Low, @Close, @Volume);";

                        DbHelper.ExecuteNonQuery(sql, new SqlParameter[] {
                            new SqlParameter("@AssetID", assetId),
                            new SqlParameter("@Date", date.Date),
                            new SqlParameter("@Open", Math.Round(open, 4)),
                            new SqlParameter("@High", Math.Round(high, 4)),
                            new SqlParameter("@Low", Math.Round(low, 4)),
                            new SqlParameter("@Close", Math.Round(close, 4)),
                            new SqlParameter("@Volume", volume)
                        });
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки истории для {ticker}: {ex.Message}");
                return false;
            }
        }
    }
}