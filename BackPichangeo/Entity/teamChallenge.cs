using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackPichangeo.Entity
{
    public class teamChallenge
    {
        [Key]
        public long Id { get; set; }

        [ForeignKey(nameof(challengingTeam))]
        public int challengingTeamId { get; set; }

        [ForeignKey(nameof(challengedTeam))]
        public int challengedTeamId { get; set; }

        public DateTime proposedDate { get; set; }

        // true = accepted, false = rejected / pending
        public bool status { get; set; } = false;

        [MaxLength(500)]
        public string? message { get; set; }

        public DateTime createdAt { get; set; } = DateTime.UtcNow;
        public DateTime? responseDate { get; set; }

        [ForeignKey(nameof(booking))]
        public long? bookingId { get; set; }

        [ForeignKey(nameof(courtSchedule))]
        public long? courtScheduleId { get; set; }

        public DateTime? proposedDateTime { get; set; }

        // Navigation
        [InverseProperty(nameof(soccerTeam.challengesSent))]
        public soccerTeam challengingTeam { get; set; } = null!;

        [InverseProperty(nameof(soccerTeam.challengesReceived))]
        public soccerTeam challengedTeam { get; set; } = null!;

        public booking? booking { get; set; }
        public courtschedule? courtSchedule { get; set; }
    }
}
