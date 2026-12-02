# Company Data Isolation — Audit & Refactor Report

> Ngày: 2026-12-02 · Phạm vi: toàn repository (Domain / Application / Infrastructure / LaundryAPI / tests)
> Kết quả: build **0 error**, test **26/26 pass**, FE `tsc` + `vite build` pass. Không commit/push.

## 1. Mục tiêu

Chuẩn hoá cách ly dữ liệu theo `CompanyId` cho mô hình SaaS multi-tenant (dùng chung 1 DB):
- Entity thuộc company implement marker có sẵn `ICompanyOwnedEntity` (tái dùng, **không tạo** `ICompanyEntity` trùng).
- EF Core Global Query Filter fail-closed theo current company; repository/query không phải truyền `CompanyId` mỗi lần.
- Write-side tự gán/chặn `CompanyId`; không tin request.
- Handler sạch kiểm tra Company trùng lặp; giữ validation nghiệp vụ.
- Rà bypass: raw SQL, bulk, background job/consumer, `IgnoreQueryFilters`.
- Migration an toàn, có test chứng minh A không đọc/sửa/xoá được B.

## 2. Kiến trúc & nguồn CompanyId

- `IWorkContext.CompanyId` ← claim `companyId` của AppScheme JWT (`ICurrentUser`), scoped theo request.
- `LaundryDbContext.CurrentCompanyId` đọc `IWorkContext` theo **từng instance**; filter không capture giá trị lúc build model (đã test model cache).
- Admin token không có `companyId` nhưng có `is_super_admin`; AdminScheme không gọi endpoint App.

## 3. Phân loại Entity

| Nhóm | Entity | Cơ chế |
|---|---|---|
| Tenant-owned (trực tiếp) | `Order, OrderItem, Partner, Service, Payment, PaymentOrder, PermissionGroup, IRSequence` | implement `ICompanyOwnedEntity` + global filter `CurrentCompanyId != null && CompanyId == CurrentCompanyId` |
| Tenant-owned + global template | `PrintTemplate` | filter `CurrentCompanyId != null && (CompanyId == null \|\| CompanyId == CurrentCompanyId)` |
| Child (qua navigation) | `EmployeePermissionGroup` | filter `CurrentCompanyId != null && PermissionGroup.CompanyId == CurrentCompanyId` |
| Auth — **không filter** | `ApplicationUser`, `RefreshToken` | cần truy cập trước khi có claim (login/refresh); handler tự kiểm tra Company |
| Global/shared | `Company`, `ApplicationRole`, bảng Identity | registry tenant / role toàn hệ thống |

> `ICompanyOwnedEntity` (Domain) thay cho yêu cầu `ICompanyEntity` — cùng mục đích, tránh abstraction trùng.

## 4. Read Isolation

- Global query filter trong `Infrastucture/Data/LaundryDbContext.ApplyCompanyQueryFilters`; thiếu company → SQL predicate `FALSE` → **0 dòng** (đã test).
- `EfRepository.GetByIdAsync / FindAsync / GetById` cho entity `ICompanyOwnedEntity` đi qua query `DbSet.Where(Id == ...)` (áp filter) thay vì `Find()` — chặn đọc theo Id chéo company.
- `Include`/projection qua navigation cũng chịu filter (ví dụ `Order.Partner`, `PermissionGroup.EmployeePermissionGroups`).
- **Read service không còn nhận `companyId`** cho entity đã filter; handler chỉ gọi read service. (Ngoại lệ: `EmployeeReadService` vẫn nhận `companyId` vì `ApplicationUser` không có global filter.)
- `AsNoTracking` + projection DTO + `CancellationToken`; filter áp trước count/group/sum.

## 5. Write Isolation

`LaundryDbContext.SaveChanges/SaveChangesAsync → EnforceCompanyIsolation`:
- **Added**: entity `ICompanyOwnedEntity` tự gán `CompanyId = CurrentCompanyId`; nếu client gửi Company khác → `UnauthorizedAccessException`.
- **Modified**: chặn sửa entity company khác; **cấm đổi `CompanyId`** (so original vs current).
- **Deleted**: chặn xoá entity company khác.
- Không có company context: cho phép system/seeder/SuperAdmin (endpoint admin đã authorize); **app user đã xác thực mà thiếu company → từ chối**.
- Handler tạo mới **không set `CompanyId`** nữa: `CreateOrder`, `CreatePartner`, `CreateService`, `CreatePayment`, `CancelPayment` bỏ hẳn `CompanyId` khỏi command/handler; guard tự gán. `IIRSequenceService.GetNextRefAsync(code)` tự resolve company từ `IWorkContext` (throw `COMPANY_NOT_FOUND` nếu thiếu) — handler không truyền company.

## 6. Chuẩn hoá Application (bỏ kiểm tra trùng lặp)

Đã bỏ các check Company **không thể chạm tới** vì entity load qua query đã filter:
`UpdateOrderStatus`, `UpdateOrderItem`, `DeleteOrder`, `CreatePayment`, `CancelPayment`, `CreateOrder` (partner), `Update/DeletePermissionGroup`, `Add/RemoveEmployees` (group), `Update/DeletePrintTemplate`, `PaymentService.DeletePaymentAsync`.

**Giữ lại (hợp lệ)** — đã rà từng chỗ:
- `ApplicationUser`/Employee (không filter): `Update/DeleteEmployee`, `AddEmployeesToPermissionGroup` (employee thuộc company), `EmployeeReadService`, `PermissionGroupReadService` (employee company check).
- Business/authorization: `DeleteCompanyDataCommand` (SuperAdmin + target), `Create/UpdatePrintTemplate` (global vs own default), `PermissionGroupService.IsNameExists` (unique trong company), `IRSequenceService` (sequence theo company), `CompanyDataMaintenanceService` (cross-tenant có target predicate).

## 7. Bypass Surfaces

| Bề mặt | Trạng thái |
|---|---|
| `IgnoreQueryFilters` | Chỉ `CompanyDataMaintenanceService` (SuperAdmin xoá dữ liệu 1 company, predicate `CompanyId == target`) + `PermissionGroupService.GetUserPermissionsAsync/GetPermissionGroupsByUserIdAsync` (login-safety, scope `EmployeeId == userId`). |
| Raw SQL | Đã xoá `EfRepository.SqlQuery`, `ExcuteSqlCommandAsync`, `IDbContext.ExecuteSqlCommandAsync` (không còn caller). Không còn `FromSqlRaw/ExecuteSqlRaw/ExecuteUpdate/ExecuteDelete/Dapper` trong repo. |
| Bulk operations | Đã xoá toàn bộ `Bulk*`, `Ensure*`, spec-based list/count, `Table`, `DbContext` property khỏi `EfRepository`; test reflection chặn tái xuất hiện. |
| Background jobs | Không có background job truy cập dữ liệu tenant. Kafka consumer → `UserCreatedEventHandler` chỉ log. |
| Kafka events | `UserCreatedEvent` không mang tenant data; handler không query DB. |
| Seeder/migration | `TenantSeeder`/`CreateTenantCommand` tạo `LaundryDbContext` riêng cho DB tenant, chỉ ghi `Company`/`ApplicationUser` (không thuộc tenant-owned) → guard không kích hoạt. Migration không phụ thuộc HTTP tenant. |
| CompanyId từ client | Handler/read service bỏ qua `request.CompanyId`; vài property còn giữ để FE binding nhưng không dùng. |

## 8. Migration an toàn

- **Không thay đổi schema** trong đợt này.
- Data-only migration `Infrastucture/Migrations/20261202090000_BackfillCompanyId.cs` (idempotent) backfill `CompanyId` còn NULL cho `OrderItems` và `PaymentOrder` từ parent — tránh dữ liệu cũ bị filter ẩn. Chạy tự động qua `db.Database.Migrate()` lúc startup.
- Rollback: không có `Down` (data-only, không thể phân biệt dữ liệu đã backfill); backup DB trước khi deploy production.

## 9. Tests (26/26)

`tests/KLaundryApp.Tests/`:
- **CompanyIsolationTests**
  - Filter tồn tại cho đủ entity tenant-owned (gồm `PrintTemplate`, `EmployeePermissionGroup`); auth/global entity không filter.
  - Model cache: 2 context khác company → SQL dùng đúng company hiện tại (không dính company của lần build model đầu).
  - Không company → SQL fail-closed (0 dòng).
  - Write guard: chặn add/modify/delete chéo company; **chặn đổi `CompanyId`**; app user thiếu company bị từ chối.
  - Repository không lộ `SqlQuery`/`ExecuteSqlCommandAsync`/`Bulk*`.
  - Child entity filter dịch được cho query trực tiếp + `Include`.
- **ArchitectureTests**: Application↛Infrastructure; Application↛EF/AspNetCore; Domain↛EF/Kafka/AspNetCore.Http; Infrastructure→Application.

> Đây là unit/model-level. **Chưa có integration test PostgreSQL/Testcontainers** thực thi A/B trên DB thật (xem §11).

## 10. Thay đổi hành vi có chủ đích

- Request thiếu company context ở read: trước trả lỗi `COMPANY_NOT_FOUND`/list rỗng; nay global filter trả **empty/not-found** (fail-closed). AppScheme token luôn có `companyId` nên không ảnh hưởng luồng thật.
- Cross-tenant theo Id: trả `NOT_FOUND` thay vì `ACCESS_DENIED` (không lộ tồn tại).
- `GetDashboardStats`/`GetCountOrdersTodayByStatus` khi thiếu company: trả số 0 (thay vì throw); `DailyRevenues` có 7 phần tử 0.
- PrintTemplate update/delete global template: chặn bởi write guard (exception khác message cũ) — vẫn không sửa được dữ liệu global/khác company.

## 11. Còn lại / đề xuất

1. **Integration test PostgreSQL/Testcontainers** (§9 doc gốc) để chứng minh A/B trên DB thật + CI. Hiện chỉ unit/model-level.
2. **Identity trong Domain** (`ApplicationUser : IdentityUser`) — ngoại lệ shared kernel đã chốt; tách sang Infrastructure nếu cần purity tuyệt đối (rủi ro cao).
3. Dọn nhỏ: using thừa trong `BaseService`, `ISpecification/CompositeSpecification` chỉ còn dùng qua `InitialSpecification`, property `CompanyId` chết trên vài query (giữ API contract), warning nullable pre-existing.
4. `RenderOrderPrintQuery` còn `IWorkContext` chỉ để null-guard — có thể bỏ nếu muốn handler thuần.
5. Audit log cho thao tác cross-tenant của SuperAdmin (chưa có hạ tầng audit).

## 12. Kiểm chứng

```bash
MSBUILDDISABLENODEREUSE=1 dotnet build LaundryAPI.sln --no-restore -v q --nologo   # 0 error
MSBUILDDISABLENODEREUSE=1 dotnet test tests/KLaundryApp.Tests/KLaundryApp.Tests.csproj --no-restore -v q  # 26/26
cd laundry-frontend && ./node_modules/.bin/tsc --noEmit && npm run build            # pass
```
