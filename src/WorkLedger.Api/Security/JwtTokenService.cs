using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using WorkLedger.Api.Contracts;
using WorkLedger.Api.Models;

namespace WorkLedger.Api.Security;

public sealed class JwtTokenService(IOptions<JwtSettings> settings)
{
    private readonly JwtSettings _settings = settings.Value;

    public AccessTokenResponse Create(UserAccount account)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(_settings.AccessTokenMinutes);
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SigningKey)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, account.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, account.Email),
                new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new Claim(ClaimTypes.Name, account.DisplayName)
            ],
            notBefore: now,
            expires: expires,
            signingCredentials: credentials);

        return new(new JwtSecurityTokenHandler().WriteToken(token), "Bearer", expires,
            account.Id, account.DisplayName, account.Email);
    }
}
