using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MarchenTrainer
{
    internal enum ThemeButtonKind { Primary, Secondary, Ghost, WindowCtl }

    /// <summary>统一主题卡片（替代系统 GroupBox）。</summary>
    internal class ThemedCard : Panel
    {
        public ThemedCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = Theme.BodyFont;
            ForeColor = Theme.Text;
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Rectangle shadow = new Rectangle(0, 2, Width - 1, Height - 3);
            Rectangle card = new Rectangle(0, 1, Width - 1, Height - 3);
            Theme.FillRounded(g, shadow, 14, Theme.CardShadow);
            Theme.FillRounded(g, card, 14, Theme.CardFill);
            Theme.DrawRounded(g, card, 14, Theme.CardBorder, 1f);
            Theme.FillRounded(g, new Rectangle(14, 10, 3, 15), 2, Theme.AccentBar);
            Rectangle tr = new Rectangle(24, 6, Math.Max(20, Width - 40), 23);
            TextRenderer.DrawText(g, Text ?? "", Theme.GroupFont, tr, Theme.GroupTitle,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    internal class ThemedTopPanel : Panel
    {
        public ThemedTopPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            using (SolidBrush b = new SolidBrush(Theme.TopBar)) g.FillRectangle(b, ClientRectangle);
            using (Pen p = new Pen(Theme.TopBarLine, 1f)) g.DrawLine(p, 0, Height - 1, Width, Height - 1);
        }
    }

    internal class RoundedPanel : Control
    {
        public Color FillColor = Theme.TabTrack;
        public Color BorderColor = Color.Transparent;
        public int Radius = 10;
        public RoundedPanel()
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
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (FillColor.A > 0) Theme.FillRounded(g, r, Radius, FillColor);
            if (BorderColor.A > 0) Theme.DrawRounded(g, r, Radius, BorderColor, 1f);
        }
    }

    internal class ThemedFootnote : Control
    {
        public ThemedFootnote()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = false;
            Font = Theme.SmallFont;
            ForeColor = Theme.FootnoteText;
            AutoFit();
        }

        public void AutoFit()
        {
            Size ts = TextRenderer.MeasureText(Text ?? "", Font);
            Size = new Size(ts.Width + 28, 25);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            AutoFit();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 2);
            Theme.FillRounded(g, r, 8, Theme.FootnoteFill);
            Theme.DrawRounded(g, r, 8, Theme.FootnoteBorder, 1f);
            TextRenderer.DrawText(g, Text ?? "", Font, new Rectangle(12, 0, Width - 24, Height - 1), ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    internal class ThemedButton : Button
    {
        ThemeButtonKind kind = ThemeButtonKind.Secondary;
        bool hovered;
        bool pressed;

        public ThemeButtonKind Kind
        {
            get { return kind; }
            set { kind = value; Invalidate(); }
        }

        public ThemedButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            BackColor = Color.Transparent;
            ForeColor = Theme.ButtonSecondaryText;
            Font = Theme.ButtonFont;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); if (!Enabled) { hovered = false; pressed = false; } Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs mevent) { base.OnMouseDown(mevent); if (mevent.Button == MouseButtons.Left) { pressed = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs mevent) { base.OnMouseUp(mevent); pressed = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill, border, txt;
            float borderW = 1f;
            if (kind == ThemeButtonKind.Primary)
            {
                fill = !Enabled ? Theme.ButtonDisabledFill : (pressed ? Theme.ButtonPrimaryPressed : (hovered ? Theme.ButtonPrimaryHover : Theme.ButtonPrimaryFill));
                border = Color.FromArgb(0, 0, 0, 0);
                txt = !Enabled ? Theme.ButtonDisabledText : Theme.ButtonPrimaryText;
            }
            else if (kind == ThemeButtonKind.Ghost || kind == ThemeButtonKind.WindowCtl)
            {
                fill = pressed ? Color.FromArgb(70, 91, 120, 76) : (hovered ? Color.FromArgb(46, 91, 120, 76) : Color.FromArgb(0, 255, 255, 255));
                border = Color.FromArgb(0, 0, 0, 0);
                txt = kind == ThemeButtonKind.WindowCtl ? Theme.WindowCtl : Theme.ButtonSecondaryText;
            }
            else
            {
                fill = !Enabled ? Theme.ButtonDisabledFill : (pressed ? Theme.ButtonSecondaryHover : (hovered ? Theme.ButtonSecondaryHover : Theme.ButtonSecondaryFill));
                border = !Enabled ? Color.FromArgb(120, 188, 174, 150) : Theme.ButtonSecondaryBorder;
                txt = !Enabled ? Theme.ButtonDisabledText : Theme.ButtonSecondaryText;
            }
            if (fill.A > 0) Theme.FillRounded(g, r, 9, fill);
            if (border.A > 0) Theme.DrawRounded(g, r, 9, border, borderW);
            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                    TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            if (kind == ThemeButtonKind.WindowCtl)
            {
                flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
                TextRenderer.DrawText(g, Text ?? "", Theme.BodyFont, new Rectangle(0, -1, Width, Height), txt, flags);
                return;
            }
            Font f = (kind == ThemeButtonKind.Primary) ? Theme.ButtonBoldFont : Theme.ButtonFont;
            TextRenderer.DrawText(g, Text ?? "", f, new Rectangle(4, 0, Width - 8, Height), txt, flags);
        }
    }

    internal class ThemedCheckBox : CheckBox
    {
        bool hovered;

        public ThemedCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = Theme.Text;
            Font = Theme.BodyFont;
            AutoSize = true;
            Cursor = Cursors.Hand;
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size ts = TextRenderer.MeasureText(Text ?? "", Font);
            return new Size(24 + ts.Width + 2, Math.Max(23, ts.Height + 4));
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            PerformLayout();
            Invalidate();
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }
        protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int bs = 16;
            Rectangle box = new Rectangle(1, (Height - bs) / 2, bs, bs);
            if (Checked)
            {
                Theme.FillRounded(g, box, 4, Theme.Accent);
                using (Pen pen = new Pen(Theme.ButtonPrimaryText, 2f))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    g.DrawLines(pen, new Point[] {
                        new Point(box.X + 4, box.Y + 8),
                        new Point(box.X + 7, box.Y + 11),
                        new Point(box.X + 12, box.Y + 5)
                    });
                }
            }
            else
            {
                Theme.FillRounded(g, box, 4, Color.FromArgb(245, Color.White));
                Theme.DrawRounded(g, box, 4, hovered ? Theme.Accent : Theme.InputBorder, hovered ? 1.6f : 1.4f);
            }
            Rectangle tr = new Rectangle(24, 0, Math.Max(10, Width - 25), Height);
            TextRenderer.DrawText(g, Text ?? "", Font, tr, Enabled ? ForeColor : Theme.MutedLight,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    /// <summary>统一风格的可编辑单行文本框。</summary>
    internal class ThemedTextBox : UserControl
    {
        readonly TextBox inner = new TextBox();
        bool focused;

        public new event EventHandler TextChanged;

        public ThemedTextBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            inner.BorderStyle = BorderStyle.None;
            inner.BackColor = Theme.InputFill;
            inner.ForeColor = Theme.Text;
            inner.Font = Theme.BodyFont;
            inner.TextChanged += delegate { EventHandler h = TextChanged; if (h != null) h(this, EventArgs.Empty); Invalidate(); };
            inner.GotFocus += delegate { focused = true; Invalidate(); };
            inner.LostFocus += delegate { focused = false; Invalidate(); };
            Controls.Add(inner);
            Size = new Size(132, 28);
        }

        public override string Text
        {
            get { return inner.Text; }
            set { inner.Text = value ?? ""; }
        }

        public TextBox Inner { get { return inner; } }

        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); inner.Enabled = Enabled; Invalidate(); }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            int h = inner.PreferredHeight;
            inner.SetBounds(9, Math.Max(1, (Height - h) / 2), Math.Max(10, Width - 18), h);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRounded(g, r, 8, Enabled ? Theme.InputFill : Theme.InputDisabledFill);
            Theme.DrawRounded(g, r, 8, focused ? Theme.InputBorderFocus : Theme.InputBorder, focused ? 1.6f : 1.2f);
        }
    }

    /// <summary>统一风格的数字输入框，外框、文字区与上下微调按钮均为自绘。</summary>
    internal class ThemedNumericBox : UserControl
    {
        readonly NumericUpDown inner = new NumericUpDown();
        readonly Panel holeCover = new Panel();
        bool focused;
        bool hoverSpinner;
        bool spinnerHidden;
        public event EventHandler ValueChanged;
        public new event EventHandler TextChanged;

        public ThemedNumericBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            inner.BorderStyle = BorderStyle.None;
            inner.BackColor = Theme.InputFill;
            inner.ForeColor = Theme.Text;
            inner.Font = Theme.BodyFont;
            inner.TextAlign = HorizontalAlignment.Left;
            inner.ValueChanged += delegate { EventHandler h = ValueChanged; if (h != null) h(this, EventArgs.Empty); Invalidate(); };
            inner.TextChanged += delegate { EventHandler h = TextChanged; if (h != null) h(this, EventArgs.Empty); Invalidate(); };
            inner.GotFocus += delegate { focused = true; Invalidate(); };
            inner.LostFocus += delegate { focused = false; Invalidate(); };
            Controls.Add(inner);
            holeCover.BackColor = Theme.InputFill;
            holeCover.TabStop = false;
            holeCover.Enabled = false;
            Controls.Add(holeCover);
            Size = new Size(90, 28);
            try { inner.CreateControl(); } catch { }
            HideNativeSpinner();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { inner.CreateControl(); } catch { }
            HideNativeSpinner();
            try { BeginInvoke(new Action(HideNativeSpinner)); } catch { }
        }

        void HideNativeSpinner()
        {
            if (!inner.IsHandleCreated) return;
            try
            {
                bool found = false;
                TextBox edit = null;
                foreach (Control c in inner.Controls)
                {
                    if (c is TextBox) { edit = (TextBox)c; continue; }
                    found = true;
                    if (c.Visible)
                    {
                        c.Visible = false;
                        c.Enabled = false;
                    }
                }
                if (found && !spinnerHidden)
                {
                    spinnerHidden = true;
                    inner.PerformLayout();
                    inner.Invalidate(true);
                }
                if (found && edit != null && inner.ClientSize.Width > 0 && inner.ClientSize.Height > 0)
                    edit.SetBounds(0, 0, inner.ClientSize.Width, inner.ClientSize.Height);
            }
            catch { }
        }

        public int DecimalPlaces { get { return inner.DecimalPlaces; } set { inner.DecimalPlaces = value; } }
        public decimal Increment { get { return inner.Increment; } set { inner.Increment = value; } }
        public decimal Minimum { get { return inner.Minimum; } set { inner.Minimum = value; } }
        public decimal Maximum { get { return inner.Maximum; } set { inner.Maximum = value; } }
        public decimal Value { get { return inner.Value; } set { inner.Value = value; } }
        public override string Text { get { return inner.Text; } set { inner.Text = value; } }
        public NumericUpDown Inner { get { return inner; } }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            inner.Enabled = Enabled;
            holeCover.BackColor = Enabled ? Theme.InputFill : Theme.InputDisabledFill;
            if (!Enabled) { hoverSpinner = false; }
            Invalidate();
        }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            int h = inner.PreferredHeight;
            inner.SetBounds(11, Math.Max(1, (Height - h) / 2), Math.Max(10, Width - 43), h);
            HideNativeSpinner();
            holeCover.SetBounds(inner.Right - 16, inner.Top, 16, inner.Height);
            holeCover.BringToFront();
            Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hit = Enabled && e.X >= Width - 29;
            if (hit != hoverSpinner) { hoverSpinner = hit; Invalidate(); }
        }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (hoverSpinner) { hoverSpinner = false; Invalidate(); } }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left) return;
            if (e.X >= Width - 29)
            {
                try
                {
                    if (e.Y < Height / 2) inner.UpButton(); else inner.DownButton();
                }
                catch { }
                Invalidate();
            }
            else
            {
                inner.Focus();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (!spinnerHidden) HideNativeSpinner();
            base.OnPaintBackground(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Theme.FillRounded(g, r, 8, Enabled ? Theme.InputFill : Theme.InputDisabledFill);
            Theme.DrawRounded(g, r, 8, focused ? Theme.InputBorderFocus : Theme.InputBorder, focused ? 1.6f : 1.2f);
            int sx = Width - 26;
            using (Pen p = new Pen(Theme.InputDivider, 1f)) g.DrawLine(p, sx, 5, sx, Height - 6);
            int cx = Width - 13, cy = Height / 2;
            Color arrow = Enabled ? (hoverSpinner ? Theme.Accent : Theme.Spinner) : Theme.MutedLight;
            using (SolidBrush b = new SolidBrush(arrow))
            {
                g.FillPolygon(b, new Point[] { new Point(cx - 4, cy - 2), new Point(cx + 4, cy - 2), new Point(cx, cy - 7) });
                g.FillPolygon(b, new Point[] { new Point(cx - 4, cy + 2), new Point(cx + 4, cy + 2), new Point(cx, cy + 7) });
            }
        }
    }
}
