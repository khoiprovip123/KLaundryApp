# Đánh giá Production Readiness — KLaundryApp

> Ngày audit: 2026-12-01 · Verdict: **CHƯA production-ready** (Feature ~60%, Production-ready ~30%)
> Phạm vi: backend .NET (LaundryAPI + Application/Domain/Infrastucture/LHK.Share), frontend React (laundry-frontend), infra (docker-compose, CI).
>
> **Cập nhật 2026-12-01:** Đã implement xong P0 + P1 + P2 (chi tiết cuối file). Backend build 0 lỗi, frontend `tsc && vite build` pass.

## Kết luận nhanh

Core CRUD (orders / customers / services / export) được implement thật và ổn. Tuy nhiên: auth nửa xong nửa hỏng, tồn tại lỗ hổng security mức critical, frontend build production **không thể login**, 0 test, CI không chạy test.

---

## 🔴 Critical (chặn deploy)

| # | Vấn đề | Vị trí |
|---|---|---|
| C1 | `POST /api/ProcessUpdate/CreateAdmin` `[AllowAnonymous]`, body rỗng → tạo SuperAdmin `admin`/`123123` | `ProcessUpdateController.cs:63-69` |
| C2 | JWT key commit trong git (cả Admin + App). Compose set `Jwt__Key` nhưng code đọc `Jwt:Admin:Key`/`Jwt:App:Key` → config chết, không rotate được | `appsettings.json:27,33`, `Program.cs:99-133`, `docker-compose.yml:38` |
| C3 | `POST /api/database/migrate` public, chặn bằng `AdminKey="change-me-in-production"`, bypass nếu key rỗng, compare không timing-safe | `DatabaseController.cs:33-37` |
| C4 | Login phía App luôn fail — `GetUserCompanyId` stub trả `null` | `App/AuthController.cs:89-94` |
| C5 | Frontend build prod trỏ về `https://localhost:44337` — lệch tên env (`VITE_API_URL` vs `VITE_API_BASE_URL`) | `api/client.ts:5`, `Dockerfile:6-7` |
| C6 | Không route guard nào chạy: `ProtectedRoute` không được import; `useAuth` đọc `s.userInfo` mà store có `user` → `isAuthenticated` luôn false | `hooks/useAuth.ts:8`, `store/auth.ts:20`, `main.tsx:56-60` |
| C7 | Cross-tenant revenue leak — `GetRevenueReportQuery` không có `CompanyId` | `App/ReportsController.cs:22-24` |
| C8 | `TenantMiddleware` hardcode `host = "tiemgiatui"`; `MultiTenancy:Enabled=false` → SaaS multi-tenant đang tắt | `TenantMiddleware.cs:67-68`, `appsettings.json:23` |

## 🟠 High

- H1 — Refresh token là stub cả 3 auth controller; frontend gửi sai shape request → 401 = logout cứng.
- H2 — CORS `AllowAnyOrigin`; không HTTPS/HSTS; password policy 6 ký tự, không lockout, không rate limit → brute-force.
- H3 — `TestKafkaController` anonymous cho publish event Kafka.
- H4 — `if (companyId != null)` filter: principal thiếu claim thấy data mọi companies; không có global query filter.
- H5 — Migration không chạy tự động (`Program.cs:211-216` commented); SQL rời `AddTokenTypeToRefreshTokens.sql` chưa vào migration.
- H6 — `EnableSensitiveDataLogging()` bật cả Production (`Infrastucture/Dependecies.cs:47`).
- H7 — Legacy `/api/auth/login|register` runtime 500 (đọc `Jwt:Key` không tồn tại).
- H8 — Redirect legacy ghi literal `:id` (`routes/common/index.tsx:46-64`).
- H9 — Redis/Postgres expose `0.0.0.0`; Redis không password.

## 🟡 Medium

- M1 — `DELETE /api/admin/companies/{id}/data` chỉ gate `[CheckAccess(Orders_Update)]` (các sibling dùng `[RequireSuperAdmin]`); guard trong handler luôn throw với SuperAdmin → unreachable.
- M2 — Claims `companyId`/`is_super_admin` không revalidate DB trong suốt token life (8h).
- M3 — `tsc` không chạy trong build frontend → lỗi type ship lặng lẽ.
- M4 — Dead code: 2 bộ API client song song (`src/api/app/*`, `src/api/admin/*` unreferenced), `pages/Login.tsx` unrouted, `main.ts`/`counter.ts` scaffold, `WeatherForecastController`.
- M5 — nginx drop security header cho static assets (`add_header` không inherit); `X-XSS-Protection` deprecated.
- M6 — Không healthcheck compose, không `depends_on: condition`, không backup strategy; frontend Dockerfile dùng `npm install --legacy-peer-deps` thay `npm ci`, nginx chạy root.
- M7 — CI chỉ build+push GHCR, không test/scan.
- M8 — Kafka consumer: AutoCommit on, không retry/DLQ; Kafka endpoint plaintext dev.
- M9 — Không FluentValidation; `Limit/Offset` pagination không cap.

## Tính năng thiếu

| Feature | Status |
|---|---|
| Orders CRUD + status + print | ✅ Done |
| Customers (partners) CRUD | ✅ Done |
| Services/pricing CRUD | ✅ Done |
| Excel export | ✅ Done |
| Auth (admin login) | ⚠️ Login chạy, refresh stub, permissions claim `[]` |
| Auth (app login) | ❌ Broken (C4) |
| Employees/roles/permission groups | ⚠️ Controller đủ, JWT permissions claim luôn rỗng |
| Reports (revenue) | ⚠️ Có nhưng leak (C7) |
| Multi-tenancy SaaS | ⚠️ Plumbing có, đang tắt (C8) |
| Payments | ⚠️ Có code, chưa wire vào order |
| Notifications (email/SMS/push) | ❌ Missing |
| Subscriptions/billing | ❌ Missing |
| Realtime (SignalR) | ❌ Missing |
| File upload | ❌ Missing |
| Tests | ❌ 0 test project |

---

## Plan thực hiện

### P0 — Chặn lỗ security (1-2 ngày)
- [x] P0.1 Xóa `ProcessUpdateController`, `DatabaseController`, `TestKafkaController`, `WeatherForecastController` ✅ (cả legacy `AuthController` /api/auth — runtime 500 + open registration)
- [x] P0.2 Xóa secret khỏi git + rotate: JWT keys, DB password, AdminKey → inject qua env (`.env` gitignored + `.env.example`); compose sửa thành `Jwt__Admin__Key`/`Jwt__App__Key` ✅ (fail-fast khi thiếu key ở startup; dev key chỉ còn trong appsettings.Development.json)
- [x] P0.3 CORS whitelist từ `Cors:AllowedOrigins`; rate limiter 10 req/phút/IP cho endpoint auth; password ≥8 + digit; lockout 5 lần/5 phút ✅
- [x] P0.4 Compose: Postgres/Redis không publish port ra host ✅

### P1 — Login end-to-end (2-3 ngày)
- [x] P1.1 Backend: `GetUserCompanyId` dùng `user.CompanyId` + company name từ DB ✅
- [x] P1.2 Backend: refresh token rotate 1-lần (entity `RefreshToken` + migration `AddRefreshTokens` + `RefreshTokenService`); login/refresh trả `{ token, refreshToken }` ✅
- [x] P1.3 Frontend: `api/client.ts` đọc `VITE_API_BASE_URL` (default `/api`); vite dev proxy `/api` → `localhost:5207` ✅
- [x] P1.4 Frontend: `ProtectedRoute` area-guard (`area: 'admin'|'app'`) wire vào cả Admin/App routes ✅
- [x] P1.5 Frontend: `useAuth` đọc đúng store (`user`/`role`/`permissions`); 401 redirect area-aware + refresh-retry ở cả 2 axios stack ✅
- [x] P1.6 Frontend: build = `tsc && vite build`, sửa toàn bộ 23 lỗi type lộ ra (trong đó bug thật: `layouts/AppLayout` đọc `s.userInfo`) ✅
- [x] P1.7 Frontend: `LegacyRedirect` interpolate path params; xóa dead code (`pages/Login.tsx`, `api/auth.ts`, `api/app/*`, `api/admin/*`, `layouts/AppLayout.tsx`, `pages/roles/`, `main.ts`, `counter.ts`, `IndexRedirect.tsx`, `ImageExample.tsx`) ✅

### P2 — Dữ liệu đúng (2 ngày)
- [x] P2.1 `GetRevenueReportQuery.CompanyId` + controller enforce ✅ (handler vẫn là stub — implement handler khi làm module report)
- [x] P2.2 `GetPagePartnerQuery` fail-closed khi thiếu companyId ✅
- [x] P2.3 `db.Database.Migrate()` lúc startup cho cả LaundryDb + TenantDb; thay thế seeder: ensure roles + bootstrap SuperAdmin từ `Seed:SuperAdmin:*` ✅
- [x] P2.4 Xóa hardcode `"tiemgiatui"`, restore subdomain parsing ✅

### P3 — Test + CI (3-5 ngày) — CHƯA LÀM
- [ ] P3.1 Test project: auth, tenant scoping, order commands
- [ ] P3.2 CI: `dotnet test` + frontend `tsc && build` trên PR, image scan
- [ ] P3.3 Serilog + health check có DB ping

### P4 — Ops (2-3 ngày) — MỘT PHẦN
- [x] P4.2 (một phần) Healthcheck + `depends_on: condition` trong compose ✅; backup script ❌
- [x] P4.3 (một phần) `npm ci` trong Dockerfile ✅; non-root nginx ❌
- [x] nginx: security headers khai báo lại trong location static (bỏ `X-XSS-Protection` deprecated) ✅
- [ ] P4.1 TLS ở proxy + HSTS

### P5 — Sau MVP
- [ ] P5.1 Payments wire vào order lifecycle
- [ ] P5.2 Notifications
- [ ] P5.3 Bật multitenancy thật
- [ ] P5.4 Subscriptions/billing

---

## Ghi chú triển khai 2026-12-01

**Đã sửa (backend):**
- Xóa 5 controller chết/nguy hiểm; migration-on-startup + bootstrap SuperAdmin/roles inline sau migrate.
- `RefreshToken` entity + DbSet + hand-written migration `AddRefreshTokens` (CREATE TABLE IF NOT EXISTS — an toàn với DB cũ; `dotnet-ef` local là bản 6, không generate được cho EF9) + cập nhật ModelSnapshot tay.
- `JwtService.GenerateRefreshToken` (RNG 32 bytes); `RefreshTokenService` issue + rotate 1-lần, lifetime 14 ngày.
- Admin/App login: `CheckPasswordSignInAsync(lockoutOnFailure: true)`; trả permissions thật từ `PermissionGroupService` (UserRoot/SuperAdmin → toàn quyền, khớp `HasAccess`).
- CORS whitelist, rate limiter policy `auth` (10/phút/IP), `UseRateLimiter()` trong pipeline.
- `EnableSensitiveDataLogging`/`EnableDetailedErrors` chỉ bật ở Development.
- `TenantMiddleware` trả lại parse subdomain thật.

**Đã sửa (frontend):**
- Env var nhất quán `VITE_API_BASE_URL` (mặc định `/api` cùng origin); bỏ subdomain-magic port 30081 và fallback `localhost:44337` chết.
- Store lưu + gửi `refreshToken` đúng shape `{ refreshToken }`; `refreshSession` thay method cũ.
- Area guard + 401 refresh-retry + redirect đúng login khu vực; guard sai-area điều hướng về dashboard đúng area.
- tsc bật trong build; 23 lỗi type sửa hết (1 bug thật: `layouts/AppLayout` đọc field `userInfo` không tồn tại — file đã xóa vì dead code).

**Secrets:** `.env` (gitignored) đã generate: `POSTGRES_PASSWORD`, `JWT_ADMIN_KEY`, `JWT_APP_KEY`, seed SuperAdmin. Key cũ trong git history coi như đã lộ — compose không dùng nữa; **phải deploy bằng .env mới**.

**Verify:** `dotnet build LaundryAPI.sln` → 0 error; `npm run build` (tsc + vite) → pass.

**Còn lại trước khi ra production (theo thứ tự):** P3 test + CI → backup script + TLS/HSTS + non-root nginx (P4) → implement `GetRevenueReportQuery` handler thật → payments/notifications (P5). Lưu ý cũ: `M1` (gating `DELETE /companies/{id}/data`), `M2` (claims không revalidate DB), `M8` (Kafka consumer) chưa động tới.
