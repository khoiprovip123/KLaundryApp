using System.IdentityModel.Tokens.Jwt;
using Domain.Entity;
using Infrastucture.Services;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace KLaundryApp.Tests;

/// <summary>
/// Khoá semantics: chủ cửa hàng (IsUserRoot) có claim is_user_root + role UserRoot;
/// nhân viên thường thì không.
/// </summary>
public class AppTokenClaimsTests
{
    private static JwtService NewJwtService()
    {
        var key = Convert.ToBase64String(new byte[32]);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:App:Key"] = key,
                ["Jwt:App:ExpirationMinutes"] = "60",
                ["Jwt:App:Issuer"] = "test",
                ["Jwt:App:Audience"] = "test",
            })
            .Build();
        return new JwtService(config);
    }

    private static JwtSecurityToken Decode(string token) =>
        new JwtSecurityTokenHandler().ReadJwtToken(token);

    [Fact]
    public void OwnerToken_HasIsUserRootClaim_AndUserRootRole()
    {
        var user = new ApplicationUser { Id = Guid.NewGuid().ToString(), IsUserRoot = true };

        var token = Decode(NewJwtService().GenerateAppToken(user, Guid.NewGuid().ToString(), "Shop", new()));

        Assert.Contains(token.Claims, c => c.Type == "is_user_root" && c.Value == "true");
        // JwtSecurityToken giữ claim type dạng ngắn "role" trong payload.
        Assert.Equal(Domain.Constants.Roles.UserRoot,
            token.Claims.Single(c => c.Type == "role").Value);
    }

    [Fact]
    public void EmployeeToken_HasNoUserRootClaim()
    {
        var user = new ApplicationUser { Id = Guid.NewGuid().ToString(), IsUserRoot = false };

        var token = Decode(NewJwtService().GenerateAppToken(user, Guid.NewGuid().ToString(), "Shop", new()));

        Assert.DoesNotContain(token.Claims, c => c.Type == "is_user_root");
        Assert.Equal(Domain.Constants.Roles.Employee,
            token.Claims.Single(c => c.Type == "role").Value);
    }
}
