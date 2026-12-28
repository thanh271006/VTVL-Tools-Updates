using ClosedXML.Excel;
using System.Text;

namespace PasswordResetTool;

public static class SpreadsheetReader
{
    private static readonly string[] RequiredUsername = ["username", "user", "tên đăng nhập", "ten dang nhap", "tai khoan", "tài khoản"];
    private static readonly string[] RequiredTempPassword = ["temporary_password", "temporary password", "mat khau tam", "mật khẩu tạm", "password", "mật khẩu"];
    private static readonly string[] UnitCodeHeaders = ["unit_code", "ma don vi", "mã đơn vị", "unit code"];
    private static readonly string[] UnitNameHeaders = ["unit_name", "ten don vi", "tên đơn vị", "unit name"];
    private static readonly string[] NotesHeaders = ["notes", "ghi chu", "ghi chú"];

    public static IReadOnlyList<AccountRecord> Read(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Chưa chọn file danh sách.");
        if (!File.Exists(path)) throw new FileNotFoundException("Không tìm thấy file danh sách.", path);

        var extension = Path.GetExtension(path).ToLowerInvariant();
        return extension switch
        {
            ".xlsx" or ".xlsm" => ReadWorkbook(path),
            ".csv" => ReadCsv(path),
            _ => throw new InvalidDataException("Chỉ hỗ trợ .xlsx, .xlsm hoặc .csv.")
        };
    }

    private static IReadOnlyList<AccountRecord> ReadWorkbook(string path)
    {
        using var workbook = new XLWorkbook(path);
        var sheet = workbook.Worksheets.FirstOrDefault(s => !s.Visibility.Equals(XLWorksheetVisibility.VeryHidden))
            ?? throw new InvalidDataException("Workbook không có sheet dữ liệu.");
        var range = sheet.RangeUsed() ?? throw new InvalidDataException("Sheet không có dữ liệu.");
        return ParseRows(range.RowsUsed().Select(r => r.Cells().Select(c => c.GetString()).ToArray()).ToList());
    }

    private static IReadOnlyList<AccountRecord> ReadCsv(string path)
    {
        var rows = File.ReadAllLines(path, Encoding.UTF8)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(ParseCsvLine)
            .ToList();
        return ParseRows(rows);
    }

    private static IReadOnlyList<AccountRecord> ParseRows(IReadOnlyList<string[]> rows)
    {
        if (rows.Count < 2) throw new InvalidDataException("File phải có dòng tiêu đề và ít nhất một tài khoản.");
        var headers = rows[0].Select(Normalize).ToArray();
        int username = FindHeader(headers, RequiredUsername);
        int temporaryPassword = FindHeader(headers, RequiredTempPassword);
        int unitCode = FindHeader(headers, UnitCodeHeaders, optional: true);
        int unitName = FindHeader(headers, UnitNameHeaders, optional: true);
        int notes = FindHeader(headers, NotesHeaders, optional: true);

        var output = new List<AccountRecord>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 1; i < rows.Count; i++)
        {
            var row = rows[i];
            string Get(int index) => index >= 0 && index < row.Length ? row[index].Trim() : string.Empty;
            var user = Get(username);
            var temp = Get(temporaryPassword);
            if (string.IsNullOrWhiteSpace(user) && string.IsNullOrWhiteSpace(temp)) continue;
            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(temp))
                throw new InvalidDataException($"Dòng {i + 1}: thiếu tên đăng nhập hoặc mật khẩu tạm.");
            if (!seen.Add(user)) throw new InvalidDataException($"Dòng {i + 1}: tài khoản trùng '{user}'.");
            output.Add(new AccountRecord(
                Get(unitCode),
                Get(unitName),
                user,
                temp,
                Get(notes)));
        }
        if (output.Count == 0) throw new InvalidDataException("Không có tài khoản hợp lệ trong file.");
        return output;
    }

    private static int FindHeader(string[] headers, IEnumerable<string> candidates, bool optional = false)
    {
        var set = candidates.Select(Normalize).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var index = Array.FindIndex(headers, set.Contains);
        if (index < 0 && !optional) throw new InvalidDataException($"Thiếu cột bắt buộc: {string.Join(" / ", candidates)}.");
        return index;
    }

    private static string Normalize(string value)
    {
        return value.Trim().ToLowerInvariant().Replace("_", " ");
    }

    private static string[] ParseCsvLine(string line)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                else quoted = !quoted;
            }
            else if (ch == ',' && !quoted) { result.Add(current.ToString()); current.Clear(); }
            else current.Append(ch);
        }
        result.Add(current.ToString());
        return result.ToArray();
    }
}
