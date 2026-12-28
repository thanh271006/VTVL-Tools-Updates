using ClosedXML.Excel;
using System.Text;

namespace VTVLAppBatchTool;

public static class InputReader
{
    public static IReadOnlyList<UnitWorkItem> Read(string path)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("Không tìm thấy file đầu vào.", path);
        pathForRelativeResolution = path;
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".xlsx" or ".xlsm" => ReadWorkbook(path),
            ".csv" => Parse(File.ReadAllLines(path, Encoding.UTF8).Where(l => !string.IsNullOrWhiteSpace(l)).Select(ParseCsv).ToList()),
            _ => throw new InvalidDataException("Chỉ hỗ trợ .xlsx, .xlsm hoặc .csv.")
        };
    }

    private static IReadOnlyList<UnitWorkItem> ReadWorkbook(string path)
    {
        using var workbook = new XLWorkbook(path);
        var sheet = workbook.Worksheets.FirstOrDefault(s => s.Visibility != XLWorksheetVisibility.VeryHidden) ?? throw new InvalidDataException("Không có sheet dữ liệu.");
        var range = sheet.RangeUsed() ?? throw new InvalidDataException("Sheet rỗng.");
        return Parse(range.RowsUsed().Select(r => r.Cells().Select(c => c.GetString()).ToArray()).ToList());
    }

    private static IReadOnlyList<UnitWorkItem> Parse(IReadOnlyList<string[]> rows)
    {
        if (rows.Count < 2) throw new InvalidDataException("File phải có tiêu đề và ít nhất một đơn vị.");
        var headers = rows[0].Select(Norm).ToArray();
        var code = Find(headers, ["unit code", "unit_code", "mã đơn vị", "ma don vi"], true);
        var name = Find(headers, ["unit name", "unit_name", "tên đơn vị", "ten don vi"], true);
        var user = Find(headers, ["username", "user", "tên đăng nhập", "ten dang nhap", "tài khoản", "tai khoan"]);
        var password = Find(headers, ["password", "temporary password", "temporary_password", "mật khẩu", "mật khẩu tạm", "mat khau tam"]);
        var input = Find(headers, ["input file", "input_file", "file", "file excel", "excel"], true);
        var package = Find(headers, ["package code", "package_code", "mã gói", "ma goi"], true);
        var notes = Find(headers, ["notes", "ghi chú", "ghi chu"], true);
        var output = new List<UnitWorkItem>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 1; i < rows.Count; i++)
        {
            string Get(int index) => index >= 0 && index < rows[i].Length ? rows[i][index].Trim() : string.Empty;
            var username = Get(user);
            if (string.IsNullOrWhiteSpace(username)) continue;
            var unitCode = Get(code);
            var unitName = Get(name);
            var pass = Get(password);
            var file = Get(input);
            if (string.IsNullOrWhiteSpace(pass)) throw new InvalidDataException($"Dòng {i + 1}: thiếu mật khẩu.");
            if (string.IsNullOrWhiteSpace(file)) throw new InvalidDataException($"Dòng {i + 1}: thiếu file Excel.");
            if (!Path.IsPathRooted(file)) file = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(pathForRelativeResolution) ?? Environment.CurrentDirectory, file));
            if (!File.Exists(file)) throw new InvalidDataException($"Dòng {i + 1}: không tìm thấy file {file}.");
            if (!seen.Add(username + "|" + unitCode)) throw new InvalidDataException($"Dòng {i + 1}: tài khoản/đơn vị trùng.");
            output.Add(new UnitWorkItem(unitCode, unitName, username, pass, file, Get(package), Get(notes)));
        }
        if (output.Count == 0) throw new InvalidDataException("Không có dòng hợp lệ.");
        return output;
    }

    private static string pathForRelativeResolution = Environment.CurrentDirectory;
    private static int Find(string[] headers, IEnumerable<string> options, bool optional = false)
    {
        var set = options.Select(Norm).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var index = Array.FindIndex(headers, set.Contains);
        if (index < 0 && !optional) throw new InvalidDataException($"Thiếu cột: {string.Join(" / ", options)}");
        return index;
    }
    private static string Norm(string s) => s.Trim().ToLowerInvariant().Replace('_', ' ');
    private static string[] ParseCsv(string line)
    {
        var result = new List<string>(); var cur = new StringBuilder(); var quote = false;
        for (var i = 0; i < line.Length; i++)
        {
            if (line[i] == '"') { if (quote && i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; } else quote = !quote; }
            else if (line[i] == ',' && !quote) { result.Add(cur.ToString()); cur.Clear(); }
            else cur.Append(line[i]);
        }
        result.Add(cur.ToString()); return result.ToArray();
    }
}
