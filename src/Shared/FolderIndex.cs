using ClosedXML.Excel;

namespace VTVL.Tools;

internal sealed record FolderItem(string Folder, Dossier? Data, string User, string Approver, string Error)
{
    internal static List<FolderItem> Scan(string root)
    {
        var result = new List<FolderItem>();
        foreach (var dir in Directory.GetDirectories(root).OrderBy(x=>x,StringComparer.OrdinalIgnoreCase))
        {
            string name = Path.GetFileName(dir);
            try
            {
                if(File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint)) throw new Issue("Bỏ qua liên kết.");
                var files = Directory.GetFiles(dir).Where(f=>!Path.GetFileName(f).StartsWith("~$") &&
                    Path.GetExtension(f).ToLowerInvariant() is ".xlsx" or ".xlsm").ToArray();
                if(files.Length!=2) throw new Issue("Cần đúng hai Excel.");
                Dossier? data=null;
                string user="", approver="";
                foreach(var path in files)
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
                    var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach(var sheet in book.Worksheets.Where(s=>s.Visibility==XLWorksheetVisibility.Visible))
                    foreach(var row in sheet.RowsUsed().Where(r=>!r.IsHidden))
                    foreach(var cell in row.CellsUsed())
                    {
                        var label=Inputs.DisplayText(cell).ToLowerInvariant().Replace('_',' ');
                        if(label is not ("username" or "tài khoản" or "tên đăng nhập" or "tài khoản bí thư" or "tài khoản kê khai" or "tk" or "tk bí thư")) continue;
                        foreach(var next in sheet.Column(cell.Address.ColumnNumber).CellsUsed().Where(c=>c.Address.RowNumber>cell.Address.RowNumber).Take(2))
                        {
                            if(next.WorksheetRow().IsHidden) continue;
                            var id=Inputs.DisplayText(next);
                            if(System.Text.RegularExpressions.Regex.IsMatch(id,@"^(kekhai|pheduyet)_[a-zA-Z0-9_.-]+$")) ids.Add(id);
                        }
                    }
                    string Unique(string prefix)
                    {
                        var matches=ids.Where(x=>x.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)).ToArray();
                        return matches.Length==1 ? matches[0] : "";
                    }
                    user=Unique("kekhai_"); approver=Unique("pheduyet_");
                }
                if(data==null) throw new Issue("Thiếu hồ sơ 09 biểu.");
                result.Add(new(name,data,user,approver,""));
            }
            catch(Exception ex) { result.Add(new(name,null,"","",ex is Issue ? ex.Message : "Không đọc được Excel.")); }
        }
        if(result.Count==0) throw new Issue("Không có thư mục con.");
        return result;
    }
}
