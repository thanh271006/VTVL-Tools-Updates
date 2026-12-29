#if BATCH_PORTAL
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Text.Json;

namespace VTVL.Tools;

internal sealed class Portal : Form
{
    const string PortalSite="https://kekhaivtvl.dcs.vn";
    readonly WebView2 browser=new(){Dock=DockStyle.Fill};
    readonly Label note=new(){Dock=DockStyle.Top,Height=44,TextAlign=ContentAlignment.MiddleLeft,Text="Đang mở cổng…"};
    readonly System.Windows.Forms.Timer timer=new(){Interval=1500};
    bool reading;
    string script="";
    int generation;
    public Portal(Dossier dossier,string home)
    {
        Text=$"Cổng Bí thư  |  {dossier.Code}  ·  {dossier.Period}";
        WindowState=FormWindowState.Maximized;
        Controls.Add(browser);
        Controls.Add(note);
        timer.Tick+=async (_,_)=>await Scan();
        FormClosed+=(_,_)=>timer.Dispose();
        Shown+=async (_,_)=>{
            try {
                using var stream=typeof(Portal).Assembly.GetManifestResourceStream("portal.js")!;
                using var reader=new StreamReader(stream);
                script="("+reader.ReadToEnd()+")("+JsonSerializer.Serialize(new {code=dossier.Code,period=dossier.Period,auto=true,reason="Đề nghị đơn vị rà soát, chỉnh sửa và kê khai lại hồ sơ."})+")";
                var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(home,"Portal"));
                if(IsDisposed)return;
                await browser.EnsureCoreWebView2Async(env);
                if(IsDisposed)return;
                var core=browser.CoreWebView2;
                core.Settings.IsWebMessageEnabled=false;
                core.Settings.AreHostObjectsAllowed=false;
                core.Settings.IsPasswordAutosaveEnabled=false;
                core.NewWindowRequested+=(_,e)=>e.Handled=true;
                core.NavigationStarting+=(_,e)=>{
                    generation++; timer.Stop();
                    e.Cancel=!Allowed(e.Uri);
                    note.Text=e.Cancel?"Liên kết ngoài cổng. Dùng nút Chrome nếu cần SSO.":"Đang tải trang…";
                };
                core.NavigationCompleted+=(_,e)=>{
                    if(IsDisposed)return;
                    if(e.IsSuccess && Allowed(core.Source)) timer.Start();
                    else note.Text="Không mở được trang. Đóng cửa sổ và mở bằng Chrome.";
                };
                core.Navigate(PortalSite+"/");
            } catch { if(!IsDisposed) note.Text="Không mở được WebView2. Dùng nút mở Chrome."; }
        };
    }
    static bool Allowed(string url)=>Uri.TryCreate(url,UriKind.Absolute,out var uri) && uri.GetLeftPart(UriPartial.Authority)==PortalSite;
    async Task Scan()
    {
        if(reading || IsDisposed || !Allowed(browser.Source?.AbsoluteUri??""))return;
        reading=true;
        int current=generation;
        try {
            var state=await browser.ExecuteScriptAsync(script);
            if(IsDisposed || current!=generation)return;
            note.Text=JsonSerializer.Deserialize<string>(state) switch {
                "login"=>"Đăng nhập tài khoản Bí thư trên cổng rồi mở danh sách hồ sơ.",
                "dialog"=>"Đang mở hộp thoại. Kiểm tra thông tin và quyết định trực tiếp trên cổng.",
                "found"=>"Đã đánh dấu một dòng khớp mã và kỳ trên trang này. Kiểm tra nhóm và phiên bản trước khi thao tác.",
                "already-returned"=>"Hồ sơ đã ở trạng thái trả lại/yêu cầu bổ sung · bỏ qua, không trả lại lần hai.",
                "multiple"=>"Có nhiều hồ sơ khớp. Lọc theo nhóm và phiên bản.",
                _=>"Mở danh sách hồ sơ có cột Mã đơn vị và Kỳ. Chưa thấy dòng khớp trên trang này."
            };
        } catch { if(!IsDisposed)note.Text="Chưa đọc được bảng. Đang chờ trang tải."; }
        finally { reading=false; }
    }
}
#endif
