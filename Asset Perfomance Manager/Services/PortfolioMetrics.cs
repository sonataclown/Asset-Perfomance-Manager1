namespace AssetPerformanceManager.Services
{
    public class PortfolioMetrics
    {
        public decimal TotalReturn { get; set; }
        public decimal SharpeRatio { get; set; }
        public decimal SortinoRatio { get; set; }
        public decimal Alpha { get; set; }
        public decimal Beta { get; set; }
        public decimal VaR { get; set; }
        public decimal BenchmarkReturn { get; set; } // IMOEX
    }
}