using System.ComponentModel.DataAnnotations;

namespace BackPichangeo.Entity
{
    public class paymentMethod
    {
        [Key]
        public long Id { get; set; }

        public long companyId { get; set; }

        [Required, MaxLength(100)]
        public string type { get; set; } = string.Empty;

        [MaxLength(150)]
        public string? accountName { get; set; }

        [MaxLength(100)]
        public string? accountNumber { get; set; }

        [MaxLength(150)]
        public string? holder { get; set; }

        public bool active { get; set; } = true;

        public DateTime createdAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public ICollection<payment> payments { get; set; } = [];
    }
}
