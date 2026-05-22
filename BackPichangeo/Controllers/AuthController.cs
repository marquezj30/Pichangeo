using BackPichangeo.Data;
using BackPichangeo.DTOs;
using BackPichangeo.Entity;
using BackPichangeo.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BackPichangeo.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly itokenservice _tokenService;
        private readonly IConfiguration _configuration;

        public AuthController(ApplicationDbContext context, itokenservice tokenService, IConfiguration configuration)
        {
            _context = context;
            _tokenService = tokenService;
            _configuration = configuration;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto request)
        {
            if (await _context.Users.AnyAsync(u => u.email == request.Email || u.username == request.Username))
                return BadRequest("El usuario o email ya existe.");

            // Usamos BCrypt para hashear la contraseña antes de guardarla
            var user = new user
            {
                username = request.Username,
                name = request.Name,
                email = request.Email,
                phone = request.Phone,
                passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                role = "client",
                status = "active"
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Usuario registrado exitosamente" });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto request)
        {
            var user = await _context.Users.SingleOrDefaultAsync(u => u.email == request.Email);

            // Verificamos si existe el usuario y si la contraseña coincide con el hash
            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.passwordHash))
                return Unauthorized("Credenciales inválidas");

            // Aquí usamos tu servicio para crear los tokens
            var accessToken = _tokenService.GenerateAccessToken(user);
            var refreshToken = _tokenService.GenerateRefreshToken();
            var days = Convert.ToDouble(_configuration["JwtSettings:RefreshTokenExpirationDays"]);

            // Guardamos el refresh token en la base de datos
            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(days);

            await _context.SaveChangesAsync();

            return Ok(new TokenDto(accessToken, refreshToken));
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh(TokenDto tokenDto)
        {
            var principal = _tokenService.GetPrincipalFromExpiredToken(tokenDto.AccessToken);
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null) return BadRequest("Token inválido");

            var user = await _context.Users.FindAsync(long.Parse(userId));

            // Validamos que el refresh token que nos mandan sea el mismo que está en la BD y no haya expirado
            if (user == null || user.RefreshToken != tokenDto.RefreshToken || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
                return BadRequest("Petición inválida o Refresh Token expirado. Vuelve a iniciar sesión.");

            var newAccessToken = _tokenService.GenerateAccessToken(user);
            var newRefreshToken = _tokenService.GenerateRefreshToken();
            var days = Convert.ToDouble(_configuration["JwtSettings:RefreshTokenExpirationDays"]);

            user.RefreshToken = newRefreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(days);

            await _context.SaveChangesAsync();

            return Ok(new TokenDto(newAccessToken, newRefreshToken));
        }
    }
}