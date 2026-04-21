using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using AssetPerformanceManager.Data;
using Microsoft.Data.SqlClient;

namespace AssetPerformanceManager.UI
{
    public partial class AssetsForm : Form
    {
        private DataGridView dgvAssets;
        private Button btnAdd;
        private Button btnEdit;
        private Button btnDelete;
        private Button btnRefresh;

        public AssetsForm()
        {
            InitializeComponent();
            this.Text = "Управление справочником активов";
            this.Size = new Size(800, 500);
            this.StartPosition = FormStartPosition.CenterParent;
            SetupUI();
            LoadAssets();
        }

        private void SetupUI()
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.Padding = new Padding(15);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Panel topPanel = new Panel();
            topPanel.Dock = DockStyle.Fill;

            btnAdd = new Button
            {
                Text = "➕ Добавить",
                BackColor = Color.FromArgb(52, 168, 83),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(120, 35),
                Location = new Point(0, 5)
            };
            btnAdd.Click += BtnAdd_Click;

            btnEdit = new Button
            {
                Text = "✏️ Изменить",
                BackColor = Color.FromArgb(66, 133, 244),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(120, 35),
                Location = new Point(130, 5)
            };
            btnEdit.Click += BtnEdit_Click;

            btnDelete = new Button
            {
                Text = "❌ Удалить",
                BackColor = Color.FromArgb(234, 67, 53),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(120, 35),
                Location = new Point(260, 5)
            };
            btnDelete.Click += BtnDelete_Click;

            btnRefresh = new Button
            {
                Text = "🔄 Обновить",
                BackColor = Color.FromArgb(251, 188, 5),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(120, 35),
                Location = new Point(390, 5)
            };
            btnRefresh.Click += (s, e) => LoadAssets();

            topPanel.Controls.Add(btnAdd);
            topPanel.Controls.Add(btnEdit);
            topPanel.Controls.Add(btnDelete);
            topPanel.Controls.Add(btnRefresh);
            layout.Controls.Add(topPanel, 0, 0);

            dgvAssets = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            layout.Controls.Add(dgvAssets, 0, 1);

            this.Controls.Add(layout);
        }

        private void LoadAssets()
        {
            DataTable dt = DbHelper.ExecuteQuery("SELECT AssetID, Ticker, AssetName, CurrentPrice, Category FROM dbo.Assets ORDER BY Ticker");
            dgvAssets.DataSource = dt;
            if (dgvAssets.Columns["AssetID"] != null) dgvAssets.Columns["AssetID"].Visible = false;
            if (dgvAssets.Columns["CurrentPrice"] != null) dgvAssets.Columns["CurrentPrice"].DefaultCellStyle.Format = "N4";
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            var form = new AssetEditForm();
            if (form.ShowDialog() == DialogResult.OK) LoadAssets();
        }

        private void BtnEdit_Click(object sender, EventArgs e)
        {
            if (dgvAssets.SelectedRows.Count == 0) { MessageBox.Show("Выберите актив"); return; }
            int id = Convert.ToInt32(dgvAssets.SelectedRows[0].Cells["AssetID"].Value);
            var form = new AssetEditForm(id);
            if (form.ShowDialog() == DialogResult.OK) LoadAssets();
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (dgvAssets.SelectedRows.Count == 0) { MessageBox.Show("Выберите актив"); return; }
            int id = Convert.ToInt32(dgvAssets.SelectedRows[0].Cells["AssetID"].Value);
            string ticker = dgvAssets.SelectedRows[0].Cells["Ticker"].Value.ToString();
            if (MessageBox.Show($"Удалить актив {ticker}?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try
                {
                    DbHelper.ExecuteNonQuery("DELETE FROM dbo.AssetPrices WHERE AssetID = @AssetID", new[] { new SqlParameter("@AssetID", id) });
                    DbHelper.ExecuteNonQuery("DELETE FROM dbo.Transactions WHERE AssetID = @AssetID", new[] { new SqlParameter("@AssetID", id) });
                    DbHelper.ExecuteNonQuery("DELETE FROM dbo.Assets WHERE AssetID = @AssetID", new[] { new SqlParameter("@AssetID", id) });
                    LoadAssets();
                }
                catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Name = "AssetsForm";
            this.ResumeLayout(false);
        }
    }
}