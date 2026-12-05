# Kiến trúc QTKD tuần 05

[Giải thích chi tiết từng file, lớp và phương thức](05-giai-thich-ma-nguon.md)

Ứng dụng cung cấp API đọc khách hàng, hợp đồng và bảng giá từ PostgreSQL. Kịch bản Minh Phát minh họa việc lập nháp, bổ sung ngày kết thúc và gửi hợp đồng vào trạng thái chờ duyệt. Tuần 06 có thể tiếp tục từ các bản ghi và migration đã có.

```mermaid
flowchart LR
    Client["Swagger / Postman"] --> Controller["Controllers"]
    Controller --> Service["IQtkdService / QtkdService"]
    Service --> Repo["IQtkdRepository / QtkdRepository"]
    Repo --> EF["QtkdDbContext / EF Core"]
    EF --> DB[(PostgreSQL)]
```

| Thư mục | Trách nhiệm |
| --- | --- |
| `Controllers`, `DTOs` | Khai báo HTTP route, nhận và kiểm tra hình dạng JSON, trả DTO và mã HTTP. |
| `Interfaces`, `Services` | Xử lý quy tắc nháp, ngày hợp đồng, trạng thái khách hàng và gửi duyệt. |
| `Repositories` | Truy vấn và ghi dữ liệu qua EF Core. Chuyển lỗi trùng số hợp đồng và xung đột cập nhật thành lỗi nghiệp vụ. |
| `Entities`, `Data`, `Migrations` | Định nghĩa thực thể, quan hệ, ràng buộc và lịch sử schema. |
| `Exceptions`, `Middleware` | Trả Problem Details thống nhất cho lỗi nghiệp vụ. |

Cấu trúc tham chiếu từ `CourseEF_DB.API` gồm Controller → Service → Repository, DbContext, DTO, middleware và migration trong cùng một Web API project. Constructor injection nối các tầng trong `Program.cs`. API đọc dùng truy vấn EF không theo dõi thay đổi. API ghi theo dõi hợp đồng để ghi trạng thái và thời điểm gửi trong một lần lưu.

Đặc tả tuần 05 trong đề bài là cơ sở cho mô hình này. Hai trạng thái hợp đồng, khóa ghép cho mục giá và quy tắc khách hàng Active là các quyết định triển khai của bản thực hành. Vai trò Nhân viên Kinh doanh được mô phỏng qua Postman. Xác thực, phân quyền, quyết định phê duyệt, thanh toán, giao diện và ký điện tử nằm ngoài bản triển khai.
