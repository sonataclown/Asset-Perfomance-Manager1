using System;
using System.Data;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using AssetPerformanceManager.Data;
using Microsoft.Data.SqlClient;

namespace AssetPerformanceManager.Services
{
    public class NbrbService
    {
        private readonly HttpClient _httpClient;

        public NbrbService()
        {
            _httpClient = new HttpClient();
        }

        private class NbrbRate
        {
            public int Cur_ID { get; set; }
            public DateTime Date { get; set; }
            public string Cur_Abbreviation { get; set; }
            public int Cur_Scale { get; set; }
            public decimal? Cur_OfficialRate { get; set; }
        }

        public async Task<decimal> GetExchangeRateAsync(string currencyCode, DateTime date)
        {
            // 1. Сначала проверим, есть ли курс в базе данных
            decimal? dbRate = GetRateFromDatabase(currencyCode, date);
            if (dbRate.HasValue)
            {
                return dbRate.Value;
            }

            // 2. Если нет, запрашиваем у API НБРБ
            try
            {
                // Формируем URL: используем parammode=2 для поиска по буквенному коду валюты
                string url = $"https://api.nbrb.by/exrates/rates/{currencyCode}?parammode=2&ondate={date:yyyy-MM-dd}";
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                string json = await response.Content.ReadAsStringAsync();
                var rate = JsonSerializer.Deserialize<NbrbRate>(json);

                if (rate?.Cur_OfficialRate != null)
                {
                    // Сохраняем полученный курс в БД
                    SaveRateToDatabase(rate.Cur_Abbreviation, rate.Date, rate.Cur_Scale, rate.Cur_OfficialRate.Value);
                    return rate.Cur_OfficialRate.Value;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка получения курса {currencyCode} за {date:dd.MM.yyyy}: {ex.Message}");
                throw new Exception($"Не удалось получить курс {currencyCode} к BYN на {date:dd.MM.yyyy}. Проверьте соединение с Интернетом.", ex);
            }

            throw new Exception($"Не удалось найти курс {currencyCode} к BYN на {date:dd.MM.yyyy}.");
        }

        private decimal? GetRateFromDatabase(string currencyCode, DateTime date)
        {
            string sql = "SELECT OfficialRate FROM dbo.ExchangeRates WHERE CurrencyCode = @Code AND Date = @Date";
            var parameters = new[]
            {
                new SqlParameter("@Code", currencyCode),
                new SqlParameter("@Date", date.Date)
            };

            object result = DbHelper.ExecuteScalar(sql, parameters);
            if (result != null && result != DBNull.Value)
            {
                return Convert.ToDecimal(result);
            }
            return null;
        }

        private void SaveRateToDatabase(string currencyCode, DateTime date, int scale, decimal rate)
        {
            // Нормализуем курс: API возвращает курс за Cur_Scale единиц валюты, а мы сохраним курс за 1 единицу
            decimal normalizedRate = rate / scale;

            string sql = @"
                MERGE INTO dbo.ExchangeRates AS target
                USING (SELECT @Code AS CurrencyCode, @Date AS Date) AS source
                ON target.CurrencyCode = source.CurrencyCode AND target.Date = source.Date
                WHEN MATCHED THEN
                    UPDATE SET Scale = @Scale, OfficialRate = @Rate
                WHEN NOT MATCHED THEN
                    INSERT (CurrencyCode, Date, Scale, OfficialRate)
                    VALUES (@Code, @Date, @Scale, @Rate);";

            var parameters = new[]
            {
                new SqlParameter("@Code", currencyCode),
                new SqlParameter("@Date", date.Date),
                new SqlParameter("@Scale", scale),
                new SqlParameter("@Rate", normalizedRate)
            };
            DbHelper.ExecuteNonQuery(sql, parameters);
        }

        // Вспомогательный метод для конвертации суммы
        public async Task<decimal> ConvertToBYN(decimal amount, string fromCurrency, DateTime date)
        {
            if (fromCurrency == "BYN") return amount;
            decimal rate = await GetExchangeRateAsync(fromCurrency, date);
            return amount * rate;
        }
    }
}