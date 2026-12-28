# Bộ công cụ VTVL

## 1. Chrome Extension – Web Assistant

File: `artifacts/VTVLWebAssistant-0.1.6.zip`

Dùng trên Chrome Windows hoặc Chrome macOS.

Cài thử:

1. Giải nén ZIP.
2. Mở `chrome://extensions`.
3. Bật Developer mode.
4. Chọn Load unpacked và trỏ tới thư mục đã giải nén.
5. Mở `https://kekhaivtvl.dcs.vn/`.
6. Bấm biểu tượng VTVL Web Assistant.

Extension hỗ trợ:

- Quét trang hiện tại.
- Trả lại gói.
- Phê duyệt.
- Đóng gói và gửi.
- Nạp hàng đợi từ Excel/CSV/JSON.

Extension tìm theo mã/tên đơn vị và mã gói. Nếu có nhiều vùng hoặc nhiều nút khớp, extension dừng và báo lỗi.

## 2. EXE – Desktop App Batch Tool

File: `artifacts/VTVLAppBatchTool-Setup.exe`

Chỉ chạy trên Windows cùng máy với Desktop App VTVL.

Luồng:

```text
Đăng nhập
→ Đồng bộ từ máy chủ
→ Nhập 09 biểu
→ Xóa D2 → Dự báo → D1 → C3 → C2 → B2 chi tiết → B1 → A2 → C1 → A1
→ Giữ nguyên B2 tổng hợp
→ Nạp Excel
→ Kết chuyển
→ Kiểm tra toàn bộ
→ Giao nộp
→ Đăng xuất
```

File đầu vào có các cột:

```text
unit_code, unit_name, username, password, input_file
```

Log và ảnh chẩn đoán nằm ở:

```text
%LOCALAPPDATA%\\VTVLAppBatchTool\\logs
%LOCALAPPDATA%\\VTVLAppBatchTool\\diagnostics
```

## 3. EXE – Password Reset Tool

File: `artifacts/PasswordResetTool-Setup.exe`

Dùng trước để đổi mật khẩu hàng loạt. Log nằm ở `%LOCALAPPDATA%\\VTVLPasswordResetTool`.

## 4. Cập nhật qua GitHub

Mỗi EXE có nút `Kiểm tra cập nhật`. Cơ chế cập nhật đọc một manifest JSON trên GitHub, tải bộ cài mới, kiểm tra SHA-256 rồi mở bộ cài.

Bản EXE 0.1.6 đã được gắn sẵn địa chỉ manifest của repository phát hành; không cần điền thủ công trên máy mới. Các bản cài cũ có thể đã tạo file cấu hình rỗng, khi đó cần cài bản 0.1.6 hoặc điền URL một lần.

Sau lần cài đầu, cấu hình ở:

```text
%LOCALAPPDATA%\\VTVLPasswordResetTool\\update-settings.json
%LOCALAPPDATA%\\VTVLAppBatchTool\\update-settings.json
```

Ví dụ:

```json
{
  "manifestUrl": "https://raw.githubusercontent.com/thanh271006/VTVL-Tools-Updates/main/updates/password-reset.json",
  "assetName": "PasswordResetTool-Setup.exe",
  "checkOnStart": false
}
```

Không cần sửa lại mã nguồn khi phát hành bản mới; chỉ cần tạo GitHub Release, tải bộ cài mới, tính SHA-256 và cập nhật manifest.
