using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackPichangeo.Entity
{
    public class teamRating
    {
        [Key]
        public long Id { get; set; }

        [ForeignKey(nameof(ratingTeam))]
        public int ratingTeamId { get; set; }

        [ForeignKey(nameof(ratedTeam))]
        public int ratedTeamId { get; set; }

        public long clientId { get; set; }

        [Range(1, 5)]
        public int stars { get; set; }

        [MaxLength(500)]
        public string? comment { get; set; }

        public DateTime createdAt { get; set; } = DateTime.UtcNow;

        // Navigation
        [InverseProperty(nameof(soccerTeam.ratingsGiven))]
        public soccerTeam ratingTeam { get; set; } = null!;

        [InverseProperty(nameof(soccerTeam.ratingsReceived))]
        public soccerTeam ratedTeam { get; set; } = null!;
    }
}
