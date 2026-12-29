# VTVL 0.2.2 · Kiểm tra bản bỏ đối chiếu tên đơn vị

## Phạm vi

- Đổi mật khẩu: mẫu danh sách chỉ có username, temporary_password, new_password. Không cần tên hoặc mã đơn vị. Mẫu cũ có thêm các cột này vẫn dùng được.
- Xử lý hồ sơ: tên chỉ để hiển thị. Danh sách có thể thiếu cột tên, để trống hoặc dùng tên khác tệp Excel. Khác tên giữa các dòng A1 hoặc giữa A1 và D1 không tạo cảnh báo yêu cầu xác nhận. Giữ bố cục các biểu nghiệp vụ gốc. Vẫn đối chiếu tài khoản, mã đơn vị và kỳ trên phần mềm.
- Chrome: bỏ tên khỏi điều kiện tìm dòng. Nếu nhiều dòng cùng khớp các trường còn lại thì dừng để kiểm tra. Tiện ích chỉ đánh dấu dòng, không tự phê duyệt.

## Kết quả kiểm tra

- tests/Logic: 46 kiểm tra đạt. Đã đọc tệp XLSX gốc và thử các biến thể thiếu tên, khác tên, sai mã hoặc sai kỳ trên bản sao. Tệp gốc không bị thay đổi. Không cần xác nhận riêng vì D1 G3:G15 khác tên cơ quan ở A1.
- tests/ui.cjs: hai giao diện ứng dụng trên Chromium với cầu nối mô phỏng ở các chiều rộng 390, 540, 800, 1024 và 1440 px. Đã kiểm tra tìm dòng trên bảng mô phỏng, gồm cả trường hợp nhiều dòng chỉ khác tên.
- tests/extension.cjs: nạp tiện ích từ ZIP đã giải nén vào Chrome for Testing và kiểm tra trên cổng mô phỏng. Tìm được dòng duy nhất khi mã khớp nhưng tên khác.
- Đã biên dịch hai ứng dụng Windows x64 và giải nén hai bộ cài để kiểm tra tệp thực thi và giao diện.

## Giới hạn

Chưa kiểm thử cài đặt, cập nhật, WebView2 hay thao tác với phần mềm nhập liệu trên Windows thật. Chưa thử với cổng thật hoặc thực hiện đổi mật khẩu, xóa dữ liệu, giao nộp, phê duyệt trên hệ thống nghiệp vụ. Thử trước với một tài khoản trong môi trường kiểm thử.
