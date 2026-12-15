using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TodoApi.Domain;

namespace TodoApi.Data;

public class TodoDbContext(DbContextOptions<TodoDbContext> options) : DbContext(options)
{
    public DbSet<TodoItem> Todos => Set<TodoItem>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // O SQLite não guarda o "Kind" do DateTime: garante que as datas voltem como UTC.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var todo = modelBuilder.Entity<TodoItem>();

        todo.ToTable("Todos");
        todo.HasKey(t => t.Id);
        todo.Property(t => t.Title).IsRequired().HasMaxLength(200);
        todo.Property(t => t.Description).HasMaxLength(1000);
        todo.Property(t => t.IsCompleted).IsRequired();
        todo.Property(t => t.CreatedAt).IsRequired();
        todo.Ignore(t => t.CanBeDeleted);
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}
