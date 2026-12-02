# Tenant / Company Isolation — Inventory & Implementation Notes

> Tài liệu đi kèm `KLaundryApp_Global_Query_Filters_Tasks.md`.
> Phản ánh trạng thái triển khai ngày 2026-12-02. Cập nhật khi thêm entity/bảng mới.

## 1. Nguồn CompanyId đáng tin cậy

- `ICurrentUser.CompanyId` (`LHK.Share.Users`) đọc claim `companyId` từ JWT app token.
  - App token được phát bởi `JwtService.GenerateAppToken` và **luôn** chứa `companyId`
    (`App/AuthController` yêu cầu user.CompanyId != null).
  - Admin token **không** có `companyId`; có `is_super_admin = true`.
- `IWorkContext.CompanyId` là abstraction được dùng xuyên suốt Domain/Application.
- `LaundryDbContext.CurrentCompanyId` đọc `IWorkContext.CompanyId` theo **từng DbContext
  instance** (scoped theo request). Global query filter tham chiếu property này, không
  capture giá trị lúc build model (đã có test chứng minh model cache vẫn dùng tenant hiện tại).
- Không lấy CompanyId từ route/query/body làm tenant security context.

## 2. Phân loại entity

| Nhóm | Entity | CompanyId trực tiếp | Cơ chế |
|---|---|---|---|
| Tenant-owned | `Order`, `OrderItem`, `Partner`, `Service`, `Payment`, `PaymentOrder`, `PermissionGroup`, `IRSequence` | Có | Global query filter `CompanyId == CurrentCompanyId` (fail-closed) + write guard |
| Tenant-owned (có global template) | `PrintTemplate` | Có | Filter `(CompanyId == null \|\| CompanyId == CurrentCompanyId)` — template global dùng chung |
| Child (qua quan hệ) | `EmployeePermissionGroup` | Không | Filter qua navigation `PermissionGroup.CompanyId == CurrentCompanyId` |
| Auth (không filter) | `ApplicationUser`, `RefreshToken` | Có (nhưng không filter) | Cần truy cập trước khi có claim: login, refresh token. Kiểm tra ownership tường minh ở handler |
| Global/shared | `Company`, `ApplicationRole`, bảng Identity | Không | Registry tenant / role toàn hệ thống, không thuộc tenant |

Lý do loại trừ `ApplicationUser`/`RefreshToken`: nếu filter fail-closed, login và refresh
(không có company claim) sẽ không tìm thấy user/token. Các handler đọc/ghi employee phải tự
kiểm tra `CompanyId` (đã harden `GetPageEmployeeQuery`, `GetEmployeeByIdQuery`).

## 3. Read isolation (global query filter)

Áp dụng trong `LaundryDbContext.OnModelCreating` → `ApplyCompanyQueryFilters`.

- Fail-closed: khi `CurrentCompanyId == null`, filter sinh điều kiện luôn false → 0 bản ghi
  (đã test: SQL có `@__ef_filter__p='False'`).
- `EfRepository.GetByIdAsync/FindAsync/GetById` với entity `ICompanyOwnedEntity` dùng query
  thường (`Where(Id == ...)`) thay vì `Find()` để chắc chắn filter được áp dụng khi tra theo Id.
- `IgnoreQueryFilters` chỉ dùng ở `DeleteCompanyDataCommand` (SuperAdmin, có predicate
  `CompanyId == request.CompanyId`) và trong `PermissionGroupService` cho việc resolve
  permission lúc login (query đã giới hạn theo `EmployeeId == userId`).

## 4. Write isolation (SaveChanges guard)

`LaundryDbContext.SaveChanges/SaveChangesAsync` → `EnforceCompanyIsolation`:

- `Added`: nếu có company context → tự gán `CompanyId`; nếu client gửi khác → chặn.
- `Modified`: chặn đổi `CompanyId`; chặn sửa entity của company khác.
- `Deleted`: chặn xóa entity của company khác.
- Không có company context: cho phép system/seeder/SuperAdmin (endpoint admin đã authorize
  riêng); **app user đã xác thực mà thiếu company → từ chối**.

Lưu ý: `ExecuteUpdate/ExecuteDelete`, raw SQL (`ExecuteSqlCommandAsync`, `SqlQuery`) và Dapper
**không** đi qua guard. Hiện chưa có caller nào trong solution; nếu thêm phải tự gắn predicate
tenant + authorization.

## 5. SuperAdmin / cross-tenant

- `JwtService.GenerateAdminToken` phát `is_super_admin = true` để `IWorkContext.IsSuperAdmin`
  đúng (trước đây thiếu claim này).
- SuperAdmin **không** tự động bỏ filter. Luồng cross-tenant duy nhất hiện tại là
  `DeleteCompanyDataCommand` (`DELETE /api/admin/companies/{id}/data`), đã:
  - cho phép SuperAdmin (sửa lỗi audit M1: guard cũ chặn cả SuperAdmin);
  - dùng `IgnoreQueryFilters()` + predicate tường minh theo target company.

## 6. Migration / backfill

`Infrastucture/Migrations/20261202090000_BackfillCompanyId.cs` (data-only, idempotent) backfill
`CompanyId` cho `OrderItems` và `PaymentOrder` từ parent, tránh dữ liệu cũ bị filter ẩn.

## 7. Tests

`tests/KLaundryApp.Tests/CompanyIsolationTests.cs` (xUnit, không cần DB):

- Entity tenant-owned có query filter; auth/global entity không có.
- Model cache không làm filter dùng company cũ (2 context khác company → SQL khác đúng tenant).
- Không có company → SQL fail-closed.
- Filter của child entity (navigation) dịch được cho query trực tiếp và Include.
- Write guard chặn add/modify/delete chéo company; chặn app user thiếu company.

Chạy: `dotnet test tests/KLaundryApp.Tests/KLaundryApp.Tests.csproj`

## 8. Còn lại (chưa thuộc lần triển khai này)

- Integration test PostgreSQL/Testcontainers cho read/write isolation thực thi (doc §9) — cần
  môi trường có Postgres + Docker trong CI.
- `GetRevenueReportQuery` vẫn là stub (P2.1) — khi implement, handler đã được global filter bảo vệ.
- Nếu thêm bảng tenant mới: implement `ICompanyOwnedEntity` (hoặc filter navigation) + index
  `(CompanyId, ...)` + test.
- Cache key / file storage / SignalR: chưa có trong codebase; khi thêm phải bao gồm CompanyId.
