using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BackPichangeo.Data;

namespace BackPichangeo.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles ="admin")] // 🔒 ¡ESTE ES EL CANDADO MÁGICO!
    public class UsersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/users
        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            // Traemos a los usuarios, pero sin la contraseña por seguridad
            var users = await _context.Users
                .Select(u => new { u.Id, u.username, u.name, u.email, u.role })
                .ToListAsync();

            return Ok(users);
        }
    }
}