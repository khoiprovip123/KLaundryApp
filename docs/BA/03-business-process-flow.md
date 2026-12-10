# 03 · Business Process Flow – Luồng nghiệp vụ

Tài liệu quan trọng nhất khi chuyển giao BA: mô tả luồng nghiệp vụ chính từ đầu đến cuối, người tham gia, điều kiện chuyển bước và nhánh ngoại lệ.

## Mục lục luồng

1. [BP-01: Onboarding cửa hàng mới (SuperAdmin)](#bp-01)
2. [BP-02: Đăng nhập & phân quyền](#bp-02)
3. [BP-03: Tiếp nhận khách hàng](#bp-03)
4. [BP-04: Tiếp nhận đơn hàng (nghiệp vụ lõi)](#bp-04)
5. [BP-05: Vận hành giặt — theo dõi trạng thái](#bp-05)
6. [BP-06: Thu tiền & phân bổ thanh toán](#bp-06)
7. [BP-07: Giao trả khách — kết thúc đơn](#bp-07)
8. [BP-08: Báo cáo & xuất Excel](#bp-08)
9. [BP-09: Quản trị nhân sự cửa hàng](#bp-09)

---

<a id="bp-01"></a>
## BP-01: Onboarding cửa hàng mới

| | |
|---|---|
| **Kích hoạt** | SuperAdmin đăng nhập Admin portal |
| **Người tham gia** | SuperAdmin (thực hiện), Chủ cửa hàng (được cấp tài khoản) |

```mermaid
flowchart TD
    A[SuperAdmin mở Danh sách cửa hàng] --> B[Thêm cửa hàng mới]
    B --> C{Dữ liệu hợp lệ?<br/>userName phải là email<br/>password ≥ 8 ký tự, có số}
    C -- Không --> C1[Hiện lỗi, yêu cầu nhập lại]
    C -- Có --> D[Hệ thống tạo trong 1 giao dịch:<br/>1. Company<br/>2. User chủ cửa hàng IsUserRoot + role UserRoot<br/>3. Partner đại diện + chuỗi mã mặc định]
    D --> E[SuperAdmin bàn giao tài khoản cho chủ tiệm]
    E --> F[Chủ tiệm đăng nhập App portal]
```

**Điều kiện / nhánh ngoại lệ:**
- `userName` của chủ cửa hàng **bắt buộc là email** (vì đồng thời là Email đăng nhập).
- Cửa hàng tạo xong mặc định `Active=true`, `PeriodLockDate` có thể null (chưa đặt hạn) — nếu đặt `PeriodLockDate < hôm nay` thì chủ cửa hàng sẽ **không đăng nhập được** ("Subscription expired").
- Ngừng hoạt động cửa hàng: soft delete (`Active=false`) — dữ liệu giữ nguyên, tài khoản không login được.
- Xoá vĩnh viễn dữ liệu nghiệp vụ: API riêng, **không hoàn tác**; không xoá Company và tài khoản user.

---

<a id="bp-02"></a>
## BP-02: Đăng nhập & phân quyền

| | |
|---|---|
| **Người tham gia** | SuperAdmin (Admin portal), Chủ cửa hàng/Nhân viên (App portal) |

```mermaid
flowchart TD
    A[Người dùng mở trang login] --> B{Khu vực nào?}
    B -- /admin --> C[POST /api/admin/auth/login]
    B -- /app --> D[POST /api/app/auth/login]
    C --> C1{Tài khoản có role SuperAdmin<br/>và Active?}
    C1 -- Không --> C2[401/403 — từ chối]
    C1 -- Có --> C3[Cấp token admin + refresh token]
    D --> D1{Kiểm tra tuần tự:<br/>Không phải SuperAdmin?<br/>user Active?<br/>có CompanyId?<br/>Company Active?<br/>PeriodLockDate chưa hết?}
    D1 -- Hết hạn gói --> D2[Lỗi: Subscription expired]
    D1 -- Không đạt --> D3[Lỗi: sai mật khẩu / không hoạt động]
    D1 -- Đạt --> D4[Nạp quyền từ Nhóm quyền<br/>IsUserRoot → toàn quyền]
    D4 --> D5[Cấp token app<br/>nhúng companyId + companyName + permissions]
    C3 --> E[Token hết hạn 480 phút<br/>Refresh token 14 ngày, 1 lần dùng]
    D5 --> E
```

**Điều kiện chuyển bước / ngoại lệ:**
- Sai mật khẩu quá số lần cho phép → Identity **lockout** tạm thời (brute-force protection).
- Token hết hạn → frontend tự gọi `/auth/refresh` với refresh token; refresh token **xoay vòng**: token cũ bị thu hồi, cấp token mới; sai loại token (admin dùng refresh token app) → 401.
- Sai "khu vực": tài khoản admin đăng nhập trang app (hoặc ngược lại) → thông báo rõ ràng "Tài khoản quản trị không thể đăng nhập tại đây".
- Endpoint đăng nhập giới hạn **10 request/phút/IP**.

---

<a id="bp-03"></a>
## BP-03: Tiếp nhận khách hàng

| | |
|---|---|
| **Người tham gia** | Nhân viên có quyền `Partners.Create` |
| **Điểm bắt đầu** | Menu "Khách hàng" hoặc ngay trong luồng tạo đơn (quick-create) |

```mermaid
flowchart TD
    A[Nhân viên mở Khách hàng] --> B{Khách mới hay đã có?}
    B -- Đã có --> C[Tìm theo tên / SĐT / mã / 3 số cuối]
    C --> C1{Thấy?}
    C1 -- Có --> Z[Dùng khách này]
    C1 -- Không --> D[Tạo mới]
    B -- Mới --> D
    D --> E{Nhập tên + SĐT hợp lệ?}
    E -- Không --> E1[Lỗi validation]
    E -- Có --> F[Hệ thống tự sinh:<br/>DisplayName = Mã + Tên + 3 số cuối SĐT<br/>NameNoSign không dấu<br/>PhoneLastThreeDigits]
    F --> Z
```

**Ngoại lệ:** xoá khách là thao tác độc lập với đơn — đơn hàng cũ vẫn giữ `PartnerId` (khách xoá không tự xoá đơn). ⚠️ Cần xác nhận với PO chính sách xoá khách có đơn lịch sử.

---

<a id="bp-04"></a>
## BP-04: Tiếp nhận đơn hàng (nghiệp vụ lõi)

| | |
|---|---|
| **Người tham gia** | Nhân viên có quyền `Orders.Create` |
| **Điểm bắt đầu** | Dashboard → "Tạo đơn hàng", menu Đơn hàng, hoặc từ chi tiết khách → "Tạo đơn" |

```mermaid
flowchart TD
    A[Mở Tạo đơn hàng] --> B[Chọn khách<br/>tìm kiếm / quick-create / deep-link ?customerId]
    B --> C[Chọn dịch vụ từ danh mục]
    C --> D{Dịch vụ tính theo kg?}
    D -- Có --> D1[Nhập cân nặng kg<br/>check: cân ≥ MinimumWeight?<br/>tiền ≥ MinimumPrice?]
    D -- Không --> D2[Nhập số lượng món]
    D1 --> E[Tính thành tiền dòng<br/>có thể chỉnh tay TotalPrice]
    D2 --> E
    E --> F{Thêm dịch vụ khác?}
    F -- Có --> C
    F -- Không --> G[Xác nhận tạo đơn]
    G --> H{Validate backend:<br/>khách tồn tại?<br/>mọi ServiceId tồn tại + Active?}
    H -- Lỗi --> H1[PARTNER_NOT_FOUND / SERVICE_NOT_FOUND]
    H -- OK --> I[Tạo đơn:<br/>Mã ORDxxxxx từ chuỗi mã<br/>Status = Received, ReceivedTime = now<br/>PaymentStatus = unpaid]
```

**Điểm cần nhớ khi handover:**
- Hệ thống cho phép mở **nhiều tab đơn** song song trong 1 màn hình (xử lý nhiều khách cùng lúc).
- Giá trên dòng đơn là **snapshot** tại thời điểm tạo — sửa giá dịch vụ không đổi đơn cũ.
- `TotalPrice` từng dòng do frontend gửi lên; backend **không tính lại** `Qty × Giá`, chỉ kiểm tra ≥ 0 và cộng tổng. ⚠️ Đây là điểm cần validate chặt ở UAT (đơn bị tổng sai nếu FE lỗi).
- Mã đơn sinh theo chuỗi riêng từng cửa hàng, kiểu `no_gap` (số bị tiêu cả khi giao dịch thất bại → có thể hụt số).

**Ngoại lệ:** không có thao tác "hủy đơn" — chỉ có **xóa đơn**, và bị chặn nếu đơn đã trả đủ tiền (`ORDER_ALREADY_PAID`).

---

<a id="bp-05"></a>
## BP-05: Vận hành giặt — theo dõi trạng thái

| | |
|---|---|
| **Người tham gia** | Nhân viên có quyền `Orders.Update` |
| **Trạng thái** | `Received` (Đã nhận đồ) → `Processing` (Đang giặt) → `Completed` (Đã giặt xong) → `Delivered` (Đã giao) |

```mermaid
flowchart LR
    A[Received<br/>Đã nhận đồ] --> B[Processing<br/>Đang giặt]
    B --> C[Completed<br/>Đã giặt xong]
    C --> D[Delivered<br/>Đã giao]
    A --> C
    A --> B
    C --> B
```

**Thao tác:** ở màn chi tiết đơn, chọn trạng thái mới từ dropdown (chỉ hiện các trạng thái **phía sau** trạng thái hiện tại — frontend hướng luồng tiến, nhưng backend không chặn đi lùi).

**Điều kiện / ngoại lệ (quan trọng khi handover):**
- Backend chỉ kiểm tra giá trị trạng thái hợp lệ (`INVALID_STATUS`). **Không có ma trận chuyển cứng**: nhân viên có quyền `Orders.Update` có thể chuyển đơn tới bất kỳ trạng thái nào, kể cả đi lùi (về `Received` được coi là "reset" — reset lại `ReceivedTime` nếu chưa có).
- Không cótimestamp khi chuyển `Processing`/`Completed`/`Delivered` (chỉ `ReceivedTime` được ghi lúc nhận đồ).
- ⚠️ Chuyển `Delivered` **không bắt buộc** đơn đã trả đủ tiền (nghiệp vụ định nghĩa "Delivered = khách đã nhận và đã trả" nhưng code không kiểm tra) — cần xác nhận với PO có muốn chặn không.
- Không có trường "ngày hẹn trả" → không có cảnh báo trễ hẹn thực sự (số "Đơn quá hạn" trên dashboard hiện luôn = 0).

---

<a id="bp-06"></a>
## BP-06: Thu tiền & phân bổ thanh toán

| | |
|---|---|
| **Người tham gia** | Nhân viên có quyền `Payments.Create` |
| **Điểm bắt đầu** | Nút "Thanh toán" trên danh sách đơn (đơn còn Residual > 0) hoặc màn chi tiết đơn |

```mermaid
flowchart TD
    A[Mở form thanh toán trên đơn] --> B[Nhập số tiền, phương thức<br/>Tiền mặt / Chuyển khoản / Thẻ / Khác]
    B --> C{Số tiền hợp lệ?<br/>> 0 và đơn chưa trả đủ?}
    C -- Không --> C1[INVALID_AMOUNT / ORDER_ALREADY_PAID]
    C -- Có --> D[Tạo phiếu thu PAYxxxxx<br/>Phân bổ = min Số còn lại, Số tiền]
    D --> E[Recalculate đơn:<br/>PaidAmount += phân bổ<br/>Residual = Total − Paid<br/>PaymentStatus =<br/>paid nếu Residual ≤ 0<br/>partially_paid nếu Paid > 0<br/>unpaid nếu chưa thu gì]
```

**Đặc điểm nghiệp vụ:**
- Phân bổ **tự cap** tại số tiền còn lại của đơn: khách đưa thừa → phần thừa vẫn ghi nhận trên phiếu thu nhưng không phân bổ vào đơn nào.
- **Hủy phiếu thu**: hệ thống ghi dòng phân bổ **âm** (rollback, không xóa dữ liệu lịch sử) và ghi lý do vào note dạng `[Hủy: yyyy-MM-dd HH:mm:ss] lý do`; đơn được tính lại công nợ. Trạng thái phiếu thu không đổi — hủy thể hiện qua phân bổ âm.
- **Xóa phiếu thu**: xóa cứng phiếu + toàn bộ phân bổ, tính lại đơn.
- Một phiếu thu gắn 1 khách, về thiết kế có thể phân bổ nhiều đơn; luồng hiện tại thu tiền từ 1 đơn nên phân bổ 1 đơn/lần.

---

<a id="bp-07"></a>
## BP-07: Giao trả khách — kết thúc đơn

```mermaid
flowchart TD
    A[Đơn Completed<br/>Đã giặt xong] --> B{Khách đến nhận?}
    B -- Có --> C{Còn nợ Residual > 0?}
    C -- Có --> D[BP-06: thu tiền trước/song song]
    C -- Không --> E[Đổi trạng thái → Delivered]
    D --> E
    E --> F[In phiếu giao template Delivery<br/>Đơn kết thúc]
    B -- Chưa đến --> G[Đơn nằm ở Completed<br/>đợi khách]
```

- In phiếu nhận (template `Receive`) thường làm lúc BP-04; phiếu giao (template `Delivery`) lúc trả đồ.
- Sau `Delivered` đơn vẫn xem/sửa được dòng dịch vụ (không có khóa theo trạng thái). ⚠️ Cần PO xác nhận có muốn khóa sau Delivered.

---

<a id="bp-08"></a>
## BP-08: Báo cáo & xuất Excel

| | |
|---|---|
| **Người tham gia** | Chủ cửa hàng / nhân viên có quyền `Orders.View` |

```mermaid
flowchart LR
    A[Chọn khoảng ngày] --> B[Xem báo cáo<br/>GET /reports/revenue]
    B --> C[KPI: Tổng doanh thu<br/>Tổng đơn, Tổng công nợ, Giá TB/đơn]
    B --> D[Doanh thu theo ngày<br/>theo dịch vụ, theo khách]
    C --> E[Xuất Excel]
    D --> E
```

- **Định nghĩa doanh thu**: báo cáo doanh thu = `SUM(Order.TotalPrice)` (tổng tiền đơn — **doanh thu ghi nhận**, gồm cả phần khách chưa trả). Tiền thực thu = tổng phân bổ thanh toán (Dashboard "Doanh thu hôm nay" dùng số này). ⚠️ Hai con số khác nhau — phải giải thích rõ với chủ tiệm.
- Dashboard hiển thị: doanh thu ngày/tháng, tổng công nợ (tổng Residual các đơn), top 6 khách, biểu đồ doanh thu 7 ngày, đếm đơn hôm nay theo 4 trạng thái.
- Lọc ngày: nếu `from > to` hệ thống tự hoán đổi.

---

<a id="bp-09"></a>
## BP-09: Quản trị nhân sự cửa hàng

| | |
|---|---|
| **Người tham gia** | Chủ cửa hàng (UserRoot) có quyền `Companies.*` |

```mermaid
flowchart TD
    A[Chủ cửa hàng] --> B[Tạo tài khoản nhân viên<br/>username, mật khẩu, email, SĐT]
    A --> C[Tạo nhóm quyền<br/>tick 20 quyền chuẩn]
    C --> D[Thêm nhân viên vào nhóm]
    B --> D
    D --> E[Nhân viên đăng nhập<br/>được cấp quyền = hợp các nhóm Active họ thuộc]
```

- Một nhân viên có thể thuộc nhiều nhóm → quyền là **hợp (union)** của các nhóm đang `Active`.
- `IsUserRoot` và `IsSuperAdmin` **không qua nhóm quyền** — luôn có toàn quyền (trong phạm vi cửa hàng riêng).
- Xóa nhân viên là xóa cứng tài khoản; bị chặn với SuperAdmin/UserRoot và tài khoản thuộc cửa hàng khác.
- Sửa nhân viên không cho đổi username/mật khẩu (từ giao diện).
