using System.Security.Cryptography;
using System.Text.RegularExpressions;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using static VTVL.Tools.Evidence;
using Element = FlaUI.Core.AutomationElements.AutomationElement;

namespace VTVL.Tools;

internal sealed partial class Session
{
    Element[] Guard(Entry e)
    {
        var v = View();
        RejectErrors(v);
        if (!Workspace(v)) throw new Issue("Chưa ở màn hình làm việc của Kê khai VTVL.");
        return v;
    }
    void Execute(Entry e, string label)
    {
        Until(v => ActionFor(v,label)!=null,label);
        Invoke(ActionFor(Guard(e),label) ?? throw new Issue("Không tìm thấy đúng nút "+label));
    }
    void SyncFromServer()
    {
        const string label="Cập nhật từ máy chủ";
        Action? submit=null;
        string[] before=[];
        static string[] Messages(Element[] view) => view
            .Where(x=>x.ControlType==ControlType.Text)
            .Select(x=>Exact(Label(x))).Where(SyncEvidence.IsSuccess).ToArray();
        bool Prepare()
        {
            try { return ReadButton(); }
            catch(Exception ex) when(SyncEvidence.Stale(ex)) { return false; }
        }
        bool ReadButton()
        {
            var view=View();
            RejectErrors(view);
            if(!Workspace(view)) return false;
            var button=ActionFor(view,label);
            if(button==null || !button.Patterns.Invoke.IsSupported) return false;
            before=Messages(view);
            var pattern=button.Patterns.Invoke.Pattern;
            submit=()=>pattern.Invoke();
            return true;
        }
        Wait(Prepare,"nút Cập nhật từ máy chủ sẵn sàng");
        token.ThrowIfCancellationRequested();
        try { submit!(); }
        catch(Exception ex) when(SyncEvidence.Stale(ex))
        {
            Step("Nút cập nhật đã thay đổi · chờ kết quả, không bấm lại");
        }
        Until(v=>Workspace(v) && SyncEvidence.HasNew(before,Messages(v)),
            "thông báo cập nhật mới (chưa xác nhận đồng bộ, không bấm lại)",300);
    }
    void ExecuteAndObserve(Entry e, string action, string description, params string[] success)
    {
        Until(v => ActionFor(v,action) != null,action);
        var state = Guard(e);
        if (Has(state,success)) throw new Issue("Có thông báo cũ trước khi thực hiện: " + action + ". Đóng thông báo và đối chiếu lại.");
        Invoke(ActionFor(state,action) ?? throw new Issue("Nút vừa thay đổi: " + action));
        Until(v => Has(v,success),description,300);
    }
    static Element? Tab(Element[] v, string label) => Unique(v.Where(x=> x.ControlType == ControlType.TabItem && Is(x,label)),label);
    static bool Active(Element[] v, string tab)
    {
        var selected = v.Where(x=>x.ControlType==ControlType.TabItem && x.Patterns.SelectionItem.IsSupported &&
            x.Patterns.SelectionItem.Pattern.IsSelected.Value).ToArray();
        return selected.Length == 1 && Is(selected[0],tab) && !Is(selected[0],"B2 tổng hợp");
    }
    void Select(Entry e,string tab)
    {
        Until(v=>Tab(v,tab)!=null,tab);
        var selector = Tab(Guard(e),tab)!;
        Check(selector);
        if (!selector.Patterns.SelectionItem.IsSupported) throw new Issue("Không đọc được trạng thái chọn biểu "+tab);
        selector.Patterns.SelectionItem.Pattern.Select();
        Until(v=>Active(v,tab),"biểu đang chọn: "+tab);
    }
    static int Count(Element[] v, string tab)
    {
        if (!Active(v,tab)) return -1;
        var totals = v.Select(x=>Regex.Match(Label(x),@"^Tất cả\s+(\d+)$")).Where(m=>m.Success).ToList();
        return totals.Count == 1 && int.TryParse(totals[0].Groups[1].Value,out int n) ? n : -1;
    }
    void Remove(Entry e,string tab)
    {
        Step("Kiểm tra biểu "+tab);
        Select(e,tab);
        Until(v=>Count(v,tab)>=0,"tổng số dòng biểu "+tab);
        var v = Guard(e);
        var n = Count(v,tab);
        if (n == 0) { Step(tab+": không có dòng"); return; }
        if (n < 0) throw new Issue("Không đọc được số dòng.");
        var all = Unique(v.Where(x=>x.ControlType==ControlType.CheckBox && Is(x,"Chọn tất cả","Chọn tất cả dòng")), "Chọn tất cả")
            ?? throw new Issue("Không có ô chọn tất cả được định danh tại "+tab);
        Check(all);
        if (!all.Patterns.Toggle.IsSupported) throw new Issue("Không kiểm tra được trạng thái chọn tất cả.");
        if (all.Patterns.Toggle.Pattern.ToggleState.Value == ToggleState.Off) all.Patterns.Toggle.Pattern.Toggle();
        var action = $"Xóa {n} dòng";
        Until(x=>Count(x,tab)==n && ActionFor(x,action)!=null,action+" tại "+tab);
        Step($"{tab}: {action} — chờ xác nhận nếu có");
        var ready = Guard(e);
        if (Count(ready,tab)!=n) throw new Issue("Biểu hoặc số dòng đã thay đổi.");
        Invoke(ActionFor(ready,action) ?? throw new Issue("Nút xóa đã thay đổi."));
        Until(x=>Workspace(x) && Count(x,tab)==0,"biểu "+tab+" còn 0 dòng",180);
    }

    void Import(Entry e)
    {
        Step("Nhập từ Excel");
        Execute(e,"Nhập từ Excel");
        Element? dialog = null;
        Wait(() =>
        {
            dialog = Unique(api.GetDesktop().FindAllChildren(cf=>cf.ByControlType(ControlType.Window)).Concat(
                window.FindAllChildren(cf=>cf.ByControlType(ControlType.Window))).Where(x=>
                x.Properties.ProcessId.ValueOrDefault == pid && Visible(x) && Is(x,"Mở","Open","Chọn tệp Excel","Chọn file Excel")),"hộp mở tệp");
            return dialog != null;
        },"hộp chọn Excel của đúng tiến trình");
        var controls = dialog!.FindAllDescendants().Where(Visible).ToArray();
        var path = Unique(Edits(controls).Where(x=> x.Properties.AutomationId.ValueOrDefault == "1148" ||
            Is(x,"File name:","Tên tệp:","Tên tệp","File name")), "Tên tệp") ?? throw new Issue("Không xác minh được ô tên tệp.");
        Fill(path,e.FileName);
        if (path.Patterns.Value.Pattern.Value.Value != e.FileName) throw new Issue("Đường dẫn đọc lại không khớp.");
        Invoke(ActionFor(controls,"Mở","Open") ?? throw new Issue("Thiếu nút Mở."));
        Step("Kiểm tra kết quả nhập và cảnh báo");
        Until(v=> ActionFor(v,"Tiếp tục kết chuyển")!=null && Has(v,"Số dòng còn lỗi phải sửa","Số dòng còn lỗi phải sửa: 0","0 Số dòng còn lỗi phải sửa"),
            "báo cáo nhập Excel",300);
        var ready = Guard(e);
        bool Zero(Element[] v) => Has(v,"Số dòng còn lỗi phải sửa: 0","0 Số dòng còn lỗi phải sửa") ||
            v.Where(x=>Is(x,"Số dòng còn lỗi phải sửa")).Count(x=> x.Parent!=null &&
                x.Parent.FindAllChildren().Where(Visible).Select(Label).SequenceEqual(new[]{"0","Số dòng còn lỗi phải sửa"}))==1;
        if (!Zero(ready)) throw new Issue("Chưa xác minh số dòng lỗi bằng 0. Không kết chuyển.");
        Ask($"{e.UnitLabel} · {e.Period}\n\nKiểm tra tệp {Path.GetFileName(e.FileName)}, đủ 09 biểu, không có lỗi và đã xem cảnh báo liên kết/công thức. Xác nhận kết chuyển?");
        Step("Kết chuyển dữ liệu");
        ready = Guard(e);
        if (!Zero(ready)) throw new Issue("Kết quả nhập đã thay đổi.");
        ExecuteAndObserve(e,"Tiếp tục kết chuyển","xác nhận kết chuyển","Kết chuyển thành công","Đã kết chuyển dữ liệu vào hồ sơ","Kết chuyển dữ liệu thành công");
    }

    static Dictionary<string,string> History(Element[] v)
    {
        var grid = Unique(v.Where(x=>x.ControlType is ControlType.Table or ControlType.DataGrid &&
            Has(x.FindAllDescendants(),"Mã tra cứu") && Has(x.FindAllDescendants(),"Trạng thái")), "Lịch sử giao nộp")
            ?? throw new Issue("Không đọc được bảng lịch sử; kiểm tra mã tra cứu trực tiếp.");
        var columns = grid.FindAllDescendants(cf=>cf.ByControlType(ControlType.HeaderItem)).Select(Label).ToArray();
        var code = Array.IndexOf(columns,"Mã tra cứu");
        var status = Array.IndexOf(columns,"Trạng thái");
        if (code<0 || status<0 || columns.Distinct().Count()!=columns.Length) throw new Issue("Thiếu tiêu đề lịch sử giao nộp.");
        var history = new Dictionary<string,string>();
        foreach (var row in grid.FindAllDescendants(cf=>cf.ByControlType(ControlType.DataItem)))
        {
            var cells = row.FindAllChildren().Select(Label).ToArray();
            if (cells.Length!=columns.Length || !Regex.IsMatch(cells[code],@"^[\p{L}\d./_-]{3,100}$") ||
                !history.TryAdd(cells[code],cells[status])) throw new Issue("Dòng lịch sử không xác định. Không tự gửi lại.");
        }
        if (history.Count==0 && !Has(v,"Chưa có lần giao nộp nào.","Chưa có lần giao nộp nào"))
            throw new Issue("Chưa xác nhận được lịch sử rỗng.");
        return history;
    }

    void Deliver(Entry e)
    {
        Step("D2 · Kiểm tra toàn bộ dữ liệu");
        Execute(e,"Nhập 09 biểu");
        Select(e,"D2");
        if (!Active(Guard(e),"D2")) throw new Issue("Chưa ở biểu D2.");
        ExecuteAndObserve(e,"Kiểm tra toàn bộ dữ liệu đã kê khai","kết quả kiểm tra toàn bộ",
            "Kiểm tra hoàn tất","Đã kiểm tra toàn bộ dữ liệu","Kiểm tra toàn bộ dữ liệu thành công");
        Step("Đối chiếu điều kiện gửi");
        Execute(e,"Kiểm tra và gửi");
        Until(v=>Has(v,"Không còn lỗi phải sửa") && Has(v,"Hồ sơ đủ điều kiện gửi","Hồ sơ đủ điều kiện giao nộp","Hồ sơ sẵn sàng gửi"),
            "đủ điều kiện giao nộp");
        if (ActionFor(Guard(e),"Gửi dữ liệu lên máy chủ") != null)
        {
            Step("Gửi dữ liệu lên máy chủ");
            ExecuteAndObserve(e,"Gửi dữ liệu lên máy chủ","xác nhận từ máy chủ","Đã gửi dữ liệu lên máy chủ","Gửi dữ liệu thành công");
        }
        Step("Mở lịch sử giao nộp");
        Execute(e,"Giao nộp hồ sơ");
        Until(v=>Has(v,"Lịch sử giao nộp") && ActionFor(v,"Giao nộp hồ sơ kê khai")!=null,"lịch sử và nút giao nộp");
        var before = History(Guard(e));
        Ask($"{e.UnitLabel} · {e.Period}\nGói đối chiếu: {e.Package}\n\nĐã kiểm tra máy chủ và lịch sử, đúng kỳ, đúng đơn vị, chưa nộp phiên bản này. Giao nộp một lần?");
        Step("Giao nộp — chờ mã tra cứu mới");
        var v = Guard(e);
        if (!History(v).OrderBy(x=>x.Key).SequenceEqual(before.OrderBy(x=>x.Key))) throw new Issue("Lịch sử đã thay đổi.");
        Invoke(ActionFor(v,"Giao nộp hồ sơ kê khai") ?? throw new Issue("Mất nút giao nộp."));
        Until(current=>
        {
            if (!Workspace(current) || !Has(current,"Lịch sử giao nộp")) return false;
            var fresh = History(current).Where(x=>!before.ContainsKey(x.Key)).ToArray();
            if (fresh.Length>1) throw new Issue("Có nhiều mã mới. Đối chiếu lịch sử, không gửi lại.");
            if (fresh.Length==0) return false;
            Receipt = fresh[0].Key;
            return fresh[0].Value is "Đã giao nộp" or "Chờ phê duyệt" or "Giao nộp thành công";
        },"một mã tra cứu mới có trạng thái đã nộp",300);
        Step("Kiểm tra mã tra cứu mới");
        Ask($"Đối chiếu lịch sử: {e.UnitLabel} · {e.Period}\nMã mới: {Receipt}\nĐúng người giao nộp, thời điểm, phiên bản và trạng thái trên máy chủ?");
    }

    internal void Run(Entry e)
    {
        Receipt = "";
        Step("Đối chiếu lại tệp trước khi chạy");
        using var source = File.OpenRead(e.FileName);
        if (Convert.ToHexString(SHA256.HashData(source)) != e.Hash) throw new Issue("Excel đã thay đổi. Chọn lại danh sách.");
        if (e.Warning!="") Ask($"{e.UnitLabel}\n{e.Warning}\nĐã kiểm tra các cảnh báo và muốn tiếp tục?");
        Attach();
        Step("Đăng nhập");
        Login(e,e.Secret);
        Until(v=>Workspace(v),"màn hình làm việc sau khi đăng nhập");
        Step("Đồng bộ dữ liệu");
        Execute(e,"Đồng bộ dữ liệu");
        Step("Cập nhật từ máy chủ");
        SyncFromServer();
        Step("Mở Nhập 09 biểu");
        Execute(e,"Nhập 09 biểu");
        Until(v=>Tab(v,"D2")!=null,"danh sách biểu");
        var tabs = Guard(e).Where(x=>x.ControlType==ControlType.TabItem).Select(Label).Reverse().ToArray();
        if (!tabs.SequenceEqual(Tabs.Take(5).Append("B2 tổng hợp").Concat(Tabs.Skip(5))))
            throw new Issue("Thứ tự biểu không khớp hướng dẫn. Không xóa.");
        Step("Đối chiếu trước khi xóa");
        Ask($"{e.UnitLabel} · {e.Period}\nTệp: {e.FileName}\n\nĐã kiểm tra tệp đúng đơn vị, hồ sơ đã trả lại, đã đồng bộ và có bản sao lưu?\nThứ tự xóa: {string.Join(" → ",Tabs)}.\nGiữ B2 tổng hợp. Chỉ xác nhận nếu đúng toàn bộ.");
        foreach (var tab in Tabs) Remove(e,tab);
        Import(e);
        Deliver(e);
        Logout();
    }
}
