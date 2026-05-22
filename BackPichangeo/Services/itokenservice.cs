using BackPichangeo.Entity;
using System.Security.Claims;

namespace BackPichangeo.Services
{
    public interface itokenservice
    {
        string GenerateAccessToken(user user);
        string GenerateRefreshToken();
        ClaimsPrincipal GetPrincipalFromExpiredToken(string token);
    }
}