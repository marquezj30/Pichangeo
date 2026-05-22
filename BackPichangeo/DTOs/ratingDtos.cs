namespace BackPichangeo.DTOs
{
    // ── Crear calificación ────────────────────────────────────────────────────
    public record createRatingDto(
        int ratedTeamId,
        int stars,
        string? comment
    );

    // ── Respuesta de calificación ─────────────────────────────────────────────
    public record ratingResponseDto(
        long ratingId,
        string ratingTeamName,
        string ratedTeamName,
        int stars,
        string? comment,
        DateTime createdAt
    );
}
