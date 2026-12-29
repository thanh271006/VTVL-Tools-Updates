using ClosedXML.Excel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace VTVL.Tools;

// A dossier is not an account list. Only non-secret metadata is sent to the preview.
internal sealed record Dossier(string Code, string Name, string Period, string FileName, string Hash,
    int A1Rows, string Warning)
{
    static readonly Regex CodePattern = new(
        @"(?<![A-Za-z0-9.-])[A-Za-z]{2}-[A-Za-z0-9]{5,20}\.[0-9]{2}\.[A-Za-z][0-9]{3}(?![A-Za-z0-9.-])",
        RegexOptions.CultureInvariant);
    static readonly (string Sheet, string Key)[] Layout = [
        ("1. A1_NhiemVu","Mã nhiệm vụ"), ("2. A2_CongViec","Mã công việc"),
        ("3. B1_KhoiLuong","Mã công việc"), ("4. B2_CT_TacDong","Mã công việc"),
        ("6. C1_VTVL","Mã VTVL"), ("7. C2_NangLuc","Mã VTVL"),
        ("8. C3_NhuCau","Mã VTVL"), ("9. D1_NhanLuc","Mã nguồn lực"),
        ("DU_BAO_5_NAM","Mã VTVL"), ("10. D2_PhuongAn","Mã VTVL")
    ];
    static bool Same(string a, string b) => a.Trim().Normalize().Equals(b.Trim().Normalize(),StringComparison.OrdinalIgnoreCase);
    static string ReadCell(IXLCell cell)
    {
        if (cell.HasFormula || cell.DataType == XLDataType.Error || cell.WorksheetRow().IsHidden || cell.WorksheetColumn().IsHidden)
            throw new Issue($"{cell.Worksheet.Name} · {cell.Address}: ô nhận diện bị ẩn, lỗi hoặc chứa công thức.");
        var value = cell.GetFormattedString().Trim().Normalize();
        if (value.Length>180 || value.Any(char.IsControl))
            throw new Issue($"{cell.Worksheet.Name} · {cell.Address}: giá trị quá dài hoặc có ký tự điều khiển.");
        return value;
    }
    static void Header(IXLWorksheet sheet, string cell, string expected)
    {
        if(!Same(ReadCell(sheet.Cell(cell)),cell[0]+" • "+expected))
            throw new Issue($"{sheet.Name} · {cell}: không khớp tiêu đề “{expected}” của mẫu.");
    }
    internal static string CodeFromFile(string file)
    {
        var codes = CodePattern.Matches(Path.GetFileNameWithoutExtension(file));
        if(codes.Count != 1) throw new Issue("Tên tệp phải chứa đúng một mã đơn vị dạng CP-T01X00000.00.U001. Kiểm tra tệp gốc.");
        return codes[0].Value.ToUpperInvariant();
    }
    internal static bool HasLayout(XLWorkbook book) => book.Worksheets.Any(s=>Layout.Any(a=>Same(s.Name,a.Sheet)));
    internal static Dossier? Detect(string path)
    {
        if(!Same(Path.GetExtension(path),".xlsx")) return null;
        if(path.StartsWith(@"\\",StringComparison.Ordinal)) throw new Issue("Chọn tệp Excel cục bộ.");
        using var source=File.OpenRead(path);
        using var book=Inputs.Open(source);
        if(!HasLayout(book) && !CodePattern.IsMatch(Path.GetFileNameWithoutExtension(path))) return null;
        return Inspect(path,source,book);
    }

    internal static Dossier Inspect(string path, Stream source, XLWorkbook book)
    {
        var code=CodeFromFile(path);
        var warnings=new List<string>();
        var sheets=new Dictionary<string,IXLWorksheet>();
        foreach(var (name,key) in Layout)
        {
            var sheet=book.Worksheets.SingleOrDefault(s=>Same(s.Name,name));
            if(sheet==null || sheet.Visibility!=XLWorksheetVisibility.Visible) throw new Issue($"Thiếu hoặc ẩn trang {name}.");
            Header(sheet,"A2",key);
            sheets[name]=sheet;
            var hasRows=false;
            foreach(var cell in sheet.CellsUsed())
            {
                if ((name=="1. A1_NhiemVu" && cell.Address.ColumnNumber==3) ||
                    (name=="9. D1_NhanLuc" && cell.Address.ColumnNumber==7)) continue;
                if(cell.DataType==XLDataType.Error)
                    throw new Issue($"{name} · {cell.Address}: có lỗi Excel. Kiểm tra lại tệp trước khi chạy.");
                if(cell.HasFormula || cell.DataType!=XLDataType.Text) continue;
                var value=cell.GetString().Trim();
                if(value.Length<=40 && CodePattern.Match(value) is { Success:true } candidate &&
                    candidate.Length==value.Length && !Same(value,code))
                    throw new Issue($"{name} · {cell.Address}: mã đơn vị khác tên tệp. Không xử lý.");
                if(cell.Address.ColumnNumber==1 && cell.Address.RowNumber>=3 && value!="" && !cell.WorksheetRow().IsHidden) hasRows=true;
            }
            if(!hasRows) warnings.Add($"{name}: chưa thấy dòng có mã ở cột A.");
        }

        var a1=sheets["1. A1_NhiemVu"];
        Header(a1,"E2","Kỳ");
        string title="", period="";
        int count=0;
        foreach(var row in a1.RowsUsed().Where(r=>r.RowNumber()>=3))
        {
            if(row.Cell(1).IsEmpty() && row.Cell(5).IsEmpty()) continue;
            string key=ReadCell(row.Cell(1)),term=ReadCell(row.Cell(5));
            if(key=="" || term=="") throw new Issue($"A1 dòng {row.RowNumber()}: thiếu mã nhiệm vụ hoặc kỳ.");
            if(count==0) period=term;
            if(!Same(term,period)) throw new Issue($"A1 dòng {row.RowNumber()}: kỳ không thống nhất.");
            // The first readable name is for display only. It never identifies the unit.
            if(title.Length==0) title=Inputs.DisplayText(row.Cell(3));
            count++;
        }
        if(count==0) throw new Issue("A1 chưa có dòng dữ liệu.");
        var dates=Regex.Split(period,@"\s*[-–—]\s*");
        if(dates.Length!=2 || !DateOnly.TryParseExact(dates[0],"dd/MM/yyyy",CultureInfo.InvariantCulture,DateTimeStyles.None,out var start)
            || !DateOnly.TryParseExact(dates[1],"dd/MM/yyyy",CultureInfo.InvariantCulture,DateTimeStyles.None,out var end) || start>end)
            throw new Issue("Kỳ trên A1 phải là khoảng ngày hợp lệ (dd/MM/yyyy–dd/MM/yyyy).");

        source.Position=0;
        return new(code,title,period,path,Convert.ToHexString(SHA256.HashData(source)),count,string.Join("\n",warnings));
    }

    internal Entry Bind(string providedCode, string username, string password, bool acknowledged)
    {
        if(!Same(Code,providedCode)) throw new Issue("Mã bạn nhập không khớp mã trong tên tệp.");
        var account=username.Trim();
        if(account.Length is 0 or >180 || account.Any(char.IsWhiteSpace) || account.Any(char.IsControl)
            || account.StartsWith("pheduyet_",StringComparison.OrdinalIgnoreCase))
            throw new Issue("Nhập tài khoản kê khai của đơn vị. Tài khoản Bí thư chỉ dùng trên cổng.");
        if(string.IsNullOrWhiteSpace(password) || password.Any(char.IsControl) || password.Length>1024)
            throw new Issue("Nhập mật khẩu hiện hành của tài khoản kê khai.");
        if(Warning!="" && !acknowledged) throw new Issue("Đọc và xác nhận cảnh báo trước khi xử lý.");
        return new(1,Code,Name,account,password,"",FileName,Hash,"",Period);
    }
}
