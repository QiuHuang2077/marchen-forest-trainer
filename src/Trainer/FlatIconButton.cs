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
            Rectangle box = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRounded(g, box, 8, hovered ? Theme.IconFillHover : Theme.IconFill);
            Theme.DrawRounded(g, box, 8, hovered ? Theme.Accent : Theme.IconBorder, hovered ? 1.5f : 1.1f);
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
