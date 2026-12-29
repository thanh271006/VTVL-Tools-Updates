using System.Diagnostics;
using System.Runtime.InteropServices;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;
using Element = FlaUI.Core.AutomationElements.AutomationElement;
using static VTVL.Tools.Evidence;

namespace VTVL.Tools;

// Only inspect the operator-confirmed local process. Never use global keyboard/mouse events.
internal sealed partial class Session(CancellationToken token, Action<string> progress, Func<string,bool> consent,
    LoginWindow? selected = null) : IDisposable
{
    readonly UIA3Automation api = new();
    Element window = null!;
    int pid;
    static bool IsWebViewDescendant(int child, int ancestor)
    {
        if (child <= 0 || ancestor <= 0) return false;
        var parents = new Dictionary<int,int>();
        var snap = CreateToolhelp32Snapshot(2, 0);
        if (snap == nint.Zero || snap == new nint(-1)) return false;
        try
        {
            var e = new PROCESSENTRY32 { dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32>() };
            if (!Process32First(snap, ref e)) return false;
            do { parents[(int)e.th32ProcessID] = (int)e.th32ParentProcessID; } while (Process32Next(snap, ref e));
        }
        finally { CloseHandle(snap); }
        var seen = new HashSet<int>();
        for (var p = child; p > 0 && seen.Add(p); p = parents.GetValueOrDefault(p))
            if (p == ancestor) return true;
        return false;
    }
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)] struct PROCESSENTRY32 { public uint dwSize, cntUsage, th32ProcessID, th32DefaultHeapID, th32ModuleID, cntThreads, th32ParentProcessID; public int pcPriClassBase, dwFlags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst=260)] public string szExeFile; }
    [DllImport("kernel32.dll", SetLastError=true)] static extern nint CreateToolhelp32Snapshot(uint flags,uint pid);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] static extern bool Process32First(nint snap,ref PROCESSENTRY32 e);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] static extern bool Process32Next(nint snap,ref PROCESSENTRY32 e);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(nint h);
    public string Receipt { get; private set; } = "";
    public void Dispose() => api.Dispose();
    static string Label(Element e) => (e.Properties.Name.ValueOrDefault ?? "").Trim().Normalize();
    static bool Visible(Element e) => !e.Properties.IsOffscreen.ValueOrDefault && e.BoundingRectangle.Width > 0 && e.BoundingRectangle.Height > 0;
    static Element? Unique(IEnumerable<Element> found, string label)
    {
        var hits = found.Take(2).ToArray();
        if (hits.Length > 1) throw new Issue($"Có nhiều vị trí khớp: {label}. Hãy đóng cửa sổ thừa.");
        return hits.SingleOrDefault();
    }
    void Check(Element e)
    {
        token.ThrowIfCancellationRequested();
        if (!AllowedProcess(e.Properties.ProcessId.ValueOrDefault) || !Visible(e) || !e.IsEnabled)
            throw new Issue("Tiến trình hoặc điều khiển đã thay đổi. Kiểm tra phiên đang mở.");
    }
    Element[] View()
    {
        token.ThrowIfCancellationRequested();
        if (window.Properties.ProcessId.ValueOrDefault != pid) throw new Issue("Cửa sổ nhập liệu đã thay đổi.");
        return window.FindAllDescendants().Where(e => AllowedProcess(e.Properties.ProcessId.ValueOrDefault) && Visible(e)).ToArray();
    }
    bool AllowedProcess(int value) => value == pid || (value > 0 && IsWebViewDescendant(value,pid) && IsWebView(value));
    static bool IsWebView(int value) { try { using var p=Process.GetProcessById(value); return p.ProcessName.Equals("msedgewebview2",StringComparison.OrdinalIgnoreCase); } catch { return false; } }
    static bool Is(Element e, params string[] labels) => labels.Any(s => Exact(Label(e)) == Exact(s));
    static bool Has(Element[] view, params string[] labels) =>
        view.Any(e => e.ControlType != ControlType.Edit && Is(e,labels));
    static Element? ActionFor(Element[] view, params string[] labels) =>
        Unique(view.Where(e => e.ControlType is ControlType.Button or ControlType.MenuItem or ControlType.Hyperlink
            && e.IsEnabled && Is(e,labels)), labels[0]);
    static Element[] Edits(Element[] view) => view.Where(e=>e.ControlType==ControlType.Edit && e.IsEnabled).ToArray();
    static bool LoginPage(Element[] view) => Edits(view).Length == 2 && Edits(view).Count(e=>e.Properties.IsPassword.ValueOrDefault) == 1
        && ActionFor(view,"Đăng nhập","Login") != null;
    static bool Workspace(Element[] view) => Has(view,"Trang làm việc","Nhập 09 biểu") && !LoginPage(view);
    static bool Account(Element[] view,Entry e) => Has(view,e.User,"Tài khoản: "+e.User,"Tên đăng nhập: "+e.User);
    static void RejectErrors(Element[] view)
    {
        foreach (var el in view.Where(e => e.ControlType is ControlType.Text or ControlType.Window))
        {
            var text = Label(el);
            if (Blocked(text))
                throw new Issue(Exact(text).Contains("MẬT KHẨU") || Exact(text).Contains("KHÓA") ?
                    "Phần mềm báo lỗi xác thực hoặc tài khoản bị khóa. Không thử lại." :
                    "Phần mềm báo lỗi hoặc hồ sơ chưa đủ điều kiện. Đọc thông báo tại cửa sổ nhập liệu.");
        }
    }
    void Step(string name)
    {
        token.ThrowIfCancellationRequested();
        progress(name);
        token.ThrowIfCancellationRequested();
    }
    void Ask(string question)
    {
        token.ThrowIfCancellationRequested();
        if (!consent(question)) throw new OperationCanceledException();
        token.ThrowIfCancellationRequested();
    }
    void Wait(Func<bool> condition, string description, int seconds=90)
    {
        var timer = Stopwatch.StartNew();
        do
        {
            token.ThrowIfCancellationRequested();
            try { if (condition()) return; }
            catch (System.Runtime.InteropServices.COMException) { /* transient read only */ }
            if (token.WaitHandle.WaitOne(400)) token.ThrowIfCancellationRequested();
        } while (timer.Elapsed.TotalSeconds < seconds);
        throw new Issue($"Sau {seconds} giây chưa xác minh được: {description}. Kiểm tra trực tiếp trước khi chạy lại.");
    }
    void Until(Func<Element[],bool> condition, string description, int seconds=90) =>
        Wait(() => { var v = View(); RejectErrors(v); return condition(v); },description,seconds);

    void Invoke(Element e)
    {
        Check(e);
        if (!e.Patterns.Invoke.IsSupported) throw new Issue("Phần mềm không hỗ trợ kích hoạt chính xác nút này.");
        token.ThrowIfCancellationRequested();
        e.Patterns.Invoke.Pattern.Invoke();
    }
    void Press(params string[] labels)
    {
        Until(v => ActionFor(v,labels) != null,labels[0]);
        var v = View();
        RejectErrors(v);
        Invoke(ActionFor(v,labels) ?? throw new Issue("Nút đã thay đổi: "+labels[0]));
    }
    void Fill(Element field,string text)
    {
        Check(field);
        if (!field.Patterns.Value.IsSupported || field.Patterns.Value.Pattern.IsReadOnly)
            throw new Issue("Không thể điền an toàn qua trường nhập liệu.");
        field.Patterns.Value.Pattern.SetValue(text);
    }
    internal LoginWindow InspectLogin(string? path)
    {
        Step("Kiểm tra cửa sổ nhập liệu");
        var match = WindowLocator.Locate(path);
        if (selected != null && match != selected)
            throw new Issue("Cửa sổ đã thay đổi từ lần kiểm tra trước. Bấm Kiểm tra cửa sổ để chọn lại.");
        Ask($"Đối chiếu đường dẫn với phần mềm Kê khai VTVL chính thức:\n\n{match.File}\n\nChỉ tiếp tục nếu đúng ứng dụng và đúng môi trường đã được phép xử lý.");
        if (match != WindowLocator.Locate(path))
            throw new Issue("Cửa sổ thay đổi trong khi xác nhận. Kiểm tra lại từ đầu.");
        pid = match.Pid;
        window = api.FromHandle(match.Handle);
        Check(window);
        Step(match.KnownTitle ? "Kiểm tra màn đăng nhập · khớp tiêu đề" : "Kiểm tra màn đăng nhập · khớp đường dẫn, tiêu đề khác");
        // Web content may not have populated the accessibility tree on first inspection.
        var all = window.FindAllDescendants().Where(Visible).ToArray();
        for (int attempt=0; attempt<6 && Edits(all).Length<2; attempt++)
        {
            if (token.WaitHandle.WaitOne(400)) token.ThrowIfCancellationRequested();
            Check(window);
            all = window.FindAllDescendants().Where(Visible).ToArray();
        }
        if (match != WindowLocator.Locate(path))
            throw new Issue("Cửa sổ thay đổi khi đọc giao diện. Kiểm tra lại từ đầu.");
        var view = all.Where(x=>x.Properties.ProcessId.ValueOrDefault==pid).ToArray();
        if (selected == null && path != null)
        {
            foreach (var group in Edits(all).GroupBy(x=>x.Properties.ProcessId.ValueOrDefault))
            {
                var source = "chưa xác minh";
                if (group.Key == pid) source = "cùng tiến trình";
                else if (group.Key > 0)
                {
                    try
                    {
                        using var process = Process.GetProcessById(group.Key);
                        if (process.ProcessName.Equals("msedgewebview2",StringComparison.OrdinalIgnoreCase))
                            source = "tên WebView2, chưa xác minh nguồn";
                    }
                    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
                }
                Step($"Cửa sổ PID {pid} · {group.Count()} ô nhập PID {group.Key} ({source}).");
            }
        }
        if (Workspace(view)) throw new Issue("Đã ở trang làm việc. Đăng xuất Kê khai VTVL và giữ màn hình đăng nhập.");
        var edits = Edits(view);
        var login = ActionFor(view,"Đăng nhập","Login");
        match.CheckLogin(Has(view,LoginWindow.Heading,"Đổi địa chỉ máy chủ"),
            edits.Length,edits.Count(e=>e.Properties.IsPassword.ValueOrDefault),login==null ? 0 : 1,
            Edits(all).Length-edits.Length,
            edits.All(e=>e.Patterns.Value.IsSupported && !e.Patterns.Value.Pattern.IsReadOnly),
            login!=null && login.Patterns.Invoke.IsSupported);
        return match;
    }
    void Attach() => InspectLogin(selected?.File);
    void Login(Entry e, string password)
    {
        var view = View();
        RejectErrors(view);
        if (!LoginPage(view)) throw new Issue("Không nhận diện đúng hai trường đăng nhập.");
        var edits = Edits(view);
        var user = edits.Single(x=>!x.Properties.IsPassword.ValueOrDefault);
        Fill(user,e.User);
        if (user.Patterns.Value.Pattern.Value.Value != e.User) throw new Issue("Không xác minh được tên đăng nhập vừa nhập.");
        Fill(edits.Single(x=>x.Properties.IsPassword.ValueOrDefault),password);
        Invoke(ActionFor(view,"Đăng nhập","Login")!);
    }
    void Logout(string reason = "Đăng xuất và xác minh")
    {
        Step(reason);
        if (ActionFor(View(),"Đăng xuất","Logout") == null) Press("Cán bộ kê khai","Tài khoản");
        Press("Đăng xuất","Logout");
        Until(LoginPage,"màn hình đăng nhập");
    }
}
