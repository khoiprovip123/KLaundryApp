# 05 · State Transition – Luồng trạng thái

Vòng đời của các đối tượng nghiệp vụ: Đơn hàng, Thanh toán (phân bổ), Cửa hàng, Dịch vụ / Khách hàng, Nhân viên, Refresh Token.

---

## 1. ĐƠN HÀNG (Order)

### Trạng thái chính — OrderStatus

| Giá trị trong hệ thống | Tên tiếng Việt | Ý nghĩa nghiệp vụ |
|---|---|---|
| `Received` | Đã nhận đồ | **Trạng thái khởi tạo.** Đã nhận đồ, đã cân, đã lập phiếu. Chưa giặt |
| `Processing` | Đang giặt | Giặt → sấy → ủi đang diễn ra |
| `Completed` | Đã giặt xong | Sạch–khô–gấp xong, chờ khách đến nhận |
| `Delivered` | Đã giao cho khách | Khách đã nhận đồ (theo nghiệp vụ: đã thanh toán hoặc thu COD). Đơn kết thúc |

### Sơ đồ chuyển trạng thái

```mermaid
stateDiagram-v2
    [*] --> Received : Tạo đơn (Orders.Create)
    Received --> Processing : Bắt đầu giặt
    Processing --> Completed : Giặt xong
    Completed --> Delivered : Khách nhận đồ
    note right of Delivered
        ⚠️ Code KHÔNG bắt buộc
        đơn paid trước khi Delivered
    end note
    Received --> Completed : được phép
    Completed --> Processing : được phép (đi lùi)
    Completed / Processing / Delivered --> Received : "reset"
    note bottom of Received
        ReceivedTime chỉ được set
        khi chuyển về Received
        mà ReceivedTime còn null
    end note
```

### Điều kiện chuyển và ai được phép

| Chuyển | Điều kiện backend | Ai được phép |
|---|---|---|
| Tạo → `Received` | Tạo đơn hợp lệ (khách + dịch vụ tồn tại) | `Orders.Create` |
| Bất kỳ → bất kỳ (4 trạng thái) | Chỉ kiểm tra giá trị hợp lệ. **Không có ma trận cứng** — mọi chuyển được chấp nhận, kể cả đi lùi | `Orders.Update` |
| Bất kỳ → `Received` | Luôn được phép (mang nghĩa reset; chỉ reset `ReceivedTime` nếu null) | `Orders.Update` |
| Giá trị sai | Từ chối `INVALID_STATUS` | — |

### Ở trạng thái nào được làm gì?

| Thao tác | Điều kiện trạng thái |
|---|---|
| Sửa dòng dịch vụ (F-08) | **Mọi trạng thái** đều cho phép (không khóa) |
| Xóa đơn | Bị chặn nếu `PaymentStatus = paid` (`ORDER_ALREADY_PAID`) — chặn theo tiền, không theo trạng thái |
| Thu tiền | Đến khi `Residual ≤ 0` (chặn theo tiền) |
| Hủy đơn | **Không có** — chỉ có xóa |

⚠️ **Điểm cần xác nhận với PO** (hiện code lỏng hơn định nghĩa nghiệp vụ):
1. `Delivered` không bắt buộc đơn đã trả đủ tiền.
2. Không khóa sửa nội dung đơn sau `Delivered`.
3. Cho phép đi lùi trạng thái (backend).

### Trạng thái thanh toán của đơn (PaymentStatus)

```mermaid
stateDiagram-v2
    [*] --> unpaid : Tạo đơn
    unpaid --> partially_paid : Thu 1 phần (PaidAmount > 0)
    partially_paid --> paid : Thu đủ (Residual ≤ 0)
    paid --> partially_paid : Hủy/xóa phiếu thu
    partially_paid --> unpaid : Hủy/xóa toàn bộ phiếu thu
    paid --> unpaid : Hủy/xóa toàn bộ phiếu thu
```

Giá trị chuẩn: `unpaid` / `partially_paid` / `paid` (lowercase). Tính lại tự động (`RecalculatePaymentStatus`) sau mọi thao tác thu/hủy/xóa phiếu. ⚠️ Code còn **đọc** giá trị cũ `"Paid"`, `"Đã thanh toán"` (dữ liệu cũ) nhưng chỉ **ghi** giá trị chuẩn.

---

## 2. PHIẾU THU (Payment)

Phiếu thu không có trường trạng thái — vòng đời thể hiện qua **phân bổ**:

```mermaid
stateDiagram-v2
    [*] --> Active : Tạo phiếu (Payments.Create)
    Active --> Cancelled : Hủy — ghi dòng phân bổ ÂM + lý do vào Note
    Active --> Deleted : Xóa cứng phiếu + gỡ phân bổ
    Cancelled --> [*]
    note right of Cancelled
        Trạng thái KHÔNG đổi; hủy 2 lần bị chặn
        (PAYMENT_ALREADY_CANCELLED — phát hiện dòng âm)
        Xóa phiếu đã hủy vẫn được phép
    end note
```

| Sự kiện | Xử lý | Quyền |
|---|---|---|
| Tạo phiếu | Phân bổ `min(Residual đơn, số tiền)`; đơn recalc | `Payments.Create` |
| Hủy phiếu | Ghi phân bổ âm (rollback có dấu vết), Note thêm `[Hủy: thời gian] lý do`, đơn recalc | `Payments.Delete` |
| Xóa phiếu | Xóa cứng + xóa mọi phân bổ, đơn recalc | `Payments.Delete` |

---

## 3. CỬA HÀNG (Company)

```mermaid
stateDiagram-v2
    [*] --> Active : SuperAdmin tạo (kèm user UserRoot + Partner + IRSequence)
    Active --> Deactivated : Soft delete (Active=false)
    Deactivated --> Active : Sửa lại Active=true
    Active --> DataPurged : DELETE /companies/{id}/data (xoá dữ liệu nghiệp vụ)
    note right of Deactivated
        Chủ cửa hàng KHÔNG đăng nhập được
        Dữ liệu giữ nguyên
    end note
```

Ngoài ra trạng thái "vô hiệu theo thời gian": `PeriodLockDate < hôm nay` → chủ cửa hàng không đăng nhập được ("Subscription expired") dù `Active=true`. Khoá kỳ chỉ SuperAdmin sửa được (gia hạn gói).

---

## 4. DỊCH VỤ (Service) & KHÁCH HÀNG (Partner)

```mermaid
stateDiagram-v2
    [*] --> Active : Tạo
    Active --> Inactive : Deactivate / Active=false
    Inactive --> Active : Bật lại
    Active --> [*] : Xóa (hard delete)
    Inactive --> [*] : Xóa
```

| Trạng thái | Tác động |
|---|---|
| Service `Inactive` | Không chọn được khi tạo đơn mới (`SERVICE_NOT_FOUND`); đơn cũ giữ snapshot, không đổi |
| Partner `Inactive` | Vẫn tồn tại trong dữ liệu; đơn lịch sử không đổi |

---

## 5. NHÂN VIÊN (ApplicationUser)

```mermaid
stateDiagram-v2
    [*] --> Active : Tạo (Companies.Create)
    Active --> Inactive : Active=false → không đăng nhập được
    Inactive --> Active : Bật lại
    Active --> [*] : Xóa cứng (chặn SuperAdmin/UserRoot)
    Inactive --> [*] : Xóa cứng
```

Tài khoản UserRoot đi kèm vòng đời Company (F-03); không thể xóa qua module nhân viên.

---

## 6. REFRESH TOKEN

```mermaid
stateDiagram-v2
    [*] --> Active : Cấp khi login/refresh (14 ngày)
    Active --> Rotated : Dùng refresh → RevokedAt = now, cấp token mới
    Active --> Expired : Quá 14 ngày
    Rotated --> [*]
    Expired --> [*]
    note right of Rotated
        1 lần dùng (rotate)
        Sai token / sai loại (admin vs app) → 401
    end note
```

`IsActive = (RevokedAt == null && ExpiresAt > now)`. Token có `TokenType` = `admin` hoặc `app`, không dùng chéo.

---

## 7. TÓM TẮT AI ĐƯỢC SỬA / XÓA / XÁC NHẬN / HỦY

| Đối tượng | Sửa | Xóa | Xác nhận/chuyển bước | Hủy |
|---|---|---|---|---|
| Đơn hàng | `Orders.Update` (mọi trạng thái) | `Orders.Delete` (chặn khi paid) | `Orders.Update` (mọi chuyển trạng thái) | Không có |
| Phiếu thu | Không sửa nội dung | `Payments.Delete` | — | `Payments.Delete` |
| Khách hàng | `Partners.Update` | `Partners.Delete` | — | — |
| Dịch vụ | `Services.Update` (không đổi mã) | `Services.Delete` | Bật/tắt Active | — |
| Nhân viên | `Companies.Update` | `Companies.Delete` (chặn SA/UserRoot) | — | — |
| Nhóm quyền | `Companies.Update` | `Companies.Delete` | — | — |
| Cửa hàng | SuperAdmin `Companies.Update` | SuperAdmin (soft/xóa dữ liệu) | — | — |
