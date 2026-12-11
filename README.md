# QTKD Web API

Dự án thực hành quản lý khách hàng, hợp đồng và bảng giá. Hợp đồng được tạo ở trạng thái nháp và có thể gửi trình duyệt khi đủ điều kiện. Dự án sử dụng ASP.NET Core Web API trên .NET 10, EF Core và PostgreSQL.

- `QTKD.API/` chứa mã nguồn API và migration.
- `tests/QTKD.Tests/` chứa unit test và integration test xUnit.

## Yêu cầu

- .NET SDK 10
- PostgreSQL đang chạy và một database rỗng do tài khoản phát triển sở hữu

## Cách chạy API

1. Mở PowerShell tại thư mục chứa `QTKD.slnx`. Nếu chưa có `appsettings.json`, tạo từ tệp mẫu.

   ```powershell
   Copy-Item QTKD.API/appsettings.example.json QTKD.API/appsettings.json
   ```

2. Mở `QTKD.API/appsettings.json`. Trong `ConnectionStrings.Qtkd`, điền host, cổng, tên database, tài khoản và mật khẩu PostgreSQL của bạn. Tệp cấu hình này được Git bỏ qua.

3. Khôi phục công cụ, cập nhật database và chạy API.

   ```powershell
   dotnet tool restore
   dotnet ef database update --project QTKD.API
   dotnet run --project QTKD.API --no-build
   ```

Migration tạo schema và dữ liệu mẫu. Mở [Swagger UI](http://localhost:5186/swagger/index.html) và thử `GET /api/customers`, `GET /api/contracts` hoặc `GET /api/price-lists`.

## Cách chạy kiểm thử

Chạy unit test mà không cần PostgreSQL.

```powershell
dotnet test QTKD.slnx --filter "Category=Unit"
```

Để chạy toàn bộ, đặt `QTKD_TEST_POSTGRES` trong cùng phiên PowerShell. Thay thông tin mẫu bằng tài khoản PostgreSQL kiểm thử có quyền `CREATEDB`. Integration test tự tạo database riêng, áp dụng migration và xóa database đó sau khi chạy. Có thể chạy test trực tiếp mà không cần khởi động API trước.

```powershell
$env:QTKD_TEST_POSTGRES = 'Host=localhost;Port=5432;Database=postgres;Username=qtkd_test;Password=<mat-khau-test>'
dotnet test QTKD.slnx
```
