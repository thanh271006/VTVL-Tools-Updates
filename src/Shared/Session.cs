using System.Diagnostics;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;
using Element = FlaUI.Core.AutomationElements.AutomationElement;
using static VTVL.Tools.Evidence;

namespace VTVL.Tools;

// Only inspect the operator-confirmed local process. Never use global keyboard/mouse events.
internal sealed partial class Session(CancellationToken token, Action<string> progress, Func<string,bool> consent) : IDisposable
{
    readonly UIA3Automation api = new();
    Window window = null!;
    int pid;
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
        if (e.Properties.ProcessId.ValueOrDefault != pid || !Visible(e) || !e.IsEnabled)
            throw new Issue("Tiến trình hoặc điều khiển đã thay đổi. Kiểm tra phiên đang mở.");
    }
    Element[] View()
    {
        token.ThrowIfCancellationRequested();
        if (window.Properties.ProcessId.ValueOrDefault != pid) throw new Issue("Cửa sổ nhập liệu đã thay đổi.");
        return window.FindAllDescendants().Where(e => e.Properties.ProcessId.ValueOrDefault == pid && Visible(e)).ToArray();
    }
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
    void Attach()
    {
        Step("Kiểm tra cửa sổ nhập liệu");
        if (pid == 0)
        {
            var windows = api.GetDesktop().FindAllChildren(cf=>cf.ByControlType(ControlType.Window));
            window = (Unique(windows.Where(w => Visible(w) && Exact(Label(w)).StartsWith("HỆ THỐNG NHẬP LIỆU",StringComparison.Ordinal)),
                "HỆ THỐNG NHẬP LIỆU") ?? throw new Issue("Mở đúng một cửa sổ HỆ THỐNG NHẬP LIỆU tại màn hình đăng nhập.")).AsWindow();
            pid = window.Properties.ProcessId.Value;
            using var process = Process.GetProcessById(pid);
            var file = process.MainModule?.FileName;
            if (string.IsNullOrEmpty(file)) throw new Issue("Không đọc được đường dẫn ứng dụng.");
            Ask($"Đối chiếu đường dẫn với phần mềm nhập liệu chính thức:\n\n{file}\n\nChỉ tiếp tục nếu đúng ứng dụng và đúng môi trường đã được phép xử lý.");
        }
        Check(window);
        if (!LoginPage(View())) throw new Issue("Chưa ở màn đăng nhập duy nhất. Đăng xuất phiên cũ trước khi chạy.");
    }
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
