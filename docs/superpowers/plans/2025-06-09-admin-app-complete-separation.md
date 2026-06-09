# Admin/App Complete Separation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Complete separation of Admin and App areas with distinct JWT schemes, authentication endpoints, routes, layouts, and tenant isolation enforcement.

**Architecture:** 
- Backend: Dual JWT schemes (AdminScheme/AppScheme) with separate secret keys, issuers, and audiences. Admin controllers use `/api/admin/*`, App controllers use `/api/app/*`. CompanyId enforced at JWT claim level for all App APIs.
- Frontend: Separate route trees (`/admin/*`, `/app/*`), distinct layouts, simplified auth state with `tokenType`, single shared API client organized by modules.

**Tech Stack:** ASP.NET Core 6+, React 18, React Router, Chakra UI, JWT Bearer Authentication, Entity Framework Core

---

## File Structure Mapping

### Backend Files to Create
```
LaundryAPI/
├── Authentication/
│   ├── AdminScheme/
│   │   ├── AdminJwtBearerEvents.cs
│   │   ├── AdminTokenValidator.cs
│   │   └── AdminClaimsPrincipal.cs
│   └── AppScheme/
│       ├── AppJwtBearerEvents.cs
│       ├── AppTokenValidator.cs
│       └── AppClaimsPrincipal.cs
├── Controllers/
│   ├── Admin/
│   │   ├── AuthController.cs
│   │   ├── CompaniesController.cs
│   │   ├── SystemSettingsController.cs
│   │   ├── AdminReportsController.cs
│   │   └── TenantsController.cs
│   └── App/
│       ├── AuthController.cs
│       ├── OrdersController.cs
│       ├── CustomersController.cs
│       ├── ServicesController.cs
│       ├── EmployeesController.cs
│       ├── DashboardController.cs
│       ├── PermissionGroupsController.cs
│       ├── RolesController.cs
│       └── ReportsController.cs
├── Extensions/
│   └── ClaimsPrincipalExtensions.cs
└── Services/
    └── JwtService.cs
```

### Backend Files to Modify
```
LaundryAPI/
├── Program.cs
├── appsettings.json
├── appsettings.Development.json
└── LaundryAPI.csproj (if packages needed)
```

### Frontend Files to Create
```
laundry-frontend/src/
├── routes/
│   ├── admin/
│   │   ├── index.tsx
│   │   ├── AdminLayout.tsx
│   │   ├── AdminSidebar.tsx
│   │   ├── AdminHeader.tsx
│   │   ├── routes.tsx
│   │   └── navConfig.ts
│   ├── app/
│   │   ├── index.tsx
│   │   ├── AppLayout.tsx
│   │   ├── AppSidebar.tsx
│   │   ├── AppHeader.tsx
│   │   ├── routes.tsx
│   │   └── navConfig.ts
│   └── common/
│       └── index.tsx
├── pages/
│   ├── admin/
│   │   ├── Login.tsx
│   │   ├── Dashboard.tsx
│   │   ├── Unauthorized.tsx
│   │   └── companies/
│   │       ├── List.tsx
│   │       ├── Create.tsx
│   │       └── Edit.tsx
│   └── app/
│       ├── Login.tsx
│       ├── Unauthorized.tsx
│       ├── dashboard/
│       │   └── Dashboard.tsx
│       ├── orders/
│       │   ├── List.tsx
│       │   ├── Create.tsx
│       │   └── Detail.tsx
│       ├── customers/
│       │   ├── List.tsx
│       │   ├── Create.tsx
│       │   ├── Detail.tsx
│       │   └── Edit.tsx
│       ├── services/
│       │   ├── List.tsx
│       │   ├── Create.tsx
│       │   └── Edit.tsx
│       ├── employees/
│       │   ├── List.tsx
│ │       ├── Create.tsx
│       │   └── Edit.tsx
│       ├── permissionGroups/
│       │   ├── List.tsx
│       │   ├── Create.tsx
│       │   ├── Edit.tsx
│       │   └── ManageEmployees.tsx
│       └── reports/
│           └── Reports.tsx
├── api/
│   ├── client.ts
│   ├── interceptor.ts
│   ├── error-handler.ts
│   ├── admin/
│   │   ├── auth.ts
│   │   └── companies.ts
│   └── app/
│       ├── auth.ts
│       ├── orders.ts
│       ├── customers.ts
│       ├── services.ts
│       ├── employees.ts
│       └── dashboard.ts
└── components/
    └── common/
        └── ProtectedRoute.tsx (simplified)
```

### Frontend Files to Modify
```
laundry-frontend/src/
├── main.tsx
├── store/
│   └── auth.ts (simplified)
```

### Database Changes
```
Add TokenType column to RefreshTokens table:
ALTER TABLE RefreshTokens ADD TokenType NVARCHAR(10) NOT NULL DEFAULT 'app';
```

---

## Phase 1: Backend Authentication & Routes (2-3 days)

### Task 1: Update appsettings.json with separate JWT configurations

**Files:**
- Modify: `LaundryAPI/appsettings.json`
- Modify: `LaundryAPI/appsettings.Development.json`

- [ ] **Step 1: Add JWT Admin configuration to appsettings.json**

Add to `appsettings.json`:
```json
{
  "Jwt": {
    "Admin": {
      "Key": "YOUR_BASE64_ENCODED_ADMIN_SECRET_KEY_HERE_MINIMUM_32_CHARS",
      "Issuer": "LaundryAdminIssuer",
      "Audience": "LaundryAdminAudience",
      "ExpirationMinutes": 480
    },
    "App": {
      "Key": "YOUR_BASE64_ENCODED_APP_SECRET_KEY_HERE_DIFFERENT_FROM_ADMIN",
      "Issuer": "LaundryAppIssuer",
      "Audience": "LaundryAppAudience",
      "ExpirationMinutes": 480
    }
  }
}
```

- [ ] **Step 2: Generate secure keys for development**

Run in PowerShell:
```powershell
# Generate 32-byte key and convert to Base64
$keyAdmin = New-Object byte[] 32
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($keyAdmin)
[Convert]::ToBase64String($keyAdmin)

$keyApp = New-Object byte[] 32
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($keyApp)
[Convert]::ToBase64String($keyApp)
```

Replace `YOUR_BASE64_ENCODED_*_SECRET_KEY_HERE` with generated keys.

- [ ] **Step 3: Copy to appsettings.Development.json**

Copy the entire Jwt section to `appsettings.Development.json`.

- [ ] **Step 4: Commit**

```bash
git add LaundryAPI/appsettings.json LaundryAPI/appsettings.Development.json
git commit -m "config: add separate JWT configurations for Admin and App schemes"
```

---

### Task 2: Create JwtService with separate token generation

**Files:**
- Create: `LaundryAPI/Services/JwtService.cs`
- Modify: `LaundryAPI/Program.cs` (register service)

- [ ] **Step 1: Create IJwtService interface**

Create `LaundryAPI/Services/IJwtService.cs`:
```csharp
using Domain.Entity;

namespace LaundryAPI.Services;

public interface IJwtService
{
    string GenerateAdminToken(ApplicationUser user, List<string> permissions);
    string GenerateAppToken(ApplicationUser user, string companyId, string companyName, List<string> permissions);
}
```

- [ ] **Step 2: Implement JwtService**

Create `LaundryAPI/Services/JwtService.cs`:
```csharp
using Domain.Entity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace LaundryAPI.Services;

public class JwtService : IJwtService
{
    private readonly IConfiguration _config;

    public JwtService(IConfiguration config)
    {
        _config = config;
    }

    public string GenerateAdminToken(ApplicationUser user, List<string> permissions)
    {
        var jwtSettings = _config.GetSection("Jwt:Admin");
        var key = Convert.FromBase64String(jwtSettings["Key"]);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Name, user.UserName ?? string.Empty),
            new(ClaimTypes.Role, "SuperAdmin"),
            new("tokenType", "admin")
        };

        foreach (var permission in permissions)
        {
            claims.Add(new Claim("permission", permission));
        }

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(double.Parse(jwtSettings["ExpirationMinutes"])),
            Issuer = jwtSettings["Issuer"],
            Audience = jwtSettings["Audience"],
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature)
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    public string GenerateAppToken(ApplicationUser user, string companyId, string companyName, List<string> permissions)
    {
        var jwtSettings = _config.GetSection("Jwt:App");
        var key = Convert.FromBase64String(jwtSettings["Key"]);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Name, user.UserName ?? string.Empty),
            new("companyId", companyId),
            new("companyName", companyName),
            new(ClaimTypes.Role, GetUserRole(user)),
            new("tokenType", "app")
        };

        foreach (var permission in permissions)
        {
            claims.Add(new Claim("permission", permission));
        }

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(double.Parse(jwtSettings["ExpirationMinutes"])),
            Issuer = jwtSettings["Issuer"],
            Audience = jwtSettings["Audience"],
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature)
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    private string GetUserRole(ApplicationUser user)
    {
        // This will be replaced with actual role lookup
        return "CompanyAdmin";
    }
}
```

- [ ] **Step 3: Register service in Program.cs**

Add to `LaundryAPI/Program.cs` before `var app = builder.Build();`:
```csharp
services.AddScoped<LaundryAPI.Services.IJwtService, LaundryAPI.Services.JwtService>();
```

- [ ] **Step 4: Commit**

```bash
git add LaundryAPI/Services/JwtService.cs LaundryAPI/Services/IJwtService.cs LaundryAPI/Program.cs
git commit -m "feat: add JwtService with separate Admin and App token generation"
```

---

### Task 3: Create ClaimsPrincipalExtensions

**Files:**
- Create: `LaundryAPI/Extensions/ClaimsPrincipalExtensions.cs`

- [ ] **Step 1: Create extension methods**

Create `LaundryAPI/Extensions/ClaimsPrincipalExtensions.cs`:
```csharp
using System.Security.Claims;

namespace LaundryAPI.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static string? GetCompanyId(this ClaimsPrincipal principal)
    {
        return principal.FindFirst("companyId")?.Value;
    }

    public static string? GetTokenType(this ClaimsPrincipal principal)
    {
        return principal.FindFirst("tokenType")?.Value;
    }

    public static string? GetUserId(this ClaimsPrincipal principal)
    {
        return principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }

    public static string? GetUserName(this ClaimsPrincipal principal)
    {
        return principal.FindFirst(ClaimTypes.Name)?.Value;
    }

    public static string? GetEmail(this ClaimsPrincipal principal)
    {
        return principal.FindFirst(ClaimTypes.Email)?.Value;
    }

    public static IEnumerable<string> GetPermissions(this ClaimsPrincipal principal)
    {
        return principal.FindAll("permission").Select(c => c.Value);
    }

    public static Guid? GetCompanyIdAsGuid(this ClaimsPrincipal principal)
    {
        var companyId = principal.GetCompanyId();
        if (Guid.TryParse(companyId, out var guid))
        {
            return guid;
        }
        return null;
    }
}
```

- [ ] **Step 2: Commit**

```bash
git add LaundryAPI/Extensions/ClaimsPrincipalExtensions.cs
git commit -m "feat: add ClaimsPrincipalExtensions for JWT claim extraction"
```

---

### Task 4: Create Admin JWT Bearer events

**Files:**
- Create: `LaundryAPI/Authentication/AdminScheme/AdminJwtBearerEvents.cs`

- [ ] **Step 1: Create Admin JWT Bearer events**

Create `LaundryAPI/Authentication/AdminScheme/AdminJwtBearerEvents.cs`:
```csharp
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Net;

namespace LaundryAPI.Authentication.AdminScheme;

public class AdminJwtBearerEvents : JwtBearerEvents
{
    public override Task OnTokenValidated(TokenValidatedContext context)
    {
        // Validate tokenType is "admin"
        var tokenType = context.Principal?.GetTokenType();
        if (tokenType != "admin")
        {
            context.Fail("Invalid token type for Admin scheme");
            return Task.CompletedTask;
        }

        // Validate role is SuperAdmin
        var role = context.Principal?.FindFirst(ClaimTypes.Role)?.Value;
        if (role != "SuperAdmin")
        {
            context.Fail("Access denied: SuperAdmin only");
            return Task.CompletedTask;
        }

        return Task.CompletedTask;
    }

    public override Task OnAuthenticationFailed(AuthenticationFailedContext context)
    {
        context.Response.Headers.Append("Token-Error", context.Exception.Message);
        
        if (context.Exception is SecurityTokenExpiredException expired)
        {
            context.Response.Headers.Append("Token-Expired", expired.Expires.ToUniversalTime().ToString("o"));
        }

        return Task.CompletedTask;
    }

    public override Task OnChallenge(JwtBearerChallengeContext context)
    {
        context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
        context.Response.Headers.Append("WWW-Authenticate", $"Bearer scheme=\"AdminScheme\"");
        return Task.CompletedTask;
    }
}
```

- [ ] **Step 2: Commit**

```bash
git add LaundryAPI/Authentication/AdminScheme/AdminJwtBearerEvents.cs
git commit -m "feat: add Admin JWT Bearer events with tokenType validation"
```

---

### Task 5: Create App JWT Bearer events

**Files:**
- Create: `LaundryAPI/Authentication/AppScheme/AppJwtBearerEvents.cs`

- [ ] **Step 1: Create App JWT Bearer events**

Create `LaundryAPI/Authentication/AppScheme/AppJwtBearerEvents.cs`:
```csharp
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Net;

namespace LaundryAPI.Authentication.AppScheme;

public class AppJwtBearerEvents : JwtBearerEvents
{
    public override Task OnTokenValidated(TokenValidatedContext context)
    {
        // Validate tokenType is "app"
        var tokenType = context.Principal?.GetTokenType();
        if (tokenType != "app")
        {
            context.Fail("Invalid token type for App scheme");
            return Task.CompletedTask;
        }

        // Validate CompanyId exists (MANDATORY for App tokens)
        var companyId = context.Principal?.GetCompanyId();
        if (string.IsNullOrEmpty(companyId))
        {
            context.Fail("Invalid token: missing companyId claim");
            return Task.CompletedTask;
        }

        // Validate CompanyId is a valid GUID
        if (!Guid.TryParse(companyId, out _))
        {
            context.Fail("Invalid token: companyId is not a valid GUID");
            return Task.CompletedTask;
        }

        return Task.CompletedTask;
    }

    public override Task OnAuthenticationFailed(AuthenticationFailedContext context)
    {
        context.Response.Headers.Append("Token-Error", context.Exception.Message);
        
        if (context.Exception is SecurityTokenExpiredException expired)
        {
            context.Response.Headers.Append("Token-Expired", expired.Expires.ToUniversalTime().ToString("o"));
        }

        return Task.CompletedTask;
    }

    public override Task OnChallenge(JwtBearerChallengeContext context)
    {
        context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
        context.Response.Headers.Append("WWW-Authenticate", $"Bearer scheme=\"AppScheme\"");
        return Task.CompletedTask;
    }
}
```

- [ ] **Step 2: Commit**

```bash
git add LaundryAPI/Authentication/AppScheme/AppJwtBearerEvents.cs
git commit -m "feat: add App JWT Bearer events with tokenType and CompanyId validation"
```

---

### Task 6: Configure dual JWT schemes in Program.cs

**Files:**
- Modify: `LaundryAPI/Program.cs`

- [ ] **Step 1: Replace JWT configuration in Program.cs**

Find and replace the existing JWT configuration in `Program.cs` (around line 86-126):

```csharp
// Remove old single JWT configuration
// builder.Services.AddAuthentication(...)
//     .AddJwtBearer(...)

// Replace with dual scheme configuration
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = null; // No default - controllers specify scheme
    options.DefaultChallengeScheme = null;
})
.AddJwtBearer("AdminScheme", options =>
{
    var adminJwtSettings = builder.Configuration.GetSection("Jwt:Admin");
    var key = Convert.FromBase64String(adminJwtSettings["Key"]);
    
    options.RequireHttpsMetadata = environment.IsProduction();
    options.SaveToken = true;
    options.IncludeErrorDetails = !environment.IsProduction();
    
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ClockSkew = TimeSpan.Zero,
        
        ValidIssuer = adminJwtSettings["Issuer"],
        ValidAudience = adminJwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(key)
    };
    
    options.Events = new LaundryAPI.Authentication.AdminScheme.AdminJwtBearerEvents();
})
.AddJwtBearer("AppScheme", options =>
{
    var appJwtSettings = builder.Configuration.GetSection("Jwt:App");
    var key = Convert.FromBase64String(appJwtSettings["Key"]);
    
    options.RequireHttpsMetadata = environment.IsProduction();
    options.SaveToken = true;
    options.IncludeErrorDetails = !environment.IsProduction();
    
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ClockSkew = TimeSpan.Zero,
        
        ValidIssuer = appJwtSettings["Issuer"],
        ValidAudience = appJwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(key)
    };
    
    options.Events = new LaundryAPI.Authentication.AppScheme.AppJwtBearerEvents();
});
```

- [ ] **Step 2: Update Authorization policies**

Replace the authorization configuration (around line 128-131):
```csharp
builder.Services.AddAuthorization(options =>
{
    // Admin policy - requires AdminScheme and SuperAdmin
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireAuthenticatedUser()
              .AddAuthenticationSchemes("AdminScheme")
              .RequireClaim("tokenType", "admin")
              .RequireClaim(ClaimTypes.Role, "SuperAdmin"));
    
    // App policy - requires AppScheme and CompanyId
    options.AddPolicy("AppOnly", policy =>
        policy.RequireAuthenticatedUser()
              .AddAuthenticationSchemes("AppScheme")
              .RequireClaim("tokenType", "app")
              .RequireClaim("companyId"));
});
```

- [ ] **Step 3: Commit**

```bash
git add LaundryAPI/Program.cs
git commit -m "feat: configure dual JWT schemes (AdminScheme and AppScheme)"
```

---

### Task 7: Create Admin AuthController

**Files:**
- Create: `LaundryAPI/Controllers/Admin/AuthController.cs`

- [ ] **Step 1: Create Admin AuthController**

Create `LaundryAPI/Controllers/Admin/AuthController.cs`:
```csharp
using Application.Auth.Commands;
using LaundryAPI.Attributes;
using LaundryAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Domain.Entity;

namespace LaundryAPI.Controllers.Admin;

[Route("api/admin/auth")]
[ApiController]
[AllowAnonymous]
public class AuthController : BaseApiController
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        IJwtService jwtService)
    {
        _userManager = userManager;
        _jwtService = jwtService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> AdminLogin([FromBody] LoginCommand command)
    {
        // 1. Validate credentials
        var user = await _userManager.FindByEmailAsync(command.Email);
        if (user == null)
        {
            return BadRequest(new { message = "Invalid credentials" });
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, command.Password);
        if (!passwordValid)
        {
            return BadRequest(new { message = "Invalid credentials" });
        }

        // 2. Check if user is SuperAdmin
        var isAdmin = await _userManager.IsInRoleAsync(user, "SuperAdmin");
        if (!isAdmin)
        {
            return BadRequest(new { message = "Access denied: SuperAdmin only" });
        }

        // 3. Get user permissions
        var permissions = await GetUserPermissions(user.Id);

        // 4. Generate Admin JWT
        var token = _jwtService.GenerateAdminToken(user, permissions);

        return Ok(new
        {
            token,
            tokenType = "admin",
            user = new
            {
                userId = user.Id,
                userName = user.UserName,
                email = user.Email,
                role = "SuperAdmin",
                permissions
            }
        });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> AdminRefresh([FromBody] RefreshTokenCommand command)
    {
        // Validate refresh token with TokenType = "admin"
        // TODO: Implement refresh token validation
        return BadRequest(new { message = "Refresh token not implemented yet" });
    }

    private async Task<List<string>> GetUserPermissions(Guid userId)
    {
        // TODO: Get permissions from database
        // For now, return empty list
        return new List<string>();
    }
}
```

- [ ] **Step 2: Commit**

```bash
git add LaundryAPI/Controllers/Admin/AuthController.cs
git commit -m "feat: add Admin AuthController with /api/admin/auth/login endpoint"
```

---

### Task 8: Create App AuthController

**Files:**
- Create: `LaundryAPI/Controllers/App/AuthController.cs`

- [ ] **Step 1: Create App AuthController**

Create `LaundryAPI/Controllers/App/AuthController.cs`:
```csharp
using Application.Auth.Commands;
using LaundryAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Domain.Entity;

namespace LaundryAPI.Controllers.App;

[Route("api/app/auth")]
[ApiController]
[AllowAnonymous]
public class AuthController : BaseApiController
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtService _jwtService;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        IJwtService jwtService)
    {
        _userManager = userManager;
        _jwtService = jwtService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> AppLogin([FromBody] LoginCommand command)
    {
        // 1. Validate credentials
        var user = await _userManager.FindByEmailAsync(command.Email);
        if (user == null)
        {
            return BadRequest(new { message = "Invalid credentials" });
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, command.Password);
        if (!passwordValid)
        {
            return BadRequest(new { message = "Invalid credentials" });
        }

        // 2. Get user's CompanyId
        var companyId = await GetUserCompanyId(user.Id);
        if (string.IsNullOrEmpty(companyId))
        {
            return BadRequest(new { message = "Access denied: No company assigned" });
        }

        // 3. Check user is NOT SuperAdmin
        var isSuperAdmin = await _userManager.IsInRoleAsync(user, "SuperAdmin");
        if (isSuperAdmin)
        {
            return BadRequest(new { message = "Access denied: Please use Admin login" });
        }

        // 4. Get company name and permissions
        var companyName = await GetCompanyName(companyId);
        var permissions = await GetUserPermissions(user.Id);

        // 5. Generate App JWT with CompanyId
        var token = _jwtService.GenerateAppToken(user, companyId, companyName, permissions);

        return Ok(new
        {
            token,
            tokenType = "app",
            user = new
            {
                userId = user.Id,
                userName = user.UserName,
                email = user.Email,
                companyId,
                companyName,
                role = await GetUserRole(user.Id),
                permissions
            }
        });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> AppRefresh([FromBody] RefreshTokenCommand command)
    {
        // Validate refresh token with TokenType = "app"
        // TODO: Implement refresh token validation
        return BadRequest(new { message = "Refresh token not implemented yet" });
    }

    private async Task<string?> GetUserCompanyId(Guid userId)
    {
        // TODO: Get CompanyId from database
        // For now, return null
        return null;
    }

    private async Task<string?> GetCompanyName(string companyId)
    {
        // TODO: Get company name from database
        return "Default Company";
    }

    private async Task<string> GetUserRole(Guid userId)
    {
        // TODO: Get user role from database
        return "CompanyAdmin";
    }

    private async Task<List<string>> GetUserPermissions(Guid userId)
    {
        // TODO: Get permissions from database
        return new List<string>();
    }
}
```

- [ ] **Step 2: Commit**

```bash
git add LaundryAPI/Controllers/App/AuthController.cs
git commit -m "feat: add App AuthController with /api/app/auth/login endpoint"
```

---

### Task 9: Move and update CompaniesController to Admin

**Files:**
- Modify: `LaundryAPI/Controllers/CompaniesController.cs` (move to Admin folder)

- [ ] **Step 1: Read existing CompaniesController**

Read `LaundryAPI/Controllers/CompaniesController.cs` to understand current implementation.

- [ ] **Step 2: Move to Admin folder and update namespace**

Move file to `LaundryAPI/Controllers/Admin/CompaniesController.cs` and update:
```csharp
namespace LaundryAPI.Controllers.Admin;

[Route("api/admin/companies")]
[ApiController]
[Authorize(AuthenticationSchemes = "AdminScheme")]
public class CompaniesController : BaseApiController
{
    // Keep existing implementation
    // Just update namespace, Route, and add Authorize attribute
}
```

- [ ] **Step 3: Commit**

```bash
git add LaundryAPI/Controllers/Admin/CompaniesController.cs
git commit -m "refactor: move CompaniesController to Admin folder with AdminScheme"
```

---

### Task 10: Move and update OrdersController to App

**Files:**
- Modify: `LaundryAPI/Controllers/OrdersController.cs` (move to App folder)

- [ ] **Step 1: Read existing OrdersController**

Read `LaundryAPI/Controllers/OrdersController.cs`.

- [ ] **Step 2: Move to App folder and update with CompanyId enforcement**

Move to `LaundryAPI/Controllers/App/OrdersController.cs`:
```csharp
using Application.Orders.Commands;
using Application.Orders.Queries;
using Domain.Constants;
using LaundryAPI.Attributes;
using LaundryAPI.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryAPI.Controllers.App;

[Route("api/app/orders")]
[ApiController]
[Authorize(AuthenticationSchemes = "AppScheme")]
public class OrdersController : BaseApiController
{
    [HttpGet]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> GetOrders([FromQuery] GetOrdersQuery query)
    {
        // CRITICAL: Get CompanyId from JWT
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Enforce CompanyId filter
        query.CompanyId = companyId.Value;

        var res = await Mediator.Send(query);
        return Ok(res);
    }

    [HttpGet("{id}")]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> GetOrderById(Guid id)
    {
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        var res = await Mediator.Send(new GetOrderByIdQuery { Id = id });
        
        // Verify order belongs to user's company
        if (res.CompanyId != companyId.Value)
        {
            return Forbid("Access denied: Order not in your company");
        }

        return Ok(res);
    }

    [Uow]
    [HttpPost]
    [CheckAccess(Actions = Permissions.Orders_Create)]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderCommand command)
    {
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Enforce CompanyId
        command.CompanyId = companyId.Value;

        var orderId = await Mediator.Send(command);
        return Ok(new { id = orderId });
    }

    [Uow]
    [HttpPut("{id}/status")]
    [CheckAccess(Actions = Permissions.Orders_Update)]
    public async Task<IActionResult> UpdateOrderStatus(Guid id, [FromBody] UpdateOrderStatusCommand command)
    {
        if (id != command.OrderId)
            return BadRequest("Id không khớp");

        // Verify order belongs to user's company before updating
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Add CompanyId validation to command
        await Mediator.Send(command);
        return Ok(new { message = "Cập nhật trạng thái đơn hàng thành công." });
    }

    [Uow]
    [HttpDelete("{id}")]
    [CheckAccess(Actions = Permissions.Orders_Delete)]
    public async Task<IActionResult> DeleteOrder(Guid id)
    {
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        // Verify order belongs to user's company before deleting
        var command = new DeleteOrderCommand { Id = id, CompanyId = companyId.Value };
        await Mediator.Send(command);
        return Ok(new { message = "Xóa đơn hàng thành công." });
    }

    [HttpGet("{id}/print")]
    [CheckAccess(Actions = Permissions.Orders_View)]
    public async Task<IActionResult> GetOrderPrint(Guid id, [FromQuery] string printType = "Receive", [FromQuery] Guid? templateId = null)
    {
        var companyId = User.GetCompanyIdAsGuid();
        if (companyId == null)
        {
            return BadRequest("Invalid token: missing companyId");
        }

        if (templateId.HasValue)
        {
            var res = await Mediator.Send(new GetOrderPrintWithTemplateQuery
            {
                OrderId = id,
                PrintType = printType,
                TemplateId = templateId,
                CompanyId = companyId.Value
            });
            return Ok(res);
        }

        var res2 = await Mediator.Send(new GetOrderPrintQuery 
        { 
            OrderId = id, 
            PrintType = printType,
            CompanyId = companyId.Value
        });
        return Ok(res2);
    }
}
```

- [ ] **Step 3: Commit**

```bash
git add LaundryAPI/Controllers/App/OrdersController.cs
git commit -m "refactor: move OrdersController to App with CompanyId enforcement"
```

---

### Task 11: Move remaining controllers to appropriate folders

**Files:**
- Move: Customers, Services, Employees, Dashboard, PermissionGroups, Roles, Reports to App folder
- Move: SystemSettings, AdminReports, Tenants to Admin folder (create if not exists)

For each controller, follow the same pattern:
1. Read the file
2. Move to appropriate folder (Admin or App)
3. Update namespace
4. Add `[Authorize(AuthenticationSchemes = "...")]`
5. Update Route attribute
6. For App controllers, add CompanyId enforcement

- [ ] **Step 1: Move CustomersController to App**

```bash
# Create App folder if not exists
mkdir -p LaundryAPI/Controllers/App

# Move and update CustomersController
# Update to: namespace LaundryAPI.Controllers.App;
# Add: [Authorize(AuthenticationSchemes = "AppScheme")]
# Update: [Route("api/app/customers")]
# Add CompanyId enforcement in all methods
```

- [ ] **Step 2: Move ServicesController to App**

```bash
# Update similarly for ServicesController
```

- [ ] **Step 3: Move EmployeesController to App**

```bash
# Update similarly for EmployeesController
```

- [ ] **Step 4: Move DashboardController to App**

```bash
# Update similarly for DashboardController
```

- [ ] **Step 5: Move PermissionGroupsController to App**

```bash
# Update similarly for PermissionGroupsController
```

- [ ] **Step 6: Move RolesController to App**

```bash
# Update similarly for RolesController
```

- [ ] **Step 7: Move ReportsController to App**

```bash
# Update similarly for ReportsController
```

- [ ] **Step 8: Create Admin SystemSettingsController**

Create `LaundryAPI/Controllers/Admin/SystemSettingsController.cs`:
```csharp
namespace LaundryAPI.Controllers.Admin;

[Route("api/admin/system-settings")]
[ApiController]
[Authorize(AuthenticationSchemes = "AdminScheme")]
public class SystemSettingsController : BaseApiController
{
    // System settings endpoints
}
```

- [ ] **Step 9: Create Admin AdminReportsController**

Create `LaundryAPI/Controllers/Admin/AdminReportsController.cs`:
```csharp
namespace LaundryAPI.Controllers.Admin;

[Route("api/admin/reports")]
[ApiController]
[Authorize(AuthenticationSchemes = "AdminScheme")]
public class AdminReportsController : BaseApiController
{
    // Admin reports endpoints
}
```

- [ ] **Step 10: Add tenant-specific endpoints to Admin CompaniesController**

Add to `LaundryAPI/Controllers/Admin/CompaniesController.cs`:
```csharp
[HttpGet("{companyId}/orders")]
[CheckAccess(Actions = Permissions.Companies_View)]
public async Task<IActionResult> GetCompanyOrders(Guid companyId, [FromQuery] GetOrdersQuery query)
{
    // SuperAdmin can view any company's orders
    query.CompanyId = companyId;
    var result = await Mediator.Send(query);
    return Ok(result);
}

[HttpGet("{companyId}/customers")]
[CheckAccess(Actions = Permissions.Companies_View)]
public async Task<IActionResult> GetCompanyCustomers(Guid companyId)
{
    var result = await Mediator.Send(new GetCustomersQuery { CompanyId = companyId });
    return Ok(result);
}

[HttpGet("{companyId}/services")]
[CheckAccess(Actions = Permissions.Companies_View)]
public async Task<IActionResult> GetCompanyServices(Guid companyId)
{
    var result = await Mediator.Send(new GetServicesQuery { CompanyId = companyId });
    return Ok(result);
}
```

- [ ] **Step 11: Commit all controller moves**

```bash
git add LaundryAPI/Controllers/
git commit -m "refactor: move all controllers to Admin/App folders with scheme separation"
```

---

### Task 12: Add TokenType column to RefreshTokens table

**Files:**
- Database migration or SQL script

- [ ] **Step 1: Create SQL migration script**

Create `LaundryAPI/Database/Migrations/AddTokenTypeToRefreshTokens.sql`:
```sql
-- Add TokenType column to RefreshTokens table
ALTER TABLE RefreshTokens 
ADD TokenType NVARCHAR(10) NOT NULL DEFAULT 'app';

-- Update existing tokens to have correct type
-- Assuming existing tokens are for app users
UPDATE RefreshTokens 
SET TokenType = 'app' 
WHERE TokenType IS NULL OR TokenType = '';

-- Create index on TokenType for faster queries
CREATE INDEX IX_RefreshTokens_TokenType ON RefreshTokens(TokenType);
```

- [ ] **Step 2: Run migration on database**

Execute the SQL script against your database:
```bash
# For SQL Server
sqlcmd -S localhost -d LaundryDB -i Database/Migrations/AddTokenTypeToRefreshTokens.sql

# Or via your preferred database tool
```

- [ ] **Step 3: Verify column added**

Run verification query:
```sql
SELECT TOP 5 * FROM RefreshTokens;
```

Expected: TokenType column should be present with values.

- [ ] **Step 4: Commit**

```bash
git add LaundryAPI/Database/Migrations/AddTokenTypeToRefreshTokens.sql
git commit -m "db: add TokenType column to RefreshTokens table"
```

---

## Phase 2: Frontend API Layer (1-2 days)

### Task 13: Create shared API client

**Files:**
- Create: `laundry-frontend/src/api/client.ts`
- Create: `laundry-frontend/src/api/interceptor.ts`
- Create: `laundry-frontend/src/api/error-handler.ts`

- [ ] **Step 1: Create shared axios client**

Create `laundry-frontend/src/api/client.ts`:
```typescript
import axios, { AxiosError, AxiosInstance } from 'axios';

export const client: AxiosInstance = axios.create({
  baseURL: import.meta.env.VITE_API_URL || 'https://localhost:5001',
  timeout: 30000,
  headers: {
    'Content-Type': 'application/json',
  },
});

export default client;
```

- [ ] **Step 2: Create auth interceptor**

Create `laundry-frontend/src/api/interceptor.ts`:
```typescript
import { client } from './client';
import { useAuthStore } from '../store/auth';

// Request interceptor - Add auth header
client.interceptors.request.use(
  (config) => {
    const token = useAuthStore.getState().token;
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => {
    return Promise.reject(error);
  }
);

// Response interceptor - Handle refresh & errors
client.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const originalRequest = error.config as any;
    
    // Token expired - try refresh
    if (error.response?.status === 401 && !originalRequest._retry) {
      originalRequest._retry = true;
      
      try {
        await useAuthStore.getState().refreshToken();
        const newToken = useAuthStore.getState().token;
        originalRequest.headers.Authorization = `Bearer ${newToken}`;
        return client(originalRequest);
      } catch (refreshError) {
        // Refresh failed - logout
        useAuthStore.getState().logout();
        const tokenType = useAuthStore.getState().tokenType;
        const loginPath = tokenType === 'admin' ? '/admin/login' : '/app/login';
        window.location.href = loginPath;
        return Promise.reject(refreshError);
      }
    }
    
    return Promise.reject(error);
  }
);

export default client;
```

- [ ] **Step 3: Create error handler utilities**

Create `laundry-frontend/src/api/error-handler.ts`:
```typescript
import { AxiosError } from 'axios';
import { useToastStore } from '../store/toast';

export interface ApiError {
  message: string;
  statusCode?: number;
  details?: any;
}

export const handleApiError = (error: AxiosError): ApiError => {
  if (error.response) {
    const data = error.response.data as any;
    return {
      message: data?.message || 'An error occurred',
      statusCode: error.response.status,
      details: data,
    };
  }
  
  if (error.request) {
    return {
      message: 'No response from server',
      statusCode: 0,
    };
  }
  
  return {
    message: error.message || 'Unknown error',
  };
};

export const showErrorToast = (error: AxiosError) => {
  const apiError = handleApiError(error);
  const toast = useToastStore.getState().toast;
  
  if (toast) {
    toast({
      title: 'Error',
      description: apiError.message,
      status: 'error',
      duration: 5000,
      isClosable: true,
    });
  }
};
```

- [ ] **Step 4: Commit**

```bash
git add laundry-frontend/src/api/client.ts laundry-frontend/src/api/interceptor.ts laundry-frontend/src/api/error-handler.ts
git commit -m "feat: add shared API client with auth interceptor and error handling"
```

---

### Task 14: Update auth store to simplified state

**Files:**
- Modify: `laundry-frontend/src/store/auth.ts`

- [ ] **Step 1: Read current auth store**

Read `laundry-frontend/src/store/auth.ts` to understand current structure.

- [ ] **Step 2: Replace with simplified auth store**

Replace content of `laundry-frontend/src/store/auth.ts`:
```typescript
import { create } from 'zustand';
import { persist } from 'zustand/middleware';
import { client } from '../api/client';
import type { Permission } from '../constants/permissions';

interface User {
  userId: string;
  userName: string;
  email: string;
  companyId?: string;
  companyName?: string;
}

interface AuthState {
  // Token info
  token: string | null;
  tokenType: 'admin' | 'app' | null;
  
  // User info
  user: User | null;
  role: string | null;
  permissions: Permission[];
  
  // Actions
  login: (email: string, password: string, area: 'admin' | 'app') => Promise<void>;
  logout: () => void;
  refreshToken: () => Promise<void>;
  isAuthenticated: () => boolean;
  hasPermission: (permission: Permission) => boolean;
  isAdmin: () => boolean;
  isApp: () => boolean;
}

export const useAuthStore = create<AuthState>()(
  persist(
    (set, get) => ({
      token: null,
      tokenType: null,
      user: null,
      role: null,
      permissions: [],

      login: async (email: string, password: string, area: 'admin' | 'app') => {
        try {
          const endpoint = area === 'admin' 
            ? '/api/admin/auth/login'
            : '/api/app/auth/login';
          
          const response = await client.post(endpoint, { email, password });
          
          const { token, tokenType, user } = response.data;
          
          set({
            token,
            tokenType,
            user: {
              userId: user.userId,
              userName: user.userName,
              email: user.email,
              companyId: user.companyId,
              companyName: user.companyName,
            },
            role: user.role,
            permissions: user.permissions || [],
          });
        } catch (error) {
          throw error;
        }
      },

      logout: () => {
        set({
          token: null,
          tokenType: null,
          user: null,
          role: null,
          permissions: [],
        });
      },

      refreshToken: async () => {
        const { token, tokenType } = get();
        if (!token || !tokenType) {
          throw new Error('No token to refresh');
        }
        
        const endpoint = tokenType === 'admin'
          ? '/api/admin/auth/refresh'
          : '/api/app/auth/refresh';
        
        try {
          const response = await client.post(endpoint, { token });
          set({ token: response.data.token });
        } catch (error) {
          throw error;
        }
      },

      isAuthenticated: () => {
        const { token } = get();
        return !!token;
      },

      hasPermission: (permission: Permission) => {
        const { permissions } = get();
        return permissions.includes(permission);
      },

      isAdmin: () => {
        const { tokenType } = get();
        return tokenType === 'admin';
      },

      isApp: () => {
        const { tokenType } = get();
        return tokenType === 'app';
      },
    }),
    {
      name: 'auth-storage',
      partialize: (state) => ({
        token: state.token,
        tokenType: state.tokenType,
        user: state.user,
        role: state.role,
        permissions: state.permissions,
      }),
    }
  )
);
```

- [ ] **Step 3: Commit**

```bash
git add laundry-frontend/src/store/auth.ts
git commit -m "refactor: simplify auth store with tokenType and remove area redundancy"
```

---

### Task 15: Create Admin API modules

**Files:**
- Create: `laundry-frontend/src/api/admin/auth.ts`
- Create: `laundry-frontend/src/api/admin/companies.ts`

- [ ] **Step 1: Create admin auth module**

Create `laundry-frontend/src/api/admin/auth.ts`:
```typescript
import { client } from '../client';

export const adminAuthApi = {
  login: (email: string, password: string) =>
    client.post('/api/admin/auth/login', { email, password }),
  
  refreshToken: (token: string) =>
    client.post('/api/admin/auth/refresh', { token }),
};
```

- [ ] **Step 2: Create admin companies module**

Create `laundry-frontend/src/api/admin/companies.ts`:
```typescript
import { client } from '../client';

export const companiesApi = {
  getList: (params?: any) =>
    client.get('/api/admin/companies', { params }),
  
  getById: (id: string) =>
    client.get(`/api/admin/companies/${id}`),
  
  create: (data: any) =>
    client.post('/api/admin/companies', data),
  
  update: (id: string, data: any) =>
    client.put(`/api/admin/companies/${id}`, data),
  
  delete: (id: string) =>
    client.delete(`/api/admin/companies/${id}`),
  
  // Tenant-specific endpoints
  getCompanyOrders: (companyId: string, params?: any) =>
    client.get(`/api/admin/companies/${companyId}/orders`, { params }),
  
  getCompanyCustomers: (companyId: string) =>
    client.get(`/api/admin/companies/${companyId}/customers`),
  
  getCompanyServices: (companyId: string) =>
    client.get(`/api/admin/companies/${companyId}/services`),
};
```

- [ ] **Step 3: Commit**

```bash
git add laundry-frontend/src/api/admin/
git commit -m "feat: add Admin API modules for auth and companies"
```

---

### Task 16: Create App API modules

**Files:**
- Create: `laundry-frontend/src/api/app/auth.ts`
- Create: `laundry-frontend/src/api/app/orders.ts`
- Create: `laundry-frontend/src/api/app/customers.ts`
- Create: `laundry-frontend/src/api/app/services.ts`
- Create: `laundry-frontend/src/api/app/employees.ts`
- Create: `laundry-frontend/src/api/app/dashboard.ts`

- [ ] **Step 1: Create app auth module**

Create `laundry-frontend/src/api/app/auth.ts`:
```typescript
import { client } from '../client';

export const appAuthApi = {
  login: (email: string, password: string) =>
    client.post('/api/app/auth/login', { email, password }),
  
  refreshToken: (token: string) =>
    client.post('/api/app/auth/refresh', { token }),
};
```

- [ ] **Step 2: Create app orders module**

Create `laundry-frontend/src/api/app/orders.ts`:
```typescript
import { client } from '../client';

export const ordersApi = {
  getList: (params?: any) =>
    client.get('/api/app/orders', { params }),
  
  getById: (id: string) =>
    client.get(`/api/app/orders/${id}`),
  
  create: (data: any) =>
    client.post('/api/app/orders', data),
  
  updateStatus: (id: string, data: any) =>
    client.put(`/api/app/orders/${id}/status`, data),
  
  delete: (id: string) =>
    client.delete(`/api/app/orders/${id}`),
  
  getPrint: (id: string, params?: any) =>
    client.get(`/api/app/orders/${id}/print`, { params }),
};
```

- [ ] **Step 3: Create app customers module**

Create `laundry-frontend/src/api/app/customers.ts`:
```typescript
import { client } from '../client';

export const customersApi = {
  getList: (params?: any) =>
    client.get('/api/app/customers', { params }),
  
  getById: (id: string) =>
    client.get(`/api/app/customers/${id}`),
  
  create: (data: any) =>
    client.post('/api/app/customers', data),
  
  update: (id: string, data: any) =>
    client.put(`/api/app/customers/${id}`, data),
  
  delete: (id: string) =>
    client.delete(`/api/app/customers/${id}`),
};
```

- [ ] **Step 4: Create app services module**

Create `laundry-frontend/src/api/app/services.ts`:
```typescript
import { client } from '../client';

export const servicesApi = {
  getList: (params?: any) =>
    client.get('/api/app/services', { params }),
  
  getById: (id: string) =>
    client.get(`/api/app/services/${id}`),
  
  create: (data: any) =>
    client.post('/api/app/services', data),
  
  update: (id: string, data: any) =>
    client.put(`/api/app/services/${id}`, data),
  
  delete: (id: string) =>
    client.delete(`/api/app/services/${id}`),
};
```

- [ ] **Step 5: Create app employees module**

Create `laundry-frontend/src/api/app/employees.ts`:
```typescript
import { client } from '../client';

export const employeesApi = {
  getList: (params?: any) =>
    client.get('/api/app/employees', { params }),
  
  getById: (id: string) =>
    client.get(`/api/app/employees/${id}`),
  
  create: (data: any) =>
    client.post('/api/app/employees', data),
  
  update: (id: string, data: any) =>
    client.put(`/api/app/employees/${id}`, data),
  
  delete: (id: string) =>
    client.delete(`/api/app/employees/${id}`),
};
```

- [ ] **Step 6: Create app dashboard module**

Create `laundry-frontend/src/api/app/dashboard.ts`:
```typescript
import { client } from '../client';

export const dashboardApi = {
  getStats: () =>
    client.get('/api/app/dashboard/stats'),
  
  getRecentOrders: (params?: any) =>
    client.get('/api/app/dashboard/recent-orders', { params }),
};
```

- [ ] **Step 7: Commit**

```bash
git add laundry-frontend/src/api/app/
git commit -m "feat: add App API modules for auth, orders, customers, services, employees, dashboard"
```

---

## Phase 3: Frontend Routes (2-3 days)

### Task 17: Create Admin route structure

**Files:**
- Create: `laundry-frontend/src/routes/admin/index.tsx`
- Create: `laundry-frontend/src/routes/admin/AdminLayout.tsx`
- Create: `laundry-frontend/src/routes/admin/routes.tsx`
- Create: `laundry-frontend/src/routes/admin/navConfig.ts`

- [ ] **Step 1: Create admin routes entry point**

Create `laundry-frontend/src/routes/admin/index.tsx`:
```typescript
import { Routes } from 'react-router-dom';
import { AdminLayout } from './AdminLayout';
import { adminRoutes } from './routes';

export const AdminRoutes = () => (
  <Routes>
    {adminRoutes.map((route) => (
      <Route key={route.path} path={route.path} element={route.element}>
        {route.children?.map((child) => (
          <Route key={child.path} path={child.path} element={child.element} />
        ))}
      </Route>
    ))}
  </Routes>
);

export { AdminLayout };
```

- [ ] **Step 2: Create admin layout**

Create `laundry-frontend/src/routes/admin/AdminLayout.tsx`:
```typescript
import { Outlet } from 'react-router-dom';
import { Box } from '@chakra-ui/react';
import { AdminSidebar } from './AdminSidebar';
import { AdminHeader } from './AdminHeader';

export const AdminLayout = () => (
  <Box minH="100vh" display="flex">
    <AdminSidebar />
    <Box flex="1" display="flex" flexDirection="column">
      <AdminHeader />
      <Box p="6" flex="1" overflow="auto">
        <Outlet />
      </Box>
    </Box>
  </Box>
);
```

- [ ] **Step 3: Create admin route definitions**

Create `laundry-frontend/src/routes/admin/routes.tsx`:
```typescript
import { lazy } from 'react';
import { Navigate } from 'react-router-dom';
import ProtectedRoute from '../../components/common/ProtectedRoute';

// Lazy load pages
const AdminDashboard = lazy(() => import('../../pages/admin/Dashboard'));
const CompaniesList = lazy(() => import('../../pages/admin/companies/List'));
const CompanyCreate = lazy(() => import('../../pages/admin/companies/Create'));
const CompanyEdit = lazy(() => import('../../pages/admin/companies/Edit'));
const AdminUnauthorized = lazy(() => import('../../pages/admin/Unauthorized'));

export const adminRoutes = [
  {
    path: '/admin',
    element: <AdminLayout />,
    children: [
      {
        index: true,
        element: <Navigate to="/admin/dashboard" replace />,
      },
      {
        path: 'dashboard',
        element: (
          <ProtectedRoute>
            <AdminDashboard />
          </ProtectedRoute>
        ),
      },
      {
        path: 'companies',
        element: (
          <ProtectedRoute>
            <CompaniesList />
          </ProtectedRoute>
        ),
      },
      {
        path: 'companies/new',
        element: (
          <ProtectedRoute>
            <CompanyCreate />
          </ProtectedRoute>
        ),
      },
      {
        path: 'companies/:id/edit',
        element: (
          <ProtectedRoute>
            <CompanyEdit />
          </ProtectedRoute>
        ),
      },
      {
        path: 'unauthorized',
        element: <AdminUnauthorized />,
      },
    ],
  },
];
```

- [ ] **Step 4: Create admin navigation config**

Create `laundry-frontend/src/routes/admin/navConfig.ts`:
```typescript
export const adminNavConfig = [
  {
    label: 'Dashboard',
    path: '/admin/dashboard',
    icon: 'dashboard',
  },
  {
    label: 'Companies',
    path: '/admin/companies',
    icon: 'building',
  },
];
```

- [ ] **Step 5: Commit**

```bash
git add laundry-frontend/src/routes/admin/
git commit -m "feat: create Admin route structure with layout and navigation"
```

---

### Task 18: Create App route structure

**Files:**
- Create: `laundry-frontend/src/routes/app/index.tsx`
- Create: `laundry-frontend/src/routes/app/AppLayout.tsx`
- Create: `laundry-frontend/src/routes/app/routes.tsx`
- Create: `laundry-frontend/src/routes/app/navConfig.ts`

- [ ] **Step 1: Create app routes entry point**

Create `laundry-frontend/src/routes/app/index.tsx`:
```typescript
import { Routes } from 'react-router-dom';
import { AppLayout } from './AppLayout';
import { appRoutes } from './routes';

export const AppRoutes = () => (
  <Routes>
    {appRoutes.map((route) => (
      <Route key={route.path} path={route.path} element={route.element}>
        {route.children?.map((child) => (
          <Route key={child.path} path={child.path} element={child.element} />
        ))}
      </Route>
    ))}
  </Routes>
);

export { AppLayout };
```

- [ ] **Step 2: Create app layout**

Create `laundry-frontend/src/routes/app/AppLayout.tsx`:
```typescript
import { Outlet } from 'react-router-dom';
import { Box } from '@chakra-ui/react';
import { AppSidebar } from './AppSidebar';
import { AppHeader } from './AppHeader';

export const AppLayout = () => (
  <Box minH="100vh" display="flex">
    <AppSidebar />
    <Box flex="1" display="flex" flexDirection="column">
      <AppHeader />
      <Box p="6" flex="1" overflow="auto">
        <Outlet />
      </Box>
    </Box>
  </Box>
);
```

- [ ] **Step 3: Create app route definitions**

Create `laundry-frontend/src/routes/app/routes.tsx`:
```typescript
import { lazy } from 'react';
import { Navigate } from 'react-router-dom';
import ProtectedRoute from '../../components/common/ProtectedRoute';
import { Permissions } from '../../constants/permissions';

// Lazy load pages
const AppDashboard = lazy(() => import('../../pages/app/dashboard/Dashboard'));
const OrdersList = lazy(() => import('../../pages/app/orders/List'));
const OrderCreate = lazy(() => import('../../pages/app/orders/Create'));
const OrderDetail = lazy(() => import('../../pages/app/orders/Detail'));
const CustomersList = lazy(() => import('../../pages/app/customers/List'));
const CustomerCreate = lazy(() => import('../../pages/app/customers/Create'));
const CustomerDetail = lazy(() => import('../../pages/app/customers/Detail'));
const CustomerEdit = lazy(() => import('../../pages/app/customers/Edit'));
const ServicesList = lazy(() => import('../../pages/app/services/List'));
const ServiceCreate = lazy(() => import('../../pages/app/services/Create'));
const ServiceEdit = lazy(() => import('../../pages/app/services/Edit'));
const EmployeesList = lazy(() => import('../../pages/app/employees/List'));
const EmployeeCreate = lazy(() => import('../../pages/app/employees/Create'));
const EmployeeEdit = lazy(() => import('../../pages/app/employees/Edit'));
const PermissionGroupsList = lazy(() => import('../../pages/app/permissionGroups/List'));
const PermissionGroupCreate = lazy(() => import('../../pages/app/permissionGroups/Create'));
const PermissionGroupEdit = lazy(() => import('../../pages/app/permissionGroups/Edit'));
const ManageEmployees = lazy(() => import('../../pages/app/permissionGroups/ManageEmployees'));
const Reports = lazy(() => import('../../pages/app/reports/Reports'));
const AppUnauthorized = lazy(() => import('../../pages/app/Unauthorized'));

export const appRoutes = [
  {
    path: '/app',
    element: <AppLayout />,
    children: [
      {
        index: true,
        element: <Navigate to="/app/dashboard" replace />,
      },
      {
        path: 'dashboard',
        element: (
          <ProtectedRoute requirePermission={Permissions.Orders_View}>
            <AppDashboard />
          </ProtectedRoute>
        ),
      },
      {
        path: 'orders',
        element: (
          <ProtectedRoute requirePermission={Permissions.Orders_View}>
            <OrdersList />
          </ProtectedRoute>
        ),
      },
      {
        path: 'orders/new',
        element: (
          <ProtectedRoute requirePermission={Permissions.Orders_Create}>
            <OrderCreate />
          </ProtectedRoute>
        ),
      },
      {
        path: 'orders/:id',
        element: (
          <ProtectedRoute requirePermission={Permissions.Orders_View}>
            <OrderDetail />
          </ProtectedRoute>
        ),
      },
      {
        path: 'customers',
        element: (
          <ProtectedRoute requirePermission={Permissions.Partners_View}>
            <CustomersList />
          </ProtectedRoute>
        ),
      },
      {
        path: 'customers/new',
        element: (
          <ProtectedRoute requirePermission={Permissions.Partners_Create}>
            <CustomerCreate />
          </ProtectedRoute>
        ),
      },
      {
        path: 'customers/:id',
        element: (
          <ProtectedRoute requirePermission={Permissions.Partners_View}>
            <CustomerDetail />
          </ProtectedRoute>
        ),
      },
      {
        path: 'customers/:id/edit',
        element: (
          <ProtectedRoute requirePermission={Permissions.Partners_Update}>
            <CustomerEdit />
          </ProtectedRoute>
        ),
      },
      {
        path: 'services',
        element: (
          <ProtectedRoute requirePermission={Permissions.Services_View}>
            <ServicesList />
          </ProtectedRoute>
        ),
      },
      {
        path: 'services/new',
        element: (
          <ProtectedRoute requirePermission={Permissions.Services_Create}>
            <ServiceCreate />
          </ProtectedRoute>
        ),
      },
      {
        path: 'services/:id/edit',
        element: (
          <ProtectedRoute requirePermission={Permissions.Services_Update}>
            <ServiceEdit />
          </ProtectedRoute>
        ),
      },
      {
        path: 'employees',
        element: (
          <ProtectedRoute requireAnyPermission={[Permissions.Companies_View]}>
            <EmployeesList />
          </ProtectedRoute>
        ),
      },
      {
        path: 'employees/new',
        element: (
          <ProtectedRoute requireAnyPermission={[Permissions.Companies_View]}>
            <EmployeeCreate />
          </ProtectedRoute>
        ),
      },
      {
        path: 'employees/:id/edit',
        element: (
          <ProtectedRoute requireAnyPermission={[Permissions.Companies_View]}>
            <EmployeeEdit />
          </ProtectedRoute>
        ),
      },
      {
        path: 'permission-groups',
        element: (
          <ProtectedRoute requireAnyPermission={[Permissions.Companies_View]}>
            <PermissionGroupsList />
          </ProtectedRoute>
        ),
      },
      {
        path: 'permission-groups/new',
        element: (
          <ProtectedRoute requireAnyPermission={[Permissions.Companies_View]}>
            <PermissionGroupCreate />
          </ProtectedRoute>
        ),
      },
      {
        path: 'permission-groups/:id/edit',
        element: (
          <ProtectedRoute requireAnyPermission={[Permissions.Companies_View]}>
            <PermissionGroupEdit />
          </ProtectedRoute>
        ),
      },
      {
        path: 'permission-groups/:id/employees',
        element: (
          <ProtectedRoute requireAnyPermission={[Permissions.Companies_View]}>
            <ManageEmployees />
          </ProtectedRoute>
        ),
      },
      {
        path: 'reports',
        element: (
          <ProtectedRoute requirePermission={Permissions.Orders_View}>
            <Reports />
          </ProtectedRoute>
        ),
      },
      {
        path: 'unauthorized',
        element: <AppUnauthorized />,
      },
    ],
  },
];
```

- [ ] **Step 4: Create app navigation config**

Create `laundry-frontend/src/routes/app/navConfig.ts`:
```typescript
import { Permissions } from '../../constants/permissions';

export const appNavConfig = [
  {
    label: 'Dashboard',
    path: '/app/dashboard',
    icon: 'dashboard',
    permission: Permissions.Orders_View,
  },
  {
    label: 'Orders',
    path: '/app/orders',
    icon: 'shopping-cart',
    permission: Permissions.Orders_View,
  },
  {
    label: 'Customers',
    path: '/app/customers',
    icon: 'users',
    permission: Permissions.Partners_View,
  },
  {
    label: 'Services',
    path: '/app/services',
    icon: 'list',
    permission: Permissions.Services_View,
  },
  {
    label: 'Employees',
    path: '/app/employees',
    icon: 'user',
    permission: Permissions.Companies_View,
  },
  {
    label: 'Permission Groups',
    path: '/app/permission-groups',
    icon: 'lock',
    permission: Permissions.Companies_View,
  },
  {
    label: 'Reports',
    path: '/app/reports',
    icon: 'bar-chart',
    permission: Permissions.Orders_View,
  },
];
```

- [ ] **Step 5: Commit**

```bash
git add laundry-frontend/src/routes/app/
git commit -m "feat: create App route structure with layout and navigation"
```

---

### Task 19: Create login pages

**Files:**
- Create: `laundry-frontend/src/pages/admin/Login.tsx`
- Create: `laundry-frontend/src/pages/app/Login.tsx`

- [ ] **Step 1: Create admin login page**

Create `laundry-frontend/src/pages/admin/Login.tsx`:
```typescript
import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Box, Button, Container, FormControl, FormLabel, Heading, Input, Text, useToast } from '@chakra-ui/react';
import { useAuthStore } from '../../store/auth';

export const AdminLogin = () => {
  const navigate = useNavigate();
  const toast = useToast();
  const login = useAuthStore((state) => state.login);
  
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [isLoading, setIsLoading] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsLoading(true);

    try {
      await login(email, password, 'admin');
      navigate('/admin/dashboard');
    } catch (error: any) {
      if (error.response?.status === 403) {
        toast({
          title: 'Access Denied',
          description: 'SuperAdmin only. Please use App login for company accounts.',
          status: 'error',
          duration: 5000,
        });
      } else {
        toast({
          title: 'Login Failed',
          description: error.response?.data?.message || 'Invalid credentials',
          status: 'error',
          duration: 5000,
        });
      }
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <Container maxW="md" py="12">
      <Box p="8" boxShadow="lg" borderRadius="lg">
        <Heading mb="6" textAlign="center">
          Admin Login
        </Heading>
        <Text mb="6" textAlign="center" color="gray.500">
          Super Admin access only
        </Text>
        
        <form onSubmit={handleSubmit}>
          <FormControl mb="4" isRequired>
            <FormLabel>Email</FormLabel>
            <Input
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
          </FormControl>
          
          <FormControl mb="6" isRequired>
            <FormLabel>Password</FormLabel>
            <Input
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
          </FormControl>
          
          <Button
            type="submit"
            colorScheme="blue"
            width="full"
            isLoading={isLoading}
          >
            Login
          </Button>
        </form>
      </Box>
    </Container>
  );
};
```

- [ ] **Step 2: Create app login page**

Create `laundry-frontend/src/pages/app/Login.tsx`:
```typescript
import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Box, Button, Container, FormControl, FormLabel, Heading, Input, Text, useToast } from '@chakra-ui/react';
import { useAuthStore } from '../../store/auth';

export const AppLogin = () => {
  const navigate = useNavigate();
  const toast = useToast();
  const login = useAuthStore((state) => state.login);
  
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [isLoading, setIsLoading] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setIsLoading(true);

    try {
      await login(email, password, 'app');
      navigate('/app/dashboard');
    } catch (error: any) {
      if (error.response?.status === 403) {
        toast({
          title: 'Access Denied',
          description: 'Please use your company account. SuperAdmin should use Admin login.',
          status: 'error',
          duration: 5000,
        });
      } else {
        toast({
          title: 'Login Failed',
          description: error.response?.data?.message || 'Invalid credentials',
          status: 'error',
          duration: 5000,
        });
      }
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <Container maxW="md" py="12">
      <Box p="8" boxShadow="lg" borderRadius="lg">
        <Heading mb="6" textAlign="center">
          App Login
        </Heading>
        <Text mb="6" textAlign="center" color="gray.500">
          Company Admin & Employee access
        </Text>
        
        <form onSubmit={handleSubmit}>
          <FormControl mb="4" isRequired>
            <FormLabel>Email</FormLabel>
            <Input
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
          </FormControl>
          
          <FormControl mb="6" isRequired>
            <FormLabel>Password</FormLabel>
            <Input
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
          </FormControl>
          
          <Button
            type="submit"
            colorScheme="blue"
            width="full"
            isLoading={isLoading}
          >
            Login
          </Button>
        </form>
      </Box>
    </Container>
  );
};
```

- [ ] **Step 3: Commit**

```bash
git add laundry-frontend/src/pages/admin/Login.tsx laundry-frontend/src/pages/app/Login.tsx
git commit -m "feat: create separate Admin and App login pages"
```

---

### Task 20: Update main.tsx with new route structure

**Files:**
- Modify: `laundry-frontend/src/main.tsx`

- [ ] **Step 1: Replace main.tsx with new route structure**

Replace content of `laundry-frontend/src/main.tsx`:
```typescript
import React, { Suspense, useEffect } from 'react';
import ReactDOM from 'react-dom/client';
import { ChakraProvider, useToast } from '@chakra-ui/react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { Spinner } from '@chakra-ui/react';
import './style.css';
import { AdminRoutes } from './routes/admin';
import { AppRoutes } from './routes/app';
import { AdminLogin } from './pages/admin/Login';
import { AppLogin } from './pages/app/Login';
import { useAuthStore } from './store/auth';
import { useToastStore } from './store/toast';

const ToastInitializer: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const toast = useToast();
  const setToast = useToastStore((s) => s.setToast);

  useEffect(() => {
    setToast(toast);
  }, [toast, setToast]);

  return <>{children}</>;
};

const SessionLoader: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const token = useAuthStore((s) => s.token);
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated);

  useEffect(() => {
    // Session will be validated by API calls
    // Token exists = session is active
  }, [token, isAuthenticated]);

  return <>{children}</>;
};

const LoadingFallback = () => (
  <Box display="flex" justifyContent="center" alignItems="center" minH="100vh">
    <Spinner size="xl" />
  </Box>
);

const RootApp: React.FC = () => {
  return (
    <ChakraProvider>
      <BrowserRouter>
        <ToastInitializer>
          <SessionLoader>
            <Suspense fallback={<LoadingFallback />}>
              <Routes>
                {/* Public routes - Login pages */}
                <Route path="/admin/login" element={<AdminLogin />} />
                <Route path="/app/login" element={<AppLogin />} />
                
                {/* Protected routes - Admin area */}
                <Route path="/admin/*" element={<AdminRoutes />} />
                
                {/* Protected routes - App area */}
                <Route path="/app/*" element={<AppRoutes />} />
                
                {/* Default redirect */}
                <Route path="/" element={<DefaultRedirect />} />
                
                {/* Catch all */}
                <Route path="*" element={<Navigate to="/" replace />} />
              </Routes>
            </Suspense>
          </SessionLoader>
        </ToastInitializer>
      </BrowserRouter>
    </ChakraProvider>
  );
};

const DefaultRedirect: React.FC = () => {
  const tokenType = useAuthStore((s) => s.tokenType);
  const isAuthenticated = useAuthStore((s) => s.isAuthenticated());
  
  if (!isAuthenticated) {
    return <Navigate to="/app/login" replace />;
  }
  
  if (tokenType === 'admin') {
    return <Navigate to="/admin/dashboard" replace />;
  }
  
  return <Navigate to="/app/dashboard" replace />;
};

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <RootApp />
  </React.StrictMode>
);
```

- [ ] **Step 2: Commit**

```bash
git add laundry-frontend/src/main.tsx
git commit -m "refactor: update main.tsx with new Admin/App route structure"
```

---

## Phase 4: Layouts & Pages (3-4 days)

### Task 21: Create Admin sidebar and header

**Files:**
- Create: `laundry-frontend/src/routes/admin/AdminSidebar.tsx`
- Create: `laundry-frontend/src/routes/admin/AdminHeader.tsx`

- [ ] **Step 1: Create AdminSidebar component**

Create `laundry-frontend/src/routes/admin/AdminSidebar.tsx`:
```typescript
import { Box, Text, VStack, Link } from '@chakra-ui/react';
import { NavLink, useLocation } from 'react-router-dom';
import { adminNavConfig } from './navConfig';

export const AdminSidebar = () => {
  const location = useLocation();

  return (
    <Box w="250px" bg="gray.900" color="white" p="4">
      <Text fontSize="xl" fontWeight="bold" mb="8" color="blue.400">
        Admin Panel
      </Text>
      
      <VStack spacing="2" align="stretch">
        {adminNavConfig.map((item) => (
          <NavLink
            key={item.path}
            to={item.path}
            style={{ textDecoration: 'none' }}
          >
            {({ isActive }) => (
              <Box
                p="3"
                borderRadius="md"
                bg={isActive ? 'blue.600' : 'transparent'}
                _hover={{ bg: 'blue.700' }}
                color="white"
              >
                <Text>{item.label}</Text>
              </Box>
            )}
          </NavLink>
        ))}
      </VStack>
    </Box>
  );
};
```

- [ ] **Step 2: Create AdminHeader component**

Create `laundry-frontend/src/routes/admin/AdminHeader.tsx`:
```typescript
import { Box, HStack, Text, Button } from '@chakra-ui/react';
import { useNavigate } from 'react-router-dom';
import { useAuthStore } from '../../store/auth';

export const AdminHeader = () => {
  const navigate = useNavigate();
  const { user, logout } = useAuthStore();

  const handleLogout = () => {
    logout();
    navigate('/admin/login');
  };

  return (
    <Box bg="white" borderBottom="1px" borderColor="gray.200" p="4">
      <HStack justify="space-between">
        <Text fontWeight="bold">Admin Dashboard</Text>
        <HStack>
          <Text>{user?.userName}</Text>
          <Button size="sm" onClick={handleLogout}>
            Logout
          </Button>
        </HStack>
      </HStack>
    </Box>
  );
};
```

- [ ] **Step 3: Commit**

```bash
git add laundry-frontend/src/routes/admin/AdminSidebar.tsx laundry-frontend/src/routes/admin/AdminHeader.tsx
git commit -m "feat: add Admin sidebar and header components"
```

---

### Task 22: Create App sidebar and header

**Files:**
- Create: `laundry-frontend/src/routes/app/AppSidebar.tsx`
- Create: `laundry-frontend/src/routes/app/AppHeader.tsx`

- [ ] **Step 1: Create AppSidebar component**

Create `laundry-frontend/src/routes/app/AppSidebar.tsx`:
```typescript
import { Box, Text, VStack } from '@chakra-ui/react';
import { NavLink, useLocation } from 'react-router-dom';
import { useAuthStore } from '../../store/auth';
import { appNavConfig } from './navConfig';

export const AppSidebar = () => {
  const location = useLocation();
  const { hasPermission } = useAuthStore();

  const filteredNav = appNavConfig.filter((item) => {
    if (!item.permission) return true;
    return hasPermission(item.permission);
  });

  return (
    <Box w="250px" bg="gray.800" color="white" p="4">
      <Text fontSize="xl" fontWeight="bold" mb="4" color="blue.400">
        {useAuthStore.getState().user?.companyName || 'Laundry App'}
      </Text>
      
      <VStack spacing="2" align="stretch">
        {filteredNav.map((item) => (
          <NavLink
            key={item.path}
            to={item.path}
            style={{ textDecoration: 'none' }}
          >
            {({ isActive }) => (
              <Box
                p="3"
                borderRadius="md"
                bg={isActive ? 'blue.600' : 'transparent'}
                _hover={{ bg: 'blue.700' }}
                color="white"
              >
                <Text>{item.label}</Text>
              </Box>
            )}
          </NavLink>
        ))}
      </VStack>
    </Box>
  );
};
```

- [ ] **Step 2: Create AppHeader component**

Create `laundry-frontend/src/routes/app/AppHeader.tsx`:
```typescript
import { Box, HStack, Text, Button } from '@chakra-ui/react';
import { useNavigate } from 'react-router-dom';
import { useAuthStore } from '../../store/auth';

export const AppHeader = () => {
  const navigate = useNavigate();
  const { user, logout } = useAuthStore();

  const handleLogout = () => {
    logout();
    navigate('/app/login');
  };

  return (
    <Box bg="white" borderBottom="1px" borderColor="gray.200" p="4">
      <HStack justify="space-between">
        <Text fontWeight="bold">{user?.companyName || 'Dashboard'}</Text>
        <HStack>
          <Text>{user?.userName}</Text>
          <Button size="sm" onClick={handleLogout}>
            Logout
          </Button>
        </HStack>
      </HStack>
    </Box>
  );
};
```

- [ ] **Step 3: Commit**

```bash
git add laundry-frontend/src/routes/app/AppSidebar.tsx laundry-frontend/src/routes/app/AppHeader.tsx
git commit -m "feat: add App sidebar and header components"
```

---

### Task 23: Move and update pages for Admin and App

**Files:**
- Move existing pages to `pages/admin/` and `pages/app/` folders
- Update imports and API calls

- [ ] **Step 1: Move Admin pages**

Move or create admin pages:
- Move/Create `pages/admin/Dashboard.tsx`
- Move/Create `pages/admin/companies/List.tsx`
- Move/Create `pages/admin/companies/Create.tsx`
- Move/Create `pages/admin/companies/Edit.tsx`
- Create `pages/admin/Unauthorized.tsx`

For each file, update to use correct API imports from `api/admin/`.

- [ ] **Step 2: Move App pages**

Move existing pages to app folder:
- Move `pages/dashboard/Dashboard.tsx` → `pages/app/dashboard/Dashboard.tsx`
- Move `pages/orders/*` → `pages/app/orders/*`
- Move `pages/customers/*` → `pages/app/customers/*`
- Move `pages/services/*` → `pages/app/services/*`
- Move `pages/employees/*` → `pages/app/employees/*`
- Move `pages/permissionGroups/*` → `pages/app/permissionGroups/*`
- Move `pages/reports/Reports.tsx` → `pages/app/reports/Reports.tsx`
- Create `pages/app/Unauthorized.tsx`

For each file, update to use correct API imports from `api/app/`.

- [ ] **Step 3: Update page imports**

Update all pages to import from correct API modules:
```typescript
// Admin pages
import { companiesApi } from '../../api/admin/companies';

// App pages
import { ordersApi } from '../../api/app/orders';
import { customersApi } from '../../api/app/customers';
// etc.
```

- [ ] **Step 4: Create Unauthorized pages**

Create `laundry-frontend/src/pages/admin/Unauthorized.tsx`:
```typescript
import { Box, Button, Container, Heading, Text } from '@chakra-ui/react';
import { useNavigate } from 'react-router-dom';

export const AdminUnauthorized = () => {
  const navigate = useNavigate();

  return (
    <Container maxW="md" py="12" centerContent>
      <Heading mb="4">Access Denied</Heading>
      <Text mb="6">You don't have permission to access this Admin page.</Text>
      <Button colorScheme="blue" onClick={() => navigate('/admin/dashboard')}>
        Go to Dashboard
      </Button>
    </Container>
  );
};
```

Create `laundry-frontend/src/pages/app/Unauthorized.tsx`:
```typescript
import { Box, Button, Container, Heading, Text } from '@chakra-ui/react';
import { useNavigate } from 'react-router-dom';

export const AppUnauthorized = () => {
  const navigate = useNavigate();

  return (
    <Container maxW="md" py="12" centerContent>
      <Heading mb="4">Access Denied</Heading>
      <Text mb="6">You don't have permission to access this page.</Text>
      <Button colorScheme="blue" onClick={() => navigate('/app/dashboard')}>
        Go to Dashboard
      </Button>
    </Container>
  );
};
```

- [ ] **Step 5: Commit**

```bash
git add laundry-frontend/src/pages/
git commit -m "refactor: move all pages to Admin/App folders with correct API imports"
```

---

### Task 24: Simplify ProtectedRoute component

**Files:**
- Move and modify: `laundry-frontend/src/components/common/ProtectedRoute.tsx`

- [ ] **Step 1: Move to common folder**

Move `laundry-frontend/src/components/ProtectedRoute.tsx` to `laundry-frontend/src/components/common/ProtectedRoute.tsx`.

- [ ] **Step 2: Simplify to use tokenType**

Replace content of `laundry-frontend/src/components/common/ProtectedRoute.tsx`:
```typescript
import React from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import { useAuth } from '../hooks/useAuth';
import type { Permission } from '../../constants/permissions';

type Props = {
  children: React.ReactNode;
  requireSuperAdmin?: boolean;
  requirePermission?: Permission | string;
  requireAnyPermission?: (Permission | string)[];
  requireRole?: string;
  requireAnyRole?: string[];
  requireCompany?: boolean;
};

const ProtectedRoute: React.FC<Props> = ({ 
  children, 
  requireSuperAdmin = false,
  requirePermission,
  requireAnyPermission,
  requireRole,
  requireAnyRole,
  requireCompany = false,
}) => {
  const { isAuthenticated, hasPermission, hasAnyPermission, hasRole, hasAnyRole, hasCompany } = useAuth();
  const location = useLocation();

  if (!isAuthenticated()) {
    return <Navigate to="/login" replace state={{ from: location }} />;
  }

  // Check super admin
  if (requireSuperAdmin && !hasRole('SuperAdmin')) {
    return <Navigate to="/admin/unauthorized" replace />;
  }

  // Check specific permission
  if (requirePermission && !hasPermission(requirePermission)) {
    return <Navigate to="/app/unauthorized" replace />;
  }

  // Check any of multiple permissions
  if (requireAnyPermission && !hasAnyPermission(requireAnyPermission)) {
    return <Navigate to="/app/unauthorized" replace />;
  }

  // Check specific role
  if (requireRole && !hasRole(requireRole)) {
    return <Navigate to="/app/unauthorized" replace />;
  }

  // Check any of multiple roles
  if (requireAnyRole && !hasAnyRole(requireAnyRole)) {
    return <Navigate to="/app/unauthorized" replace />;
  }

  // Check company
  if (requireCompany && !hasCompany()) {
    return <Navigate to="/app/unauthorized" replace />;
  }

  return <>{children}</>;
};

export default ProtectedRoute;
```

- [ ] **Step 3: Commit**

```bash
git add laundry-frontend/src/components/common/ProtectedRoute.tsx
git commit -m "refactor: simplify ProtectedRoute component"
```

---

## Phase 5: Testing & Polish (2-3 days)

### Task 25: Add legacy redirects

**Files:**
- Create: `laundry-frontend/src/routes/common/index.tsx`

- [ ] **Step 1: Create legacy redirect component**

Create `laundry-frontend/src/routes/common/index.tsx`:
```typescript
import { Navigate, Route } from 'react-router-dom';
import { useAuthStore } from '../../store/auth';

export const LegacyRedirects = () => (
  <>
    {/* Login redirect - determine type based on token */}
    <Route path="/login" element={<LoginTypeRedirect />} />
    
    {/* Dashboard redirect */}
    <Route path="/dashboard" element={<DashboardRedirect />} />
    
    {/* Admin legacy redirects */}
    <Route path="/companies" element={<Navigate to="/admin/companies" replace />} />
    <Route path="/companies/new" element={<Navigate to="/admin/companies/new" replace />} />
    <Route path="/companies/:id/edit" element={<LegacyCompanyEditRedirect />} />
    
    {/* App legacy redirects */}
    <Route path="/orders" element={<Navigate to="/app/orders" replace />} />
    <Route path="/orders/new" element={<Navigate to="/app/orders/new" replace />} />
    <Route path="/orders/:id" element={<LegacyOrderDetailRedirect />} />
    <Route path="/customers" element={<Navigate to="/app/customers" replace />} />
    <Route path="/customers/new" element={<Navigate to="/app/customers/new" replace />} />
    <Route path="/customers/:id/edit" element={<LegacyCustomerEditRedirect />} />
    <Route path="/services" element={<Navigate to="/app/services" replace />} />
    <Route path="/services/new" element={<Navigate to="/app/services/new" replace />} />
    <Route path="/services/:id/edit" element={<LegacyServiceEditRedirect />} />
    <Route path="/employees" element={<Navigate to="/app/employees" replace />} />
    <Route path="/employees/new" element={<Navigate to="/app/employees/new" replace />} />
    <Route path="/employees/:id/edit" element={<LegacyEmployeeEditRedirect />} />
    <Route path="/permission-groups" element={<Navigate to="/app/permission-groups" replace />} />
    <Route path="/permission-groups/new" element={<Navigate to="/app/permission-groups/new" replace />} />
    <Route path="/permission-groups/:id/edit" element={<LegacyPermissionGroupEditRedirect />} />
    <Route path="/permission-groups/:id/employees" element={<LegacyPermissionGroupEmployeesRedirect />} />
    <Route path="/reports" element={<Navigate to="/app/reports" replace />} />
  </>
);

const LoginTypeRedirect = () => {
  const { tokenType, isAuthenticated } = useAuthStore();
  
  if (!isAuthenticated()) {
    // No token - default to app login
    return <Navigate to="/app/login" replace />;
  }
  
  if (tokenType === 'admin') {
    return <Navigate to="/admin/dashboard" replace />;
  }
  
  return <Navigate to="/app/dashboard" replace />;
};

const DashboardRedirect = () => {
  const { tokenType, isAuthenticated } = useAuthStore();
  
  if (!isAuthenticated()) {
    return <Navigate to="/app/login" replace />;
  }
  
  if (tokenType === 'admin') {
    return <Navigate to="/admin/dashboard" replace />;
  }
  
  return <Navigate to="/app/dashboard" replace />;
};

// Param-based legacy redirects
const LegacyCompanyEditRedirect = () => <Navigate to="/admin/companies/:id/edit" replace />;
const LegacyOrderDetailRedirect = () => <Navigate to="/app/orders/:id" replace />;
const LegacyCustomerEditRedirect = () => <Navigate to="/app/customers/:id/edit" replace />;
const LegacyServiceEditRedirect = () => <Navigate to="/app/services/:id/edit" replace />;
const LegacyEmployeeEditRedirect = () => <Navigate to="/app/employees/:id/edit" replace />;
const LegacyPermissionGroupEditRedirect = () => <Navigate to="/app/permission-groups/:id/edit" replace />;
const LegacyPermissionGroupEmployeesRedirect = () => <Navigate to="/app/permission-groups/:id/employees" replace />;
```

- [ ] **Step 2: Add legacy redirects to main.tsx**

Add to `laundry-frontend/src/main.tsx` inside the Routes component, before the catch-all route:
```typescript
import { LegacyRedirects } from './routes/common';

// Inside Routes, add before catch-all:
{<LegacyRedirects />}
```

- [ ] **Step 3: Commit**

```bash
git add laundry-frontend/src/routes/common/ laundry-frontend/src/main.tsx
git commit -m "feat: add legacy route redirects for backward compatibility"
```

---

### Task 26: Comprehensive testing

**Files:**
- Create test documentation

- [ ] **Step 1: Create backend security test checklist**

Create `LaundryAPI/Testing/BackendSecurityChecklist.md`:
```markdown
# Backend Security Testing Checklist

## JWT Scheme Separation
- [ ] Admin token returns 401 for `/api/app/*` endpoints
- [ ] App token returns 401 for `/api/admin/*` endpoints
- [ ] Admin token successfully calls `/api/admin/*` endpoints
- [ ] App token successfully calls `/api/app/*` endpoints

## Authentication
- [ ] POST `/api/admin/auth/login` works for SuperAdmin
- [ ] POST `/api/admin/auth/login` rejects CompanyAdmin/Employee
- [ ] POST `/api/app/auth/login` works for CompanyAdmin/Employee
- [ ] POST `/api/app/auth/login` rejects SuperAdmin

## Token Content
- [ ] Admin JWT contains `tokenType: "admin"`
- [ ] App JWT contains `tokenType: "app"`
- [ ] App JWT contains `companyId` claim
- [ ] App JWT `companyId` is valid GUID

## Tenant Isolation
- [ ] App Orders API filters by CompanyId from JWT
- [ ] App Customers API filters by CompanyId from JWT
- [ ] Company A user cannot see Company B orders
- [ ] CompanyId from request body is NOT used for filtering

## Admin Tenant Access
- [ ] `/api/admin/companies/{companyId}/orders` works for SuperAdmin
- [ ] `/api/admin/companies/{companyId}/customers` works for SuperAdmin

## Error Responses
- [ ] 401 responses have proper error messages
- [ ] 403 responses have proper error messages
- [ ] Token expiration is handled correctly
```

- [ ] **Step 2: Create frontend integration test checklist**

Create `laundry-frontend/Testing/FrontendIntegrationChecklist.md`:
```markdown
# Frontend Integration Testing Checklist

## Authentication Flow
- [ ] `/admin/login` renders admin login page
- [ ] `/app/login` renders app login page
- [ ] Admin login with SuperAdmin credentials succeeds
- [ ] Admin login redirects to `/admin/dashboard`
- [ ] App login with CompanyAdmin credentials succeeds
- [ ] App login redirects to `/app/dashboard`
- [ ] Admin login rejects CompanyAdmin credentials
- [ ] App login rejects SuperAdmin credentials
- [ ] Wrong login shows appropriate error message

## Auth State
- [ ] After admin login, `tokenType` is "admin"
- [ ] After app login, `tokenType` is "app"
- [ ] After app login, `companyId` is populated
- [ ] `isAdmin()` returns correct value
- [ ] `isApp()` returns correct value

## Navigation
- [ ] Admin sidebar shows correct navigation
- [ ] App sidebar shows correct navigation (filtered by permissions)
- [ ] Direct URL to `/admin/companies` works
- [ ] Direct URL to `/app/orders` works
- [ ] ProtectedRoute blocks unauthorized access

## API Calls
- [ ] Admin token calls `/api/admin/*` successfully
- [ ] App token calls `/api/app/*` successfully
- [ ] Token refresh works for both areas
- [ ] Expired token triggers refresh
- [ ] Failed refresh redirects to correct login

## Legacy Redirects
- [ ] `/login` redirects to appropriate area
- [ ] `/companies` redirects to `/admin/companies`
- [ ] `/orders` redirects to `/app/orders`
- [ ] Old deep links still work

## Logout
- [ ] Admin logout redirects to `/admin/login`
- [ ] App logout redirects to `/app/login`
- [ ] Logout clears auth state
```

- [ ] **Step 3: Run through test checklists**

Execute both test checklists and fix any issues found.

- [ ] **Step 4: Commit test documentation**

```bash
git add LaundryAPI/Testing/ laundry-frontend/Testing/
git commit -m "test: add comprehensive testing checklists"
```

---

### Task 27: Final verification and documentation

- [ ] **Step 1: Verify all requirements met**

Check against design document:
- [ ] Backend has separate JWT schemes configured
- [ ] Separate auth endpoints work correctly
- [ ] All admin controllers use AdminScheme
- [ ] All app controllers use AppScheme
- [ ] CompanyId enforced in all App APIs
- [ ] Frontend has separate `/admin/*` and `/app/*` routes
- [ ] Separate login pages work
- [ ] Auth store simplified with tokenType
- [ ] Single shared API client
- [ ] API modules organized by area
- [ ] Legacy redirects in place

- [ ] **Step 2: Update API documentation**

Update any API documentation to reflect new endpoint structure.

- [ ] **Step 3: Create migration summary**

Create `docs/migration-summary.md`:
```markdown
# Admin/App Complete Separation Migration Summary

## Completed Changes

### Backend
- Separate JWT schemes: AdminScheme and AppScheme
- Separate login endpoints: `/api/admin/auth/login` and `/api/app/auth/login`
- All controllers moved to Admin/ or App/ folders
- CompanyId enforcement in App APIs
- TokenType column added to RefreshTokens

### Frontend
- Separate route trees: `/admin/*` and `/app/*`
- Separate layouts: AdminLayout and AppLayout
- Separate login pages
- Simplified auth store with tokenType
- Single shared API client with module organization
- Legacy redirects for backward compatibility

## Breaking Changes
- Login endpoints changed (use `/api/admin/auth/login` or `/api/app/auth/login`)
- All API endpoints changed (use `/api/admin/*` or `/api/app/*`)
- JWT claims structure changed
- Route paths changed

## Migration Cleanup
- Legacy redirects can be removed after 3-6 months
- Old AuthController can be deleted
- Old layouts/ folder can be removed

## Next Steps
- Monitor for issues with legacy redirects
- Collect user feedback
- Plan cleanup of legacy code
```

- [ ] **Step 4: Final commit**

```bash
git add docs/
git commit -m "docs: add migration summary and final verification"
```

---

## Plan Summary

This implementation plan covers:

1. **Backend Phase (Tasks 1-12):** JWT scheme separation, auth endpoints, controller migration, CompanyId enforcement
2. **Frontend API Phase (Tasks 13-16):** Shared client, simplified auth store, API modules
3. **Frontend Routes Phase (Tasks 17-20):** Route structure, login pages, main.tsx update
4. **Layouts & Pages Phase (Tasks 21-24):** Sidebars, headers, page migration, ProtectedRoute
5. **Testing Phase (Tasks 25-27):** Legacy redirects, comprehensive testing, documentation

**Total Estimated Tasks:** 27
**Estimated Time:** 10-15 days

**End of Implementation Plan**
