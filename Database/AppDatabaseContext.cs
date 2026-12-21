using ApiEscala.Modules.Member;
using ApiEscala.Modules.Ministry;
using ApiEscala.Modules.Schedule;
using ApiEscala.Modules.Users;
using ApiEscala.Utils;
using Microsoft.EntityFrameworkCore;

namespace ApiEscala.Database;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<MemberModel> Members => Set<MemberModel>();
    public DbSet<UserModel> Users => Set<UserModel>();
    public DbSet<MinistryModel> Ministries => Set<MinistryModel>();
    public DbSet<ScheduleModel> Schedules => Set<ScheduleModel>();
    public DbSet<ScheduleMember> ScheduleMember => Set<ScheduleMember>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var properties = entityType.ClrType.GetProperties()
                .Where(p => Attribute.IsDefined(p, typeof(UniqueAttribute)));
            foreach (var property in properties)
                modelBuilder.Entity(entityType.ClrType).HasIndex(property.Name).IsUnique();
        }

        modelBuilder.Entity<ScheduleMember>()
            .HasOne(sm => sm.Schedule)
            .WithMany(s => s.Members)
            .HasForeignKey(sm => sm.ScheduleId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ScheduleMember>()
            .HasOne(sm => sm.Member)
            .WithMany()
            .HasForeignKey(sm => sm.MemberId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScheduleMember>()
            .HasIndex(sm => new { sm.ScheduleId, sm.MemberId, sm.Function })
            .IsUnique();

        modelBuilder.Entity<ScheduleModel>()
            .HasOne(s => s.CreatedBy)
            .WithMany()
            .HasForeignKey(s => s.AuthorID)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ScheduleModel>()
            .HasOne(s => s.Ministry)
            .WithMany(m => m.Schedules)
            .HasForeignKey(s => s.MinistryID)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<UserModel>()
            .HasOne(u => u.Member)
            .WithMany()
            .HasForeignKey(u => u.MemberId)
            .OnDelete(DeleteBehavior.SetNull);

        base.OnModelCreating(modelBuilder);
    }
}
