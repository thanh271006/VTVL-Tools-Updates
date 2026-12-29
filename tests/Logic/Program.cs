using VTVL.Tools;
using VTVL.Update;
using ClosedXML.Excel;

var folder=Directory.CreateTempSubdirectory("vtvl-qa").FullName;
var source=Path.Combine(folder,"list.csv");
int count=0;
void Assert(bool test,string name)
{
    if (!test) throw new Exception(name);
    count++;
    Console.WriteLine("PASS "+name);
}
void Reject(Action action,string name)
{
    try { action(); }
    catch (Exception e) when(e is Issue or InvalidDataException) { Assert(true,name); return; }
    throw new Exception("Accepted "+name);
}
List<Entry> Read(string csv,bool batch=false)
{
    File.WriteAllText(source,csv);
    return Inputs.Read(source,batch);
}
try
{
    var target=new LoginWindow(1,24,100,"/apps/official.exe",false,false);
    var browser=target with { KnownTitle=true, File="/apps/chrome.exe" };
    Assert(LoginWindow.Recognizes("Kê khai VTVL".Normalize(System.Text.NormalizationForm.FormD)) &&
        LoginWindow.Recognizes(LoginWindow.Heading),"app caption and banner recognized");
    Reject(()=>LoginWindow.Select([browser,target],null),"no browser or unknown automatic selection");
    Assert(LoginWindow.Select([browser,target],target.File.ToUpperInvariant())==target,"selected app with custom caption");
    Reject(()=>LoginWindow.Select([target with {KnownTitle=true}],"/other/official.exe"),"never fall back to another path");
    Reject(()=>LoginWindow.Select([target,target with {Handle=2}],target.File),"two windows");
    var main = target with { Pid=1240, Handle=1378004, KnownTitle=true };
    var tao = main with { Handle=1771214, KnownTitle=false };
    var sample = new[] { (main,"Tauri Window",LoginWindow.Heading), (tao,"Tao Thread Event Target","") };
    var surfaces = sample.Where(x=>!LoginWindow.IsEventTarget(x.Item2,x.Item3)).Select(x=>x.Item1);
    Assert(LoginWindow.Select(surfaces,main.File)==main,"Tauri with visible Tao event target");
    Reject(()=>LoginWindow.Select(surfaces.Append(main with {Handle=3}),main.File),"two real Tauri windows");
    Assert(!LoginWindow.IsEventTarget("Tauri Window","") && !LoginWindow.IsEventTarget("Tao Thread Event Target","Other"),"keep unrelated windows");
    Reject(()=>LoginWindow.Select([target with {Minimized=true}],target.File),"minimized");
    target.CheckLogin(true,2,1,1,0,true,true);
    Reject(()=>target.CheckLogin(false,2,1,1,0,true,true),"anonymous login form");
    Reject(()=>target.CheckLogin(true,2,1,1,1,true,true),"mixed process form");
    Reject(()=>target.CheckLogin(true,2,0,1,0,true,true),"no password field");
    Reject(()=>target.CheckLogin(true,2,1,1,0,false,true),"read-only fields");
    Reject(()=>target.CheckLogin(true,2,1,1,0,true,false),"unsupported login button");
    const string header="unit_code,username,temporary_password,new_password\n";
    var csv=header+"001,\"a,b\",  temp x  ,test1\n";
    var row=Read(csv).Single();
    Assert(row.Code=="001" && row.User=="a,b" && row.Secret=="  temp x  ","leading zero, CSV quotes, literal spaces");
    Reject(()=>Read(csv+"002,,,new\n"),"missing user");
    Reject(()=>Read(csv+"002,\"A,B\",old,new\n"),"duplicate account");
    Reject(()=>Read(csv+"002,u,old,test1\n"),"reused target");
    Reject(()=>Read(header+"001,x,\"open,pass\n"),"invalid CSV");
    Reject(()=>Read("username,user,password\n1,2,3\n"),"ambiguous columns");
    var xlsx=Path.Combine(folder,"target.xlsx");
    using(var book=new XLWorkbook())
    {
        var hidden=book.AddWorksheet("Old");
        var sheet=book.AddWorksheet("Current");
        hidden.Hide();
        hidden.Cell("A1").Value="ignore";
        sheet.Cell("A1").Value="username";
        sheet.Cell("B1").Value="temporary_password";
        sheet.Cell("A2").Value=1;
        sheet.Cell("A2").Style.NumberFormat.Format="000";
        sheet.Cell("B2").Value="unittest";
        book.SaveAs(xlsx);
        Assert(Inputs.Read(xlsx,false)[0].User=="001","visible worksheet and formatted code");
        sheet.Cell("A4").Value="XA01";sheet.Cell("B4").Value="Đơn vị A";sheet.Cell("C4").Value="Kỳ 1";
        book.SaveAs(xlsx);
    }
    var batch="unit_code,unit_name,username,password,input_file,period\nXA01,Đơn vị A,account,x,target.xlsx,Kỳ 1\n";
    Assert(Read(batch,true)[0].Hash.Length==64,"relative input and SHA");
    var minimal=batch.Replace("unit_name,","").Replace("Đơn vị A,","");
    Assert(Read(minimal,true).Single().Code=="XA01","batch without name column");
    Assert(Read(batch.Replace("Đơn vị A",""),true).Single().Name=="","blank name allowed");
    Assert(Read(batch.Replace("Đơn vị A","Nhãn khác"),true).Single().Name=="Nhãn khác","mismatched name display only");
    Reject(()=>Read(minimal.Replace("XA01",""),true),"missing code still blocked");
    Reject(()=>Read(minimal.Replace("Kỳ 1","Kỳ 2"),true),"mismatched period without name");
    Assert(Read("username,temporary_password,new_password\nqa_a,old,new1\nqa_b,old,new2\n").Count==2,"password list without unit names");
    Reject(()=>Read(batch.Replace("Kỳ 1","Kỳ 2"),true),"wrong period");
    Reject(()=>Read(batch.Replace("XA01","XA010"),true),"near-match code");
    Reject(()=>Read(batch.Replace("Kỳ 1","Kỳ_1"),true),"literal underscore in identifiers");
    Reject(()=>Read(batch.Replace("target","absent"),true),"missing input");
    Reject(()=>Read(batch+batch.Split('\n')[1].Replace("account","other"),true),"duplicate unit");
    var report=new Audit(folder);
    report.Write(row with {Name="  =1+1"},DateTimeOffset.Now.AddMinutes(-65),"Đã dừng","QA","x","TESTCODE",true);
    string file=File.ReadAllText(report.Csv),logs=File.ReadAllText(report.Events);
    Assert(!new[]{row.Secret,row.NewSecret}.Any(word=>(file+logs).Contains(word)),"no passwords in reports");
    Assert(file.Contains("'  =1+1") && file.Contains("TESTCODE") && logs.Contains("\"seconds\":390"),"formula guard, receipt, duration >1 hour");
    Assert(report.Csv!=new Audit(folder).Csv,"independent runs");
    Assert(!Evidence.Tabs.Contains("B2 tổng hợp") && Evidence.Tabs.Contains("B2 chi tiết"),"exclude aggregate B2");
    Assert(Evidence.Blocked("Hồ sơ chưa gửi được") && !Evidence.Blocked("Không còn lỗi phải sửa"),"validation conflict");
    const string rejected = "Tên đăng nhập hoặc mật khẩu không đúng.";
    Assert(Evidence.AuthenticationError(rejected,true)!.Contains("chưa gửi"),"existing error before input");
    Assert(Evidence.AuthenticationError(rejected,false) == "VTVL báo tên đăng nhập hoặc mật khẩu không đúng.","invalid credentials do not imply lockout");
    Assert(Evidence.AuthenticationError("Tài khoản bị khóa",false)!.Contains("bị khóa"),"explicit lockout");
    var conf=UpdateService.Settings("app-batch");
    var manifest=new UpdateManifest("0.2.1","https://github.com/thanh271006/VTVL-Tools-Updates/releases/download/v0.2.1/VTVLAppBatchTool-Setup.exe",new string('0',64),"");
    UpdateService.Validate(manifest,conf);
    Reject(()=>UpdateService.Validate(manifest with {Version="bad"},conf),"broken version");
    Reject(()=>UpdateService.Validate(manifest with {Sha256="abc"},conf),"short hash");
    Reject(()=>UpdateService.Validate(manifest,UpdateService.Settings("password-reset")),"wrong installer");
    Reject(()=>UpdateService.Validate(manifest with {InstallerUrl="http://example.invalid/tool.exe"},conf),"untrusted source");
    var client = new UpdateService(new HttpClient(new Fixture()));
    try { await client.DownloadAndVerifyAsync(manifest,"app-batch",folder); throw new Exception("wrong hash accepted"); }
    catch(InvalidDataException){ Assert(!Directory.EnumerateFiles(folder,"*.exe",SearchOption.AllDirectories).Any(),"mismatched payload discarded"); }
    const string example="Ha_Noi_CP-T01X00000.00.U001_Don_Vi.xlsx";
    Assert(Dossier.CodeFromFile(example)=="CP-T01X00000.00.U001","code in filename");
    Reject(()=>Dossier.CodeFromFile("missing.xlsx"),"missing code");
    Reject(()=>Dossier.CodeFromFile(example+"_"+example),"ambiguous code");
    Reject(()=>Dossier.CodeFromFile(example.Replace("001","0010")),"reject partial file code");
    Assert(Dossier.Detect(xlsx)==null,"keep ordinary list path");
    var root=Directory.CreateDirectory(Path.Combine(folder,"pairs")).FullName;
    var unit=Directory.CreateDirectory(Path.Combine(root,"B")).FullName;
    Directory.CreateDirectory(Path.Combine(root,"A"));
    using(var wb=new XLWorkbook())
    {
        foreach(var (sheet,key) in new[]{("1. A1_NhiemVu","Mã nhiệm vụ"),("2. A2_CongViec","Mã công việc"),("3. B1_KhoiLuong","Mã công việc"),("4. B2_CT_TacDong","Mã công việc"),("6. C1_VTVL","Mã VTVL"),("7. C2_NangLuc","Mã VTVL"),("8. C3_NhuCau","Mã VTVL"),("9. D1_NhanLuc","Mã nguồn lực"),("DU_BAO_5_NAM","Mã VTVL"),("10. D2_PhuongAn","Mã VTVL")})
        {
            var tab=wb.AddWorksheet(sheet);
            tab.Cell("A2").Value="A • "+key;
            tab.Cell("A3").Value="demo";
            tab.Cell("E2").Value="E • Kỳ";
            tab.Cell("E3").Value="01/10/2025–30/09/2026";
        }
        wb.SaveAs(Path.Combine(unit,"CP-T01X00000.00.U001.xlsx"));
    }
    File.WriteAllText(Path.Combine(unit,"test.txt"),"Tài khoản nhập liệu: kekhai_demo\nmk: secret-test\nTài khoản Bí thư: pheduyet_demo");
    var oldSync="14:55 · ĐÃ CẬP NHẬT TỪ MÁY CHỦ, KHÔNG CÓ THAY ĐỔI";
    Assert(!SyncEvidence.HasNew([oldSync],[oldSync]),"ignore previous sync");
    Assert(SyncEvidence.HasNew([oldSync],["14:57 · ĐÃ CẬP NHẬT TỪ MÁY CHỦ, KHÔNG CÓ THAY ĐỔI"]),"fresh sync");
    Assert(!SyncEvidence.HasNew([],["ĐÃ GỬI HẾT LÊN MÁY CHỦ"]),"upload is not download");
    Assert(SyncEvidence.Stale(new System.Runtime.InteropServices.COMException("",unchecked((int)0x80040201))),"stale UIA");
    var pairs=FolderItem.Scan(root);
    Assert(pairs.Count==2 && pairs[0].Data==null && pairs[1].Data!=null,"isolate invalid folder");
    Assert(pairs[1].Approver=="pheduyet_demo" && pairs[1].User=="kekhai_demo" && !pairs[1].ToString().Contains("secret-test"),"separate portal role");
    if(args.Length==1)
    {
        var path=Path.GetFullPath(args[0]);
        var bytes=System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path));
        var data=Dossier.Detect(path) ?? throw new Exception("dossier not detected");
        Assert(data.A1Rows==34 && data.Name!="" && data.Period=="01/10/2025–30/09/2026","reference A1 rows and period");
        Assert(data.Warning=="","reference dossier with differing D1 name needs no confirmation");
        Assert(data.Hash==Convert.ToHexString(bytes),"dossier digest");
        var item=data.Bind(data.Code,"kekhai_test","qa-only",false);
        Assert(item.FileName==path && item.Name==data.Name && item.Hash==data.Hash,"direct input without intermediate list");
        Reject(()=>data.Bind(data.Code+"0","kekhai_test","qa-only",true),"wrong manual code");
        Reject(()=>data.Bind(data.Code,"pheduyet_demo","qa-only",true),"wrong role");
        var warned=data with {Warning="Biểu thiếu dữ liệu"};
        Reject(()=>warned.Bind(data.Code,"kekhai_test","qa-only",false),"other warnings still require review");
        using var stream=File.OpenRead(path);
        using var reference=Inputs.Open(stream);
        var a1=reference.Worksheet("1. A1_NhiemVu");
        a1.Cell("C4").Value="Tên khác";
        Assert(Dossier.Inspect(path,stream,reference).Warning=="","A1 names may vary");
        a1.Range("C2:C36").Clear();
        reference.Worksheet("9. D1_NhanLuc").Range("G2:G15").Clear();
        var nameless=Dossier.Inspect(path,stream,reference);
        Assert(nameless.Name=="" && nameless.Period==data.Period && nameless.Code==data.Code,"nameless A1 and D1");
        a1.Cell("E4").Value="01/10/2026–30/09/2027";
        Reject(()=>Dossier.Inspect(path,stream,reference),"conflicting A1 periods still blocked");
        Reject(()=>data.Bind(data.Code,"kekhai_test","",true),"empty password");
        Assert(bytes.SequenceEqual(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))),"original intact");
    }
    Console.WriteLine($"{count} checks passed");
}
finally { Directory.Delete(folder,true); }
sealed class Fixture : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage msg,CancellationToken token)
        =>Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) {Content=new StringContent("test bytes")});
}
