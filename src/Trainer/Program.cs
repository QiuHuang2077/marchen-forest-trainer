using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MarchenTrainer
{
    internal static class Diag
    {
        static readonly object Lock = new object();
        public static string LogPath
        {
            get
            {
                string dir = AppDomain.CurrentDomain.BaseDirectory;
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "MarchenForestTrainer.log");
            }
        }
        public static void Log(string message)
        {
            try
            {
                lock (Lock)
                {
                    File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + message + "\r\n", new UTF8Encoding(false));
                }
            }
            catch { }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool elevatedRetry = false;
            if (args != null)
            {
                foreach (string a in args) if (string.Equals(a, "--elevated", StringComparison.OrdinalIgnoreCase)) elevatedRetry = true;
            }
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
            {
                Diag.Log("UI exception: " + e.Exception);
                MessageBox.Show(L.F("error.app_exception", e.Exception.Message, Diag.LogPath), L.Get("dialog.error_title"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                Diag.Log("Unhandled exception: " + e.ExceptionObject);
            };
            Diag.Log("Application starting");
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(elevatedRetry));
            Diag.Log("Application exited");
        }
    }
}
