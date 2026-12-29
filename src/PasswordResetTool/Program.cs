using VTVL.Update;
using VTVL.Tools;

namespace PasswordResetTool;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        try
        {
            ApplicationConfiguration.Initialize();
            using var single = new Mutex(true, @"Local\VTVL-Tools-" + Tool.Key, out var first);
            if (!first) { MessageBox.Show("Công cụ này đang mở."); return; }
            Application.Run(new Dashboard());
        }
        catch (Exception ex)
        {
            StartupDiagnostics.Write(ex, Tool.Key);
            MessageBox.Show($"Không thể khởi động. Xem nhật ký tại {StartupDiagnostics.PathFor(Tool.Key)}", "VTVL");
        }
    }
}
