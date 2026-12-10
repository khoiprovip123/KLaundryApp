# 09 · UI / Screen Documentation

Tài liệu màn hình & thao tác. Quy ước: quyền che nút chỉ là lớp UX — backend mới chốt (khác quyền → API vẫn chặn 403).

## 0. Cấu trúc ứng dụng

| Khu vực | URL | Ai dùng | Giao diện chung |
|---|---|---|---|
| **Admin portal** | `/admin/*` | SuperAdmin | Sidebar "Quản trị hệ thống", menu 1 mục: Cửa hàng |
| **App portal** | `/app/*` | Chủ cửa hàng, nhân viên | Sidebar với tiêu đề = tên cửa hàng, menu 7 mục lọc theo quyền; hỗ trợ mobile (sidebar thu thành drawer, bảng chuyển card) |

Menu App portal (hiện theo quyền của user):

| Menu | Đường dẫn | Quyền để hiện |
|---|---|---|
| Tổng quan | `/app/dashboard` | Orders.View |
| Đơn hàng | `/app/orders` | Orders.View |
| Khách hàng | `/app/customers` | Partners.View |
| Dịch vụ | `/app/services` | Services.View |
| Báo cáo | `/app/reports` | Orders.View |
| Nhân viên | `/app/employees` | Companies.View |
| Nhóm quyền | `/app/permission-groups` | Companies.View |

> SuperAdmin thấy mọi mục; route `/` và `/login` tự điều hướng theo loại token (admin → `/admin/companies`, còn lại → `/app/dashboard`); các đường dẫn cũ (`/orders`, `/customers`…) tự chuyển sang `/app/*`.

## 1. Màn hình Đăng nhập

- **`/admin/login`, `/app/login`** — cùng 1 component, khác nội dung brand panel.
- Thành phần: Email, Mật khẩu (có nút hiện/ẩn), nút "Đăng nhập" (trạng thái loading), Alert lỗi.
- Xử lý lỗi: 401 → "Email hoặc mật khẩu không đúng."; 403 → thông báo sai khu vực ("Tài khoản quản trị không thể đăng nhập tại đây"); còn lại → message backend.
- Đăng nhập xong: admin → `/admin/companies`; app → `/app/dashboard`. Session lưu localStorage; tự refresh token khi hết hạn.

## 2. Admin Portal

### 2.1. Danh sách Cửa hàng — `/admin/companies`
| Thành phần | Chi tiết |
|---|---|
| Bảng | Tên cửa hàng, Chủ sở hữu, Điện thoại, Hoạt động (badge), Ngày bắt đầu, Khóa kỳ, Hành động |
| Nút | "Thêm mới" (che nếu không có quyền Companies.Create) |
| Hành động từng dòng | Sửa (modal CompanyEditModal), Xóa (AlertDialog xác nhận) — gate theo Companies.Update/Delete |
| Phân trang | Số trang + chọn page-size |

### 2.2. Tạo / Sửa Cửa hàng — `/admin/companies/new`, modal sửa
- Trường: Tên cửa hàng, Chủ sở hữu, SĐT, Ngày bắt đầu, Khóa kỳ, switches Active (cửa hàng) và Active (partner).
- **Chỉ khi tạo**: UserName (email chủ cửa hàng) + Mật khẩu.
- Điều hướng: Lưu → về danh sách; Cancel → danh sách.

## 3. App Portal — Đơn hàng

### 3.1. Danh sách đơn — `/app/orders`
| Thành phần | Chi tiết |
|---|---|
| Nút đầu trang | "Xuất Excel", "Tạo đơn hàng" → `/app/orders/new` |
| Filter | Tabs trạng thái: Tất cả / Đã nhận đồ / Đang giặt / Đã giặt xong / Đã giao (đồng bộ `?status=` trên URL — copy link giữ filter); ô tìm kiếm (tên khách / mã đơn, debounce 300ms); DateRangePicker (mặc định hôm nay–hôm nay) |
| Bảng | Mã đơn, Khách hàng, SĐT, Tổng tiền, Đã trả, Còn lại, Trạng thái (badge màu), Ngày tạo, Thao tác |
| Thao tác dòng | Xem chi tiết; **"Thanh toán"** chỉ hiện khi Còn lại > 0 (mở Drawer thu tiền); Xóa — **vô hiệu** với đơn đã trả đủ |
| Đặc biệt | Click dòng → `/app/orders/{id}`; Drawer thanh toán: số tiền (format), phương thức (Tiền mặt/Chuyển khoản/Thẻ/Khác), ngày thu, ghi chú; validate số tiền ≤ còn lại; phân trang; mobile hiện card |

### 3.2. Tạo đơn — `/app/orders/new` (màn phức tạp nhất)
- **Nhiều tab đơn song song**: thêm/đóng tab, mỗi tab 1 khách.
- Chọn khách: danh sách tìm kiếm + modal quick-create + deep-link `?customerId=`.
- Chọn dịch vụ: từ danh mục; nhập số lượng hoặc cân kg (dịch vụ tính theo kg); chỉnh tay thành tiền; tổng từng tab.
- Back → `/app/orders`.

### 3.3. Chi tiết đơn — `/app/orders/{id}`
| Thành phần | Chi tiết |
|---|---|
| Header | Back → danh sách; Select đổi trạng thái (chỉ các trạng thái **phía trước**; trạng thái hiện tại chú thích "(hiện tại)") |
| Khách | Link sang trang khách |
| Bảng dòng dịch vụ | Tên, đơn giá, số lượng/cân, thành tiền + nút sửa từng dòng (số lượng, cân nặng) |
| Thanh toán | Modal thu tiền: Số tiền + nút số tiền nhanh, Phương thức; lịch sử thanh toán bên dưới |

## 4. App Portal — Khách hàng

### 4.1. Danh sách — `/app/customers`
- Nút "Thêm khách hàng" (modal tạo nhanh); tìm theo tên / SĐT / mã.
- Bảng: Tên (link → chi tiết), SĐT, mã; dòng: Sửa (→ `/app/customers/{id}/edit`), Xóa.

### 4.2. Tạo / Sửa — `/app/customers/new`, `/app/customers/{id}/edit`
- Trường: Tên khách hàng, SĐT, "3 số cuối SĐT" (tự điền), Địa chỉ, switch Hoạt động. Cancel/Save.

### 4.3. Chi tiết — `/app/customers/{id}`
- Header: nút Sửa → trang edit.
- Thẻ số liệu: Tổng đơn hàng, tổng chi / công nợ, Tạm ứng.
- Tabs lịch sử đơn + nút "Tạo đơn" → `/app/orders/new?customerId={id}`; click đơn → chi tiết đơn.
- Tabs thông tin liên hệ.

## 5. App Portal — Dịch vụ

### 5.1. Danh sách — `/app/services`
- Nút "Thêm dịch vụ" (modal); tìm theo tên / mã / mô tả; bảng giá; dòng: Sửa (→ `/app/services/{id}/edit`), Xóa.

### 5.2. Tạo / Sửa — `/app/services/new`, `/app/services/{id}/edit`
- Trường: Tên dịch vụ, Mã dịch vụ, Mô tả, Giá theo đơn vị (VND), switch "Tính trên kg" → lộ thêm Số kg tối thiểu + Số tiền tối thiểu, switch Hoạt động.

## 6. App Portal — Nhân viên

### 6.1. Danh sách — `/app/employees`
- Mô tả: "Tài khoản đăng nhập và vai trò của nhân viên trong cửa hàng"; tìm theo username/email.
- Bảng: Tên đăng nhập, Email, SĐT, Vai trò, Trạng thái; dòng: Sửa (→ `/app/employees/{id}/edit`), Xóa.

### 6.2. Tạo / Sửa — `/app/employees/new`, `/app/employees/{id}/edit`
- Tạo: Tên đăng nhập, Mật khẩu, Email, SĐT, switch Hoạt động.
- Sửa: chỉ Email, SĐT, Hoạt động (**không** đổi username/mật khẩu).

## 7. App Portal — Nhóm quyền

### 7.1. Danh sách — `/app/permission-groups`
- Nút "Thêm mới" là ProtectedButton (che theo Companies.Create).
- Bảng: Tên, Mô tả, Số nhân viên; dòng: quản lý thành viên (→ `/app/permission-groups/{id}/employees`), Sửa (→ `.../edit`).

### 7.2. Tạo / Sửa — `.../new`, `.../{id}/edit`
- Trường: Tên nhóm quyền, Mô tả, Trạng thái hoạt động + **checklist 20 quyền** có ô tìm kiếm ("Tìm kiếm quyền theo tên, mô tả hoặc danh mục").

### 7.3. Quản lý thành viên — `.../{id}/employees`
- Bảng nhân viên trong nhóm + nút gỡ; "Thêm nhân viên" mở modal checkbox nhiều chọn.

## 8. Dashboard — `/app/dashboard`
| Thành phần | Chi tiết |
|---|---|
| Header | "Tổng quan" + ngày hôm nay (vi-VN); nút "Tạo đơn hàng", "Khách hàng" |
| Cảnh báo | Alert "đơn quá hạn" khi > 0 (⚠️ hiện luôn 0), nút "Xem ngay" → `/app/orders?status=Completed` |
| 4 thẻ KPI | Doanh thu hôm nay (+ số đơn), Doanh thu tháng này, Tổng công nợ (đỏ khi > 0), Đơn quá hạn |
| Đơn hàng hôm nay | 4 card theo trạng thái: Đã nhận đồ / Đang giặt / Đã giặt xong / Đã giao |
| Biểu đồ | AreaChart "Doanh thu 7 ngày gần nhất" (tổng tuần hiển thị ở header biểu đồ) |
| Khách hàng nổi bật | Top 6 (tên, số đơn, tổng tiền); "Tất cả" → `/app/customers` |

## 9. Báo cáo — `/app/reports`
| Thành phần | Chi tiết |
|---|---|
| Filter card | DateRangePicker (mặc định 1–hôm nay của tháng), "Xem báo cáo", "Xuất Excel" (khóa đến khi có dữ liệu báo cáo) |
| KPI row | Tổng doanh thu, Tổng đơn hàng, Tổng công nợ, Giá trị TB/đơn |
| Biểu đồ | BarChart "Doanh thu theo ngày" |
| Bảng 1 | "Doanh thu theo dịch vụ": Dịch vụ, Doanh thu, Số lượng, Số đơn |
| Bảng 2 | "Doanh thu theo khách hàng" (scroll): Khách hàng, Doanh thu, Đã trả, Công nợ (đỏ khi > 0) |

## 10. Màn hình khác

| Màn | Đường dẫn | Ghi chú |
|---|---|---|
| Không có quyền | `/admin/unauthorized`, `/app/unauthorized` | Có nút về trang chính; hiện tại guard không tự điều hướng tới — lỗi 403 hiển thị qua toast |
| Redirect cũ | `/login`, `/dashboard`, `/orders`… | Tự chuyển sang `/app/*` hoặc `/admin/*` theo token |

## 11. Bản đồ điều hướng tổng thể

```mermaid
flowchart LR
    Login[Đăng nhập] --> Admin[/admin/companies/]
    Login --> Dash[/app/dashboard/]
    Dash --> Orders[/app/orders/]
    Orders --> OrderNew[/app/orders/new/]
    Orders --> OrderDetail[/app/orders/:id/]
    OrderDetail --> CustDetail[/app/customers/:id/]
    Dash --> Customers[/app/customers/]
    CustDetail --> OrderNew
    Customers --> CustEdit[/app/customers/:id/edit/]
    Dash --> Reports[/app/reports/]
    Dash --> Services[/app/services/]
    Services --> SvcEdit[/app/services/:id/edit/]
    Dash --> Employees[/app/employees/]
    Employees --> EmpEdit[/app/employees/:id/edit/]
    Dash --> PermGroups[/app/permission-groups/]
    PermGroups --> PGEdit[.../:id/edit]
    PermGroups --> PGEmp[.../:id/employees]
    Admin --> AdminCreate[/admin/companies/new/]
```

## 12. Ghi chú UAT giao diện

1. **Quyền → menu**: tắt quyền của user → menu biến mất sau đăng nhập lại; đổi quyền giữa phiên cần refresh token mới áp dụng.
2. **Mobile**: mọi bảng có chế độ card; sidebar thành drawer.
3. **Đơn đã trả đủ**: nút "Thanh toán" và "Xóa" ẩn/vô hiệu — kiểm tra cả 2.
4. **Deep-link filter**: `/app/orders?status=Completed` và `?customerId=` phải giữ đúng filter khi mở trực tiếp.
5. **Số tiền thanh toán**: nhập vượt số còn lại → frontend chặn; backend cũng cap — test cả 2 lớp.
