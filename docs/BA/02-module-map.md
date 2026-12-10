# 02 · System Module Map – Bản đồ chức năng

Toàn bộ chức năng hệ thống, chia theo 2 khu vực sử dụng. "Quyền" là mã permission kiểm tra ở backend (`CheckAccess`) — xem chi tiết ở [07 · Role & Permission Matrix](07-role-permission-matrix.md).

## A. Admin Portal (SuperAdmin — quản trị nền tảng)

Đường dẫn frontend: `/admin/*` · API: `/api/admin/*` (JWT scheme riêng)

| Module | Chức năng | API |
|---|---|---|
| **1. Đăng nhập Admin** | Đăng nhập SuperAdmin, nhận token + refresh token | `POST /api/admin/auth/login`, `POST /api/admin/auth/refresh` |
| **2. Quản lý Cửa hàng (Cửa hàng)** | | |
| 2.1 · Xem danh sách cửa hàng | Phân trang, tìm kiếm | `GET /api/admin/companies` |
| 2.2 · Xem chi tiết cửa hàng | Thông tin chủ, ngày bắt đầu, khoá kỳ, trạng thái | `GET /api/admin/companies/{id}` |
| 2.3 · Tạo cửa hàng mới | Tạo Company + tài khoản chủ cửa hàng (UserRoot) + Partner đại diện + chuỗi mã — **trong 1 thao tác** | `POST /api/admin/companies` |
| 2.4 · Cập nhật cửa hàng | Tên, chủ, SĐT, ngày bắt đầu, khoá kỳ | `PUT /api/admin/companies/{id}` |
| 2.5 · Ngừng hoạt động (soft delete) | `Active=false`, giữ dữ liệu + tài khoản; chủ cửa hàng không đăng nhập được nữa | `DELETE /api/admin/companies/{id}` |
| 2.6 · Xoá vĩnh viễn dữ liệu | Xoá cứng toàn bộ dữ liệu nghiệp vụ của cửa hàng (không xoá Company + user). ⚠️ Không hoàn tác | `DELETE /api/admin/companies/{id}/data` |
| **3. Cấp phát tenant riêng (tùy chọn)** | Chế độ tenant-per-database (mặc định TẮT trong triển khai hiện tại) | `POST /api/admin/tenants` |

## B. App Portal (Cửa hàng — Chủ tiệm / Nhân viên)

Đường dẫn frontend: `/app/*` · API: `/api/app/*` + một số API chung (`/api/payments`, `/api/export`…) · JWT AppScheme nhúng `companyId`

### B1. Đăng nhập & phiên làm việc

| Chức năng | API |
|---|---|
| Đăng nhập chủ cửa hàng / nhân viên | `POST /api/app/auth/login` |
| Gia hạn phiên (refresh token, xoay vòng 1 lần dùng) | `POST /api/app/auth/refresh` |

Điều kiện đăng nhập: user `Active`, có `CompanyId`, cửa hàng `Active`, chưa quá `PeriodLockDate`. SuperAdmin bị từ chối đăng nhập app.

### B2. Module Đơn hàng — quyền `Orders.*`

| Chức năng | Quyền | API |
|---|---|---|
| Danh sách đơn (lọc trạng thái, tìm theo tên khách/mã đơn, lọc ngày) | Orders.View | `GET /api/app/orders` |
| Xem chi tiết đơn | Orders.View | `GET /api/app/orders/{id}` |
| **Tạo đơn** (khách + nhiều dòng dịch vụ, tính tiền theo món hoặc kg) | Orders.Create | `POST /api/app/orders` |
| Đổi trạng thái đơn (Đã nhận → Đang giặt → Đã xong → Đã giao) | Orders.Update | `PUT /api/app/orders/{id}/status` |
| Sửa dòng dịch vụ (số lượng, giá, cân nặng) | Orders.Update | `PUT /api/orderitems/{id}` |
| Xoá đơn (chặn nếu đã trả đủ tiền) | Orders.Delete | `DELETE /api/app/orders/{id}` |
| In phiếu nhận / phiếu giao | Orders.View | `GET /api/app/orders/{id}/print` |
| Xuất Excel danh sách đơn | Orders.View | `GET /api/export/orders/excel` |

### B3. Module Thanh toán — quyền `Payments.*`

| Chức năng | Quyền | API |
|---|---|---|
| Danh sách phiếu thu | Payments.View | `GET /api/payments` |
| Chi tiết phiếu thu | Payments.View | `GET /api/payments/{id}` |
| **Tạo phiếu thu** (1 khách, phân bổ vào 1 đơn, tự cap tại số còn lại) | Payments.Create | `POST /api/payments` |
| Xem phiếu thu của 1 đơn | Payments.View | `GET /api/orderpayments?orderId=` |
| Hủy phiếu thu (ghi phân bổ âm + lý do) | Payments.Delete | `POST /api/payments/{id}/cancel` |
| Xoá phiếu thu | Payments.Delete | `DELETE /api/payments/{id}` |

### B4. Module Khách hàng — quyền `Partners.*`

| Chức năng | Quyền | API |
|---|---|---|
| Danh sách khách, tìm theo tên / SĐT / mã | Partners.View | `GET /api/app/customers` |
| Chi tiết khách (kèm lịch sử đơn + công nợ) | Partners.View | `GET /api/app/customers/{id}` |
| Tìm nhanh theo SĐT | Partners.View | `GET /api/app/customers/ByPhone/{phone}` |
| Tạo khách | Partners.Create | `POST /api/app/customers` |
| Sửa khách | Partners.Update | `PUT /api/app/customers/{id}` |
| Xoá khách | Partners.Delete | `DELETE /api/app/customers/{id}` |

### B5. Module Dịch vụ — quyền `Services.*`

| Chức năng | Quyền | API |
|---|---|---|
| Danh sách dịch vụ | Services.View | `GET /api/app/services` |
| Chi tiết | Services.View | `GET /api/app/services/{id}` |
| Tạo dịch vụ (giá/đơn vị, tính theo kg + cân tối thiểu/giá tối thiểu) | Services.Create | `POST /api/app/services` |
| Sửa dịch vụ (mã dịch vụ không được sửa) | Services.Update | `PUT /api/app/services/{id}` |
| Xoá dịch vụ | Services.Delete | `DELETE /api/app/services/{id}` |

### B6. Module Nhân viên — quyền `Companies.*`

| Chức năng | Quyền | API |
|---|---|---|
| Danh sách nhân viên | Companies.View | `GET /api/app/employees` |
| Chi tiết | Companies.View | `GET /api/app/employees/{id}` |
| Tạo tài khoản nhân viên | Companies.Create | `POST /api/app/employees` |
| Sửa (email, SĐT, hoạt động — không đổi username/mật khẩu) | Companies.Update | `PUT /api/app/employees/{id}` |
| Xoá (chặn xoá SuperAdmin/UserRoot) | Companies.Delete | `DELETE /api/app/employees/{id}` |

### B7. Module Nhóm quyền — quyền `Companies.*`

| Chức năng | Quyền | API |
|---|---|---|
| Danh sách nhóm quyền (+ số nhân viên) | Companies.View | `GET /api/app/permission-groups` |
| Chi tiết nhóm | Companies.View | `GET /api/app/permission-groups/{id}` |
| Xem nhân viên trong nhóm | Companies.View | `GET /api/app/permission-groups/{id}/employees` |
| Tạo nhóm (chọn từ 20 quyền chuẩn) | Companies.Create | `POST /api/app/permission-groups` |
| Sửa nhóm | Companies.Update | `PUT /api/app/permission-groups/{id}` |
| Xoá nhóm | Companies.Delete | `DELETE /api/app/permission-groups/{id}` |
| Thêm / gỡ nhân viên khỏi nhóm | Companies.Update | `POST/DELETE /api/app/permission-groups/{id}/employees` |

### B8. Dashboard & Báo cáo — quyền `Orders.View`

| Chức năng | API |
|---|---|
| Số liệu tổng quan (doanh thu ngày/tuần/tháng/năm, số đơn, công nợ, top khách, doanh thu 7 ngày) | `GET /api/app/dashboard/stats` |
| Đếm đơn hôm nay theo trạng thái | `GET /api/app/dashboard/GetCountOrdersToday` |
| Báo cáo doanh thu (theo ngày/dịch vụ/khách hàng) | `GET /api/app/reports/revenue` |
| Xuất Excel báo cáo doanh thu | `GET /api/export/revenue/excel` |

### B9. Cấu hình khác (API có sẵn, giao diện chưa có/nằm ngoài menu chính)

| Chức năng | Quyền | API |
|---|---|---|
| Template phiếu in (Receive/Delivery, HTML) | Orders.View/Update | `/api/printtemplates` |
| Cấu hình chuỗi mã (prefix, padding, số hiện tại) | chỉ cần đăng nhập | `/api/irsequences` |
| Danh mục 20 quyền + vai trò chuẩn | chỉ cần đăng nhập | `GET /api/app/roles/permissions`, `/api/app/roles` |

## Ma trận Module × Đối tượng

| Module | SuperAdmin | UserRoot | Manager | Employee |
|---|:-:|:-:|:-:|:-:|
| Quản lý Cửa hàng (Admin portal) | ✅ | — | — | — |
| Đơn hàng | — (không login app) | ✅ | ✅ (không xoá) | ✅ (xem/tạo, không đổi trạng thái theo vai trò mặc định*) |
| Thanh toán | — | ✅ | ✅ (không xoá) | ✅ (chỉ xem theo vai trò mặc định*) |
| Khách hàng | — | ✅ | ✅ | ✅ (chỉ xem*) |
| Dịch vụ | — | ✅ | ✅ (chỉ xem*) | ✅ (chỉ xem*) |
| Nhân viên & Nhóm quyền | — | ✅ | — | — |
| Dashboard / Báo cáo | — | ✅ | ✅ | ✅ |

\* = theo nhóm quyền **mặc định** của vai trò; thực tế quyền được gán qua Nhóm quyền, chủ tiệm có thể cấu hình khác. Xem [07](07-role-permission-matrix.md).
