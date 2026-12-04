# Feature Readiness Audit — KLaundryApp

> Ngày: 2026-12-02 · Phạm vi: backend (`Domain`, `Application`, `Infrastucture`, `LaundryAPI`) + frontend (`laundry-frontend`).
> Phương pháp: rà controller/handler/route/API client read-only; các kết luận nặng được xác minh trực tiếp trong mã nguồn.
> Lưu ý: frontend đang ở cây làm việc **refactor admin/app dở dang** (chưa commit), nên phần "wiring" phản ánh trạng thái hiện tại, không phải bản đã release.

---

## Cập nhật 2026-12-04 — rà lại sau DDD refactor + printing + finance

Xem `go-live-plan.md` (plan fix còn lại). Thay đổi chính so với bản dưới đây:

- **Đã xong**: finance/cashbook/thu chi/công nợ, reports (revenue + daily cashflow + FE ngày/tháng), loyalty điểm, promotions áp vào đơn (auto + voucher + milestone), in ấn Scriban end-to-end, refactor DDD/CQRS (79 test). Không còn stub trong luồng tiền — chỉ còn `OverdueOrders` hardcode 0.
- **Còn chặn go-live 1 tiệm**: không có ngày hẹn trả; không có huỷ đơn (validator transition là no-op); working tree finance/reports chưa commit. Chi tiết + fix: `go-live-plan.md`.

## Cập nhật 2026-12-02 — batch sửa đầu tiên

Đã khắc phục các P0/P1 độc lập (23 file):

- **FE wiring**: sửa prefix `/app|/admin`, `/partners→/customers`, `/permissiongroups→/permission-groups`, bỏ double `/api` ở auth.
- **Auth scheme**: thêm `[Authorize(AuthenticationSchemes = "AppScheme")]` cho Payments, PrintTemplates, IRSequences, OrderItems, OrderPayments, Export.
- **Khoá cửa hàng**: enforce `Company` exists/`Active`/`PeriodLockDate` khi login + refresh.
- **Reports/Dashboard**: implement thật, fail-closed theo `_workContext.CompanyId`, bỏ tin `request.CompanyId`.
- **Payments/Print**: `GetPayments` phân trang/lọc thật, `GetPaymentById` map thật + ownership, `RenderOrderPrint` tính `paidAmount` theo đúng order, `GetOrderPrint` in mặc định trả dữ liệu thật.

Kiểm chứng: backend build **0 error / 0 warning**, test **20/20**, FE `tsc` + `vite build` **pass**.

Giả định cần biết:
- Doanh thu báo cáo = **tổng giá trị đơn (`TotalPrice`)**, không phải tiền thực thu; công nợ/đã thu tách field riêng.
- Dashboard `OverdueOrders = 0` (Order chưa có trường ngày hẹn trả).
- `PaymentDto.CreatedBy/UpdatedBy` để null (DTO `Guid?` vs `BaseEntity` dùng `string`).
- `GetPayments` trả 1 dòng/phiếu thu; nếu 1 phiếu phân bổ nhiều đơn thì `OrderId/OrderCode` lấy đơn đầu tiên.

Chưa làm (ngoài batch): multi-store ops (Branch, audit cross-tenant, UI quản trị chuỗi), integration test PostgreSQL + CI, logout/revoke, chống trùng IRSequence, tenant per-DB (đã chốt **giữ DB chung**).

---

## 0. Kết luận nhanh

| Câu hỏi | Trả lời |
|---|---|
| Đã có bao nhiêu tính năng ổn? | ~18 nhóm; **~9 nhóm dùng được**, 6 nhóm **một phần**, 3 nhóm **stub**, 6 controller **hỏng auth** |
| Đủ cho **1 tiệm** chạy thật? | **Chưa** — luồng lõi có, nhưng báo cáo/doanh thu/thanh toán qua API chưa dùng được |
| Đủ cho **nhiều cửa hàng (SaaS)**? | **Chưa** (~40%) — tầng tách tenant tốt, thiếu onboarding/license/audit/quản trị chuỗi |
| Đủ tính năng đáp ứng kinh doanh? | **~45%** — thiếu báo cáo, công nợ/đối soát, giao nhận, thông báo, thanh toán online |

Ước lượng (chủ quan): code tính năng ~**60%**, chạy end-to-end trên cây hiện tại ~**25–30%**, production-ready ~**35%**.

Quy mô đã rà: **18 controller, ~67 endpoint**, 55 handler MediatR, ~21 route app + 6 route admin, 1 project test (20 unit test tenant isolation, chưa có integration test).

## 1. Nhóm đã tương đối ổn

| Nhóm | Trạng thái | Ghi chú |
|---|---|---|
| Đơn hàng (Orders) | Dùng được | Tạo đa tab, nhiều dòng dịch vụ, đổi trạng thái, sửa dòng, in phiếu (khi có template), xoá |
| Khách hàng (Partners/Customers) | Dùng được | CRUD, mã tự tăng, soft-delete |
| Dịch vụ & giá | Dùng được | CRUD, mã tự tăng |
| Nhân viên | Dùng được | CRUD qua Identity (một số UX còn kém) |
| Nhóm quyền (Permission groups) | Dùng được | CRUD + gán/bỏ nhân viên, ma trận quyền |
| Quản lý cửa hàng (SuperAdmin) | Dùng được | CRUD company + xoá dữ liệu company |
| Auth | Phần lớn | Login/refresh + rotate token, lockout, tách Admin/App; **thiếu logout/revoke** |
| Tenant isolation lõi | Tốt | Global query filter fail-closed + write guard + unit test (xem `docs/KLaundryApp_Tenant_Isolation_Inventory.md`) |

## 2. Hỏng / stub — phải sửa trước khi coi là "hoạt động"

### 2.1. P0 — hiện tại không chạy end-to-end

**Frontend lệch API prefix** (cây đang refactor):

- `baseURL = '/api'` (`laundry-frontend/src/api/http.ts:20`, `src/api/client.ts:6-10`) nhưng client gọi `/orders`, `/partners`, `/permissiongroups`, `/companies`, `/reports/revenue`… thay vì `/api/app/...` hoặc `/api/admin/...`.
- Auth bị double prefix: `client` (base `/api`) + `/api/admin/auth/login` → `/api/api/admin/auth/login` (`laundry-frontend/src/store/auth.ts:48-52, 93-98`).
- `/partners` ↔ backend là `/api/app/customers`; `/permissiongroups` ↔ `/api/app/permission-groups`; `/companies` ↔ `/api/admin/companies`.

Hệ quả: phần lớn màn hình không tải được dữ liệu dù UI và handler đã có.

**6 controller thiếu `AuthenticationSchemes`:**

`Program.cs` đặt `DefaultAuthenticateScheme = null` / `DefaultChallengeScheme = null`; chỉ controller khai báo scheme mới xác thực được. Các controller sau không khai báo:

- `LaundryAPI/Controllers/PaymentsController.cs`
- `LaundryAPI/Controllers/PrintTemplatesController.cs`
- `LaundryAPI/Controllers/IRSequencesController.cs`
- `LaundryAPI/Controllers/OrderItemsController.cs`
- `LaundryAPI/Controllers/OrderPaymentsController.cs` (class `PaymentOrdersController`)
- `LaundryAPI/Controllers/ExportController.cs`

Hệ quả: module thanh toán, in template, export Excel, IR sequence, sửa order item **không gọi được** (401/500 trước khi vào action). Cần integration test xác nhận, nhưng theo inspection là chắc chắn.

### 2.2. P1 — stub trả dữ liệu rỗng

| Vị trí | Vấn đề |
|---|---|
| `Application/Reports/Queries/GetRevenueReportQuery.cs:47` | `return new RevenueReportDto();` — báo cáo doanh thu toàn 0 |
| `Application/Dashboard/Queries/GetDashboardStatsQuery.cs` | Trả DTO rỗng |
| `Application/Payments/Queries/GetPaymentByIdQuery.cs:36` | `return new PaymentDto();` |
| `Application/Payments/Queries/GetPaymentsQuery.cs` | Lọc sai; `TotalItems` cứng = 5; không phân trang/date/search |
| `Application/Orders/Queries/GetOrderPrintQuery.cs:39-43` | In đơn không có `templateId` → DTO rỗng |
| `Application/Orders/Queries/RenderOrderPrintQuery.cs:89-90` | `paidAmount` cộng toàn bộ payment của company, không lọc theo order |
| `Application/Orders/Commands/DeleteOrderCommand.cs:58-59` | Công nợ luôn = tổng đơn (TODO), guard "đã thanh toán" vô hiệu |
| `LaundryAPI/Controllers/ExportController.cs` | Export revenue dựng từ report stub → file rỗng; export orders không lấy `CompanyId` từ token |

### 2.3. TODO / NotImplemented đáng chú ý

- `Domain/EventHandlers/UserCreatedEventHandler.cs:21-34` — handler Kafka chỉ log + TODO.
- `Domain/Service/KafkaConsumerService.cs` — AutoCommit, retry/DLQ TODO.
- `Domain/Service/BaseService.cs:102,119,160` — `NotImplementedException`.
- `Domain/Caching/ApplicationUserCache.cs:74` — `NotImplementedException`.
- `Application/Orders/Commands/CreateOrderCommand.cs:119-121` — pickup/address luôn null.
- `Application/Orders/Queries/GetOrderByIdQuery.cs:62` — `ServiceCode` TODO.
- `LaundryAPI/Controllers/App/CustomersController.cs:64-71` — endpoint `GetCustomerByCompanyId` tự thừa nhận "doesn't make sense".

## 3. Multi-cửa hàng — sẵn sàng chưa?

**Đã có:**
- Tách dữ liệu tenant ở EF (global filter `ICompanyOwnedEntity` + write guard) — fail-closed, có test.
- Company CRUD cho SuperAdmin; admin/app token tách biệt.

**Còn thiếu / rủi ro:**

| # | Rủi ro | Mức | Bằng chứng |
|---|---|---|---|
| 1 | `Company.Active` / `PeriodLockDate` không được enforce → khoá cửa hàng vô tác dụng, user vẫn login/ghi | P1 | `LaundryAPI/Controllers/App/AuthController.cs:81-90`; không nơi nào đọc 2 field ngoài CRUD |
| 2 | 6 controller không xác thực được (mục 2.1) | P1 | xem trên |
| 3 | Tenant DB riêng dormant: `MultiTenancy:Enabled=false`, `AppTenantDbContext` không có migration (bảng `Tenants` chưa tạo). **Quyết định 2026-12-02: giữ dùng chung 1 DB**, nhánh per-DB để dormant, không ưu tiên | — (deferred) | `LaundryAPI/appsettings.json:18-22`, `LaundryAPI/Program.cs:254-255` |
| 4 | Onboarding chưa đủ: tạo company không transaction, không seed dữ liệu mặc định, không trả companyId | P1 | `Application/Companies/Commands/CreateCompanyCommand.cs:42-93` |
| 5 | SuperAdmin cross-tenant không có audit log | P2 | `Application/Companies/Commands/DeleteCompanyDataCommand.cs`; không có hạ tầng audit |
| 6 | Không có `Branch` — mỗi Company = 1 cửa hàng, không mô hình chuỗi | P2 | không có entity liên quan |
| 7 | `IRSequence` read-modify-write không khoá/unique → nguy cơ trùng mã đơn khi đồng thời | P2 | `Domain/Service/IRSequenceService .cs:23-51` |
| 8 | Refresh token lưu plaintext; không logout/revoke-all; claim không revalidate DB trong 8h token | P2 | `LaundryAPI/Services/RefreshTokenService.cs` |
| 9 | Chưa có integration test tenant isolation thực thi; CI chỉ build/push image | P2/P3 | `tests/KLaundryApp.Tests/CompanyIsolationTests.cs`; `.github/workflows/docker-image.yml` |
| 10 | Write guard không phủ raw SQL / `ExecuteUpdate/Delete` (hiện chưa có caller) | P3 | `Infrastucture/Data/LaundryDbContext.cs` (ghi chú inventory §4) |

## 4. Tính năng nghiệp vụ còn thiếu để vận hành tiệm

- **Báo cáo doanh thu & dashboard thật** (doanh thu ngày/tháng, top khách, công nợ).
- **Công nợ / đối soát / thanh toán một phần**: có `PaidAmount/Residual` nhưng API đọc payment hỏng, không báo cáo công nợ theo khách, không phân bổ 1 phiếu thu cho nhiều đơn, không credit nạp trước.
- **Giao nhận (pickup/delivery)**: entity có field nhưng CreateOrder luôn null; không quy trình/phí/trạng thái giao.
- **In tem/nhãn**: chỉ in HTML template; không barcode/QR; in mặc định trả rỗng.
- **Thông báo** SMS/Zalo/Email/push: không có.
- **Nhập nhanh**: không barcode/QR scan, không tạo khách inline (UI có modal nhưng chưa liên kết đầy đủ).
- **Thanh toán online** (VNPay/MoMo/QR): `PaymentMethod` chỉ là text tự do.
- **Loyalty/điểm/thẻ, audit log, import dữ liệu, hoá đơn điện tử**: không có.
- **Logout / quản lý phiên**: không có endpoint.
- **Subscription/billing/license**: field có nhưng chỉ lưu/hiển thị, không enforce.

## 5. Frontend — màn hình & khoảng trống

> Đánh giá theo UI đã viết; nhiều màn hiện không tải dữ liệu do lệch API prefix (mục 2.1).

- **Hoàn chỉnh (UI):** orders list/create/detail, customers list/edit, services list, employees list, permission groups (list/create/edit/manage employees), companies (admin), login.
- **Một phần:** dashboard (KPI rỗng, top khách trống), customers detail (3/4 tab không có panel, "Tạm ứng" hardcode 0), employees (search backend bỏ qua), reports (UI đủ nhưng dữ liệu rỗng).
- **Placeholder/dead route:** `services/new|:id/edit`, `employees/new|:id/edit`, `customers/new`, `companies/:id/edit` (trùng modal, không có lối vào).
- **Backend có nhưng FE thiếu UI:** PrintTemplates CRUD, IRSequences, Tenants, huỷ thanh toán, lịch sử thanh toán, quản lý role, xoá dữ liệu company.
- **Lỗi UX nhỏ:** xoá order/service/employee không confirm; `console.log` sót trong `orders/Create.tsx`; `key` React undefined ở lịch sử thanh toán; toggle `active` khi tạo khách không gửi.
- **Type-check:** `tsc --noEmit` pass; vấn đề là runtime/API contract, không phải type.

## 6. Đề xuất thứ tự khắc phục

1. **Sửa wiring FE** (prefix `/app|/admin`, `/partners→/customers`, `/permissiongroups→/permission-groups`, bỏ double `/api`) — nhỏ nhưng mở khoá gần như toàn bộ UI.
2. **Thêm `AuthenticationSchemes`** cho 6 controller + test gọi thật.
3. **Implement** `GetRevenueReportQuery`, `GetDashboardStatsQuery`, `GetPayments`/`GetPaymentById`, sửa in mặc định + `paidAmount` theo order.
4. **Enforce** `Company.Active`/`PeriodLockDate`.
5. **Giữ dùng chung 1 DB** (đã chốt 2026-12-02): không làm migration/quản lý tenant per-DB lúc này; cách ly dữ liệu dựa vào `CompanyId` (global filter + write guard). Nhánh tenant-DB để dormant, dọn/hoàn thiện khi thực sự scale.
6. Trước khi bán SaaS: audit cross-tenant, onboarding + seed mặc định, chi nhánh (nếu cần), báo cáo chuỗi, integration test + CI, logout/revoke.

## 7. Ghi chú

- Lỗi FE phần lớn do **refactor admin/app đang dở** (working tree chưa commit), không phải thiếu tính năng — sửa prefix là phần lớn.
- Backend lõi (đơn/khách/dịch vụ/phân quyền) khá hoàn chỉnh; điểm yếu tập trung ở **thanh toán, báo cáo, dashboard, in ấn và multi-store ops**.
- Tài liệu liên quan: `docs/KLaundryApp_Global_Query_Filters_Tasks.md`, `docs/KLaundryApp_Tenant_Isolation_Inventory.md`, `docs/production-readiness-audit.md`.
