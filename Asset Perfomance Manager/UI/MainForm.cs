using AssetPerformanceManager.Data;
using AssetPerformanceManager.Services;
using AssetPerformanceManager.UI.Components;
using AssetPerformanceManager.UI.Controls;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AssetPerformanceManager.UI
{
    public partial class MainForm : Form
    {
        private Panel sidebarPanel;
        private Panel contentPanel;

        // Текущая активная панель
        private DashboardControl dashboardControl;
        private PortfolioControl portfolioControl;
        private AnalyticsControl analyticsControl;
        private ComboBox cmbClients;
        private StatusStrip statusStrip;
        public int CurrentClientID { get; private set; } = 1;

        public MainForm()
        {
            InitializeComponent();
            this.Text = "Asset Performance Manager";
            this.Size = new Size(1200, 700);
            this.MinimumSize = new Size(900, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(245, 245, 250);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;

            SetupContentArea();  // сначала контент
            SetupSidebar();      // потом сайдбар, он прижмётся слева поверх контента, но Dock сработает правильно
            var metrics = GetPortfolioMetrics(CurrentClientID);
        }

        private void SetupSidebar()
        {
            sidebarPanel = new Panel();
            sidebarPanel.BackColor = Color.FromArgb(45, 45, 55);
            sidebarPanel.Width = 230;
            sidebarPanel.Dock = DockStyle.Left;
            sidebarPanel.Padding = new Padding(0, 20, 0, 0);

            // Заголовок в сайдбаре
            Label title = new Label();
            title.Text = "МЕНЮ";
            title.ForeColor = Color.LightGray;
            title.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            title.Location = new Point(20, 10);
            title.AutoSize = true;
            sidebarPanel.Controls.Add(title);

            // Кнопки навигации
            StyledButton btnDashboard = new StyledButton("📊 Дэшборд", Color.FromArgb(66, 133, 244));
            btnDashboard.Top = 120;
            btnDashboard.Left = 10;
            btnDashboard.Click += (s, e) => ShowDashboard();

            StyledButton btnPortfolio = new StyledButton("📁 Портфель", Color.FromArgb(52, 168, 83));
            btnPortfolio.Top = 175;
            btnPortfolio.Left = 10;
            btnPortfolio.Click += (s, e) => ShowPortfolio();

            StyledButton btnAnalytics = new StyledButton("📈 Аналитика", Color.FromArgb(251, 188, 5)); // жёлтый
            btnAnalytics.Top = 230;
            btnAnalytics.Left = 10;
            btnAnalytics.Click += (s, e) => ShowAnalytics();
            
            StyledButton btnSettings = new StyledButton("⚙️ Настройки", Color.FromArgb(234, 67, 53)); // красный
            btnSettings.Top = 285;
            btnSettings.Left = 10;
            btnSettings.Click += (s, e) => ShowSettings();

            StyledButton btnClients = new StyledButton("👥 Клиенты", Color.FromArgb(0, 150, 136)); // бирюзовый
            btnClients.Top = 340; // следующая позиция после настроек
            btnClients.Left = 10;
            btnClients.Click += (s, e) => ShowClients();
            sidebarPanel.Controls.Add(btnClients);

            StyledButton btnAssets = new StyledButton("📦 Активы", Color.FromArgb(0, 150, 136));
            btnAssets.Top = 395; // подберите позицию
            btnAssets.Left = 10;
            btnAssets.Click += (s, e) => { new AssetsForm().ShowDialog(); };
            sidebarPanel.Controls.Add(btnAssets);

            sidebarPanel.Controls.Add(btnDashboard);
            sidebarPanel.Controls.Add(btnPortfolio);
            sidebarPanel.Controls.Add(btnAnalytics);
            sidebarPanel.Controls.Add(btnSettings);

            // Выбор клиента
            Label lblClient = new Label();
            lblClient.Text = "Клиент:";
            lblClient.ForeColor = Color.LightGray;
            lblClient.Font = new Font("Segoe UI", 9f);
            lblClient.Location = new Point(10, 35);
            lblClient.AutoSize = true;
            sidebarPanel.Controls.Add(lblClient);

            cmbClients = new ComboBox();
            cmbClients.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbClients.Font = new Font("Segoe UI", 10f);
            cmbClients.Location = new Point(10, 55);
            cmbClients.Width = sidebarPanel.Width - 20;
            cmbClients.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            sidebarPanel.Controls.Add(cmbClients);

            // Загрузка списка клиентов
            LoadClients();

            // При изменении клиента перезагружаем активный контрол (если есть)
            cmbClients.SelectedIndexChanged += (s, e) =>
            {
                if (cmbClients.SelectedValue != null)
                {
                    CurrentClientID = (int)cmbClients.SelectedValue;
                    if (dashboardControl != null && contentPanel.Controls.Contains(dashboardControl))
                        ShowDashboard();
                    else if (portfolioControl != null && contentPanel.Controls.Contains(portfolioControl))
                        ShowPortfolio();
                    else if (analyticsControl != null && contentPanel.Controls.Contains(analyticsControl))
                        ShowAnalytics();
                }
            };

            this.Controls.Add(sidebarPanel);


        }

        private void LoadClients()
        {
            try
            {
                DataTable dt = DbHelper.ExecuteQuery("SELECT ClientID, FullName FROM dbo.Clients ORDER BY FullName");
                cmbClients.DataSource = dt;
                cmbClients.DisplayMember = "FullName";
                cmbClients.ValueMember = "ClientID";
                if (cmbClients.Items.Count > 0)
                    cmbClients.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки списка клиентов: " + ex.Message);
            }
        }

        private void SetupContentArea()
        {
            contentPanel = new Panel();

            contentPanel.BackColor = Color.White;
            contentPanel.Dock = DockStyle.Fill;
            contentPanel.Padding = new Padding(20);
            this.Controls.Add(contentPanel);
            statusStrip = new StatusStrip();
            statusStrip.Items.Add("Готово");
            this.Controls.Add(statusStrip);
            statusStrip.Items[0].Text = $"Данные обновлены: {DateTime.Now:dd.MM.yyyy HH:mm}";

        }


        private void ClearContent()
        {
            contentPanel.Controls.Clear();
        }

        // Заглушки для контента (позже заменим на реальные UserControl)
        private void ShowDashboard()
        {
            ClearContent();
            if (dashboardControl == null)
                dashboardControl = new DashboardControl();
            dashboardControl.Dock = DockStyle.Fill;
            contentPanel.Controls.Add(dashboardControl);

            // Обновляем метрики
            var metrics = GetPortfolioMetrics(CurrentClientID);
            dashboardControl.UpdateMetrics(metrics);

            // Загружаем исторические ряды и отображаем на графике
            var (dates, portVals, benchVals) = GetHistoricalSeries(CurrentClientID);
            dashboardControl.UpdateChart(dates, portVals, benchVals);
        }

        private void ShowPortfolio()
        {
            ClearContent();
            portfolioControl = new PortfolioControl(CurrentClientID);
            portfolioControl.Dock = DockStyle.Fill;
            contentPanel.Controls.Add(portfolioControl);
        }

        private void ShowAnalytics()
        {
            ClearContent();
            analyticsControl = new AnalyticsControl(CurrentClientID);
            analyticsControl.Dock = DockStyle.Fill;
            contentPanel.Controls.Add(analyticsControl);
        }

        private void ShowSettings()
        {
            var form = new SettingsForm();
            form.ShowDialog();
            // После закрытия настроек можно обновить данные на дэшборде, если нужно
            if (dashboardControl != null && contentPanel.Controls.Contains(dashboardControl))
                ShowDashboard();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.ClientSize = new Size(1200, 700);
            this.Name = "MainForm";
            this.ResumeLayout(false);
        }

        public static PortfolioMetrics GetPortfolioMetrics(int clientId)
        {
            try
            {
                var clientParam = new Microsoft.Data.SqlClient.SqlParameter("@ClientID", clientId);

                // 1. Текущие позиции
                string assetSql = @"
            SELECT 
                a.Ticker,
                a.CurrentPrice,
                SUM(CASE WHEN t.Type = 'Buy' THEN t.Quantity ELSE -t.Quantity END) AS NetQuantity,
                SUM(CASE WHEN t.Type = 'Buy' THEN t.Quantity * t.PriceAtTransaction ELSE 0 END) AS TotalCostBuy
            FROM dbo.Transactions t
            JOIN dbo.Assets a ON t.AssetID = a.AssetID
            WHERE t.ClientID = @ClientID
            GROUP BY a.AssetID, a.Ticker, a.CurrentPrice
            HAVING SUM(CASE WHEN t.Type = 'Buy' THEN t.Quantity ELSE -t.Quantity END) > 0";

                DataTable assetsTable = DbHelper.ExecuteQuery(assetSql, new[] { clientParam });

                var assetDataList = new List<AssetData>();
                foreach (DataRow row in assetsTable.Rows)
                {
                    decimal netQty = Convert.ToDecimal(row["NetQuantity"]);
                    decimal totalCostBuy = Convert.ToDecimal(row["TotalCostBuy"]);
                    decimal avgPrice = netQty != 0 ? totalCostBuy / netQty : 0;

                    assetDataList.Add(new AssetData
                    {
                        Ticker = row["Ticker"].ToString(),
                        Quantity = netQty,
                        PurchasePrice = avgPrice,
                        CurrentPrice = Convert.ToDecimal(row["CurrentPrice"])
                    });
                }

                // 2. Получаем исторические ряды для расчёта волатильности и метрик
                var (dates, portfolioValues, benchmarkValues) = GetHistoricalSeries(clientId);

                // 3. Расчёт метрик
                decimal riskFreeRate = Services.SettingsService.GetDecimalSetting("RiskFreeRate", 0.095m);
                var engine = new AnalyticsEngine();
                return engine.CalculateAllMetrics(assetDataList, portfolioValues, benchmarkValues, riskFreeRate);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки метрик: " + ex.Message);
                return new PortfolioMetrics();
            }
        }


        private static (List<DateTime> dates, List<decimal> portfolioValues, List<decimal> benchmarkValues) GetHistoricalSeries(int clientId)
        {
            var dates = new List<DateTime>();
            var portfolioValues = new List<decimal>();
            var benchmarkValues = new List<decimal>();

            try
            {
                // 1. Получаем текущие позиции клиента
                var positions = new Dictionary<int, decimal>();
                string posSql = @"
            SELECT AssetID, SUM(CASE WHEN Type = 'Buy' THEN Quantity ELSE -Quantity END) AS NetQty
            FROM dbo.Transactions
            WHERE ClientID = @ClientID
            GROUP BY AssetID
            HAVING SUM(CASE WHEN Type = 'Buy' THEN Quantity ELSE -Quantity END) > 0";

                var posParam = new Microsoft.Data.SqlClient.SqlParameter("@ClientID", clientId);
                DataTable posTable = DbHelper.ExecuteQuery(posSql, new[] { posParam });
                foreach (DataRow row in posTable.Rows)
                {
                    positions[Convert.ToInt32(row["AssetID"])] = Convert.ToDecimal(row["NetQty"]);
                }

                if (positions.Count == 0)
                {
                    // заглушка при отсутствии позиций
                    dates.Add(DateTime.Today.AddDays(-30));
                    dates.Add(DateTime.Today);
                    portfolioValues.Add(100000);
                    portfolioValues.Add(115000);
                    benchmarkValues.Add(3000);
                    benchmarkValues.Add(3200);
                    return (dates, portfolioValues, benchmarkValues);
                }

                // 2. Получаем исторические цены для активов клиента
                string historySql = @"
            SELECT p.Date, p.AssetID, p.[Close]
            FROM dbo.AssetPrices p
            WHERE p.AssetID IN (SELECT AssetID FROM dbo.Transactions WHERE ClientID = @ClientID)
            ORDER BY p.Date, p.AssetID";

                var histParam = new Microsoft.Data.SqlClient.SqlParameter("@ClientID", clientId);
                DataTable historyTable = DbHelper.ExecuteQuery(historySql, new[] { histParam });

                var portfolioDict = new Dictionary<DateTime, decimal>();
                foreach (DataRow row in historyTable.Rows)
                {
                    DateTime date = Convert.ToDateTime(row["Date"]);
                    int assetId = Convert.ToInt32(row["AssetID"]);
                    decimal close = Convert.ToDecimal(row["Close"]);

                    if (positions.ContainsKey(assetId))
                    {
                        decimal value = positions[assetId] * close;
                        if (portfolioDict.ContainsKey(date))
                            portfolioDict[date] += value;
                        else
                            portfolioDict[date] = value;
                    }
                }

                // 3. Бенчмарк IMOEX
                string benchmarkTicker = Services.SettingsService.GetSetting("BenchmarkTicker", "IMOEX");
                string benchSql = @"
            SELECT p.[Date], p.[Close]
            FROM dbo.AssetPrices p
            JOIN dbo.Assets a ON p.AssetID = a.AssetID
            WHERE a.Ticker = @Ticker
            ORDER BY p.[Date]";

                var benchParam = new Microsoft.Data.SqlClient.SqlParameter("@Ticker", benchmarkTicker);
                DataTable benchTable = DbHelper.ExecuteQuery(benchSql, new[] { benchParam });

                var benchmarkDict = new Dictionary<DateTime, decimal>();
                foreach (DataRow row in benchTable.Rows)
                {
                    DateTime date = Convert.ToDateTime(row["Date"]);
                    decimal close = Convert.ToDecimal(row["Close"]);
                    benchmarkDict[date] = close;
                }

                // 4. Объединяем даты
                var allDates = portfolioDict.Keys.Union(benchmarkDict.Keys).OrderBy(d => d).ToList();
                foreach (var date in allDates)
                {
                    dates.Add(date);
                    portfolioValues.Add(portfolioDict.ContainsKey(date) ? portfolioDict[date] : 0);
                    benchmarkValues.Add(benchmarkDict.ContainsKey(date) ? benchmarkDict[date] : 0);
                }

                if (dates.Count == 0)
                {
                    dates.Add(DateTime.Today.AddDays(-30));
                    dates.Add(DateTime.Today);
                    portfolioValues.Add(100000);
                    portfolioValues.Add(115000);
                    benchmarkValues.Add(3000);
                    benchmarkValues.Add(3200);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки исторических данных: " + ex.Message, "Ошибка");
                dates.Add(DateTime.Today.AddDays(-30));
                dates.Add(DateTime.Today);
                portfolioValues.Add(100000);
                portfolioValues.Add(115000);
                benchmarkValues.Add(3000);
                benchmarkValues.Add(3200);
            }

            return (dates, portfolioValues, benchmarkValues);
        }

        private void ShowClients()
{
    int currentClient = CurrentClientID;
    var form = new ClientsForm();
    form.ShowDialog();
    // Обновляем список клиентов
    LoadClients();
    // Восстанавливаем выбор текущего клиента
    for (int i = 0; i < cmbClients.Items.Count; i++)
    {
        DataRowView row = (DataRowView)cmbClients.Items[i];
        if ((int)row["ClientID"] == currentClient)
        {
            cmbClients.SelectedIndex = i;
            break;
        }
    }
}
    }
}