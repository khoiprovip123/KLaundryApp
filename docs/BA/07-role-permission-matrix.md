# 07 · Role & Permission Matrix

## 1. Hệ thống quyền vận hành thế nào

- **20 quyền chuẩn** = 5 nhóm đối tượng × 4 thao tác. Mã quyền dạng `Nhóm.Thao tác` (vd `Orders.Create`).
- Quyền **không gắn trực tiếp vào vai trò lúc runtime**: nhân viên được gán vào **Nhóm quyền (PermissionGroup)**; quyền hiệu lực = hợp các nhóm đang Active.
- Vai trò chỉ dùng để: (1) sinh bộ quyền **mặc định** khi khởi tạo, (2) phân biệt hiển thị. Runtime chỉ dựa vào nhóm quyền + 2 trường đặc biệt `IsUserRoot`, `IsSuperAdmin` (luôn toàn quyền, không qua nhóm).

## 2. Danh mục 20 quyền chuẩn

| Mã quyền | Mô tả |
|---|---|
| `Companies.View` | Xem cửa hàng/cửa hàng (và dùng cho xem Nhân viên, Nhóm quyền) |
| `Companies.Create` | Tạo cửa hàng / nhân viên / nhóm quyền |
| `Companies.Update` | Sửa cửa hàng / nhân viên / nhóm quyền / gán thành viên |
| `Companies.Delete` | Xóa cửa hàng / nhân viên / nhóm quyền |
| `Partners.View` | Xem khách hàng |
| `Partners.Create` | Tạo khách |
| `Partners.Update` | Sửa khách |
| `Partners.Delete` | Xóa khách |
| `Services.View` | Xem dịch vụ |
| `Services.Create` | Tạo dịch vụ |
| `Services.Update` | Sửa dịch vụ |
| `Services.Delete` | Xóa dịch vụ |
| `Orders.View` | Xem đơn hàng (cả Dashboard, Báo cáo, In phiếu, Xuất Excel) |
| `Orders.Create` | Tạo đơn |
| `Orders.Update` | Sửa đơn / đổi trạng thái / sửa dòng dịch vụ |
| `Orders.Delete` | Xóa đơn |
| `Payments.View` | Xem phiếu thu |
| `Payments.Create` | Thu tiền |
| `Payments.Update` | (định nghĩa, hiện chưa có endpoint sửa phiếu) |
| `Payments.Delete` | Hủy / xóa phiếu thu |

Endpoint nào yêu cầu quyền nào: xem [02 · Module Map](02-module-map.md).

## 3. Ma trận vai trò mặc định (định nghĩa trong code — `Roles.cs`)

| Quyền | SuperAdmin | UserRoot (chủ CH) | Admin | Manager | Employee | Customer |
|---|:-:|:-:|:-:|:-:|:-:|:-:|
| Companies.View | ✅ | ✅ | ✅ | — | — | — |
| Companies.Create | ✅ | ✅ | — | — | — | — |
| Companies.Update | ✅ | ✅ | — | — | — | — |
| Companies.Delete | ✅ | ✅ | — | — | — | — |
| Partners.View | ✅ | ✅ | ✅ | ✅ | — | — |
| Partners.Create | ✅ | ✅ | ✅ | — | — | — |
| Partners.Update | ✅ | ✅ | ✅ | — | — | — |
| Partners.Delete | ✅ | ✅ | ✅ | — | — | — |
| Services.View | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| Services.Create | ✅ | ✅ | ✅ | — | — | — |
| Services.Update | ✅ | ✅ | ✅ | — | — | — |
| Services.Delete | ✅ | ✅ | ✅ | — | — | — |
| Orders.View | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| Orders.Create | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| Orders.Update | ✅ | ✅ | ✅ | ✅ | — | — |
| Orders.Delete | ✅ | ✅ | — | — | — | — |
| Payments.View | ✅ | ✅ | ✅ | ✅ | ✅ | — |
| Payments.Create | ✅ | ✅ | ✅ | ✅ | — | — |
| Payments.Update | ✅ | ✅ | ✅ | ✅ | — | — |
| Payments.Delete | ✅ | ✅ | — | — | — | — |

> Lưu ý: bảng trên là **quyền mặc định theo vai trò**. Khi vận hành thực tế, quyền đến từ Nhóm quyền gán cho nhân viên — chủ tiệm có thể tạo nhóm tùy ý (vd "Nhân viên thu ngân" có Payments.Create nhưng không Orders.Update). SuperAdmin/UserRoot luôn toàn quyền bất kể nhóm.

## 4. Ma trận thao tác × đối tượng (View / Create / Update / Delete / Đặc biệt)

| Đối tượng | View | Create | Update | Delete | Quyền đặc biệt |
|---|---|---|---|---|---|
| Đơn hàng | `Orders.View` | `Orders.Create` | `Orders.Update` (đổi trạng thái, sửa dòng) | `Orders.Delete` ⚠️ chặn khi đã trả đủ | In phiếu / Xuất Excel: `Orders.View` |
| Phiếu thu | `Payments.View` | `Payments.Create` | — (không có sửa) | `Payments.Delete` (bao gồm cả **hủy**) | Hủy = phân bổ âm |
| Khách hàng | `Partners.View` | `Partners.Create` | `Partners.Update` | `Partners.Delete` | — |
| Dịch vụ | `Services.View` | `Services.Create` | `Services.Update` | `Services.Delete` | — |
| Nhân viên | `Companies.View` | `Companies.Create` | `Companies.Update` | `Companies.Delete` ⚠️ chặn SA/UserRoot | — |
| Nhóm quyền | `Companies.View` | `Companies.Create` | `Companies.Update` (gồm gán thành viên) | `Companies.Delete` | — |
| Cửa hàng (Admin) | `Companies.View` | `Companies.Create` | `Companies.Update` | `Companies.Delete` (soft) + xóa dữ liệu | Chỉ SuperAdmin, token admin |
| Dashboard/Báo cáo | `Orders.View` | — | — | — | — |
| Template in | `Orders.View` | `Orders.Update` | `Orders.Update` | `Orders.Update` | — |
| Chuỗi mã | đăng nhập | đăng nhập ⚠️ | đăng nhập ⚠️ | đăng nhập ⚠️ | Chưa gate permission |

## 5. Cơ chế kiểm tra ở backend (tham khảo cho BA/tester)

1. Endpoint khai báo `[CheckAccess("Orders.Create")]` (có thể nhiều quyền ngăn cách dấu phẩy — OR).
2. Hệ thống lấy quyền của user: `IsSuperAdmin` → cho qua; `IsUserRoot` → cho qua; ngược lại kiểm tra quyền nằm trong tập từ Nhóm quyền (không phân biệt hoa thường).
3. Không đạt → HTTP 403 `FORBIDDEN`.
4. Thêm 2 lớp an toàn: controller tự so `CompanyId` của dữ liệu với claim token (khác → 403); interceptor DB chặn ghi chéo tenant.
5. Frontend **che nút/menu** theo quyền (UX-only) — backend mới là lớp chốt. Đổi quyền có hiệu lực sau khi nhân viên đăng nhập lại/refresh token.

## 6. Hai tài khoản nền tảng đặc biệt

| Tài khoản | Đặc điểm |
|---|---|
| **SuperAdmin** (`IsSuperAdmin`, role `SuperAdmin`) | Đăng nhập Admin portal; quản lý vòng đời cửa hàng; chỉ chạm dữ liệu nghiệp vụ qua chức năng "Xóa dữ liệu cửa hàng"; bị chặn đăng nhập app |
| **UserRoot** (`IsUserRoot`, role `UserRoot`) | Chủ cửa hàng — toàn quyền 20 quyền **trong đúng cửa hàng của mình**; được tạo tự động khi SuperAdmin tạo cửa hàng; không thể bị xóa qua module nhân viên |
