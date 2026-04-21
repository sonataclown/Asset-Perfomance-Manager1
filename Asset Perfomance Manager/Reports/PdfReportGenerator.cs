using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AssetPerformanceManager.Data;
using AssetPerformanceManager.Services;
using AssetPerformanceManager.UI;
using iTextSharp.text;
using iTextSharp.text.pdf;

namespace AssetPerformanceManager.Reports
{
    public class PdfReportGenerator
    {
        private int clientId;
        private string clientName;
        private PortfolioMetrics metrics;
        private DataTable assetsTable;
        private DataTable transactionsTable;
        private List<DateTime> chartDates;
        private List<decimal> portfolioValues;
        private List<decimal> benchmarkValues;

        public PdfReportGenerator(int clientId)
        {
            this.clientId = clientId;
            LoadData();
        }

        private void LoadData()
        {
            // Получаем имя клиента (новый параметр для каждого вызова)
            object nameObj = DbHelper.ExecuteScalar(
                "SELECT FullName FROM dbo.Clients WHERE ClientID = @ClientID",
                new[] { new Microsoft.Data.SqlClient.SqlParameter("@ClientID", clientId) });
            clientName = nameObj?.ToString() ?? "Клиент";

            // Метрики – вызываем статический метод из MainForm
            metrics = MainForm.GetPortfolioMetrics(clientId);

            // Данные активов
            string assetSql = @"
                SELECT 
                    a.Ticker,
                    a.AssetName,
                    SUM(CASE WHEN t.Type = 'Buy' THEN t.Quantity ELSE -t.Quantity END) AS Quantity,
                    a.CurrentPrice,
                    SUM(CASE WHEN t.Type = 'Buy' THEN t.Quantity ELSE -t.Quantity END) * a.CurrentPrice AS MarketValue
                FROM dbo.Transactions t
                JOIN dbo.Assets a ON t.AssetID = a.AssetID
                WHERE t.ClientID = @ClientID
                GROUP BY a.AssetID, a.Ticker, a.AssetName, a.CurrentPrice
                HAVING SUM(CASE WHEN t.Type = 'Buy' THEN t.Quantity ELSE -t.Quantity END) > 0";
            assetsTable = DbHelper.ExecuteQuery(assetSql,
                new[] { new Microsoft.Data.SqlClient.SqlParameter("@ClientID", clientId) });

            // Транзакции (последние 10)
            string transSql = @"
                SELECT TOP 10
                    t.TransactionDate,
                    a.Ticker,
                    t.Type,
                    t.Quantity,
                    t.PriceAtTransaction,
                    t.Commission
                FROM dbo.Transactions t
                JOIN dbo.Assets a ON t.AssetID = a.AssetID
                WHERE t.ClientID = @ClientID
                ORDER BY t.TransactionDate DESC";
            transactionsTable = DbHelper.ExecuteQuery(transSql,
                new[] { new Microsoft.Data.SqlClient.SqlParameter("@ClientID", clientId) });

            // График (заглушка)
            chartDates = new List<DateTime> { DateTime.Today.AddDays(-30), DateTime.Today };
            portfolioValues = new List<decimal> { 100000, 115000 };
            benchmarkValues = new List<decimal> { 3000, 3200 };
        }

        public void GenerateReport(string filePath)
        {
            using (FileStream fs = new FileStream(filePath, FileMode.Create))
            {
                Document document = new Document(PageSize.A4, 50, 50, 50, 50);
                PdfWriter writer = PdfWriter.GetInstance(document, fs);
                document.Open();

                // Шрифты
                BaseFont baseFont = BaseFont.CreateFont(@"C:\Windows\Fonts\arial.ttf", BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
                Font titleFont = new Font(baseFont, 18, Font.BOLD);
                Font headerFont = new Font(baseFont, 12, Font.BOLD);
                Font normalFont = new Font(baseFont, 10, Font.NORMAL);
                Font smallFont = new Font(baseFont, 8, Font.NORMAL);

                // Заголовок
                Paragraph title = new Paragraph($"Отчёт об эффективности управления портфелем\n", titleFont);
                title.Alignment = Element.ALIGN_CENTER;
                document.Add(title);

                document.Add(new Paragraph($"Клиент: {clientName}\n", normalFont));
                document.Add(new Paragraph($"Дата формирования: {DateTime.Now:dd.MM.yyyy}\n\n", normalFont));

                // Ключевые метрики
                document.Add(new Paragraph("Ключевые показатели", headerFont));
                PdfPTable metricsTable = new PdfPTable(2);
                metricsTable.WidthPercentage = 100;
                metricsTable.SetWidths(new float[] { 1, 2 });

                AddMetricRow(metricsTable, "Доходность (годовая)", metrics.TotalReturn.ToString("P2"), normalFont);
                AddMetricRow(metricsTable, "Коэф. Шарпа", metrics.SharpeRatio.ToString("F2"), normalFont);
                AddMetricRow(metricsTable, "Коэф. Сортино", metrics.SortinoRatio.ToString("F2"), normalFont);
                AddMetricRow(metricsTable, "Альфа", metrics.Alpha.ToString("+0.00%;-0.00%"), normalFont);
                AddMetricRow(metricsTable, "Бета", metrics.Beta.ToString("F2"), normalFont);
                AddMetricRow(metricsTable, "VaR (95%)", metrics.VaR.ToString("P2"), normalFont);

                document.Add(metricsTable);
                document.Add(new Paragraph("\n"));

                // Состав портфеля
                document.Add(new Paragraph("Текущий состав портфеля", headerFont));
                PdfPTable assetsPdfTable = new PdfPTable(assetsTable.Columns.Count);
                assetsPdfTable.WidthPercentage = 100;
                foreach (DataColumn col in assetsTable.Columns)
                {
                    PdfPCell cell = new PdfPCell(new Phrase(col.ColumnName, headerFont));
                    cell.BackgroundColor = new BaseColor(211, 211, 211); // LightGray
                    assetsPdfTable.AddCell(cell);
                }
                foreach (DataRow row in assetsTable.Rows)
                {
                    foreach (var item in row.ItemArray)
                    {
                        string text = item is decimal ? ((decimal)item).ToString("N2") : item.ToString();
                        assetsPdfTable.AddCell(new Phrase(text, normalFont));
                    }
                }
                document.Add(assetsPdfTable);
                document.Add(new Paragraph("\n"));

                // Последние транзакции
                document.Add(new Paragraph("Последние 10 транзакций", headerFont));
                PdfPTable transPdfTable = new PdfPTable(transactionsTable.Columns.Count);
                transPdfTable.WidthPercentage = 100;
                foreach (DataColumn col in transactionsTable.Columns)
                {
                    PdfPCell cell = new PdfPCell(new Phrase(col.ColumnName, headerFont));
                    cell.BackgroundColor = new BaseColor(211, 211, 211); // LightGray
                    transPdfTable.AddCell(cell);
                }
                foreach (DataRow row in transactionsTable.Rows)
                {
                    foreach (var item in row.ItemArray)
                    {
                        string text = item is decimal ? ((decimal)item).ToString("N4") : item.ToString();
                        transPdfTable.AddCell(new Phrase(text, normalFont));
                    }
                }
                document.Add(transPdfTable);

                document.Add(new Paragraph("\n* Отчёт сгенерирован автоматически системой Asset Performance Manager", smallFont));
                document.Close();
            }
        }

        private void AddMetricRow(PdfPTable table, string label, string value, Font font)
        {
            table.AddCell(new Phrase(label, font));
            table.AddCell(new Phrase(value, font));
        }
    }
}