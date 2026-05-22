namespace BackPichangeo.DTOs
{
    public record CreateScheduleDto(
        int DayOfWeek,
        TimeOnly StartTime,
        TimeOnly EndTime,
        decimal CostPerHour
    );

    public record UpdateScheduleDto(
        int DayOfWeek,
        TimeOnly StartTime,
        TimeOnly EndTime,
        decimal CostPerHour
    );

    public record ScheduleResponseDto(
        long Id,
        long CourtId,
        int CourtNumber,
        int DayOfWeek,
        TimeOnly StartTime,
        TimeOnly EndTime,
        bool Available,
        decimal CostPerHour,
        DateTime CreatedAt,
        DateTime UpdatedAt
    );

    public record AvailableScheduleDto(
        long CourtScheduleId,
        long CourtId,
        int CourtNumber,
        string AdminName,
        string? Description,
        string? SurfaceType,
        int PlayerCapacity,
        string? Address,
        int DayOfWeek,
        string StartTime,
        string EndTime,
        decimal CostPerHour,
        decimal TotalCost
    );
}
