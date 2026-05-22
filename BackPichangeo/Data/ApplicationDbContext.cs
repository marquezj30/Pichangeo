using BackPichangeo.Entity;
using Microsoft.EntityFrameworkCore;

namespace BackPichangeo.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        // ── Tables ──────────────────────────────────────────────────────────────
        public DbSet<user> Users { get; set; }
        public DbSet<court> Courts { get; set; }
        public DbSet<courtschedule> CourtSchedules { get; set; }
        public DbSet<paymentMethod> PaymentMethods { get; set; }
        public DbSet<booking> Bookings { get; set; }
        public DbSet<payment> Payments { get; set; }
        public DbSet<bookingHistory> BookingHistories { get; set; }
        public DbSet<soccerTeam> SoccerTeams { get; set; }
        public DbSet<teamMember> TeamMembers { get; set; }
        public DbSet<teamRating> TeamRatings { get; set; }
        public DbSet<teamChallenge> TeamChallenges { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ── User ─────────────────────────────────────────────────────────────
            modelBuilder.Entity<user>(e =>
            {
                e.HasIndex(u => u.username).IsUnique();
                e.HasIndex(u => u.email).IsUnique();
                e.Property(u => u.status).HasDefaultValue("active");
                e.Property(u => u.role).HasDefaultValue("client");
            });

            // ── Court ────────────────────────────────────────────────────────────
            modelBuilder.Entity<court>(e =>
            {
                e.HasOne(c => c.user)
                 .WithMany(u => u.Courts)
                 .HasForeignKey(c => c.userId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // ── CourtSchedule ────────────────────────────────────────────────────
            modelBuilder.Entity<courtschedule>(e =>
            {
                e.HasOne(cs => cs.Court)
                 .WithMany(c => c.schedules)
                 .HasForeignKey(cs => cs.CourtId)
                 .OnDelete(DeleteBehavior.Cascade);

                // Prevent duplicate slots: same court + same day + overlapping hours
                e.HasIndex(cs => new { cs.CourtId, cs.DayOfWeek, cs.StartTime, cs.EndTime })
                 .IsUnique();
            });

            // ── Booking ──────────────────────────────────────────────────────────
            modelBuilder.Entity<booking>(e =>
            {
                e.HasIndex(b => b.bookingCode).IsUnique();

                e.HasOne(b => b.User)
                 .WithMany(u => u.Bookings)
                 .HasForeignKey(b => b.userId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(b => b.courtSchedule)
                 .WithMany(cs => cs.Bookings)
                 .HasForeignKey(b => b.courtScheduleId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // ── Payment (simulated) ──────────────────────────────────────────────
            modelBuilder.Entity<payment>(e =>
            {
                e.HasOne(p => p.Booking)
                 .WithMany(b => b.payments)
                 .HasForeignKey(p => p.BookingId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(p => p.PaymentMethod)
                 .WithMany(pm => pm.payments)
                 .HasForeignKey(p => p.PaymentMethodId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.Property(p => p.PaymentStatus).HasDefaultValue("pending");
                e.Property(p => p.PaymentType).HasDefaultValue("advance");
            });

            // ── BookingHistory ───────────────────────────────────────────────────
            modelBuilder.Entity<bookingHistory>(e =>
            {
                e.HasOne(bh => bh.booking)
                 .WithMany(b => b.history)
                 .HasForeignKey(bh => bh.bookingId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // ── SoccerTeam ───────────────────────────────────────────────────────
            modelBuilder.Entity<soccerTeam>(e =>
            {
                e.Property(t => t.status).HasDefaultValue(true);
            });

            // ── TeamMember ───────────────────────────────────────────────────────
            modelBuilder.Entity<teamMember>(e =>
            {
                e.HasOne(tm => tm.SoccerTeam)
                 .WithMany(t => t.members)
                 .HasForeignKey(tm => tm.TeamId)
                 .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(tm => tm.User)
                 .WithMany(u => u.TeamMemberships)
                 .HasForeignKey(tm => tm.UserId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // ── TeamRating ───────────────────────────────────────────────────────
            modelBuilder.Entity<teamRating>(e =>
            {
                e.HasOne(tr => tr.ratingTeam)
                 .WithMany(t => t.ratingsGiven)
                 .HasForeignKey(tr => tr.ratingTeamId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(tr => tr.ratedTeam)
                 .WithMany(t => t.ratingsReceived)
                 .HasForeignKey(tr => tr.ratedTeamId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // ── TeamChallenge ─────────────────────────────────────────────────────
            modelBuilder.Entity<teamChallenge>(e =>
            {
                e.HasOne(tc => tc.challengingTeam)
                 .WithMany(t => t.challengesSent)
                 .HasForeignKey(tc => tc.challengingTeamId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(tc => tc.challengedTeam)
                 .WithMany(t => t.challengesReceived)
                 .HasForeignKey(tc => tc.challengedTeamId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(tc => tc.booking)
                 .WithMany(b => b.teamChallenges)
                 .HasForeignKey(tc => tc.bookingId)
                 .OnDelete(DeleteBehavior.SetNull);

                e.HasOne(tc => tc.courtSchedule)
                 .WithMany(cs => cs.TeamChallenges)
                 .HasForeignKey(tc => tc.courtScheduleId)
                 .OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}