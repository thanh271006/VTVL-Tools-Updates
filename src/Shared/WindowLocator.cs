using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace VTVL.Tools;

internal static class WindowLocator
{
    delegate bool Visitor(nint hwnd, nint data);
    [DllImport("user32.dll",SetLastError=true)] static extern bool EnumWindows(Visitor visitor, nint data);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint hwnd, out int pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(nint hwnd, StringBuilder caption, int size);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(nint hwnd, StringBuilder name, int size);

    internal static LoginWindow Locate(string? selected)
    {
        var handles = new List<nint>();
        if (!EnumWindows((hwnd,_) => { if (IsWindowVisible(hwnd)) handles.Add(hwnd); return true; },0))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        var hits = new List<LoginWindow>();
        bool inaccessible = false;
        foreach (var hwnd in handles)
        {
            if (GetWindowThreadProcessId(hwnd,out int pid)==0 || pid<=0 || pid==Environment.ProcessId) continue;
            bool candidate = false;
            try
            {
                using var proc = Process.GetProcessById(pid);
                if (selected!=null && !string.Equals(proc.ProcessName,Path.GetFileNameWithoutExtension(selected),StringComparison.OrdinalIgnoreCase))
                    continue;
                var caption = new StringBuilder(512);
                GetWindowText(hwnd,caption,caption.Capacity);
                bool known = LoginWindow.Recognizes(caption.ToString());
                if (selected==null && !known) continue;
                if (caption.Length == 0)
                {
                    var name = new StringBuilder(256);
                    GetClassName(hwnd,name,name.Capacity);
                    if (LoginWindow.IsEventTarget(name.ToString(),caption.ToString())) continue;
                }
                candidate = true;
                var file = proc.MainModule?.FileName;
                if (string.IsNullOrEmpty(file)) { inaccessible = true; continue; }
                hits.Add(new(hwnd,pid,proc.StartTime.Ticks,file,IsIconic(hwnd),known));
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
            {
                if (candidate) inaccessible = true;
            }
        }
        if (inaccessible)
            throw new Issue("Không đọc được đường dẫn Kê khai VTVL. Mở cả hai ứng dụng với cùng mức quyền, rồi kiểm tra lại.");
        return LoginWindow.Select(hits,selected);
    }
}
