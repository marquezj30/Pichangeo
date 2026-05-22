using System.ComponentModel.DataAnnotations;

namespace BackPichangeo.Entity
{
    public class soccerTeam
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(150)]
        public string teamName { get; set; } = string.Empty;

        // true = active, false = deactivated
        public bool status { get; set; } = true;

        public DateTime createdAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public ICollection<teamMember> members { get; set; } = [];
        public ICollection<teamRating> ratingsGiven { get; set; } = [];
        public ICollection<teamRating> ratingsReceived { get; set; } = [];
        public ICollection<teamChallenge> challengesSent { get; set; } = [];
        public ICollection<teamChallenge> challengesReceived { get; set; } = [];
    }
}
