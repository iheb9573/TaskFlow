using Microsoft.EntityFrameworkCore;
using TaskFlow.Models;

namespace TaskFlow.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Board> Boards { get; set; }
        public DbSet<Column> Columns { get; set; }
        public DbSet<TaskItem> TaskItems { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<Member> Members { get; set; }
        public DbSet<ActivityLog> ActivityLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuration des relations et contraintes

            // Board -> Column (One-to-Many)
            modelBuilder.Entity<Column>()
                .HasOne(c => c.Board)
                .WithMany(b => b.Columns)
                .HasForeignKey(c => c.BoardId)
                .OnDelete(DeleteBehavior.Cascade);

            // Column -> TaskItem (One-to-Many)
            modelBuilder.Entity<TaskItem>()
                .HasOne(t => t.Column)
                .WithMany(c => c.Tasks)
                .HasForeignKey(t => t.ColumnId)
                .OnDelete(DeleteBehavior.Cascade);

            // Member -> TaskItem (One-to-Many, optionnel)
            modelBuilder.Entity<TaskItem>()
                .HasOne(t => t.AssignedTo)
                .WithMany(m => m.AssignedTasks)
                .HasForeignKey(t => t.AssignedToId)
                .OnDelete(DeleteBehavior.SetNull);

            // TaskItem -> Comment (One-to-Many)
            modelBuilder.Entity<Comment>()
                .HasOne(c => c.TaskItem)
                .WithMany(t => t.Comments)
                .HasForeignKey(c => c.TaskItemId)
                .OnDelete(DeleteBehavior.Cascade);

            // Member -> Comment (One-to-Many)
            modelBuilder.Entity<Comment>()
                .HasOne(c => c.Author)
                .WithMany(m => m.Comments)
                .HasForeignKey(c => c.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);

            // TaskItem -> ActivityLog (One-to-Many)
            modelBuilder.Entity<ActivityLog>()
                .HasOne(a => a.TaskItem)
                .WithMany(t => t.ActivityLogs)
                .HasForeignKey(a => a.TaskItemId)
                .OnDelete(DeleteBehavior.Cascade);

            // Member -> ActivityLog (One-to-Many)
            modelBuilder.Entity<ActivityLog>()
                .HasOne(a => a.User)
                .WithMany(m => m.ActivityLogs)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Index pour améliorer les performances
            modelBuilder.Entity<Column>()
                .HasIndex(c => new { c.BoardId, c.Position });

            modelBuilder.Entity<TaskItem>()
                .HasIndex(t => t.ColumnId);

            modelBuilder.Entity<Comment>()
                .HasIndex(c => c.TaskItemId);
        }
    }
}
