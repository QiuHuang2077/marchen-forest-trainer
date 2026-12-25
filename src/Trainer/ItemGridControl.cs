using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MarchenTrainer
{
    internal class ItemGridEntry
    {
        public ItemInfo Item;
        public string Label;
    }

    /// <summary>
    /// 单个自绘、双缓冲的道具网格。使用自己的滚动偏移，不依赖 ScrollableControl 的原生滚动位块拷贝，避免滚动残影。
    /// </summary>
    internal class ItemGridControl : Control
    {
        readonly List<ItemGridEntry> entries = new List<ItemGridEntry>();
        readonly VScrollBar vbar = new VScrollBar();
        int columns = 4;
        readonly int buttonHeight = 34;
        readonly int gap = 6;
        readonly int pad = 10;
        int hoverIndex = -1;
        int scrollY;
        int contentHeight;

        public event Action<ItemInfo> ItemActivated;
        public event Action<ItemInfo> HoverChanged;

        public ItemGridControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = false;

            vbar.Dock = DockStyle.Right;
            vbar.Width = SystemInformation.VerticalScrollBarWidth;
            vbar.Visible = false;
            vbar.TabStop = false;
            vbar.ValueChanged += delegate
            {
                scrollY = vbar.Value;
                Invalidate();
                Update();
            };
            Controls.Add(vbar);
        }

        public int Count { get { return entries.Count; } }

        public void SetEntries(List<ItemGridEntry> list, int cols)
        {
            entries.Clear();
            if (list != null) entries.AddRange(list);
            columns = Math.Max(1, cols);
            hoverIndex = -1;
            scrollY = 0;
            vbar.Value = 0;
            UpdateScrollSize();
            Invalidate();
            Update();
        }

        int ContentWidth
        {
            get { return Math.Max(100, ClientSize.Width - (vbar.Visible ? vbar.Width : 0)); }
        }

        int GetButtonWidth()
        {
            int usable = Math.Max(120, ContentWidth - pad * 2);
            return Math.Max(80, (usable - gap * (columns - 1)) / columns);
        }

        Rectangle GetLogicalRect(int index)
        {
            int bw = GetButtonWidth();
            int col = index % columns;
            int row = index / columns;
            return new Rectangle(pad + col * (bw + gap), pad + row * (buttonHeight + gap), bw, buttonHeight);
        }

        void UpdateScrollSize()
        {
            int rows = (entries.Count + columns - 1) / columns;
            contentHeight = pad * 2 + rows * buttonHeight + Math.Max(0, rows - 1) * gap;
            int viewH = Math.Max(1, ClientSize.Height);
            bool need = contentHeight > viewH;
            if (vbar.Visible != need)
            {
                vbar.Visible = need;
                PerformLayout();
            }
            int maxValue = Math.Max(0, contentHeight - viewH);
            vbar.Minimum = 0;
            vbar.Maximum = Math.Max(0, contentHeight - 1);
            vbar.LargeChange = Math.Max(1, viewH);
            vbar.SmallChange = buttonHeight + gap;
            if (scrollY > maxValue) scrollY = maxValue;
            if (scrollY < 0) scrollY = 0;
            if (vbar.Value != scrollY) vbar.Value = scrollY;
        }

        void SetScroll(int value)
        {
            int maxValue = Math.Max(0, contentHeight - Math.Max(1, ClientSize.Height));
            if (value < 0) value = 0;
            if (value > maxValue) value = maxValue;
            if (value == scrollY) return;
            scrollY = value;
            if (vbar.Value != value) vbar.Value = value;
            Invalidate();
            Update();
        }

        int HitTest(Point clientPoint)
        {
            Point p = new Point(clientPoint.X, clientPoint.Y + scrollY);
            for (int i = 0; i < entries.Count; i++)
                if (GetLogicalRect(i).Contains(p)) return i;
            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Theme.FillRounded(g, new Rectangle(0, 0, Width - 1, Height - 2), 14, Theme.CardShadow);
            Theme.FillRounded(g, new Rectangle(0, 0, Width - 1, Height - 3), 14, Theme.CardFill);
            Theme.DrawRounded(g, new Rectangle(0, 0, Width - 1, Height - 3), 14, Theme.CardBorder, 1f);
            g.SetClip(new Rectangle(0, 0, ContentWidth, ClientSize.Height));
            if (entries.Count == 0)
            {
                Rectangle er = new Rectangle(pad + 4, pad + 8, Math.Max(100, ContentWidth - pad * 2 - 16), 30);
                TextRenderer.DrawText(g, L.Get("item.empty"), Font, er, Theme.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                return;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                Rectangle r = GetLogicalRect(i);
                Rectangle dr = new Rectangle(r.X, r.Y - scrollY, r.Width, r.Height);
                if (dr.Bottom < -4 || dr.Top > ClientSize.Height + 4) continue;
                bool hot = i == hoverIndex;
                using (GraphicsPath path = RoundedRect(dr, 8))
                using (SolidBrush fill = new SolidBrush(hot ? Theme.ItemHover : Theme.ItemFill))
                using (Pen border = new Pen(hot ? Theme.Accent : Theme.ItemBorder, hot ? 1.6f : 1f))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(border, path);
                }
                Rectangle tr = new Rectangle(dr.X + 9, dr.Y, dr.Width - 16, dr.Height);
                TextRenderer.DrawText(g, entries[i].Label, Font, tr, Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitTest(e.Location);
            if (hit != hoverIndex)
            {
                hoverIndex = hit;
                Invalidate();
                Action<ItemInfo> h = HoverChanged;
                if (h != null) h(hit >= 0 ? entries[hit].Item : null);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverIndex != -1)
            {
                hoverIndex = -1;
                Invalidate();
                Action<ItemInfo> h = HoverChanged;
                if (h != null) h(null);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int hit = HitTest(e.Location);
            if (hit >= 0)
            {
                Action<ItemInfo> a = ItemActivated;
                if (a != null) a(entries[hit].Item);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!vbar.Visible) return;
            int direction = e.Delta > 0 ? -1 : 1;
            SetScroll(scrollY + direction * (buttonHeight + gap) * 2);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateScrollSize();
            Invalidate();
            Update();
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
