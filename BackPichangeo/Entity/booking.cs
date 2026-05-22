using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackPichangeo.Entity
{
    public class booking
    {
        [Key]
        public long Id { get; set; }

        [ForeignKey(nameof(User))]
        public long userId { get; set; }

        [ForeignKey(nameof(courtSchedule))]
        public long courtScheduleId { get; set; }

        public DateTime? cancellationDate { get; set; }

        public DateTime bookingDate { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal advance { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal totalAmount { get; set; }

        // "pending" | "approved" | "cancelled" | "completed"
        [Required, MaxLength(30)]
        public string status { get; set; } = "pending";

        [Required, MaxLength(50)]
        public string bookingCode { get; set; } = string.Empty;

        public bool lostAdvance { get; set; } = false;

        public DateTime createdAt { get; set; } = DateTime.UtcNow;
        public DateTime updatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public user User { get; set; } = null!;
        public courtschedule courtSchedule { get; set; } = null!;
        public ICollection<payment> payments { get; set; } = [];
        public ICollection<bookingHistory> history { get; set; } = [];
        public ICollection<teamChallenge> teamChallenges { get; set; } = [];
    }
}
