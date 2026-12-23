using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MarchenTrainer
{
    /// <summary>
    /// 与 B 站按钮同尺寸同边框的普通图标按钮，没有彩虹旋转效果。
    /// </summary>
    internal class FlatIconButton : Control
    {
        Image icon;
        bool hovered;

        public FlatIconButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = false;
            Cursor = Cursors.Hand;
            Size = new Size(32, 32);
        }

        public Image IconImage
        {
            get { return icon; }
            set { icon = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovered = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle box = new Rectangle(1, 1, Width - 3, Height - 3);
            using (SolidBrush bg = new SolidBrush(hovered ? Color.FromArgb(86, 255, 255, 255) : Color.FromArgb(34, 255, 255, 255)))
                g.FillRectangle(bg, box);
            using (Pen pen = new Pen(hovered ? Color.FromArgb(125, 85, 115, 165) : Color.FromArgb(80, 90, 110), hovered ? 1.4f : 1f))
                g.DrawRectangle(pen, box);
            if (icon != null)
            {
                int s = Math.Min(22, Math.Min(Width, Height) - 8);
                int x = (Width - s) / 2;
                int y = (Height - s) / 2;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(icon, new Rectangle(x, y, s, s));
            }
        }
    }
}
