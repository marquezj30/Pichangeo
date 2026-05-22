using BackPichangeo.Data;
using BackPichangeo.DTOs;
using BackPichangeo.Entity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BackPichangeo.Controllers
{
    [Route("api/courts/{courtId:long}/schedules")]
    [ApiController]
    [Authorize(Roles = "admin")]
    public class CourtSchedulesController : ControllerBase
    {
        private static readonly string[] ActiveBookingStatuses = ["pending", "approved"];
        private readonly ApplicationDbContext _context;

        public CourtSchedulesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> CreateSchedule(long courtId, CreateScheduleDto request)
        {
            var court = await _context.Courts.FirstOrDefaultAsync(c => c.Id == courtId);
            if (court == null) return NotFound("Cancha no encontrada.");

            var validationError = ValidateSchedule(request.DayOfWeek, request.StartTime, request.EndTime, request.CostPerHour);
            if (validationError != null) return BadRequest(validationError);

            if (await HasOverlappingSchedule(courtId, request.DayOfWeek, request.StartTime, request.EndTime))
                return Conflict("Ya existe un horario que se solapa para esa cancha, día y rango de horas.");

            var schedule = new courtschedule
            {
                CourtId = courtId,
                DayOfWeek = request.DayOfWeek,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                CostPerHour = request.CostPerHour,
                Available = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.CourtSchedules.Add(schedule);
            await _context.SaveChangesAsync();

            schedule.Court = court;
            return CreatedAtAction(nameof(GetSchedules), new { courtId }, ToScheduleResponse(schedule));
        }

        [HttpGet]
        public async Task<IActionResult> GetSchedules(long courtId)
        {
            var courtExists = await _context.Courts.AnyAsync(c => c.Id == courtId);
            if (!courtExists) return NotFound("Cancha no encontrada.");

            var schedules = await _context.CourtSchedules
                .Include(cs => cs.Court)
                .Where(cs => cs.CourtId == courtId)
                .OrderBy(cs => cs.DayOfWeek)
                .ThenBy(cs => cs.StartTime)
                .ToListAsync();

            return Ok(schedules.Select(ToScheduleResponse));
        }

        [HttpPut("{id:long}")]
        public async Task<IActionResult> UpdateSchedule(long courtId, long id, UpdateScheduleDto request)
        {
            var schedule = await _context.CourtSchedules
                .Include(cs => cs.Court)
                .FirstOrDefaultAsync(cs => cs.Id == id && cs.CourtId == courtId);

            if (schedule == null) return NotFound("Horario no encontrado.");

            var validationError = ValidateSchedule(request.DayOfWeek, request.StartTime, request.EndTime, request.CostPerHour);
            if (validationError != null) return BadRequest(validationError);

            if (await HasOverlappingSchedule(courtId, request.DayOfWeek, request.StartTime, request.EndTime, id))
                return Conflict("Ya existe un horario que se solapa para esa cancha, día y rango de horas.");

            schedule.DayOfWeek = request.DayOfWeek;
            schedule.StartTime = request.StartTime;
            schedule.EndTime = request.EndTime;
            schedule.CostPerHour = request.CostPerHour;
            schedule.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(ToScheduleResponse(schedule));
        }

        [HttpDelete("{id:long}")]
        public async Task<IActionResult> DeleteSchedule(long courtId, long id)
        {
            var schedule = await _context.CourtSchedules
                .Include(cs => cs.Court)
                .FirstOrDefaultAsync(cs => cs.Id == id && cs.CourtId == courtId);

            if (schedule == null) return NotFound("Horario no encontrado.");

            var hasActiveBookings = await _context.Bookings
                .AnyAsync(b => b.courtScheduleId == id && ActiveBookingStatuses.Contains(b.status));

            if (hasActiveBookings)
                return Conflict("No se puede eliminar un horario con reservas activas.");

            _context.CourtSchedules.Remove(schedule);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private async Task<bool> HasOverlappingSchedule(long courtId, int dayOfWeek, TimeOnly startTime, TimeOnly endTime, long? ignoredScheduleId = null)
        {
            return await _context.CourtSchedules.AnyAsync(cs =>
                cs.CourtId == courtId
                && cs.DayOfWeek == dayOfWeek
                && (!ignoredScheduleId.HasValue || cs.Id != ignoredScheduleId.Value)
                && cs.StartTime < endTime
                && startTime < cs.EndTime);
        }

        private static string? ValidateSchedule(int dayOfWeek, TimeOnly startTime, TimeOnly endTime, decimal costPerHour)
        {
            if (dayOfWeek < 0 || dayOfWeek > 6) return "DayOfWeek debe estar entre 0 y 6.";
            if (endTime <= startTime) return "EndTime debe ser mayor que StartTime.";
            if (costPerHour < 0) return "CostPerHour no puede ser negativo.";

            return null;
        }

        private static ScheduleResponseDto ToScheduleResponse(courtschedule schedule)
        {
            return new ScheduleResponseDto(
                schedule.Id,
                schedule.CourtId,
                schedule.Court.number,
                schedule.DayOfWeek,
                schedule.StartTime,
                schedule.EndTime,
                schedule.Available,
                schedule.CostPerHour,
                schedule.CreatedAt,
                schedule.UpdatedAt
            );
        }
    }
}
