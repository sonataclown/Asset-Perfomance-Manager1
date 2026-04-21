using AssetPerformanceManager.Data;
using OfficeOpenXml;
using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AssetPerformanceManager.UI
{
    public partial class ImportForm : Form
    {
        private int clientId;
        private DataGridView dgvPreview;
        private Button btnLoad;
        private Button btnImport;
        private Label lblStatus;
        private string filePath;

        public ImportForm(int clientId)
        {
            this.clientId = clientId;
            InitializeComponent();
            this.Text = "Импорт транзакций из Excel";
            this.Size = new Size(800, 600);
            this.StartPosition = FormStartPosition.CenterParent;
            SetupUI();
        }

        private void SetupUI()
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            layout.Padding = new Padding(15);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

            // Верхняя панель
            Panel topPanel = new Panel();
            topPanel.Dock = DockStyle.Fill;

            btnLoad = new Button();
            btnLoad.Text = "📂 Загрузить файл Excel";
            btnLoad.Font = new Font("Segoe UI", 10f);
            btnLoad.Size = new Size(200, 35);
            btnLoad.Location = new Point(0, 5);
            btnLoad.Click += BtnLoad_Click;

            lblStatus = new Label();
            lblStatus.Text = "Выберите файл с транзакциями";
            lblStatus.Font = new Font("Segoe UI", 10f);
            lblStatus.Location = new Point(220, 12);
            lblStatus.AutoSize = true;

            topPanel.Controls.Add(btnLoad);
            topPanel.Controls.Add(lblStatus);
            layout.Controls.Add(topPanel, 0, 0);

            // Предпросмотр
            dgvPreview = new DataGridView();
            dgvPreview.Dock = DockStyle.Fill;
            dgvPreview.BackgroundColor = Color.White;
            dgvPreview.BorderStyle = BorderStyle.None;
            dgvPreview.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvPreview.ReadOnly = true;
            dgvPreview.AllowUserToAddRows = false;
            dgvPreview.AllowUserToDeleteRows = false;
            layout.Controls.Add(dgvPreview, 0, 1);

            // Нижняя панель
            Panel bottomPanel = new Panel();
            bottomPanel.Dock = DockStyle.Fill;

            btnImport = new Button();
            btnImport.Text = "⬇️ Импортировать";
            btnImport.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            btnImport.BackColor = Color.FromArgb(52, 168, 83);
            btnImport.ForeColor = Color.White;
            btnImport.FlatStyle = FlatStyle.Flat;
            btnImport.FlatAppearance.BorderSize = 0;
            btnImport.Size = new Size(150, 35);
            btnImport.Location = new Point(0, 5);
            btnImport.Enabled = false;
            btnImport.Click += BtnImport_Click;

            Button btnCancel = new Button();
            btnCancel.Text = "Отмена";
            btnCancel.Font = new Font("Segoe UI", 10f);
            btnCancel.Size = new Size(100, 35);
            btnCancel.Location = new Point(170, 5);
            btnCancel.Click += (s, e) => this.Close();

            bottomPanel.Controls.Add(btnImport);
            bottomPanel.Controls.Add(btnCancel);
            layout.Controls.Add(bottomPanel, 0, 2);

            this.Controls.Add(layout);
        }

        private void BtnLoad_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Excel Files|*.xlsx;*.xls";
                ofd.Title = "Выберите файл с транзакциями";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    filePath = ofd.FileName;
                    LoadPreview();
                }
            }
        }

        private void LoadPreview()
        {
            try
            {
                ExcelPackage.License.SetNonCommercialPersonal("YourName");
                using (var package = new ExcelPackage(new FileInfo(filePath)))
                {
                    var worksheet = package.Workbook.Worksheets[0];
                    var dt = new DataTable();

                    // Считываем заголовки (предполагаем, что первая строка - названия столбцов)
                    for (int col = 1; col <= worksheet.Dimension.Columns; col++)
                    {
                        string header = worksheet.Cells[1, col].Text;
                        dt.Columns.Add(header);
                    }

                    // Данные
                    for (int row = 2; row <= worksheet.Dimension.Rows; row++)
                    {
                        var dataRow = dt.NewRow();
                        for (int col = 1; col <= worksheet.Dimension.Columns; col++)
                        {
                            dataRow[col - 1] = worksheet.Cells[row, col].Text;
                        }
                        dt.Rows.Add(dataRow);
                    }

                    dgvPreview.DataSource = dt;
                    lblStatus.Text = $"Загружено {dt.Rows.Count} записей";
                    btnImport.Enabled = dt.Rows.Count > 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка чтения файла: " + ex.Message);
                btnImport.Enabled = false;
            }
        }

        private void BtnImport_Click(object sender, EventArgs e)
        {
            try
            {
                ExcelPackage.License.SetNonCommercialPersonal("YourName");
                using (var package = new ExcelPackage(new FileInfo(filePath)))
                {
                    var worksheet = package.Workbook.Worksheets[0];
                    int imported = 0;

                    for (int row = 2; row <= worksheet.Dimension.Rows; row++)
                    {
                        // Ожидаем столбцы: Ticker, Type (Buy/Sell), Quantity, Price, Commission (опц.), Date
                        string ticker = worksheet.Cells[row, 1].Text;
                        string type = worksheet.Cells[row, 2].Text;
                        decimal quantity = ParseDecimal(worksheet.Cells[row, 3].Text);
                        decimal price = ParseDecimal(worksheet.Cells[row, 4].Text);
                        decimal commission = 0;
                        if (worksheet.Dimension.Columns >= 5)
                            commission = ParseDecimal(worksheet.Cells[row, 5].Text);
                        DateTime date = DateTime.Parse(worksheet.Cells[row, 6].Text);

                        // Находим AssetID по тикеру
                        string assetSql = "SELECT AssetID FROM dbo.Assets WHERE Ticker = @Ticker";
                        var assetParam = new Microsoft.Data.SqlClient.SqlParameter("@Ticker", ticker);
                        object assetIdObj = DbHelper.ExecuteScalar(assetSql, new[] { assetParam });

                        if (assetIdObj == null || assetIdObj == DBNull.Value)
                        {
                            // Актив не найден — пропускаем или создаём?
                            continue;
                        }
                        int assetId = Convert.ToInt32(assetIdObj);

                        // Вставляем транзакцию
                        string sql = @"
                            INSERT INTO dbo.Transactions (AssetID, Type, Quantity, PriceAtTransaction, Commission, TransactionDate, ClientID)
                            VALUES (@AssetID, @Type, @Quantity, @Price, @Commission, @Date, @ClientID)";

                        var parameters = new[]
                        {
                            new Microsoft.Data.SqlClient.SqlParameter("@AssetID", assetId),
                            new Microsoft.Data.SqlClient.SqlParameter("@Type", type),
                            new Microsoft.Data.SqlClient.SqlParameter("@Quantity", quantity),
                            new Microsoft.Data.SqlClient.SqlParameter("@Price", price),
                            new Microsoft.Data.SqlClient.SqlParameter("@Commission", commission),
                            new Microsoft.Data.SqlClient.SqlParameter("@Date", date),
                            new Microsoft.Data.SqlClient.SqlParameter("@ClientID", clientId)
                        };

                        DbHelper.ExecuteNonQuery(sql, parameters);
                        imported++;
                    }

                    MessageBox.Show($"Успешно импортировано {imported} транзакций.", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка импорта: " + ex.Message);
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Name = "ImportForm";
            this.ResumeLayout(false);
        }

        private decimal ParseDecimal(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return 0;
            // Заменяем запятую на точку для инвариантного парсинга
            string normalized = text.Replace(',', '.');
            if (decimal.TryParse(normalized, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal result))
                return result;
            return 0;
        }
    }
}