# Kết quả kiểm thử QTKD tuần 07

Chạy `dotnet test QTKD.slnx --configuration Release` với .NET SDK 10 và PostgreSQL 18. Kết quả **21 đạt, 0 lỗi, 0 bỏ qua**, gồm 11 unit test và 10 integration test. [Minh chứng TRX](minh-chung/week07.trx)

## Ma trận TC01–TC08

| Mã | Loại | Pass/Fail | Kết quả kiểm tra |
| --- | --- | --- | --- |
| TC01 | Tự động · Integration | Pass | POST Customer trả 201 và Location. GET và PostgreSQL xác nhận năm trường và trạng thái Active. |
| TC02 | Tự động · Integration | Pass | POST thiếu mã số thuế, email, điện thoại và địa chỉ trả 400 với lỗi theo trường. PostgreSQL xác nhận không có bản ghi mới. |
| TC03 | Tự động · Unit, integration | Pass | Cập nhật ngày ở Draft trả 200. PostgreSQL lưu đúng ngày và giữ Draft. Unit test kiểm tra thêm quyền sửa ở RevisionRequested. |
| TC04 | Tự động · Unit, integration | Pass | Sửa ngày hoặc nội dung khi PendingApproval trả 409. Trạng thái, ngày, nội dung, thời điểm gửi và phiên bản không đổi. |
| TC05 | Tự động · Unit, integration | Pass | Submit thiếu ngày hoặc nội dung trả 400 và giữ Draft. Unit test kiểm tra thêm ngày đảo ngược và khách hàng Inactive. |
| TC06 | Tự động · Unit, integration | Pass | Tạo Customer và Contract, thử gửi thiếu dữ liệu, bổ sung rồi gửi. HTTP trả 200, GET và PostgreSQL cùng xác nhận PendingApproval và thời điểm gửi. |
| TC07 | Tự động · Unit, integration | Pass | PUT kèm `status: "Approved"` trả 400 tại trường `status`. PostgreSQL xác nhận hợp đồng nháp và phiên bản giữ nguyên. |
| TC08 | Tự động · Unit, integration | Pass | Lần gửi lặp trả 409 và giữ nguyên thời điểm gửi lẫn phiên bản. Hai request đồng thời trả đúng một 200 và một 409. |

Toàn bộ TC01–TC08 được tự động hóa. Test chạy API bằng TestServer và đọc lại PostgreSQL qua DbContext riêng. Điểm thành công được kiểm tra bằng mã HTTP, JSON và trạng thái đã lưu.

Demo cũng được chạy bằng tiến trình API riêng trên bản clone cục bộ có áp dụng thay đổi tuần 07. Sau khi cấu hình `appsettings.json` và áp dụng đủ bốn migration, luồng HTTP trả 400 khi thiếu dữ liệu, lưu PendingApproval khi bổ sung đủ và trả 409 khi gửi lại. SQL xác nhận kết quả. Chạy lại `dotnet test` trên bản clone đạt 21/21.

## Lỗi phát hiện và đã sửa

Hai test hồi quy đều thất bại khi chạy trên bản tuần 06, sau đó đạt trong bộ kiểm thử tuần 07. Commit sửa cả hai lỗi là `1d5bba6`.

| Lỗi | Tái hiện | Nguyên nhân và cách sửa |
| --- | --- | --- |
| API nhận payload sửa hợp đồng có `status: "Approved"` | Gửi `PUT /api/contracts/{id}/details` với một hợp đồng Draft và body có thêm trường `status`. Trước sửa, API bỏ qua trường này và vẫn cập nhật các trường hợp lệ. | Trình đọc JSON bỏ qua thuộc tính ngoài DTO theo mặc định. DTO ghi hợp đồng nay từ chối thuộc tính ngoài schema. API trả 400 trước khi thực hiện cập nhật. |
| Thông báo submit mô tả sai trạng thái được phép | Gọi submit với hợp đồng RevisionRequested. API trả 409 nhưng thông báo cũ nói trạng thái này có thể gửi. | Thông báo lỗi lệch với điều kiện thực tế của service. Thông báo đã sửa thành `Only draft contracts can be submitted.` |

## Giới hạn còn lại

Bản thực hành vẫn mô phỏng Approval bằng trạng thái, thời điểm gửi và token phiên bản. Quyền người gửi, lịch sử lượt duyệt và danh sách tệp bắt buộc chính thức chưa thuộc phạm vi kiểm thử hiện tại.
