using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using ProjectTracker.Models;
using TaskStatusModel = ProjectTracker.Models.TaskStatus;
namespace ProjectTracker.Data
{
    public class AppDbContext : IdentityDbContext<AppUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        public DbSet<Project> Projects => Set<Project>();
        public DbSet<TaskItem> TaskItems => Set<TaskItem>();
        public DbSet<Participation> Participations => Set<Participation>();
        public DbSet<TaskStatusModel> TaskStatuses => Set<TaskStatusModel>();

        public DbSet<TaskComment> TaskComments => Set<TaskComment>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            base.OnModelCreating(b);
            // Composite key for Participation
            b.Entity<Participation>()
                .HasKey(p => new { p.UserId, p.ProjectId });
            // Relationships
            b.Entity<Participation>()
                .HasOne(p => p.User)
                .WithMany(u => u.Participations)
                .HasForeignKey(p => p.UserId);

            b.Entity<Participation>()
                .HasOne(p => p.Project)
                .WithMany(pr => pr.Participants)
                .HasForeignKey(p => p.ProjectId);
            b.Entity<TaskItem>()
                .HasOne(t => t.TaskStatus)
                .WithMany(ts => ts.Tasks)
                .HasForeignKey(t => t.TaskStatusId)
                .OnDelete(DeleteBehavior.Restrict);
            b.Entity<TaskComment>()
                .HasOne(tc => tc.TaskItem)
                .WithMany(t => t.Comments)
                .HasForeignKey(tc => tc.TaskItemId)
                .OnDelete(DeleteBehavior.Cascade);

            // Seed initial TaskStatuses
            b.Entity<TaskStatusModel>().HasData(
                new TaskStatusModel { Id = 1, Name = "To Do" },
                new TaskStatusModel { Id = 2, Name = "In Progress" },
                new TaskStatusModel { Id = 3, Name = "Done" }
            );
        }

    }

}



