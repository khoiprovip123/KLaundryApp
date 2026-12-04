# Khuyến mãi & Tích điểm — Đặc tả chức năng

> Cập nhật 03/12/2026 · Frontend: `laundry-frontend/src/pages/promotions/` · Backend: Promotion / Loyalty module

## 1. Mô tả tính năng

Cho phép chủ cửa hàng tự tạo và quản lý chương trình khuyến mãi cho khách giặt ủi **không cần sửa code**:

- Chương trình gồm: **điều kiện** (khách phải làm gì) + **phần thưởng** (nhận được gì) + **quy tắc** (hạn, giới hạn, tự động/thủ công).
- 7 loại điều kiện, 5 loại phần thưởng (xem bảng dưới).
- Thưởng được cấp tự động khi đơn thỏa (hoặc nhân viên chọn thủ công), có hạn dùng, có thể lặp chu kỳ.
- Kèm **chương trình tích điểm** toàn cửa hàng: quy đổi tiền → điểm → giá trị điểm.

Phân quyền: `Promotions_Create`, `Promotions_Update`, `Promotions_Delete`, `Loyalty_Adjust`.

## 2. Luồng

```
Danh sách (/app/promotions)
  ├─ Tạo chương trình → Wizard 5 bước → [Lưu nháp] hoặc [Kích hoạt ngay]
  ├─ Bấm dòng / Sửa → Chi tiết → Sửa (wizard, đổ sẵn dữ liệu)
  ├─ Tạm dừng ⇄ Kích hoạt (trực tiếp ở list hoặc detail)
  └─ Xoá (chỉ nháp, có confirm)

Trạng thái:  draft ──kích hoạt──► active ──tạm dừng──► paused
                                     ▲                    │
                                     └──────kích hoạt─────┘

Đơn hàng khi hoàn thành/giao:
  đơn thỏa điều kiện → autoApply? tự áp KM tốt nhất : NV chọn thủ công
  → cấp thưởng (giảm giá vào đơn / tặng lượt / tặng điểm / voucher)
  → thưởng có hạn dùng `rewardValidityDays`; repeatCycle → tích chu kỳ mới
```

Quy tắc chính:

1. Một đơn chỉ nhận **một** chương trình giảm giá tốt nhất, trừ khi bật `stackable`.
2. Tạm dừng: không cấp thưởng mới; thưởng đã cấp vẫn dùng theo hạn.
3. Chỉ xoá được chương trình nháp chưa phát sinh dữ liệu.
4. Kích hoạt thất bại nếu cấu hình thiếu (báo lỗi cụ thể).
5. Điểm tích trên giá trị đơn **sau giảm giá**; tắt tích điểm không mất lịch sử.

## 3. Màn hình

### 3.1 Danh sách — `/app/promotions`

**Nút**

| Nút | Vị trí | Hành động | Điều kiện |
|---|---|---|---|
| Tích điểm | Header | Mở modal tích điểm | `Loyalty_Adjust` |
| Tạo chương trình | Header | → `/app/promotions/new` | `Promotions_Create` |
| Sửa (icon) | Từng dòng | → `/app/promotions/:id/edit` | `Promotions_Update` |
| Tạm dừng (icon) | Từng dòng | Pause + toast | đang `active` |
| Kích hoạt (icon) | Từng dòng | Activate + toast | khác `active` |
| Xoá (icon) | Từng dòng | Confirm → xoá nháp | đang `draft`, `Promotions_Delete` |

**Field hiển thị**: Tên · Điều kiện · Phần thưởng (+ %/số tiền) · Thời hạn (bắt đầu → kết thúc) · Badge trạng thái (Nháp/Đang chạy/Tạm dừng).

**Bộ lọc**: ô tìm theo tên (debounce 300ms); nút lọc trạng thái `Tất cả / Nháp / Đang chạy / Tạm dừng`.

**Mobile**: bảng thay bằng danh sách thẻ (tên + badge, dòng "điều kiện → thưởng").

### 3.2 Tạo / Sửa — Wizard 5 bước — `/app/promotions/new`, `/app/promotions/:id/edit`

Nút điều hướng: `Huỷ` · `← Trước` · `Tiếp →` (mọi bước); bước 5 thêm `Lưu nháp` + `Kích hoạt ngay`.

**Bước 1 — Thông tin**

| Field | Loại | Bắt buộc | Ghi chú |
|---|---|---|---|
| Tên chương trình | text | ✓ | thiếu → chặn lưu |
| Mô tả | textarea | | |
| Ngày bắt đầu | date | | trống = không giới hạn |
| Ngày kết thúc | date | | trống = không giới hạn |

**Bước 2 — Điều kiện**

| Field | Loại | Bắt buộc | Ghi chú |
|---|---|---|---|
| Loại điều kiện | select | ✓ | 7 loại bên dưới |
| Khối lượng đơn tối thiểu (kg) | number | | áp dụng mọi loại |

Field phụ theo loại điều kiện:

| Loại | Field phụ |
|---|---|
| `order_count` — Số lượt giặt | Số đơn* · Chỉ tính đơn có dịch vụ (select, tuỳ chọn) |
| `service_usage` — Số lần dùng dịch vụ | Số lần* · Dịch vụ áp dụng (select) |
| `spend_amount` — Chi tiêu tích lũy | Mức chi tiêu VND* · Chu kỳ tính (số ngày, trống = ∞) |
| `new_customer` — Khách mới | Checkbox "chỉ khách chưa có đơn hoàn thành" |
| `order_min_value` — Đơn tối thiểu | Giá trị đơn VND* |
| `day_of_week` — Ngày trong tuần | Chọn nhiều ngày T2…CN (nút toggle) |
| `birthday` — Tháng sinh nhật | (không có) |

**Bước 3 — Phần thưởng**

| Field | Loại | Bắt buộc | Ghi chú |
|---|---|---|---|
| Loại phần thưởng | select | ✓ | 5 loại bên dưới |
| Hạn sử dụng thưởng (ngày) | number | | default 60 |
| Lặp lại chu kỳ | checkbox | | nhận thưởng xong → tích tiếp |

Field phụ theo loại thưởng:

| Loại | Field phụ |
|---|---|
| `percent_off` — Giảm % | Phần trăm* (1–100) · Giảm tối đa VND |
| `fixed_amount_off` — Giảm tiền cố định | Số tiền giảm VND* |
| `free_service` — Miễn phí dịch vụ | Dịch vụ miễn phí* · Giới hạn kg (vượt quá tính giá hiện hành) |
| `points` — Tặng điểm | Số điểm* |
| `voucher` — Voucher | Giá trị VND* · Điều kiện đơn tối thiểu VND |

**Bước 4 — Quy tắc**

| Field | Loại | Ghi chú |
|---|---|---|
| Giá trị đơn tối thiểu để áp dụng (VND) | number | |
| Giới hạn số lần nhận thưởng / khách | number | trống = không giới hạn |
| Tự động áp dụng | checkbox | tắt = NV chọn thủ công khi tạo đơn |
| Cho phép cộng dồn | checkbox | mặc định 1 đơn 1 KM tốt nhất |

**Bước 5 — Xem trước**

- Không field nhập — hiển thị câu mô tả tổng hợp sinh từ form, ví dụ: *"Khách hoàn thành 10 đơn sẽ 1 lượt miễn phí dịch vụ X (tối đa 6kg). Phần thưởng có hạn dùng 60 ngày. Sau khi nhận thưởng, tiếp tục tích lũy chu kỳ mới."*
- Nút: `Lưu nháp` / `Kích hoạt ngay`.

### 3.3 Chi tiết — `/app/promotions/:id`

**Nút**: `← Danh sách` · `Sửa` · `Tạm dừng` (đang chạy) / `Kích hoạt` (khác chạy).

**Field** — 4 thẻ:

| Thẻ | Field |
|---|---|
| Điều kiện | Loại · Số lượt · Mức tiền · Chu kỳ · Dịch vụ điều kiện · Ngày trong tuần · Kg tối thiểu |
| Phần thưởng | Loại · Giá trị (%/điểm/dịch vụ + giới hạn kg/số tiền) · Hạn dùng · Lặp lại chu kỳ |
| Quy tắc & thời hạn | Bắt đầu · Kết thúc · Đơn tối thiểu · Giới hạn/khách · Tự động áp dụng · Cộng dồn |
| Trạng thái | Badge + ghi chú semantics của tạm dừng |

### 3.4 Modal — Chương trình tích điểm

| Field | Loại | Bắt buộc | Ghi chú |
|---|---|---|---|
| Tên chương trình | text | ✓ | |
| Kích hoạt tích điểm | switch | | tắt = ngưng tích mới, lịch sử giữ nguyên |
| Tiền thực thu / 1 điểm (VND) | number | ✓ | vd 10.000₫ = 1 điểm |
| Giá trị 1 điểm khi đổi (VND) | number | ✓ | vd 1 điểm = 1.000₫ |
| Thời điểm cộng điểm | 2 nút chọn | | `Khi giao đơn` / `Khi thanh toán đủ` |

Nút: `Đóng` · `Lưu`. Mỗi cửa hàng có một chương trình tích điểm duy nhất.
