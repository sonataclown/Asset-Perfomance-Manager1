using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using AssetPerformanceManager.Services;

namespace AssetPerformanceManager.UI.Controls
{
    public partial class DashboardControl : UserControl
    {
        private TableLayoutPanel mainLayout;
        private FlowLayoutPanel cardsPanel;
        private Chart mainChart;
        private ComboBox cmbPeriod;
        private Panel chartHeaderPanel;

        private Label lblTotalReturnValue;
        private Label lblSharpeValue;
        private Label lblSortinoValue;
        private Label lblAlphaValue;
        private Label lblBetaValue;
        private Label lblVaRValue;
        private Label lblNetReturnValue;

        private List<DateTime> fullDates = new List<DateTime>();
        private List<decimal> fullPortfolio = new List<decimal>();
        private List<decimal> fullBenchmark = new List<decimal>();

        public DashboardControl()
        {
            InitializeComponent();
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            SetupUI();
        }

        private void SetupUI()
        {
            mainLayout = new TableLayoutPanel();
            mainLayout.Dock = DockStyle.Fill;
            mainLayout.ColumnCount = 1;
            mainLayout.RowCount = 4;
            mainLayout.Padding = new Padding(15);
            mainLayout.BackColor = Color.White;

            mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // заголовок
            mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // карточки
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45)); // панель периода
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f)); // график

            // Заголовок
            Label title = new Label();
            title.Text = "Обзор эффективности портфеля";
            title.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(30, 30, 30);
            title.AutoSize = true;
            title.Margin = new Padding(0, 0, 0, 15);
            mainLayout.Controls.Add(title, 0, 0);

            // Карточки
            cardsPanel = new FlowLayoutPanel();
            cardsPanel.AutoSize = true;
            cardsPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            cardsPanel.WrapContents = true;
            cardsPanel.Margin = new Padding(0, 0, 0, 10);
            cardsPanel.BackColor = Color.Transparent;

            var card1 = CreateMetricCard("Доходность (годовая)", out lblTotalReturnValue, "0.0%", "За последние 12 мес.", Color.FromArgb(52, 168, 83));
            var card2 = CreateMetricCard("Коэф. Шарпа", out lblSharpeValue, "0.00", "Безриск. ставка", Color.FromArgb(66, 133, 244));
            var card3 = CreateMetricCard("Коэф. Сортино", out lblSortinoValue, "0.00", "Только негативная волатильность", Color.FromArgb(171, 71, 188));
            var card4 = CreateMetricCard("Альфа", out lblAlphaValue, "0.0%", "Относительно бенчмарка", Color.FromArgb(251, 188, 5));
            var card5 = CreateMetricCard("Бета", out lblBetaValue, "0.00", "Рыночный риск", Color.FromArgb(255, 109, 64));
            var card6 = CreateMetricCard("VaR (95%)", out lblVaRValue, "0.0%", "Дневной, исторический", Color.FromArgb(234, 67, 53));
            var card7 = CreateMetricCard("Чистая доходность", out lblNetReturnValue, "0.0%", "После налога 13%", Color.FromArgb(0, 150, 136));

            cardsPanel.Controls.Add(card1);
            cardsPanel.Controls.Add(card2);
            cardsPanel.Controls.Add(card3);
            cardsPanel.Controls.Add(card4);
            cardsPanel.Controls.Add(card5);
            cardsPanel.Controls.Add(card6);
            cardsPanel.Controls.Add(card7);

            mainLayout.Controls.Add(cardsPanel, 0, 1);

            // Панель выбора периода
            chartHeaderPanel = new Panel { Dock = DockStyle.Fill, Height = 45 };
            Label lblPeriod = new Label
            {
                Text = "Период:",
                Location = new Point(0, 12), // опустили чуть ниже
                AutoSize = true,
                Font = new Font("Segoe UI", 9f)
            };
            cmbPeriod = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(65, 10), // чуть правее и ниже
                Width = 120
            };
            cmbPeriod.Items.AddRange(new[] { "1 месяц", "3 месяца", "6 месяцев", "1 год", "Всё время" });
            cmbPeriod.SelectedIndex = 3;
            cmbPeriod.SelectedIndexChanged += (s, e) => ApplyPeriodFilter();

            chartHeaderPanel.Controls.Add(lblPeriod);
            chartHeaderPanel.Controls.Add(cmbPeriod);
            mainLayout.Controls.Add(chartHeaderPanel, 0, 2);

            // График
            mainChart = new Chart();
            mainChart.Dock = DockStyle.Fill;
            mainChart.BackColor = Color.FromArgb(250, 250, 250);
            mainChart.Margin = new Padding(0, 0, 0, 0);

            ChartArea chartArea = new ChartArea();
            chartArea.BackColor = Color.FromArgb(250, 250, 250);
            chartArea.AxisX.LabelStyle.Format = "dd.MM";
            chartArea.AxisX.MajorGrid.LineColor = Color.LightGray;
            chartArea.AxisY.MajorGrid.LineColor = Color.LightGray;
            chartArea.AxisY.LabelStyle.Format = "N0";
            mainChart.ChartAreas.Add(chartArea);

            Legend legend = new Legend();
            legend.Docking = Docking.Top;
            legend.BackColor = Color.Transparent;
            mainChart.Legends.Add(legend);

            mainLayout.Controls.Add(mainChart, 0, 3);
            this.Controls.Add(mainLayout);
        }

        private Panel CreateMetricCard(string title, out Label valueLabel, string initialValue, string description, Color accentColor)
        {
            Panel card = new Panel();
            card.Size = new Size(260, 110);
            card.Margin = new Padding(8);
            card.BackColor = Color.White;
            card.BorderStyle = BorderStyle.None;

            card.Paint += (s, e) =>
            {
                ControlPaint.DrawBorder(e.Graphics, card.ClientRectangle,
                    Color.LightGray, 1, ButtonBorderStyle.Solid,
                    Color.LightGray, 1, ButtonBorderStyle.Solid,
                    Color.LightGray, 1, ButtonBorderStyle.Solid,
                    Color.LightGray, 1, ButtonBorderStyle.Solid);
            };

            Panel accentBar = new Panel();
            accentBar.BackColor = accentColor;
            accentBar.Width = 5;
            accentBar.Dock = DockStyle.Left;
            card.Controls.Add(accentBar);

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Segoe UI", 9f);
            lblTitle.ForeColor = Color.Gray;
            lblTitle.Location = new Point(15, 10);
            lblTitle.AutoSize = true;
            card.Controls.Add(lblTitle);

            Label lblValue = new Label();
            lblValue.Text = initialValue;
            lblValue.Font = new Font("Segoe UI", 18f, FontStyle.Bold);
            lblValue.ForeColor = Color.FromArgb(30, 30, 30);
            lblValue.Location = new Point(15, 35);
            lblValue.AutoSize = true;
            card.Controls.Add(lblValue);

            Label lblDesc = new Label();
            lblDesc.Text = description;
            lblDesc.Font = new Font("Segoe UI", 8f);
            lblDesc.ForeColor = Color.DarkGray;
            lblDesc.Location = new Point(15, 75);
            lblDesc.AutoSize = true;
            card.Controls.Add(lblDesc);

            valueLabel = lblValue;
            return card;
        }

        public void UpdateMetrics(PortfolioMetrics metrics)
        {
            if (metrics == null) return;

            try
            {
                if (lblTotalReturnValue != null)
                    lblTotalReturnValue.Text = metrics.TotalReturn.ToString("P2");
                if (lblSharpeValue != null)
                    lblSharpeValue.Text = metrics.SharpeRatio.ToString("F2");
                if (lblSortinoValue != null)
                    lblSortinoValue.Text = metrics.SortinoRatio.ToString("F2");
                if (lblAlphaValue != null)
                    lblAlphaValue.Text = metrics.Alpha.ToString("+0.00%;-0.00%");
                if (lblBetaValue != null)
                    lblBetaValue.Text = metrics.Beta.ToString("F2");
                if (lblVaRValue != null)
                    lblVaRValue.Text = metrics.VaR.ToString("P2");
                if (lblNetReturnValue != null)
                {
                    decimal netReturn = metrics.TotalReturn * 0.87m; // 13% налог
                    lblNetReturnValue.Text = netReturn.ToString("P2");
                }
            }
            catch { /* игнорируем ошибки обновления UI */ }
        }

        public void UpdateChart(List<DateTime> dates, List<decimal> portfolioValues, List<decimal> benchmarkValues)
        {
            if (dates == null) dates = new List<DateTime>();
            if (portfolioValues == null) portfolioValues = new List<decimal>();
            if (benchmarkValues == null) benchmarkValues = new List<decimal>();

            fullDates = dates.ToList();
            fullPortfolio = portfolioValues.ToList();
            fullBenchmark = benchmarkValues.ToList();

            // Если данные пусты, добавим заглушку
            if (fullDates.Count == 0)
            {
                fullDates = new List<DateTime> { DateTime.Today.AddDays(-30), DateTime.Today };
                fullPortfolio = new List<decimal> { 100000m, 115000m };
                fullBenchmark = new List<decimal> { 3000m, 3200m };
            }

            ApplyPeriodFilter();
        }

        private void ApplyPeriodFilter()
        {
            try
            {
                // Проверки на пустоту
                if (fullDates == null || fullPortfolio == null || fullBenchmark == null) return;
                if (fullDates.Count == 0) return;

                // Выравниваем длины
                int minCount = Math.Min(fullDates.Count, Math.Min(fullPortfolio.Count, fullBenchmark.Count));
                if (minCount == 0) return;

                var dates = fullDates.Take(minCount).ToList();
                var port = fullPortfolio.Take(minCount).ToList();
                var bench = fullBenchmark.Take(minCount).ToList();

                DateTime minDate = dates.Min();
                DateTime maxDate = dates.Max();
                int months = 12;

                if (cmbPeriod != null && cmbPeriod.SelectedItem != null)
                {
                    switch (cmbPeriod.SelectedItem.ToString())
                    {
                        case "1 месяц": months = 1; break;
                        case "3 месяца": months = 3; break;
                        case "6 месяцев": months = 6; break;
                        case "1 год": months = 12; break;
                        case "Всё время": months = 0; break;
                    }
                }

                DateTime startDate = months == 0 ? minDate : maxDate.AddMonths(-months);
                if (startDate < minDate) startDate = minDate;

                var filteredDates = new List<DateTime>();
                var filteredPort = new List<decimal>();
                var filteredBench = new List<decimal>();

                for (int i = 0; i < minCount; i++)
                {
                    if (dates[i] >= startDate)
                    {
                        filteredDates.Add(dates[i]);
                        filteredPort.Add(port[i]);
                        filteredBench.Add(bench[i]);
                    }
                }

                if (filteredDates.Count == 0)
                {
                    // Берём последние 30 точек
                    int take = Math.Min(30, minCount);
                    filteredDates = dates.Skip(minCount - take).ToList();
                    filteredPort = port.Skip(minCount - take).ToList();
                    filteredBench = bench.Skip(minCount - take).ToList();
                }

                // Очищаем и строим график
                mainChart.Series.Clear();

                Series portfolioSeries = new Series("Портфель")
                {
                    ChartType = SeriesChartType.Spline,
                    BorderWidth = 3,
                    Color = Color.FromArgb(66, 133, 244),
                    ShadowOffset = 2
                };

                string benchmarkTicker = "IMOEX";
                try { benchmarkTicker = SettingsService.GetSetting("BenchmarkTicker", "IMOEX"); } catch { }
                Series benchmarkSeries = new Series(benchmarkTicker)
                {
                    ChartType = SeriesChartType.Spline,
                    BorderWidth = 2,
                    Color = Color.FromArgb(234, 67, 53),
                    BorderDashStyle = ChartDashStyle.Dash
                };

                decimal portBase = filteredPort.FirstOrDefault();
                decimal benchBase = filteredBench.FirstOrDefault();

                for (int i = 0; i < filteredDates.Count; i++)
                {
                    double portPoint = portBase != 0 ? (double)(filteredPort[i] / portBase * 100) : 0;
                    double benchPoint = benchBase != 0 ? (double)(filteredBench[i] / benchBase * 100) : 0;
                    portfolioSeries.Points.AddXY(filteredDates[i], portPoint);
                    benchmarkSeries.Points.AddXY(filteredDates[i], benchPoint);
                }

                mainChart.Series.Add(portfolioSeries);
                mainChart.Series.Add(benchmarkSeries);

                mainChart.ChartAreas[0].AxisY.Title = "Рост (%)";
                mainChart.ChartAreas[0].AxisX.LabelStyle.Format = "dd.MM.yy";
                mainChart.ChartAreas[0].AxisX.IntervalType = DateTimeIntervalType.Months;
                mainChart.ChartAreas[0].AxisX.Interval = 1;
            }
            catch (Exception ex)
            {
                // В случае любой ошибки показываем пустой график с заглушкой
                mainChart.Series.Clear();
                Series errorSeries = new Series("Нет данных")
                {
                    ChartType = SeriesChartType.Spline
                };
                errorSeries.Points.AddXY(DateTime.Today.AddDays(-1), 0);
                errorSeries.Points.AddXY(DateTime.Today, 0);
                mainChart.Series.Add(errorSeries);
                System.Diagnostics.Debug.WriteLine("Ошибка построения графика: " + ex.Message);
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.Name = "DashboardControl";
            this.Size = new Size(950, 650);
            this.ResumeLayout(false);
        }
    }
}