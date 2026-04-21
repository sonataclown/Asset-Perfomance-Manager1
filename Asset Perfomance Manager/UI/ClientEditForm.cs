using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using AssetPerformanceManager.Data;
using Microsoft.Data.SqlClient;

namespace AssetPerformanceManager.UI
{
    public partial class ClientEditForm : Form
    {
        private int? clientId;
        private TextBox txtFullName;
        private TextBox txtEmail;
        private TextBox txtPhone;
        private TextBox txtNotes;
        private Button btnSave;
        private Button btnCancel;

        public ClientEditForm(int? clientId = null)
        {
            this.clientId = clientId;
            InitializeComponent();
            this.Text = clientId.HasValue ? "Редактирование клиента" : "Новый клиент";
            this.Size = new Size(450, 350);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            SetupUI();

            if (clientId.HasValue)
                LoadClientData();
        }

        private void SetupUI()
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 5;
            layout.Padding = new Padding(20);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));

            // ФИО
            layout.Controls.Add(new Label { Text = "ФИО:", Anchor = AnchorStyles.Right }, 0, 0);
            txtFullName = new TextBox();
            layout.Controls.Add(txtFullName, 1, 0);

            // Email
            layout.Controls.Add(new Label { Text = "Email:", Anchor = AnchorStyles.Right }, 0, 1);
            txtEmail = new TextBox();
            layout.Controls.Add(txtEmail, 1, 1);

            // Телефон
            layout.Controls.Add(new Label { Text = "Телефон:", Anchor = AnchorStyles.Right }, 0, 2);
            txtPhone = new TextBox();
            layout.Controls.Add(txtPhone, 1, 2);

            // Примечания
            layout.Controls.Add(new Label { Text = "Примечания:", Anchor = AnchorStyles.Right }, 0, 3);
            txtNotes = new TextBox { Multiline = true, Height = 60 };
            layout.Controls.Add(txtNotes, 1, 3);

            // Кнопки
            Panel buttonPanel = new Panel { Dock = DockStyle.Bottom, Height = 50 };
            btnSave = new Button { Text = "Сохранить", DialogResult = DialogResult.OK, BackColor = Color.FromArgb(52, 168, 83), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Width = 100 };
            btnSave.Click += BtnSave_Click;
            btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, BackColor = Color.Gray, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Width = 100, Location = new Point(110, 0) };

            buttonPanel.Controls.Add(btnSave);
            buttonPanel.Controls.Add(btnCancel);
            this.Controls.Add(buttonPanel);
            this.Controls.Add(layout);
        }

        private void LoadClientData()
        {
            string sql = "SELECT FullName, Email, Phone, Notes FROM dbo.Clients WHERE ClientID = @ClientID";
            var param = new SqlParameter("@ClientID", clientId.Value);
            DataTable dt = DbHelper.ExecuteQuery(sql, new[] { param });
            if (dt.Rows.Count > 0)
            {
                DataRow row = dt.Rows[0];
                txtFullName.Text = row["FullName"].ToString();
                txtEmail.Text = row["Email"]?.ToString();
                txtPhone.Text = row["Phone"]?.ToString();
                txtNotes.Text = row["Notes"]?.ToString();
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFullName.Text))
            {
                MessageBox.Show("Введите ФИО клиента.");
                return;
            }

            try
            {
                string sql;
                SqlParameter[] parameters;

                if (clientId.HasValue)
                {
                    sql = @"UPDATE dbo.Clients SET 
                                FullName = @FullName, Email = @Email, Phone = @Phone, Notes = @Notes
                            WHERE ClientID = @ClientID";
                    parameters = new[]
                    {
                        new SqlParameter("@FullName", txtFullName.Text),
                        new SqlParameter("@Email", string.IsNullOrEmpty(txtEmail.Text) ? DBNull.Value : (object)txtEmail.Text),
                        new SqlParameter("@Phone", string.IsNullOrEmpty(txtPhone.Text) ? DBNull.Value : (object)txtPhone.Text),
                        new SqlParameter("@Notes", string.IsNullOrEmpty(txtNotes.Text) ? DBNull.Value : (object)txtNotes.Text),
                        new SqlParameter("@ClientID", clientId.Value)
                    };
                }
                else
                {
                    sql = @"INSERT INTO dbo.Clients (FullName, Email, Phone, Notes) 
                            VALUES (@FullName, @Email, @Phone, @Notes)";
                    parameters = new[]
                    {
                        new SqlParameter("@FullName", txtFullName.Text),
                        new SqlParameter("@Email", string.IsNullOrEmpty(txtEmail.Text) ? DBNull.Value : (object)txtEmail.Text),
                        new SqlParameter("@Phone", string.IsNullOrEmpty(txtPhone.Text) ? DBNull.Value : (object)txtPhone.Text),
                        new SqlParameter("@Notes", string.IsNullOrEmpty(txtNotes.Text) ? DBNull.Value : (object)txtNotes.Text)
                    };
                }

                DbHelper.ExecuteNonQuery(sql, parameters);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message);
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Name = "ClientEditForm";
            this.ResumeLayout(false);
        }
    }
}