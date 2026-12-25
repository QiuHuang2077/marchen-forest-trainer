using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace MarchenTrainer
{
    /// <summary>
    /// 森语暖光主题：统一字体、配色、圆角与控件材质。
    /// </summary>
    internal static class Theme
    {
        // 文字
        public static readonly Color Text = Color.FromArgb(72, 60, 45);
        public static readonly Color Muted = Color.FromArgb(132, 112, 86);
        public static readonly Color MutedLight = Color.FromArgb(154, 136, 108);
        public static readonly Color GroupTitle = Color.FromArgb(72, 91, 58);
        public static readonly Color Error = Color.FromArgb(168, 68, 48);
        public static readonly Color TitleText = Color.FromArgb(65, 83, 55);
        public static readonly Color WindowCtl = Color.FromArgb(102, 86, 60);

        // 强调色
        public static readonly Color Accent = Color.FromArgb(91, 120, 76);
        public static readonly Color AccentHover = Color.FromArgb(105, 136, 86);
        public static readonly Color AccentPressed = Color.FromArgb(76, 102, 63);
        public static readonly Color AccentBar = Color.FromArgb(178, 134, 68);
        public static readonly Color AccentSoft = Color.FromArgb(48, 91, 120, 76);

        // 卡片与表面
        public static readonly Color CardFill = Color.FromArgb(232, 255, 248, 232);
        public static readonly Color CardBorder = Color.FromArgb(178, 255, 252, 241);
        public static readonly Color CardOuterBorder = Color.FromArgb(120, 218, 198, 164);
        public static readonly Color CardShadow = Color.FromArgb(34, 92, 68, 32);
        public static readonly Color CardShadowSoft = Color.FromArgb(18, 92, 68, 32);

        // 输入与按钮
        public static readonly Color InputFill = Color.FromArgb(255, 252, 242);
        public static readonly Color InputDisabledFill = Color.FromArgb(242, 235, 220);
        public static readonly Color InputBorder = Color.FromArgb(192, 169, 128);
        public static readonly Color InputBorderFocus = Color.FromArgb(91, 120, 76);
        public static readonly Color InputDivider = Color.FromArgb(222, 207, 177);
        public static readonly Color Spinner = Color.FromArgb(128, 108, 74);

        public static readonly Color ButtonPrimaryFill = Accent;
        public static readonly Color ButtonPrimaryHover = AccentHover;
        public static readonly Color ButtonPrimaryPressed = AccentPressed;
        public static readonly Color ButtonPrimaryText = Color.FromArgb(255, 251, 238);
        public static readonly Color ButtonSecondaryFill = Color.FromArgb(255, 249, 233);
        public static readonly Color ButtonSecondaryHover = Color.FromArgb(255, 243, 216);
        public static readonly Color ButtonSecondaryBorder = Color.FromArgb(188, 164, 124);
        public static readonly Color ButtonSecondaryText = Color.FromArgb(84, 104, 62);
        public static readonly Color ButtonDisabledFill = Color.FromArgb(226, 218, 202);
        public static readonly Color ButtonDisabledText = Color.FromArgb(158, 146, 126);

        // 顶部与状态
        public static readonly Color TopBar = Color.FromArgb(206, 252, 243, 225);
        public static readonly Color TopBarLine = Color.FromArgb(62, 186, 160, 120);
        public static readonly Color TabTrack = Color.FromArgb(132, 255, 250, 237);
        public static readonly Color TabInactive = Color.FromArgb(124, 108, 82);
        public static readonly Color TabHover = Color.FromArgb(64, 255, 252, 240);
        public static readonly Color TabActiveText = Color.FromArgb(255, 251, 236);

        public static readonly Color StatusOffline = Color.FromArgb(154, 86, 34);
        public static readonly Color StatusOnline = Color.FromArgb(80, 128, 64);
        public static readonly Color StatusConnecting = Color.FromArgb(118, 106, 74);

        public static readonly Color IconFill = Color.FromArgb(228, 255, 250, 235);
        public static readonly Color IconFillHover = Color.FromArgb(248, 255, 245, 218);
        public static readonly Color IconBorder = Color.FromArgb(205, 181, 142);

        public static readonly Color VersionFill = Color.FromArgb(230, 255, 250, 236);
        public static readonly Color VersionBorder = Color.FromArgb(225, 207, 172);
        public static readonly Color VersionText = Color.FromArgb(105, 88, 62);

        public static readonly Color FootnoteFill = Color.FromArgb(205, 255, 248, 229);
        public static readonly Color FootnoteBorder = Color.FromArgb(230, 232, 212, 175);
        public static readonly Color FootnoteText = Color.FromArgb(112, 92, 62);
        public static readonly Color HeaderStripFill = Color.FromArgb(248, 241, 226);

        public static readonly Color PageFallback = Color.FromArgb(250, 243, 226);
        public static readonly Color AttrPanelFill = Color.FromArgb(34, 92, 68, 32);
        public static readonly Color AttrPanelSolid = Color.FromArgb(245, 239, 222);
        public static readonly Color RowFill = Color.FromArgb(255, 252, 242);
        public static readonly Color RowHover = Color.FromArgb(255, 244, 216);
        public static readonly Color RowLine = Color.FromArgb(232, 216, 184);
        public static readonly Color HeaderFill = Color.FromArgb(244, 236, 216);
        public static readonly Color ItemFill = Color.FromArgb(255, 252, 242);
        public static readonly Color ItemHover = Color.FromArgb(255, 244, 216);
        public static readonly Color ItemBorder = Color.FromArgb(188, 164, 124);

        // 弹窗
        public static readonly Color DialogCard = Color.FromArgb(248, 255, 249, 234);
        public static readonly Color DialogBorder = Color.FromArgb(188, 164, 124);

        static Font Create(float pixel, FontStyle style = FontStyle.Regular)
        {
            try { return new Font("Microsoft YaHei UI", pixel, style, GraphicsUnit.Pixel); }
            catch { return new Font(SystemFonts.DefaultFont.FontFamily, pixel, style, GraphicsUnit.Pixel); }
        }

        public static readonly Font BodyFont = Create(14f);
        public static readonly Font SmallFont = Create(13f);
        public static readonly Font GroupFont = Create(14f, FontStyle.Bold);
        public static readonly Font TitleFont = Create(20f, FontStyle.Bold);
        public static readonly Font ButtonFont = Create(14f, FontStyle.Regular);
        public static readonly Font ButtonBoldFont = Create(14f, FontStyle.Bold);
        public static readonly Font TabFont = Create(15f, FontStyle.Regular);
        public static readonly Font TabBoldFont = Create(15f, FontStyle.Bold);

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (radius < 1) radius = 1;
            int d = radius * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRounded(Graphics g, Rectangle r, int radius, Color color)
        {
            using (GraphicsPath path = RoundedRect(r, radius))
            using (SolidBrush b = new SolidBrush(color)) g.FillPath(b, path);
        }

        public static void DrawRounded(Graphics g, Rectangle r, int radius, Color color, float width = 1f)
        {
            using (GraphicsPath path = RoundedRect(r, radius))
            using (Pen p = new Pen(color, width)) g.DrawPath(p, path);
        }
    }
}
