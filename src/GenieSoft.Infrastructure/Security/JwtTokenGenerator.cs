using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace GenieSoft.Infrastructure.Security;

public sealed class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtOptions _options;

    public JwtTokenGenerator(IOptions<JwtOptions> options) => _options = options.Value;

    public string GenererToken(Utilisateur utilisateur, IReadOnlyList<string> permissions)
    {
        var cle = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.CleSecrete));
        var identifiants = new SigningCredentials(cle, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, utilisateur.Id.ToString()),
            new("etablissement_id", utilisateur.EtablissementId.ToString()),
            new(RevendicationsJeton.TamponSecurite, utilisateur.TamponSecurite.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange(permissions.Select(p => new Claim("permission", p)));

        var token = new JwtSecurityToken(
            issuer: _options.Emetteur,
            audience: _options.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(_options.DureeValiditeHeures),
            signingCredentials: identifiants);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
