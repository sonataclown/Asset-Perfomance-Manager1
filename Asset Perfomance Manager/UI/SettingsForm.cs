using System;
using System.Drawing;
using System.Windows.Forms;
using AssetPerformanceManager.Services;

namespace AssetPerformanceManager.UI
{
    public partial class SettingsForm : Form
    {
        private TextBox txtRiskFreeRate;
        private TextBox txtBenchmarkTicker;
        private Button btnSave;
        private Button btnCancel;

        public SettingsForm()
        {
            InitializeComponent();
            this.Text = "Настройки приложения";
            this.Size = new Size(400, 250);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            SetupUI();
            LoadSettings();
        }

        private void SetupUI()
        {
            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 2;
            layout.RowCount = 3;
            layout.Padding = new Padding(20);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));

            // Безрисковая ставка
            layout.Controls.Add(new Label { Text = "Безрисковая ставка (%):", Anchor = AnchorStyles.Right }, 0, 0);
            txtRiskFreeRate = new TextBox();
            layout.Controls.Add(txtRiskFreeRate, 1, 0);

            // Тикер бенчмарка
            layout.Controls.Add(new Label { Text = "Тикер бенчмарка:", Anchor = AnchorStyles.Right }, 0, 1);
            txtBenchmarkTicker = new TextBox();
            layout.Controls.Add(txtBenchmarkTicker, 1, 1);

            // Кнопки
            Panel buttonPanel = new Panel { Dock = DockStyle.Bottom, Height = 60 }; // увеличили высоту
            btnSave = new Button { Text = "Сохранить", DialogResult = DialogResult.OK, BackColor = Color.FromArgb(52, 168, 83), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Width = 110, Height = 35 };
            btnSave.Click += BtnSave_Click;
            btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel, BackColor = Color.Gray, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Width = 110, Height = 35, Location = new Point(120, 0) };

            buttonPanel.Controls.Add(btnSave);
            buttonPanel.Controls.Add(btnCancel);
            this.Controls.Add(buttonPanel);
            this.Controls.Add(layout);
        }

        private void LoadSettings()
        {
            decimal riskFreeRate = SettingsService.GetDecimalSetting("RiskFreeRate", 0.095m);
            string benchmark = SettingsService.GetSetting("BenchmarkTicker", "IMOEX");

            txtRiskFreeRate.Text = (riskFreeRate * 100).ToString("F2");
            txtBenchmarkTicker.Text = benchmark;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (!decimal.TryParse(txtRiskFreeRate.Text, out decimal percent))
            {
                MessageBox.Show("Введите корректное число для ставки.");
                return;
            }

            decimal riskFreeRate = percent / 100m;
            string benchmark = txtBenchmarkTicker.Text.Trim();
            if (string.IsNullOrEmpty(benchmark))
                benchmark = "IMOEX";

            SettingsService.SetDecimalSetting("RiskFreeRate", riskFreeRate);
            SettingsService.SetSetting("BenchmarkTicker", benchmark);

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Name = "SettingsForm";
            this.ResumeLayout(false);
        }
    }
}