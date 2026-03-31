namespace ReadInTracker.API.Data;

using Microsoft.EntityFrameworkCore;
using ReadInTracker.API.Models;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Personnel>   Personnel    => Set<Personnel>();
    public DbSet<Project>     Projects     => Set<Project>();
    public DbSet<ReadIn>      ReadIns      => Set<ReadIn>();
    public DbSet<AuditLog>    AuditLogs    => Set<AuditLog>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<ReadIn>()
          .HasOne(r => r.Personnel).WithMany(p => p.ReadIns)
          .HasForeignKey(r => r.PersonnelId).OnDelete(DeleteBehavior.Restrict);

        mb.Entity<ReadIn>()
          .HasOne(r => r.Project).WithMany(p => p.ReadIns)
          .HasForeignKey(r => r.ProjectId).OnDelete(DeleteBehavior.Restrict);

        mb.Entity<ChatMessage>()
          .HasOne(c => c.Project).WithMany()
          .HasForeignKey(c => c.ProjectId).OnDelete(DeleteBehavior.Cascade);

        mb.Entity<ChatMessage>()
          .HasOne(c => c.Personnel).WithMany()
          .HasForeignKey(c => c.PersonnelId).OnDelete(DeleteBehavior.Restrict);
    }
}
