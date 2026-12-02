using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface ITokenService
{
    Task<string> TokenUretAsync(ApplicationUser kullanici);
}

public class TokenService(IConfiguration config, UserManager<ApplicationUser> userManager) : ITokenService
{
    public async Task<string> TokenUretAsync(ApplicationUser kullanici)
    {
        // Token'ın içine kullanıcının Id'si, adı ve rolleri yazılır (claim)
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id),
            new(ClaimTypes.Name, kullanici.Email ?? kullanici.Id)
        };
        foreach (var rol in await userManager.GetRolesAsync(kullanici))
            claims.Add(new Claim(ClaimTypes.Role, rol));

        var anahtar = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var tanim = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = config["Jwt:Issuer"],
            Audience = config["Jwt:Audience"],
            Expires = DateTime.UtcNow.AddDays(7),
            SigningCredentials = new SigningCredentials(anahtar, SecurityAlgorithms.HmacSha256)
        };
        return new JsonWebTokenHandler().CreateToken(tanim);
    }
}