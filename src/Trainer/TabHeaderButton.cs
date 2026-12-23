using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MarchenTrainer
{
    /// <summary>
    /// 自绘轻量标签按钮：无系统白色条、无 hover 热跟踪闪烁。
    /// </summary>
    internal class TabHeaderButton : Control
    {
        bool selected;
        bool hovered;

        public TabHeaderButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = false;
            Cursor = Cursors.Hand;
            Size = new Size(92, 28);
        }

        public bool Selected
        {
            get { return selected; }
            set { if (selected != value) { selected = value; Invalidate(); } }
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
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
            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = RoundedRect(r, 7))
            {
                Color fill = selected
                    ? Color.FromArgb(236, 255, 255, 255)
                    : (hovered ? Color.FromArgb(175, 246, 251, 253) : Color.FromArgb(128, 244, 249, 252));
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
                Color border = selected ? Color.FromArgb(120, 130, 165, 215) : Color.FromArgb(105, 155, 178, 200);
                using (Pen p = new Pen(border, selected ? 1.5f : 1f)) g.DrawPath(p, path);
            }
            TextRenderer.DrawText(g, Text, Font, r, selected ? Color.FromArgb(28, 38, 58) : Color.FromArgb(54, 68, 88),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}
