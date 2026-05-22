namespace BackPichangeo.DTOs
{
    public record CreateCourtDto(
        int Number,
        string? Description,
        string? SurfaceType,
        int PlayerCapacity,
        string? Address,
        string? Gps,
        string? PhotoUrl
    );

    public record UpdateCourtDto(
        int Number,
        string? Description,
        string? SurfaceType,
        int PlayerCapacity,
        string? Address,
        string? Gps,
        string? PhotoUrl
    );

    public record CourtResponseDto(
        long Id,
        long UserId,
        string AdminName,
        int Number,
        string? Description,
        string? SurfaceType,
        int PlayerCapacity,
        bool Status,
        string? PhotoUrl,
        string? Gps,
        string? Address,
        double Stars,
        string? Comments,
        DateTime CreatedAt,
        DateTime UpdatedAt
    );
}
