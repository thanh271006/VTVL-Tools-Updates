# VTVL 0.2.1 · Kiểm tra đầu vào một hồ sơ

## Thay đổi từ 0.2.0

- Trước đây tệp nghiệp vụ có nhiều trang không dùng trực tiếp được, và tệp qua danh sách bị từ chối nếu mã đơn vị chỉ có trong tên tệp. Bản mới nhận tệp XLSX gốc: không cần thêm trang tài khoản, chuyển CSV hay chỉnh sửa biểu. Xem src/Shared/Dossier.cs (Detect, Inspect, Bind) và src/Shared/Dashboard.cs (Browse, Receive, Run).
- Chỉ nhận đúng một mã theo cấu trúc mẫu trong tên tệp. Bắt buộc đối chiếu mã do người dùng nhập. Đọc cơ quan và kỳ trên tất cả các dòng có dữ liệu ở A1. Dừng nếu thiếu trang bắt buộc, sai nhãn cột đã kiểm tra, nhiều tên hoặc kỳ, lỗi Excel tại trang nghiệp vụ hoặc mã đơn vị dạng chuẩn mâu thuẫn. Mã tên tệp không tự chứng minh chủ sở hữu, phải khớp thông tin trên phần mềm khi thao tác.
- Kiểm tra vị trí có “Nơi tính BC” khác cơ quan A1 trên D1 và trang chưa có mã ở cột A. Khác tên chưa chắc là lỗi nghiệp vụ. Cần xem xét và xác nhận cảnh báo trước khi tiếp tục. Không sửa tệp. Không thay thế kiểm tra nghiệp vụ 09 biểu của phần mềm nhập liệu.
- Chế độ cũ vẫn dùng được. Nếu tệp có cấu trúc mẫu nghiệp vụ, danh sách cũng phải khớp mã trên tên tệp và tên, kỳ ở A1. Với mẫu cũ khác, quy tắc ba ô vẫn áp dụng. Công cụ đổi mật khẩu giữ quy trình trước.
- Nút Sao chép cho Chrome chỉ tạo ba trường mã, tên, kỳ. Tự dán từ bộ nhớ tạm; không kết nối trực tiếp hai ứng dụng. Tiện ích xóa các trường đơn lẻ cũ khi dán, từ chối dữ liệu có cột khác. Hàng đợi là phần riêng. Nút web vẫn chỉ đánh dấu, không phê duyệt hoặc gửi.

## Kiểm tra

- tests/Logic: 37 kiểm tra đạt khi truyền đường dẫn tệp mẫu gốc vào chương trình kiểm thử. 34 dòng nhất quán trên A1, 13 vị trí G3:G15 cần đối chiếu tại D1. Kiểm tra mã sai, nhầm vai trò, mật khẩu trống, thiếu xác nhận và mã kiểm tra SHA-256 của tệp trước/sau. Không dùng tài khoản thật. Không đóng gói tệp dữ liệu mẫu.
- tests/ui.cjs: hai giao diện trên Chromium với cầu nối mô phỏng, xem trước hồ sơ đơn, 5 chiều rộng, chặn sai mã, sai vai trò và thiếu xác nhận; nhận mã/tên/kỳ ở tiện ích, làm trống trường cũ và từ chối nội dung có mật khẩu. Bài thử CSV đã sửa để chờ đọc xong trước khi đối chiếu.
- Hai chương trình được biên dịch cho Windows x64 từ macOS. Chưa chạy WebView2, giao tiếp bộ nhớ tạm Windows, UI Automation, cập nhật, cài và gỡ trên Windows thật. Chưa có nghiệm thu kết nối cổng và giao nộp. Xem các điều kiện nghiệm thu trong biên bản 0.2.0 tại kho mã nguồn. Thử trong môi trường tách biệt trước.

Bộ cài và tiện ích: [GitHub Releases 0.2.1](https://github.com/thanh271006/VTVL-Tools-Updates/releases/tag/v0.2.1). Việc xác minh gói tải không thay thế kiểm thử cài đặt trên Windows. Hướng dẫn thao tác trong TOOLS.md.
