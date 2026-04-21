using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AssetPerformanceManager.UI.Components
{
    public class StyledButton : Button
    {
        private Color originalColor;
        private Color hoverColor;

        public StyledButton(string text, Color backColor)
        {
            this.Text = text;
            this.originalColor = backColor;
            this.hoverColor = ControlPaint.Light(backColor, 0.2f);

            this.FlatStyle = FlatStyle.Flat;
            this.BackColor = backColor;
            this.ForeColor = Color.White;
            this.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            this.Size = new Size(210, 45);
            this.TextAlign = ContentAlignment.MiddleLeft;
            this.Padding = new Padding(15, 0, 0, 0);
            this.Cursor = Cursors.Hand;
            this.FlatAppearance.BorderSize = 0;

            this.MouseEnter += (s, e) => this.BackColor = hoverColor;
            this.MouseLeave += (s, e) => { if (!this.Focused) this.BackColor = originalColor; };
            this.GotFocus += (s, e) => this.BackColor = hoverColor;
            this.LostFocus += (s, e) => this.BackColor = originalColor;
        }

        // Закругление углов (опционально)
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            GraphicsPath path = new GraphicsPath();
            int radius = 10;
            path.AddArc(0, 0, radius, radius, 180, 90);
            path.AddArc(this.Width - radius, 0, radius, radius, 270, 90);
            path.AddArc(this.Width - radius, this.Height - radius, radius, radius, 0, 90);
            path.AddArc(0, this.Height - radius, radius, radius, 90, 90);
            this.Region = new Region(path);
        }
    }
}