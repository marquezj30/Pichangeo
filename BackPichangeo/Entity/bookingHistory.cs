using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackPichangeo.Entity
{
    public class bookingHistory
    {
        [Key]
        public long Id { get; set; }

        [ForeignKey(nameof(booking))]
        public long bookingId { get; set; }

        [Required, MaxLength(100)]
        public string action { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? previousStatus { get; set; }

        [MaxLength(50)]
        public string? newStatus { get; set; }

        [MaxLength(500)]
        public string? description { get; set; }

        public DateTime actionDate { get; set; } = DateTime.UtcNow;

        // Navigation
        public booking booking { get; set; } = null!;
    }
}
