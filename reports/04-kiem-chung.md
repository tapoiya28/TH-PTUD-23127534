# Kiểm chứng API và tái lập môi trường

Ngày kiểm tra 27/11/2026. Môi trường dùng Windows, .NET SDK 10.0.402, PostgreSQL 18.3 và Newman để chạy Postman Collection.

| Hạng mục | Kết quả |
| --- | --- |
| Khôi phục công cụ và build solution | Thành công trực tiếp từ repo và từ bản sao nguồn sạch. Sandbox báo NU1900 vì chặn tra cứu dữ liệu lỗ hổng NuGet. Build hoàn tất với 0 lỗi. |
| Migration `20261127103720_InitialCreate` | Áp dụng thành công lên hai database rỗng độc lập. EF xác nhận model khớp migration trong repo. |
| Schema PostgreSQL | `verify.sql` xác nhận bốn khóa chính, hai khóa ngoại, khóa ghép của `PriceItems` và các ràng buộc ngày, trạng thái, đơn giá. |
| API đọc | Swagger UI và tài liệu OpenAPI phản hồi. Newman gọi `GET /api/customers`, `GET /api/contracts/-1` và `GET /api/price-lists`. Kết quả khớp với dữ liệu mẫu đọc bằng SQL. |
| Postman Collection | Hai lần chạy, mỗi lần 13 request và 19 kiểm tra đều đạt. |
| Gửi hợp đồng mẫu | Trên database của bản sao sạch, bổ sung ngày 30/11/2027 cho `HD-2026-018` rồi gửi. API và SQL cùng xác nhận `PendingApproval` với `SubmittedAt` có giá trị. |

## Các tình huống kiểm tra qua HTTP

1. Đọc khách hàng, hợp đồng và bảng giá mẫu. ID hợp đồng không tồn tại trả 404.
2. Tạo khách hàng và hợp đồng nháp. Cả hai request trả 201.
3. Gửi thiếu ngày kết thúc hoặc cập nhật khoảng ngày đảo ngược trả 400.
4. Cập nhật đủ ngày và gửi duyệt trả 200. GET sau đó đọc lại `PendingApproval`.
5. Gửi lần hai hoặc sửa ngày sau khi gửi trả 409.

## Kiểm tra từ bản sao sạch

Bản sao được tạo ở thư mục riêng trên cùng máy, gồm mã nguồn, solution, tool manifest, README và tài liệu đi kèm. Bắt đầu với database rỗng riêng, chạy `dotnet tool restore`, build, cập nhật migration, khởi động API và chạy bộ Postman. API kiểm tra ở cổng 5187 cho repo và 5188 cho bản sao để hai tiến trình chạy độc lập. Cổng mặc định trong README là 5186.

Tại thời điểm chạy migration, truy vấn đối chiếu thấy hai khách hàng, một hợp đồng `Draft`, một bảng giá và hai mục giá. Sau khi chạy collection có thêm một khách hàng và một hợp đồng chờ duyệt do collection tạo. Thao tác gửi trên chính `HD-2026-018` được kiểm tra trong database của bản sao để hợp đồng mẫu trên database kiểm tra chính vẫn là `Draft`. [Postman Collection](QTKD.postman_collection.json) · [Truy vấn PostgreSQL](verify.sql)
