using System.Diagnostics;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using VTVL.Update;

namespace VTVL.Tools;

internal sealed class Dashboard : Form
{
    readonly WebView2 web = new() { Dock = DockStyle.Fill };
    readonly string home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Tool.Key);
    readonly string version = typeof(Dashboard).Assembly.GetName().Version!.ToString(3);
    readonly string page = new Uri(Path.Combine(AppContext.BaseDirectory,"ui","index.html")).AbsoluteUri+
        (Tool.Batch?"?mode=batch":"?mode=password");
    CancellationTokenSource? running;
    bool busy, updating, ready;
    List<Entry> list = [];
    Dossier? dossier, preview;
    LoginWindow? checkedWindow;
    bool needsCheck;
    Audit? report;
    string inputPath="", inputHash="";
    public Dashboard()
    {
        Text = "VTVL | "+Tool.Title+" · "+version;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(540,460);
        var area = Screen.PrimaryScreen!.WorkingArea;
        Size = new Size(Math.Min(area.Width,1440),Math.Min(area.Height,940));
        Controls.Add(web);
        Shown += async (_,_) => await Open();
        FormClosing += (_,e) =>
        {
            if (busy && !updating) { e.Cancel = true; Stop(); }
        };
    }
    async Task Open()
    {
        try
        {
            foreach (var f in new[]{"index.html","app.js","styles.css","logo.png"})
                if (!File.Exists(Path.Combine(AppContext.BaseDirectory,"ui",f))) throw new Issue("Thiếu tệp giao diện "+f+". Cài lại trọn bộ.");
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(home,"WebView2"));
            await web.EnsureCoreWebView2Async(env);
            var core = web.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsPasswordAutosaveEnabled = false;
            core.Settings.IsGeneralAutofillEnabled = false;
            core.NewWindowRequested += (_,e) => e.Handled = true;
            core.NavigationStarting += (_,e) => e.Cancel = e.Uri != page || ready;
            core.NavigationCompleted += (_,e) => { if (!e.IsSuccess && !ready) Fatal(new Issue("Không tải được trang giao diện.")); };
            core.ProcessFailed += (_,_) => { Stop(); Fatal(new Issue("Giao diện gặp lỗi. Kiểm tra nhật ký trước khi mở lại.")); };
            core.WebMessageReceived += Receive;
            core.Navigate(page);
            await Task.Delay(15000);
            if (!ready && !IsDisposed) Fatal(new Issue("Giao diện không phản hồi trong 15 giây."));
        }
        catch(Exception ex) { Fatal(ex); }
    }
    void Fatal(Exception ex)
    {
        StartupDiagnostics.Write(ex,Tool.Key);
        MessageBox.Show(this,(ex is Issue ? ex.Message : "Kiểm tra Microsoft Edge WebView2 Runtime và quyền ghi dữ liệu.")+
            "\nNhật ký: "+StartupDiagnostics.PathFor(Tool.Key),"Không thể mở VTVL");
        Close();
    }
    void Post(string type, object? data = null)
    {
        if (IsDisposed || !ready) return;
        if (InvokeRequired) { Invoke(()=>Post(type,data)); return; }
        web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new {type,data}));
    }
    void Status(string text,string tone="ready")
    {
        if (needsCheck && tone=="ready")
        {
            Log(text);
            text="Cần kiểm tra cửa sổ";
            tone="bad";
        }
        Post("status",new {text,tone});
    }
    void Log(string line) => Post("log",new {text=$"[{DateTime.Now:HH:mm:ss}] {line}"});
    void State() => Post("state",new {busy,needsCheck,canStop=running is { IsCancellationRequested:false },
        loaded=list.Count>0 || dossier!=null,hasReport=report!=null,needsPassword=!Tool.Batch && list.Count==1 && list[0].NewSecret=="",version});
    void Stop()
    {
        if (running==null) return;
        running.Cancel();
        Status("Đang dừng","busy");
        State();
    }
    bool Confirm(string question) => (bool)Invoke(new Func<bool>(() => running?.IsCancellationRequested==false &&
        MessageBox.Show(this,question,"VTVL · Xác nhận",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes));
    static string Error(Exception e) => e switch {
        Issue => e.Message,
        OperationCanceledException => "Đã hủy hoặc hết thời gian chờ.",
        IOException => "Không đọc/ghi được tệp. Kiểm tra quyền, dung lượng và tệp đang mở.",
        _ => $"Không thực hiện được ({e.GetType().Name}, 0x{e.HResult:X8}). Kiểm tra đúng tệp, màn hình và kết nối."
    };

    async void Receive(object? sender,CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (e.Source!=page) return;
        using var doc = JsonDocument.Parse(e.WebMessageAsJson);
        var root = doc.RootElement;
        var type = root.GetProperty("type").GetString();
        if (type=="ready") { ready=true; State(); Status("Chờ chọn tệp"); return; }
        if (type=="stop") { Stop(); return; }
        if (!ready || busy) return;
        busy=true;
        try
        {
            State();
            switch (type)
            {
                case "checkWindow": await CheckWindow(); break;
                case "chooseFile": await Browse(); break;
                case "start":
                    if (needsCheck) throw new Issue("Kiểm tra lại cửa sổ Kê khai VTVL trước khi chạy.");
                    string Input(string key) => root.TryGetProperty(key,out var value) && value.ValueKind==JsonValueKind.String ? value.GetString()??"" : "";
                    if (Tool.Batch && dossier is { } current)
                    {
                        var entry=current.Bind(Input("unitCode"),Input("username"),Input("unitPassword"),
                            root.TryGetProperty("reviewed",out var flag) && flag.ValueKind==JsonValueKind.True);
                        list=[entry];
                    }
                    await Run(Input("password"));
                    break;
                case "copyWeb" when Tool.Batch && preview!=null:
                    if (!root.TryGetProperty("unitCode",out var supplied) ||
                        !preview.Code.Equals(supplied.GetString()?.Trim(),StringComparison.OrdinalIgnoreCase))
                        throw new Issue("Đối chiếu mã đơn vị trước khi sao chép.");
                    Clipboard.SetText(JsonSerializer.Serialize(new {
                        unit_code=preview.Code,unit_name=preview.Name,period=preview.Period
                    }));
                    Post("copied"); Log("Đã sao chép mã, tên và kỳ để dán vào tiện ích Chrome.");
                    break;
                case "export" when report!=null:
                    using (var save = new SaveFileDialog { Filter="Báo cáo CSV|*.csv",FileName=Path.GetFileName(report.Csv) })
                    {
                        if (save.ShowDialog(this)==DialogResult.OK) { File.Copy(report.Csv,save.FileName,true); Log("Đã xuất báo cáo CSV."); }
                    }
                    break;
                case "update": await Upgrade(); break;
            }
        }
        catch(Exception ex)
        {
            Status("Cần kiểm tra","bad"); Log(Error(ex));
            MessageBox.Show(this,Error(ex),"VTVL · Cần kiểm tra",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
        finally
        {
            busy=false;
            if (!IsDisposed) State();
        }
    }
    async Task CheckWindow()
    {
        using var dlg = new OpenFileDialog {
            Title="Chọn lối tắt Kê khai VTVL hoặc tệp chương trình đang mở",
            InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Filter="Ứng dụng Windows (*.exe)|*.exe", DereferenceLinks=true,CheckFileExists=true
        };
        if (dlg.ShowDialog(this)!=DialogResult.OK) return;
        checkedWindow=null;
        needsCheck=true;
        var path=dlg.FileName;
        using var cts=new CancellationTokenSource();
        running=cts;
        Status("Đang kiểm tra cửa sổ","busy");
        State();
        string message;
        try
        {
            if (!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) || LoginWindow.Excluded(path))
                throw new Issue("Chọn đúng lối tắt Kê khai VTVL hoặc tệp .exe của phần mềm nhập liệu.");
            using var gate=new Semaphore(1,1,@"Local\VTVL-Tools-Work");
            if (!gate.WaitOne(0)) throw new Issue("Một công cụ VTVL khác đang chạy.");
            try
            {
                var match=await Task.Run(()=>{
                    using var session=new Session(cts.Token,Log,Confirm);
                    return session.InspectLogin(path);
                });
                cts.Token.ThrowIfCancellationRequested();
                checkedWindow=match;
                needsCheck=false;
                message="Đã nhận diện 2 ô nhập và nút Đăng nhập. Chưa nhập dữ liệu. Giữ nguyên cửa sổ này.";
                Status("Đã nhận diện cửa sổ");
            }
            finally { gate.Release(); }
        }
        catch(Exception ex)
        {
            message=Error(ex);
            Status("Cần kiểm tra cửa sổ","bad");
        }
        finally { running=null; }
        Post("windowCheck",new {ok=!needsCheck,message});
        Log(message);
    }
    static string Digest(Stream file)
    {
        file.Position=0;
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(file));
    }
    async Task Browse()
    {
        if (Tool.Batch)
        {
            using var folder = new FolderBrowserDialog { Description = "Chọn thư mục chứa các thư mục con Excel" };
            if (folder.ShowDialog(this)!=DialogResult.OK) return;
            list.Clear(); report=null; preview=dossier=null; Post("clear"); Status("Đang đọc thư mục","busy"); State();
            inputPath=folder.SelectedPath;
            list=await Task.Run(()=>Inputs.ReadFolder(inputPath));
            Post("file",new {name=Path.GetFileName(inputPath),count=list.Count}); Status("Đã đọc thư mục"); Log($"Đã đọc {list.Count} thư mục con. Mở phần mềm nhập liệu tại màn đăng nhập."); return;
        }
        using var dlg = new OpenFileDialog { Filter=Tool.Batch?"Hồ sơ Excel hoặc danh sách|*.xlsx;*.xlsm;*.csv":"Danh sách Excel, CSV|*.xlsx;*.xlsm;*.csv",CheckFileExists=true };
        if (dlg.ShowDialog(this)!=DialogResult.OK) return;
        list.Clear();
        report=null;
        preview=dossier=null;
        Post("clear");
        Status("Đang kiểm tra tệp","busy");
        State();
        inputPath=dlg.FileName;
        if (Tool.Batch)
        {
            dossier=await Task.Run(()=>Dossier.Detect(inputPath));
            if (dossier is { } parsed)
            {
                preview=parsed;
                inputHash=parsed.Hash;
                Post("file",new {name=Path.GetFileName(inputPath),count=1});
                Post("dossier",new {code=parsed.Code,name=parsed.Name,period=parsed.Period,rows=parsed.A1Rows,warning=parsed.Warning});
                Status("Đã đọc hồ sơ");
                Log($"Đã đọc A1: {parsed.A1Rows} dòng. Chưa đăng nhập hoặc thay đổi dữ liệu.");
                return;
            }
        }
        list=await Task.Run(()=>
        {
            using var stream=File.OpenRead(inputPath);
            var entries=Inputs.Read(inputPath,Tool.Batch);
            if (!Tool.Batch && entries.Count>1 && entries.Any(e=>e.NewSecret==""))
                throw new Issue("Đổi nhiều tài khoản cần cột new_password riêng từng dòng.");
            inputHash=Digest(stream);
            return entries;
        });
        Post("file",new {name=Path.GetFileName(inputPath),count=list.Count});
        foreach(var row in list.Where(x=>x.Warning!="")) Log($"Dòng {row.Row} · {row.Code}: {row.Warning}");
        Status("Đã kiểm tra tệp");
        Log($"Đã kiểm tra {list.Count} dòng. Mở phần mềm nhập liệu tại màn đăng nhập.");
    }
    async Task Run(string password)
    {
        if (list.Count==0) throw new Issue("Chọn lại danh sách trước khi bắt đầu.");
        if (!Tool.Batch && list.Count==1 && list[0].NewSecret=="")
        {
            if (string.IsNullOrWhiteSpace(password) || password==list[0].Secret || password.Any(char.IsControl))
                throw new Issue("Nhập mật khẩu mới, khác mật khẩu tạm.");
            list[0]=list[0] with {NewSecret=password};
        }
        using var cts=new CancellationTokenSource();
        running=cts;
        State();
        Status("Đang xử lý","busy");
        try
        {
            using var file=File.OpenRead(inputPath);
            if (await Task.Run(()=>Digest(file))!=inputHash) throw new Issue("Tệp đã thay đổi. Chọn lại tệp để kiểm tra từ đầu.");
            report=new Audit(Path.Combine(home,"logs"));
            Log("Nhật ký: "+report.Events);
            using var gate=new Semaphore(1,1,@"Local\VTVL-Tools-Work");
            if (!gate.WaitOne(0)) throw new Issue("Một công cụ VTVL khác đang chạy.");
            try { await Task.Run(()=>ProcessList(report,cts.Token)); }
            finally { gate.Release(); }
        }
        finally
        {
            running=null;
            list.Clear();
            dossier=null;
        }
    }

    void ProcessList(Audit audit,CancellationToken token)
    {
        int done=0;
        foreach (var entry in list)
        {
            if (token.IsCancellationRequested) { Status("Đã dừng","bad"); return; }
            var start=DateTimeOffset.Now;
            string step="Khởi tạo", message="", result="Cần kiểm tra";
            bool ok=false;
            void Progress(string name)
            {
                step=name;
                audit.Write(entry,start,"Đang xử lý",step,"","",false);
                Log($"Dòng {entry.Row} · {entry.Code} · {step}");
                Post("metrics",new {metricCurrent=$"{done+1}/{list.Count}",metricCurrentNote=$"{entry.Code} · {step}"});
            }
            using var session = new Session(token, Progress, Confirm, checkedWindow);
            try
            {
                Progress(step);
                session.Run(entry);
                ok=true;
                result="Thành công";
                message=Tool.Batch?"Đã đối chiếu lịch sử và đăng xuất.":"Đã xác minh mật khẩu mới và đăng xuất.";
            }
            catch(OperationCanceledException) { result="Đã dừng"; message="Kiểm tra trạng thái thực tế. Thao tác đã gửi không thể thu hồi bằng nút Dừng."; }
            catch(Exception ex) { message=Error(ex); }
            if (session.Receipt!="") message+=" Mã tra cứu: "+session.Receipt;
            if (!ok) message+=" Không tự chạy lại.";
            audit.Write(entry,start,result,step,message,session.Receipt,true);
            Post("row",new {code=entry.Code,name=Tool.Batch?entry.Name:entry.User,status=result,tone=ok?"success":"failed",step,
                line=entry.Row,message});
            Log($"Dòng {entry.Row} · {result} · {message}");
            if (ok) done++;
            Post("metrics",new {metricSuccess=done,metricFailed=ok?0:1,metricCurrent=$"{done}/{list.Count}",metricCurrentNote=ok?"Đã xác minh":step});
            if (!ok)
            {
                Status($"Lỗi dòng {entry.Row} · chuyển dòng tiếp theo","bad");
                Log($"Bỏ qua dòng {entry.Row}, tiếp tục {list.Count-done-1} dòng còn lại. Xem nhật ký trước khi chạy lại.");
            }
        }
        Status(done == list.Count ? "Đã xác minh toàn bộ" : $"Đã chạy hết danh sách · thành công {done}/{list.Count}", done == list.Count ? "ready" : "bad");
    }

    async Task Upgrade()
    {
        Status("Đang kiểm tra","busy");
        using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var updates=new UpdateService();
        var check=await updates.CheckAsync(version,Tool.Feed,timeout.Token);
        if (!check.Available) { Status("Không có bản mới"); Log(check.Message); return; }
        if (MessageBox.Show(this,$"Cài bản {check.LatestVersion}? Ứng dụng sẽ đóng. Mở lại từ lối tắt sau khi cài.",
            "Cập nhật VTVL",MessageBoxButtons.YesNo)!=DialogResult.Yes) { Status("Đã hủy cập nhật"); return; }
        Status("Đang tải bộ cài","busy");
        var path=await updates.DownloadAndVerifyAsync(check.Manifest!,Tool.Feed,Path.Combine(home,"updates"),token:timeout.Token);
        if (Process.Start(new ProcessStartInfo(path){UseShellExecute=true})==null) throw new Issue("Không mở được bộ cài.");
        updating=true;
        Close();
    }
}
