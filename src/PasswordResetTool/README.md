# Đổi mật khẩu · 0.2.2

Windows x64 · Cần Microsoft Edge WebView2 Runtime và phần mềm nhập liệu riêng. Bản thử có giám sát, chưa nghiệm thu trên Windows thật. Chỉ dùng dữ liệu thử và môi trường được cấp quyền.

Đóng hai công cụ VTVL cũ, chạy bộ cài cùng tên, mở từ lối tắt sau khi cài. Mở đúng một cửa sổ HỆ THỐNG NHẬP LIỆU tại màn đăng nhập. Mở công cụ, chọn tệp danh sách, kiểm tra số dòng rồi bấm Bắt đầu. Xác nhận đúng đường dẫn phần mềm chính thức trước khi tiếp tục. Không điều khiển đồng thời. Dừng ngăn thao tác tiếp theo, không thu hồi lệnh đã gửi. Nếu có lỗi, đối chiếu trạng thái trên phần mềm và máy chủ; không chạy lại cả danh sách.

Danh sách: CSV UTF-8 phân tách bằng dấu phẩy, hoặc XLSX/XLSM với đúng một trang hiển thị. Đặt mã, tài khoản, mật khẩu và kỳ ở dạng văn bản. Không dùng công thức hay dòng ẩn. Danh sách không quá 5.000 dòng. Không gửi tệp chứa mật khẩu cho người khác. Báo cáo chứa mã, tên đơn vị và tài khoản: lưu tại nơi hạn chế truy cập.

Dùng accounts-template.csv. Không cần mã hoặc tên đơn vị để đổi mật khẩu. Vẫn đọc được danh sách cũ có hai cột này. Bắt buộc username, temporary_password và new_password riêng, không trùng. Với một tài khoản có thể bỏ hẳn cột new_password và nhập khi chạy. Không dùng lại mật khẩu mặc định của phiên bản cũ. Không ghi mật khẩu vào cột ghi chú hay cột khác.

Chỉ xử lý màn bắt buộc đổi có đủ nhãn và định danh. Nếu đã lưu nhưng chưa xác minh, kiểm tra trực tiếp, không thử lặp mật khẩu cũ. Khi thành công, cập nhật danh sách hồ sơ riêng bằng mật khẩu hiện hành. Nhật ký CSV và JSONL: %LOCALAPPDATA%\VTVLPasswordResetTool\logs.
