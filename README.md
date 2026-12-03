# KLaundryApp — Hệ thống quản lý tiệm giặt ủi

Web app quản lý tiệm giặt: backend ASP.NET Core (`net9.0`) + PostgreSQL, frontend React + Vite.
Hỗ trợ 2 loại người dùng tách biệt bằng 2 JWT scheme:

| Scheme | Người dùng | Endpoint | Yêu cầu |
|---|---|---|---|
| `AdminScheme` | SuperAdmin (quản trị nền tảng) | `/api/admin/*` | role `SuperAdmin` |
| `AppScheme` | Chủ cửa hàng / nhân viên | `/api/app/*` | bắt buộc có claim `companyId` |

Dữ liệu multi-tenant mặc định dùng **chung 1 database** (`MultiTenancy:Enabled=false`), cách ly bằng cột `CompanyId` (EF global query filter + write guard).

## Cấu trúc solution

```
LaundryAPI/      # ASP.NET Core API — composition root, controllers, JWT schemes
Application/     # CQRS (MediatR) — commands/queries/read-service interfaces
Domain/          # Entities, domain services, constants
Infrastucture/   # EF Core (PostgreSQL), repositories, migrations, JWT, Kafka
LHK.Share/       # CurrentUser, exceptions, tiện ích dùng chung
laundry-frontend/# React + Vite + Chakra UI
tests/           # xUnit (tenant isolation, architecture tests)
docs/            # Tài liệu thiết kế/audit
```

## Yêu cầu môi trường

- **.NET SDK 9+** (project target `net9.0`; SDK 10 cũng build được)
- **PostgreSQL 14+** (khuyến nghị chạy Docker)
- **Node.js 18+** (frontend)
- **Docker + Docker Compose** (tùy chọn, chạy full stack)

---

## 1. Chạy môi trường dev

### 1.1. PostgreSQL

`appsettings.Development.json` mặc định: `localhost:5432`, user `postgres`, password `123123`.

```bash
docker run -d --name laundry-postgres \
  -e POSTGRES_PASSWORD=123123 \
  -e POSTGRES_DB=LaundryDB \
  -p 5432:5432 \
  postgres:alpine
```

Chỉ cần chạy server — khi API khởi động, EF Core tự tạo database (nếu role có quyền `CREATEDB`) và chạy migration cho cả `LaundryDB` lẫn `LaundrySharedDB`. Nếu role không có quyền tạo DB, tạo tay:

```bash
docker exec laundry-postgres psql -U postgres -c 'CREATE DATABASE "LaundrySharedDB";'
```

### 1.2. Backend

```bash
dotnet run --project LaundryAPI
```

- API: <http://localhost:5207>
- Swagger UI (chỉ Development): <http://localhost:5207/swagger>
- Health check: <http://localhost:5207/health>

Khi startup, `StartupInitializer` tự: migrate DB → seed roles → tạo SuperAdmin từ cấu hình `Seed:SuperAdmin` (bỏ qua nếu chưa cấu hình hoặc user đã tồn tại).

### 1.3. Frontend

```bash
cd laundry-frontend
npm install
npm run dev
```

Mở <http://localhost:5173>. Vite proxy `/api` → `http://localhost:5207` (xem `vite.config.ts`), không cần cấu hình CORS.

### 1.4. Test

```bash
dotnet test
```

Integration test trên PostgreSQL thật (gated — không set env thì no-op):

```bash
docker run -d --name klaundry-it-pg -p 55432:5432 -e POSTGRES_PASSWORD=test postgres:alpine
LAUNDRY_IT_CONNECTION="Host=localhost;Port=55432;Database=postgres;Username=postgres;Password=test" \
  dotnet test --filter FullyQualifiedName~TenantIsolationDbTests
```

### 1.5. Tạo migration mới (sau khi đổi model)

```bash
dotnet ef migrations add <TenantName> --project Infrastucture --startup-project LaundryAPI
```

Design-time factory đọc connection string từ env `ConnectionStrings__DefaultConnection` (không chứa credential trong code).

---

## 2. Chạy full stack bằng Docker Compose

```bash
cp .env.example .env
# Sinh key/password:
#   openssl rand -base64 48   → JWT_ADMIN_KEY, JWT_APP_KEY
#   openssl rand -base64 24   → POSTGRES_PASSWORD, SEED_SUPERADMIN_PASSWORD
# Điền vào .env rồi:
docker compose up -d
```

- Frontend: <http://localhost> (nginx, proxy `/api` → API)
- API nội bộ: `laundry-api:8080`, health: `http://localhost:8080/health`
- Postgres/Redis không publish port ra host (chỉ network nội bộ compose).

Compose mặc định pull image từ GHCR. Muốn build từ source: bỏ comment block `build:` trong `docker-compose.yml`.

---

## 3. Khởi tạo tài khoản Admin (SuperAdmin)

SuperAdmin là tài khoản nền tảng duy nhất quản lý danh sách cửa hàng. Tài khoản được tạo tự động lúc API startup **nếu chưa tồn tại**.

**Development** — đã cấu hình sẵn trong `appsettings.Development.json`:

```
Email:    admin@local
Password: Admin@12345
```

**Production** — set env (xem `.env.example`):

```bash
Seed__SuperAdmin__Email=admin@your-domain.com
Seed__SuperAdmin__Password=<mật-khẩu-mạnh>
```

Quy tắc mật khẩu (Identity): tối thiểu **8 ký tự**, có **chữ số**. Mật khẩu seed chỉ được dùng ở lần tạo đầu tiên — nên đổi mật khẩu sau khi deploy.

**Đăng nhập admin:**

```bash
curl -X POST http://localhost:5207/api/admin/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@local","password":"Admin@12345"}'
```

Response trả `token` + `refreshToken`. Gọi các API admin bằng header:

```
Authorization: Bearer <token>
```

- Token admin có claim `tokenType=admin`, `is_super_admin=true`; chỉ tài khoản có role `SuperAdmin` mới login được qua `/api/admin/auth/login`.
- Refresh token: `POST /api/admin/auth/refresh` với body `{ "refreshToken": "..." }`.
- Endpoint auth giới hạn 10 request/phút/IP (rate limiter).

---

## 4. Quản lý cửa hàng (dành cho Admin)

Mỗi **Company** = một cửa hàng (tenant dữ liệu). Toàn bộ dữ liệu nghiệp vụ (đơn hàng, khách, dịch vụ, thanh toán…) được gắn `CompanyId`; SuperAdmin không thấy dữ liệu nghiệp vụ mà chỉ quản lý vòng đời cửa hàng.

> Tất cả endpoint dưới đây yêu cầu `Authorization: Bearer <token admin>` (scheme `AdminScheme`). Các endpoint CRUD cửa hàng còn yêu cầu `[RequireSuperAdmin]` + permission check; vì admin login chỉ cấp token cho role `SuperAdmin`, token admin hợp lệ mặc định được phép.

### 4.1. Danh sách cửa hàng

```http
GET /api/admin/companies?limit=20&offset=0
```

### 4.2. Chi tiết cửa hàng

```http
GET /api/admin/companies/{id}
```

### 4.3. Tạo cửa hàng mới

```http
POST /api/admin/companies
```

```json
{
  "companyName": "Tiệm Giặt Sạch ABC",
  "ownerName": "Nguyễn Văn A",
  "userName": "owner@abc.vn",
  "password": "Owner@12345",
  "phone": "0901234567",
  "subscriptionStartDate": "2026-12-02T00:00:00Z",
  "periodLockDate": null,
  "active": true,
  "isActive": true
}
```

Việc tạo gồm (trong 1 request):
- Tạo `Company` (cửa hàng).
- Tạo user chủ cửa hàng với `IsUserRoot=true`, gán role `UserRoot` — **`userName` phải là email** vì đây cũng là `Email` dùng để đăng nhập app.
- Tạo `Partner` đại diện cửa hàng + dãy số `IRSequence` mặc định.

Sau khi tạo, chủ cửa hàng đăng nhập qua **app API**:

```bash
curl -X POST http://localhost:5207/api/app/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"owner@abc.vn","password":"Owner@12345"}'
```

Token app nhúng `companyId` — mọi request `/api/app/*` tự động chỉ thấy dữ liệu của cửa hàng đó.

### 4.4. Cập nhật cửa hàng

```http
PUT /api/admin/companies/{id}
```

```json
{
  "id": "<companyId>",
  "companyName": "Tiệm Giặt Sạch ABC",
  "ownerName": "Nguyễn Văn A",
  "phone": "0901234567",
  "subscriptionStartDate": "2026-12-02T00:00:00Z",
  "periodLockDate": "2027-12-02T00:00:00Z",
  "active": true
}
```

`id` trong body phải khớp `{id}` trên URL.

### 4.5. Ngừng hoạt động cửa hàng (soft delete)

```http
DELETE /api/admin/companies/{id}
```

Chỉ set `Active=false` (giữ toàn bộ dữ liệu và tài khoản). Chủ cửa hàng sẽ không đăng nhập được app.

### 4.6. Xoá vĩnh viễn dữ liệu cửa hàng

```http
DELETE /api/admin/companies/{id}/data
```

Xoá cứng toàn bộ dữ liệu nghiệp vụ của cửa hàng (đơn hàng, thanh toán, khách, dịch vụ, template, nhóm quyền…). **Không** xoá bản ghi `Company` và tài khoản user.

> ⚠️ Không thể hoàn tác. Nên dùng 4.5 nếu chỉ muốn tạm ngưng.

### 4.7. Tenant-per-database (tùy chọn, mặc định tắt)

Với `MultiTenancy:Enabled=true`, mỗi cửa hàng có database riêng:

```http
POST /api/admin/tenants
```

```json
{
  "identifier": "abc",
  "name": "Tiệm Giặt ABC",
  "hostname": "abc.your-domain.com",
  "adminEmail": "admin@abc.vn",
  "adminPassword": "Admin@12345"
}
```

API tạo database mới, chạy migration và seed role + company + admin user cho tenant. Khi tắt multi-tenancy (mặc định), endpoint này không cần dùng.

---

## 5. Lưu ý bảo mật khi vận hành

- Không commit `.env`; JWT key phải là base64 ≥ 48 bytes, khác nhau giữa Admin và App.
- Đổi mật khẩu SuperAdmin seed ngay sau lần deploy đầu.
- API production bắt buộc HTTPS (`RequireHttpsMetadata`); chạy sau reverse proxy (nginx đã cấu hình sẵn).
- Mọi thao tác ghi dữ liệu cửa hàng đều bị `TenantIsolationInterceptor` kiểm tra `CompanyId` — cross-tenant chỉ chạy qua tenant scope đã authorize ở tầng Application.
- Chi tiết cơ chế cách ly: `docs/company-data-isolation-report.md`.


Tài khoản đăng nhập (đã test login app API):
- Chủ tiệm: owner@klaundry.local / Owner@12345
- Nhân viên: nhanvien@klaundry.local / Employee@123
- Khách: khachhang@klaundry.local / Customer@123
- Admin panel: admin@local / Admin@12345 (từ appsettings.Development)

dotnet ef database update --context LaundryDbContext