using System.Text;
using System.Text.Json;

namespace VTVL.Tools;

internal sealed class Audit
{
    public string Csv { get; }
    public string Events { get; }
    public Audit(string directory)
    {
        Directory.CreateDirectory(directory);
        string run = Path.Combine(directory, $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}");
        Events = run + ".jsonl";
        Csv = run + ".csv";
        File.WriteAllText(Csv, "Dòng,Mã đơn vị,Tên đơn vị,Tài khoản,Kỳ,Mã gói,Bắt đầu,Thời điểm,Số giây,Trạng thái,Bước,Thông báo,Mã tra cứu,SHA256 Excel\r\n",Encoding.UTF8);
    }

    internal static string Escape(string s)
    {
        var clean = s.Replace('\r',' ').Replace('\n',' ').Replace('\t',' ');
        if (clean.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@' or '＝' or '＋' or '－' or '＠')
            clean = "'" + clean;
        return "\"" + clean.Replace("\"","\"\"") + "\"";
    }

    public void Write(Entry e, DateTimeOffset start, string status, string step, string message, string receipt, bool final)
    {
        var now = DateTimeOffset.Now;
        var seconds = Math.Max(0,(long)(now - start).TotalSeconds);
        var log = new { e.Row,e.Code,e.Name,e.User,e.Package,e.Period,e.Hash,start,now,seconds,status,step,message,receipt,final };
        File.AppendAllText(Events, JsonSerializer.Serialize(log) + "\n", new UTF8Encoding(false));
        if (!final) return;
        string[] fields = [e.Row.ToString(),e.Code,e.Name,e.User,e.Period,e.Package,start.ToString("O"),now.ToString("O"),
            seconds.ToString(),status,step,message,receipt,e.Hash];
        File.AppendAllText(Csv, string.Join(",",fields.Select(Escape))+"\r\n",Encoding.UTF8);
    }
}

internal static class Evidence
{
    internal static string? AuthenticationError(string label, bool beforeInput)
    {
        var text = Exact(label);
        var message = text.Contains("BỊ KHÓA") ? "VTVL báo tài khoản bị khóa." :
            text.Contains("TÊN ĐĂNG NHẬP HOẶC MẬT KHẨU KHÔNG ĐÚNG") || text.Contains("SAI MẬT KHẨU")
                ? "VTVL báo tên đăng nhập hoặc mật khẩu không đúng." : null;
        if (message == null) return null;
        return beforeInput ? "Thông báo có sẵn trước khi nhập. Lượt này chưa gửi đăng nhập. " + message : message;
    }
    internal static string Exact(string text) => text.Trim().Normalize().ToUpperInvariant();
    internal static readonly string[] Tabs = ["D2", "Dự báo", "D1", "C3", "C2", "B2 chi tiết", "B1", "A2", "C1", "A1"];
    internal static bool Blocked(string label)
    {
        var text = Exact(label);
        string[] blockers = ["hồ sơ chưa gửi được", "sai mật khẩu","không đúng","thất bại","bị khóa","mất kết nối","không thể kết nối",
            "không hợp lệ","chưa đạt","không thành công","chưa đủ","không gửi được"];
        return blockers.Any(s => text.Contains(Exact(s)));
    }
}

internal static class SyncEvidence
{
    internal static bool Stale(Exception ex) =>
        ex.HResult==unchecked((int)0x80040201) || ex.InnerException is {} inner && Stale(inner);
    internal static bool IsSuccess(string text) =>
        text is "CẬP NHẬT TỪ MÁY CHỦ THÀNH CÔNG" or "ĐÃ CẬP NHẬT TỪ MÁY CHỦ" or "ĐỒNG BỘ THÀNH CÔNG"
        || System.Text.RegularExpressions.Regex.IsMatch(text,
            @"^(?:[0-9/: .-]+·\s*)?ĐÃ CẬP NHẬT TỪ MÁY CHỦ, KHÔNG CÓ THAY ĐỔI[.!]?$");
    internal static bool HasNew(string[] before,string[] after) =>
        after.Any(x=>IsSuccess(x) && !before.Contains(x));
}
