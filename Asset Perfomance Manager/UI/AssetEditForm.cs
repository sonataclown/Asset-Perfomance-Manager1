using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using AssetPerformanceManager.Data;
using Microsoft.Data.SqlClient;

namespace AssetPerformanceManager.UI
{
    public partial class AssetEditForm : Form
    {
        private int? assetId;
        private TextBox txtTicker, txtAssetName, txtCurrentPrice, txtCategory;
        private Button btnSave, btnCancel;

        public AssetEditForm(int? assetId = null)
        {
            this.assetId = assetId;
            InitializeComponent();
            this.Text = assetId.HasValue ? "Редактировать актив" : "Новый актив";
            this.Size = new Size(400, 300);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            SetupUI();
            if (assetId.HasValue) LoadData();
        }

        private void SetupUI()
        {
            TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new Padding(20) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));

            layout.Controls.Add(new Label { Text = "Тикер:", Anchor = AnchorStyles.Right }, 0, 0);
            txtTicker = new TextBox(); layout.Controls.Add(txtTicker, 1, 0);

            layout.Controls.Add(new Label { Text = "Название:", Anchor = AnchorStyles.Right }, 0, 1);
            txtAssetName = new TextBox(); layout.Controls.Add(txtAssetName, 1, 1);

            layout.Controls.Add(new Label { Text = "Текущая цена:", Anchor = AnchorStyles.Right }, 0, 2);
            txtCurrentPrice = new TextBox(); layout.Controls.Add(txtCurrentPrice, 1, 2);

            layout.Controls.Add(new Label { Text = "Категория:", Anchor = AnchorStyles.Right }, 0, 3);
            txtCategory = new TextBox(); layout.Controls.Add(txtCategory, 1, 3);

            Panel buttonPanel = new Panel { Dock = DockStyle.Bottom, Height = 50 };
            btnSave = new Button { Text = "Сохранить", DialogResult = DialogResult.OK, BackColor = Color.FromArgb(52, 168, 83), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Width = 100 };
            btnSave.Click += BtnSave_Click;
            btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, BackColor = Color.Gray, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Width = 100, Location = new Point(110, 0) };
            buttonPanel.Controls.Add(btnSave);
            buttonPanel.Controls.Add(btnCancel);
            this.Controls.Add(buttonPanel);
            this.Controls.Add(layout);
        }

        private void LoadData()
        {
            var dt = DbHelper.ExecuteQuery("SELECT Ticker, AssetName, CurrentPrice, Category FROM dbo.Assets WHERE AssetID = @AssetID",
                new[] { new SqlParameter("@AssetID", assetId.Value) });
            if (dt.Rows.Count > 0)
            {
                txtTicker.Text = dt.Rows[0]["Ticker"].ToString();
                txtAssetName.Text = dt.Rows[0]["AssetName"].ToString();
                txtCurrentPrice.Text = dt.Rows[0]["CurrentPrice"].ToString();
                txtCategory.Text = dt.Rows[0]["Category"]?.ToString();
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTicker.Text)) { MessageBox.Show("Введите тикер"); return; }
            if (!decimal.TryParse(txtCurrentPrice.Text, out decimal price)) price = 0;

            try
            {
                if (assetId.HasValue)
                {
                    string sql = @"UPDATE dbo.Assets SET Ticker=@Ticker, AssetName=@Name, CurrentPrice=@Price, Category=@Cat WHERE AssetID=@ID";
                    DbHelper.ExecuteNonQuery(sql, new[] {
                        new SqlParameter("@Ticker", txtTicker.Text),
                        new SqlParameter("@Name", txtAssetName.Text),
                        new SqlParameter("@Price", price),
                        new SqlParameter("@Cat", (object)txtCategory.Text ?? DBNull.Value),
                        new SqlParameter("@ID", assetId.Value)
                    });
                }
                else
                {
                    string sql = @"INSERT INTO dbo.Assets (Ticker, AssetName, CurrentPrice, Category) VALUES (@Ticker, @Name, @Price, @Cat)";
                    DbHelper.ExecuteNonQuery(sql, new[] {
                        new SqlParameter("@Ticker", txtTicker.Text),
                        new SqlParameter("@Name", txtAssetName.Text),
                        new SqlParameter("@Price", price),
                        new SqlParameter("@Cat", (object)txtCategory.Text ?? DBNull.Value)
                    });
                }
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Name = "AssetEditForm";
            this.ResumeLayout(false);
        }
    }
}