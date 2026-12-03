# Bộ tài liệu BA — KLaundryApp

Bộ tài liệu bàn giao nghiệp vụ (Business Analyst handover) cho hệ thống quản lý tiệm giặt ủi KLaundryApp. Viết theo cấu trúc 9 phần chuẩn chuyển giao BA, bám sát code thật (ngày tạo: 2026-12-03).

| # | Tài liệu | Nội dung |
|---|----------|----------|
| 01 | [Product Overview – Tổng quan sản phẩm](01-product-overview.md) | Mục đích, phạm vi, đối tượng sử dụng, bài toán nghiệp vụ, module chính, thuật ngữ |
| 02 | [System Module Map – Bản đồ chức năng](02-module-map.md) | Danh sách toàn bộ module và chức năng |
| 03 | [Business Process Flow – Luồng nghiệp vụ](03-business-process-flow.md) | Luồng từ đầu đến cuối, bước xử lý, người tham gia, điều kiện chuyển bước, nhánh ngoại lệ |
| 04 | [Functional Specification – Đặc tả chức năng](04-functional-specification.md) | Đặc tả chi tiết từng tính năng: Actor, I/O, Business Rules, Validation, Error cases, AC |
| 05 | [State Transition – Luồng trạng thái](05-state-transition.md) | Vòng đời Đơn hàng, Thanh toán, Cửa hàng: trạng thái, điều kiện chuyển, ai được phép |
| 06 | [Business Rules – Quy tắc nghiệp vụ](06-business-rules.md) | Công thức tính, điều kiện bắt buộc, quy định dữ liệu, phân quyền, xử lý ngoại lệ |
| 07 | [Role & Permission Matrix](07-role-permission-matrix.md) | Ma trận vai trò × quyền View/Create/Update/Delete |
| 08 | [Data Dictionary – Từ điển dữ liệu](08-data-dictionary.md) | Ý nghĩa từng trường, quan hệ giữa các đối tượng, trường bắt buộc, quy tắc dữ liệu |
| 09 | [UI / Screen Documentation](09-ui-screen-documentation.md) | Danh sách màn hình, nút chức năng, điều hướng, liên hệ giữa các màn hình |

## Bối cảnh kỹ thuật (tóm tắt cho BA)

- **Backend**: ASP.NET Core 9 + PostgreSQL, kiến trúc DDD + Clean Architecture + CQRS. Chi tiết: `docs/architecture.md`.
- **Frontend**: React + TypeScript + Chakra UI (thư mục `laundry-frontend`).
- **Multi-tenant SaaS**: mỗi **Company** = một cửa hàng (tenant). Dữ liệu dùng chung 1 database, cách ly bằng cột `CompanyId` (global query filter khi đọc + interceptor khi ghi). Chi tiết: `docs/company-data-isolation-report.md`.
- **2 cổng đăng nhập tách biệt**: Admin portal (`/admin/*`, JWT scheme riêng, chỉ SuperAdmin) và App portal (`/app/*`, token nhúng `companyId`).
- Tài khoản demo (dev): `admin@local / Admin@12345` (Admin), `owner@klaundry.local / Owner@12345` (chủ tiệm), `nhanvien@klaundry.local / Employee@123` (nhân viên).

## Lưu ý khi đọc

- Trạng thái, quyền, mã lỗi trong tài liệu đều là **giá trị thật trong code** (xem `Domain/Constants/*.cs`, `Domain/Entity/*.cs`).
- Một số điểm code hiện tại "lỏng" hơn business thường yêu cầu đã được ghi chú rõ bằng ⚠️ (ví dụ: không có ma trận chuyển trạng thái cứng cho Đơn hàng, không bắt buộc thanh toán trước khi giao) — đây là các điểm BA cần xác nhận lại với Product Owner.
