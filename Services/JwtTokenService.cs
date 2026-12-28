using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using Whisk_Bliss.Models;

namespace Whisk_Bliss.Services;

public static class JwtSchemes
{
    public const string Customer = "CustomerJwt";
    public const string Staff = "StaffJwt";
}

public sealed record AccessTokenResult(
    string AccessToken,
    string TokenType,
    DateTime ExpiresAtUtc);

public interface IJwtTokenService
{
    AccessTokenResult CreateCustomerToken(Customer customer);
    AccessTokenResult CreateStaffToken(
        Staff staff,
        IEnumerable<string> roleNames,
        IEnumerable<string> permissionNames);
}

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public AccessTokenResult CreateCustomerToken(Customer customer)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, customer.Id.ToString()),
            new(ClaimTypes.Name, customer.Name),
            new("token_type", "customer")
        };

        if (!string.IsNullOrWhiteSpace(customer.Email))
            claims.Add(new Claim(ClaimTypes.Email, customer.Email));

        return CreateToken("Jwt:Customer", claims);
    }

    public AccessTokenResult CreateStaffToken(
        Staff staff,
        IEnumerable<string> roleNames,
        IEnumerable<string> permissionNames)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, staff.Id.ToString()),
            new(ClaimTypes.Name, staff.DisplayName),
            new(ClaimTypes.Email, staff.Email),
            new("staff_id", staff.StaffId),
            new("authz_version", staff.AuthorizationVersion.ToString()),
            new("token_type", "staff")
        };

        claims.AddRange(roleNames
            .Distinct(StringComparer.Ordinal)
            .Select(roleName => new Claim(ClaimTypes.Role, roleName)));
        claims.AddRange(permissionNames
            .Distinct(StringComparer.Ordinal)
            .Select(permissionName => new Claim("permission", permissionName)));

        return CreateToken("Jwt:Staff", claims);
    }

    private AccessTokenResult CreateToken(
        string settingsSection,
        IEnumerable<Claim> claims)
    {
        var settings = _configuration.GetSection(settingsSection);
        var encodedKey = settings["Key"]
            ?? throw new InvalidOperationException(
                $"Missing configuration value: {settingsSection}:Key");
        var keyBytes = Convert.FromBase64String(encodedKey);
        if (keyBytes.Length < 32)
            throw new InvalidOperationException("JWT keys must be at least 32 bytes.");

        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(20);
        var jti = Guid.NewGuid().ToString();

        var tokenClaims = new List<Claim>(claims)
        {
            new(JwtRegisteredClaimNames.Jti, jti)
        };

        var token = new JwtSecurityToken(
            issuer: settings["Issuer"],
            audience: settings["Audience"],
            claims: tokenClaims,
            notBefore: now,
            expires: expires,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(keyBytes),
                SecurityAlgorithms.HmacSha256));

        return new AccessTokenResult(
            new JwtSecurityTokenHandler().WriteToken(token),
            "Bearer",
            expires);
    }
}
