using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ApiEscala.Enum;
using ApiEscala.Modules.Users;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ApiEscala.Modules.Auth;

public class TokenService(IOptions<AuthSettings> options)
{
    private readonly AuthSettings _settings = options.Value;

    private SymmetricSecurityKey Key()
    {
        if (string.IsNullOrWhiteSpace(_settings.Secret) || Encoding.UTF8.GetByteCount(_settings.Secret) < 32)
            throw new InvalidOperationException("Jwt__Secret não configurado ou curto demais (mínimo 32 bytes). Defina a variável de ambiente Jwt__Secret.");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Secret));
    }

    public string GetToken(UserModel user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, Roles.Normalize(user.Role)),
        };
        if (user.MemberId is Guid memberId)
            claims.Add(new Claim("memberId", memberId.ToString()));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            Expires = DateTime.UtcNow.AddHours(_settings.ExpirationHours),
            SigningCredentials = new SigningCredentials(Key(), SecurityAlgorithms.HmacSha256Signature),
        };
        var handler = new JwtSecurityTokenHandler();
        return handler.WriteToken(handler.CreateToken(descriptor));
    }

    public AuthModel? ValidateToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        try
        {
            var principal = new JwtSecurityTokenHandler().ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _settings.Issuer,
                ValidateAudience = true,
                ValidAudience = _settings.Audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = Key(),
                ClockSkew = TimeSpan.Zero,
            }, out _);
            string? id = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            string? name = principal.FindFirst(ClaimTypes.Name)?.Value;
            string? role = principal.FindFirst(ClaimTypes.Role)?.Value;
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(name) || string.IsNullOrEmpty(role)) return null;
            return new AuthModel
            {
                Id = Guid.Parse(id),
                Name = name,
                Role = Roles.Normalize(role),
                MemberId = Guid.TryParse(principal.FindFirst("memberId")?.Value, out Guid m) ? m : null,
            };
        }
        catch { return null; }
    }
}
