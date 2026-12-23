using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MarchenTrainer
{
    /// <summary>
    /// 与主窗口风格统一的提示框：16:9 背景、无遮罩、左上角图标、无标题栏，仅右上角关闭叉。
    /// </summary>
    internal class AppDialog : Form
    {
        AppDialog(string message, Image background, Image iconImage, Icon windowIcon, bool topMost)
        {
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            Text = "";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(480, 270);
            MinimumSize = new Size(480, 270);
            MaximumSize = new Size(480, 270);
            BackColor = Color.FromArgb(230, 242, 246);
            KeyPreview = true;
            if (background != null)
            {
                BackgroundImage = background;
                BackgroundImageLayout = ImageLayout.Stretch;
            }
            if (windowIcon != null) Icon = windowIcon;
            if (topMost) TopMost = true;

            DialogMessage messageBox = new DialogMessage();
            messageBox.Text = message ?? "";
            messageBox.Location = new Point(24, 62);
            messageBox.Size = new Size(432, 154);
            int fontSize = 20;
            Font msgFont = new Font("Microsoft YaHei UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
            while (fontSize > 12)
            {
                Size measured = TextRenderer.MeasureText(messageBox.Text, msgFont, new Size(432, 2000),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                if (measured.Height <= 150) break;
                fontSize--;
                msgFont.Dispose();
                msgFont = new Font("Microsoft YaHei UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
            }
            messageBox.Font = msgFont;
            messageBox.MouseDown += DragWindow;
            Controls.Add(messageBox);

            DialogCloseButton close = new DialogCloseButton();
            close.Location = new Point(438, 10);
            close.Size = new Size(30, 30);
            close.Click += delegate { this.Close(); };
            Controls.Add(close);
            close.BringToFront();

            MouseDown += DragWindow;
            KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) this.Close(); };
            Resize += delegate { UpdateRoundedRegion(); };
            Paint += delegate(object sender, PaintEventArgs e)
            {
                using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), 12))
                using (Pen pen = new Pen(Color.FromArgb(150, 112, 138, 168), 1.4f))
                    e.Graphics.DrawPath(pen, path);
            };
            UpdateRoundedRegion();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        void UpdateRoundedRegion()
        {
            try
            {
                using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, Width, Height), 12))
                    Region = new Region(path);
            }
            catch { }
        }

        void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Native.BeginDrag(this.Handle);
        }

        public static void Show(IWin32Window owner, string message, Image background, Image iconImage)
        {
            Form f = owner as Form;
            AppDialog d = new AppDialog(message, background, iconImage, f == null ? null : f.Icon, f != null && f.TopMost);
            d.ShowDialog(owner);
        }

        internal static GraphicsPath RoundedRect(Rectangle r, int radius)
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

        class DialogMessage : Control
        {
            public DialogMessage()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                         ControlStyles.SupportsTransparentBackColor, true);
                BackColor = Color.Transparent;
                TabStop = false;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                Rectangle r = ClientRectangle;
                TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
                Color halo = Color.FromArgb(225, 255, 255, 255);
                TextRenderer.DrawText(g, Text, Font, new Rectangle(r.X - 1, r.Y, r.Width, r.Height), halo, flags);
                TextRenderer.DrawText(g, Text, Font, new Rectangle(r.X + 1, r.Y, r.Width, r.Height), halo, flags);
                TextRenderer.DrawText(g, Text, Font, new Rectangle(r.X, r.Y - 1, r.Width, r.Height), halo, flags);
                TextRenderer.DrawText(g, Text, Font, new Rectangle(r.X, r.Y + 1, r.Width, r.Height), halo, flags);
                TextRenderer.DrawText(g, Text, Font, r, Color.FromArgb(28, 40, 60), flags);
            }
        }

        class DialogCloseButton : Control
        {
            bool hovered;

            public DialogCloseButton()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                         ControlStyles.SupportsTransparentBackColor, true);
                BackColor = Color.Transparent;
                TabStop = false;
                Cursor = Cursors.Hand;
                MouseEnter += delegate { hovered = true; Invalidate(); };
                MouseLeave += delegate { hovered = false; Invalidate(); };
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(2, 2, Width - 5, Height - 5);
                using (GraphicsPath p = RoundedRect(r, 7))
                {
                    using (SolidBrush b = new SolidBrush(hovered ? Color.FromArgb(235, 255, 255, 255) : Color.FromArgb(120, 255, 255, 255)))
                        g.FillPath(b, p);
                    using (Pen pen = new Pen(Color.FromArgb(hovered ? 180 : 105, 82, 104, 134), 1f))
                        g.DrawPath(pen, p);
                }
                float cx = Width / 2f, cy = Height / 2f, d = 5f;
                using (Pen x = new Pen(hovered ? Color.FromArgb(190, 45, 70, 105) : Color.FromArgb(230, 42, 58, 82), 1.8f))
                {
                    x.StartCap = LineCap.Round;
                    x.EndCap = LineCap.Round;
                    g.DrawLine(x, cx - d, cy - d, cx + d, cy + d);
                    g.DrawLine(x, cx + d, cy - d, cx - d, cy + d);
                }
            }
        }
    }
}
