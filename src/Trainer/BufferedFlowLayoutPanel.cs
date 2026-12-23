using System.Drawing;
using System.Windows.Forms;

namespace MarchenTrainer
{
    /// <summary>
    /// 带双缓冲和 WS_EX_COMPOSITED 的滚动面板，减轻滚动 NumericUpDown 等子控件时的闪烁。
    /// </summary>
    internal class BufferedFlowLayoutPanel : FlowLayoutPanel
    {
        public BufferedFlowLayoutPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            UpdateStyles();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x02000000; // WS_EX_COMPOSITED
                return cp;
            }
        }
    }
}
