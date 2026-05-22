namespace BackPichangeo.DTOs
{
    public record CreateBookingDto(
        long CourtScheduleId,
        DateTime BookingDate
    );

    public record CancelBookingDto();

    public record BookingResponseDto(
        long Id,
        string BookingCode,
        int CourtNumber,
        string AdminName,
        int ScheduleDay,
        TimeOnly StartTime,
        TimeOnly EndTime,
        decimal TotalAmount,
        decimal Advance,
        string Status,
        bool LostAdvance,
        DateTime BookingDate,
        DateTime CreatedAt
    );
}
