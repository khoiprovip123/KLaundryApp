using System.Collections.Generic;

namespace Application.Auth.Models;

// Shape khớp 1:1 với JSON response trước refactor (camelCase do serializer).

public class AppLoginUserInfo
{
    public string UserId { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string? Email { get; set; }
    public string CompanyId { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsSuperAdmin { get; set; }
    public List<string> Permissions { get; set; } = new();
}

public class AppLoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = "app";
    public AppLoginUserInfo User { get; set; } = new();
}

public class AppAuthResult
{
    public AppLoginResponse? Response { get; set; }
    public string? ErrorMessage { get; set; }
    /// <summary>true → trả 401, false → trả 400 (khớp behavior cũ của login/refresh).</summary>
    public bool Unauthorized { get; set; }
}

public class AdminLoginUserInfo
{
    public string UserId { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string? Email { get; set; }
    public string Role { get; set; } = string.Empty;
    public bool IsSuperAdmin { get; set; }
    public List<string> Permissions { get; set; } = new();
}

public class AdminLoginResponse
{
    public string Token { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = "admin";
    public AdminLoginUserInfo User { get; set; } = new();
}

public class AdminAuthResult
{
    public AdminLoginResponse? Response { get; set; }
    public string? ErrorMessage { get; set; }
    public bool Unauthorized { get; set; }
}
