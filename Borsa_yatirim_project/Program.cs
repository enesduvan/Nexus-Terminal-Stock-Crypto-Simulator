using System;
using System.Windows.Forms;

namespace Borsa_yatirim_project
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs args)
            {
                MessageBox.Show(
                    "UI error: " + args.Exception.Message + Environment.NewLine + Environment.NewLine + args.Exception.StackTrace,
                    "Critical Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };

            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs args)
            {
                var ex = args.ExceptionObject as Exception;
                MessageBox.Show(
                    "System error: " + (ex == null ? "Unknown error" : ex.Message) + Environment.NewLine + Environment.NewLine + ex?.StackTrace,
                    "Critical Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
