using ClosedXML.Excel;

namespace VTVL.Tools;

internal sealed record FolderItem(string Folder, Dossier? Data, string User, string UserPassword, string Approver, string ApproverPassword, string Error)
{
    public override string ToString() => Folder;
    internal static List<FolderItem> Scan(string root)
    {
        var result = new List<FolderItem>();
        foreach (var dir in Directory.GetDirectories(root).OrderBy(x=>x,StringComparer.OrdinalIgnoreCase))
        {
            string name = Path.GetFileName(dir);
            try
            {
                if(File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint)) throw new Issue("Bỏ qua liên kết.");
                var files = Directory.GetFiles(dir).Where(f=>!Path.GetFileName(f).StartsWith("~$")).ToArray();
                var excel=files.Where(f=>Path.GetExtension(f).ToLowerInvariant() is ".xlsx" or ".xlsm").ToArray();
                var text=files.Where(f=>Path.GetExtension(f).ToLowerInvariant() is ".txt").ToArray();
                if(excel.Length!=1 || text.Length!=1) throw new Issue("Cần đúng một Excel nhập liệu và một file text tài khoản.");
                Dossier? data=null;
                string user="", userPassword="", approver="", approverPassword="";
                if(text.Length==1)
                {
                    foreach(var line in File.ReadLines(text[0]))
                    {
                        var parts=line.Trim().TrimEnd('\\').Split(':',2);
                        if(parts.Length!=2) continue;
                        var label=parts[0].Trim().ToLowerInvariant(); var value=parts[1].Trim();
                        if(label.Contains("bí thư") && label.Contains("tài khoản")) approver=value;
                        else if(label.Contains("bí thư") && (label.Contains("mk") || label.Contains("mật khẩu"))) approverPassword=value;
                        else if(label.Contains("tài khoản") || label=="tk") user=value;
                        else if(label.Contains("mk") || label.Contains("mật khẩu")) userPassword=value;
                    }
                }
                foreach(var path in excel)
                {
                    if(File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new Issue("Không dùng liên kết tệp.");
                    using var stream = File.OpenRead(path);
                    using var book = Inputs.Open(stream);
                    if(Dossier.HasLayout(book))
                    {
                        if(data!=null || !path.EndsWith(".xlsx",StringComparison.OrdinalIgnoreCase))
                            throw new Issue("Cần một hồ sơ XLSX duy nhất.");
                        data=Dossier.Inspect(path,stream,book);
                        continue;
                    }
                    var values=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
                    foreach(var sheet in book.Worksheets.Where(s=>s.Visibility==XLWorksheetVisibility.Visible))
                    foreach(var row in sheet.RowsUsed().Where(r=>!r.IsHidden))
                    foreach(var cell in row.CellsUsed())
                    {
                        var label=Inputs.DisplayText(cell).ToLowerInvariant().Replace('_',' ');
                        if(label is not ("username" or "tài khoản" or "tên đăng nhập" or "tài khoản bí thư" or "tài khoản kê khai" or "tk" or "tk bí thư" or "mk" or "mật khẩu" or "mật khẩu bí thư" or "mật khẩu kê khai")) continue;
                        var next=sheet.Column(cell.Address.ColumnNumber).CellsUsed().FirstOrDefault(c=>c.Address.RowNumber>cell.Address.RowNumber)
                            ?? sheet.Row(cell.Address.RowNumber).CellsUsed().FirstOrDefault(c=>c.Address.ColumnNumber>cell.Address.ColumnNumber);
                        if(next!=null) values[label]=Inputs.DisplayText(next);
                    }
                    if(text.Length==0) { user=values.GetValueOrDefault("tài khoản kê khai") ?? values.GetValueOrDefault("username") ?? values.GetValueOrDefault("tài khoản") ?? "";
                    approver=values.GetValueOrDefault("tài khoản bí thư") ?? values.GetValueOrDefault("tk bí thư") ?? "";
                    userPassword=values.GetValueOrDefault("mật khẩu kê khai") ?? values.GetValueOrDefault("mk") ?? values.GetValueOrDefault("mật khẩu") ?? "";
                    approverPassword=values.GetValueOrDefault("mật khẩu bí thư") ?? ""; }
                }
                if(data==null) throw new Issue("Thiếu hồ sơ 09 biểu.");
                if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(userPassword)) throw new Issue("Thiếu tài khoản hoặc mật khẩu kê khai.");
                result.Add(new(name,data,user,userPassword,approver,approverPassword,""));
            }
            catch(Exception ex) { result.Add(new(name,null,"","","","",ex is Issue ? ex.Message : "Không đọc được Excel.")); }
        }
        if(result.Count==0) throw new Issue("Không có thư mục con.");
        return result;
    }
}
