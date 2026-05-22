
    namespace BackPichangeo.DTOs
    {
        // ── Enviar un reto ────────────────────────────────────────────────────────
        public record createChallengeDto(
            int challengedTeamId,
            string? message,
            DateTime? proposedDateTime,
            long? courtScheduleId,
            bool isExternal          // true = solo registro, sin reserva
        );

        // ── Crear reserva manualmente desde un reto aceptado ─────────────────────
        public record createChallengeBookingDto(
            long courtScheduleId,
            DateTime bookingDate
        );

        // ── Respuesta de cualquier operación sobre un reto ────────────────────────
        public record challengeResponseDto(
            long ChallengeId,
            int ChallengingTeamId,
            string ChallengingTeamName,
            string ChallengingLeaderName,
            int ChallengedTeamId,
            string ChallengedTeamName,
            string? Message,
            DateTime? ProposedDateTime,
            bool Status,             // false = pendiente/rechazado, true = aceptado
            long? BookingId,
            int? CourtNumber,
            TimeOnly? StartTime,
            TimeOnly? EndTime,
            DateTime CreatedAt,
            DateTime? ResponseDate
        );
    }