using AssetPerformanceManager.Data;
using AssetPerformanceManager.Models;
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace AssetPerformanceManager.UI
{
    public partial class TransactionForm : Form
    {
        private int clientId;
        private ComboBox cmbAsset;
        private ComboBox cmbType;
        private TextBox txtQuantity;
        private TextBox txtPrice;
        private TextBox txtCommission;
        private DateTimePicker dtpDate;
        private Button btnSave;
        private Button btnCancel;

        public TransactionForm(int clientId)
        {
            this.clientId = clientId;
            InitializeComponent();
            SetupUI();
            LoadAssets();
        }

        private void SetupUI()
        {
            this.Text = "Новая транзакция";
            this.Size = new Size(400, 350);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 6;
            layout.Padding = new Padding(20);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 70));

            // Актив
            layout.Controls.Add(new Label { Text = "Актив:", Anchor = AnchorStyles.Right }, 0, 0);
            cmbAsset = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
            layout.Controls.Add(cmbAsset, 1, 0);

            // Тип
            layout.Controls.Add(new Label { Text = "Тип:", Anchor = AnchorStyles.Right }, 0, 1);
            cmbType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            cmbType.Items.AddRange(new[] { "Buy", "Sell" });
            cmbType.SelectedIndex = 0;
            layout.Controls.Add(cmbType, 1, 1);

            // Количество
            layout.Controls.Add(new Label { Text = "Количество:", Anchor = AnchorStyles.Right }, 0, 2);
            txtQuantity = new TextBox();
            layout.Controls.Add(txtQuantity, 1, 2);

            // Цена
            layout.Controls.Add(new Label { Text = "Цена:", Anchor = AnchorStyles.Right }, 0, 3);
            txtPrice = new TextBox();
            layout.Controls.Add(txtPrice, 1, 3);

            // Комиссия
            layout.Controls.Add(new Label { Text = "Комиссия (BYN):", Anchor = AnchorStyles.Right }, 0, 4);
            txtCommission = new TextBox { Text = "0" };
            layout.Controls.Add(txtCommission, 1, 4);

            // Дата
            layout.Controls.Add(new Label { Text = "Дата:", Anchor = AnchorStyles.Right }, 0, 5);
            dtpDate = new DateTimePicker { Value = DateTime.Now, Width = 200 };
            layout.Controls.Add(dtpDate, 1, 5);

            // Кнопки
            Panel buttonPanel = new Panel { Dock = DockStyle.Bottom, Height = 50 };
            btnSave = new Button { Text = "Сохранить", DialogResult = DialogResult.OK, BackColor = Color.FromArgb(52, 168, 83), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Width = 100 };
            btnSave.Click += BtnSave_Click;
            btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, BackColor = Color.Gray, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Width = 100 };
            btnCancel.Location = new Point(120, 0);

            buttonPanel.Controls.Add(btnSave);
            buttonPanel.Controls.Add(btnCancel);
            this.Controls.Add(buttonPanel);
            this.Controls.Add(layout);
        }

        private void LoadAssets()
        {
            DataTable dt = DbHelper.ExecuteQuery("SELECT AssetID, Ticker FROM dbo.Assets ORDER BY Ticker");
            cmbAsset.DataSource = dt;
            cmbAsset.DisplayMember = "Ticker";
            cmbAsset.ValueMember = "AssetID";
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            try
            {
                if (cmbAsset.SelectedValue == null)
                {
                    MessageBox.Show("Выберите актив");
                    return;
                }

                int assetId = (int)cmbAsset.SelectedValue;
                string type = cmbType.SelectedItem.ToString();
                decimal quantity = decimal.Parse(txtQuantity.Text);
                decimal price = decimal.Parse(txtPrice.Text);
                decimal commission = string.IsNullOrWhiteSpace(txtCommission.Text) ? 0 : decimal.Parse(txtCommission.Text);
                DateTime date = dtpDate.Value;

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
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Name = "TransactionForm";
            this.ResumeLayout(false);
        }
    }
}