using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using AssetPerformanceManager.Data;
using Microsoft.Data.SqlClient;

namespace AssetPerformanceManager.UI
{
    public partial class ClientsForm : Form
    {
        private DataGridView dgvClients;
        private Button btnAdd;
        private Button btnEdit;
        private Button btnDelete;
        private Button btnRefresh;

        public ClientsForm()
        {
            InitializeComponent();
            this.Text = "Управление клиентами";
            this.Size = new Size(700, 500);
            this.StartPosition = FormStartPosition.CenterParent;
            SetupUI();
            LoadClients();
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

            // Верхняя панель с кнопками
            Panel topPanel = new Panel();
            topPanel.Dock = DockStyle.Fill;

            btnAdd = new Button();
            btnAdd.Text = "➕ Добавить";
            btnAdd.Font = new Font("Segoe UI", 10f);
            btnAdd.BackColor = Color.FromArgb(52, 168, 83);
            btnAdd.ForeColor = Color.White;
            btnAdd.FlatStyle = FlatStyle.Flat;
            btnAdd.FlatAppearance.BorderSize = 0;
            btnAdd.Size = new Size(120, 35);
            btnAdd.Location = new Point(0, 5);
            btnAdd.Click += BtnAdd_Click;

            btnEdit = new Button();
            btnEdit.Text = "✏️ Изменить";
            btnEdit.Font = new Font("Segoe UI", 10f);
            btnEdit.BackColor = Color.FromArgb(66, 133, 244);
            btnEdit.ForeColor = Color.White;
            btnEdit.FlatStyle = FlatStyle.Flat;
            btnEdit.FlatAppearance.BorderSize = 0;
            btnEdit.Size = new Size(120, 35);
            btnEdit.Location = new Point(130, 5);
            btnEdit.Click += BtnEdit_Click;

            btnDelete = new Button();
            btnDelete.Text = "❌ Удалить";
            btnDelete.Font = new Font("Segoe UI", 10f);
            btnDelete.BackColor = Color.FromArgb(234, 67, 53);
            btnDelete.ForeColor = Color.White;
            btnDelete.FlatStyle = FlatStyle.Flat;
            btnDelete.FlatAppearance.BorderSize = 0;
            btnDelete.Size = new Size(120, 35);
            btnDelete.Location = new Point(260, 5);
            btnDelete.Click += BtnDelete_Click;

            btnRefresh = new Button();
            btnRefresh.Text = "🔄 Обновить";
            btnRefresh.Font = new Font("Segoe UI", 10f);
            btnRefresh.BackColor = Color.FromArgb(251, 188, 5);
            btnRefresh.ForeColor = Color.White;
            btnRefresh.FlatStyle = FlatStyle.Flat;
            btnRefresh.FlatAppearance.BorderSize = 0;
            btnRefresh.Size = new Size(120, 35);
            btnRefresh.Location = new Point(390, 5);
            btnRefresh.Click += (s, e) => LoadClients();

            topPanel.Controls.Add(btnAdd);
            topPanel.Controls.Add(btnEdit);
            topPanel.Controls.Add(btnDelete);
            topPanel.Controls.Add(btnRefresh);
            layout.Controls.Add(topPanel, 0, 0);

            // Таблица клиентов
            dgvClients = new DataGridView();
            dgvClients.Dock = DockStyle.Fill;
            dgvClients.BackgroundColor = Color.White;
            dgvClients.BorderStyle = BorderStyle.None;
            dgvClients.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvClients.ReadOnly = true;
            dgvClients.AllowUserToAddRows = false;
            dgvClients.AllowUserToDeleteRows = false;
            dgvClients.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvClients.MultiSelect = false;
            layout.Controls.Add(dgvClients, 0, 1);

            this.Controls.Add(layout);
        }

        private void LoadClients()
        {
            try
            {
                string sql = "SELECT ClientID, FullName, Email, Phone, Notes, CreatedAt FROM dbo.Clients ORDER BY FullName";
                DataTable dt = DbHelper.ExecuteQuery(sql);
                dgvClients.DataSource = dt;

                // Скрываем ID, если нужно
                if (dgvClients.Columns["ClientID"] != null)
                    dgvClients.Columns["ClientID"].Visible = false;
                if (dgvClients.Columns["CreatedAt"] != null)
                    dgvClients.Columns["CreatedAt"].DefaultCellStyle.Format = "dd.MM.yyyy";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки списка клиентов: " + ex.Message);
            }
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            var form = new ClientEditForm();
            if (form.ShowDialog() == DialogResult.OK)
            {
                LoadClients();
            }
        }

        private void BtnEdit_Click(object sender, EventArgs e)
        {
            if (dgvClients.SelectedRows.Count == 0)
            {
                MessageBox.Show("Выберите клиента для редактирования.");
                return;
            }

            int clientId = Convert.ToInt32(dgvClients.SelectedRows[0].Cells["ClientID"].Value);
            var form = new ClientEditForm(clientId);
            if (form.ShowDialog() == DialogResult.OK)
            {
                LoadClients();
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (dgvClients.SelectedRows.Count == 0)
            {
                MessageBox.Show("Выберите клиента для удаления.");
                return;
            }

            int clientId = Convert.ToInt32(dgvClients.SelectedRows[0].Cells["ClientID"].Value);
            string fullName = dgvClients.SelectedRows[0].Cells["FullName"].Value.ToString();

            if (MessageBox.Show($"Удалить клиента «{fullName}»? Все связанные транзакции также будут удалены!",
                "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try
                {
                    // Удаляем транзакции клиента (каскадного удаления нет, делаем вручную)
                    DbHelper.ExecuteNonQuery("DELETE FROM dbo.Transactions WHERE ClientID = @ClientID",
                        new[] { new SqlParameter("@ClientID", clientId) });

                    // Удаляем клиента
                    DbHelper.ExecuteNonQuery("DELETE FROM dbo.Clients WHERE ClientID = @ClientID",
                        new[] { new SqlParameter("@ClientID", clientId) });

                    LoadClients();
                    MessageBox.Show("Клиент удалён.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка удаления: " + ex.Message);
                }
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Name = "ClientsForm";
            this.ResumeLayout(false);
        }
    }
}