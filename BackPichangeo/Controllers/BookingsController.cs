using BackPichangeo.Data;
using BackPichangeo.DTOs;
using BackPichangeo.Entity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BackPichangeo.Controllers
{
    [Route("api/bookings")]
    [ApiController]
    public class BookingsController : ControllerBase
    {
        private static readonly string[] ActiveBookingStatuses = ["pending", "approved"];
        private readonly ApplicationDbContext _context;

        public BookingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> CreateBooking(CreateBookingDto request)
        {
            var clientId = GetUserId();
            if (clientId == null) return Unauthorized("Token inválido.");

            var schedule = await _context.CourtSchedules
                .Include(cs => cs.Court)
                    .ThenInclude(c => c.user)
                .FirstOrDefaultAsync(cs => cs.Id == request.CourtScheduleId);

            if (schedule == null) return NotFound("Horario no encontrado.");
            if (!schedule.Available || !schedule.Court.status) return Conflict("El horario no está disponible.");
            if (request.BookingDate.DayOfWeek != (DayOfWeek)schedule.DayOfWeek)
                return BadRequest("La fecha de reserva no corresponde al día del horario seleccionado.");

            if (await HasActiveBooking(request.CourtScheduleId, request.BookingDate.Date))
                return Conflict("El horario ya está ocupado para esa fecha.");

            var totalAmount = CalculateScheduleTotal(schedule);
            var booking = new booking
            {
                userId = clientId.Value,
                courtScheduleId = schedule.Id,
                bookingDate = request.BookingDate.Date,
                totalAmount = totalAmount,
                advance = totalAmount * 0.50m,
                status = "pending",
                bookingCode = $"RES-{Guid.NewGuid().ToString("N")[..8].ToUpper()}",
                lostAdvance = false,
                createdAt = DateTime.UtcNow,
                updatedAt = DateTime.UtcNow
            };

            _context.Bookings.Add(booking);
            _context.BookingHistories.Add(new bookingHistory
            {
                booking = booking,
                action = "BOOKING_CREATED",
                previousStatus = null,
                newStatus = "pending",
                description = "Reserva creada por el cliente.",
                actionDate = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            booking.courtSchedule = schedule;
            return CreatedAtAction(nameof(GetBookingById), new { id = booking.Id }, ToBookingResponse(booking));
        }

        [HttpGet("my")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> GetMyBookings()
        {
            var clientId = GetUserId();
            if (clientId == null) return Unauthorized("Token inválido.");

            var bookings = await BookingQuery()
                .Where(b => b.userId == clientId.Value)
                .OrderByDescending(b => b.createdAt)
                .ToListAsync();

            return Ok(bookings.Select(ToBookingResponse));
        }

        [HttpGet("{id:long}")]
        [Authorize(Roles = "client,admin")]
        public async Task<IActionResult> GetBookingById(long id)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var booking = await BookingQuery().FirstOrDefaultAsync(b => b.Id == id);
            if (booking == null) return NotFound("Reserva no encontrada.");

            if (IsClient() && booking.userId != userId.Value)
                return Forbid();

            return Ok(ToBookingResponse(booking));
        }

        [HttpGet]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> GetBookings()
        {
            var bookings = await BookingQuery()
                .OrderByDescending(b => b.createdAt)
                .ToListAsync();

            return Ok(bookings.Select(ToBookingResponse));
        }

        [HttpPut("{id:long}/cancel")]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> CancelBooking(long id)
        {
            var clientId = GetUserId();
            if (clientId == null) return Unauthorized("Token inválido.");

            var booking = await BookingQuery().FirstOrDefaultAsync(b => b.Id == id);
            if (booking == null) return NotFound("Reserva no encontrada.");
            if (booking.userId != clientId.Value) return Forbid();
            if (booking.status == "cancelled") return Conflict("La reserva ya está cancelada.");

            var previousStatus = booking.status;
            var reservationStart = booking.bookingDate.Date.Add(booking.courtSchedule.StartTime.ToTimeSpan());
            var hoursUntilReservation = (reservationStart - DateTime.UtcNow).TotalHours;
            var lostAdvance = hoursUntilReservation < 4;

            booking.status = "cancelled";
            booking.lostAdvance = lostAdvance;
            booking.cancellationDate = DateTime.UtcNow;
            booking.updatedAt = DateTime.UtcNow;
            booking.courtSchedule.Available = true;
            booking.courtSchedule.UpdatedAt = DateTime.UtcNow;

            _context.BookingHistories.Add(new bookingHistory
            {
                bookingId = booking.Id,
                action = "BOOKING_CANCELLED",
                previousStatus = previousStatus,
                newStatus = "cancelled",
                description = lostAdvance
                    ? "Reserva cancelada con menos de 4 horas de anticipación. El cliente pierde el adelanto."
                    : "Reserva cancelada con 4 horas o más de anticipación. Corresponde devolver el adelanto.",
                actionDate = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            return Ok(ToBookingResponse(booking));
        }

        private IQueryable<booking> BookingQuery()
        {
            return _context.Bookings
                .Include(b => b.User)
                .Include(b => b.courtSchedule)
                    .ThenInclude(cs => cs.Court)
                    .ThenInclude(c => c.user);
        }

        private async Task<bool> HasActiveBooking(long courtScheduleId, DateTime bookingDate)
        {
            return await _context.Bookings.AnyAsync(b =>
                b.courtScheduleId == courtScheduleId
                && b.bookingDate.Date == bookingDate.Date
                && ActiveBookingStatuses.Contains(b.status));
        }

        private long? GetUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return long.TryParse(value, out var userId) ? userId : null;
        }

        private bool IsClient()
        {
            return User.IsInRole("client");
        }

        private static decimal CalculateScheduleTotal(courtschedule schedule)
        {
            var hours = (decimal)(schedule.EndTime - schedule.StartTime).TotalHours;
            return schedule.CostPerHour * hours;
        }

        private static BookingResponseDto ToBookingResponse(booking booking)
        {
            return new BookingResponseDto(
                booking.Id,
                booking.bookingCode,
                booking.courtSchedule.Court.number,
                booking.courtSchedule.Court.user.name,
                booking.courtSchedule.DayOfWeek,
                booking.courtSchedule.StartTime,
                booking.courtSchedule.EndTime,
                booking.totalAmount,
                booking.advance,
                booking.status,
                booking.lostAdvance,
                booking.bookingDate,
                booking.createdAt
            );
        }
    }
}
