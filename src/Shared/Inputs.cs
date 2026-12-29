using ClosedXML.Excel;
using Microsoft.VisualBasic.FileIO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace VTVL.Tools;

internal sealed class Issue(string message) : Exception(message);
internal sealed record Entry(int Row, string Code, string Name, string User, string Secret, string NewSecret,
    string FileName, string Hash, string Package, string Period, string Warning = "")
{
    public string UnitLabel => Name.Length==0 ? Code : $"{Code} · {Name}";
    public override string ToString() => $"Dòng {Row}: {Code}";
}

internal static class Inputs
{
    internal static List<Entry> ReadFolder(string root)
    {
        var result = new List<Entry>();
        var dirs = Directory.GetDirectories(root).OrderBy(x=>x,StringComparer.OrdinalIgnoreCase).ToArray();
        if (dirs.Length==0) throw new Issue("Thư mục không có thư mục con.");
        var row=1;
        foreach (var dir in dirs)
        {
            var books=Directory.GetFiles(dir,"*.xlsx").Concat(Directory.GetFiles(dir,"*.xlsm")).ToArray();
            if (books.Length!=2) throw new Issue($"{Path.GetFileName(dir)}: cần đúng 2 file Excel (nhập liệu và tài khoản).");
            string? input=null, accountBook=null;
            foreach(var file in books) { try { if(Dossier.Detect(file)!=null) input=file; else accountBook=file; } catch { accountBook=file; } }
            if(input==null || accountBook==null) throw new Issue($"{Path.GetFileName(dir)}: không nhận diện được Excel nhập liệu.");
            var dossier=Dossier.Detect(input)!;
            using var stream=File.OpenRead(accountBook); using var book=Open(stream);
            var sheet=book.Worksheets.FirstOrDefault(s=>s.Visibility==XLWorksheetVisibility.Visible) ?? throw new Issue($"{Path.GetFileName(dir)}: thiếu trang tài khoản.");
            var cells=sheet.RowsUsed().SelectMany(r=>r.CellsUsed()).Select(c=>DisplayText(c)).Where(x=>x!="").ToArray();
            var user=cells.FirstOrDefault(x=>x.StartsWith("kekhai_",StringComparison.OrdinalIgnoreCase)) ?? throw new Issue($"{Path.GetFileName(dir)}: không tìm thấy tài khoản.");
            var index=Array.IndexOf(cells,user); var pass=cells.Skip(index+1).FirstOrDefault(x=>x!=user) ?? throw new Issue($"{Path.GetFileName(dir)}: không tìm thấy mật khẩu.");
            result.Add(dossier.Bind(dossier.Code,user,pass,true) with { Row=row++ });
        }
        return result;
    }
    static readonly UTF8Encoding Utf8 = new(false, true);
    static string Norm(string s) => s.Normalize().Trim().ToLowerInvariant();
    internal static string DisplayText(IXLCell cell)
    {
        if (cell.HasFormula || cell.DataType!=XLDataType.Text || cell.WorksheetColumn().IsHidden) return "";
        var value=cell.GetString().Trim().Normalize();
        return value.Length<=180 && !value.Any(char.IsControl) ? value : "";
    }
    static bool IsUnitName(string header) =>
        Norm(header).Replace('_',' ') is "unit name" or "tên đơn vị" or "ten don vi";

    static void Limit(Stream stream)
    {
        if (stream.Length is 0 or > 32_000_000) throw new Issue("Tệp rỗng hoặc vượt 32 MB.");
    }
    internal static XLWorkbook Open(Stream stream)
    {
        Limit(stream);
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Read, true))
        {
            if (archive.Entries.Count > 4000 || archive.Entries.Sum(e => e.Length) > 128_000_000)
                throw new Issue("Tệp Excel vượt giới hạn giải nén 128 MB hoặc 4.000 mục.");
        }
        stream.Position = 0;
        return new XLWorkbook(stream);
    }
    static IEnumerable<(int Number, string[] Cells)> Rows(string path)
    {
        using var stream = File.OpenRead(path);
        Limit(stream);
        if (Path.GetExtension(path).Equals(".csv", StringComparison.OrdinalIgnoreCase))
        {
            using var csv = new TextFieldParser(stream, Utf8, true) { TrimWhiteSpace = false };
            csv.SetDelimiters(",");
            while (!csv.EndOfData)
            {
                int line = (int)csv.LineNumber;
                string[] fields;
                try { fields = csv.ReadFields()!; }
                catch (MalformedLineException) { throw new Issue($"Dòng {line}: lỗi dấu ngoặc kép hoặc dấu phẩy."); }
                yield return (line, fields);
            }
            yield break;
        }
        if (Path.GetExtension(path).ToLowerInvariant() is not (".xlsx" or ".xlsm")) throw new Issue("Cần tệp CSV, XLSX hoặc XLSM.");
        using var book = Open(stream);
        var sheets = book.Worksheets.Where(s => s.Visibility == XLWorksheetVisibility.Visible).ToArray();
        if (sheets.Length != 1) throw new Issue("Danh sách phải có đúng một trang tính hiển thị.");
        var sheet = sheets[0];
        int width = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        if (width > 64 || (sheet.LastRowUsed()?.RowNumber() ?? 0) > 5001) throw new Issue("Danh sách vượt 64 cột hoặc 5.000 dòng.");
        var displayColumns = new HashSet<int>();
        bool headerRow=true;
        foreach (var row in sheet.RowsUsed())
        {
            if (row.IsHidden || row.CellsUsed().Any(c => !displayColumns.Contains(c.Address.ColumnNumber)
                && (c.HasFormula || c.DataType is XLDataType.Error)))
                throw new Issue($"Dòng {row.RowNumber()}: bỏ ẩn, sửa lỗi và dán dưới dạng giá trị.");
            var values = Enumerable.Range(1,width).Select(i => displayColumns.Contains(i)
                ? DisplayText(row.Cell(i)) : row.Cell(i).GetFormattedString()).ToArray();
            if(headerRow)
            {
                for(int i=0;i<values.Length;i++) if(IsUnitName(values[i])) displayColumns.Add(i+1);
                headerRow=false;
            }
            yield return (row.RowNumber(), values);
        }
    }

    internal static List<Entry> Read(string path, bool batch)
    {
        using var rows = Rows(path).GetEnumerator();
        if (!rows.MoveNext()) throw new Issue("Không có tiêu đề.");
        var headers = rows.Current.Cells.Select(s => Norm(s).Replace('_', ' ')).ToArray();
        int Col(bool need, params string[] names)
        {
            var matches = Enumerable.Range(0, headers.Length).Where(i => names.Contains(headers[i])).ToArray();
            if (matches.Length > 1 || (need && matches.Length == 0)) throw new Issue($"Thiếu hoặc trùng cột {names[0]}.");
            return matches.FirstOrDefault(-1);
        }
        var code = Col(batch,"mã đơn vị","ma don vi","unit code");
        var name = Array.FindIndex(headers, IsUnitName);
        var user = Col(true,"tài khoản","tai khoan","tên đăng nhập","ten dang nhap","username","user");
        var pass = batch ? Col(true,"mật khẩu","password","mat khau") :
            Col(true,"mật khẩu tạm","mat khau tam","temporary password","password","mật khẩu");
        var next = batch ? -1 : Col(false,"mật khẩu mới","new password","mat khau moi");
        var input = Col(batch,"input file","file","file excel","excel","tệp excel");
        var package = Col(false,"mã gói","ma goi","package code");
        var period = Col(batch,"kỳ","ky","period","kỳ kê khai");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var list = new List<Entry>();
        while (rows.MoveNext())
        {
            var (number, cells) = rows.Current;
            if (name>=0 && name<cells.Length && (cells[name].Length>180 || cells[name].Any(char.IsControl))) cells[name]="";
            if (cells.All(string.IsNullOrWhiteSpace)) continue;
            if (cells.Length != headers.Length || cells.Any(x => x.Length > 1024 || x.Any(char.IsControl)) || list.Count >= 5000)
                throw new Issue($"Dòng {number}: kiểm tra số cột, ký tự điều khiển, độ dài ô và giới hạn 5.000 dòng.");
            string Get(int i, bool secret = false) => i < 0 ? "" : secret ? cells[i] : cells[i].Trim().Normalize();
            string id = Get(code), title = Get(name), account = Get(user), password = Get(pass,true), target = Get(next,true);
            if (account == "" || string.IsNullOrWhiteSpace(password) || (batch && (id == "" || Get(input) == "" || Get(period) == "")))
                throw new Issue($"Dòng {number}: thiếu tài khoản, mật khẩu hoặc thông tin hồ sơ bắt buộc.");
            if (!seen.Add("u:"+account) || (batch && !seen.Add("c:"+id))) throw new Issue($"Dòng {number}: trùng tài khoản hoặc mã đơn vị.");
            if (next >= 0 && (string.IsNullOrWhiteSpace(target) || target == password || !seen.Add("p:"+target)))
                throw new Issue($"Dòng {number}: mật khẩu mới trống, trùng hoặc giống mật khẩu tạm.");
            string file = "", hash = "", warning = "";
            if (batch && account.StartsWith("pheduyet_",StringComparison.OrdinalIgnoreCase))
                throw new Issue($"Dòng {number}: tài khoản Bí thư chỉ dùng trên cổng.");
            if (batch)
            {
                try
                {
                    file = Path.GetFullPath(Get(input),Path.GetDirectoryName(Path.GetFullPath(path))!);
                    if (file.StartsWith(@"\\") || Path.GetExtension(file).ToLowerInvariant() != ".xlsx" ||
                        file.Equals(Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase) || !seen.Add("f:"+file))
                        throw new Issue("Cần tệp XLSX cục bộ, riêng cho mỗi đơn vị.");
                    using var source = File.OpenRead(file);
                    using var book = Open(source);
                    if (Dossier.HasLayout(book))
                    {
                        var detail = Dossier.Inspect(file,source,book);
                        if (Norm(detail.Code)!=Norm(id) || Norm(detail.Period)!=Norm(Get(period)))
                            throw new Issue("Mã trong tên tệp hoặc kỳ trên A1 không khớp danh sách.");
                        if (title.Length==0) title=detail.Name;
                        hash = detail.Hash;
                        warning = detail.Warning;
                    }
                    else
                    {
                        var labels = book.Worksheets.Where(s => s.Visibility == XLWorksheetVisibility.Visible)
                            .SelectMany(s => s.CellsUsed().Where(c=> !c.HasFormula && !c.WorksheetRow().IsHidden && !c.WorksheetColumn().IsHidden))
                            .Select(c => Norm(c.GetFormattedString())).ToHashSet();
                        if (!labels.Contains(Norm(id)) || !labels.Contains(Norm(Get(period))))
                            throw new Issue("Excel không chứa các ô khớp mã đơn vị và kỳ. Cần đối chiếu thủ công.");
                        source.Position = 0;
                        hash = Convert.ToHexString(SHA256.HashData(source));
                    }
                    if (!seen.Add("h:"+hash)) throw new Issue("Hai đơn vị dùng tệp có cùng nội dung.");
                }
                catch (Issue ex) { throw new Issue($"Dòng {number}: {ex.Message}"); }
                catch (Exception ex) { throw new Issue($"Dòng {number}: không đọc được XLSX ({ex.GetType().Name}). Kiểm tra đường dẫn và định dạng."); }
            }
            list.Add(new(number,id,title,account,password,target,file,hash,Get(package),Get(period),warning));
        }
        if (list.Count == 0) throw new Issue("Danh sách không có dữ liệu.");
        return list;
    }
}
