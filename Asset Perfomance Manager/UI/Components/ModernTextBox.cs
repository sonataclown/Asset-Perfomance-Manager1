using System.Drawing;
using System.Windows.Forms;

namespace AssetPerformanceManager.UI.Components
{
    public class ModernTextBox : TextBox
    {
        public ModernTextBox()
        {
            this.BorderStyle = BorderStyle.None;
            this.Font = new Font("Segoe UI", 11f);
            this.BackColor = Color.FromArgb(240, 240, 240);
            this.ForeColor = Color.Black;
            this.Size = new Size(200, 30);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            // Рисуем нижнюю границу
            using (Pen pen = new Pen(Color.FromArgb(0, 120, 215), 2f))
            {
                e.Graphics.DrawLine(pen, 0, this.Height - 2, this.Width, this.Height - 2);
            }
        }
    }
}