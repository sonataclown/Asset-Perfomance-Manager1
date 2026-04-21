using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using AssetPerformanceManager.Data;
using AssetPerformanceManager.Services;

namespace AssetPerformanceManager.UI
{
    public partial class QuoteLoaderForm : Form
    {
        private DataGridView dgvTickers;
        private Button btnLoad;
        private Button btnCancel;
        private ProgressBar progressBar;
        private Label lblStatus;

        public QuoteLoaderForm()
        {
            InitializeComponent();
            this.Text = "Загрузка исторических котировок с MOEX";
            this.Size = new Size(600, 450);
            this.StartPosition = FormStartPosition.CenterParent;
            SetupUI();
            LoadTickers();
        }

        private void SetupUI()
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 4;
            layout.Padding = new Padding(15);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

            // Верхняя панель
            Panel topPanel = new Panel();
            topPanel.Dock = DockStyle.Fill;

            btnLoad = new Button();
            btnLoad.Text = "⬇️ Загрузить котировки за год";
            btnLoad.Font = new Font("Segoe UI", 10f);
            btnLoad.BackColor = Color.FromArgb(52, 168, 83);
            btnLoad.ForeColor = Color.White;
            btnLoad.FlatStyle = FlatStyle.Flat;
            btnLoad.FlatAppearance.BorderSize = 0;
            btnLoad.Size = new Size(200, 35);
            btnLoad.Location = new Point(0, 5);
            btnLoad.Click += BtnLoad_Click;

            btnCancel = new Button();
            btnCancel.Text = "Отмена";
            btnCancel.Font = new Font("Segoe UI", 10f);
            btnCancel.Size = new Size(100, 35);
            btnCancel.Location = new Point(220, 5);
            btnCancel.Click += (s, e) => this.Close();

            topPanel.Controls.Add(btnLoad);
            topPanel.Controls.Add(btnCancel);
            layout.Controls.Add(topPanel, 0, 0);

            // Таблица тикеров
            dgvTickers = new DataGridView();
            dgvTickers.Dock = DockStyle.Fill;
            dgvTickers.BackgroundColor = Color.White;
            dgvTickers.BorderStyle = BorderStyle.None;
            dgvTickers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvTickers.ReadOnly = true;
            dgvTickers.AllowUserToAddRows = false;
            dgvTickers.AllowUserToDeleteRows = false;
            dgvTickers.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            layout.Controls.Add(dgvTickers, 0, 1);

            // Прогресс-бар
            progressBar = new ProgressBar();
            progressBar.Dock = DockStyle.Fill;
            progressBar.Style = ProgressBarStyle.Continuous;
            layout.Controls.Add(progressBar, 0, 2);

            // Статус
            lblStatus = new Label();
            lblStatus.Text = "Готово";
            lblStatus.Dock = DockStyle.Fill;
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            layout.Controls.Add(lblStatus, 0, 3);

            this.Controls.Add(layout);
        }

        private void LoadTickers()
        {
            DataTable dt = DbHelper.ExecuteQuery("SELECT AssetID, Ticker, AssetName FROM dbo.Assets ORDER BY Ticker");
            dgvTickers.DataSource = dt;
            dgvTickers.Columns["AssetID"].Visible = false;
        }

        private async void BtnLoad_Click(object sender, EventArgs e)
        {
            btnLoad.Enabled = false;
            progressBar.Value = 0;
            lblStatus.Text = "Начинаем загрузку...";

            var service = new MoexDataService();
            var assets = ((DataTable)dgvTickers.DataSource).AsEnumerable()
                .Select(r => new { Id = r.Field<int>("AssetID"), Ticker = r.Field<string>("Ticker") })
                .ToList();

            if (!assets.Any())
            {
                MessageBox.Show("Нет тикеров для загрузки. Добавьте активы в таблицу Assets.");
                btnLoad.Enabled = true;
                return;
            }

            progressBar.Maximum = assets.Count;
            DateTime from = DateTime.Today.AddYears(-1);
            DateTime till = DateTime.Today;

            for (int i = 0; i < assets.Count; i++)
            {
                var asset = assets[i];
                lblStatus.Text = $"Загрузка {asset.Ticker} ({i + 1} из {assets.Count})...";
                progressBar.Value = i + 1;

                var prices = await service.DownloadAssetPricesAsync(asset.Ticker, from, till);
                if (prices.Any())
                {
                    service.SaveAssetPrices(asset.Id, prices);
                }

                // Небольшая задержка, чтобы не перегружать API
                await Task.Delay(200);
            }

            lblStatus.Text = "Загрузка завершена!";
            MessageBox.Show("Исторические данные успешно загружены!", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
            btnLoad.Enabled = true;
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Name = "QuoteLoaderForm";
            this.ResumeLayout(false);
        }
    }
}