# KLaundryApp — Triển khai Payment, Thu/Chi, Loyalty & Promotion (2026-12-03)

Tài liệu bàn giao theo đặc tả `KLaundryApp_Payment_Cashbook_Loyalty_Promotion_Spec.md`.
Phạm vi: Phase 1–4 (Payment & công nợ, Cashbook, Loyalty cơ bản, Promotion MVP). Phase 5 (referral, hạng thành viên, combo, giới hạn ngân sách) chưa làm — xem §5.

---

## 1. Migration & deploy

- Migration: `Infrastucture/Migrations/20261203075932_AddFinanceLoyaltyPromotion.cs` — tạo 11 bảng mới (`Refunds`, `FinanceCategories`, `Expenses`, `OtherIncomes`, `LoyaltyPrograms`, `LoyaltyAccounts`, `LoyaltyTransactions`, `Promotions`, `CustomerRewards`, `RewardRedemptions`, `PromotionUsages`) + cột mới (`Partners.DateOfBirth`, `Payments.Status/CancelledAt`, `Orders.DiscountAmount/DiscountNote/RefundedAmount`).
- Không cần chạy tay: `StartupInitializer.InitializeDatabaseAsync` chạy `Database.Migrate()` lúc startup. Deploy bình thường là đủ.
- Dữ liệu cũ an toàn: cột mới có default 0/null; `Payments.Status` default `active` cho payment cũ.
- Danh mục thu/chi mặc định seed tự động khi **tạo company mới** (10 danh mục chi + 3 danh mục thu). Company có sẵn: vào trang Danh mục thu/chi để thêm (nút thêm).
- Permission mới (17 mã, xem `Domain/Constants/Permissions.cs`) tự động xuất hiện trong màn hình phân quyền nhóm nhân viên. UserRoot/Owner có toàn quyền theo cơ chế hiện tại.

## 2. Nghiệp vụ sau triển khai

### 2.1 Payment & Công nợ (Phase 1)
- Thanh toán một phần/nhiều lần: đã có từ trước, **sửa lỗi tiền trả dư biến mất** — `CreatePaymentCommand` giờ từ chối số tiền > công nợ còn lại (`AMOUNT_EXCEEDS_REMAINING`).
- Hủy payment = reversal (PaymentOrder âm) + `Status=cancelled` + lý do bắt buộc + thời điểm; không xóa lịch sử.
- **Refund** (mới): hoàn tiền thật cho khách, theo đơn, một phần/toàn phần, cap = đã thu − đã hoàn (`REFUND_EXCEEDS_REFUNDABLE`); hủy refund đảo lại `RefundedAmount`.
- Order giờ có `DiscountAmount` (khuyến mãi/voucher) và `RefundedAmount`; công thức: `Residual = TotalPrice − DiscountAmount − PaidAmount + RefundedAmount`; `PaymentStatus` suy ra từ đó (không lệch ledger).
- Công nợ khách: `GET /api/finance/debts` (danh sách khách nợ) và `GET /api/finance/debts/{partnerId}` (tổng đơn/đã thu/đã hoàn/còn phải thu + các đơn còn nợ). FE: trang Công nợ + tab "Công nợ" trong Chi tiết khách.

### 2.2 Cashbook (Phase 2)
- **Không có bảng ghi kép**: Payment/Refund là nguồn gốc; dashboard + danh sách giao dịch tổng hợp trực tiếp từ Payment + Refund + Expense + OtherIncome (union) → không double-count (spec §7, §22).
- Dashboard thu/chi: bộ lọc hôm nay/7 ngày/tháng này/tháng trước; chỉ số thu đơn, thu khác, chi, hoàn tiền, **dòng tiền ròng**, chi theo danh mục, thu theo phương thức.
- Danh sách giao dịch hợp nhất, lọc theo loại (thu đơn/thu khác/chi/hoàn tiền) + tìm kiếm.
- Khoản chi / thu khác: CRUD + **hủy có lý do** (không xóa vật lý); danh mục thêm/sửa/ẩn (không xóa).
- Không hiển thị số dư ngân hàng như đã đối soát (spec §9.6).

### 2.3 Loyalty (Phase 3)
- `LoyaltyProgram` mỗi company (một chương trình active): `PointsPerUnit` (10.000đ → 1 điểm, làm tròn xuống), `PointValue` (1 điểm = 1.000đ khi đổi), `AwardOn` = `delivered` (cộng khi giao đơn) hoặc `paid_full` (cộng khi thu đủ — hook cả khi Delivered lẫn khi Payment).
- `LoyaltyAccount` (số dư điểm + lượt giặt) + `LoyaltyTransaction` ledger: mọi cộng/trừ/đảo là một dòng ledger; `IdempotencyKey` unique chống cấp trùng khi retry (`order:{id}:wash`, `order:{id}:points`).
- Đơn bị xóa → ledger reversal (liên kết `ReversalOfTransactionId`), không âm số dư.
- Điều chỉnh thủ công: quyền `Loyalty.Adjust`, lý do bắt buộc.
- Đổi điểm → voucher (`RedeemPoints`): trừ điểm ledger + cấp CustomerReward voucher.
- FE: tab "Ưu đãi & tích lũy" trong Chi tiết khách (điểm, lượt, tiến trình, voucher khả dụng, lịch sử ledger); cấu hình chương trình ở trang Khuyến mãi → nút "Tích điểm".

### 2.4 Promotion MVP (Phase 4)
- `Promotion` = điều kiện typed + reward typed + rules + schedule, 7 loại điều kiện:
  - Tích lũy (cấp reward khi đơn Delivered): `order_count` (10+1, lặp chu kỳ theo modulo), `service_usage`, `spend_amount` (chu kỳ ngày), `birthday` (tháng sinh — cần ngày sinh khách).
  - Tức thời (giảm giá khi tạo đơn, tự động chọn discount tốt nhất, không cộng dồn): `new_customer`, `order_min_value`, `day_of_week`.
- 5 loại reward: `percent_off` (cap max), `fixed_amount_off`, `free_service` (cap kg + cap tiền), `points`, `voucher`.
- Cấp thưởng idempotent: `CustomerReward.SourceKey` unique (milestone/ngày/năm sinh nhật); `PerCustomerLimit`; hạn dùng `RewardValidityDays` (default 60).
- Redeem: `RewardRedemption.CustomerRewardId` unique → chống double-click/concurrent; discount do backend tính từ dữ liệu gốc (không tin FE).
- Đơn bị xóa: đảo `PromotionUsage.ReversedAt` + thu hồi reward chưa dùng khi milestone/chi tiêu không còn đủ; reward đã dùng giữ nguyên lịch sử.
- Quy tắc: một đơn chỉ nhận **một** promotion instant tốt nhất (Stackable là cờ dữ liệu sẵn cho mở rộng, MVP chưa gộp nhiều).
- FE: wizard 5 bước (Thông tin → Điều kiện → Phần thưởng → Quy tắc → Xem trước bằng ngôn ngữ tự nhiên), lưu nháp/kích hoạt; lỗi cấu hình do backend validate khi Activate.

## 3. API

| Nhóm | Endpoint | Quyền |
|---|---|---|
| Refund | `GET/POST /api/refunds`, `GET /api/refunds/{id}`, `POST /api/refunds/{id}/cancel` | Refunds.View / Create / Cancel |
| Cashbook | `GET /api/finance/dashboard`, `GET /api/finance/transactions` | Finance.View |
| Danh mục | `GET/POST /api/finance/categories`, `PUT /api/finance/categories/{id}`, `POST .../set-active` | Finance.View / Finance.Categories |
| Khoản chi | `GET/POST /api/finance/expenses`, `PUT .../{id}`, `POST .../{id}/cancel` | Finance.View / Expense.* |
| Thu khác | `GET/POST /api/finance/incomes`, `PUT .../{id}`, `POST .../{id}/cancel` | Finance.View / Income.* |
| Công nợ | `GET /api/finance/debts`, `GET /api/finance/debts/{partnerId}` | Finance.Debts |
| Loyalty | `GET/POST /api/loyalty/program`, `GET /api/loyalty/customers/{id}`, `GET .../transactions`, `POST .../adjust`, `POST .../redeem-points` | Loyalty.View / Adjust / Rewards.Redeem |
| Promotion | `GET/POST /api/promotions`, `GET/PUT/DELETE /api/promotions/{id}`, `POST .../activate`, `POST .../pause` | Promotions.* |
| Reward | `GET /api/promotions/customers/{id}/rewards[/available|/progress]`, `GET /api/promotions/redemptions` | Loyalty.View |

Ví dụ:

```http
POST /api/refunds
{ "orderId": "<guid>", "amount": 50000, "paymentMethod": "Cash", "refundDate": "2026-12-03T00:00:00+07:00", "reason": "Khách hủy dịch vụ" }

POST /api/finance/expenses
{ "amount": 150000, "categoryId": "<guid>", "expenseDate": "2026-12-03", "paymentMethod": "Cash", "payee": "Tiền điện", "note": null }

POST /api/promotions   (mẫu 10+1)
{ "name": "Giặt 10 lần tặng 1 lần", "conditionType": "order_count", "conditionCount": 10,
  "rewardType": "free_service", "rewardFreeServiceId": "<guid giặt thường>",
  "rewardFreeMaxWeight": 6, "rewardValidityDays": 60, "repeatCycle": true, "autoApply": true, "stackable": false, "activate": true }

POST /api/orders  (dùng voucher khi tạo đơn)
{ "partnerId": "<guid>", "orderItems": [...], "customerRewardId": "<guid voucher>" }
```

## 4. Đối chiếu yêu cầu — Done / Partial / Not done

| Yêu cầu | Trạng thái |
|---|---|
| Payment partial/nhiều lần, lịch sử, chống thu vượt công nợ | ✅ Done |
| Hủy payment reversal + lý do; Refund một phần/toàn phần có cap | ✅ Done |
| Công nợ khách (tổng quan + chi tiết + đơn còn nợ) | ✅ Done |
| Cashbook: dashboard, giao dịch hợp nhất, thu khác, chi, danh mục, không double-count | ✅ Done |
| Loyalty ledger + idempotency + reversal + điều chỉnh có quyền riêng + đổi điểm | ✅ Done |
| Promotion: điều kiện/reward cấu hình được 8 mẫu spec §17 | ✅ Done (7/8 cấu hình được: 10+1, chi tiêu tích lũy, ngày tuần, khách mới, theo kg (minWeight trên promotion tức thời), theo dịch vụ, sinh nhật; **referral chưa có**) |
| Apply/redeem reward idempotent, hết hạn không dùng được | ✅ Done |
| Tenant isolation cho entity mới | ✅ Done (global filter + write guard + test 12 entity mới) |
| Phân quyền + audit (người tạo, lý do hủy/đảo/điều chỉnh) | ✅ Done (audit qua ledger/note/CancelReason; chưa có bảng audit chung — hệ thống chưa có) |
| Tests | ✅ 66 pass (30 test mới: domain tài chính, promotion engine, loyalty, isolation) |
| Phase 5: referral, hạng thành viên, combo, ngân sách, mở rộng theo kg tặng kg, export Excel cashbook | ❌ Not done (YAGNI — làm khi có nhu cầu) |
| Số dư đầu kỳ theo phương thức (spec §9.6) | ❌ Bỏ trong MVP (được phép bỏ) |
| Ca thu ngân | ❌ Bỏ theo spec (không bắt buộc) |
| Tích hợp thanh toán online | ❌ Ngoài phạm vi theo spec |

## 5. Giả định nghiệp vụ & giới hạn

1. **Điểm tính trên NetTotal** (giá trị đơn sau giảm giá) khi đơn hoàn thành — chính sách nhất quán mỗi chương trình (`AwardOn`).
2. Milestone `spend_amount` xét theo **ngày tạo đơn Delivered** trong chu kỳ, không theo ngày payment.
3. `day_of_week`/`new_customer`/`order_min_value` áp dụng tự động lúc **tạo đơn**, chọn discount lớn nhất trong các promotion active + AutoApply; muốn chọn tay thì tắt AutoApply (chưa có UI chọn tay từng đơn — FE chỉ tự động).
4. Voucher/reward chọn khi tạo đơn qua `customerRewardId` — FE order Create có selector "Voucher/phần thưởng" (tự tải danh sách khả dụng khi chọn khách, chỉ hiện khi có reward).
5. Cấu hình loyalty: một chương trình active mỗi company.
6. Chỉnh sửa đơn sau khi hoàn thành (đã cộng điểm) tạo delta adjustment — MVP xử lý qua **điều chỉnh thủ công** có lý do, chưa tự tính delta.
7. `Partner.DateOfBirth` thêm mới; FE form Create/Edit khách đã có trường "Ngày sinh" (gửi `dateOfBirth`); backend Create/Update partner đều nhận.
8. Refund theo đơn (không phân bổ về từng payment gốc) — đủ truy vết trong MVP.
9. Danh sách giao dịch thu/chi lấy tối đa `limit+offset` dòng mỗi nguồn rồi union — đúng với sổ nhỏ; nếu data lớn chuyển sang SQL UNION view (đã đánh dấu `ponytail:`).
