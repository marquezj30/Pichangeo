namespace BackPichangeo.DTOs
{
    public record CreatePaymentDto(
        long BookingId,
        string PaymentType
    );

    public record PaymentResponseDto(
        long PaymentId,
        string? TransactionCode,
        int CourtNumber,
        string AdminName,
        DateTime BookingDate,
        TimeOnly StartTime,
        TimeOnly EndTime,
        long ClientId,
        string ClientName,
        decimal Amount,
        string PaymentType,
        string PaymentStatus,
        DateTime? PaymentDate,
        string? GatewayResponse
    );
}
