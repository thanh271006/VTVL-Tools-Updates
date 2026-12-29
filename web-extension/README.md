# Trợ lý web VTVL · 0.2.2

Chrome Windows và macOS. Giải nén ZIP vào một thư mục cố định. Mở chrome://extensions, bật Chế độ dành cho nhà phát triển, chọn Tải tiện ích đã giải nén, chọn thư mục có manifest.json. Tắt bản cũ để tránh hai tiện ích chạy đồng thời. Tải lại trang cổng. Tệp ZIP không tự cài qua Chrome Web Store.

Từ ứng dụng Windows: chọn hồ sơ, nhập mã đối chiếu, bấm “Sao chép cho Chrome”. Mở tiện ích và dán vào “Nhận từ ứng dụng” (Ctrl+V hoặc ⌘V). Kiểm tra mã và kỳ trong phần Tìm một hồ sơ. Mã gói, nhóm và phiên bản phải lấy từ cổng. Dán nội dung mới sẽ xóa các trường này của hồ sơ cũ. Dữ liệu dán không thay đổi hàng đợi. Không dán thông tin đăng nhập. Khi đóng cửa sổ tiện ích, cần dán lại để tìm từng hồ sơ.

1. Đăng nhập đúng tài khoản Bí thư và chọn đúng phạm vi trên https://kekhaivtvl.dcs.vn/. Đối chiếu từng trang bằng mã đơn vị hoặc mã gói. Nút Tìm cần thêm kỳ, nhóm A/B và phiên bản. Tên đơn vị không bắt buộc và chỉ để hiển thị. Các trường nhận diện khác phải khớp đúng ô, đúng cột. Nếu nhiều dòng cùng khớp, tiện ích dừng, không dùng tên để chọn thay. Nếu cổng không hiển thị cột, phải kiểm tra thủ công.
2. Hàng đợi: dùng web-template.csv, mỗi dòng một định danh. Có thể dùng Excel với đúng một trang hiển thị hoặc JSON là mảng đối tượng cùng khóa, giá trị là chuỗi. Giới hạn 2 MB và 5.000 dòng. Không nhập mật khẩu. Mã có số 0 ở đầu cần lưu dạng văn bản. Tiện ích dừng ở dòng không khớp. Dấu viền trên trang có hiệu lực 12 giây.
3. Đây là bước đối chiếu. Người dùng tự nhập lý do trả, kiểm tra cấp trực tiếp, ý kiến và quyết định phê duyệt. Chỉ đóng gói sau khi kiểm đủ hồ sơ đã duyệt cùng nhóm, kỳ, phạm vi và phiên bản, kể cả các trang khác. Tự xác minh kết quả và biên nhận trên cổng. Không dùng nhật ký khớp dòng làm chứng cứ đã nộp.
4. Nhật ký lưu trong phiên Chrome, tối đa 5.000 lượt gần nhất. Xuất trước khi đóng trình duyệt. Khi đóng cửa sổ tiện ích, lượt còn lại không tự tiếp tục. Kiểm tra cập nhật mở trang phát hành nếu có bản mới. Tự tải và thay tệp, sau đó bấm Tải lại ở chrome://extensions.

Thư viện: SheetJS CE 0.20.3, bản phân phối chính thức https://cdn.sheetjs.com/xlsx-0.20.3/package/dist/xlsx.full.min.js, giấy phép Apache 2.0 tại vendor/LICENSE.txt.
