# TH-PTUD-23127534

## QTKD tuần 05

ASP.NET Core Web API (.NET 10, C#, EF Core, Npgsql) lưu dữ liệu khách hàng, hợp đồng và bảng giá trên PostgreSQL. Kịch bản thực hành theo dõi hợp đồng `HD-2026-018` của Công ty Minh Phát từ nháp đến chờ duyệt.

### Chuẩn bị database

Cài .NET SDK 10, PostgreSQL và `psql`. Tạo một database PostgreSQL rỗng (ví dụ `qtkd_week05`) do tài khoản phát triển sở hữu. Nếu chưa có `QTKD.API/appsettings.json`, chạy lệnh sau từ thư mục chứa `QTKD.slnx`.

```powershell
Copy-Item QTKD.API/appsettings.example.json QTKD.API/appsettings.json
```

Mở `QTKD.API/appsettings.json` và điền chuỗi kết nối PostgreSQL vào `ConnectionStrings.Qtkd`. Git bỏ qua tệp cấu hình cục bộ này. Nếu phiên PowerShell còn biến `ConnectionStrings__Qtkd` từ cách cấu hình cũ, chạy `Remove-Item Env:ConnectionStrings__Qtkd -ErrorAction SilentlyContinue` để ASP.NET Core dùng giá trị trong JSON.

### Khôi phục công cụ và áp dụng migration

```powershell
dotnet tool restore
dotnet build QTKD.slnx
dotnet ef database update --project QTKD.API --no-build
dotnet run --project QTKD.API --no-build
```

Migration tạo bốn bảng cùng dữ liệu mẫu. Trong một terminal khác, dùng `psql` đối chiếu khóa và dữ liệu. PostgreSQL sẽ hỏi mật khẩu nếu cấu hình máy chủ yêu cầu.

```powershell
psql -h localhost -p 5432 -U qtkd -d qtkd_week05 -v ON_ERROR_STOP=1 -f reports/verify.sql
```

### Thử API

Mở [Swagger UI](http://localhost:5186/swagger/index.html) và dùng **Try it out**.

| Request | Kết quả trên database mới |
| --- | --- |
| `GET /api/customers` | HTTP 200, Công ty Minh Phát (`-1`) và Công ty An Bình (`-2`). |
| `GET /api/contracts` | HTTP 200, danh sách hợp đồng theo ID tăng dần. Trả `[]` khi chưa có hợp đồng. |
| `GET /api/contracts/-1` | HTTP 200, hợp đồng `HD-2026-018` của khách hàng `-1` ở `Draft`, ngày kết thúc trống. |
| `GET /api/price-lists` | HTTP 200, một bảng giá mẫu có hai mục. |

### Thông tin chi tiết trên API

| Dữ liệu | Trường bổ sung |
| --- | --- |
| Khách hàng | `name`, `taxCode`, `email`, `phone`, `address` đều bắt buộc khi tạo hoặc cập nhật. |
| Hợp đồng | `title`, `description`, `totalValue`, `currency`, và thông tin khách hàng trong `customer`. |
| Bảng giá | `expirationDate`, `description`, `currency`. |
| Mục giá | `serviceName`, `unit`, `description`. |

Chạy `dotnet ef database update --project QTKD.API` để bổ sung các cột mới vào database hiện có. Các bản ghi cũ có thể trả `null` cho thông tin chưa được bổ sung.

Khi tạo hợp đồng, có thể gửi thêm bốn trường chi tiết. Để thay thế các trường này trên bản nháp, gọi `PUT /api/contracts/{id}/details` với JSON sau.

```json
{
  "title": "Hợp đồng dịch vụ Minh Phát",
  "description": "Cung cấp dịch vụ theo thỏa thuận",
  "totalValue": 15000000,
  "currency": "VND"
}
```

Các trường chi tiết có thể bỏ trống. Khi ghi giá trị hợp đồng, gửi cả `totalValue` và `currency`.

Có thể import bộ Postman và dùng **Run collection** để chạy cả API đọc lẫn luồng tạo khách hàng, lập hợp đồng, bổ sung ngày và gửi duyệt. Collection tạo thêm bản ghi trên database đang kết nối. [Postman Collection](reports/QTKD.postman_collection.json)

### Báo cáo

1. [Kiến trúc và trách nhiệm từng tầng](reports/01-kien-truc.md)
2. [Mô hình PostgreSQL, ràng buộc và migration](reports/02-co-so-du-lieu.md)
3. [API và kịch bản trình bày Minh Phát](reports/03-api-va-demo.md)
4. [Kết quả kiểm chứng và tái lập](reports/04-kiem-chung.md)
5. [Giải thích từng file, lớp và phương thức](reports/05-giai-thich-ma-nguon.md)
6. [API tuần 06](reports/06-tuan-06-api.md)
7. [Đối chiếu US03, CTR-01 đến CTR-03 và kịch bản demo](reports/07-tuan-06-us03.md)
