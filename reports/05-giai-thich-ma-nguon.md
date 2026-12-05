# Giải thích mã nguồn QTKD tuần 05

Mỗi yêu cầu HTTP đi từ **Controller → Service → Repository → DbContext → PostgreSQL**. Controller nhận và trả dữ liệu theo DTO. Service quyết định thao tác có hợp lệ về nghiệp vụ hay không. Repository đọc hoặc ghi entity qua EF Core. Middleware xử lý lỗi phát sinh trong luồng này.

## Entities — Dữ liệu nghiệp vụ lưu trong database

| File | Thành phần và vai trò |
| --- | --- |
| [Customer.cs](../QTKD.API/Entities/Customer.cs) | `Id` định danh khách hàng. `Name` lưu tên như Công ty Minh Phát. `CustomerStatus` định nghĩa `Active` và `Inactive`. Khách hàng mới mặc định `Active`. Service kiểm tra trạng thái này khi lập và gửi hợp đồng. |
| [Contract.cs](../QTKD.API/Entities/Contract.cs) | `Id` là khóa kỹ thuật, còn `ContractNo` là số nghiệp vụ như `HD-2026-018`. `CustomerId` tham chiếu khách hàng. `StartDate` và `EndDate` dùng `DateOnly?` để bản nháp có thể thiếu ngày. `ContractStatus` gồm `Draft` và `PendingApproval`. `SubmittedAt` lưu thời điểm gửi. `Version` là GUID dùng để phát hiện cập nhật đồng thời. |
| [PriceList.cs](../QTKD.API/Entities/PriceList.cs) | `Id`, `Name` và `EffectiveDate` định danh, đặt tên và xác định ngày hiệu lực của bảng giá. `Items` là thuộc tính điều hướng EF dùng để đọc các mục giá của bảng. |
| [PriceItem.cs](../QTKD.API/Entities/PriceItem.cs) | `PriceListId` trỏ tới bảng giá. `ServiceCode` định danh dịch vụ trong bảng đó. Hai trường tạo khóa chính ghép, nên một mã dịch vụ có thể xuất hiện trong nhiều bảng giá. `UnitPrice` dùng `decimal` cho giá trị tiền. |

## DTOs — Dữ liệu trao đổi qua HTTP

[QtkdDtos.cs](../QTKD.API/DTOs/QtkdDtos.cs) chứa các kiểu input và output. Controller nhận DTO tạo hoặc sửa. Service chuyển entity thành DTO khi trả dữ liệu.

| Kiểu | Vai trò |
| --- | --- |
| `CreateCustomerDto` | Nhận tên bắt buộc, tối đa 200 ký tự. Service cắt khoảng trắng đầu cuối trước khi lưu. |
| `CustomerDto` | Trả ID, tên và trạng thái khách hàng. |
| `CreateContractDto` | Nhận số hợp đồng bắt buộc, tối đa 40 ký tự, ID khách hàng và hai ngày có thể bỏ trống. |
| `UpdateContractDatesDto` | Nhận toàn bộ cặp ngày thay thế. Trường ngày bỏ trống trong JSON sẽ được ghi thành `null` nếu hợp đồng còn nháp. |
| `ContractDto` | Trả ID, số hợp đồng, khách hàng, ngày, trạng thái và thời điểm gửi. `Version` được giữ trong tầng dữ liệu. |
| `PriceListDto`, `PriceItemDto` | Trả thông tin bảng giá và danh sách mục gồm mã dịch vụ và đơn giá. Mục được đặt bên trong bảng giá tương ứng. |

## Controllers — Điểm vào HTTP

| File | Action |
| --- | --- |
| [CustomersController.cs](../QTKD.API/Controllers/CustomersController.cs) | `GetAll` xử lý `GET /api/customers`. `GetById` xử lý `GET /api/customers/{id}`. `Create` gọi service để tạo khách hàng và dùng `CreatedAtAction` để trả 201 cùng header `Location` trỏ tới action đọc chi tiết. |
| [ContractsController.cs](../QTKD.API/Controllers/ContractsController.cs) | `GetById` đọc hợp đồng. `Create` tạo nháp và trả 201 cùng `Location`. `UpdateDates` xử lý `PUT /api/contracts/{id}/dates`. `Submit` xử lý `POST /api/contracts/{id}/submit` và chỉ cần ID từ URL. |
| [PriceListsController.cs](../QTKD.API/Controllers/PriceListsController.cs) | `GetAll` xử lý `GET /api/price-lists`, trả bảng giá kèm các mục giá. |

`[ApiController]` cho phép ASP.NET Core tự trả 400 khi JSON hoặc dữ liệu có gắn thuộc tính validation không hợp lệ. Các action chuyển `CancellationToken` xuống service và repository để truy vấn có thể nhận tín hiệu hủy của request.

## Interfaces và Services — Quy tắc nghiệp vụ

[IQtkdService.cs](../QTKD.API/Interfaces/IQtkdService.cs) khai báo các thao tác bất đồng bộ và kiểu DTO tương ứng. Controller phụ thuộc interface này. DI tạo `QtkdService` khi xử lý request.

[QtkdService.cs](../QTKD.API/Services/QtkdService.cs) triển khai các thao tác sau.

| Phương thức | Xử lý |
| --- | --- |
| `GetCustomersAsync`, `GetCustomerAsync` | Đọc khách hàng và chuyển sang `CustomerDto`. Đọc theo ID trả 404 nếu thiếu bản ghi. |
| `CreateCustomerAsync` | Chuẩn hóa tên, tạo entity có mặc định `Active`, gọi repository lưu và trả DTO chứa ID mới. |
| `GetContractAsync` | Đọc hợp đồng theo ID ở chế độ không theo dõi và chuyển sang `ContractDto`. |
| `CreateContractAsync` | Kiểm tra thứ tự ngày, tìm khách hàng và yêu cầu `Active`. Cắt khoảng trắng của số hợp đồng, tạo `Draft` và lưu. |
| `UpdateContractDatesAsync` | Nạp hợp đồng có theo dõi thay đổi, yêu cầu `Draft`, kiểm tra thứ tự ngày rồi ghi cả hai ngày. |
| `SubmitContractAsync` | Nạp hợp đồng có theo dõi thay đổi, yêu cầu `Draft`, đủ hai ngày và khách hàng `Active`. Đặt `PendingApproval` và giờ UTC trước khi lưu. |
| `GetPriceListsAsync` | Chuyển bảng giá và các mục sang DTO. Sắp mục theo mã dịch vụ bằng so sánh thứ tự ký tự. |

Các phương thức nội bộ dùng chung quy tắc kiểm tra. `FindCustomerAsync` và `FindContractAsync` chuyển kết quả rỗng thành 404. `RequireDraft` và `RequireActiveCustomer` trả 409 khi trạng thái cản trở thao tác. `ValidateDates` trả 400 nếu ngày bắt đầu sau ngày kết thúc, đồng thời chấp nhận thiếu ngày đối với bản nháp. Hai overload `ToDto` đóng gói dữ liệu khách hàng và hợp đồng để trả về API.

## Repositories và Data — Truy cập PostgreSQL

[IQtkdRepository.cs](../QTKD.API/Repositories/IQtkdRepository.cs) khai báo các thao tác đọc và ghi bằng entity. Service dùng interface này để gọi truy cập dữ liệu. [QtkdRepository.cs](../QTKD.API/Repositories/QtkdRepository.cs) triển khai các thao tác qua EF Core.

| Phương thức repository | Xử lý dữ liệu |
| --- | --- |
| `GetCustomersAsync`, `GetCustomerAsync` | Dùng `AsNoTracking` cho truy vấn đọc. Danh sách sắp theo ID, truy vấn chi tiết lọc theo khóa. |
| `AddCustomerAsync`, `AddContractAsync` | Thêm entity vào DbContext và gọi `SaveChangesAsync`. Khi thêm hợp đồng, lỗi PostgreSQL trùng số được đổi thành 409 và lỗi khóa ngoại khách hàng thành 404. |
| `GetContractAsync` | Chọn `AsNoTracking` khi đọc, hoặc `AsTracking` khi service chuẩn bị sửa hoặc gửi. |
| `SaveContractAsync` | Đổi `Version` rồi lưu. EF so sánh phiên bản đọc ban đầu với phiên bản hiện tại trong database. Nếu một yêu cầu khác đã thay đổi hàng, repository chuyển lỗi đồng thời thành 409. |
| `GetPriceListsAsync` | Dùng `Include` nạp các mục giá, sắp bảng theo ngày hiệu lực giảm dần rồi theo ID. |

[QtkdDbContext.cs](../QTKD.API/Data/QtkdDbContext.cs) khai báo bốn `DbSet` đại diện cho các tập dữ liệu. `OnModelCreating` cấu hình khóa ngoại, khóa ghép, số hợp đồng duy nhất, cách lưu enum thành chuỗi, kiểu tiền và concurrency token. Hàm này cũng định nghĩa ràng buộc ngày và trạng thái hợp đồng, cùng seed có ID âm để PostgreSQL sinh ID dương cho dữ liệu thêm qua API. [Báo cáo mô hình dữ liệu](02-co-so-du-lieu.md)

## Exceptions và Middleware — Chuyển lỗi thành phản hồi HTTP

| File | Xử lý |
| --- | --- |
| [BusinessException.cs](../QTKD.API/Exceptions/BusinessException.cs) | Lớp lỗi chứa `StatusCode` và thông điệp. Ví dụ, service ném lỗi 400 nếu gửi hợp đồng thiếu ngày, repository ném lỗi 409 nếu trùng số hợp đồng. |
| [BusinessExceptionMiddleware.cs](../QTKD.API/Middleware/BusinessExceptionMiddleware.cs) | `InvokeAsync` gọi phần tiếp theo của pipeline. Nếu bắt được `BusinessException` trước khi phản hồi bắt đầu, middleware dùng `Results.Problem` để trả mã HTTP và nội dung Problem Details. Lỗi ngoài dự kiến đi qua `UseExceptionHandler` trong `Program.cs`. |

## Migrations — Lịch sử cấu trúc PostgreSQL

| File | Vai trò |
| --- | --- |
| [20261127103720_InitialCreate.cs](../QTKD.API/Migrations/20261127103720_InitialCreate.cs) | `Up` tạo bảng, khóa, chỉ mục, ràng buộc và chèn dữ liệu mẫu. `Down` gỡ các bảng của migration theo thứ tự phù hợp với quan hệ khóa ngoại. |
| [20261127103720_InitialCreate.Designer.cs](../QTKD.API/Migrations/20261127103720_InitialCreate.Designer.cs) | EF sinh metadata định danh migration và mô hình đích tại thời điểm migration này được tạo. |
| [QtkdDbContextModelSnapshot.cs](../QTKD.API/Migrations/QtkdDbContextModelSnapshot.cs) | Ảnh chụp mô hình của migration mới nhất. Khi tạo migration tiếp theo, EF so sánh mô hình hiện tại với snapshot để tính phần thay đổi. |

## Khởi động, cấu hình và công cụ

| File | Vai trò |
| --- | --- |
| [Program.cs](../QTKD.API/Program.cs) | Đọc `ConnectionStrings:Qtkd`, cấu hình Npgsql, đăng ký DbContext, service và repository theo phạm vi request, đăng ký controller, JSON enum dạng chuỗi, xử lý lỗi và Swagger khi chạy Development. `MapControllers` nối các route và `Run` khởi động host. |
| [QTKD.API.csproj](../QTKD.API/QTKD.API.csproj) | Khai báo ASP.NET Core Web SDK, `net10.0`, nullable reference types và các gói EF Core Design, Npgsql, Swashbuckle. `UserSecretsId` định danh chỗ lưu secret cục bộ nếu dùng User Secrets. |
| [Properties/launchSettings.json](../QTKD.API/Properties/launchSettings.json) | Cấu hình profile `dotnet run` mặc định, môi trường Development và cổng HTTP 5186. |
| [QTKD.slnx](../QTKD.slnx), [dotnet-tools.json](../dotnet-tools.json) | Solution tập hợp project API. Tool manifest cố định `dotnet-ef` phiên bản 10.0.13 để làm việc với migration. |
| [.gitignore](../.gitignore) | Loại các thư mục build, tệp IDE và cấu hình cục bộ như `.env` khỏi danh sách tệp Git thêm mặc định. |
| [verify.sql](verify.sql), [QTKD.postman_collection.json](QTKD.postman_collection.json) | SQL đối chiếu schema và các bản ghi. Postman Collection chạy kiểm tra HTTP và kịch bản gửi duyệt. |

## Lần theo một yêu cầu gửi trình duyệt

1. Với hợp đồng mẫu, `PUT /api/contracts/-1/dates` báo cho `ContractsController.UpdateDates` lưu ngày bắt đầu và ngày kết thúc. Service chỉ cho sửa khi bản ghi còn `Draft`.
2. `POST /api/contracts/-1/submit` đến `ContractsController.Submit`, gọi `IQtkdService.SubmitContractAsync`. Service đọc hợp đồng và khách hàng, kiểm tra các điều kiện rồi gán trạng thái và thời điểm gửi.
3. Repository đổi `Version`. EF Core gửi lệnh cập nhật hàng hợp đồng sang PostgreSQL. Nếu lưu thành công, Service trả `ContractDto` với `status` là `PendingApproval`.
4. Nếu thiếu ngày kết thúc, bước 2 ném `BusinessException`. Middleware trả 400 trước khi repository thực hiện cập nhật. Nếu hai request cùng sửa một phiên bản, lần lưu gặp xung đột trả 409.

[Kịch bản thao tác trong Swagger và Postman](03-api-va-demo.md)
