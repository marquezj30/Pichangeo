using BackPichangeo.Data;
using BackPichangeo.DTOs;
using BackPichangeo.Entity;
using BackPichangeo.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;


namespace BackPichangeo.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ratingController : ControllerBase
    {

        private readonly ApplicationDbContext _context;
        private readonly ICommentFilterService _commentFilter;

        public ratingController(ApplicationDbContext context, ICommentFilterService commentFilter)
        {
            _context = context;
            _commentFilter = commentFilter;
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private long? getUserId()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return long.TryParse(claim, out var id) ? id : null;
        }

        private async Task<teamMember?> getMyLeaderMemberAsync(long userId)
        {
            return await _context.TeamMembers
                .FirstOrDefaultAsync(m =>
                    m.UserId == userId &&
                    m.Role == "leader" &&
                    m.Status == true);
        }

        private static ratingResponseDto toRatingResponse(teamRating r) => new(
            ratingId: r.Id,
            ratingTeamName: r.ratingTeam?.teamName ?? string.Empty,
            ratedTeamName: r.ratedTeam?.teamName ?? string.Empty,
            stars: r.stars,
            comment: r.comment,
            createdAt: r.createdAt
        );

        // ── POST /api/ratings  →  Calificar equipo  [client] ─────────────────

        [HttpPost]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> createRating(createRatingDto request)
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            // El que califica debe ser líder de un equipo activo
            var myLeader = await getMyLeaderMemberAsync(userId.Value);
            if (myLeader == null) return Forbid();

            var myTeamId = myLeader.TeamId;

            // Validar rango de estrellas
            if (request.stars < 1 || request.stars > 5)
                return BadRequest("Las estrellas deben estar entre 1 y 5.");

            // No puede calificarse a sí mismo
            if (myTeamId == request.ratedTeamId)
                return BadRequest("No puedes calificar a tu propio equipo.");

            // Verificar que existe un reto aceptado entre ambos equipos
            var challengeExists = await _context.TeamChallenges
                .AnyAsync(c =>
                    c.status == true &&
                    ((c.challengingTeamId == myTeamId && c.challengedTeamId == request.ratedTeamId) ||
                     (c.challengingTeamId == request.ratedTeamId && c.challengedTeamId == myTeamId)));

            if (!challengeExists)
                return BadRequest("Solo puedes calificar a un equipo con el que hayas tenido un reto aceptado.");

            // Un equipo solo puede calificar una vez al mismo equipo
            var alreadyRated = await _context.TeamRatings
                .AnyAsync(r => r.ratingTeamId == myTeamId && r.ratedTeamId == request.ratedTeamId);

            if (alreadyRated)
                return Conflict("Tu equipo ya calificó a este equipo.");

            // Filtro de comentario — Opción A: rechazar si contiene lenguaje inapropiado
            string? finalComment = request.comment?.Trim();

            if (!string.IsNullOrEmpty(finalComment))
            {
                if (_commentFilter.containsInappropriateContent(finalComment))
                    return BadRequest("El comentario contiene lenguaje inapropiado.");

                // Opción B (comentada): guardar sanitizado en lugar de rechazar
                // finalComment = _commentFilter.sanitizeComment(finalComment);
            }

            var rating = new teamRating
            {
                ratingTeamId = myTeamId,
                ratedTeamId = request.ratedTeamId,
                clientId = userId.Value,
                stars = request.stars,
                comment = finalComment,
                createdAt = DateTime.UtcNow
            };

            _context.TeamRatings.Add(rating);
            await _context.SaveChangesAsync();

            // Recargar con navegación para armar la respuesta
            var saved = await _context.TeamRatings
                .Include(r => r.ratingTeam)
                .Include(r => r.ratedTeam)
                .FirstAsync(r => r.Id == rating.Id);

            return CreatedAtAction(nameof(getTeamRatings),
                new { id = request.ratedTeamId },
                toRatingResponse(saved));
        }

        // ── GET /api/teams/{id}/ratings  →  Ver calificaciones  [client, admin] ──

        [HttpGet("/api/teams/{id:int}/ratings")]
        [Authorize(Roles = "client,admin")]
        public async Task<IActionResult> getTeamRatings(int id)
        {
            // Verificar que el equipo existe
            var teamExists = await _context.SoccerTeams
                .AnyAsync(t => t.Id == id);

            if (!teamExists)
                return NotFound("Equipo no encontrado.");

            var ratings = await _context.TeamRatings
                .Include(r => r.ratingTeam)
                .Include(r => r.ratedTeam)
                .Where(r => r.ratedTeamId == id)
                .OrderByDescending(r => r.createdAt)
                .ToListAsync();

            return Ok(ratings.Select(toRatingResponse));
        }

        // ── DELETE /api/ratings/{id}  →  Eliminar calificación  [admin] ──────

        [HttpDelete("{id:long}")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> deleteRating(long id)
        {
            var rating = await _context.TeamRatings.FindAsync(id);

            if (rating == null)
                return NotFound("Calificación no encontrada.");

            _context.TeamRatings.Remove(rating);
            await _context.SaveChangesAsync();

            return NoContent();
        }

    }
}
