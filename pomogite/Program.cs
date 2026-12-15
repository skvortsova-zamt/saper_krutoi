using System;
using System.Windows.Forms;

namespace pomogite
{
    /// <summary>
    /// Точка входа приложения.
    /// </summary>
    static class Program
    {
        /// <summary>
        /// Главный метод запуска. Устанавливает глобальные обработчики исключений.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
                MessageBox.Show("Ошибка: " + e.Exception.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                MessageBox.Show("Критическая ошибка: " + e.ExceptionObject, "Критично",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }
    }
}