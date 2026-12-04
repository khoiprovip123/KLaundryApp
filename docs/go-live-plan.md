# Go-live Plan — 1 cửa hàng chạy thật

> Ngày: 2026-12-04 · Cơ sở: audit 2026-12-02 + rà lại full working tree 2026-12-04 (build 0 err, test 79/79, FE tsc+vite pass).
> Phạm vi: **1 cửa hàng (single-store)**. SaaS/chuỗi để sau — xem `feature-readiness-audit.md` mục 3.

## Kết luận

**Đủ chạy được ở mức cơ bản**: nhận đồ (POS đa đơn, giá theo cân) → thu tiền một phần/nhiều lần → in phiếu (Scriban) → hoàn tất/trả đồ → thu chi khác → công nợ → khuyến mãi + tích điểm → báo cáo ngày/tháng. Không còn stub nào trong luồng tiền/điểm/khuyến mãi (trừ 1 chỗ duy nhất: `OverdueOrders` hardcode 0).

Chưa giao được cho tiệm ngay vì **3 gap lõi** (Phase 1) + **dở dang commit** (Phase 0):

| Gap | Vì sao chặn |
|---|---|
| Không có **ngày hẹn trả** | Tiệm giặt luôn bị hỏi "bao giờ lấy được đồ"; không có field → không cảnh báo trễ, dashboard "Đơn quá hạn" luôn 0 (`DashboardReadService.cs:136`) |
| Không có **huỷ đơn** | Chỉ có hard-delete (đã chặn khi đã trả tiền). Nhầm đơn/phải huỷ giữ chứng từ → không làm được. `ValidateStatusTransition` là no-op (`UpdateOrderStatusCommand.cs:70`) |
| Working tree **chưa commit** | `FinanceTabs/DayReport/MonthlyRevenue` + sửa routes chưa commit — build release hiện tại thiếu cả tab Tài chính/Reports |

---

## Phase 0 — Chốt phát hành (≈ nửa ngày)

1. **Commit working tree** (finance, reports, promotions, GetDailyCashflowQuery). Nhánh mới nếu muốn review.
2. ~~**Fix NRE**: `OrdersController.GetOrderById`~~ — **xong 2026-12-04**: query trả null, controller map 404 cho cả không-tồn-tại lẫn khác-company (không lộ tồn tại); lỗi hệ thống vẫn 500.
3. ~~Dọn chết~~ — **xong 2026-12-04**: bỏ `customerCheck` không dùng (2 chỗ), xoá endpoint hỏng `GetCustomerByCompanyId` (không có caller nào).
4. ~~`totalAdvance` hardcode~~ — **xong 2026-12-04**: xoá card Tạm ứng (Domain không có nghiệp vụ ứng trước — không hardcode dữ liệu giả).
5. ~~Doanh thu gross/net~~ — **xong 2026-12-04** (kéo lên trước từ Phase 2): report thêm `TotalDiscount/TotalNetRevenue/TotalCollected/TotalRefunded` + per-day; FE hiển thị đủ, nhãn "trước KM" đồng bộ. FE quick-pay thiếu partnerId — **xong**: BE suy ra từ đơn, gửi khác bị chặn `PARTNER_MISMATCH`.

## Phase 1 — Gap lõi vận hành (≈ 2 ngày)

### 1.1. Ngày hẹn trả
- `Order` thêm `ExpectedReturnTime` (nullable) — 1 migration.
- `CreateOrderCommand`: nhận field mới; FE `orders/Create.tsx` thêm input, mặc định = giờ nhận + turnaround của service (dùng `Service.MinimumWeight`-style: thêm 1 field turnaround giờ trên Service nếu muốn tự tính — hoặc để NV nhập tay, không tự tính: **đơn giản hơn, đủ dùng**).
- `DashboardReadService`: đếm overdue = `ReceivedTime < now, status ∈ {Received, Processing}, ExpectedReturnTime < now` — thay hardcode 0.
- `orders/List.tsx`: filter "quá hạn" + tô đỏ ngày hẹn ở detail.

### 1.2. Huỷ đơn + transition matrix
- Thêm `Cancelled` vào `OrderStatus`.
- `ValidateStatusTransition`: bảng chuyển hợp lệ thật (Received→Processing→Completed→Delivered; huỷ chỉ từ Received/Processing; Delivered khoá). Đơn huỷ phải `Residual == TotalPrice` (chưa thu tiền) — đã thu thì hoàn tiền trước.
- Huỷ = soft (giữ record, `Status = Cancelled`), reverse loyalty/promotion theo đúng path `DeleteOrderCommand` đang có.
- FE: nút Huỷ (confirm + reason) ở `orders/Detail.tsx`; tab trạng thái thêm Huỷ.

## Phase 2 — Quyết định + tinh chỉnh (≈ 1 ngày, làm sau khi Phase 1)

- **Doanh thu report đang gross** (`ReportReadService.cs:47` dùng `TotalPrice` trước giảm giá, còn công nợ dùng `Residual`): chốt 1 định nghĩa — khuyến nghị thêm cột "doanh thu sau KM" bên cạnh gross, không đổi nghĩa cột cũ.
- Filter `categoryId` server-side cho `/finance/transactions` (`FinanceReadService.cs:191`) — cosmetic.
- **Đối soát ca / close-shift**: spec `phieuthuchi.md` cố tình không có. Chỉ làm khi tiệm yêu cầu bán ca.
- Loyalty hạng/thẻ, khuyến mãi stack >1/đơn: backlog, khi kinh doanh đòi.

## Phase 3 — Vận hành production (từ audit cũ, chưa xong)

- Logout/revoke refresh token (endpoint chưa có).
- CI chạy `dotnet test` + `tsc && vite build`; 1 integration test PostgreSQL smoke.
- TLS ở reverse proxy + backup DB tự động (đã là P4 từ 2026-12-01).
- Audit log, SMS/Zalo thông báo, giao nhận, thanh toán online, express fee: **backlog** — chỉ làm khi cửa hàng thật đòi hỏi cụ thể.

## Kiểm chứng khi xong mỗi phase

- `dotnet build` 0 err + `dotnet test` pass (hiện 79 — thêm test cho transition matrix + overdue).
- FE `tsc --noEmit` + `vite build` pass.
- 1 ca thủ công: tạo đơn có ngày hẹn → thu 1 phần → in phiếu → huỷ đơn chưa thu (được) → huỷ đơn đã thu (bị chặn) → báo cáo ngày phản ánh đúng.
