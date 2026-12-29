using FlaUI.Core.AutomationElements;

namespace VTVL.Tools;

internal sealed partial class Session
{
    static bool ChangePage(AutomationElement[] v) =>
        Edits(v).Length == 3 && Edits(v).All(x => x.Properties.IsPassword.ValueOrDefault)
        && Has(v,"Đổi mật khẩu","Bắt buộc đổi mật khẩu","Đổi mật khẩu lần đầu");

    static AutomationElement PasswordField(AutomationElement[] v, params string[] labels) =>
        Unique(Edits(v).Where(x=>Is(x,labels)),labels[0]) ??
        throw new Issue($"Chưa xác minh nhãn trường {labels[0]}. Hãy đổi thủ công cho tài khoản này.");

    internal void Run(Entry e)
    {
        Attach();
        Step("Đăng nhập bằng mật khẩu tạm");
        Login(e, e.Secret);
        Until(v => ChangePage(v) || Workspace(v), "màn hình bắt buộc đổi mật khẩu");
        var v = View();
        if (!ChangePage(v))
        {
            if (Workspace(v) && Account(v,e)) Logout();
            Step("Kiểm tra yêu cầu đổi mật khẩu");
            throw new Issue("Không xuất hiện màn đổi mật khẩu. Chưa thay đổi và chưa xác minh mật khẩu mới.");
        }
        Step("Đối chiếu tài khoản và các ô mật khẩu");
        if (!Account(v,e)) throw new Issue("Màn đổi không hiển thị đúng tên đăng nhập. Kiểm tra thủ công.");
        var current = PasswordField(v,"Mật khẩu cũ","Mật khẩu hiện tại","Mật khẩu tạm");
        var next = PasswordField(v,"Mật khẩu mới");
        var confirm = PasswordField(v,"Xác nhận mật khẩu mới","Nhập lại mật khẩu mới","Xác nhận mật khẩu");
        Fill(current,e.Secret);
        Fill(next,e.NewSecret);
        Fill(confirm,e.NewSecret);
        Step("Lưu mật khẩu mới — chưa xác minh");
        var ready = View();
        if (!ChangePage(ready) || !Account(ready,e)) throw new Issue("Biểu mẫu vừa thay đổi.");
        Invoke(ActionFor(ready,"Lưu mật khẩu mới","Lưu") ?? throw new Issue("Không tìm thấy nút lưu duy nhất."));
        Until(x => LoginPage(x) || (!ChangePage(x) && Workspace(x) && Account(x,e)), "kết quả sau khi lưu");
        if (!LoginPage(View())) Logout("Sau khi lưu · đăng xuất trước khi xác minh");
        Step("Xác minh bằng mật khẩu mới");
        Login(e,e.NewSecret);
        Until(x => Workspace(x) && Account(x,e) && !ChangePage(x),"tài khoản sau khi đăng nhập lại");
        Logout("Đã xác minh mật khẩu mới · đăng xuất");
    }
}
