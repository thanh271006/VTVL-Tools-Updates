namespace PasswordResetTool;

using VTVL.Update;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main(string[] args)
    {
        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        if (UpdateRunner.TryHandle(args)) return;
        try
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new Form1());
        }
        catch (Exception ex)
        {
            StartupDiagnostics.Write(ex, "VTVLPasswordResetTool");
            MessageBox.Show($"Không thể mở VTVL Password Reset Tool.\n\n{ex.Message}\n\nLog: {StartupDiagnostics.PathFor("VTVLPasswordResetTool")}", "Lỗi khởi động", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
