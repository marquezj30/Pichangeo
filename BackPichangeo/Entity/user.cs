using System.ComponentModel.DataAnnotations;

namespace BackPichangeo.Entity
{
    public class user
    {
        [Key]
        public long Id { get; set; }

        [Required, MaxLength(50)]
        public string username { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        public string name { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        public string email { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? phone { get; set; }

        [Required]
        public string passwordHash { get; set; } = string.Empty;

        // "active" | "suspended"
        [Required, MaxLength(20)]
        public string status { get; set; } = "active";

        // "admin" | "client"
        [Required, MaxLength(20)]
        public string role { get; set; } = "client";

        public DateTime createdAt { get; set; } = DateTime.UtcNow;


        // Authentication token for session management (not stored in DB, generated on login)
        [MaxLength(200)]
        public string? RefreshToken { get; set; }

        public DateTime? RefreshTokenExpiryTime { get; set; }

        // Navigation
        public ICollection<court> Courts { get; set; } = [];
        public ICollection<booking> Bookings { get; set; } = [];
        public ICollection<teamMember> TeamMemberships { get; set; } = [];
    }
}
