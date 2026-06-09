# Admin/App Routing Refactor Design

**Date:** 2025-06-09
**Author:** Claude (Senior Full-Stack Architect)
**Status:** Draft

---

## Overview

Refactor the routing system to completely separate Admin (Super Admin) and App (Company Admin/Employees) areas, both in frontend and backend, with distinct layouts, authentication flows, and URL structures.

---

## Context

### Current State

- **Frontend:** All routes defined in single `main.tsx` file
- **Backend:** All controllers in single `Controllers/` folder
- **Routing:** No clear separation between admin and company user areas
- **Auth:** Single login flow for all user types

### Problems

1. No clear boundary between admin and app areas
2. Difficult to enforce area-based access control
3. Code organization doesn't reflect business domains
4. Hard to maintain and scale as features grow

---

## Requirements

### Functional Requirements

1. **Separate URL Spaces:**
   - Frontend: `/admin/*` for Super Admin, `/app/*` for Company users
   - Backend: `/api/admin/*` for Super Admin, `/api/app/*` for Company users

2. **Separate Authentication:**
   - `/admin/login` - Super Admin only
   - `/app/login` - Company Admin/Employees only

3. **Separate Layouts:**
   - Admin layout with admin-specific navigation
   - App layout with app-specific navigation
   - Share common UI components

4. **Access Control:**
   - Super Admin cannot access `/app/*` routes
   - Company users cannot access `/admin/*` routes
   - API endpoints enforce same boundaries

### Non-Functional Requirements

1. Maintain existing permissions system
2. Preserve existing JWT authentication
3. No data loss during migration
4. Backward compatibility during transition (redirects)

---

## Architecture

### Frontend Architecture

```
main.tsx (Providers only)
    │
    ├── routes/admin/
    │   ├── AdminLayout.tsx
    │   ├── routes.tsx
    │   └── navConfig.ts
    │
    ├── routes/app/
    │   ├── AppLayout.tsx
    │   ├── routes.tsx
    │   └── navConfig.ts
    │
    └── routes/common/
        └── index.tsx (login pages)
```

### Backend Architecture

```
Controllers/
├── Admin/
│   ├── CompaniesController.cs
│   ├── SystemSettingsController.cs
│   └── AdminReportsController.cs
│
└── App/
    ├── OrdersController.cs
    ├── CustomersController.cs
    ├── ServicesController.cs
    └── EmployeesController.cs
```

---

## Detailed Design

### Frontend Directory Structure

```
laundry-frontend/src/
├── main.tsx                          # Entry point (providers only)
├── routes/                           # Route modules
│   ├── admin/                        # Admin route module
│   │   ├── index.tsx
│   │   ├── AdminLayout.tsx
│   │   ├── routes.tsx
│   │   ├── AdminSidebar.tsx
│   │   ├── AdminHeader.tsx
│   │   └── navConfig.ts
│   ├── app/                          # App route module
│   │   ├── index.tsx
│   │   ├── AppLayout.tsx
│   │   ├── routes.tsx
│   │   ├── AppSidebar.tsx
│   │   ├── AppHeader.tsx
│   │   └── navConfig.ts
│   └── common/                       # Shared route utilities
│       └── index.tsx
├── pages/                            # Reorganized pages
│   ├── admin/
│   │   ├── Login.tsx
│   │   ├── Dashboard.tsx
│   │   ├── companies/
│   │   │   ├── List.tsx
│   │   │   ├── Create.tsx
│   │   │   └── Edit.tsx
│   │   └── Unauthorized.tsx
│   └── app/
│       ├── Login.tsx
│       ├── dashboard/
│       │   └── Dashboard.tsx
│       ├── orders/
│       ├── customers/
│       ├── services/
│       ├── employees/
│       ├── permissionGroups/
│       └── Unauthorized.tsx
├── components/
│   ├── common/                       # Shared components
│   │   ├── Button/
│   │   ├── Input/
│   │   ├── Modal/
│   │   ├── ProtectedRoute.tsx       # Enhanced with area prop
│   │   └── ...
│   ├── admin/                        # Admin-specific components
│   └── app/                          # App-specific components
├── layouts/                           # REMOVE after migration
├── api/                              # API layer
│   ├── admin.ts                      # Admin API base
│   └── app.ts                        # App API base
└── store/
    └── auth.ts                       # Enhanced with area detection
```

### Backend Directory Structure

```
LaundryAPI/Controllers/
├── Admin/
│   ├── CompaniesController.cs
│   ├── SystemSettingsController.cs
│   ├── AdminReportsController.cs
│   └── TenantsController.cs
├── App/
│   ├── OrdersController.cs
│   ├── CustomersController.cs
│   ├── ServicesController.cs
│   ├── EmployeesController.cs
│   ├── DashboardController.cs
│   ├── PermissionGroupsController.cs
│   ├── RolesController.cs
│   └── ReportsController.cs
├── AuthController.cs                 # Shared (login for both)
└── BaseApiController.cs              # Shared base
```

### Route Mapping

| Area | Current Path | New Path | Controller/Page |
|------|-------------|----------|----------------|
| **Admin Login** | `/login` | `/admin/login` | `pages/admin/Login.tsx` |
| **Admin Dashboard** | `/dashboard` | `/admin/dashboard` | `pages/admin/Dashboard.tsx` |
| **Companies List** | `/companies` | `/admin/companies` | `pages/admin/companies/List.tsx` |
| **Companies Create** | `/companies/new` | `/admin/companies/new` | `pages/admin/companies/Create.tsx` |
| **Companies Edit** | `/companies/:id/edit` | `/admin/companies/:id/edit` | `pages/admin/companies/Edit.tsx` |
| **App Login** | `/login` | `/app/login` | `pages/app/Login.tsx` |
| **App Dashboard** | `/dashboard` | `/app/dashboard` | `pages/app/dashboard/Dashboard.tsx` |
| **Orders List** | `/orders` | `/app/orders` | `pages/app/orders/List.tsx` |
| **Orders Create** | `/orders/new` | `/app/orders/new` | `pages/app/orders/Create.tsx` |
| **Orders Detail** | `/orders/:id` | `/app/orders/:id` | `pages/app/orders/Detail.tsx` |
| **Customers List** | `/customers` | `/app/customers` | `pages/app/customers/List.tsx` |
| **Customers Create** | `/customers/new` | `/app/customers/new` | `pages/app/customers/Create.tsx` |
| **Customers Detail** | `/customers/:id` | `/app/customers/:id` | `pages/app/customers/Detail.tsx` |
| **Customers Edit** | `/customers/:id/edit` | `/app/customers/:id/edit` | `pages/app/customers/Edit.tsx` |
| **Services List** | `/services` | `/app/services` | `pages/app/services/List.tsx` |
| **Services Create** | `/services/new` | `/app/services/new` | `pages/app/services/Create.tsx` |
| **Services Edit** | `/services/:id/edit` | `/app/services/:id/edit` | `pages/app/services/Edit.tsx` |
| **Employees List** | `/employees` | `/app/employees` | `pages/app/employees/List.tsx` |
| **Employees Create** | `/employees/new` | `/app/employees/new` | `pages/app/employees/Create.tsx` |
| **Employees Edit** | `/employees/:id/edit` | `/app/employees/:id/edit` | `pages/app/employees/Edit.tsx` |
| **Permission Groups** | `/permission-groups/*` | `/app/permission-groups/*` | `pages/app/permissionGroups/*` |
| **Reports** | `/reports` | `/app/reports` | `pages/app/reports/Reports.tsx` |

---

## Authentication & Authorization

### Login Flow

```
User visits /admin/login
         │
         ▼
┌─────────────────┐
│ AdminLoginPage   │
│ - Email/Password │
│ - Login Action   │
└────────┬────────┘
         │
         ▼
┌─────────────────┐
│ POST /api/auth/ │
│ login           │
│ (role check)    │
└────────┬────────┘
         │
    ┌────┴────┐
    │         │
    ▼         ▼
┌────────┐ ┌────────┐
│ Success │ │ Failure│
└───┬────┘ └────┬───┘
    │          │
    ▼          ▼
Store JWT   Show Error
in authStore
    │
    ▼
Check isSuperAdmin
    │
    ├─ true → Redirect to /admin/dashboard
    └─ false → Redirect to /app/dashboard
```

### Login Page Rules

| Login Page | Allowed Roles | Success Redirect | Error on Wrong Role |
|------------|---------------|------------------|---------------------|
| `/admin/login` | SuperAdmin only | `/admin/dashboard` | Show error |
| `/app/login` | CompanyAdmin, Employee | `/app/dashboard` | Show error |

### Enhanced Auth Store

```typescript
interface AuthState {
  // Existing
  token: string | null;
  userId: string | null;
  userName: string | null;
  email: string | null;
  companyId: string | null;
  isSuperAdmin: boolean;
  permissions: Permission[];
  
  // NEW
  userArea: 'admin' | 'app' | null;
  currentArea: 'admin' | 'app';
  
  // NEW Methods
  isAdmin(): boolean;
  isAppUser(): boolean;
  canAccessAdmin(): boolean;
  canAccessApp(): boolean;
  switchArea(area: 'admin' | 'app'): void;
}
```

### Enhanced ProtectedRoute

```typescript
type ProtectedRouteProps = {
  children: React.ReactNode;
  area: 'admin' | 'app' | 'both';  // NEW: Which area this route belongs to
  requireSuperAdmin?: boolean;
  requirePermission?: Permission;
  requireAnyPermission?: Permission[];
  requireRole?: Role;
  requireAnyRole?: Role[];
  requireCompany?: boolean;
};
```

---

## API Layer

### Admin API

**api/admin.ts**
```typescript
import axios from 'axios';

const adminApi = axios.create({
  baseURL: import.meta.env.VITE_API_URL + '/api/admin'
});

adminApi.interceptors.request.use((config) => {
  const token = useAuthStore.getState().token;
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

export const companiesApi = {
  getList: (params) => adminApi.get('/companies', { params }),
  getById: (id) => adminApi.get(`/companies/${id}`),
  create: (data) => adminApi.post('/companies', data),
  update: (id, data) => adminApi.put(`/companies/${id}`, data),
  delete: (id) => adminApi.delete(`/companies/${id}`),
};
```

### App API

**api/app.ts**
```typescript
import axios from 'axios';

const appApi = axios.create({
  baseURL: import.meta.env.VITE_API_URL + '/api/app'
});

appApi.interceptors.request.use((config) => {
  const token = useAuthStore.getState().token;
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

export const ordersApi = {
  getList: (params) => appApi.get('/orders', { params }),
  getById: (id) => appApi.get(`/orders/${id}`),
  create: (data) => appApi.post('/orders', data),
  updateStatus: (id, data) => appApi.put(`/orders/${id}/status`, data),
  delete: (id) => appApi.delete(`/orders/${id}`),
};
```

---

## Error Handling

### Area-based Error Handling

```typescript
export const handleApiError = (error: AxiosError, area: 'admin' | 'app') => {
  if (error.response?.status === 401) {
    useAuthStore.getState().logout();
    const loginPath = area === 'admin' ? '/admin/login' : '/app/login';
    window.location.href = loginPath;
    return;
  }
  
  if (error.response?.status === 403) {
    showToast('Bạn không có quyền truy cập', 'error');
    const homePath = area === 'admin' ? '/admin/dashboard' : '/app/dashboard';
    window.location.href = homePath;
    return;
  }
  // ...
};
```

---

## Migration Strategy

### Phase 1: Backend API Refactor (1-2 days)

**Tasks:**
1. Create `Controllers/Admin/` and `Controllers/App/` folders
2. Move controllers to appropriate folders
3. Update Route attributes (`[Route("api/admin/[controller]")]`)
4. Update namespaces (`LaundryAPI.Controllers.Admin`, `LaundryAPI.Controllers.App`)
5. Test with Postman/Swagger
6. **Verification:** All API endpoints respond correctly with new paths

**Acceptance Criteria:**
- All admin endpoints accessible at `/api/admin/*`
- All app endpoints accessible at `/api/app/*`
- Swagger documents show correct routes
- No frontend changes yet

### Phase 2: Frontend Route Structure (2-3 days)

**Tasks:**
1. Create `routes/admin/` and `routes/app/` folders
2. Create `AdminLayout.tsx` and `AppLayout.tsx`
3. Create `routes.tsx` files with route definitions
4. Create `navConfig.ts` files
5. Update `main.tsx` to use new route modules
6. Test routing flow

**Acceptance Criteria:**
- `/admin/*` routes render with AdminLayout
- `/app/*` routes render with AppLayout
- Navigation works between routes

### Phase 3: Page Migration (3-4 days)

**Tasks:**
1. Move pages to `pages/admin/` and `pages/app/`
2. Create separate login pages
3. Update all imports in route files
4. Update ProtectedRoute with `area` prop
5. Test all page navigation

**Acceptance Criteria:**
- All pages accessible at new paths
- Login pages work correctly
- ProtectedRoute enforces area boundaries

### Phase 4: API Layer Update (1-2 days)

**Tasks:**
1. Create `api/admin.ts` and `api/app.ts`
2. Move API calls to appropriate files
3. Update component imports
4. Test all API calls

**Acceptance Criteria:**
- All API calls use correct base URLs
- No 404 errors from API calls

### Phase 5: Testing & Polish (2-3 days)

**Tasks:**
1. End-to-end testing: Admin flow
2. End-to-end testing: App flow
3. Cross-area testing
4. Permission testing
5. Add legacy redirects
6. Bug fixes

**Acceptance Criteria:**
- All test cases pass
- No cross-area leakage
- Legacy paths redirect correctly

**Total Estimated Time: 9-14 days**

---

## Breaking Changes & Compatibility

### Breaking Changes

| Change | Impact |
|--------|--------|
| `/api/companies` → `/api/admin/companies` | Frontend API calls |
| `/api/orders` → `/api/app/orders` | Frontend API calls |
| `/login` → `/admin/login` or `/app/login` | User bookmarks/deep links |
| Route paths change | Deep links/bookmarks |

### Mitigation: Legacy Redirects

```typescript
// main.tsx - Temporary during migration
const LegacyRedirects = () => (
  <>
    <Route path="/login" element={<LoginAreaRedirect />} />
    <Route path="/companies" element={<Navigate to="/admin/companies" replace />} />
    <Route path="/orders" element={<Navigate to="/app/orders" replace />} />
    <Route path="/customers" element={<Navigate to="/app/customers" replace />} />
    {/* ... other legacy redirects */}
  </>
);

// Remove after migration period (3-6 months)
```

**LoginAreaRedirect Component:**
```typescript
const LoginAreaRedirect = () => {
  const { isSuperAdmin } = useAuth();
  const target = isSuperAdmin() ? '/admin/login' : '/app/login';
  return <Navigate to={target} replace />;
};
```

---

## Testing Requirements

### Backend Testing

- [ ] All admin endpoints return 401 for unauthenticated requests
- [ ] All admin endpoints return 403 for non-super-admin users
- [ ] All app endpoints work for company users
- [ ] SuperAdmin CANNOT access `/api/app/*` endpoints
- [ ] Company users CANNOT access `/api/admin/*` endpoints
- [ ] Existing permissions still work correctly

### Frontend Testing

- [ ] `/admin/login` accepts only SuperAdmin credentials
- [ ] `/app/login` accepts only Company user credentials
- [ ] Wrong login page shows appropriate error
- [ ] SuperAdmin redirected to `/admin/dashboard` after login
- [ ] Company user redirected to `/app/dashboard` after login
- [ ] Direct URL access checks authentication
- [ ] Sidebar navigation works correctly in both areas
- [ ] Logout redirects to correct login page

### Cross-Area Testing

- [ ] SuperAdmin cannot manually navigate to `/app/*` routes
- [ ] Company user cannot manually navigate to `/admin/*` routes
- [ ] API calls respect area boundaries
- [ ] Session/token shared but access enforced
- [ ] No "area leakage" - users stay in their designated area

### Integration Testing

- [ ] Complete admin user flow: login → navigate → actions → logout
- [ ] Complete app user flow: login → navigate → actions → logout
- [ ] Permission changes take effect immediately
- [ ] Error handling redirects to correct area

---

## Risk Assessment

| Risk | Impact | Mitigation |
|------|--------|------------|
| Data loss during migration | HIGH | Backup before starting; test in staging first |
| Breaking existing users | MEDIUM | Legacy redirects; communication plan |
| Permission system breakage | MEDIUM | Comprehensive testing; gradual rollout |
| Layout inconsistencies | LOW | Share common components; design review |
| API endpoint confusion | MEDIUM | Clear documentation; swagger updates |

---

## Success Criteria

1. **Complete Separation:** Admin and App areas are fully separated with no cross-access
2. **Clean Architecture:** Code organization reflects business domains
3. **No Regressions:** All existing functionality works as before
4. **Clear Boundaries:** URL structure makes area distinctions obvious
5. **Maintainability:** Easier to add features to specific areas
6. **Security:** Access control enforced at both frontend and backend

---

## Open Questions

None at this time.

---

## Appendix

### File Changes Summary

**Files to CREATE:**
- `routes/admin/index.tsx`
- `routes/admin/AdminLayout.tsx`
- `routes/admin/routes.tsx`
- `routes/admin/navConfig.ts`
- `routes/admin/AdminSidebar.tsx`
- `routes/admin/AdminHeader.tsx`
- `routes/app/index.tsx`
- `routes/app/AppLayout.tsx`
- `routes/app/routes.tsx`
- `routes/app/navConfig.ts`
- `routes/app/AppSidebar.tsx`
- `routes/app/AppHeader.tsx`
- `routes/common/index.tsx`
- `api/admin.ts`
- `api/app.ts`
- `pages/admin/Login.tsx`
- `pages/app/Login.tsx`
- `pages/admin/Dashboard.tsx`
- `pages/admin/companies/*` (moved)
- `pages/app/dashboard/*` (moved)
- `pages/app/orders/*` (moved)
- `pages/app/customers/*` (moved)
- `pages/app/services/*` (moved)
- `pages/app/employees/*` (moved)
- `pages/app/permissionGroups/*` (moved)
- `Controllers/Admin/*`
- `Controllers/App/*`

**Files to MODIFY:**
- `main.tsx` - Use new route modules
- `components/common/ProtectedRoute.tsx` - Add area prop
- `store/auth.ts` - Add area detection methods
- All page imports - Update to use correct paths
- All API call sites - Use correct API base

**Files to DELETE (after migration):**
- `layouts/AppLayout.tsx` (replaced by AdminLayout/AppLayout)
- Legacy redirect routes (after 3-6 months)

---

**End of Design Document**
