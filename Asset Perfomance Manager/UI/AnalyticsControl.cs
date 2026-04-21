using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using AssetPerformanceManager.Data;
using AssetPerformanceManager.Reports;

namespace AssetPerformanceManager.UI.Controls
{
    public partial class AnalyticsControl : UserControl
    {
        private int clientId;
        private DataGridView dgvAssets;
        private Chart sectorChart;
        private Label lblSummary;
        private Button btnExportPdf;

        public AnalyticsControl(int clientId)
        {
            this.clientId = clientId;
            InitializeComponent();
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            SetupUI();
            LoadData();
        }

        private void SetupUI()
        {
            TableLayoutPanel mainLayout = new TableLayoutPanel();
            mainLayout.Dock = DockStyle.Fill;
            mainLayout.ColumnCount = 2;
            mainLayout.RowCount = 2;
            mainLayout.Padding = new Padding(15);
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // Заголовок (левая часть)
            Label title = new Label();
            title.Text = "Детальная аналитика портфеля";
            title.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            title.Dock = DockStyle.Fill;
            title.TextAlign = ContentAlignment.MiddleLeft;
            mainLayout.Controls.Add(title, 0, 0);

            // Правая верхняя панель (кнопка экспорта + сводка)
            Panel topRightPanel = new Panel();
            topRightPanel.Dock = DockStyle.Fill;

            btnExportPdf = new Button();
            btnExportPdf.Text = "📄 Экспорт в PDF";
            btnExportPdf.Font = new Font("Segoe UI", 10f);
            btnExportPdf.BackColor = Color.FromArgb(66, 133, 244);
            btnExportPdf.ForeColor = Color.White;
            btnExportPdf.FlatStyle = FlatStyle.Flat;
            btnExportPdf.FlatAppearance.BorderSize = 0;
            btnExportPdf.Size = new Size(150, 30);
            btnExportPdf.Location = new Point(0, 10);
            btnExportPdf.Click += BtnExportPdf_Click;

            lblSummary = new Label();
            lblSummary.Font = new Font("Segoe UI", 10f);
            lblSummary.Location = new Point(160, 13);
            lblSummary.AutoSize = true;

            topRightPanel.Controls.Add(btnExportPdf);
            topRightPanel.Controls.Add(lblSummary);
            mainLayout.Controls.Add(topRightPanel, 1, 0);

            // Таблица активов
            dgvAssets = new DataGridView();
            dgvAssets.Dock = DockStyle.Fill;
            dgvAssets.BackgroundColor = Color.White;
            dgvAssets.BorderStyle = BorderStyle.None;
            dgvAssets.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvAssets.ReadOnly = true;
            dgvAssets.AllowUserToAddRows = false;
            dgvAssets.AllowUserToDeleteRows = false;
            dgvAssets.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            mainLayout.Controls.Add(dgvAssets, 0, 1);

            // Диаграмма распределения по секторам
            sectorChart = new Chart();
            sectorChart.Dock = DockStyle.Fill;
            sectorChart.BackColor = Color.Transparent;
            ChartArea area = new ChartArea();
            area.BackColor = Color.Transparent;
            sectorChart.ChartAreas.Add(area);
            sectorChart.Legends.Add(new Legend { Docking = Docking.Bottom });
            mainLayout.Controls.Add(sectorChart, 1, 1);

            this.Controls.Add(mainLayout);
        }

        private void LoadData()
        {
            LoadAssetsTable();
            LoadSectorChart();
        }

        private void LoadAssetsTable()
        {
            try
            {
                string sql = @"
                    SELECT 
                        a.Ticker,
                        a.AssetName,
                        SUM(CASE WHEN t.Type = 'Buy' THEN t.Quantity ELSE -t.Quantity END) AS Quantity,
                        a.CurrentPrice,
                        SUM(CASE WHEN t.Type = 'Buy' THEN t.Quantity ELSE -t.Quantity END) * a.CurrentPrice AS MarketValue,
                        AVG(CASE WHEN t.Type = 'Buy' THEN t.PriceAtTransaction ELSE NULL END) AS AvgBuyPrice,
                        (a.CurrentPrice / NULLIF(AVG(CASE WHEN t.Type = 'Buy' THEN t.PriceAtTransaction ELSE NULL END), 0) - 1) AS ReturnPct
                    FROM dbo.Transactions t
                    JOIN dbo.Assets a ON t.AssetID = a.AssetID
                    WHERE t.ClientID = @ClientID
                    GROUP BY a.AssetID, a.Ticker, a.AssetName, a.CurrentPrice
                    HAVING SUM(CASE WHEN t.Type = 'Buy' THEN t.Quantity ELSE -t.Quantity END) > 0
                    ORDER BY MarketValue DESC";

                var param = new Microsoft.Data.SqlClient.SqlParameter("@ClientID", clientId);
                DataTable dt = DbHelper.ExecuteQuery(sql, new[] { param });

                dt.Columns.Add("Weight", typeof(decimal));
                decimal totalValue = dt.AsEnumerable().Sum(r => r.Field<decimal>("MarketValue"));
                foreach (DataRow row in dt.Rows)
                {
                    row["Weight"] = totalValue != 0 ? row.Field<decimal>("MarketValue") / totalValue : 0;
                }

                dgvAssets.DataSource = dt;

                if (dgvAssets.Columns["CurrentPrice"] != null)
                    dgvAssets.Columns["CurrentPrice"].DefaultCellStyle.Format = "N4";
                if (dgvAssets.Columns["MarketValue"] != null)
                    dgvAssets.Columns["MarketValue"].DefaultCellStyle.Format = "N2";
                if (dgvAssets.Columns["AvgBuyPrice"] != null)
                    dgvAssets.Columns["AvgBuyPrice"].DefaultCellStyle.Format = "N4";
                if (dgvAssets.Columns["ReturnPct"] != null)
                    dgvAssets.Columns["ReturnPct"].DefaultCellStyle.Format = "P2";
                if (dgvAssets.Columns["Weight"] != null)
                    dgvAssets.Columns["Weight"].DefaultCellStyle.Format = "P2";

                lblSummary.Text = $"Всего активов: {dt.Rows.Count} | Общая стоимость: {totalValue:N2} BYN";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки таблицы активов: " + ex.Message);
            }
        }

        private void LoadSectorChart()
        {
            try
            {
                string sql = @"
                    SELECT 
                        ISNULL(a.Category, N'Без категории') AS Sector,
                        SUM(sub.MarketValue) AS TotalValue
                    FROM (
                        SELECT 
                            t.AssetID,
                            SUM(CASE WHEN t.Type = 'Buy' THEN t.Quantity ELSE -t.Quantity END) * a.CurrentPrice AS MarketValue
                        FROM dbo.Transactions t
                        JOIN dbo.Assets a ON t.AssetID = a.AssetID
                        WHERE t.ClientID = @ClientID
                        GROUP BY t.AssetID, a.CurrentPrice
                        HAVING SUM(CASE WHEN t.Type = 'Buy' THEN t.Quantity ELSE -t.Quantity END) > 0
                    ) sub
                    JOIN dbo.Assets a ON sub.AssetID = a.AssetID
                    GROUP BY ISNULL(a.Category, N'Без категории')";

                var param = new Microsoft.Data.SqlClient.SqlParameter("@ClientID", clientId);
                DataTable dt = DbHelper.ExecuteQuery(sql, new[] { param });

                sectorChart.Series.Clear();
                Series series = new Series("Sectors");
                series.ChartType = SeriesChartType.Pie;
                series["PieLabelStyle"] = "Outside";
                series["PieLineColor"] = "Black";

                if (dt.Rows.Count == 0)
                {
                    series.Points.AddXY("Нет данных", 1);
                }
                else
                {
                    foreach (DataRow row in dt.Rows)
                    {
                        string sector = row["Sector"].ToString();
                        decimal value = Convert.ToDecimal(row["TotalValue"]);
                        if (value > 0)
                            series.Points.AddXY(sector, value);
                    }
                    if (series.Points.Count == 0)
                        series.Points.AddXY("Нет данных", 1);
                }

                sectorChart.Series.Add(series);
            }
            catch (Exception)
            {
                sectorChart.Series.Clear();
                Series series = new Series("Sectors");
                series.ChartType = SeriesChartType.Pie;
                series.Points.AddXY("Ошибка загрузки", 1);
                sectorChart.Series.Add(series);
            }
        }

        private void BtnExportPdf_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "PDF Files|*.pdf";
                sfd.Title = "Сохранить отчёт как PDF";
                sfd.FileName = $"Отчёт_{clientId}_{DateTime.Now:yyyyMMdd}.pdf";
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var generator = new PdfReportGenerator(clientId);
                        generator.GenerateReport(sfd.FileName);
                        MessageBox.Show("Отчёт успешно сохранён!", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Ошибка при создании PDF: " + ex.Message);
                    }
                }
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Name = "AnalyticsControl";
            this.Size = new Size(950, 650);
            this.ResumeLayout(false);
        }
    }
}