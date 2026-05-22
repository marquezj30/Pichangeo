using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackPichangeo.Entity
{
    public class courtschedule
    {
        [Key]
        public long Id { get; set; }

        [ForeignKey(nameof(Court))]
        public long CourtId { get; set; }

        // 0 = Sunday ... 6 = Saturday (DayOfWeek enum compatible)
        public int DayOfWeek { get; set; }

        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }

        public bool Available { get; set; } = true;

        [Column(TypeName = "decimal(10,2)")]
        public decimal CostPerHour { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public court Court { get; set; } = null!;
        public ICollection<booking> Bookings { get; set; } = [];
        public ICollection<teamChallenge> TeamChallenges { get; set; } = [];
    }
}
