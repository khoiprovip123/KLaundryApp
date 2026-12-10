# 06 · Business Rules – Quy tắc nghiệp vụ

Tổng hợp mọi quy tắc dùng chung: tính toán, điều kiện bắt buộc, dữ liệu, phân quyền, xử lý ngoại lệ. Mã lỗi (`CODE`) là giá trị thật trả về từ backend.

## A. Quy tắc tính toán tiền

| # | Quy tắc | Công thức / mô tả |
|---|---|---|
| BR-01 | Thành tiền dòng đơn | Do frontend gửi, backend chỉ validate ≥ 0 (**không** tính lại Qty × UnitPrice). FE áp giá sàn `MinimumPrice` và cân tối thiểu của dịch vụ khi tính |
| BR-02 | Tổng tiền đơn | `TotalPrice = Σ OrderItem.TotalPrice` (tính lại server-side khi dòng đổi — `RecalculateAmounts`) |
| BR-03 | Đã trả | `PaidAmount = Σ PaymentOrder.AmountAllocated` của đơn |
| BR-04 | Còn lại (công nợ đơn) | `Residual = TotalPrice − PaidAmount` |
| BR-05 | Phân bổ khi thu tiền | `AmountAllocated = min(Residual, Amount)` — khách trả thừa: phần thừa nằm trên phiếu thu, không phân bổ vào đơn |
| BR-06 | Giá dịch vụ theo kg | FE check: cân nhập ≥ `MinimumWeight`, tiền ≥ `MinimumPrice`; đơn cũ giữ snapshot giá |
| BR-07 | Không có chiết khấu | Hệ thống **không có** trường/discount nào — giảm giá phải thể hiện bằng chỉnh tay `TotalPrice` dòng |
| BR-08 | Định nghĩa doanh thu | Báo cáo doanh thu = `SUM(Order.TotalPrice)` (gross, gồm cả chưa thu). Tiền **thực thu** = `Σ PaymentOrder.AmountAllocated` (dashboard "Doanh thu hôm nay"). ⚠️ Hai số khác nhau — cần giải thích rõ chủ tiệm |
| BR-09 | Giá TB/đơn (báo cáo) | FE tự tính `TotalRevenue / TotalOrders` |

## B. Quy tắc điều kiện bắt buộc (luồng ghi dữ liệu)

| # | Quy tắc | Mã lỗi khi vi phạm |
|---|---|---|
| BR-10 | Tạo đơn: khách phải tồn tại | `PARTNER_NOT_FOUND` |
| BR-11 | Tạo đơn: mọi dịch vụ phải tồn tại + `Active` | `SERVICE_NOT_FOUND` |
| BR-12 | Số lượng / đơn giá / thành tiền / cân nặng của dòng ≥ 0 | `INVALID_QUANTITY` / `INVALID_UNIT_PRICE` / `INVALID_TOTAL_PRICE` / `INVALID_WEIGHT` |
| BR-13 | Trạng thái mới của đơn phải ∈ 4 giá trị OrderStatus | `INVALID_STATUS` |
| BR-14 | Thu tiền: số tiền > 0 | `INVALID_AMOUNT` |
| BR-15 | Thu tiền: đơn chưa trả đủ (`Residual > 0`) | `ORDER_ALREADY_PAID` |
| BR-16 | Xóa đơn: đơn chưa trả đủ (Residual > 0) | `ORDER_ALREADY_PAID` |
| BR-17 | Hủy phiếu: chưa hủy trước đó (chưa có dòng âm) | `PAYMENT_ALREADY_CANCELLED` |
| BR-18 | Hủy phiếu: phải có ít nhất 1 phân bổ dương | `NO_PAYMENT_TO_CANCEL` |
| BR-19 | Mật khẩu Identity: ≥ 8 ký tự, có chữ số | Lỗi Identity |
| BR-20 | Username chủ cửa hàng khi tạo cửa hàng phải là email | Validation |
| BR-21 | Đăng nhập app: user Active, có CompanyId, Company Active, `PeriodLockDate >= now` | "Subscription expired" khi hết hạn gói |
| BR-22 | Đổi `id` trong body phải khớp id trên URL (cập nhật cửa hàng) | Validation |

## C. Quy tắc dữ liệu & multi-tenant

| # | Quy tắc |
|---|---|
| BR-23 | Mọi entity nghiệp vụ gắn `CompanyId` (kế thừa `ICompanyOwnedEntity`) |
| BR-24 | **Đọc**: EF global query filter — không có tenant context → trả 0 dòng (fail-closed), KHÔNG trả tất cả |
| BR-25 | **Ghi**: interceptor — thêm mới tự gắn `CompanyId` hiện tại; sửa/xóa dữ liệu tenant khác → từ chối; không được đổi `CompanyId` của bản ghi có sẵn |
| BR-26 | Không có tenant context → mọi ghi vào entity nghiệp vụ bị từ chối |
| BR-27 | Ngoại lệ không lọc: `ApplicationUser`, `RefreshToken`, `Company` (cần trước khi có claim); handler phải tự check |
| BR-28 | `PrintTemplate`: `CompanyId = null` là template **dùng chung toàn nền tảng** (mọi cửa hàng thấy) |
| BR-29 | Cross-tenant chỉ qua scope SuperAdmin (`ITenantScope.Begin`) — duy nhất dùng cho "Xóa dữ liệu cửa hàng" |
| BR-30 | Mã tài liệu sinh theo từng (loại, cửa hàng): `{Prefix}{Padding chữ số}`; mặc định Prefix = 3 chữ cái đầu uppercase, Padding 5, Increment 1; kiểu `no_gap` — số tiêu kể cả giao dịch lỗi (có thể hụt số) |
| BR-31 | DisplayName khách tự sinh = `[Ref] Tên - 3sốcuốiSĐT`; tìm kiếm có bản không dấu (`NameNoSign`) |
| BR-32 | Dòng đơn là snapshot: ServiceName, UnitPrice, UnitOfMeasure, IsWeightBased chép tại thời điểm tạo — sửa/xóa dịch vụ không ảnh hưởng đơn cũ |
| BR-33 | Xóa: Company/Partner/Service = soft (Active=false); Employee = xóa cứng; Order = xóa cứng (chặn khi paid); Payment = xóa cứng |

## D. Quy tắc phân quyền & phiên

| # | Quy tắc |
|---|---|
| BR-34 | 20 quyền chuẩn = 5 nhóm đối tượng (Companies, Partners, Services, Orders, Payments) × 4 thao tác (View, Create, Update, Delete) |
| BR-35 | Quyền hiệu lực: `IsSuperAdmin` hoặc `IsUserRoot` → toàn quyền; ngược lại = **hợp (union)** các nhóm quyền `Active` mà user thuộc |
| BR-36 | Endpoint kiểm tra quyền bằng OR-match: đủ **1** trong các quyền yêu cầu là được qua (`CheckAccess`), không khớp → 403 `FORBIDDEN` |
| BR-37 | 2 scheme JWT tách biệt (Admin/App): token admin không dùng được API app và ngược lại; refresh token cũng không dùng chéo (`TokenType`) |
| BR-38 | Access token hết hạn 480 phút; refresh token 14 ngày, 1 lần dùng, xoay vòng (cũ bị revoke, cấp mới) |
| BR-39 | Endpoint đăng nhập giới hạn 10 request/phút/IP; sai mật khẩu có lockout tạm thời |
| BR-40 | Mọi thao tác ghi qua nhân viên đều gắn `CreatedById/UpdateById` |

## E. Quy tắc xử lý ngoại lệ / bẫy nghiệp vụ cần nhớ khi test

| # | Tình huống | Hệ thống xử lý thế nào |
|---|---|---|
| BR-41 | Khách bị xóa nhưng có đơn lịch sử | Đơn giữ `PartnerId` cũ; danh sách đơn hiển thị dựa trên partner còn tồn tại — cần UAT hiển thị |
| BR-42 | Chuyển `Delivered` khi đơn còn nợ | **Được phép** (code không chặn) — xem [05](05-state-transition.md) |
| BR-43 | Thu tiền thừa | Phần thừa không phân bổ; Residual dừng ở 0 |
| BR-44 | "Đơn quá hạn" trên dashboard | Luôn = 0 (chưa có trường ngày hẹn trả) |
| BR-45 | Sửa mã dịch vụ (`DefaultCode`) | Không thể sửa sau khi tạo |
| BR-46 | Đổi CompanyId bản ghi có sẵn | Bị chặn ("Không được thay đổi cửa hàng của dữ liệu") |
| BR-47 | Mã đơn/phiếu thu hụt số | Bình thường — do `no_gap` |
| BR-48 | Thanh toán phiếu hủy có dòng âm | Tiền đã phân bổ = Σ âm+dương — recalc tự đúng |
| BR-49 | Truy cập endpoint chuỗi mã / vài endpoint dashboard | Chỉ cần đăng nhập, **không gate permission** — lưu ý rà soát bảo mật |
| BR-50 | Admin login chỉ cấp token SuperAdmin → mọi token admin hợp lệ mặc định đủ quyền admin endpoints | Thiết kế hiện tại |
