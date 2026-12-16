using Microsoft.EntityFrameworkCore;
using SecureLogAI.Models;

namespace SecureLogAI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // These represent your database tables
        public DbSet<SecurityLog> SecurityLogs { get; set; }
        public DbSet<ThreatAnalysis> ThreatAnalyses { get; set; }
        public DbSet<Incident> Incidents { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure SecurityLog table
            modelBuilder.Entity<SecurityLog>(entity =>
            {
                entity.ToTable("security_logs");
                entity.Property(e => e.LogText).HasMaxLength(2000);
                entity.Property(e => e.Source).HasMaxLength(100);
                entity.Property(e => e.EventType).HasMaxLength(100);
                entity.Property(e => e.UserName).HasMaxLength(100);
                entity.Property(e => e.IpAddress).HasMaxLength(45);
                entity.Property(e => e.Resource).HasMaxLength(255);
                entity.Property(e => e.Action).HasMaxLength(100);
                entity.Property(e => e.Status).HasMaxLength(50);
            });

            // Configure ThreatAnalysis table
            modelBuilder.Entity<ThreatAnalysis>(entity =>
            {
                entity.ToTable("threat_analysis");
                entity.Property(e => e.ThreatType).HasMaxLength(100);
                entity.Property(e => e.SeverityLevel).HasMaxLength(20);
                entity.Property(e => e.Description).HasMaxLength(1000);
                entity.Property(e => e.RecommendedAction).HasMaxLength(1000);
                entity.Property(e => e.AiAnalysis).HasMaxLength(2000);
                
                // Set up relationship with SecurityLog
                entity.HasOne(t => t.SecurityLog)
                      .WithOne(s => s.Analysis)
                      .HasForeignKey<ThreatAnalysis>(t => t.SecurityLogId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure Incident table
            modelBuilder.Entity<Incident>(entity =>
            {
                entity.ToTable("incidents");
                entity.Property(e => e.IncidentName).HasMaxLength(255);
                entity.Property(e => e.Severity).HasMaxLength(20);
                entity.Property(e => e.Status).HasMaxLength(50);
                entity.Property(e => e.Description).HasMaxLength(1000);
            });
        }
    }
}