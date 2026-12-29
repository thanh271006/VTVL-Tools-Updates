# Hướng dẫn VTVL · Windows 0.2.5 và Chrome 0.2.2

Nếu ô nhập thuộc tiến trình khác, công cụ dừng trước khi điền dữ liệu. Hãy sử dụng chức năng chính thức trong Kê khai VTVL để thao tác thủ công. Không gửi mật khẩu hoặc tệp tài khoản khi báo lỗi.

Tên đơn vị không bắt buộc. Không cần thêm cột tên vào mẫu mới hoặc xóa cột tên trong mẫu cũ. Tên hiển thị không quyết định hồ sơ nào được xử lý. Nếu dùng Excel, giữ hàng tiêu đề và nhập dữ liệu từ dòng 2.

Đóng các ứng dụng cũ và chạy từng bộ cài Windows. Nếu đang dùng Chrome 0.2.2, không cần cài lại tiện ích. Thử trước với một tài khoản trong môi trường kiểm thử.

# Đổi mật khẩu · 0.2.5

Trước khi chọn dữ liệu, mở một cửa sổ Kê khai VTVL ở màn đăng nhập. Giữ cửa sổ đó hiển thị. Trong công cụ, bấm **Kiểm tra cửa sổ** → chọn lối tắt **Kê khai VTVL** trên màn hình nền (hoặc tệp .exe chính thức đang chạy). Kiểm tra đường dẫn trước khi xác nhận. Không chọn trình duyệt, bộ cài hay chính công cụ. Bước này chỉ kiểm tra, không cần tệp hoặc mật khẩu. Khi thấy thông báo nhận diện đủ 2 ô nhập và nút Đăng nhập, giữ nguyên cửa sổ và chuyển sang chọn tệp. Nếu bị dừng, xem số ô và nút nhận diện được trong Nhật ký chi tiết. Nếu khởi động lại ứng dụng kê khai, kiểm tra lại cửa sổ.

Windows x64 · Cần Microsoft Edge WebView2 Runtime và phần mềm nhập liệu riêng. Bản thử có giám sát, chưa nghiệm thu trên Windows thật. Chỉ dùng dữ liệu thử và môi trường được cấp quyền.

Đóng hai công cụ VTVL cũ, chạy bộ cài cùng tên, mở từ lối tắt sau khi cài. Mở đúng một cửa sổ HỆ THỐNG NHẬP LIỆU tại màn đăng nhập. Mở công cụ, chọn tệp danh sách, kiểm tra số dòng rồi bấm Bắt đầu. Xác nhận đúng đường dẫn phần mềm chính thức trước khi tiếp tục. Không điều khiển đồng thời. Dừng ngăn thao tác tiếp theo, không thu hồi lệnh đã gửi. Nếu có lỗi, đối chiếu trạng thái trên phần mềm và máy chủ; không chạy lại cả danh sách.

Danh sách: CSV UTF-8 phân tách bằng dấu phẩy, hoặc XLSX/XLSM với đúng một trang hiển thị. Đặt mã, tài khoản, mật khẩu và kỳ ở dạng văn bản. Không dùng công thức hay dòng ẩn. Danh sách không quá 5.000 dòng. Không gửi tệp chứa mật khẩu cho người khác. Báo cáo chứa mã, tên đơn vị và tài khoản: lưu tại nơi hạn chế truy cập.

Dùng accounts-template.csv. Không cần mã hoặc tên đơn vị để đổi mật khẩu. Vẫn đọc được danh sách cũ có hai cột này. Bắt buộc username, temporary_password và new_password riêng, không trùng. Với một tài khoản có thể bỏ hẳn cột new_password và nhập khi chạy. Không dùng lại mật khẩu mặc định của phiên bản cũ. Không ghi mật khẩu vào cột ghi chú hay cột khác.

Chỉ xử lý màn bắt buộc đổi có đủ nhãn và định danh. Nếu đã lưu nhưng chưa xác minh, kiểm tra trực tiếp, không thử lặp mật khẩu cũ. Khi thành công, cập nhật danh sách hồ sơ riêng bằng mật khẩu hiện hành. Nhật ký CSV và JSONL: %LOCALAPPDATA%\VTVLPasswordResetTool\logs.

# Xử lý hồ sơ · 0.2.5

Trước khi chọn dữ liệu, mở một cửa sổ Kê khai VTVL ở màn đăng nhập. Giữ cửa sổ đó hiển thị. Trong công cụ, bấm **Kiểm tra cửa sổ** → chọn lối tắt **Kê khai VTVL** trên màn hình nền (hoặc tệp .exe chính thức đang chạy). Kiểm tra đường dẫn trước khi xác nhận. Không chọn trình duyệt, bộ cài hay chính công cụ. Bước này chỉ kiểm tra, không cần tệp hoặc mật khẩu. Khi thấy thông báo nhận diện đủ 2 ô nhập và nút Đăng nhập, giữ nguyên cửa sổ và chuyển sang chọn tệp. Nếu bị dừng, xem số ô và nút nhận diện được trong Nhật ký chi tiết. Nếu khởi động lại ứng dụng kê khai, kiểm tra lại cửa sổ.

Windows x64 · Cần Microsoft Edge WebView2 Runtime và phần mềm nhập liệu riêng. Bản thử có giám sát, chưa nghiệm thu trên Windows thật. Chỉ dùng dữ liệu thử và môi trường được cấp quyền.

Đóng hai công cụ VTVL cũ, chạy bộ cài cùng tên, mở từ lối tắt sau khi cài. Mở đúng một cửa sổ HỆ THỐNG NHẬP LIỆU tại màn đăng nhập. Mở công cụ, chọn tệp danh sách, kiểm tra số dòng rồi bấm Bắt đầu. Xác nhận đúng đường dẫn phần mềm chính thức trước khi tiếp tục. Không điều khiển đồng thời. Dừng ngăn thao tác tiếp theo, không thu hồi lệnh đã gửi. Nếu có lỗi, đối chiếu trạng thái trên phần mềm và máy chủ; không chạy lại cả danh sách.

Danh sách: CSV UTF-8 phân tách bằng dấu phẩy, hoặc XLSX/XLSM với đúng một trang hiển thị. Đặt mã, tài khoản, mật khẩu và kỳ ở dạng văn bản. Không dùng công thức hay dòng ẩn. Danh sách không quá 5.000 dòng. Không gửi tệp chứa mật khẩu cho người khác. Báo cáo chứa mã, tên đơn vị và tài khoản: lưu tại nơi hạn chế truy cập.

## Xử lý một đơn vị từ Excel gốc

1. Chọn tệp XLSX nghiệp vụ có đúng một mã trong tên tệp, ví dụ Ha_Noi_CP-T01X00000.00.U001_Don_vi.xlsx. Không cần CSV. Hỗ trợ cấu trúc mẫu 9 biểu và trang DU_BAO_5_NAM. Nếu báo thiếu trang hoặc nhãn, kiểm tra mẫu, không tự đổi tên hoặc thêm mã vào ô bất kỳ để vượt kiểm tra.
2. Đối chiếu mã đơn vị với nguồn bàn giao và kỳ ở cột E biểu A1. Tên đơn vị chỉ để hiển thị nếu có. Không cần xác nhận khi tên ở A1 và D1 khác nhau.
3. Trước khi chạy, đăng nhập trên cổng bằng tài khoản Bí thư. Có thể bấm “Sao chép cho Chrome”, mở tiện ích, dán vào “Nhận từ ứng dụng”. Chỉ chuyển mã, tên và kỳ vào biểu mẫu tìm một hồ sơ. Tự kiểm tra nhóm, phiên bản, mã gói, trạng thái và trả hồ sơ trên cổng.
4. Nhập tài khoản kê khai và mật khẩu hiện hành trong ứng dụng, bấm Bắt đầu xử lý. Đối chiếu lại thông tin hiển thị trên phần mềm nhập liệu. Không dùng tài khoản Bí thư trong ứng dụng. Sau khi nộp, kiểm tra lịch sử trước khi phê duyệt trên cổng.
5. Nếu phải chạy lại, kiểm tra báo cáo và trạng thái thật trước. Chọn lại Excel để bắt đầu lượt mới.

## Danh sách nhiều đơn vị

Dùng app-batch-template.csv: unit_code, username, password hiện hành, input_file, period bắt buộc. Có thể bỏ hẳn cột unit_name; package_code để người vận hành đối chiếu. Mỗi dòng dùng một tài khoản, mã và tệp XLSX riêng. Đường dẫn tương đối tính từ thư mục danh sách. Với mẫu nghiệp vụ, mã lấy từ tên tệp; kỳ trong A1 phải khớp danh sách. Với mẫu cũ không có trang nghiệp vụ, cần các ô khớp mã đơn vị và kỳ. Đây là bước sàng lọc, không chứng minh tệp có đúng 09 biểu.

Trước khi bắt đầu: hồ sơ đã được trả lại trên web, đúng kỳ, đã sao lưu và có cách khôi phục. Đối chiếu lại sau đồng bộ. Chỉ xác nhận xóa khi đúng thứ tự, giữ B2 tổng hợp. Kiểm tra đủ biểu và cảnh báo trước kết chuyển. Nếu ứng dụng hiện hộp xác nhận riêng, đọc kỹ và xử lý tại đó; công cụ không tự bấm Đồng ý. Xác nhận trước giao nộp và khi đối chiếu mã tra cứu mới. Dừng nếu không đọc được bằng chứng. Không gửi lại khi chưa xem lịch sử. Nhật ký CSV và JSONL: %LOCALAPPDATA%\VTVLAppBatchTool\logs.

# Trợ lý web VTVL · 0.2.2

Chrome Windows và macOS. Giải nén ZIP vào một thư mục cố định. Mở chrome://extensions, bật Chế độ dành cho nhà phát triển, chọn Tải tiện ích đã giải nén, chọn thư mục có manifest.json. Tắt bản cũ để tránh hai tiện ích chạy đồng thời. Tải lại trang cổng. Tệp ZIP không tự cài qua Chrome Web Store.

Từ ứng dụng Windows: chọn hồ sơ, nhập mã đối chiếu, bấm “Sao chép cho Chrome”. Mở tiện ích và dán vào “Nhận từ ứng dụng” (Ctrl+V hoặc ⌘V). Kiểm tra mã và kỳ trong phần Tìm một hồ sơ. Mã gói, nhóm và phiên bản phải lấy từ cổng. Dán nội dung mới sẽ xóa các trường này của hồ sơ cũ. Dữ liệu dán không thay đổi hàng đợi. Không dán thông tin đăng nhập. Khi đóng cửa sổ tiện ích, cần dán lại để tìm từng hồ sơ.

1. Đăng nhập đúng tài khoản Bí thư và chọn đúng phạm vi trên https://kekhaivtvl.dcs.vn/. Đối chiếu từng trang bằng mã đơn vị hoặc mã gói. Nút Tìm cần thêm kỳ, nhóm A/B và phiên bản. Tên đơn vị không bắt buộc và chỉ để hiển thị. Các trường nhận diện khác phải khớp đúng ô, đúng cột. Nếu nhiều dòng cùng khớp, tiện ích dừng, không dùng tên để chọn thay. Nếu cổng không hiển thị cột, phải kiểm tra thủ công.
2. Hàng đợi: dùng web-template.csv, mỗi dòng một định danh. Có thể dùng Excel với đúng một trang hiển thị hoặc JSON là mảng đối tượng cùng khóa, giá trị là chuỗi. Giới hạn 2 MB và 5.000 dòng. Không nhập mật khẩu. Mã có số 0 ở đầu cần lưu dạng văn bản. Tiện ích dừng ở dòng không khớp. Dấu viền trên trang có hiệu lực 12 giây.
3. Đây là bước đối chiếu. Người dùng tự nhập lý do trả, kiểm tra cấp trực tiếp, ý kiến và quyết định phê duyệt. Chỉ đóng gói sau khi kiểm đủ hồ sơ đã duyệt cùng nhóm, kỳ, phạm vi và phiên bản, kể cả các trang khác. Tự xác minh kết quả và biên nhận trên cổng. Không dùng nhật ký khớp dòng làm chứng cứ đã nộp.
4. Nhật ký lưu trong phiên Chrome, tối đa 5.000 lượt gần nhất. Xuất trước khi đóng trình duyệt. Khi đóng cửa sổ tiện ích, lượt còn lại không tự tiếp tục. Kiểm tra cập nhật mở trang phát hành nếu có bản mới. Tự tải và thay tệp, sau đó bấm Tải lại ở chrome://extensions.

Thư viện: SheetJS CE 0.20.3, bản phân phối chính thức https://cdn.sheetjs.com/xlsx-0.20.3/package/dist/xlsx.full.min.js, giấy phép Apache 2.0 tại vendor/LICENSE.txt.
