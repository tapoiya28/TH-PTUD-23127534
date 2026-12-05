# Mô hình dữ liệu và migration

```mermaid
erDiagram
    CUSTOMERS ||--o{ CONTRACTS : "CustomerId"
    PRICELISTS ||--o{ PRICEITEMS : "PriceListId"
```

| Bảng | Khóa | Dữ liệu và ràng buộc |
| --- | --- | --- |
| `Customers` | `Id` | `Name` tối đa 200 ký tự. `Status` lưu dạng chuỗi. |
| `Contracts` | `Id`, FK `CustomerId` | `ContractNo` duy nhất, tối đa 40 ký tự. Hai ngày dùng kiểu `date` và được phép bỏ trống ở nháp. Cột `Version` hỗ trợ phát hiện cập nhật đồng thời. |
| `PriceLists` | `Id` | `Name` và ngày hiệu lực `EffectiveDate`. |
| `PriceItems` | `(PriceListId, ServiceCode)`, FK `PriceListId` | Mã dịch vụ tối đa 40 ký tự. Đơn giá dùng `numeric(18,2)` và có ràng buộc không âm. |

Khóa ngoại khách hàng dùng `RESTRICT` để giữ tham chiếu của hợp đồng. Khóa ngoại bảng giá dùng `CASCADE` vì mục giá thuộc bảng giá. PostgreSQL kiểm tra thứ tự ngày khi có đủ hai ngày. Ràng buộc trạng thái yêu cầu `SubmittedAt` trống khi `Draft` và bắt buộc đủ hai ngày cùng thời điểm gửi khi `PendingApproval`.

## Dữ liệu sau migration đầu tiên

| Thực thể | Dữ liệu mẫu |
| --- | --- |
| Khách hàng | Công ty Minh Phát (`-1`) và Công ty An Bình (`-2`), đều `Active`. |
| Hợp đồng | `HD-2026-018` (`-1`) của Minh Phát, bắt đầu 01/12/2026, thiếu ngày kết thúc, ở `Draft`. |
| Bảng giá | Bảng giá dịch vụ 2026 (`-1`), hiệu lực 01/01/2026. |
| Mục giá | `DV-001` giá 1.500.000 và `DV-002` giá 2.500.000. |

Migration `InitialCreate` chèn dữ liệu mẫu khi cập nhật database. ID âm dành cho bản ghi mẫu để ID dương do PostgreSQL sinh cho bản ghi tạo qua API. Các lần khởi động ứng dụng chỉ truy vấn dữ liệu hiện có. Tuần 06 tiếp tục bằng migration mới và giữ lịch sử trong `__EFMigrationsHistory`. [Câu lệnh đối chiếu PostgreSQL](verify.sql)
