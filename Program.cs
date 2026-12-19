using System;
using System.Windows.Forms;

namespace BluetoothChat
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            AppSettings.EnsureFolders();

            Application.ThreadException += (s, e) =>
                MessageBox.Show(e.Exception.ToString(), "Unexpected error", MessageBoxButtons.OK, MessageBoxIcon.Error);

            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                MessageBox.Show(ex != null ? ex.ToString() : "Unknown fatal error", "Fatal error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            Application.Run(new Forms.MainForm());
        }
    }
}
