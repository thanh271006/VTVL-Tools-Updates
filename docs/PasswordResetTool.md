# PasswordResetTool

## Mục tiêu

Tách riêng bước đổi mật khẩu hàng loạt cho Desktop App VTVL. Mỗi tài khoản được xử lý tuần tự; tool không ghi mật khẩu vào log.

## Luồng

1. Đọc `.xlsx`, `.xlsm` hoặc `.csv`.
2. Tìm cửa sổ Desktop App có tiêu đề `HỆ THỐNG NHẬP LIỆU`.
3. Nếu còn phiên cũ, mở menu tài khoản và chọn `Đăng xuất`.
4. Điền tên đăng nhập và mật khẩu tạm ở màn hình đăng nhập.
5. Nếu xuất hiện `Bắt buộc đổi mật khẩu`, điền mật khẩu hiện tại, mật khẩu mới, nhập lại mật khẩu mới và lưu.
6. Chờ `Trang làm việc` rồi đăng xuất.
7. Sang tài khoản tiếp theo.

## Chế độ lỗi

- Mỗi tài khoản được thử lại theo số lần cấu hình, mặc định 2 lần.
- Lỗi tạm thời được thử lại với thời gian chờ tăng dần.
- Lỗi không nhận diện được giao diện hoặc tài khoản không vào được sẽ ghi trạng thái riêng và tiếp tục tài khoản sau.
- Log JSONL chỉ ghi metadata, không ghi `temporary_password` hoặc `new_password`.

## Giới hạn bản đầu

- Desktop App phải chạy trực tiếp trên Windows cùng máy với tool.
- Không tự xử lý CAPTCHA/OTP.
- Không tự đổi địa chỉ máy chủ.
- Cần chạy thử với một nhóm nhỏ trước khi xử lý toàn bộ danh sách.
- Vì app là giao diện WebView, selectors UIA có thể cần hiệu chỉnh nếu bản app thay đổi cấu trúc.

## Báo cáo lỗi chi tiết

Mỗi tài khoản lỗi tạo:

- một dòng trong JSONL;
- một dòng trong CSV;
- file `.ui.txt` chứa bước lỗi, loại exception, tiêu đề cửa sổ và cây điều khiển nhìn thấy;
- file `.png` chụp cửa sổ tại thời điểm lỗi.

Log được lưu ở `%LOCALAPPDATA%\\VTVLPasswordResetTool\\logs`; chẩn đoán giao diện ở `%LOCALAPPDATA%\\VTVLPasswordResetTool\\diagnostics`. Mật khẩu tạm và mật khẩu mới không được ghi vào các file này.
