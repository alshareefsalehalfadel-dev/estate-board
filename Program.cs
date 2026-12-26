using EstateBoard.Data;
using EstateBoard.Forms;
using EstateBoard.Services;

namespace EstateBoard;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            MessageBox.Show(
                e.Exception.Message,
                LocalizationService.T("Msg.Error"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    LocalizationService.T("Msg.Error"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        };

        DatabaseHelper.InitializeDatabase();
        Application.Run(new MainForm());
    }
}
