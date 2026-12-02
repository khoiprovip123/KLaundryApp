# Task: Implement Global Query Filters & Tenant Data Isolation --- KLaundryApp

> **Mục tiêu:** Thiết lập cơ chế lọc dữ liệu tenant/company tập trung ở
> tầng EF Core, tránh việc mỗi query phải tự nhớ thêm
> `Where(x => x.CompanyId == companyId)`.
>
> **Phạm vi:** Backend .NET --- LaundryAPI, Application, Domain,
> Infrastructure.
>
> **Nguyên tắc quan trọng:** Global Query Filter là lớp bảo vệ mặc định,
> không thay thế authorization. Mọi thao tác vẫn phải xác thực user,
> quyền và tenant context ở server.

------------------------------------------------------------------------

## 0. Trạng thái triển khai (2026-12-02)

Chi tiết inventory/quyết định: `docs/KLaundryApp_Tenant_Isolation_Inventory.md`.

- **Phase A (Discovery):** ✅ Có inventory + phân loại entity + quyết định
  nguồn CompanyId (xem inventory doc).
- **Phase B (Foundation):** ✅ Dùng lại `IWorkContext.CompanyId` (không tạo
  abstraction trùng); DbContext đọc company theo instance; marker
  `ICompanyOwnedEntity`.
- **Phase C (Global filters):** ✅ Áp filter cho Order/OrderItem/Partner/
  Service/Payment/PaymentOrder/PermissionGroup/IRSequence; PrintTemplate có
  nhánh global; EmployeePermissionGroup qua navigation; fail-closed khi thiếu
  company. Đã unit-test model cache + SQL.
- **Phase D (Write-side & bypass):** ✅ SaveChanges guard; filtered
  `GetById`; DeleteCompanyData (SuperAdmin) dùng `IgnoreQueryFilters` +
  predicate target; admin token có `is_super_admin`; backfill migration.
- **Phase E (Verification & rollout):** ⏳ Unit tests (20) pass; **chưa** có
  integration test PostgreSQL/Testcontainers và cấu hình CI (cần môi trường
  Postgres thật). Audit log cho cross-tenant chưa có hạ tầng.

------------------------------------------------------------------------

## 1. Bối cảnh và vấn đề hiện tại

Audit ngày 2026-12-01 ghi nhận:

-   Một số query chỉ filter CompanyId khi `companyId != null`. Nếu thiếu
    claim/context, query có nguy cơ trả dữ liệu của nhiều company.
-   Chưa có cơ chế Global Query Filter thống nhất.
-   Tenant middleware đã được sửa để parse subdomain, nhưng cần xác minh
    luồng tenant context từ HTTP request đến EF Core.
-   Cần phân biệt quyền truy cập của user thuộc một company với quyền
    SuperAdmin truy cập dữ liệu cross-tenant.
-   Các query/report, export, background job và thao tác cập nhật/xóa
    cũng phải tuân thủ tenant boundary.

### Kết quả mong muốn

1.  Query tenant-scoped mặc định chỉ nhìn thấy dữ liệu của company hiện
    tại.
2.  Thiếu tenant context phải **fail-closed**, không tự động trả dữ liệu
    tất cả company.
3.  Insert/update/delete không thể ghi hoặc tác động dữ liệu thuộc
    company khác.
4.  SuperAdmin cross-tenant access phải là luồng riêng, có authorization
    rõ ràng và audit.
5.  Có integration tests chứng minh tenant A không thể đọc/sửa/xóa dữ
    liệu tenant B.

------------------------------------------------------------------------

## 2. Quyết định thiết kế cần thống nhất trước khi code

### 2.1. Chọn nguồn CompanyId đáng tin cậy

-   [ ] Xác định `ICurrentUser` / abstraction hiện có để lấy user
    identity.
-   [ ] Xác định `ICurrentTenant` hoặc tạo abstraction tương đương nếu
    hệ thống đang có tenant context riêng.
-   [ ] Chốt `CompanyId` được resolve ở middleware/application boundary
    và lưu trong scoped context.
-   [ ] Không lấy CompanyId từ query string, route hoặc request body làm
    tenant security context.
-   [ ] Với request của user thường: CompanyId phải lấy từ identity đã
    xác thực và/hoặc dữ liệu membership đã được server kiểm tra.
-   [ ] Nếu token thiếu CompanyId, user không còn thuộc company, company
    bị khóa hoặc context không hợp lệ: từ chối request.
-   [ ] Không dùng `null` để biểu diễn quyền xem tất cả company.

**Đề xuất:** Dùng một scoped abstraction, ví dụ `ICurrentCompany`, có
implementation `CurrentCompany`, cung cấp:

``` csharp
public interface ICurrentCompany
{
    Guid? Id { get; }
    bool IsResolved { get; }
}
```

Điều chỉnh kiểu ID theo entity thực tế của dự án. Không tạo abstraction
trùng lặp nếu `ICurrentTenant` hiện tại đã đáp ứng đầy đủ.

### 2.2. Quy ước dữ liệu

-   [ ] Liệt kê entity có `CompanyId` trực tiếp.
-   [ ] Liệt kê entity không có `CompanyId` nhưng thuộc company thông
    qua quan hệ cha.
-   [ ] Phân loại entity global/shared: ví dụ danh mục hệ thống, cấu
    hình dùng chung.
-   [ ] Phân loại entity tenant-owned: orders, partners/customers,
    services/pricing, employees, reports source data và các dữ liệu
    nghiệp vụ khác.
-   [ ] Chốt hành vi của SuperAdmin: truy cập cross-tenant chỉ qua
    endpoint/use case được authorize rõ ràng; không tự động bỏ filter
    chỉ vì claim `is_super_admin`.
-   [ ] Chốt quy ước soft-delete nếu entity có `IsDeleted`, `DeletedAt`
    hoặc trạng thái tương đương.

Tạo bảng phân loại trước khi thêm filter:

  -------------------------------------------------------------------------
  Nhóm entity     CompanyId trực tiếp?       Global filter? Ghi chú
  --------------- -------------------- -------------------- ---------------
  Tenant-owned                      Có                   Có Filter theo
                                                            current company

  Child entity                   Không         Có điều kiện Filter qua
                                                            navigation hoặc
                                                            bổ sung
                                                            CompanyId

  Global/shared                  Không                Không Chỉ rõ lý do
                                                            được miễn

  Tenant                            Có                   Có Không được dùng
  configuration                                             chung nhầm giữa
                                                            tenants
  -------------------------------------------------------------------------

------------------------------------------------------------------------

## 3. Khảo sát và lập inventory

-   [ ] Tìm tất cả `DbContext` trong solution: `LaundryDbContext`,
    `TenantDbContext` và context khác nếu có.
-   [ ] Tìm tất cả entity configuration và nơi gọi
    `ApplyConfigurationsFromAssembly`.
-   [ ] Tìm base entity/interface hiện có: `IEntity`, `IAuditedEntity`,
    `IMultiTenant`, `IHasCompanyId` hoặc tương đương.
-   [ ] Tìm các entity có property `CompanyId` và xác định kiểu dữ liệu.
-   [ ] Tìm mọi query có `companyId != null`, `CompanyId ==`,
    `IgnoreQueryFilters`, `FromSql`, `ExecuteSql`, Dapper hoặc raw SQL.
-   [ ] Tìm mọi repository/query handler truy cập trực tiếp DbSet.
-   [ ] Tìm mọi background job, hosted service, consumer và scheduled
    task truy cập dữ liệu.
-   [ ] Tìm luồng SuperAdmin và endpoint quản trị company.
-   [ ] Tìm các thao tác bulk update/delete và export Excel vì có thể
    không đi qua luồng query thông thường.

**Deliverable:** Một inventory entity/query có phân loại tenant scope,
global/shared và ngoại lệ được phê duyệt.

------------------------------------------------------------------------

## 4. Thiết kế cấu trúc dùng chung

### 4.1. Tenant/company context

-   [ ] Định nghĩa một abstraction duy nhất để EF Core đọc company hiện
    tại.
-   [ ] Implementation phải có lifetime `Scoped` (hoặc lifetime phù hợp
    với request/job scope).
-   [ ] Context phải được resolve trước khi DbContext thực hiện query.
-   [ ] Không cache CompanyId thành static field hoặc singleton mutable
    state.
-   [ ] Không đọc trực tiếp `HttpContext` từ DbContext.
-   [ ] Với background job, phải truyền/thiết lập tenant context tường
    minh trước khi resolve DbContext.

Cấu trúc tham khảo (điều chỉnh theo convention hiện có):

``` text
Domain/
  Common/
    ICompanyOwnedEntity.cs

Application/
  Common/
    ICurrentCompany.cs

Infrastructure/
  MultiTenancy/
    CurrentCompany.cs
  Persistence/
    Configurations/
    LaundryDbContext.cs
    TenantDbContext.cs
```

Không bắt buộc phải tạo đúng các file trên nếu solution đã có
abstraction tương đương. Tránh tạo thêm tầng chỉ để đổi tên cùng một
khái niệm.

### 4.2. Marker interface cho entity thuộc company

-   [ ] Tạo hoặc tái sử dụng interface thể hiện entity thuộc company.
-   [ ] Interface chỉ khai báo CompanyId và không chứa logic truy cập
    HTTP.

Ví dụ:

``` csharp
public interface ICompanyOwnedEntity
{
    Guid CompanyId { get; set; }
}
```

Nếu CompanyId trong dự án là `int`, `long` hoặc `string`, dùng đúng kiểu
hiện hữu.

-   [ ] Áp dụng interface cho tất cả entity tenant-owned có CompanyId
    trực tiếp.
-   [ ] Không áp dụng marker này cho entity global/shared.
-   [ ] Với entity con không có CompanyId, quyết định rõ: bổ sung
    CompanyId để đảm bảo isolation đơn giản, hoặc filter qua quan hệ cha
    và test đầy đủ.

### 4.3. Global Query Filter

-   [ ] Cấu hình filter tập trung trong `OnModelCreating` hoặc
    convention/helper được gọi từ `OnModelCreating`.
-   [ ] Filter đọc CompanyId từ scoped context hiện tại; không capture
    một giá trị tĩnh tại thời điểm model được cache.
-   [ ] Khi context chưa được resolve hoặc CompanyId không hợp lệ, query
    tenant-owned phải trả 0 bản ghi hoặc request bị từ chối trước khi
    query chạy.
-   [ ] Không dùng điều kiện kiểu
    `currentCompanyId == null || entity.CompanyId == currentCompanyId`
    cho user thông thường.
-   [ ] Kết hợp soft-delete filter nếu dự án thống nhất dùng global
    soft-delete filter.
-   [ ] Kiểm tra cách kết hợp nhiều filter trên EF Core version đang
    dùng; không ghi đè filter tenant khi cấu hình soft delete.
-   [ ] Kiểm tra model caching của EF Core để bảo đảm nhiều
    request/tenant dùng chung model nhưng filter vẫn đọc đúng scoped
    context.

Ví dụ minh họa, không copy nguyên trạng nếu kiểu ID hoặc EF Core version
khác:

``` csharp
modelBuilder.Entity<Order>()
    .HasQueryFilter(x =>
        _currentCompany.Id != null &&
        x.CompanyId == _currentCompany.Id);
```

Lưu ý: cần kiểm tra cách EF Core parameterize giá trị từ
DbContext/service instance. Không tạo expression chứa CompanyId cố định
lúc model được khởi tạo.

### 4.4. Entity không có CompanyId trực tiếp

-   [ ] Với entity con, xác định navigation bắt buộc đến entity cha có
    CompanyId.
-   [ ] Nếu filter qua navigation, bảo đảm quan hệ required/optional và
    SQL sinh ra không làm mất dữ liệu hợp lệ.
-   [ ] Đánh giá việc thêm CompanyId trực tiếp để query, index và
    authorization đơn giản hơn.
-   [ ] Nếu thêm CompanyId, tạo migration và backfill từ entity cha.
-   [ ] Thêm composite index phù hợp, ví dụ `(CompanyId, CreatedAt)`
    hoặc `(CompanyId, Status)` theo query thực tế.

------------------------------------------------------------------------

## 5. Bảo vệ ghi dữ liệu (write-side isolation)

Global Query Filter chủ yếu bảo vệ query đọc. Không được xem nó là cơ
chế bảo vệ đầy đủ cho insert/update/delete.

-   [ ] Tạo validation tập trung ở `SaveChanges` / `SaveChangesAsync`
    interceptor hoặc domain/application service.
-   [ ] Khi thêm entity tenant-owned, tự gán CompanyId từ current
    context; không tin CompanyId từ client.
-   [ ] Nếu client gửi CompanyId khác current company: từ chối.
-   [ ] Khi sửa entity, kiểm tra CompanyId của entity phải trùng current
    company.
-   [ ] Không cho phép thay đổi CompanyId tùy ý sau khi entity đã được
    tạo.
-   [ ] Với delete, xác thực ownership trước khi xóa/soft-delete.
-   [ ] Kiểm tra cả `Added`, `Modified`, `Deleted` entries.
-   [ ] Có cơ chế xử lý rõ ràng cho migration, seeding và SuperAdmin
    maintenance job; không tạo bypass chung cho mọi request.

**Lưu ý:** EF Core `ExecuteUpdate`, `ExecuteDelete`, raw SQL và Dapper
có thể không đi qua `SaveChanges` interceptor. Phải kiểm tra tenant
predicate/authorization riêng cho các luồng này.

------------------------------------------------------------------------

## 6. SuperAdmin và các luồng cross-tenant

-   [ ] Không tự động bỏ global filter cho mọi request có claim
    SuperAdmin.
-   [ ] Tạo use case/endpoint riêng cho thao tác cross-tenant.
-   [ ] Authorization phải kiểm tra role/permission ở server.
-   [ ] Mọi thao tác cross-tenant phải chỉ rõ target CompanyId.
-   [ ] Ghi audit log: actor, action, target company, resource, thời
    điểm và kết quả.
-   [ ] Chỉ dùng `IgnoreQueryFilters()` tại các vị trí đã review.
-   [ ] Sau khi dùng `IgnoreQueryFilters()`, bắt buộc thêm predicate
    giới hạn target company nếu use case chỉ thao tác một company.
-   [ ] Rà soát `DELETE /api/admin/companies/{id}/data` (audit M1): sửa
    authorization gate và handler; tránh tình trạng guard trong handler
    khiến SuperAdmin hợp lệ cũng không thực hiện được.
-   [ ] Có test chứng minh user thường không thể gọi đường cross-tenant.

------------------------------------------------------------------------

## 7. Tenant context ngoài HTTP request

### Background jobs / hosted services

-   [ ] Mỗi job xử lý dữ liệu tenant phải có CompanyId rõ ràng trong job
    arguments hoặc message envelope.
-   [ ] Thiết lập tenant context trước khi resolve/use DbContext.
-   [ ] Dọn/reset context sau khi job hoàn thành, kể cả khi exception.
-   [ ] Không chạy job tenant-scoped với context null rồi vô tình bỏ
    filter.
-   [ ] Với job chạy toàn hệ thống, duyệt danh sách tenant rõ ràng và
    tạo scope riêng cho từng tenant.

### Kafka consumers / event handlers

-   [ ] Event chứa tenant/company identifier nếu nghiệp vụ yêu cầu.
-   [ ] Consumer validate tenant identifier trước khi xử lý.
-   [ ] Thiết lập tenant context theo event trước khi truy vấn dữ liệu.
-   [ ] Không tin tenant identifier trong message nếu producer không
    được xác thực/ủy quyền.
-   [ ] Kiểm tra retry, duplicate delivery và idempotency không làm ghi
    chéo tenant.

### Seeder / migration / bootstrap

-   [ ] Phân biệt dữ liệu global với dữ liệu thuộc company.
-   [ ] Seeder tạo dữ liệu tenant phải chạy trong tenant scope cụ thể.
-   [ ] Migration không phụ thuộc vào current HTTP tenant.
-   [ ] Bootstrap SuperAdmin không được vô tình tạo dữ liệu nghiệp vụ
    tenant-owned không có CompanyId.

------------------------------------------------------------------------

## 8. Rà soát các đường truy cập có thể bypass filter

-   [ ] `IgnoreQueryFilters()` --- tìm toàn solution, review từng vị
    trí.
-   [ ] `FromSqlRaw`, `FromSqlInterpolated` --- thêm tenant predicate và
    parameter hóa.
-   [ ] Dapper / ADO.NET --- thêm tenant predicate bắt buộc.
-   [ ] `ExecuteUpdate` / `ExecuteDelete` --- xác thực tenant trong
    predicate.
-   [ ] Stored procedures / database views --- xác minh tenant
    isolation.
-   [ ] Excel export --- filter theo current company.
-   [ ] Reports / aggregation --- filter trước khi group/sum.
-   [ ] Search, pagination, count --- filter tenant trước khi tính tổng
    và phân trang.
-   [ ] API nhận resource ID --- kiểm tra resource thuộc current
    company, không chỉ kiểm tra ID tồn tại.
-   [ ] Cache key --- bao gồm CompanyId để tránh trả cache của tenant
    khác.
-   [ ] File/object storage --- phân vùng path/key theo tenant và kiểm
    tra quyền truy cập.
-   [ ] SignalR groups (nếu bổ sung sau này) --- phân nhóm theo tenant
    và authorize khi join.

------------------------------------------------------------------------

## 9. Integration tests bắt buộc

Ưu tiên dùng PostgreSQL thật qua Testcontainers hoặc database test tương
đương production. Không chỉ mock DbContext.

### 9.1. Read isolation

-   [ ] Tạo Company A và Company B.
-   [ ] Tạo Order A thuộc A và Order B thuộc B.
-   [ ] Context A query Orders chỉ thấy Order A.
-   [ ] Context B query Orders chỉ thấy Order B.
-   [ ] Context không có CompanyId không thấy bất kỳ tenant-owned record
    nào hoặc bị từ chối trước query.
-   [ ] Count, pagination, search, export và report đều chỉ tính dữ liệu
    tenant hiện tại.

### 9.2. Write isolation

-   [ ] User A không thể update Order B bằng cách gửi ID của Order B.
-   [ ] User A không thể delete/soft-delete Order B.
-   [ ] User A không thể tạo Order với CompanyId = B.
-   [ ] User A không thể đổi CompanyId của Order A thành B.
-   [ ] Entity con không thể được gắn vào parent thuộc tenant khác.

### 9.3. Authorization / SuperAdmin

-   [ ] User thường không thể bỏ filter.
-   [ ] Company Admin chỉ thao tác trong company của mình.
-   [ ] SuperAdmin chỉ cross-tenant qua use case được authorize.
-   [ ] Cross-tenant action có audit log.
-   [ ] Endpoint delete company data chỉ hoạt động với đúng quyền và
    target company.

### 9.4. Context lifecycle

-   [ ] Hai request song song của tenant A/B không rò CompanyId.
-   [ ] Hai background jobs A/B chạy trong các scope riêng không rò
    context.
-   [ ] Exception trong job không làm context bị giữ lại cho lần xử lý
    tiếp theo.
-   [ ] Kafka event tenant A không xử lý dữ liệu tenant B.

------------------------------------------------------------------------

## 10. CI và quy tắc review

-   [ ] CI chạy toàn bộ integration tests liên quan tenant isolation.
-   [ ] Thêm test regression khi phát hiện query thiếu CompanyId.
-   [ ] Code review checklist: entity mới có thuộc tenant không? Có
    marker/interface chưa?
-   [ ] Code review checklist: query mới có đi qua DbContext filter
    không?
-   [ ] Code review checklist: có raw SQL/Dapper/bulk
    operation/cache/export không?
-   [ ] Code review checklist: có sử dụng `IgnoreQueryFilters()` không?
    Nếu có, lý do và authorization ở đâu?
-   [ ] Có tài liệu danh sách entity global/shared và lý do miễn filter.
-   [ ] Không merge thay đổi tenant-scoped data access nếu thiếu test
    isolation tương ứng.

------------------------------------------------------------------------

## 11. Thứ tự triển khai đề xuất

### Phase A --- Discovery

-   [ ] Inventory DbContext, entity, CompanyId, query và bypass paths.
-   [ ] Chốt nguồn current company và quy tắc SuperAdmin.
-   [ ] Chốt danh sách entity global/shared.
-   [ ] Chốt chiến lược entity con không có CompanyId.

**Điều kiện hoàn tất:** Có danh sách entity và data-access path được
phân loại; không bắt đầu áp dụng filter hàng loạt khi chưa rõ entity nào
global/tenant-owned.

### Phase B --- Foundation

-   [ ] Tạo/tái sử dụng `ICurrentCompany`.
-   [ ] Tạo/tái sử dụng marker interface cho company-owned entity.
-   [ ] Wire dependency injection và middleware/context resolution.
-   [ ] Viết test context A/B/null trước khi migrate toàn bộ entity.

**Điều kiện hoàn tất:** Context đúng theo request scope, không dùng
static state và không rò giữa request song song.

### Phase C --- Global filters

-   [ ] Áp dụng filter cho entity tenant-owned.
-   [ ] Kết hợp soft-delete filter nếu có.
-   [ ] Xử lý entity con.
-   [ ] Kiểm tra SQL sinh ra và index.
-   [ ] Kiểm tra cả LaundryDbContext và TenantDbContext.

**Điều kiện hoàn tất:** Query tenant-scoped mặc định không thể nhìn thấy
dữ liệu company khác.

### Phase D --- Write-side & bypass paths

-   [ ] Validate Added/Modified/Deleted.
-   [ ] Bổ sung tenant predicate cho raw SQL/Dapper/bulk operations.
-   [ ] Rà soát report/export/cache.
-   [ ] Rà soát background jobs và Kafka consumers.
-   [ ] Tách luồng SuperAdmin cross-tenant và audit.

**Điều kiện hoàn tất:** Không có đường ghi hoặc truy cập dữ liệu
cross-tenant ngoài use case được phê duyệt.

### Phase E --- Verification & rollout

-   [ ] Chạy integration tests PostgreSQL.
-   [ ] Chạy toàn bộ backend build/test và frontend build.
-   [ ] Review toàn bộ `IgnoreQueryFilters()` và raw SQL.
-   [ ] Deploy staging với dữ liệu nhiều company.
-   [ ] Chạy test A/B bằng hai tài khoản/company độc lập.
-   [ ] Kiểm tra log và audit khi bị từ chối truy cập.
-   [ ] Có rollback plan trước khi deploy production.

**Điều kiện hoàn tất:** Tất cả test isolation pass; không còn query
tenant-scoped thiếu tenant boundary; staging xác minh được bằng hai
tenant độc lập.

------------------------------------------------------------------------

## 12. Definition of Done

Chỉ đánh dấu task hoàn thành khi tất cả điều kiện sau đạt:

-   [ ] Mọi entity tenant-owned đã được phân loại và có cơ chế filter
    phù hợp.
-   [ ] Missing tenant context không bao giờ dẫn đến truy cập toàn bộ dữ
    liệu.
-   [ ] CompanyId được lấy từ server-side context, không tin request
    payload.
-   [ ] Read, write, delete, export, report, cache và background
    processing đều giữ tenant boundary.
-   [ ] SuperAdmin cross-tenant access có authorization riêng và audit.
-   [ ] Tất cả đường bypass filter đã được rà soát và có lý do rõ ràng.
-   [ ] Integration tests chứng minh tenant A không đọc/sửa/xóa dữ liệu
    tenant B.
-   [ ] Tests chạy trong CI.
-   [ ] Không có regression với dữ liệu global/shared hoặc
    bootstrap/migration.

------------------------------------------------------------------------

## 13. Rủi ro và lưu ý kỹ thuật

1.  **Global Query Filter không phải security boundary duy nhất.** Nó
    không tự bảo vệ mọi raw SQL, Dapper, bulk operation hoặc external
    storage.
2.  **Không dùng `null` đồng nghĩa unrestricted.** Đây là lỗi fail-open
    cần tránh tuyệt đối.
3.  **EF Core model caching:** Không capture CompanyId thành constant
    khi model được build. Filter phải lấy giá trị theo DbContext
    instance/request hiện tại.
4.  **SuperAdmin:** Không nên bỏ filter toàn cục trên mọi query chỉ dựa
    vào role claim.
5.  **Required navigation:** Filter trên entity liên quan có thể tạo
    INNER JOIN và làm biến mất kết quả ở entity cha; cần test SQL và
    quan hệ.
6.  **Background jobs:** Không có HttpContext không có nghĩa là được
    truy cập mọi tenant.
7.  **Migration/backfill:** Nếu bổ sung CompanyId cho entity con, phải
    backfill và xác minh dữ liệu trước khi bật filter.
8.  **Hiệu năng:** Đánh giá index theo CompanyId và query pattern thực
    tế; kiểm tra execution plan sau khi áp dụng.
9.  **Concurrency:** Không lưu current tenant/company trong static hoặc
    singleton mutable state.
10. **Rollout:** Nên bật theo từng nhóm entity sau khi có inventory và
    integration tests, tránh bật filter toàn bộ cùng lúc gây lỗi nghiệp
    vụ khó truy vết.

------------------------------------------------------------------------

## 14. Liên hệ với audit hiện tại

  -----------------------------------------------------------------------
  Audit item                          Hướng xử lý trong task
  ----------------------------------- -----------------------------------
  H4 --- thiếu CompanyId có thể thấy  Fail-closed context + global query
  dữ liệu mọi company                 filters

  P2.2 --- Partner query fail-closed  Giữ regression test, chuyển sang cơ
                                      chế tập trung

  P2.1 --- Revenue query có CompanyId Khi implement handler phải tự động
  nhưng handler còn stub              được tenant filter bảo vệ

  M1 --- DELETE company data          Tách rõ SuperAdmin cross-tenant use
  authorization                       case và audit

  M2 --- Claims không revalidate DB   Kết hợp token invalidation/current
                                      membership validation; không xem
                                      query filter là giải pháp cho stale
                                      claims

  H8 --- Legacy redirect              Không thuộc phạm vi task

  M8 --- Kafka consumer               Bổ sung tenant context propagation
                                      và isolation tests
  -----------------------------------------------------------------------

**Phạm vi không bao gồm:** Implement Payments, Notifications,
Subscriptions/Billing, SignalR hoặc hoàn thiện toàn bộ SaaS onboarding.
Các phần này chỉ cần tuân thủ tenant context khi được triển khai sau.
