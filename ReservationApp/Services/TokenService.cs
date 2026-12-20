using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using ReservationApp.Dtos;

namespace ReservationApp.Services;

public class TokenService
{
    private readonly IConfiguration _config;

    public TokenService(IConfiguration config)
    {
        _config = config;
    }

    public AuthReponseDto CreerToken(IdentityUser utilisateur, IList<string> roles)
    {
        // Les informations (claims) écrites dans le badge
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, utilisateur.Id),
            new Claim(ClaimTypes.Email, utilisateur.Email ?? string.Empty)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var cle = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var expire = DateTime.UtcNow.AddMinutes(_config.GetValue<int>("Jwt:DureeMinutes", 120));

        var descripteur = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = _config["Jwt:Issuer"],
            Audience = _config["Jwt:Audience"],
            Expires = expire,
            SigningCredentials = new SigningCredentials(cle, SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descripteur);

        return new AuthReponseDto
        {
            Token = token,
            ExpireLe = expire,
            Email = utilisateur.Email ?? string.Empty,
            Roles = roles.ToList()
        };
    }
}