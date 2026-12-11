# Thiết kế và API dùng trong kiểm thử tuần 07

```mermaid
flowchart LR
    Test["xUnit integration test"] --> Host["WebApplicationFactory · HTTP"]
    Host --> Controller["ASP.NET Core Controllers"]
    Controller --> Service["QtkdService"]
    Service --> Repository["QtkdRepository · EF Core"]
    Repository --> Database[("PostgreSQL · qtkd_test_*")]
    Unit["xUnit unit test"] --> Service
    Service -. "Trong unit test" .-> Stub["Repository stub"]
```

Integration test gọi HTTP qua TestServer để đi qua model binding, middleware, controller và service. Fixture áp dụng migration của ứng dụng và đọc lại dữ liệu bằng một DbContext mới. Unit test gọi service với repository stub để kiểm tra cả trạng thái và số lần lưu.

| Nhóm | API đang có |
| --- | --- |
| Customer | `GET /api/customers`, `GET /api/customers/{id}`, `POST /api/customers`, `PUT /api/customers/{id}` |
| Contract | `GET /api/contracts`, `GET /api/contracts/{id}`, `POST /api/contracts`, `PUT /api/contracts/{id}/dates`, `PUT /api/contracts/{id}/details`, `POST /api/contracts/{id}/submit` |
| Pricing | `GET /api/price-lists`, `GET /api/price-lists/{id}`, `POST /api/price-lists`, `GET /api/price-lists/{id}/items`, `GET /api/price-lists/{id}/items/{serviceCode}`, `POST /api/price-lists/{id}/items` |

## Demo tuần 06

1. `POST /api/customers` với body dưới đây. Nhận HTTP 201, ghi lại ID khách hàng.
2. `POST /api/contracts` với số hợp đồng duy nhất, ID khách hàng và ngày bắt đầu. Nhận HTTP 201, ghi lại ID hợp đồng.
3. `POST /api/contracts/{id}/submit` chưa có đủ ngày hoặc nội dung nhận HTTP 400. GET cùng ID vẫn trả `Draft`.
4. `PUT /api/contracts/{id}/dates` bổ sung hai ngày. `PUT /api/contracts/{id}/details` bổ sung tiêu đề và mô tả.
5. POST submit không cần body. HTTP 200 trả hợp đồng có `status: "PendingApproval"` và `submittedAt`. GET chi tiết và SQL xác nhận cùng trạng thái. Gửi lần hai trả HTTP 409.

```json
{"name":"Công ty Minh Phát","taxCode":"DEMO-MP-001","email":"kinhdoanh@minhphat.example","phone":"0900000001","address":"TP. Hồ Chí Minh"}
```

```json
{"contractNo":"HD-DEMO-W07","customerId":1,"startDate":"2026-12-01"}
```

```json
{"startDate":"2026-12-01","endDate":"2027-11-30"}
```

```json
{"title":"Hợp đồng dịch vụ Minh Phát","description":"Cung cấp dịch vụ vận chuyển."}
```

Thay `customerId` bằng ID trả về ở bước 1. Đối chiếu trong PostgreSQL của API, dùng số hợp đồng đã tạo.

```sql
SELECT "ContractNo", "Status", "SubmittedAt"
FROM "Contracts"
WHERE "ContractNo" = 'HD-DEMO-W07';
```

API dùng Problem Details cho lỗi đầu vào và nghiệp vụ. Hai trường nội dung bắt buộc là giả định của bản demo CTR-02. Các API ghi hợp đồng từ chối thuộc tính ngoài DTO như `status` trong payload tạo hoặc sửa. Luồng gửi duyệt mô phỏng bằng trạng thái, thời điểm gửi và token phiên bản trên hợp đồng.
