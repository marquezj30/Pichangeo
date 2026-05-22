namespace BackPichangeo.DTOs
{
    // ── Requests ────────────────────────────────────────────────────────────

    public record createTeamDto(string teamName);

    public record updateTeamDto(string teamName);

    public record addRealMemberDto(long userId);

    public record addGhostMemberDto(string externalName);

    // ── Responses ───────────────────────────────────────────────────────────

    public record teamResponseDto(
        int id,
        string teamName,
        bool status,
        DateTime createdAt,
        string leaderName,
        int memberCount,
        double averageStars
    );

    public record teamDetailResponseDto(
        int id,
        string teamName,
        bool status,
        DateTime createdAt,
        string leaderName,
        int memberCount,
        double averageStars,
        IEnumerable<teamMemberResponseDto> members
    );

    public record teamMemberResponseDto(
        long memberId,
        long? userId,
        string displayName,   // name del usuario real o externalName del fantasma
        string role,          // "leader" | "player"
        bool status,
        bool isGhost,         // true si userId == null
        DateTime joinedAt
    );
}