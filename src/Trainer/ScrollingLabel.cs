using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MarchenTrainer
{
    /// <summary>
    /// 右下角版本状态框：文字过长时自动横向滚动，不撑破窗口。
    /// </summary>
    internal class ScrollingLabel : Control
    {
        readonly Timer timer = new Timer();
        int offset;
        int pauseFrames;
        int textWidth;
        int gap = 28;
        bool needScroll;

        public ScrollingLabel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = false;
            Font = new Font("Microsoft YaHei UI", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
            ForeColor = Color.FromArgb(46, 62, 84);
            timer.Interval = 35;
            timer.Tick += delegate
            {
                if (!needScroll) { timer.Stop(); return; }
                if (pauseFrames > 0) { pauseFrames--; return; }
                offset++;
                int max = textWidth + gap;
                if (offset > max) { offset = 0; pauseFrames = 16; }
                Invalidate();
            };
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            offset = 0;
            pauseFrames = 20;
            UpdateMetrics();
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            UpdateMetrics();
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateMetrics();
            Invalidate();
        }

        void UpdateMetrics()
        {
            textWidth = TextRenderer.MeasureText(Text ?? "", Font, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Width;
            needScroll = textWidth > Math.Max(20, ClientSize.Width - 16);
            if (!needScroll)
            {
                timer.Stop();
                offset = 0;
            }
            else if (!DesignMode && !timer.Enabled)
            {
                timer.Start();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle box = new Rectangle(0, 1, Width - 1, Height - 3);
            using (GraphicsPath path = RoundedRect(box, 6))
            {
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(175, 255, 255, 255)))
                    g.FillPath(bg, path);
                using (Pen pen = new Pen(Color.FromArgb(105, 160, 182, 204), 1f))
                    g.DrawPath(pen, path);
                Region oldClip = g.Clip;
                g.SetClip(path);
                Rectangle textRect;
                if (!needScroll)
                {
                    textRect = new Rectangle(6, 0, Width - 12, Height);
                    TextRenderer.DrawText(g, Text ?? "", Font, textRect, ForeColor,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                }
                else
                {
                    int x = 8 - offset;
                    textRect = new Rectangle(x, 0, textWidth + 32, Height);
                    TextRenderer.DrawText(g, Text ?? "", Font, textRect, ForeColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                }
                g.Clip = oldClip;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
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
