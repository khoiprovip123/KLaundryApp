using Application.Common.Abstractions;
using Domain.Entity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Infrastucture.Services;

/// <summary>
/// Cấp JWT. Chuyển từ LaundryAPI/Services sang Infrastructure — logic giữ nguyên,
/// interface khai báo ở Application.Common.Abstractions để handler Auth dùng được.
/// </summary>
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
            new("is_super_admin", "true"),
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

        // Chủ cửa hàng: claim để các attribute/policy claim-based (RequirePermission/RequireRole/Policies)
        // bypass — full quyền trong phạm vi company của mình (tenant filter vẫn giới hạn dữ liệu).
        if (user.IsUserRoot)
            claims.Add(new Claim("is_user_root", "true"));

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

    // Khớp role trả về trong AppLoginUserInfo (LoginCommand.BuildLoginResponseAsync).
    private static string GetUserRole(ApplicationUser user) =>
        user.IsUserRoot ? Domain.Constants.Roles.UserRoot : Domain.Constants.Roles.Employee;

    public string GenerateRefreshToken()
    {
        var bytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes);
    }
}
