# 04 · Functional Specification – Đặc tả chức năng

Đặc tả chi tiết từng tính năng theo template thống nhất: Mục đích / Actor / Input–Output / Business Rules / Validation / Error cases / Acceptance Criteria.

Quy ước chung áp dụng cho mọi tính năng:
- **Multi-tenant**: mọi dữ liệu nghiệp vụ tự gắn `CompanyId` từ token; người dùng chỉ thấy/sửa được dữ liệu cửa hàng mình (tham khảo [06 · Business Rules §Cách ly](06-business-rules.md)).
- **Phân quyền**: mỗi endpoint có mã permission, sai quyền → HTTP 403 `FORBIDDEN`.
- **Định dạng tiền**: VND, decimal; thời gian lưu UTC.

---

## F-01 · Đăng nhập App (chủ cửa hàng / nhân viên)

| | |
|---|---|
| **Mục đích** | Xác thực người dùng cửa hàng, cấp JWT AppScheme nhúng `companyId` |
| **Actor** | UserRoot, Admin, Manager, Employee |
| **Input** | `email`, `password` |
| **Output** | `token` (hết hạn 480 phút), `refreshToken` (14 ngày, 1 lần dùng), thông tin user (companyId, companyName, role, permissions) |

**Business Rules**
1. User phải `Active=true`.
2. User phải có `CompanyId` (tài khoản không gắn cửa hàng không đăng nhập app).
3. Cửa hàng phải tồn tại, `Active=true`.
4. `PeriodLockDate >= hôm nay` (nếu có đặt) — quá hạn → từ chối với thông điệp "Subscription expired".
5. SuperAdmin bị từ chối đăng nhập app ("Please use Admin login").
6. Sai mật khẩu có tính lockout (khóa tạm sau nhiều lần sai).

**Error cases**
| Tình huống | Kết quả |
|---|---|
| Sai email/mật khẩu | 401 "Email hoặc mật khẩu không đúng." |
| Tài khoản bị khóa (lockout) | 401 |
| User inactive / không có companyId / company inactive | 401/403 với message tương ứng |
| Hết hạn gói dịch vụ | Thông điệp "Subscription expired" |
| SuperAdmin đăng nhập app | 403 thông báo dùng trang admin |
| Quá 10 lần đăng nhập/phút/IP | 429 rate limit |

**Acceptance Criteria**
- AC1: Đăng nhập đúng email/mật khẩu → vào `/app/dashboard`, thấy đúng tên cửa hàng.
- AC2: Tài khoản cửa hàng A **không** thấy bất kỳ dữ liệu cửa hàng B ở mọi màn hình.
- AC3: Sau 480 phút token hết hạn, phiên được làm mới tự động qua refresh token mà không yêu cầu đăng nhập lại.
- AC4: Cửa hàng hết hạn (`PeriodLockDate` quá khứ) → không đăng nhập được, có thông báo rõ ràng.

---

## F-02 · Đăng nhập Admin (SuperAdmin)

| | |
|---|---|
| **Mục đích** | Xác thực quản trị nền tảng, cấp JWT AdminScheme |
| **Actor** | SuperAdmin |
| **Input/Output** | Như F-01; token có `is_super_admin=true`, `tokenType=admin` |

**Business Rules**: chỉ role `SuperAdmin` + `Active` được đăng nhập; các tài khoản khác → 401.

**AC**: AC1: đăng nhập thành công → `/admin/companies`. AC2: tài khoản cửa hàng đăng nhập trang admin → bị từ chối. AC3: refresh token admin/app không dùng chéo.

---

## F-03 · Quản lý Cửa hàng (SuperAdmin)

| | |
|---|---|
| **Mục đích** | Vòng đời cửa hàng (tenant): tạo, sửa, tạm ngưng, xoá dữ liệu |
| **Actor** | SuperAdmin |
| **Input (tạo)** | Tên cửa hàng, tên chủ, SĐT, ngày bắt đầu, khoá kỳ, Active, username-chủ (email), mật khẩu-chủ |
| **Output** | Company + tài khoản UserRoot + Partner đại diện + chuỗi mã mặc định |

**Business Rules**
1. Tạo cửa hàng = **1 giao dịch** tạo 3 đối tượng: Company, User chủ cửa hàng (`IsUserRoot=true`, role `UserRoot`), Partner đại diện + IRSequence mặc định.
2. Username chủ cửa hàng **phải là email** (vừa là email đăng nhập).
3. Mật khẩu theo Identity: ≥ 8 ký tự, có chữ số.
4. "Xóa" cửa hàng = soft delete (`Active=false`); chủ cửa hàng không login được, dữ liệu giữ nguyên.
5. "Xóa dữ liệu" = xoá cứng toàn bộ dữ liệu nghiệp vụ (đơn, thanh toán, khách, dịch vụ, template, nhóm quyền…) — **không** xoá Company + user, không hoàn tác.
6. Cập nhật được `PeriodLockDate` — dùng để gia hạn gói dịch vụ.

**Validation**: id trong body phải khớp id trên URL; tên cửa hàng bắt buộc.

**Error cases**: tạo trùng username → lỗi Identity trùng user; xoá dữ liệu cần quyền SuperAdmin (cross-tenant scope).

**AC**
- AC1: Tạo cửa hàng xong → chủ cửa hàng đăng nhập được ngay tại `/app`, thấy cửa hàng trống.
- AC2: Đặt `Active=false` → chủ cửa hàng không đăng nhập được, dữ liệu không mất.
- AC3: Xóa dữ liệu xong → cửa hàng đăng nhập được nhưng mọi danh sách rỗng.

---

## F-04 · Quản lý Khách hàng (Partner)

| | |
|---|---|
| **Mục đích** | Sổ khách hàng của cửa hàng, hỗ trợ tìm nhanh khi nhận đơn |
| **Actor** | Nhân viên (View), có `Partners.Create/Update/Delete` để ghi |
| **Input** | Tên, SĐT, 3 số cuối SĐT, địa chỉ, Active |
| **Output** | Partner với các trường tự sinh (xem Business Rules) |

**Business Rules**
1. `DisplayName` tự sinh: `[Ref] Tên - 3sốcuốiSĐT` (dùng trong danh sách tìm kiếm).
2. `PhoneLastThreeDigits` tự trích từ SĐT nếu không nhập.
3. Tên lưu kèm bản không dấu (`NameNoSign`) để tìm kiếm bỏ qua dấu.
4. Xoá khách không xoá đơn lịch sử.

**Validation**: tên bắt buộc; SĐT định dạng số.

**Error cases**: `PARTNER_NOT_FOUND` khi tham chiếu khách không tồn tại (luồng tạo đơn).

**AC**
- AC1: Tìm "nguyễn" tìm được cả "Nguyễn Văn An" và "nguyen van a".
- AC2: Nhập SĐT → 3 số cuối tự điền.
- AC3: Chi tiết khách hiển thị: tổng đơn, tổng chi, công nợ, lịch sử đơn, nút "Tạo đơn" đi kèm customerId.

---

## F-05 · Quản lý Dịch vụ

| | |
|---|---|
| **Mục đích** | Danh mục dịch vụ + giá của cửa hàng |
| **Actor** | Nhân viên (View), có `Services.Create/Update/Delete` để ghi |
| **Input** | Tên, mã, mô tả, giá/đơn vị (VND), tính theo kg?, cân tối thiểu, giá tối thiểu, Active |
| **Output** | Service |

**Business Rules**
1. `IsWeightBased=true` → tính tiền theo cân nặng, cần `MinimumWeight` (kg tối thiểu tính tiền) và `MinimumPrice` (giá sàn VND).
2. `DefaultCode` (mã dịch vụ) **không được sửa** sau khi tạo — `UpdateDetails` cố tình giữ nguyên.
3. Chỉ dịch vụ `Active` được chọn khi tạo đơn (`SERVICE_NOT_FOUND` nếu chọn dịch vụ đã tắt).
4. Đơn cũ giữ snapshot giá — sửa giá dịch vụ không ảnh hưởng đơn đã tạo.

**AC**
- AC1: Bật "Tính trên kg" → hiện thêm 2 trường cân tối thiểu + giá tối thiểu.
- AC2: Tắt dịch vụ → không còn xuất hiện khi tạo đơn mới; đơn cũ không đổi.

---

## F-06 · Tạo đơn hàng

| | |
|---|---|
| **Mục đích** | Nghiệp vụ lõi: ghi nhận nhận đồ + tính tiền |
| **Actor** | Có `Orders.Create` |
| **Input** | PartnerId, danh sách dòng: ServiceId, số lượng/cân kg, giá, thành tiền; địa chỉ, giờ nhận đồ (tùy chọn), ghi chú |
| **Output** | Order `Status=Received`, `PaymentStatus=unpaid`, mã `ORDxxxxx` |

**Business Rules**
1. Mã đơn sinh từ IRSequence cửa hàng: `{Prefix=ORD}{5 chữ số}`, tăng dần, kiểu `no_gap`.
2. `ReceivedTime` = thời điểm tạo.
3. `TotalPrice` = Σ thành tiền các dòng (backend tính lại tổng từ dòng; giá trị từng dòng FE gửi, backend chỉ validate ≥ 0).
4. Snapshot: `ServiceName`, `UnitPrice`, `UnitOfMeasure`, `IsWeightBased` chép vào dòng đơn tại thời điểm tạo.
5. FE áp logic `MinimumWeight`/`MinimumPrice` của dịch vụ khi nhập cân; backend tin thành tiền dòng. ⚠️ Không re-validate giá sàn ở backend.
6. Màn hình hỗ trợ nhiều tab đơn song song (nhiều khách cùng lúc).

**Validation**: khách tồn tại; mọi ServiceId tồn tại + Active; số lượng/giá/thành tiền/cân ≥ 0.

**Error cases**: `PARTNER_NOT_FOUND`, `SERVICE_NOT_FOUND`.

**AC**
- AC1: Tạo đơn thành công → đơn xuất hiện trong danh sách với trạng thái "Đã nhận đồ", số tiền còn lại = tổng tiền.
- AC2: Đơn tạo từ trang chi tiết khách (`?customerId=`) tự chọn sẵn khách đó.
- AC3: Chọn dịch vụ đã tắt → báo lỗi không tạo được.

---

## F-07 · Cập nhật trạng thái đơn

| | |
|---|---|
| **Mục đích** | Theo dõi quy trình giặt (xem [05 · State Transition](05-state-transition.md)) |
| **Actor** | Có `Orders.Update` |
| **Input** | `orderId`, trạng thái mới ∈ {Received, Processing, Completed, Delivered} |
| **Output** | Order cập nhật `Status`; `ReceivedTime` được set khi (và chỉ khi) chuyển về `Received` mà chưa có giá trị |

**Business Rules**
1. Backend chỉ kiểm tra giá trị hợp lệ — **không có ma trận chuyển cứng** (mọi chuyển hợp lệ, kể cả lùi; về `Received` mang nghĩa "reset").
2. FE chỉ hiển thị các trạng thái phía trước (forward-only) để hướng dẫn thao tác.

**Error cases**: trạng thái ngoài 4 giá trị → `INVALID_STATUS`; đơn không tồn tại → `ORDER_NOT_FOUND`; đơn của tenant khác → 403.

**AC**
- AC1: Dropdown trạng thái chỉ cho chọn các trạng thái sau trạng thái hiện tại (FE).
- AC2: Đổi trạng thái thành công → badge màu trong danh sách cập nhật.

---

## F-08 · Sửa dòng dịch vụ của đơn

| | |
|---|---|
| **Mục đích** | Chỉnh số lượng/cân/giá sau khi nhận (vd khách thêm đồ) |
| **Actor** | Có `Orders.Update` |
| **Input** | `orderItemId`, số lượng, đơn giá, thành tiền, cân kg |
| **Output** | Dòng cập nhật + Order `TotalPrice`/`Residual`/`PaymentStatus` tính lại |

**Business Rules**: cho phép sửa ở **mọi trạng thái** (không khóa theo trạng thái); sau sửa gọi `RecalculateAmounts`.

**Validation**: `INVALID_QUANTITY` / `INVALID_UNIT_PRICE` / `INVALID_TOTAL_PRICE` / `INVALID_WEIGHT` nếu giá trị âm.

**Error cases**: `ORDER_ITEM_NOT_FOUND`.

**AC**: AC1: sửa thành tiền dòng → tổng đơn + cột "Còn lại" trong danh sách cập nhật ngay.

---

## F-09 · Thanh toán & phân bổ

| | |
|---|---|
| **Mục đích** | Thu tiền khách, cập nhật công nợ đơn |
| **Actor** | Có `Payments.Create` (thu), `Payments.View` (xem), `Payments.Delete` (hủy/xóa) |
| **Input (thu)** | PartnerId, OrderId, số tiền, phương thức (Cash/BankTransfer/Bank/Card/Other), ngày thu, ghi chú |
| **Output** | Payment `PAYxxxxx` + PaymentOrder (`AmountAllocated = min(Residual, Amount)`) + Order tính lại |

**Business Rules**
1. Phân bổ tự cap tại số còn lại; phần vượt ghi nhận trên phiếu nhưng không phân bổ.
2. Đơn đã trả đủ → chặn thu thêm (`ORDER_ALREADY_PAID`).
3. Hủy phiếu = ghi phân bổ **âm** + lý do vào note (`[Hủy: ...] lý do`); không đổi trạng thái phiếu; chặn hủy 2 lần (`PAYMENT_ALREADY_CANCELLED`).
4. Xóa phiếu = xóa cứng + gỡ toàn bộ phân bổ + tính lại đơn.
5. Phương thức thanh toán là chuỗi tự do; FE chuẩn hóa 5 giá trị trên.

**Validation**: số tiền > 0 (`INVALID_AMOUNT`).

**Error cases**: `PAYMENT_NOT_FOUND`, `NO_PAYMENT_TO_CANCEL` (phiếu chưa có phân bổ dương nào).

**AC**
- AC1: Thu đủ số còn lại → đơn chuyển "paid", nút Thanh toán biến mất khỏi danh sách.
- AC2: Thu một phần → "partially_paid", cột Còn lại giảm đúng.
- AC3: Hủy phiếu → đơn quay lại công nợ trước đó; lịch sử có dòng âm + lý do.
- AC4: Nút xóa đơn bị vô hiệu hóa với đơn đã trả đủ.

---

## F-10 · Dashboard tổng quan

| | |
|---|---|
| **Mục đích** | Bức tranh trong ngày cho chủ tiệm |
| **Actor** | Có `Orders.View` |
| **Output** | Doanh thu hôm nay/tuần/tháng/năm; số đơn; đếm đơn theo 4 trạng thái hôm nay; tổng công nợ + số đơn nợ; top 6 khách; doanh thu 7 ngày (biểu đồ); cảnh báo đơn quá hạn (⚠️ hiện luôn = 0 — chưa có ngày hẹn trả) |

**Business Rules**: "Doanh thu hôm nay" = **tổng tiền thực thu** (Σ phân bổ thanh toán trong ngày); doanh thu kỳ trong báo cáo = Σ TotalPrice đơn (xem [BP-08](03-business-process-flow.md#bp-08)).

**AC**
- AC1: Tạo đơn + thu tiền → 2 thẻ "Đơn hàng hôm nay" (đếm theo trạng thái) và "Doanh thu hôm nay" cập nhật.
- AC2: Tiện ích nhanh "Tạo đơn hàng" và "Khách hàng" hoạt động đúng đường dẫn.

---

## F-11 · Báo cáo doanh thu

| | |
|---|---|
| **Mục đích** | Phân tích doanh thu theo thời gian, dịch vụ, khách |
| **Actor** | Có `Orders.View` |
| **Input** | Khoảng ngày (mặc định từ đầu tháng đến hôm nay) |
| **Output** | KPI: Tổng doanh thu, Tổng đơn, Tổng công nợ, Giá TB/đơn; doanh thu theo ngày (biểu đồ cột); bảng theo dịch vụ (doanh thu, số lượng, số đơn); bảng theo khách (doanh thu, đã trả, công nợ); Xuất Excel |

**Business Rules**: doanh thu = Σ `Order.TotalPrice` trong kỳ (gross, gồm phần chưa thu); auto-hoán đổi from/to nếu ngược.

**AC**
- AC1: Đổi khoảng ngày → mọi KPI + bảng + biểu đồ cập nhật.
- AC2: Xuất Excel khả dụng sau khi load báo cáo, nội dung khớp màn hình.

---

## F-12 · Xuất Excel danh sách đơn

| | |
|---|---|
| **Mục đích** | Lấy dữ liệu đơn ra file Excel phục vụ đối chiếu |
| **Actor** | Có `Orders.View` |
| **Input** | Bộ lọc hiện tại trên danh sách đơn (trạng thái, ngày, tìm kiếm) |
| **Output** | File .xlsx |

**AC**: AC1: File mở được, cột khớp danh sách đơn, chỉ chứa dữ liệu cửa hàng mình.

---

## F-13 · Quản lý Nhân viên

| | |
|---|---|
| **Mục đích** | Tài khoản đăng nhập cho nhân viên cửa hàng |
| **Actor** | Có `Companies.View/Create/Update/Delete` |
| **Input (tạo)** | Tên đăng nhập, mật khẩu, email, SĐT, Active |
| **Output** | ApplicationUser gắn CompanyId cửa hàng |

**Business Rules**
1. Không thể tạo/xóa SuperAdmin/UserRoot qua module này.
2. Xóa = xóa cứng tài khoản; chặn xóa user thuộc cửa hàng khác.
3. Sửa chỉ cho: email, SĐT, Active — **không đổi username/mật khẩu** từ giao diện.

**AC**
- AC1: Nhân viên mới đăng nhập được `/app`, chỉ thấy menu theo quyền.
- AC2: Tắt "Hoạt động" → nhân viên không đăng nhập được.

---

## F-14 · Quản lý Nhóm quyền

| | |
|---|---|
| **Mục đích** | Phân quyền theo nhóm cho nhân viên |
| **Actor** | Có `Companies.*` |
| **Input** | Tên, mô tả, Active, danh sách quyền (từ 20 quyền chuẩn) |
| **Output** | PermissionGroup (Permissions lưu JSON) + gán nhân viên |

**Business Rules**
1. 20 quyền chuẩn: 5 nhóm đối tượng × CRUD (xem [07](07-role-permission-matrix.md)).
2. Quyền hiệu lực của nhân viên = **hợp** các nhóm `Active` mà họ thuộc.
3. SuperAdmin/UserRoot không phụ thuộc nhóm quyền.

**AC**
- AC1: Gỡ nhân viên khỏi nhóm → mất quyền ngay lần đăng nhập/refresh sau.
- AC2: Danh sách nhóm hiển thị số nhân viên; quản lý thành viên qua màn riêng.

---

## F-15 · In phiếu nhận / phiếu giao

| | |
|---|---|
| **Mục đích** | In phiếu đưa khách |
| **Actor** | Có `Orders.View` |
| **Input** | `orderId`, `printType` = Receive / Delivery, `templateId` (tùy chọn) |
| **Output** | HTML render từ PrintTemplate, placeholder `{{companyName}}`, `{{orderCode}}`… |

**Business Rules**: template `CompanyId=null` là **template dùng chung** toàn nền tảng (mọi cửa hàng nhìn thấy); template của cửa hàng ưu tiên.

**AC**: AC1: Phiếu nhận in đủ: cửa hàng, mã đơn, khách, danh sách dịch vụ, tổng tiền.

---

## F-16 · Cấu hình chuỗi mã (IRSequence)

| | |
|---|---|
| **Mục đích** | Cấu hình sinh mã tài liệu (Order, Payment): Prefix, Padding, NumberNext, Increment |
| **Actor** | Đã đăng nhập (⚠️ hiện **không gate permission** cho endpoint này) |
| **Business Rules** | Mã theo từng (loại tài liệu, cửa hàng); prefix mặc định = 3 chữ cái đầu uppercase; kiểu `no_gap` — số tăng kể cả khi giao dịch lỗi (có thể hụt số) |

**AC**: AC1: Đổi Prefix + NumberNext → đơn tiếp theo dùng cấu hình mới.

---

## F-17 · Template phiếu in

| | |
|---|---|
| **Mục đích** | Quản lý template HTML phiếu nhận/giao |
| **Actor** | `Orders.View` (xem), `Orders.Update` (ghi) |
| **Business Rules** | TemplateType ∈ {Receive, Delivery}; `IsDefault`/`IsActive` chọn template khi in; `CompanyId=null` = dùng chung nền tảng |

---

## F-18 · Ngừng/Xóa dữ liệu cửa hàng (SuperAdmin)

Đã mô tả tại F-03 (business rules 4, 5) và [BP-01](03-business-process-flow.md#bp-01). Điểm nhấn UAT: xóa dữ liệu **không hoàn tác**, cần xác nhận kép trên giao diện; chủ cửa hàng sau khi xóa vẫn đăng nhập được (tài khoản không bị xóa).
