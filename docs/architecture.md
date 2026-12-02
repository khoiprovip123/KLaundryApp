# Kiến trúc KLaundryApp — sau refactor DDD + Clean Architecture + CQRS (2026-12-02)

> Trạng thái: đã áp dụng cho toàn solution. Tham chiếu kế hoạch: `~/.claude/plans/cozy-herding-hippo.md` (đã duyệt). Tenant isolation chi tiết: `docs/KLaundryApp_Tenant_Isolation_Inventory.md`.

## 1. Sơ đồ tầng & dependency direction

```text
LaundryAPI (Controllers, Program)
   ├── Application  (Use Cases: Commands/Queries + Abstractions + DTOs)
   │      └── Domain (Entity, Constants, Interface thuần)
   └── Infrastucture (EF Core, Queries, Rendering, EventBus, MultiTenancy, Services impl)
          ├── Application   (implement interface của Application)
          └── Domain
```

- **Application KHÔNG reference Infrastucture** (được khoá bằng `ArchitectureTests`).
- **Domain KHÔNG reference** EF Core / Kafka / ASP.NET. Ngoại lệ đã chốt: `Microsoft.AspNetCore.Identity` + `Microsoft.Extensions.Identity.Stores` (vì `ApplicationUser : IdentityUser` — quyết định "shared kernel Identity", xem §7).

## 2. Trách nhiệm từng lớp

| Lớp | Chứa | Không được chứa |
|---|---|---|
| **Domain/Entity** | Aggregate + domain method (`Order.AddItem/ChangeStatus/ApplyPayment/RollbackPaymentAllocation/RecalculateAmounts`, `Payment.MarkCancelled`, `Partner.UpdateContactInfo`, `Service.UpdateDetails`, `Company.UpdateInfo/Deactivate`, `ApplicationUser.UpdateProfile`, `PermissionGroup.UpdateDetails`, `PrintTemplate.UpdateDetails`, `OrderItem.UpdateDetails`) | EF, HttpContext, DTO, rendering |
| **Domain/Service (interface)** | `I*Service` thuần (không `IQueryable`) | truy vấn hiển thị, render |
| **Application/<Feature>/Commands** | Handler orchestration: lấy `IWorkContext.CompanyId` → load aggregate → gọi domain method/service → save | EF, tự gán state nội bộ, render |
| **Application/<Feature>/Queries** | Handler mỏng gọi `I*ReadService` | EF, `IQueryable`, mapping phức tạp |
| **Application/*/Abstractions** | `I*ReadService`, `IOrderPrintRenderer`, `IExcelExportService`, `ICompanyDataMaintenanceService`, `IJwtService`, `IRefreshTokenService` | — |
| **Application/Auth** | Handler login/refresh (App + Admin) — use case auth ở Application, controller chỉ bind/trả kết quả | EF, JWT key |
| **Application/IRSequences** | Query/command + read service cho cấu hình mã | EF |
| **Infrastucture/Queries** | Impl read service: `AsNoTracking`, projection DTO, filter `CompanyId` trước count/sum/paging, `CancellationToken` | business rule ghi |
| **Infrastucture/Persistence/Services** | Impl `I*Service` (namespace `Infrastucture.Persistence.Services`; interface ở `Domain.Service`) — chỉ EF/repository access, không orchestration | business use case |
| **Infrastucture/Rendering** | `OrderPrintRenderer` (HTML template), `ExcelExportService` (EPPlus) | business rule |
| **Infrastucture/Services** | `CompanyDataMaintenanceService` (xoá dữ liệu cross-tenant, `IgnoreQueryFilters` + predicate target), `JwtService`, `RefreshTokenService` | — |
| **Infrastucture/EventBus** | Kafka (registry, dispatcher, producer, consumer, handler) | — |
| **LaundryAPI/Controllers** | Bind → Mediator → trả kết quả | dựng Excel/HTML, truy vấn DB |

## 3. Quy ước bắt buộc

1. **Tenant context**: luôn lấy `companyId` từ `IWorkContext.CompanyId` (claim `companyId` của AppScheme token); null → fail-closed (`COMPANY_NOT_FOUND` hoặc DTO rỗng). **Không tin `request.CompanyId`.**
2. **Read**: `AsNoTracking` + projection thẳng DTO + `CancellationToken`; filter company trước `CountAsync`/group/sum; tránh N+1 (projection navigation hoặc subquery).
3. **Write**: invariant nằm ở domain method; handler không gán trực tiếp field/entity collection; orchestration use case ở handler (persistence service chỉ CRUD/repository access); PersistenceOrder/child thêm qua navigation của aggregate đã **tracked** (không `AsNoTracking` — xem cảnh báo trong `EfRepository.SearchQuery`).
4. **Cross-tenant**: chỉ SuperAdmin qua endpoint admin; đọc phải `IgnoreQueryFilters()` + predicate target company tường minh (mẫu: `CompanyDataMaintenanceService`); write qua `is_super_admin` claim + write guard trong `LaundryDbContext.EnforceCompanyIsolation`.
5. **Rendering/Export**: interface ở `Application/Common/Abstractions` (hoặc `Application/<Feature>/Abstractions`), impl ở `Infrastucture/Rendering`.
6. **Không login-breaking**: query permission lúc login (`GetUserPermissionsAsync`, `GetPermissionGroupsByUserIdAsync`) dùng `IgnoreQueryFilters` — an toàn vì scope theo `EmployeeId == userId`. KHÔNG xoá.
7. **`ApplicationUser`/`RefreshToken` không có global query filter** (cần cho login/refresh trước khi có claim) — handler phải tự filter/check `CompanyId`.

## 4. Thêm tính năng mới (checklist)

1. Query mới → thêm method vào `I<Feature>ReadService` + impl `Infrastucture/Queries` (projection, tenant filter, `CancellationToken`); handler chỉ gọi.
2. Command mới → thêm domain method nếu đổi state; handler orchestrate; validate + message giữ pattern `UserFriendlyException(msg, "CODE")`.
3. Đăng ký DI trong `Infrastucture/Dependecies.ConfigureInfraServices` (scoped).
4. Chạy `dotnet test` (có `ArchitectureTests` chặn sai dependency) + build.

## 5. DI map (hiện tại)

- `Infrastucture/Dependecies.ConfigureInfraServices`: repositories, 11 read service (gồm `IIRSequenceReadService`), `IJwtService`, `IRefreshTokenService`, `ICompanyDataMaintenanceService`, `IOrderPrintRenderer`, `IExcelExportService`, 9 service impl (`I*Service`), `IWorkContext`, Kafka (registry/dispatcher/`IEventBus`/`AddHostedService<KafkaConsumerService>`/handler), MediatR scan Infrastructure assembly, Multi-tenancy (`CurrentTenant`, `TenantStore`, 2 DbContext).
- `Application/Dependecies`: MediatR scan Application assembly.
- `LaundryAPI/Program.cs`: `IDbContextProvider`, `IUnitOfWork`, Identity, JWT (AdminScheme/AppScheme), MediatR scan API assembly; gọi `StartupInitializer.InitializeDatabaseAsync` (migration + seed role + bootstrap SuperAdmin, nằm ở `Infrastucture/Data`).

## 6. Kiểm chứng

```bash
MSBUILDDISABLENODEREUSE=1 dotnet build LaundryAPI.sln --no-restore -v q --nologo
MSBUILDDISABLENODEREUSE=1 dotnet test tests/KLaundryApp.Tests/KLaundryApp.Tests.csproj --no-restore -v q
cd laundry-frontend && ./node_modules/.bin/tsc --noEmit && npm run build
```

`ArchitectureTests` chặn: Application↛Infrastucture, Application↛EF/ASP.NET web (ngoại lệ `Microsoft.AspNetCore.Identity` — shared kernel), Domain↛EF/Kafka/AspNetCore.Http, Infrastructure→Application.

## 7. Quyết định & ngoại lệ đã chốt

- **Dùng chung 1 database** (`MultiTenancy:Enabled=false`); cách ly qua `CompanyId`. Tenant per-DB dormant.
- **Identity nằm trong Domain** (shared kernel exception) — `ApplicationUser/ApplicationRole : Identity...`. Nếu muốn purity tuyệt đối phải tách Identity sang Infrastructure + thay navigation bằng Id (rủi ro cao, chưa làm).
- **SuperAdmin**: không tự bỏ filter; chỉ `IgnoreQueryFilters` tại `CompanyDataMaintenanceService` + predicate target; admin token có `is_super_admin`.
- **Doanh thu báo cáo = SUM(Order.TotalPrice)** (gross); tiền thực thu = `SUM(PaymentOrder.AmountAllocated)` (dashboard "RevenueToDay").
- `DashboardStatsDto.OverdueOrders = 0` (chưa có trường ngày hẹn trả trên `Order`).
