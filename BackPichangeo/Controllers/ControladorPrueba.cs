using BackPichangeo.Data;
using BackPichangeo.Entity;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackPichangeo.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ControladorPrueba:ControllerBase
    {

        private readonly ApplicationDbContext context;
        public ControladorPrueba(ApplicationDbContext context)
        {
            this.context = context;
        }

        [HttpGet]
        public async Task<IEnumerable<user>> Get()
        {
            return await context.Users.ToListAsync();
            
        }
    }
}
