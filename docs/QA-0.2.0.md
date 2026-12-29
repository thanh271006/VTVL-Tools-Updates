# Biên bản QA VTVL · 0.1.10 → 0.2.0

**Kết luận: chưa nghiệm thu cho vận hành thật.** Gói 0.2.0 là bản thử có giám sát, có thay đổi hành vi và mẫu đầu vào. Không có kiểm thử đầu cuối bằng phần mềm nhập liệu Windows hay cổng thật. Không đăng nhập, không đổi mật khẩu thật, không xóa, phê duyệt hoặc giao nộp hồ sơ thật. Không đẩy Git hay cập nhật kênh phát hành.

## 1. Nguồn và mục tiêu

- Phạm vi: yêu cầu 15 bước trong cuộc trao đổi 28/12 lúc 16:27:56; yêu cầu tách web và ứng dụng 16:36:33–46, ưu tiên ứng dụng, web có thể làm tay. Các yêu cầu tiếp theo: công cụ đổi mật khẩu riêng, hai EXE Windows, Chrome Win/Mac, tiếng Việt, cập nhật từ GitHub, báo cáo lỗi và giao diện thống nhất.
- A: “Hướng dẫn xóa dữ liệu được trả lại để kê khai lại và giao nộp lại.docx”, bước 1–6 và ảnh minh họa tương ứng. Các số dòng 25, 386 và 0 trong hình là ví dụ; chỉ 0 dòng bắt buộc sửa là điều kiện kiểm tra, không cố định số lượng hồ sơ.
- B: “Hướng dẫn các bước hủy giao nộp, trả lại, kê khai và giao nộp lại.docx”, bước 1–4, chuỗi trả lại và duyệt.
- C: HDSD_LuongPheDuyet_XaTinh_V1.0.pdf, mục 1 tr.1–3, mục 3 tr.6–7, mục 4 tr.8–12, mục 8–9 tr.33 và từ tr.36. Nhóm A và B độc lập. Phải kiểm tra tuyến trực tiếp, phạm vi, kỳ, phiên bản, lý do trả và ý kiến phê duyệt. Quy tắc “đủ các đơn vị” là yêu cầu bổ sung của người dùng, không suy từ số dòng trang hiện tại.
- Không đọc được bản Google Docs trực tuyến (HTTP 401). Không khẳng định nó trùng hoàn toàn với các bản cục bộ. Chưa có cấu trúc mẫu tệp nhập được nghiệp vụ xác nhận, cây điều khiển Windows hay DOM của phiên Bí thư trên môi trường thử. Không xác nhận giả thuyết một tài khoản cho mỗi đơn vị ở mọi cấp; cấm lặp trong một danh sách là quy tắc phòng nhầm của bản thử.
- Vị trí lỗi dưới đây theo mã nguồn 0.1.10, mốc b01362b. P = src/PasswordResetTool, H = src/VTVLAppBatchTool, S = src/Shared (mới), W = web-extension.

## 2. Các lỗi và rủi ro

| Mức độ | Vị trí cũ · vấn đề | Sửa trong 0.2.0 / phần vẫn cần làm |
|---|---|---|
| Nghiêm trọng | shared-ui/index.html:24,27; app.js:17–23; ui-preview/*.html: mật khẩu hiện trong mã công khai, còn gửi cả khi ẩn ô. | Xóa mặc định và gợi ý; tách dữ liệu hai chế độ. Bắt buộc mật khẩu riêng từng dòng khi chạy nhiều tài khoản. **Đổi ngay mọi mật khẩu đã dùng giá trị lộ.** Chủ kho cần rà lịch sử, bản phát hành và quyền truy cập. Sửa cục bộ không thu hồi bản cũ. |
| Nghiêm trọng | P/WindowsAppAutomation.cs:37–100: đăng nhập bằng mật khẩu tạm bị tính đã đổi, thử lại cả sau lưu, thiếu đăng xuất cuối. | Chỉ nhận màn bắt buộc đổi, tài khoản và nhãn duy nhất; tách lưu, đăng nhập xác minh và đăng xuất. Không thử lại sau lỗi. Nếu đã lưu nhưng không rõ kết quả, kiểm tra thủ công. |
| Nghiêm trọng | P/WindowsAppAutomation.cs:112–301; H/AppAutomation.cs:60–110,170–210: đoán cửa sổ, thứ tự ô và nút góc phải, có thể thao tác sai phiên. | S/Session.cs: một cửa sổ, xác nhận đường dẫn thực thi, ràng buộc tiến trình, đúng trường mật khẩu và nhãn, kiểm tra phiên, không bấm theo tọa độ. Người dùng phải đối chiếu đường dẫn; chưa xác thực chữ ký ứng dụng bên thứ ba. |
| Nghiêm trọng | H/AppAutomation.cs:23–58: có thể chạy lại từ đầu sau lỗi xóa, gửi hoặc đăng xuất. | Không lặp lệnh ghi; chỉ chờ và đọc lại. Dừng ở dòng lỗi, giữ mã đã thấy nếu bước sau lỗi. Dừng không hoàn tác lệnh đã gửi. |
| Nghiêm trọng | H/AppAutomation.cs:87–145: đồng bộ gộp hai thao tác, Ctrl+A toàn hệ thống, Xóa chung, không xác minh biểu hay số dòng. | Tách mở và cập nhật, kiểm tra thứ tự thẻ, trạng thái đang chọn, tổng dòng, nút khớp số lượng và kết quả 0 dòng. Loại B2 tổng hợp. Duyệt thứ tự và bản sao trước xóa. Không có giao dịch hoàn tác. |
| Nghiêm trọng | H/InputReader.cs:10–58 và P/SpreadsheetReader.cs:28–66: bỏ dòng thiếu tài khoản, cột thiếu/trùng, nhầm trang ẩn, đổi khoảng trắng, ghép sai đường dẫn, không kiểm nội dung. | S/Inputs.cs: kiểm tra trước toàn danh sách, có số dòng, một trang hiển thị, CSV có trích dẫn, giữ mã định dạng và khoảng trắng mật khẩu; kiểm tra trùng, tệp cục bộ, mã/tên/kỳ, SHA-256 trước chạy. Tìm thấy ba ô không chứng minh đúng toàn bộ tệp; phải đối chiếu trước xóa. |
| Nghiêm trọng | H/AppAutomation.cs:130–167: chọn hộp mở tệp đầu tiên, không xác nhận 0 lỗi, kiểm tra sai thứ tự, gộp gửi và giao nộp. | H/AppAutomation.cs: Import, Deliver, History; ràng buộc tiến trình, đọc lại đường dẫn, yêu cầu xác nhận đủ biểu, D2 trước “Kiểm tra và gửi”, chặn hồ sơ chưa gửi được, đợi mã mới và đối chiếu lịch sử. Không tự sửa số liệu nghiệp vụ. |
| Nghiêm trọng | H/AppAutomation.cs:147–167 và W/content.js:7–60: nhận nhãn một phần, xác nhận hộp thoại không liên quan, đợi cố định rồi báo đã xong. | S/Session và W/content: không bấm chung Có/Đồng ý. Web chỉ đánh dấu đúng một dòng theo cột và nút đúng nhãn. Không trả DONE, không tự duyệt hay đóng gói. Bước web phải làm tay. |
| Nghiêm trọng | P/WindowsAppAutomation.cs:310–355; H/AppAutomation.cs:200–222; W/popup.js:36–108: ảnh, cây giao diện, nội dung trang, URL và dòng JSON có thể chứa thông tin nhạy cảm. | Ghi danh sách trường cho phép, không chụp màn hình; web giới hạn cột mẫu, lưu trong phiên. Các báo cáo vẫn chứa thông tin định danh; bản cũ không tự xóa. Dữ liệu đầu vào do người dùng bảo quản. |
| Nghiêm trọng | Hai Form1.cs: hàm StartAsync, OnWebMessageReceived; shared-ui/app.js:31–33: nhiều lượt cùng chạy, nút Dừng vô hiệu, chạy tiếp khi lỗi rồi báo hoàn tất. | S/Dashboard.cs: khóa một lượt và khóa chung giữa hai ứng dụng; luồng nền, dừng ở lỗi đầu; không dùng lại tệp lỗi. Không đảm bảo hủy ngay nếu API điều khiển Windows bị treo. |
| Nghiêm trọng | installer/*.nsi: phần Uninstall dùng RMDir /r cho thư mục người dùng chọn. | installer/Setup.nsh: đường dẫn cố định và gỡ theo danh sách tệp. Không chạy bộ gỡ cũ trong thư mục chung. Chưa nghiệm thu quyền UAC, nâng cấp và gỡ trên Windows. |
| Nghiêm trọng | src/VTVL.Update/UpdateService.cs:70–185: nguồn cập nhật tùy chỉnh và tiến trình phụ dùng chính tệp cần ghi đè. | Ràng buộc kho, tên gói, phiên bản, SHA-256, bỏ bản chạy phụ, mở trực tiếp trình cài và đợi ứng dụng đóng. Chưa có chữ ký số độc lập; SHA cùng kho không bảo vệ nếu kho bị chiếm quyền. Chưa kết luận đây là nguyên nhân duy nhất của sự cố cũ. |
| Trung bình | Form1.cs:135/139 và shared-ui/app.js:32: bọc data hai lần, thiếu hàng kết quả, phần trăm và giờ không đổi, chọn tệp lỗi vẫn có thể chạy danh sách trước. | S/Dashboard.cs và shared-ui/app.js: một lớp data, xóa trạng thái khi thay tệp, hiển thị lỗi, tiến độ, thời gian; kiểm tra lại tệp sau khi chọn. |
| Trung bình | Hai Form1.cs: InitializeWebViewAsync, OpenLogFolder; hai AuditLogger.cs và Models.cs: vùng dữ liệu cạnh EXE, không xuất CSV thực, thời lượng quay vòng qua 60 phút, không có biên nhận. | Dùng LocalAppData, giới hạn điều hướng, kiểm tra tệp UI; CSV chọn nơi lưu, JSONL từng bước, thời gian có múi giờ, số giây, mã tra cứu, chặn công thức CSV. Mở CSV bằng chức năng Nhập và chọn kiểu văn bản để không mất số 0. |
| Trung bình | W/popup.js:36–108; manifest.json: quyền thừa, hàng đợi đổi theo tab, phản hồi rỗng bị coi thành công, đóng cửa sổ mất dấu dòng dở, thư viện 0.18.5 nạp cả vào trang. | Khóa giao diện trong lượt, kiểm lại tab/URL, ghi trước từng dòng trong phiên Chrome, xuất JSON, chỉ tải SheetJS 0.20.3 trong cửa sổ tiện ích. Giới hạn 2 MB, 5.000 dòng. Không có cơ chế tự chạy tiếp khi đóng cửa sổ. |
| Trung bình | Cài đặt tiện ích thủ công; thiếu bằng chứng cổng đã duyệt đủ nhóm/kỳ, chưa tích hợp trang kiểm lỗi khác (trao đổi 16:35–16:37). | Nút cập nhật chỉ kiểm tra rồi mở trang phát hành. Tải ZIP và nạp lại thủ công. Trang kiểm lỗi khác chưa có URL/quy tắc đối chiếu được xác nhận, ngoài phạm vi gói này. |
| Nhỏ | shared-ui/styles.css: độ rộng tối thiểu, ẩn trạng thái ở cửa sổ nhỏ; index.html: nhãn sai ngữ cảnh, logo chữ thay ảnh; docs/TOOLS.md: tên gói 0.1.6. | Điều chỉnh bố cục, nhãn, hình logo, trạng thái và tài liệu. Kiểm thử chiều rộng không thay thế kiểm tra DPI, phông Windows hay so khớp từng điểm ảnh với mẫu đã chốt. |

## 3. Đối chiếu quy trình đã chốt

| Bước | Căn cứ | Mức thực hiện và điểm dừng |
|---|---|---|
| 1 | Yêu cầu 1; A bước 4 | S/Inputs kiểm tên, mã, tệp, kỳ. Phải kiểm đúng mẫu 09 biểu, không coi việc tìm thấy mã là đủ. |
| 2 | B bước 1–4; C mục 3–4 | Bí thư **thao tác tay** trên cổng, kiểm tra tuyến trực tiếp, phạm vi và lý do. Tiện ích tìm dòng trên trang hiện tại. |
| 3 | A bước 1 | Mở đúng màn đăng nhập và xác nhận đường dẫn. Công cụ kiểm tra tài khoản, mã, tên, kỳ trước đồng bộ. |
| 4 | A bước 2 | Tách Đồng bộ dữ liệu → Cập nhật từ máy chủ. Chờ bằng chứng mới. |
| 5 | A bước 3 và ảnh 2 | D2 → Dự báo → D1 được ghi rõ. C3 → C2 → B2 chi tiết → B1 → A2 → C1 → A1 là diễn giải đi ngược hàng thẻ trong ảnh; phải xác nhận nghiệp vụ trước khi xóa, không coi thứ tự suy ra là quy định đã xác minh. |
| 6 | A bước 4 | Không chọn B2 tổng hợp. Chưa chứng minh nội dung không thay đổi do chính phần mềm tính lại sau nhập. |
| 7–8 | A bước 4 và ảnh 3 | Kiểm tra tệp không đổi, xác minh 0 dòng còn lỗi. Người dùng kiểm đủ biểu, cảnh báo liên kết và công thức, xác nhận kết chuyển. |
| 9 | A bước 5 và ảnh 4–5 | Vào D2 kiểm tra toàn bộ rồi Kiểm tra và gửi. Dừng nếu hồ sơ chưa đủ điều kiện, kể cả khi màn hình báo hết lỗi. Người dùng sửa dữ liệu. |
| 10 | A bước 5–6, ảnh 6 | Nếu có nút gửi riêng thì đợi thông báo mới. Nếu không, cần kiểm tra cơ chế gửi kèm giao nộp. Đối chiếu lịch sử trước/sau, xác nhận người, thời gian, phiên bản và trạng thái mã mới. Kiểm tra thêm trên web tài khoản kê khai. |
| 11 | B; C mục 3–4 | Bí thư **thao tác tay** ở Hàng chờ phê duyệt. Không coi việc tìm thấy nút là phê duyệt thành công. |
| 12 | B; C mục 8–9 | **Làm tay** sau khi đối chiếu đủ danh sách đúng phạm vi/nhóm/kỳ/phiên bản, kể cả trang khác; tự kiểm tra biên nhận gửi cấp trên. |
| 13 | Yêu cầu 13 | S/Audit ghi CSV kết quả và JSONL bước tại máy. Web ghi kết quả đối chiếu riêng dạng JSON, không tổng hợp biên nhận web. |
| 14 | Yêu cầu 14 | S/Session đọc lại mỗi 400 ms, giới hạn thông thường 90 giây, xóa 180 giây, một số khâu 300 giây. Không lặp thao tác ghi hoặc đăng nhập. Không đảm bảo thời hạn nếu lệnh UIA bị treo. |
| 15 | Yêu cầu 15 | Dừng ở lỗi đầu, không tự bỏ qua, không tự phục hồi. Kiểm tra lịch sử, lập danh sách mới chỉ gồm các mục còn cần xử lý. |

## 4. Bằng chứng và điều kiện nghiệm thu

| Kiểm tra | Kết quả và phạm vi |
|---|---|
| tests/Logic/Program.cs | 23 ca đạt, chạy .NET 10 liên kết mã nguồn: CSV/Excel, ký tự, định danh, trùng lặp, sai kỳ, thiếu tệp, báo cáo, loại B2 tổng hợp, thông báo chặn, phiên bản/nguồn/SHA. Không kiểm thử tự động hóa Windows. |
| tests/ui.cjs | Chrome for Testing: hai giao diện dùng cầu nối mô phỏng, nút chạy/dừng, bản ghi, ký tự HTML, phần trăm, 390/540/800/1024/1440 px không tràn ngang trang. Bảy tình huống DOM: mã gần giống, đúng mã, nút hủy, sai nhóm, hai dòng, dòng ẩn, hộp thoại; không bấm nghiệp vụ. Kiểm tra thêm phản hồi rỗng, CSV, cột mật khẩu, hàng đợi cũ. |
| tests/extension.cjs | Nạp MV3 giải nén từ ZIP trong Chrome for Testing trên macOS, trang thử trả qua bộ chặn mạng, kiểm manifest, liên lạc với trang và nhật ký phiên. Không truy cập tài khoản thật. Chưa xác nhận trên Chrome Windows. |
| Hai ứng dụng | Build/publish .NET 8 Windows win-x64 self-contained từ macOS. Đóng gói NSIS, kiểm tra trích xuất và SHA-256 tệp thực thi, index.html, app.js, styles.css, logo.png. Không chạy máy Windows. |
| Bản phát hành | 0.2.0 cục bộ. Thư mục updates/ vẫn mô tả kênh đã phát hành. Không thử tải và cài đè qua GitHub thật. Không có xác nhận Authenticode. |

**Các điều kiện còn chặn vận hành thật:**

1. Quản trị viên đổi mọi mật khẩu đã lộ, rà nhật ký truy cập, các bản cài và lịch sử kho. Không dùng mật khẩu chung. Không gửi danh sách tài khoản hoặc ảnh chưa che thông tin qua kênh công khai.
2. Trên Windows thử nghiệm, cài mới và nâng từ bản cũ, kiểm WebView2, DPI 100/125/150%, lối tắt, UAC, tệp khóa, hủy nâng cấp, cài lại và gỡ khi có tệp ngoài. Nếu cài cũ ở đường dẫn tùy chỉnh, có thể còn bản cũ: kiểm tra phiên bản ở thanh trên.
3. Thử một đơn vị dữ liệu giả có bản sao khôi phục ở môi trường tách biệt. Xác nhận nhãn, mã, kỳ, trạng thái trước/sau, thứ tự xóa và khả năng khôi phục. Không nới đối chiếu nếu thiếu nhãn; cần mẫu đã ẩn thông tin để hiệu chỉnh. Kiểm tra tình huống mạng gián đoạn trước/sau lưu, đồng bộ, xóa, giao nộp, lỗi đăng xuất, so khớp mã tra cứu với lịch sử thực. Nếu giao diện không công bố các trường qua UI Automation, bản thử sẽ dừng, có thể ngay từ bước đăng nhập.
4. Đối chiếu trên cổng thử cả nhóm A/B với nhiều trang và phiên bản. Người vận hành và chủ nghiệp vụ phải kiểm chứng đủ đơn vị, đúng biên nhận, quyết định thủ công. Chưa có căn cứ để tự động xác nhận thay người phê duyệt.

Xem thêm TOOLS.md cho thao tác, giới hạn tệp và đường dẫn nhật ký.
