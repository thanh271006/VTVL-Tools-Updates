namespace VTVL.Tools;

// The banner in the form and the Win32 caption are not necessarily the same.
// A manual selection must never silently fall back to a different executable.
internal sealed record LoginWindow(nint Handle, int Pid, long Started, string File, bool Minimized, bool KnownTitle)
{
    internal const string Heading = "HỆ THỐNG NHẬP LIỆU CHỨC NĂNG NHIỆM VỤ & VỊ TRÍ VIỆC LÀM";
    internal static bool Recognizes(string caption)
    {
        var title = Evidence.Exact(caption);
        return title is "KÊ KHAI VTVL" or "ỨNG DỤNG KÊ KHAI VTVL" or "VTVL - KÊ KHAI" ||
               title.StartsWith("HỆ THỐNG NHẬP LIỆU",StringComparison.Ordinal);
    }

    internal static bool IsEventTarget(string windowClass, string caption) =>
        windowClass == "Tao Thread Event Target" && caption.Length == 0;

    internal static bool Excluded(string file) => Path.GetFileName(file).ToLowerInvariant() is
        "chrome.exe" or "msedge.exe" or "msedgewebview2.exe" or "firefox.exe" or "brave.exe" or
        "opera.exe" or "coccoc.exe" or "explorer.exe" or "vtvlappbatchtool.exe" or "passwordresettool.exe";

    internal static LoginWindow Select(IEnumerable<LoginWindow> windows, string? selected)
    {
        var matches = windows.Where(w => !Excluded(w.File) &&
            (selected == null ? w.KnownTitle : string.Equals(w.File,selected,StringComparison.OrdinalIgnoreCase)))
            .Take(2).ToArray();
        if (matches.Length == 0)
            throw new Issue(selected == null
                ? "Không nhận ra tiêu đề cửa sổ. Bấm Kiểm tra cửa sổ và chọn lối tắt Kê khai VTVL trên màn hình nền."
                : "Không tìm thấy cửa sổ của tệp đã chọn. Mở Kê khai VTVL bằng đúng lối tắt, để ở màn hình đăng nhập rồi kiểm tra lại.");
        if (matches.Length > 1)
            throw new Issue("Có nhiều cửa sổ phù hợp. Chỉ để mở một cửa sổ Kê khai VTVL rồi kiểm tra lại.");
        if (matches[0].Minimized)
            throw new Issue("Kê khai VTVL đang thu nhỏ. Mở lại cửa sổ từ thanh tác vụ rồi kiểm tra lại.");
        return matches[0];
    }

    internal void CheckLogin(bool branded, int edits, int passwords, int buttons, int otherFields,
                             bool fieldsWritable, bool buttonInvokable)
    {
        var info = $"Ô nhập: {edits}/2 · Ô mật khẩu: {passwords}/1 · Nút Đăng nhập: {buttons}/1.";
        if (otherFields > 0)
            throw new Issue($"Windows thấy {edits+otherFields} ô nhập đang bật. Cùng tiến trình với cửa sổ: {edits}. Khác tiến trình hoặc chưa rõ nguồn: {otherFields}. Đã dừng trước khi nhập dữ liệu. Hãy thao tác thủ công trong Kê khai VTVL.");
        if (edits != 2 || passwords != 1 || buttons != 1)
            throw new Issue($"{info} Chưa nhận diện đủ màn đăng nhập. Kiểm tra ứng dụng đã tải xong và hai bên chạy cùng mức quyền.");
        if (!KnownTitle && !branded)
            throw new Issue("Chưa xác minh được đây là Kê khai VTVL: thiếu tiêu đề và dấu hiệu riêng trên màn đăng nhập.");
        if (!fieldsWritable || !buttonInvokable)
            throw new Issue($"{info} Không hỗ trợ thao tác chính xác với {(!fieldsWritable ? "ô nhập" : "nút Đăng nhập")}.");
    }
}
