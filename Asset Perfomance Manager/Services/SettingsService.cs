using System;
using System.Data;
using AssetPerformanceManager.Data;
using Microsoft.Data.SqlClient;

namespace AssetPerformanceManager.Services
{
    public static class SettingsService
    {
        public static string GetSetting(string key, string defaultValue = "")
        {
            try
            {
                string sql = "SELECT SettingValue FROM dbo.Settings WHERE SettingKey = @Key";
                object result = DbHelper.ExecuteScalar(sql, new[] { new SqlParameter("@Key", key) });
                return result?.ToString() ?? defaultValue;
            }
            catch
            {
                return defaultValue;
            }
        }

        public static decimal GetDecimalSetting(string key, decimal defaultValue = 0)
        {
            string val = GetSetting(key, defaultValue.ToString());
            return decimal.TryParse(val, out decimal d) ? d : defaultValue;
        }

        public static void SetSetting(string key, string value)
        {
            try
            {
                // Проверяем существование
                string checkSql = "SELECT COUNT(*) FROM dbo.Settings WHERE SettingKey = @Key";
                int count = Convert.ToInt32(DbHelper.ExecuteScalar(checkSql, new[] { new SqlParameter("@Key", key) }));
                if (count > 0)
                {
                    string updateSql = "UPDATE dbo.Settings SET SettingValue = @Value WHERE SettingKey = @Key";
                    DbHelper.ExecuteNonQuery(updateSql, new[] { new SqlParameter("@Key", key), new SqlParameter("@Value", value) });
                }
                else
                {
                    string insertSql = "INSERT INTO dbo.Settings (SettingKey, SettingValue) VALUES (@Key, @Value)";
                    DbHelper.ExecuteNonQuery(insertSql, new[] { new SqlParameter("@Key", key), new SqlParameter("@Value", value) });
                }
            }
            catch { }
        }

        public static void SetDecimalSetting(string key, decimal value)
        {
            SetSetting(key, value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}