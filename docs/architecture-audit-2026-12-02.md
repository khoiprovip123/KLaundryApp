# Architecture Audit – KLaundryApp (2026-12-02)

> Phạm vi: toàn bộ solution `Domain / Application / Infrastucture / LaundryAPI / LHK.Share / tests`.
> Bằng chứng đọc từ implementation thực tế (file:line), không dựa vào tên folder/namespace.
> Audit này là input cho đợt chuẩn hoá đi kèm (xem mục F).

---

## A. Tổng quan kiến trúc

| Tiêu chí | Đánh giá |
|---|---|
| Clean Architecture | **Tốt (85%)**. Dependency direction đúng và được khoá bằng `ArchitectureTests`. Application không có EF/ASP.NET; Domain không có EF/Http/Kafka. |
| DDD | **Trung bình–tốt (70%)**. Entity giữ behavior (`Order.AddItem/ApplyPayment/RollbackPaymentAllocation/RecalculateAmounts`, `Payment.MarkCancelled`, `Partner` value logic). Nhưng `Domain/Service` thực chất chứa **application-service + CRUD base**, không phải domain service thuần. |
| CQRS | **Tốt (80%)** ở read side (10 `I*ReadService` + impl EF `AsNoTracking` + projection + `CancellationToken`), command side handler mỏng. Còn 1 controller bypass CQRS hoàn toàn (`IRSequencesController`). |
| Multi-tenancy | **Tốt (80%)**. Global filter fail-closed + write guard tập trung + backfill. Khoảng trống tiềm ẩn ở background job và 1 controller nhận `CompanyId` từ body. |
| Lỗi Critical | **Không phát hiện** đường rò rỉ chéo tenant đã chứng minh được trên luồng HTTP hiện tại. |

---

## B. Các vấn đề phát hiện

### B1. `Domain.Service` là application service/CRUD base, không phải domain service — **High**

- **File**: `Domain/Service/IBaseService.cs:40`, `IOrderService.cs`, `IPartnerService.cs`, `IPermissionGroupService.cs` (9 interface).
- **Bằng chứng**:
  ```csharp
  // Domain/Service/IBaseService.cs:4
  // SearchQuery giữ lại vì LaundryAPI/Controllers/IRSequencesController đang dùng.
  public IQueryable<T> SearchQuery(...)
  ```
- **Vì sao chưa đúng**: (a) hợp đồng CRUD + `IQueryable` là hình dạng persistence, bị **controller định hình** (comment nói rõ); (b) `IOrderService`, `IServiceService`… là orchestration application; (c) `IQueryable` xuyên tầng phá CQRS.
- **Đề xuất**: bỏ `SearchQuery` khỏi interface; controller dùng MediatR; domain service thật chỉ giữ business rule thuần.

### B2. `IRSequencesController` bypass Application — **High**

- **File**: `LaundryAPI/Controllers/IRSequencesController.cs:15,25,46,54,65`
- **Bằng chứng**: inject `IIRSequenceService`, dùng `SearchQuery()` (tracked), `[FromBody] IRSequence dto` (bind entity), `exist.CompanyId = dto.CompanyId` (client truyền tenant), `using Microsoft.EntityFrameworkCore` trong controller. Comment "AsNoTracking đã áp dụng" **sai** (`SearchQuery` là tracked).
- **Đề xuất**: query/command + read service + DTO; controller chỉ `Mediator.Send`.

### B3. Use case Auth nằm trong Controller — **High**

- **File**: `LaundryAPI/Controllers/App/AuthController.cs:26,34,88-110`, `LaundryAPI/Controllers/Admin/AuthController.cs`
- **Bằng chứng**: controller inject `LaundryDbContext`, tự query `_db.Companies`, logic validate company/subscription/role trong private methods; `Application/Auth/Commands/LoginCommand.cs` chỉ là POCO (không `IRequest`, không handler).
- **Đề xuất**: handler trong Application; `IJwtService`/`IRefreshTokenService` interface ở Application, impl ở Infrastructure; controller chỉ bind + trả kết quả.

### B4. Use case "xoá thanh toán" nằm trong persistence service — **High**

- **File**: `Infrastucture/Persistence/Services/PaymentService.cs:36-100`
- **Bằng chứng**: `DeletePaymentAsync` chứa toàn bộ use case (load, rollback allocation, recompute, xoá); `DeletePaymentCommandHandler` chỉ gọi 1 dòng. `GetPaymentStatus` **trùng** `Order.RecalculatePaymentStatus`.
- **Đề xuất**: orchestration về handler, dùng domain methods.

### B5. Business logic sót trong persistence services — **Medium**

| File | Bằng chứng | Vấn đề |
|---|---|---|
| `OrderService.cs:41-59` | `ComputeAmountForOrderItems` (công thức giá) | Thuộc `OrderItem`; không còn caller (dead) |
| `OrderService.cs:61-76`, `PaymentOrderService.cs:25` | `RollbackPayment` tự tạo PaymentOrder âm | Trùng `Order.RollbackPaymentAllocation` |
| `PartnerService.cs:22-43` | `GetNextPartnerRef`, `GenerateNameDisplayPartner` | Trùng `IIRSequenceService`; không còn caller |
| `PermissionGroupService.cs:167+` | `HasAccess`, `GetUserPermissionsAsync` | Authorization policy trong persistence service |

### B6. Magic string trạng thái thanh toán — **Medium**

- `Domain/Entity/Order.cs:64` → `"paid"/"partially_paid"/"unpaid"`; `CreateOrderCommand.cs:78` → `"Unpaid"`; `DeleteOrderCommand.cs:36` → `"Paid"/"Đã thanh toán"`; `PaymentService.GetPaymentStatus` lặp lại.
- **Đề xuất**: `Domain/Constants/PaymentStatus`, dùng chung (FE không phụ thuộc giá trị unpaid — chỉ so sánh `Paid`/`Đã thanh toán` case-insensitive theo business).

### B7. Bare `Exception` trong Application → trả 500 thay vì 400 — **Medium**

- 16+ chỗ: `RenderOrderPrintQuery.cs:44,60,67`, `DeleteServiceCommand.cs:27`, `CreateEmployeeCommand.cs:44,62`, permission-group/print-template/company/partner handlers…
- `GlobalExceptionFilter` chỉ map `UserFriendlyException`/`BusinessException` → 400.
- **Đề xuất**: thay bằng `UserFriendlyException`.

### B8. `UpdateOrderItemCommand` tin `TotalPrice` client — **Medium**

- `Application/Orders/Commands/UpdateOrderItemCommand.cs:57` — invariant `TotalPrice = UnitPrice × Quantity/Weight` bypass được. (Có thể là chủ đích cho nhân viên sửa giá — cần xác nhận nghiệp vụ; nếu không, tính lại server-side.)

### B9. Background job/Kafka không có tenant context — **Medium (latent)**

- `KafkaConsumerService`/`EventDispatcher` resolve handler trong scope mới, không có company context. Hiện handler chỉ log nên an toàn; khi thêm business handler: ghi dữ liệu company-owned sẽ **không bị guard chặn** (nhánh system) → dữ liệu `CompanyId=null` hoặc tuỳ ý.

### B10. `Program.cs` chứa migration/seed/bootstrap; dead `RoleSeederService` — **Low–Medium**

### B11. Dead abstractions / dead dependencies — **Low**

- `Domain/Specification/*` + `ISpecification` chỉ dùng để bọc `InitialSpecification` trong `BaseService.SearchQuery`.
- `KafkaEventBus` (IEventBus) đăng ký singleton nhưng không có nơi publish.
- `Application.csproj`: 4 `PackageReference Microsoft.IdentityModel.*` không dùng.
- `LaundryAPI.csproj`: `EPPlus`, `System.Drawing.Common` không dùng (Excel đã về Infrastructure).

### B12. DTO caching trong Domain; attribute EF trong entity — **Low**

- `Domain/Caching/*Dto` là một phần contract `IWorkContext` — chấp nhận được; `[DatabaseGenerated]` trong `BaseEntity` có thể chuyển sang EF configuration.

### B13. `WorkContext` implementation trong Domain — **Low**

- Dùng `IServiceProvider` + `ICurrentUser` (LHK.Share). Giữ như shared-kernel là chấp nhận được.

---

## C. Các thành phần đang tổ chức đúng

- **Dependency direction** + guard test (`ArchitectureTests`, 4 test): Application ↛ Infrastructure, Application ↛ EF/ASP.NET, Domain ↛ EF/Kafka/Http, Infrastructure → Application.
- **Read side CQRS**: 10 `Infrastucture/Queries/*ReadService` đều `AsNoTracking` + projection DTO + `CancellationToken`, không `Include`, không N+1.
- **Query handlers mỏng**, không dùng `request.CompanyId` (tenant do global filter).
- **Entity behavior**: `Order` aggregate root với domain methods; handler không gán state nội bộ.
- **Write-side tenant guard** tập trung: add tự gán CompanyId, chặn sửa/xoá chéo company, cấm đổi CompanyId, fail-closed khi app user thiếu company.
- **Read-side tenant guard**: global filter 8 entity + PrintTemplate (global + own) + EmployeePermissionGroup qua parent; fail-closed khi thiếu company.
- **Create flow không truyền CompanyId**; sequence resolve company qua `IWorkContext`.
- **Rendering/Export đúng tầng**: interface Application, impl Infrastructure.
- **Auth/tenant boundary JWT**: AppScheme bắt buộc `tokenType=app` + `companyId` GUID hợp lệ; AdminScheme tách riêng.
- **`IgnoreQueryFilters`** chỉ 2 chỗ hợp lý: SuperAdmin maintenance (có target predicate) + login-safe permission queries (scope `EmployeeId`).
- **Repository interface sạch**: không còn raw SQL/bulk/Table/DbContext surface.
- **Backfill migration** `20261202090000_BackfillCompanyId` (idempotent).
- **Tests**: 26/26 pass (isolation + architecture).

---

## D. Dependency Diagram

**Thực tế (xác minh từ .csproj):**

```
LaundryAPI ──> Application ──> Domain ──> LHK.Share
     │              │              │
     │              └──────────────┴──> LHK.Share (transitive)
     └──> Infrastucture ──> Application, Domain
     └──> LHK.Share
tests ──> Infrastucture (→ Application, Domain)
Domain ──> Microsoft.AspNetCore.Identity(.Stores)   ← shared-kernel exception đã chốt
```

Không có circular dependency, không tham chiếu ngược tầng. Lệch duy nhất (cố ý): Identity + `ApplicationUser`/`ApplicationRole` trong Domain.

---

## E. Multi-Tenancy Audit

### Cơ chế
1. `ICurrentUser.CompanyId` ← claim `companyId` của AppScheme JWT.
2. `WorkContext` (scoped) → `LaundryDbContext.CurrentCompanyId` (đọc mỗi query, không cache model).
3. Global query filter fail-closed (8 entity + PrintTemplate + EmployeePermissionGroup).
4. Write guard quét `ChangeTracker` cho mọi `ICompanyOwnedEntity`.
5. Backfill `CompanyId` cho dữ liệu cũ.

### Nguy cơ
| # | Vị trí | Rủi ro | Severity |
|---|---|---|---|
| E1 | `IRSequencesController.cs:65` | Client tự gửi `CompanyId` (guard chỉ chặn khi khác token) | Medium |
| E2 | Kafka `EventDispatcher` | Không tenant context; ghi company-owned sẽ không bị guard chặn khi handler mới xuất hiện | Medium (latent) |
| E3 | `EnforceCompanyIsolation` nhánh system | Ghi không giới hạn khi không auth — đúng cho seeder, nhưng là bề mặt nguy hiểm nếu thêm path non-HTTP | Medium |
| E4 | Navigation FK | Không ràng buộc DB cùng-CompanyId cho `Order.PartnerId`/`ServiceId`; bảo vệ gián tiếp qua query đã filter | Low |
| E5 | `ApplicationUser`/`RefreshToken`/`Company` | Không filter — **có chủ đích** (login trước khi có claim; Company là registry) | Chấp nhận |
| E6 | Per-tenant DB dormant | `MultiTenancy:Enabled=false`; khi bật cần test lại guard với connection động | Low |

**Kết luận**: luồng HTTP App hiện tại fail-closed, không thấy đường rò rỉ đã chứng minh được. E1–E3 cần xử lý trước khi thêm background handler hoặc endpoint mới.

---

## F. Kế hoạch cải thiện

### 1. Bắt buộc sửa (đợt chuẩn hoá này)
1. `IRSequencesController` → MediatR + read service + DTO; bỏ `dto.CompanyId`.
2. Auth use case → handler trong Application; token services (interface Application / impl Infrastructure); controller không inject `LaundryDbContext`.
3. `PaymentService.DeletePaymentAsync` → orchestration về `DeletePaymentCommandHandler`, dùng domain methods.
4. Kafka background: siết write guard cho nhánh system (chỉ Added với CompanyId tường minh; Modified/Deleted không company → reject) + tài liệu hoá.

### 2. Nên sửa (cùng đợt)
1. Bỏ `IBaseService.SearchQuery` + `Domain/Specification` (sau khi (1.1) xong).
2. `PaymentStatus` constants; hợp nhất literal.
3. `Exception` → `UserFriendlyException` ở 16+ handler.
4. Xoá dead code: `ComputeAmountForOrderItems`, `RollbackPayment` (2 bản), `GetNextPartnerRef`/`GenerateNameDisplayPartner`, `RoleSeederService`, package refs thừa.
5. Migration/seed/bootstrap ra khỏi `Program.cs`.

### 3. Có thể giữ nguyên
1. Identity + `ApplicationUser`/`ApplicationRole` trong Domain (shared-kernel exception đã chốt).
2. `Domain/Caching` DTO + `WorkContext` impl (contract `IWorkContext`).
3. `ApplicationUser`/`RefreshToken`/`Company` không global filter (có kiểm tra thay thế).
4. Multi-tenancy per-DB dormant.
5. Handler dùng trực tiếp `IAsyncRepository` ở command side.
6. DTO shape/route hiện tại (giữ contract FE).

---

## G. Kết quả sau đợt chuẩn hoá (đã áp dụng cùng ngày)

### Đã sửa (F.1 — bắt buộc)
1. **IRSequences**: `Application/IRSequences/{Abstractions,Queries,Commands}` + `IRSequenceDto` + `Infrastucture/Queries/IRSequenceReadService` (AsNoTracking, projection, CancellationToken). Controller chỉ `Mediator.Send`; bỏ bind entity + `dto.CompanyId` + EF using. Response list giữ `{ total, offset, limit, items }`.
2. **Auth**: `LoginCommand`/`RefreshTokenCommand` (App) + `AdminLoginCommand`/`AdminRefreshTokenCommand` là MediatR request với handler trong `Application/Auth/Commands`; `IJwtService`/`IRefreshTokenService` interface ở `Application/Common/Abstractions`, impl ở `Infrastucture/Services`. Controller chỉ bind + trả 400/401/200 như cũ; `LaundryAPI/Services` đã xoá. Identity (`UserManager/SignInManager`) được dùng trong Application — ghi nhận là shared kernel, `ArchitectureTests` cho phép riêng `Microsoft.AspNetCore.Identity` (vẫn cấm EF/Http/Mvc).
3. **DeletePayment**: orchestration chuyển về `DeletePaymentCommandHandler`; thêm domain method `Order.RemovePaymentAllocations(paymentId)`; `PaymentService.DeletePaymentAsync` + `GetPaymentStatus` đã xoá.
4. **Background/Kafka**: siết `LaundryDbContext.EnforceCompanyIsolation` — nhánh system (không auth) chỉ được **Add** dữ liệu company-owned khi `CompanyId` tường minh; **Modified/Deleted** khi không có tenant context → reject. SuperAdmin (maintenance có target predicate) giữ nguyên quyền cross-tenant. Thêm 2 test.

### Đã sửa (F.2 — nên sửa)
5. Bỏ `IBaseService.SearchQuery` (không còn `IQueryable` trong Domain interface); `BaseService.SearchQuery` thành `protected` (chỉ dùng nội bộ persistane); xoá `Domain/Specification/*` + `ISpecification`.
6. `Domain/Constants/PaymentStatus` (paid/partially_paid/unpaid); `Order.RecalculatePaymentStatus`, `CreateOrder`, `DeleteOrder` dùng constant.
7. Toàn bộ `throw new Exception(...)` trong Application → `UserFriendlyException` (0 còn lại) → lỗi nghiệp vụ trả 400 thay vì 500.
8. Xoá dead code: `ComputeAmountForOrder(Items)`, `RollbackPayment` (2 bản), `GetNextPartnerRef`/`GenerateNameDisplayPartner`, `RoleSeederService`, `OrderService.GetByIdAsync` override (trả null thay vì KeyNotFoundException → null-check ở handler hoạt động đúng), `BaseService.GetService`, `WorkContext` không còn phụ thuộc `IServiceProvider`.
9. `Program.cs` chỉ còn composition root; migration/seed/bootstrap → `Infrastucture/Data/StartupInitializer`.
10. Bỏ package refs thừa: Application (4 × `Microsoft.IdentityModel.*`), LaundryAPI (`EPPlus`, `System.Drawing.Common`).

### Kiểm chứng
- Build: **0 error, 0 warning**.
- Tests: **28/28 pass** (26 cũ + 2 test write-guard cho system context; architecture tests cập nhật ngoại lệ Identity).
- Namespace/folder: 0 mismatch (Domain/Application/Infrastructure/LaundryAPI).
- `grep throw new Exception` trong Application: 0.

### Còn lại (không thuộc đợt này)
- **B8** `UpdateOrderItem` tin `TotalPrice` từ client — cần xác nhận nghiệp vụ (nhân viên có được sửa giá không).
- **E2** Background handler thực sự ghi dữ liệu company: cần truyền tenant (CompanyId) trong event payload khi thêm handler mới; guard hiện tại đã fail-closed cho Modified/Deleted và Add thiếu CompanyId.
- **E4** Không có ràng buộc DB “navigation cùng CompanyId” — hiện bảo vệ gián tiếp qua query filter.
- Per-tenant DB (E6) vẫn dormant.
