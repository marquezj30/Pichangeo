using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BackPichangeo.Entity
{
    public class payment
    {
        [Key]
        public long Id { get; set; }

        [ForeignKey(nameof(Booking))]
        public long BookingId { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal Amount { get; set; }

        [ForeignKey(nameof(PaymentMethod))]
        public long PaymentMethodId { get; set; }

        [MaxLength(100)]
        public string? TransactionCode { get; set; }

        public DateTime? PaymentDate { get; set; }

        [MaxLength(500)]
        public string? VoucherUrl { get; set; }

        /// <summary>
        /// Simulated gateway response (fake JSON).
        /// Example: { "status": "approved", "authCode": "SIM-0001" }
        /// </summary>
        public string? GatewayResponse { get; set; }

        // "pending" | "approved" | "rejected" | "refunded" | "expired"
        [Required, MaxLength(30)]
        public string PaymentStatus { get; set; } = "pending";

        // "advance" | "full" | "balance"
        [Required, MaxLength(30)]
        public string PaymentType { get; set; } = "advance";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public booking Booking { get; set; } = null!;
        public paymentMethod PaymentMethod { get; set; } = null!;
    }
}
