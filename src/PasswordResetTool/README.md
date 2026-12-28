# VTVL Password Reset Tool

Windows EXE đổi mật khẩu hàng loạt cho Desktop App kê khai VTVL.

## Chức năng hiện có

- Đọc danh sách `.xlsx`, `.xlsm` hoặc `.csv`.
- Đăng nhập từng tài khoản trên Desktop App đang mở.
- Phát hiện màn bắt buộc đổi mật khẩu.
- Điền mật khẩu hiện tại, mật khẩu mới và xác nhận.
- Xác minh bằng cách đăng nhập lại.
- Đăng xuất và chuyển tài khoản tiếp theo.
- Chạy tuần tự, thử lại lỗi tạm thời, dừng an toàn.
- Log không chứa mật khẩu.

## Cột bắt buộc

- `username` hoặc `Tên đăng nhập`
- `temporary_password` hoặc `Mật khẩu tạm`

Cột khuyến nghị: `unit_code`, `unit_name`, `notes`.

## Điều kiện chạy

- Windows 10/11.
- Desktop App VTVL đã cài và đang mở.
- Tool chạy trên cùng máy Windows với Desktop App; không điều khiển được nội dung bên trong Remote Desktop bằng UI Automation thông thường.
- Người dùng đã được cấp quyền dùng các tài khoản.

## Chạy thử

Bản đầu tiên nên chạy với 3 tài khoản mẫu. Kiểm tra báo cáo và trạng thái trên hệ thống trước khi chạy toàn bộ danh sách.
