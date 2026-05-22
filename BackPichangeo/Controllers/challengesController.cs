using BackPichangeo.Data;
using BackPichangeo.DTOs;
using BackPichangeo.Entity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Runtime.Intrinsics.X86;
using System.Security.Claims;

namespace BackPichangeo.Controllers
{
    [ApiController]
    [Route("api/challenges")]
    [Authorize]
    public class challengesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public challengesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private long? getUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return long.TryParse(value, out var id) ? id : null;
        }

        /// <summary>
        /// Devuelve el TeamMember con Role="leader" del userId dado, incluyendo el equipo.
        /// Retorna null si el usuario no es líder de ningún equipo activo.
        /// </summary>
        private async Task<teamMember?> getMyLeaderMemberAsync(long userId)
        {
            return await _context.TeamMembers
                .Include(tm => tm.SoccerTeam)
                .FirstOrDefaultAsync(tm =>
                    tm.UserId == userId &&
                    tm.Role == "leader" &&
                    tm.Status == true &&
                    tm.SoccerTeam.status == true);
        }

        /// <summary>
        /// Construye el DTO de respuesta de un reto dado su Id (incluye navigations).
        /// </summary>
        private async Task<challengeResponseDto?> buildChallengeResponseAsync(long challengeId)
        {
            var c = await _context.TeamChallenges
                .Include(x => x.challengingTeam)
                    .ThenInclude(t => t.members.Where(m => m.Role == "leader" && m.Status == true))
                        .ThenInclude(m => m.User)
                .Include(x => x.challengedTeam)
                .Include(x => x.courtSchedule)
                    .ThenInclude(cs => cs != null ? cs.Court : null)
                .Include(x => x.booking)
                .FirstOrDefaultAsync(x => x.Id == challengeId);

            if (c == null) return null;
            return toChallengeResponse(c);
        }

        private challengeResponseDto toChallengeResponse(teamChallenge c)
        {
            var leaderMember = c.challengingTeam.members
                .FirstOrDefault(m => m.Role == "leader" && m.Status == true);

            return new challengeResponseDto(
                ChallengeId: c.Id,
                ChallengingTeamId: c.challengingTeamId,
                ChallengingTeamName: c.challengingTeam.teamName,
                ChallengingLeaderName: leaderMember?.User?.name ?? "—",
                ChallengedTeamId: c.challengedTeamId,
                ChallengedTeamName: c.challengedTeam.teamName,
                Message: c.message,
                ProposedDateTime: c.proposedDateTime,
                Status: c.status,
                BookingId: c.bookingId,
                CourtNumber: c.courtSchedule?.Court?.number,
                StartTime: c.courtSchedule?.StartTime,
                EndTime: c.courtSchedule?.EndTime,
                CreatedAt: c.createdAt,
                ResponseDate: c.responseDate
            );
        }

        // ── Verificar si el horario ya tiene reserva activa en una fecha ─────
        // (misma lógica que BookingsController.HasActiveBooking)
        private async Task<bool> hasActiveBookingAsync(long courtScheduleId, DateTime date)
        {
            return await _context.Bookings
                .AnyAsync(b =>
                    b.courtScheduleId == courtScheduleId &&
                    b.bookingDate == date.Date &&
                    b.status != "cancelled");
        }

        // ── Endpoints ────────────────────────────────────────────────────────

        // POST /api/challenges  →  Enviar reto  [leader]
        [HttpPost]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> sendChallenge(createChallengeDto request)
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            // El que reta debe ser líder de un equipo activo
            var myLeader = await getMyLeaderMemberAsync(userId.Value);
            if (myLeader == null)
                return Forbid(); // no es líder de ningún equipo

            var myTeamId = myLeader.TeamId;

            // No puede retarse a sí mismo
            if (myTeamId == request.challengedTeamId)
                return BadRequest("No puedes retar a tu propio equipo.");

            // El equipo retado debe existir y estar activo
            var challengedTeam = await _context.SoccerTeams
                .FirstOrDefaultAsync(t => t.Id == request.challengedTeamId && t.status == true);
            if (challengedTeam == null)
                return NotFound("El equipo retado no existe o está inactivo.");

            // Reto interno requiere fecha propuesta
            if (!request.isExternal && request.proposedDateTime == null)
                return BadRequest("Un reto interno debe incluir una fecha y hora propuesta.");

            // CourtScheduleId válido si viene
            if (request.courtScheduleId.HasValue)
            {
                var scheduleExists = await _context.CourtSchedules
                    .AnyAsync(cs => cs.Id == request.courtScheduleId.Value && cs.Available);
                if (!scheduleExists)
                    return NotFound("El horario propuesto no existe o no está disponible.");
            }

            var challenge = new teamChallenge
            {
                challengingTeamId = myTeamId,
                challengedTeamId = request.challengedTeamId,
                message = request.message?.Trim(),
                proposedDateTime = request.proposedDateTime,
                proposedDate = request.proposedDateTime ?? DateTime.UtcNow,
                courtScheduleId = request.courtScheduleId,
                status = false,
                createdAt = DateTime.UtcNow
            };

            _context.TeamChallenges.Add(challenge);
            await _context.SaveChangesAsync();

            var response = await buildChallengeResponseAsync(challenge.Id);
            return CreatedAtAction(nameof(getChallenge), new { id = challenge.Id }, response);
        }

        // GET /api/challenges/{id}  →  Ver un reto  [leader]
        [HttpGet("{id:long}")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> getChallenge(long id)
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var myLeader = await getMyLeaderMemberAsync(userId.Value);
            if (myLeader == null) return Forbid();

            var myTeamId = myLeader.TeamId;

            var c = await _context.TeamChallenges
                .Include(x => x.challengingTeam)
                    .ThenInclude(t => t.members.Where(m => m.Role == "leader" && m.Status == true))
                        .ThenInclude(m => m.User)
                .Include(x => x.challengedTeam)
                .Include(x => x.courtSchedule)
                    .ThenInclude(cs => cs != null ? cs.Court : null)
                .Include(x => x.booking)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (c == null) return NotFound("Reto no encontrado.");

            // Solo involucrados pueden verlo
            if (c.challengingTeamId != myTeamId && c.challengedTeamId != myTeamId)
                return Forbid();

            return Ok(toChallengeResponse(c));
        }

        // GET /api/challenges/received  →  Retos recibidos  [leader]
        [HttpGet("received")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> getReceivedChallenges()
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var myLeader = await getMyLeaderMemberAsync(userId.Value);
            if (myLeader == null) return Forbid();

            var challenges = await _context.TeamChallenges
                .Include(x => x.challengingTeam)
                    .ThenInclude(t => t.members.Where(m => m.Role == "leader" && m.Status == true))
                        .ThenInclude(m => m.User)
                .Include(x => x.challengedTeam)
                .Include(x => x.courtSchedule)
                    .ThenInclude(cs => cs != null ? cs.Court : null)
                .Include(x => x.booking)
                .Where(x => x.challengedTeamId == myLeader.TeamId)
                .OrderByDescending(x => x.createdAt)
                .ToListAsync();

            return Ok(challenges.Select(toChallengeResponse));
        }

        // GET /api/challenges/sent  →  Retos enviados  [leader]
        [HttpGet("sent")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> getSentChallenges()
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var myLeader = await getMyLeaderMemberAsync(userId.Value);
            if (myLeader == null) return Forbid();

            var challenges = await _context.TeamChallenges
                .Include(x => x.challengingTeam)
                    .ThenInclude(t => t.members.Where(m => m.Role == "leader" && m.Status == true))
                        .ThenInclude(m => m.User)
                .Include(x => x.challengedTeam)
                .Include(x => x.courtSchedule)
                    .ThenInclude(cs => cs != null ? cs.Court : null)
                .Include(x => x.booking)
                .Where(x => x.challengingTeamId == myLeader.TeamId)
                .OrderByDescending(x => x.createdAt)
                .ToListAsync();

            return Ok(challenges.Select(toChallengeResponse));
        }

        // PUT /api/challenges/{id}/accept  →  Aceptar reto  [leader retado]
        [HttpPut("{id:long}/accept")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> acceptChallenge(long id)
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var myLeader = await getMyLeaderMemberAsync(userId.Value);
            if (myLeader == null) return Forbid();

            var challenge = await _context.TeamChallenges
                .Include(x => x.challengingTeam)
                    .ThenInclude(t => t.members.Where(m => m.Role == "leader" && m.Status == true))
                        .ThenInclude(m => m.User)
                .Include(x => x.challengedTeam)
                .Include(x => x.courtSchedule)
                    .ThenInclude(cs => cs != null ? cs.Court : null)
                .Include(x => x.booking)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (challenge == null) return NotFound("Reto no encontrado.");

            // Solo el líder del equipo retado puede aceptar
            if (challenge.challengedTeamId != myLeader.TeamId)
                return Forbid();

            if (challenge.status)
                return Conflict("El reto ya fue aceptado.");

            challenge.status = true;
            challenge.responseDate = DateTime.UtcNow;

            string? warningMessage = null;

            // Si hay horario propuesto → intentar crear reserva automática
            if (challenge.courtScheduleId.HasValue && challenge.courtSchedule != null)
            {
                var bookingDate = DateTime.UtcNow.Date;

                var scheduleAvailable =
                    challenge.courtSchedule.Available &&
                    challenge.courtSchedule.Court?.status == true;

                if (!scheduleAvailable || await hasActiveBookingAsync(challenge.courtScheduleId.Value, bookingDate))
                {
                    // Acepta el reto pero avisa que el horario ya no está libre
                    warningMessage = "Reto aceptado, pero el horario propuesto ya no está disponible. Deben acordar otro horario.";
                }
                else
                {
                    // Calcular monto igual que BookingsController
                    var schedule = challenge.courtSchedule;
                    var hours = (schedule.EndTime - schedule.StartTime).TotalHours;
                    var totalAmount = (decimal)hours * schedule.CostPerHour;

                    var newBooking = new booking
                    {
                        userId = userId.Value,          // líder retado
                        courtScheduleId = schedule.Id,
                        bookingDate = bookingDate,
                        totalAmount = totalAmount,
                        advance = totalAmount * 0.50m,
                        status = "pending",
                        bookingCode = $"RES-{Guid.NewGuid().ToString("N")[..8].ToUpper()}",
                        lostAdvance = false,
                        createdAt = DateTime.UtcNow,
                        updatedAt = DateTime.UtcNow
                    };

                    _context.Bookings.Add(newBooking);
                    _context.BookingHistories.Add(new bookingHistory
                    {
                        booking = newBooking,
                        action = "BOOKING_CREATED",
                        previousStatus = null,
                        newStatus = "pending",
                        description = "Reserva creada automáticamente al aceptar un reto.",
                        actionDate = DateTime.UtcNow
                    });

                    await _context.SaveChangesAsync();

                    challenge.bookingId = newBooking.Id;
                }
            }

            await _context.SaveChangesAsync();

            // Recargar navigations para el DTO de respuesta
            await _context.Entry(challenge)
                .Reference(x => x.booking)
                .LoadAsync();

            var result = toChallengeResponse(challenge);

            if (warningMessage != null)
                return Ok(new { challenge = result, warning = warningMessage });

            return Ok(result);
        }

        // PUT /api/challenges/{id}/reject  →  Rechazar reto  [leader retado]
        [HttpPut("{id:long}/reject")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> rejectChallenge(long id)
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var myLeader = await getMyLeaderMemberAsync(userId.Value);
            if (myLeader == null) return Forbid();

            var challenge = await _context.TeamChallenges
                .Include(x => x.challengingTeam)
                    .ThenInclude(t => t.members.Where(m => m.Role == "leader" && m.Status == true))
                        .ThenInclude(m => m.User)
                .Include(x => x.challengedTeam)
                .Include(x => x.courtSchedule)
                    .ThenInclude(cs => cs != null ? cs.Court : null)
                .Include(x => x.booking)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (challenge == null) return NotFound("Reto no encontrado.");

            if (challenge.challengedTeamId != myLeader.TeamId)
                return Forbid();

            if (challenge.status)
                return Conflict("No puedes rechazar un reto ya aceptado.");

            // status = false ya es el valor por defecto (pending/rejected)
            // Registramos la fecha de respuesta para diferenciarlo de "pendiente"
            challenge.responseDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return Ok(toChallengeResponse(challenge));
        }

        // POST /api/challenges/{id}/booking  →  Crear reserva manualmente  [cualquier líder involucrado]
        [HttpPost("{id:long}/booking")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> createChallengeBooking(long id, createChallengeBookingDto request)
        {
            var userId = getUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var myLeader = await getMyLeaderMemberAsync(userId.Value);
            if (myLeader == null) return Forbid();

            var challenge = await _context.TeamChallenges
                .Include(x => x.challengingTeam)
                    .ThenInclude(t => t.members.Where(m => m.Role == "leader" && m.Status == true))
                        .ThenInclude(m => m.User)
                .Include(x => x.challengedTeam)
                .Include(x => x.courtSchedule)
                    .ThenInclude(cs => cs != null ? cs.Court : null)
                .Include(x => x.booking)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (challenge == null) return NotFound("Reto no encontrado.");

            var myTeamId = myLeader.TeamId;
            if (challenge.challengingTeamId != myTeamId && challenge.challengedTeamId != myTeamId)
                return Forbid();

            if (!challenge.status)
                return Conflict("El reto debe estar aceptado antes de crear una reserva.");

            if (challenge.bookingId.HasValue)
                return Conflict("Este reto ya tiene una reserva vinculada.");

            var schedule = await _context.CourtSchedules
                .Include(cs => cs.Court)
                .FirstOrDefaultAsync(cs => cs.Id == request.courtScheduleId);

            if (schedule == null) return NotFound("Horario no encontrado.");
            if (!schedule.Available || !schedule.Court.status)
                return Conflict("El horario no está disponible.");

            if (request.bookingDate.DayOfWeek != (DayOfWeek)schedule.DayOfWeek)
                return BadRequest("La fecha de reserva no corresponde al día del horario.");

            if (await hasActiveBookingAsync(request.courtScheduleId, request.bookingDate.Date))
                return Conflict("El horario ya está ocupado para esa fecha.");

            var hours = (schedule.EndTime - schedule.StartTime).TotalHours;
            var totalAmount = (decimal)hours * schedule.CostPerHour;

            var newBooking = new booking
            {
                userId = userId.Value,
                courtScheduleId = schedule.Id,
                bookingDate = request.bookingDate.Date,
                totalAmount = totalAmount,
                advance = totalAmount * 0.50m,
                status = "pending",
                bookingCode = $"RES-{Guid.NewGuid().ToString("N")[..8].ToUpper()}",
                lostAdvance = false,
                createdAt = DateTime.UtcNow,
                updatedAt = DateTime.UtcNow
            };

            _context.Bookings.Add(newBooking);
            _context.BookingHistories.Add(new bookingHistory
            {
                booking = newBooking,
                action = "BOOKING_CREATED",
                previousStatus = null,
                newStatus = "pending",
                description = "Reserva creada manualmente desde un reto aceptado.",
                actionDate = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            challenge.bookingId = newBooking.Id;
            challenge.courtScheduleId = schedule.Id;
            await _context.SaveChangesAsync();

            await _context.Entry(challenge).Reference(x => x.booking).LoadAsync();
            await _context.Entry(challenge).Reference(x => x.courtSchedule)
                .Query().Include(cs => cs.Court).LoadAsync();

            return Ok(toChallengeResponse(challenge));
        }
    }
}