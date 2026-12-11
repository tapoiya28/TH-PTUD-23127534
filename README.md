# TH-PTUD-23127534

## QTKD tuần 05–07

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

Migration tạo bốn bảng cùng dữ liệu mẫu. Câu SQL kiểm tra trạng thái hợp đồng có trong [kịch bản demo](docs/tuan-07-thiet-ke-api.md).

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

## Kiểm thử tuần 07

Sau khi clone, cấu hình PostgreSQL, cập nhật migration và chạy API theo các bước trên. Dùng một cửa sổ PowerShell khác để chạy test. Chạy unit test riêng nếu chưa có PostgreSQL kiểm thử.

```powershell
dotnet test QTKD.slnx --filter "Category=Unit"
```

Để chạy cả hai nhóm, đặt `QTKD_TEST_POSTGRES` thành chuỗi kết nối tới máy chủ PostgreSQL kiểm thử, với tài khoản có quyền `CREATEDB` và database quản trị như `postgres`. Fixture tạo một database ngẫu nhiên có tiền tố `qtkd_test_`, áp dụng migration, khởi tạo API trong tiến trình test và xóa database đó sau khi chạy.

```powershell
$env:QTKD_TEST_POSTGRES = 'Host=localhost;Port=5432;Database=postgres;Username=qtkd_test;Password=<mat-khau-test>'
$testResults = Join-Path $PWD 'TestResults'
dotnet test QTKD.slnx --logger "trx;LogFileName=week07.trx" --results-directory $testResults
```

Chỉ chạy integration test bằng bộ lọc `--filter "Category=Integration"`. Các ca integration cần biến `QTKD_TEST_POSTGRES` và không lấy cấu hình từ database ứng dụng.

- [Thiết kế kiểm thử, danh sách API và demo](docs/tuan-07-thiet-ke-api.md)
- [Bảng TC01–TC08 và minh chứng](docs/tuan-07-kiem-thu.md)
