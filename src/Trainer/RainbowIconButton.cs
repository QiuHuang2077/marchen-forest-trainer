using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MarchenTrainer
{
    /// <summary>
    /// 标题栏右侧的小图标按钮，鼠标悬停时显示旋转彩虹描边。
    /// </summary>
    internal class RainbowIconButton : Control
    {
        readonly Timer timer = new Timer();
        Image icon;
        float angle = 0f;
        bool hovering;

        public RainbowIconButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = false;
            Cursor = Cursors.Hand;
            Size = new Size(32, 32);
            timer.Interval = 50;
            timer.Tick += delegate
            {
                angle = (angle + 2.5f) % 360f;
                Invalidate();
            };
        }

        public Image IconImage
        {
            get { return icon; }
            set { icon = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hovering = true;
            timer.Start();
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovering = false;
            timer.Stop();
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled) { hovering = false; timer.Stop(); }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle box = new Rectangle(1, 1, Width - 3, Height - 3);
            using (SolidBrush bg = new SolidBrush(hovering ? Color.FromArgb(76, 255, 255, 255) : Color.FromArgb(34, 255, 255, 255)))
                g.FillRectangle(bg, box);
            if (hovering)
            {
                Point[] pts = new Point[]
                {
                    new Point(box.Left, box.Top),
                    new Point(box.Right - 1, box.Top),
                    new Point(box.Right - 1, box.Bottom - 1),
                    new Point(box.Left, box.Bottom - 1),
                    new Point(box.Left, box.Top)
                };
                int seg = 0;
                for (int side = 0; side < 4; side++)
                {
                    for (int half = 0; half < 2; half++)
                    {
                        float t0 = half * 0.5f, t1 = (half + 1) * 0.5f;
                        Point a = LerpPoint(pts[side], pts[side + 1], t0);
                        Point b = LerpPoint(pts[side], pts[side + 1], t1);
                        Color c = HsvToColor((angle * 2f + seg * 45f) % 360f, 1f, 1f);
                        using (Pen pen = new Pen(c, 2.2f))
                            g.DrawLine(pen, a, b);
                        seg++;
                    }
                }
            }
            else
            {
                using (Pen pen = new Pen(Color.FromArgb(80, 90, 110), 1f))
                    g.DrawRectangle(pen, box);
            }
            if (icon != null)
            {
                int s = Math.Min(22, Math.Min(Width, Height) - 8);
                int x = (Width - s) / 2;
                int y = (Height - s) / 2;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(icon, new Rectangle(x, y, s, s));
            }
        }

        static Point LerpPoint(Point a, Point b, float t)
        {
            return new Point((int)Math.Round(a.X + (b.X - a.X) * t), (int)Math.Round(a.Y + (b.Y - a.Y) * t));
        }

        static Color HsvToColor(float h, float s, float v)
        {
            h = ((h % 360f) + 360f) % 360f;
            float c = v * s;
            float x = c * (1f - Math.Abs((h / 60f) % 2f - 1f));
            float m = v - c;
            float r = 0, g = 0, b = 0;
            if (h < 60f) { r = c; g = x; }
            else if (h < 120f) { r = x; g = c; }
            else if (h < 180f) { g = c; b = x; }
            else if (h < 240f) { g = x; b = c; }
            else if (h < 300f) { r = x; b = c; }
            else { r = c; b = x; }
            return Color.FromArgb(255, (int)((r + m) * 255), (int)((g + m) * 255), (int)((b + m) * 255));
        }
    }
}
