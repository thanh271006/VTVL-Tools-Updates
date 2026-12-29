# Xử lý hồ sơ · 0.2.1

Windows x64 · Cần Microsoft Edge WebView2 Runtime và phần mềm nhập liệu riêng. Bản thử có giám sát, chưa nghiệm thu trên Windows thật. Chỉ dùng dữ liệu thử và môi trường được cấp quyền.

Đóng hai công cụ VTVL cũ, chạy bộ cài cùng tên, mở từ lối tắt sau khi cài. Mở đúng một cửa sổ HỆ THỐNG NHẬP LIỆU tại màn đăng nhập. Mở công cụ, chọn tệp danh sách, kiểm tra số dòng rồi bấm Bắt đầu. Xác nhận đúng đường dẫn phần mềm chính thức trước khi tiếp tục. Không điều khiển đồng thời. Dừng ngăn thao tác tiếp theo, không thu hồi lệnh đã gửi. Nếu có lỗi, đối chiếu trạng thái trên phần mềm và máy chủ; không chạy lại cả danh sách.

Danh sách: CSV UTF-8 phân tách bằng dấu phẩy, hoặc XLSX/XLSM với đúng một trang hiển thị. Đặt mã, tài khoản, mật khẩu và kỳ ở dạng văn bản. Không dùng công thức hay dòng ẩn. Danh sách không quá 5.000 dòng. Không gửi tệp chứa mật khẩu cho người khác. Báo cáo chứa mã, tên đơn vị và tài khoản: lưu tại nơi hạn chế truy cập.

## Xử lý một đơn vị từ Excel gốc

1. Chọn tệp XLSX nghiệp vụ có đúng một mã trong tên tệp, ví dụ Ha_Noi_CP-T01X00000.00.U001_Don_vi.xlsx. Không cần CSV. Hỗ trợ cấu trúc mẫu 9 biểu và trang DU_BAO_5_NAM. Nếu báo thiếu trang hoặc nhãn, kiểm tra mẫu, không tự đổi tên hoặc thêm mã vào ô bất kỳ để vượt kiểm tra.
2. Xem cơ quan và kỳ từ các dòng A1 (C và E), so với nguồn bàn giao. Nhập mã độc lập, không lấy việc khớp riêng tên tệp làm bằng chứng đơn vị. Kiểm tra các vị trí cảnh báo D1 trong bản gốc; chỉ xác nhận nếu đúng. Đổi tệp thì phải kiểm tra lại.
3. Trước khi chạy, đăng nhập trên cổng bằng tài khoản Bí thư. Có thể bấm “Sao chép cho Chrome”, mở tiện ích, dán vào “Nhận từ ứng dụng”. Chỉ chuyển mã, tên và kỳ vào biểu mẫu tìm một hồ sơ. Tự kiểm tra nhóm, phiên bản, mã gói, trạng thái và trả hồ sơ trên cổng.
4. Nhập tài khoản kê khai và mật khẩu hiện hành trong ứng dụng, bấm Bắt đầu xử lý. Đối chiếu lại thông tin hiển thị trên phần mềm nhập liệu. Không dùng tài khoản Bí thư trong ứng dụng. Sau khi nộp, kiểm tra lịch sử trước khi phê duyệt trên cổng.
5. Nếu phải chạy lại, kiểm tra báo cáo và trạng thái thật trước. Chọn lại Excel để bắt đầu lượt mới.

## Danh sách nhiều đơn vị

Dùng app-batch-template.csv: unit_code, unit_name, username, password hiện hành, input_file, period bắt buộc; package_code để người vận hành đối chiếu. Mỗi dòng dùng một tài khoản, mã và tệp XLSX riêng. Đường dẫn tương đối tính từ thư mục danh sách. Với mẫu nghiệp vụ, mã lấy từ tên tệp; tên và kỳ trong A1 phải khớp danh sách. Mẫu cũ không có trang nghiệp vụ vẫn cần ba ô mã, tên và kỳ như trước. Đây là bước sàng lọc, không chứng minh tệp có đúng 09 biểu.

Trước khi bắt đầu: hồ sơ đã được trả lại trên web, đúng kỳ, đã sao lưu và có cách khôi phục. Đối chiếu lại sau đồng bộ. Chỉ xác nhận xóa khi đúng thứ tự, giữ B2 tổng hợp. Kiểm tra đủ biểu và cảnh báo trước kết chuyển. Nếu ứng dụng hiện hộp xác nhận riêng, đọc kỹ và xử lý tại đó; công cụ không tự bấm Đồng ý. Xác nhận trước giao nộp và khi đối chiếu mã tra cứu mới. Dừng nếu không đọc được bằng chứng. Không gửi lại khi chưa xem lịch sử. Nhật ký CSV và JSONL: %LOCALAPPDATA%\VTVLAppBatchTool\logs.
