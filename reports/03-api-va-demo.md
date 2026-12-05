# API và kịch bản gửi hợp đồng trình duyệt

| HTTP | Đường dẫn | Mục đích |
| --- | --- | --- |
| GET | `/api/customers` | Đọc danh sách khách hàng. |
| GET | `/api/customers/{id}` | Đọc chi tiết khách hàng. |
| POST | `/api/customers` | Tạo khách hàng Active, trả 201 và Location. |
| GET | `/api/contracts/{id}` | Đọc hợp đồng, gồm ngày, trạng thái và thời điểm gửi. |
| POST | `/api/contracts` | Tạo hợp đồng Draft, trả 201 và Location. |
| PUT | `/api/contracts/{id}/dates` | Ghi cả hai trường ngày của hợp đồng nháp. |
| POST | `/api/contracts/{id}/submit` | Chuyển Draft hợp lệ sang PendingApproval. |
| GET | `/api/price-lists` | Đọc bảng giá kèm các mục giá. |

## Trình bày với hợp đồng HD-2026-018

1. Mở Swagger và gọi `GET /api/customers` để thấy Công ty Minh Phát có ID `-1`.
2. Gọi `GET /api/contracts/-1` để xem hợp đồng nháp đang thiếu ngày kết thúc.
3. Gọi `POST /api/contracts/-1/submit`. API trả 400 khi thiếu ngày.
4. Gọi `PUT /api/contracts/-1/dates` với JSON dưới đây.
5. Gọi lại `POST /api/contracts/-1/submit`. API trả 200, `status: PendingApproval` và `submittedAt` theo UTC.
6. Gọi lại GET để xác nhận và đối chiếu hàng tương ứng trong PostgreSQL.

```json
{
  "startDate": "2026-12-01",
  "endDate": "2027-11-30"
}
```

Dùng database demo riêng nếu cần giữ bản mẫu ở Draft cho lần trình bày tiếp theo. Để chạy toàn bộ luồng từ tạo Công ty Minh Phát và lập hợp đồng, dùng Postman Collection. Bộ này tạo một số hợp đồng mới mỗi lần chạy để tránh trùng `HD-2026-018` đã có trong migration. [Postman Collection](QTKD.postman_collection.json)

## Điều kiện gửi và mã lỗi

- **400** khi dữ liệu đầu vào sai, ngày bắt đầu sau ngày kết thúc hoặc hợp đồng thiếu ngày lúc gửi.
- **404** khi không tìm thấy hợp đồng hoặc khách hàng được tham chiếu.
- **409** khi số hợp đồng đã dùng, khách hàng không hoạt động, hợp đồng đã gửi hoặc dữ liệu đổi trong lúc ghi.

Gửi duyệt lưu trạng thái và thời điểm gửi trên cùng bản ghi. Mã phiên bản hợp đồng giúp một yêu cầu cập nhật đồng thời nhận 409 thay vì ghi đè dữ liệu của yêu cầu vừa hoàn thành.
