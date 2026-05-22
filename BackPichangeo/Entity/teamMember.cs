using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackPichangeo.Entity
{
    public class teamMember
    {
        [Key]
        public long Id { get; set; }

        [ForeignKey(nameof(SoccerTeam))]
        public int TeamId { get; set; }

        [ForeignKey(nameof(User))]
        public long? UserId { get; set; }

        [MaxLength(150)]
        public string? ExternalName { get; set; }

        // "player" | "leader"
        [Required, MaxLength(30)]
        public string Role { get; set; } = "player";

        // true = active, false = inactive
        public bool Status { get; set; } = true;

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public soccerTeam SoccerTeam { get; set; } = null!;
        public user User { get; set; } = null!;
    }
}
