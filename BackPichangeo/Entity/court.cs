using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackPichangeo.Entity
{
    public class court
    {
        [Key]
        public long Id { get; set; }

        [ForeignKey(nameof(user))]
        public long userId { get; set; }

        public int number { get; set; }

        [MaxLength(500)]
        public string? description { get; set; }

        [MaxLength(100)]
        public string? surfaceType { get; set; }

        public int playerCapacity { get; set; }

        // true = active, false = inactive
        public bool status { get; set; } = true;

        [MaxLength(500)]
        public string? photoUrl { get; set; }

        [MaxLength(100)]
        public string? gps { get; set; }

        [MaxLength(300)]
        public string? address { get; set; }

        public double stars { get; set; } = 0;

        public string? comments { get; set; }

        public DateTime createdAt { get; set; } = DateTime.UtcNow;
        public DateTime updatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public user user { get; set; } = null!;
        public ICollection<courtschedule> schedules { get; set; } = [];
    }
}
