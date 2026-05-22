using BackPichangeo.DTOs;
using BackPichangeo.Entity;
using BackPichangeo.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BackPichangeo.Controllers
{
    [ApiController]
    [Route("api/teams")]
    [Authorize]
    public class teamsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public teamsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private long? getUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return long.TryParse(value, out var id) ? id : null;
        }

        private string? getUserRole() =>
            User.FindFirstValue(ClaimTypes.Role);

        private bool isAdmin() => getUserRole() == "admin";
        private bool isClient() => getUserRole() == "client";

        // Verifica que el usuario sea líder del equipo dado
        private async Task<teamMember?> getLeaderMemberAsync(long userId, int teamId)
        {
            return await _context.TeamMembers
                .Include(tm => tm.SoccerTeam)
                .FirstOrDefaultAsync(tm =>
                    tm.UserId == userId &&
                    tm.TeamId == teamId &&
                    tm.Role == "leader" &&
                    tm.Status == true &&
                    tm.SoccerTeam.status == true);
        }

        // ── Mapeos ───────────────────────────────────────────────────────────

        private static teamMemberResponseDto toMemberResponse(teamMember tm) => new(
            memberId: tm.Id,
            userId: tm.UserId,
            displayName: tm.UserId == null
                             ? (tm.ExternalName ?? "Invitado")
                             : (tm.User?.name ?? "Usuario"),
            role: tm.Role,
            status: tm.Status,
            isGhost: tm.UserId == null,
            joinedAt: tm.JoinedAt
        );

        private static teamResponseDto toTeamResponse(soccerTeam t)
        {
            var leader = t.members?.FirstOrDefault(m => m.Role == "leader" && m.Status);
            var active = t.members?.Where(m => m.Status).ToList() ?? [];
            var ratings = t.ratingsReceived?.ToList() ?? [];

            return new teamResponseDto(
                id: t.Id,
                teamName: t.teamName,
                status: t.status,
                createdAt: t.createdAt,
                leaderName: leader?.User?.name ?? "Sin líder",
                memberCount: active.Count,
                averageStars: ratings.Count > 0
                                  ? Math.Round(ratings.Average(r => r.stars), 1)
                                  : 0
            );
        }

        private static teamDetailResponseDto toTeamDetailResponse(soccerTeam t)
        {
            var leader = t.members?.FirstOrDefault(m => m.Role == "leader" && m.Status);
            var active = t.members?.Where(m => m.Status).ToList() ?? [];
            var ratings = t.ratingsReceived?.ToList() ?? [];

            return new teamDetailResponseDto(
                id: t.Id,
                teamName: t.teamName,
                status: t.status,
                createdAt: t.createdAt,
                leaderName: leader?.User?.name ?? "Sin líder",
                memberCount: active.Count,
                averageStars: ratings.Count > 0
                                  ? Math.Round(ratings.Average(r => r.stars), 1)
                                  : 0,
                members: active.Select(toMemberResponse)
            );
        }

        private IQueryable<soccerTeam> teamQuery() =>
            _context.SoccerTeams
                .Include(t => t.members)
                    .ThenInclude(m => m.User)
                .Include(t => t.ratingsReceived);

        // ════════════════════════════════════════════════════════════════════
        // EQUIPO — CRUD
        // Solo CLIENT puede crear, editar y eliminar su propio equipo
        // ADMIN puede ver todos los equipos pero NO crear ni modificar
        // ════════════════════════════════════════════════════════════════════

        // POST /api/teams — solo client
        [HttpPost]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> createTeam(createTeamDto request)
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var alreadyLeader = await _context.TeamMembers
                .AnyAsync(tm =>
                    tm.UserId == userId &&
                    tm.Role == "leader" &&
                    tm.Status == true &&
                    tm.SoccerTeam.status == true);

            if (alreadyLeader)
                return Conflict("Ya eres líder de un equipo activo. No puedes crear otro.");

            var team = new soccerTeam
            {
                teamName = request.teamName,
                status = true,
                createdAt = DateTime.UtcNow
            };

            _context.SoccerTeams.Add(team);
            await _context.SaveChangesAsync();

            // El cliente que crea el equipo es automáticamente el líder
            var leader = new teamMember
            {
                TeamId = team.Id,
                UserId = userId,
                Role = "leader",
                Status = true,
                JoinedAt = DateTime.UtcNow
            };

            _context.TeamMembers.Add(leader);
            await _context.SaveChangesAsync();

            var created = await teamQuery().FirstAsync(t => t.Id == team.Id);
            return CreatedAtAction(nameof(getTeamById),
                new { id = team.Id }, toTeamDetailResponse(created));
        }

        // GET /api/teams — client y admin pueden ver
        [HttpGet]
        public async Task<IActionResult> getAllTeams()
        {
            var teams = await teamQuery()
                .Where(t => t.status == true)
                .OrderBy(t => t.teamName)
                .ToListAsync();

            return Ok(teams.Select(toTeamResponse));
        }

        // GET /api/teams/all — admin ve también los equipos desactivados
        [HttpGet("all")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> getAllTeamsAdmin()
        {
            var teams = await teamQuery()
                .OrderBy(t => t.teamName)
                .ToListAsync();

            return Ok(teams.Select(toTeamResponse));
        }

        // GET /api/teams/{id} — client y admin
        [HttpGet("{id:int}")]
        public async Task<IActionResult> getTeamById(int id)
        {
            var team = await teamQuery().FirstOrDefaultAsync(t => t.Id == id);
            if (team == null) return NotFound("Equipo no encontrado.");

            return Ok(toTeamDetailResponse(team));
        }

        // PUT /api/teams/{id} — solo el líder del equipo (client)
        [HttpPut("{id:int}")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> updateTeam(int id, updateTeamDto request)
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var leaderMember = await getLeaderMemberAsync(userId.Value, id);
            if (leaderMember == null)
                return Forbid();

            leaderMember.SoccerTeam.teamName = request.teamName;
            await _context.SaveChangesAsync();

            var updated = await teamQuery().FirstAsync(t => t.Id == id);
            return Ok(toTeamDetailResponse(updated));
        }

        // DELETE /api/teams/{id} — solo el líder desactiva (client)
        // El admin NO puede eliminar equipos directamente, solo el líder
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> deactivateTeam(int id)
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var leaderMember = await getLeaderMemberAsync(userId.Value, id);
            if (leaderMember == null) return Forbid();

            leaderMember.SoccerTeam.status = false;

            var activeMembers = await _context.TeamMembers
                .Where(tm => tm.TeamId == id && tm.Status == true)
                .ToListAsync();

            foreach (var m in activeMembers)
                m.Status = false;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // ════════════════════════════════════════════════════════════════════
        // MIEMBROS
        // Solo el líder (client) puede agregar y expulsar miembros
        // Cualquier miembro (client) puede salirse voluntariamente
        // Admin puede ver miembros pero NO agregar ni expulsar
        // ════════════════════════════════════════════════════════════════════

        // GET /api/teams/{id}/members — client y admin
        [HttpGet("{id:int}/members")]
        public async Task<IActionResult> getMembers(int id)
        {
            var exists = await _context.SoccerTeams.AnyAsync(t => t.Id == id);
            if (!exists) return NotFound("Equipo no encontrado.");

            var members = await _context.TeamMembers
                .Include(tm => tm.User)
                .Where(tm => tm.TeamId == id && tm.Status == true)
                .ToListAsync();

            return Ok(members.Select(toMemberResponse));
        }

        // POST /api/teams/{id}/members/real — cliente existente [solo líder]
        [HttpPost("{id:int}/members/real")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> addRealMember(int id, addRealMemberDto request)
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var leaderMember = await getLeaderMemberAsync(userId.Value, id);
            if (leaderMember == null) return Forbid();

            if (request.userId == userId)
                return BadRequest("No puedes agregarte a ti mismo.");

            var targetUser = await _context.Users.FindAsync(request.userId);
            if (targetUser == null) return NotFound("Usuario no encontrado.");
            if (targetUser.role != "client")
                return BadRequest("Solo se pueden agregar usuarios con rol cliente.");

            var alreadyMember = await _context.TeamMembers
                .AnyAsync(tm =>
                    tm.TeamId == id &&
                    tm.UserId == request.userId &&
                    tm.Status == true);

            if (alreadyMember)
                return Conflict("El usuario ya es miembro activo de este equipo.");

            var member = new teamMember
            {
                TeamId = id,
                UserId = request.userId,
                Role = "player",
                Status = true,
                JoinedAt = DateTime.UtcNow
            };

            _context.TeamMembers.Add(member);
            await _context.SaveChangesAsync();

            member.User = targetUser;
            return Ok(toMemberResponse(member));
        }

        // POST /api/teams/{id}/members/ghost — sin cuenta [solo líder]
        [HttpPost("{id:int}/members/ghost")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> addGhostMember(int id, addGhostMemberDto request)
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var leaderMember = await getLeaderMemberAsync(userId.Value, id);
            if (leaderMember == null) return Forbid();

            if (string.IsNullOrWhiteSpace(request.externalName))
                return BadRequest("El nombre del miembro externo es obligatorio.");

            var ghost = new teamMember
            {
                TeamId = id,
                UserId = null,
                ExternalName = request.externalName.Trim(),
                Role = "player",
                Status = true,
                JoinedAt = DateTime.UtcNow
            };

            _context.TeamMembers.Add(ghost);
            await _context.SaveChangesAsync();

            return Ok(toMemberResponse(ghost));
        }

        // DELETE /api/teams/{id}/members/{memberId} — expulsar [solo líder]
        [HttpDelete("{id:int}/members/{memberId:long}")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> removeMember(int id, long memberId)
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var leaderMember = await getLeaderMemberAsync(userId.Value, id);
            if (leaderMember == null) return Forbid();

            var target = await _context.TeamMembers
                .FirstOrDefaultAsync(tm =>
                    tm.Id == memberId &&
                    tm.TeamId == id &&
                    tm.Status == true);

            if (target == null) return NotFound("Miembro no encontrado.");

            if (target.Role == "leader")
                return BadRequest("No puedes expulsarte a ti mismo. Transfiere el liderazgo primero.");

            target.Status = false;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // DELETE /api/teams/{id}/members/me — salirse voluntariamente [cualquier client]
        [HttpDelete("{id:int}/members/me")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> leaveTeam(int id)
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var member = await _context.TeamMembers
                .FirstOrDefaultAsync(tm =>
                    tm.TeamId == id &&
                    tm.UserId == userId &&
                    tm.Status == true);

            if (member == null) return NotFound("No eres miembro activo de este equipo.");

            if (member.Role == "leader")
                return BadRequest("Eres el líder. Transfiere el liderazgo antes de salirte.");

            member.Status = false;
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // PUT /api/teams/{id}/members/{memberId}/promote — transferir liderazgo [solo líder]
        [HttpPut("{id:int}/members/{memberId:long}/promote")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> promoteToLeader(int id, long memberId)
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var currentLeader = await getLeaderMemberAsync(userId.Value, id);
            if (currentLeader == null) return Forbid();

            var target = await _context.TeamMembers
                .Include(tm => tm.User)
                .FirstOrDefaultAsync(tm =>
                    tm.Id == memberId &&
                    tm.TeamId == id &&
                    tm.Status == true);

            if (target == null)
                return NotFound("Miembro no encontrado.");
            if (target.UserId == null)
                return BadRequest("No se puede promover a un miembro fantasma como líder.");
            if (target.Role == "leader")
                return BadRequest("Este miembro ya es líder.");

            currentLeader.Role = "player";
            target.Role = "leader";

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Liderazgo transferido correctamente.",
                newLeaderName = target.User?.name,
                newLeaderId = target.UserId
            });
        }
    }
}