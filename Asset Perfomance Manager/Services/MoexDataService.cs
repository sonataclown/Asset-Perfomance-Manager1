using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using AssetPerformanceManager.Data;
using Microsoft.Data.SqlClient;

namespace AssetPerformanceManager.Services
{
    public class MoexDataService
    {
        private readonly HttpClient _httpClient;
        private readonly NbrbService _nbrbService;

        public MoexDataService()
        {
            _httpClient = new HttpClient();
            _nbrbService = new NbrbService();
        }

        private class MoexCandlesResponse
        {
            public CandlesData Candles { get; set; }
        }

        private class CandlesData
        {
            public List<string> Columns { get; set; }
            public List<List<JsonElement>> Data { get; set; }
        }

        // Класс для хранения загруженных цен
        public class AssetPriceData
        {
            public DateTime Date { get; set; }
            public decimal Open { get; set; }
            public decimal High { get; set; }
            public decimal Low { get; set; }
            public decimal Close { get; set; }
            public long Volume { get; set; }
        }

        // Загружает исторические данные по одному тикеру за период и конвертирует в BYN
        public async Task<List<AssetPriceData>> DownloadAssetPricesAsync(string ticker, DateTime from, DateTime till)
        {
            var result = new List<AssetPriceData>();

            try
            {
                string url = $"https://iss.moex.com/iss/engines/stock/markets/shares/securities/{ticker}/candles.json?from={from:yyyy-MM-dd}&till={till:yyyy-MM-dd}&interval=24";
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                string json = await response.Content.ReadAsStringAsync();
                var data = JsonSerializer.Deserialize<MoexCandlesResponse>(json);

                if (data?.Candles?.Data != null)
                {
                    foreach (var row in data.Candles.Data)
                    {
                        try
                        {
                            DateTime date = row[1].GetDateTime();
                            // Цены приходят в RUB, конвертируем их в BYN
                            decimal open = await _nbrbService.ConvertToBYN(row[2].GetDecimal(), "RUB", date);
                            decimal high = await _nbrbService.ConvertToBYN(row[4].GetDecimal(), "RUB", date);
                            decimal low = await _nbrbService.ConvertToBYN(row[5].GetDecimal(), "RUB", date);
                            decimal close = await _nbrbService.ConvertToBYN(row[3].GetDecimal(), "RUB", date);

                            result.Add(new AssetPriceData
                            {
                                Date = date,
                                Open = open,
                                High = high,
                                Low = low,
                                Close = close,
                                Volume = row[6].GetInt64()
                            });
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Ошибка обработки строки для {ticker}: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки данных для {ticker}: {ex.Message}");
            }

            return result;
        }

        // Сохраняет загруженные данные в БД
        public void SaveAssetPrices(int assetId, List<AssetPriceData> prices)
        {
            if (prices == null || !prices.Any())
                return;

            using (var connection = new SqlConnection(DbConfig.ConnectionString))
            {
                connection.Open();
                foreach (var price in prices)
                {
                    string sql = @"
                        MERGE INTO dbo.AssetPrices AS target
                        USING (SELECT @AssetID AS AssetID, @Date AS Date) AS source
                        ON target.AssetID = source.AssetID AND target.Date = source.Date
                        WHEN MATCHED THEN
                            UPDATE SET 
                                [Open] = @Open, High = @High, Low = @Low, 
                                [Close] = @Close, Volume = @Volume
                        WHEN NOT MATCHED THEN
                            INSERT (AssetID, Date, [Open], High, Low, [Close], Volume)
                            VALUES (@AssetID, @Date, @Open, @High, @Low, @Close, @Volume);";

                    using (var cmd = new SqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@AssetID", assetId);
                        cmd.Parameters.AddWithValue("@Date", price.Date);
                        cmd.Parameters.AddWithValue("@Open", price.Open);
                        cmd.Parameters.AddWithValue("@High", price.High);
                        cmd.Parameters.AddWithValue("@Low", price.Low);
                        cmd.Parameters.AddWithValue("@Close", price.Close);
                        cmd.Parameters.AddWithValue("@Volume", price.Volume);

                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        public async Task<decimal?> GetCurrentPriceAsync(string ticker)
        {
            try
            {
                string url = $"https://iss.moex.com/iss/engines/stock/markets/shares/securities/{ticker}.json";
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                string json = await response.Content.ReadAsStringAsync();
                using (JsonDocument doc = JsonDocument.Parse(json))
                {
                    var root = doc.RootElement;
                    // Проверяем наличие секции marketdata
                    if (root.TryGetProperty("marketdata", out JsonElement marketdata) &&
                        marketdata.TryGetProperty("data", out JsonElement data))
                    {
                        foreach (var row in data.EnumerateArray())
                        {
                            // Структура marketdata: 
                            // [0] = SECID, [1] = LAST (текущая цена), [2] = LASTTOPREVPRICE и т.д.
                            if (row.GetArrayLength() > 1 && row[1].ValueKind != JsonValueKind.Null)
                            {
                                decimal priceInRub = row[1].GetDecimal();
                                // Конвертируем в BYN
                                return await _nbrbService.ConvertToBYN(priceInRub, "RUB", DateTime.Today);
                            }
                        }
                    }
                    // Если marketdata пуст, возможно торги не идут, попробуем взять цену закрытия из history
                    // или просто вернем null
                }
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Debug.WriteLine($"HTTP ошибка для {ticker}: {ex.Message}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка обработки {ticker}: {ex.Message}");
            }
            return null;
        }
    }
}