using BackPichangeo.Data;
using BackPichangeo.DTOs;
using BackPichangeo.Entity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

namespace BackPichangeo.Controllers
{
    [Route("api/payments")]
    [ApiController]
    public class PaymentsController : ControllerBase
    {
        private static readonly string[] ValidPaymentTypes = ["advance", "full", "balance"];
        private readonly ApplicationDbContext _context;

        public PaymentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [Authorize(Roles = "client")]
        public async Task<IActionResult> SimulatePayment(CreatePaymentDto request)
        {
            var clientId = GetUserId();
            if (clientId == null) return Unauthorized("Token inválido.");

            var paymentType = request.PaymentType.Trim().ToLowerInvariant();
            if (!ValidPaymentTypes.Contains(paymentType))
                return BadRequest("PaymentType debe ser advance, full o balance.");

            var booking = await BookingQuery()
                .Include(b => b.payments)
                .FirstOrDefaultAsync(b => b.Id == request.BookingId);

            if (booking == null) return NotFound("Reserva no encontrada.");
            if (booking.userId != clientId.Value) return Forbid();
            if (booking.status == "cancelled") return Conflict("No se puede pagar una reserva cancelada.");

            var alreadyPaid = booking.payments.Any(p =>
                p.PaymentType == paymentType
                && p.PaymentStatus == "approved");

            if (alreadyPaid)
                return Conflict($"Ya existe un pago aprobado de tipo {paymentType} para esta reserva.");

            var amount = CalculatePaymentAmount(booking, paymentType);
            if (amount <= 0) return Conflict("No hay monto pendiente para pagar con ese tipo de pago.");

            var fakeResponse = new
            {
                status = "approved",
                authCode = $"SIM-{Guid.NewGuid().ToString("N")[..6].ToUpper()}",
                message = "Transacción simulada exitosa",
                processedAt = DateTime.UtcNow
            };

            var previousStatus = booking.status;
            var paymentMethod = await GetOrCreateSimulatedPaymentMethod(booking.courtSchedule.Court.userId);
            var payment = new payment
            {
                Booking = booking,
                Amount = amount,
                PaymentMethod = paymentMethod,
                GatewayResponse = JsonSerializer.Serialize(fakeResponse),
                TransactionCode = $"TXN-{DateTime.UtcNow.Ticks.ToString()[..10]}",
                PaymentStatus = "approved",
                PaymentType = paymentType,
                PaymentDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            booking.status = "approved";
            booking.updatedAt = DateTime.UtcNow;

            _context.Payments.Add(payment);
            _context.BookingHistories.Add(new bookingHistory
            {
                booking = booking,
                action = "PAYMENT_APPROVED",
                previousStatus = previousStatus,
                newStatus = "approved",
                description = $"Pago simulado aprobado. Tipo: {paymentType}.",
                actionDate = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            return Ok(ToPaymentResponse(payment));
        }

        [HttpGet("{bookingId:long}")]
        [Authorize(Roles = "client,admin")]
        public async Task<IActionResult> GetPaymentsByBooking(long bookingId)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized("Token inválido.");

            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId);
            if (booking == null) return NotFound("Reserva no encontrada.");

            if (User.IsInRole("client") && booking.userId != userId.Value)
                return Forbid();

            var payments = await PaymentQuery()
                .Where(p => p.BookingId == bookingId)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            if (payments.Count == 0) return NotFound("La reserva no tiene pagos registrados.");

            return Ok(payments.Select(ToPaymentResponse));
        }

        [HttpGet]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> GetPayments()
        {
            var payments = await PaymentQuery()
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            return Ok(payments.Select(ToPaymentResponse));
        }

        private IQueryable<booking> BookingQuery()
        {
            return _context.Bookings
                .Include(b => b.User)
                .Include(b => b.courtSchedule)
                    .ThenInclude(cs => cs.Court)
                    .ThenInclude(c => c.user);
        }

        private IQueryable<payment> PaymentQuery()
        {
            return _context.Payments
                .Include(p => p.Booking)
                    .ThenInclude(b => b.User)
                .Include(p => p.Booking)
                    .ThenInclude(b => b.courtSchedule)
                    .ThenInclude(cs => cs.Court)
                    .ThenInclude(c => c.user);
        }

        private async Task<paymentMethod> GetOrCreateSimulatedPaymentMethod(long adminId)
        {
            var paymentMethod = await _context.PaymentMethods
                .FirstOrDefaultAsync(pm => pm.type == "simulated_gateway" && pm.companyId == adminId && pm.active);

            if (paymentMethod != null) return paymentMethod;

            paymentMethod = new paymentMethod
            {
                companyId = adminId,
                type = "simulated_gateway",
                accountName = "Pasarela simulada",
                holder = "Sistema Pichangeo",
                active = true,
                createdAt = DateTime.UtcNow
            };

            _context.PaymentMethods.Add(paymentMethod);
            return paymentMethod;
        }

        private long? GetUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return long.TryParse(value, out var userId) ? userId : null;
        }

        private static decimal CalculatePaymentAmount(booking booking, string paymentType)
        {
            return paymentType switch
            {
                "advance" => booking.advance,
                "full" => booking.totalAmount,
                "balance" => booking.totalAmount - booking.payments
                    .Where(p => p.PaymentStatus == "approved")
                    .Sum(p => p.Amount),
                _ => 0
            };
        }

        private static PaymentResponseDto ToPaymentResponse(payment payment)
        {
            return new PaymentResponseDto(
                payment.Id,
                payment.TransactionCode,
                payment.Booking.courtSchedule.Court.number,
                payment.Booking.courtSchedule.Court.user.name,
                payment.Booking.bookingDate,
                payment.Booking.courtSchedule.StartTime,
                payment.Booking.courtSchedule.EndTime,
                payment.Booking.userId,
                payment.Booking.User.name,
                payment.Amount,
                payment.PaymentType,
                payment.PaymentStatus,
                payment.PaymentDate,
                payment.GatewayResponse
            );
        }
    }
}
