using BackPichangeo.Data;
using BackPichangeo.DTOs;
using BackPichangeo.Entity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Claims;

namespace BackPichangeo.Controllers
{
    [Route("api/courts")]
    [ApiController]
    public class CourtsController : ControllerBase
    {
        private static readonly string[] ActiveBookingStatuses = ["pending", "approved"];
        private readonly ApplicationDbContext _context;

        public CourtsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> CreateCourt(CreateCourtDto request)
        {
            var adminId = GetUserId();
            if (adminId == null) return Unauthorized("Token inválido.");

            var court = new court
            {
                userId = adminId.Value,
                number = request.Number,
                description = request.Description,
                surfaceType = request.SurfaceType,
                playerCapacity = request.PlayerCapacity,
                address = request.Address,
                gps = request.Gps,
                photoUrl = request.PhotoUrl,
                status = true,
                createdAt = DateTime.UtcNow,
                updatedAt = DateTime.UtcNow
            };

            _context.Courts.Add(court);
            await _context.SaveChangesAsync();

            await _context.Entry(court).Reference(c => c.user).LoadAsync();
            return CreatedAtAction(nameof(GetCourtById), new { id = court.Id }, ToCourtResponse(court));
        }

        [HttpGet]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> GetCourts()
        {
            var courts = await _context.Courts
                .Include(c => c.user)
                .Select(c => ToCourtResponse(c))
                .ToListAsync();

            return Ok(courts);
        }

        [HttpGet("{id:long}")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> GetCourtById(long id)
        {
            var court = await _context.Courts
                .Include(c => c.user)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (court == null) return NotFound("Cancha no encontrada.");

            return Ok(ToCourtResponse(court));
        }

        [HttpPut("{id:long}")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> UpdateCourt(long id, UpdateCourtDto request)
        {
            var court = await _context.Courts
                .Include(c => c.user)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (court == null) return NotFound("Cancha no encontrada.");

            court.number = request.Number;
            court.description = request.Description;
            court.surfaceType = request.SurfaceType;
            court.playerCapacity = request.PlayerCapacity;
            court.address = request.Address;
            court.gps = request.Gps;
            court.photoUrl = request.PhotoUrl;
            court.updatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(ToCourtResponse(court));
        }

        [HttpDelete("{id:long}")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> DeactivateCourt(long id)
        {
            var court = await _context.Courts
                .Include(c => c.user)
                .Include(c => c.schedules)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (court == null) return NotFound("Cancha no encontrada.");

            court.status = false;
            court.updatedAt = DateTime.UtcNow;

            foreach (var schedule in court.schedules)
            {
                schedule.Available = false;
                schedule.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return Ok(ToCourtResponse(court));
        }

        [HttpGet("available")]
        [Authorize]
        public async Task<IActionResult> GetAvailableSchedules([FromQuery] DateTime? bookingDate, [FromQuery] int? dayOfWeek)
        {
            return Ok(await GetAvailableScheduleDtos(null, bookingDate, dayOfWeek));
        }

        [HttpGet("{courtId:long}/available")]
        [Authorize]
        public async Task<IActionResult> GetAvailableSchedulesByCourt(long courtId, [FromQuery] DateTime? bookingDate, [FromQuery] int? dayOfWeek)
        {
            var courtExists = await _context.Courts.AnyAsync(c => c.Id == courtId);
            if (!courtExists) return NotFound("Cancha no encontrada.");

            return Ok(await GetAvailableScheduleDtos(courtId, bookingDate, dayOfWeek));
        }

        private async Task<List<AvailableScheduleDto>> GetAvailableScheduleDtos(long? courtId, DateTime? bookingDate, int? dayOfWeek)
        {
            var targetDate = (bookingDate ?? DateTime.UtcNow).Date;
            var targetDay = dayOfWeek ?? (int)targetDate.DayOfWeek;

            var query = _context.CourtSchedules
                .Include(cs => cs.Court)
                    .ThenInclude(c => c.user)
                .Where(cs => cs.Available && cs.Court.status && cs.DayOfWeek == targetDay);

            if (courtId.HasValue)
            {
                query = query.Where(cs => cs.CourtId == courtId.Value);
            }

            var schedules = await query
                .OrderBy(cs => cs.Court.number)
                .ThenBy(cs => cs.StartTime)
                .ToListAsync();

            var scheduleIds = schedules.Select(cs => cs.Id).ToList();
            var reservedScheduleIds = await _context.Bookings
                .Where(b => scheduleIds.Contains(b.courtScheduleId)
                    && b.bookingDate.Date == targetDate
                    && ActiveBookingStatuses.Contains(b.status))
                .Select(b => b.courtScheduleId)
                .Distinct()
                .ToListAsync();

            return schedules
                .Where(cs => !reservedScheduleIds.Contains(cs.Id))
                .Select(ToAvailableScheduleResponse)
                .ToList();
        }

        private long? GetUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return long.TryParse(value, out var userId) ? userId : null;
        }

        private static CourtResponseDto ToCourtResponse(court court)
        {
            return new CourtResponseDto(
                court.Id,
                court.userId,
                court.user.name,
                court.number,
                court.description,
                court.surfaceType,
                court.playerCapacity,
                court.status,
                court.photoUrl,
                court.gps,
                court.address,
                court.stars,
                court.comments,
                court.createdAt,
                court.updatedAt
            );
        }

        private static AvailableScheduleDto ToAvailableScheduleResponse(courtschedule schedule)
        {
            var hours = (decimal)(schedule.EndTime - schedule.StartTime).TotalHours;
            var totalCost = schedule.CostPerHour * hours;

            return new AvailableScheduleDto(
                schedule.Id,
                schedule.CourtId,
                schedule.Court.number,
                schedule.Court.user.name,
                schedule.Court.description,
                schedule.Court.surfaceType,
                schedule.Court.playerCapacity,
                schedule.Court.address,
                schedule.DayOfWeek,
                schedule.StartTime.ToString("HH:mm", CultureInfo.InvariantCulture),
                schedule.EndTime.ToString("HH:mm", CultureInfo.InvariantCulture),
                schedule.CostPerHour,
                totalCost
            );
        }
    }
}
