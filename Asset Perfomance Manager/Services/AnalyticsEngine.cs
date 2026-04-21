using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace AssetPerformanceManager.Services
{
    public class AnalyticsEngine
    {
        public decimal CalculatePortfolioReturn(List<AssetData> assets)
        {
            if (assets == null || assets.Count == 0) return 0;
            decimal totalCost = assets.Sum(a => a.Quantity * a.PurchasePrice);
            decimal totalValue = assets.Sum(a => a.Quantity * a.CurrentPrice);
            if (totalCost == 0) return 0;
            return (totalValue / totalCost) - 1;
        }

        public decimal CalculateVolatility(List<decimal> values)
        {
            if (values == null || values.Count < 2)
            {
                MessageBox.Show($"values == null или Count < 2. Count = {values?.Count ?? 0}", "CalculateVolatility");
                return 0;
            }

            var returns = new List<decimal>();
            for (int i = 1; i < values.Count; i++)
            {
                if (values[i - 1] != 0)
                    returns.Add((values[i] / values[i - 1]) - 1);
            }

            if (returns.Count == 0)
            {
                MessageBox.Show("returns.Count == 0", "CalculateVolatility");
                return 0;
            }

            // ДИАГНОСТИКА
            var sampleReturns = returns.Take(5).Select(r => r.ToString("P2")).ToList();
            string sampleStr = string.Join(", ", sampleReturns);
            MessageBox.Show(
                $"Количество значений портфеля: {values.Count}\n" +
                $"Количество доходностей: {returns.Count}\n" +
                $"Первые 5 доходностей: {sampleStr}",
                "Диагностика CalculateVolatility"
            );

            decimal avg = returns.Average();
            decimal sumSquares = returns.Sum(r => (r - avg) * (r - avg));
            decimal stdDev = (decimal)Math.Sqrt((double)(sumSquares / returns.Count));
            decimal annualVol = stdDev * (decimal)Math.Sqrt(252);

            MessageBox.Show($"Дневная волатильность: {stdDev:P2}\nГодовая волатильность: {annualVol:P2}", "Результат волатильности");

            return annualVol;
        }

        public decimal CalculateBeta(List<decimal> portfolioValues, List<decimal> benchmarkValues)
        {
            try
            {
                if (portfolioValues == null || benchmarkValues == null) return 0;
                if (portfolioValues.Count < 2 || benchmarkValues.Count < 2) return 0;

                int minCount = Math.Min(portfolioValues.Count, benchmarkValues.Count);
                var portReturns = new List<decimal>();
                var benchReturns = new List<decimal>();

                for (int i = 1; i < minCount; i++)
                {
                    if (portfolioValues[i - 1] != 0 && benchmarkValues[i - 1] != 0)
                    {
                        portReturns.Add((portfolioValues[i] / portfolioValues[i - 1]) - 1);
                        benchReturns.Add((benchmarkValues[i] / benchmarkValues[i - 1]) - 1);
                    }
                }
                if (portReturns.Count == 0) return 0;

                decimal avgPort = portReturns.Average();
                decimal avgBench = benchReturns.Average();
                decimal covariance = 0;
                decimal benchVariance = 0;

                for (int i = 0; i < portReturns.Count; i++)
                {
                    covariance += (portReturns[i] - avgPort) * (benchReturns[i] - avgBench);
                    benchVariance += (benchReturns[i] - avgBench) * (benchReturns[i] - avgBench);
                }
                if (benchVariance == 0) return 0;
                return covariance / benchVariance;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка в CalculateBeta: " + ex.Message);
                return 0;
            }
        }

        public decimal CalculateSharpeRatio(decimal portfolioReturn, decimal riskFreeRate, decimal portfolioVolatility)
        {
            if (portfolioVolatility == 0)
            {
                MessageBox.Show("Волатильность портфеля равна нулю. Коэффициент Шарпа не может быть рассчитан.", "Информация");
                return 0;
            }
            return (portfolioReturn - riskFreeRate) / portfolioVolatility;
        }

        public decimal CalculateSortinoRatio(List<decimal> portfolioValues, decimal riskFreeRate)
        {
            try
            {
                if (portfolioValues == null || portfolioValues.Count < 2) return 0;
                var returns = new List<decimal>();
                for (int i = 1; i < portfolioValues.Count; i++)
                {
                    if (portfolioValues[i - 1] != 0)
                        returns.Add((portfolioValues[i] / portfolioValues[i - 1]) - 1);
                }
                var negativeReturns = returns.Where(r => r < 0).ToList();
                if (negativeReturns.Count == 0) return 0;

                decimal avgReturn = returns.Average();
                decimal sumSquares = negativeReturns.Sum(r => (r - avgReturn) * (r - avgReturn));
                if (negativeReturns.Count == 0) return 0;
                decimal downsideDeviation = (decimal)Math.Sqrt((double)(sumSquares / negativeReturns.Count));
                decimal annualReturn = avgReturn * 252;
                decimal annualDownside = downsideDeviation * (decimal)Math.Sqrt(252);
                if (annualDownside == 0) return 0;
                return (annualReturn - riskFreeRate) / annualDownside;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка в CalculateSortinoRatio: " + ex.Message);
                return 0;
            }
        }

        public decimal CalculateAlpha(decimal portfolioReturn, decimal riskFreeRate, decimal beta, decimal benchmarkReturn)
        {
            return portfolioReturn - (riskFreeRate + beta * (benchmarkReturn - riskFreeRate));
        }

        public decimal CalculateHistoricalVaR(List<decimal> portfolioValues, decimal confidenceLevel = 0.95m)
        {
            try
            {
                if (portfolioValues == null || portfolioValues.Count < 2) return 0;
                var returns = new List<decimal>();
                for (int i = 1; i < portfolioValues.Count; i++)
                {
                    if (portfolioValues[i - 1] != 0)
                        returns.Add((portfolioValues[i] / portfolioValues[i - 1]) - 1);
                }
                if (returns.Count == 0) return 0;
                var sortedReturns = returns.OrderBy(r => r).ToList();
                int index = (int)((1 - confidenceLevel) * sortedReturns.Count);
                if (index < 0) index = 0;
                if (index >= sortedReturns.Count) index = sortedReturns.Count - 1;
                return sortedReturns[index];
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка в CalculateHistoricalVaR: " + ex.Message);
                return 0;
            }
        }

        private decimal CalculateBenchmarkReturn(List<decimal> values)
        {
            if (values == null || values.Count < 2) return 0;
            if (values.First() == 0) return 0;
            return (values.Last() / values.First()) - 1;
        }

        public PortfolioMetrics CalculateAllMetrics(List<AssetData> assets, List<decimal> portfolioValues, List<decimal> benchmarkValues, decimal riskFreeRate = 0.095m)
        {
            var metrics = new PortfolioMetrics();

            try
            {
                if (assets != null && assets.Count > 0)
                    metrics.TotalReturn = CalculatePortfolioReturn(assets);
                else
                    metrics.TotalReturn = 0;

                if (portfolioValues != null && portfolioValues.Count > 1)
                {
                    decimal vol = CalculateVolatility(portfolioValues);
                    metrics.SharpeRatio = CalculateSharpeRatio(metrics.TotalReturn, riskFreeRate, vol);
                    metrics.SortinoRatio = CalculateSortinoRatio(portfolioValues, riskFreeRate);
                    metrics.VaR = CalculateHistoricalVaR(portfolioValues, 0.95m);

                    if (benchmarkValues != null && benchmarkValues.Count > 1)
                    {
                        metrics.Beta = CalculateBeta(portfolioValues, benchmarkValues);
                        decimal benchReturn = CalculateBenchmarkReturn(benchmarkValues);
                        metrics.Alpha = CalculateAlpha(metrics.TotalReturn, riskFreeRate, metrics.Beta, benchReturn);
                        metrics.BenchmarkReturn = benchReturn;
                    }
                    else
                    {
                        metrics.Beta = 0;
                        metrics.Alpha = 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка в CalculateAllMetrics: " + ex.Message, "Ошибка расчёта метрик");
            }

            return metrics;
        }
    }

    public class AssetData
    {
        public string Ticker { get; set; }
        public decimal Quantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal CurrentPrice { get; set; }
    }
}