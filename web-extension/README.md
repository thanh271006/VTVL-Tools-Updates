# Trợ lý web VTVL 0.1.10

Chrome Extension Manifest V3 chạy trên Windows và macOS. Giao diện dùng cùng bộ token với hai ứng dụng Windows để hạn chế lệch bố cục khi chuyển nền tảng.

## Chức năng

- Quét trang hiện tại và tìm đúng vùng theo mã đơn vị, tên đơn vị hoặc mã gói.
- Hỗ trợ `Trả lại gói`, `Phê duyệt`, `Đóng gói và gửi`.
- Dừng an toàn khi có nhiều vùng, nhiều nút hoặc không nhận diện được thao tác.
- Lưu hàng đợi và nhật ký trong `chrome.storage.local`.
- Đọc `.xlsx`, `.xlsm`, `.csv`, `.json`.
- Nút `Cập nhật` kiểm tra manifest GitHub và mở trang phát hành khi có bản mới. Chrome không cho extension tự thay file khi cài ngoài Web Store, nên việc cài bản mới vẫn cần Load unpacked hoặc cài từ gói phát hành.

## Cài đặt thử

1. Mở `chrome://extensions`.
2. Bật Developer mode.
3. Chọn **Load unpacked** và trỏ tới thư mục `web-extension` sau khi giải nén.
4. Mở `https://kekhaivtvl.dcs.vn/` rồi bấm biểu tượng extension.

## Nguyên tắc dừng

Extension không dùng tọa độ cố định và không tự đoán khi kết quả không duy nhất. Hãy dùng nút `Quét trang` để xem dữ liệu nhận diện trước khi chạy thao tác.
