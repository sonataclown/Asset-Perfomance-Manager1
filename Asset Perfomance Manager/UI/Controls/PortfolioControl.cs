using AssetPerformanceManager.Data;
using AssetPerformanceManager.Services;
using AssetPerformanceManager.UI.Components;
using Org.BouncyCastle.Asn1.Cmp;
using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AssetPerformanceManager.UI.Controls
{
    public partial class PortfolioControl : UserControl
    {
        private DataGridView dgvAssets;
        private DataGridView dgvTransactions;
        private Button btnAddTransaction;
        private Button btnRefresh;
        private Label lblTotalValue;
        private int clientId;
        private Button btnImportExcel;
        private Button btnLoadQuotes;
        private Button btnUpdatePrices;

        public PortfolioControl(int clientId)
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
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            layout.Padding = new Padding(15);
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // верхняя панель
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50)); // таблица активов
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50)); // таблица транзакций

            // Верхняя панель с FlowLayoutPanel для адаптивного размещения
            FlowLayoutPanel topPanel = new FlowLayoutPanel();
            topPanel.Dock = DockStyle.Fill;
            topPanel.FlowDirection = FlowDirection.LeftToRight;
            topPanel.WrapContents = true;
            topPanel.AutoSize = true;
            topPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            topPanel.Padding = new Padding(0, 5, 0, 5);

            Label title = new Label();
            title.Text = "Управление портфелем";
            title.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            title.AutoSize = true;
            title.Margin = new Padding(0, 5, 20, 0);

            btnAddTransaction = new Button();
            btnAddTransaction.Text = "+ Добавить транзакцию";
            btnAddTransaction.Font = new Font("Segoe UI", 10f);
            btnAddTransaction.BackColor = Color.FromArgb(52, 168, 83);
            btnAddTransaction.ForeColor = Color.White;
            btnAddTransaction.FlatStyle = FlatStyle.Flat;
            btnAddTransaction.FlatAppearance.BorderSize = 0;
            btnAddTransaction.Size = new Size(180, 30);
            btnAddTransaction.Click += BtnAddTransaction_Click;

            btnImportExcel = new Button();
            btnImportExcel.Text = "📥 Импорт из Excel";
            btnImportExcel.Font = new Font("Segoe UI", 10f);
            btnImportExcel.BackColor = Color.FromArgb(255, 140, 0);
            btnImportExcel.ForeColor = Color.White;
            btnImportExcel.FlatStyle = FlatStyle.Flat;
            btnImportExcel.FlatAppearance.BorderSize = 0;
            btnImportExcel.Size = new Size(160, 30);
            btnImportExcel.Click += BtnImportExcel_Click;

            btnLoadQuotes = new Button();
            btnLoadQuotes.Text = "📈 Загрузить котировки";
            btnLoadQuotes.Font = new Font("Segoe UI", 10f);
            btnLoadQuotes.BackColor = Color.FromArgb(66, 133, 244);
            btnLoadQuotes.ForeColor = Color.White;
            btnLoadQuotes.FlatStyle = FlatStyle.Flat;
            btnLoadQuotes.FlatAppearance.BorderSize = 0;
            btnLoadQuotes.Size = new Size(160, 30);
            btnLoadQuotes.Click += BtnLoadQuotes_Click;

            btnUpdatePrices = new Button();
            btnUpdatePrices.Text = "🔄 Обновить цены";
            btnUpdatePrices.Font = new Font("Segoe UI", 10f);
            btnUpdatePrices.BackColor = Color.FromArgb(251, 188, 5);
            btnUpdatePrices.ForeColor = Color.White;
            btnUpdatePrices.FlatStyle = FlatStyle.Flat;
            btnUpdatePrices.FlatAppearance.BorderSize = 0;
            btnUpdatePrices.Size = new Size(160, 30);
            btnUpdatePrices.Click += BtnUpdatePrices_Click;

            btnRefresh = new Button();
            btnRefresh.Text = "🔄 Обновить";
            btnRefresh.Font = new Font("Segoe UI", 10f);
            btnRefresh.BackColor = Color.FromArgb(100, 100, 100);
            btnRefresh.ForeColor = Color.White;
            btnRefresh.FlatStyle = FlatStyle.Flat;
            btnRefresh.FlatAppearance.BorderSize = 0;
            btnRefresh.Size = new Size(120, 30);
            btnRefresh.Click += (s, e) => LoadData();

            lblTotalValue = new Label();
            lblTotalValue.Text = "Общая стоимость: 0 BYN";
            lblTotalValue.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            lblTotalValue.AutoSize = true;
            lblTotalValue.Margin = new Padding(20, 5, 0, 0);

            // Добавляем все элементы в FlowLayoutPanel
            topPanel.Controls.Add(title);
            topPanel.Controls.Add(btnAddTransaction);
            topPanel.Controls.Add(btnImportExcel);
            topPanel.Controls.Add(btnLoadQuotes);
            topPanel.Controls.Add(btnUpdatePrices);
            topPanel.Controls.Add(btnRefresh);
            topPanel.Controls.Add(lblTotalValue);

            layout.Controls.Add(topPanel, 0, 0);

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
            layout.Controls.Add(dgvAssets, 0, 1);

            // Таблица транзакций
            dgvTransactions = new DataGridView();
            dgvTransactions.Dock = DockStyle.Fill;
            dgvTransactions.BackgroundColor = Color.White;
            dgvTransactions.BorderStyle = BorderStyle.None;
            dgvTransactions.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvTransactions.ReadOnly = true;
            dgvTransactions.AllowUserToAddRows = false;
            dgvTransactions.AllowUserToDeleteRows = false;
            dgvTransactions.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            layout.Controls.Add(dgvTransactions, 0, 2);

            this.Controls.Add(layout);
        }

        private void LoadData()
        {
            LoadAssets();
            LoadTransactions();
        }

        private void LoadAssets()
        {
            try
            {
                string sql = @"
                    SELECT 
                        a.Ticker,
                        a.AssetName,
                        SUM(CASE WHEN t.Type = 'Buy' THEN t.Quantity ELSE -t.Quantity END) AS Quantity,
                        a.CurrentPrice,
                        SUM(CASE WHEN t.Type = 'Buy' THEN t.Quantity ELSE -t.Quantity END) * a.CurrentPrice AS TotalValue,
                        AVG(CASE WHEN t.Type = 'Buy' THEN t.PriceAtTransaction ELSE NULL END) AS AvgBuyPrice
                    FROM dbo.Transactions t
                    JOIN dbo.Assets a ON t.AssetID = a.AssetID
                    WHERE t.ClientID = @ClientID
                    GROUP BY a.AssetID, a.Ticker, a.AssetName, a.CurrentPrice
                    HAVING SUM(CASE WHEN t.Type = 'Buy' THEN t.Quantity ELSE -t.Quantity END) > 0";

                var param = new Microsoft.Data.SqlClient.SqlParameter("@ClientID", clientId);
                DataTable dt = DbHelper.ExecuteQuery(sql, new[] { param });

                dgvAssets.DataSource = dt;

                if (dgvAssets.Columns["CurrentPrice"] != null)
                    dgvAssets.Columns["CurrentPrice"].DefaultCellStyle.Format = "N4";
                if (dgvAssets.Columns["TotalValue"] != null)
                    dgvAssets.Columns["TotalValue"].DefaultCellStyle.Format = "N2";
                if (dgvAssets.Columns["AvgBuyPrice"] != null)
                    dgvAssets.Columns["AvgBuyPrice"].DefaultCellStyle.Format = "N4";

                decimal total = dt.AsEnumerable().Sum(r => r.Field<decimal>("TotalValue"));
                lblTotalValue.Text = $"Общая стоимость: {total:N2} BYN";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки активов: " + ex.Message);
            }
        }

        private void LoadTransactions()
        {
            try
            {
                string sql = @"
                    SELECT 
                        t.TransactionDate,
                        a.Ticker,
                        t.Type,
                        t.Quantity,
                        t.PriceAtTransaction,
                        t.Quantity * t.PriceAtTransaction AS Total,
                        t.Commission
                    FROM dbo.Transactions t
                    JOIN dbo.Assets a ON t.AssetID = a.AssetID
                    WHERE t.ClientID = @ClientID
                    ORDER BY t.TransactionDate DESC";

                var param = new Microsoft.Data.SqlClient.SqlParameter("@ClientID", clientId);
                DataTable dt = DbHelper.ExecuteQuery(sql, new[] { param });

                dgvTransactions.DataSource = dt;

                if (dgvTransactions.Columns["PriceAtTransaction"] != null)
                    dgvTransactions.Columns["PriceAtTransaction"].DefaultCellStyle.Format = "N4";
                if (dgvTransactions.Columns["Total"] != null)
                    dgvTransactions.Columns["Total"].DefaultCellStyle.Format = "N2";
                if (dgvTransactions.Columns["Commission"] != null)
                    dgvTransactions.Columns["Commission"].DefaultCellStyle.Format = "N2";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки транзакций: " + ex.Message);
            }
        }

        private void BtnAddTransaction_Click(object sender, EventArgs e)
        {
            var form = new TransactionForm(clientId);
            if (form.ShowDialog() == DialogResult.OK)
            {
                LoadData();
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Name = "PortfolioControl";
            this.Size = new Size(900, 600);
            this.ResumeLayout(false);
        }

        private void BtnImportExcel_Click(object sender, EventArgs e)
        {
            var form = new ImportForm(clientId);
            if (form.ShowDialog() == DialogResult.OK)
            {
                LoadData();
            }
        }

        private async void BtnLoadQuotes_Click(object sender, EventArgs e)
        {
            btnLoadQuotes.Enabled = false;
            btnLoadQuotes.Text = "⏳ Загрузка...";
            lblTotalValue.Text = "Загрузка исторических данных...";

            try
            {
                var apiService = new ApiService();
                await apiService.UpdateBynRates();

                // 1. Загружаем историю для всех активов клиента
                string sql = @"
            SELECT DISTINCT a.AssetID, a.Ticker
            FROM dbo.Transactions t
            JOIN dbo.Assets a ON t.AssetID = a.AssetID
            WHERE t.ClientID = @ClientID AND a.Ticker IS NOT NULL";
                var param = new Microsoft.Data.SqlClient.SqlParameter("@ClientID", clientId);
                DataTable dt = DbHelper.ExecuteQuery(sql, new[] { param });

                DateTime from = DateTime.Today.AddYears(-1);
                DateTime to = DateTime.Today;

                int total = dt.Rows.Count;
                int processed = 0;

                foreach (DataRow row in dt.Rows)
                {
                    int assetId = Convert.ToInt32(row["AssetID"]);
                    string ticker = row["Ticker"].ToString();
                    processed++;
                    lblTotalValue.Text = $"Загрузка истории {ticker} ({processed}/{total})...";
                    await Task.Delay(50);
                    await apiService.DownloadHistoricalPricesForAsset(assetId, ticker, from, to);
                }

                // 2. Загружаем историю для бенчмарка IMOEX
                string imoexSql = "SELECT AssetID FROM dbo.Assets WHERE Ticker = 'IMOEX'";
                object imoexIdObj = DbHelper.ExecuteScalar(imoexSql);
                if (imoexIdObj != null)
                {
                    int imoexId = Convert.ToInt32(imoexIdObj);
                    lblTotalValue.Text = "Загрузка истории IMOEX...";
                    await apiService.DownloadHistoricalPricesForAsset(imoexId, "IMOEX", from, to);
                }
                else
                {
                    // Если IMOEX нет, добавим его
                    string insertSql = "INSERT INTO dbo.Assets (Ticker, AssetName, Category) VALUES ('IMOEX', N'Индекс МосБиржи', N'Индекс'); SELECT SCOPE_IDENTITY();";
                    object newId = DbHelper.ExecuteScalar(insertSql);
                    if (newId != null)
                    {
                        int imoexId = Convert.ToInt32(newId);
                        await apiService.DownloadHistoricalPricesForAsset(imoexId, "IMOEX", from, to);
                    }
                }

                lblTotalValue.Text = "Исторические данные загружены";
                MessageBox.Show("Загружена история за 1 год для активов и индекса IMOEX.\nТеперь метрики на дэшборде будут корректными.", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки исторических данных: " + ex.Message);
            }
            finally
            {
                btnLoadQuotes.Enabled = true;
                btnLoadQuotes.Text = "📈 Загрузить котировки";
                LoadData();
            }
        }

        private async void BtnUpdatePrices_Click(object sender, EventArgs e)
        {
            btnUpdatePrices.Enabled = false;
            btnUpdatePrices.Text = "⏳ Обновление...";

            try
            {
                var apiService = new ApiService();
                await apiService.UpdateAllPricesFromWeb();

                MessageBox.Show("Цены на активы обновлены в соответствии с официальными курсами НБРБ.", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);

                LoadData(); // Обновляем таблицы
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при обновлении цен: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnUpdatePrices.Enabled = true;
                btnUpdatePrices.Text = "🔄 Обновить цены";
            }
        }
    }
}
