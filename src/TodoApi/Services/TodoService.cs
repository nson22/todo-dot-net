using Microsoft.EntityFrameworkCore;
using TodoApi.Contracts;
using TodoApi.Data;
using TodoApi.Domain;

namespace TodoApi.Services;

public class TodoService(TodoDbContext db) : ITodoService
{
    public async Task<IReadOnlyList<TodoResponse>> GetAllAsync(bool? completed, CancellationToken cancellationToken = default)
    {
        var query = db.Todos.AsNoTracking();

        if (completed.HasValue)
            query = query.Where(t => t.IsCompleted == completed.Value);

        var items = await query.OrderBy(t => t.Id).ToListAsync(cancellationToken);
        return items.Select(TodoResponse.FromEntity).ToList();
    }

    public async Task<TodoResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var item = await db.Todos.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        return item is null ? null : TodoResponse.FromEntity(item);
    }

    public async Task<TodoResponse> CreateAsync(CreateTodoRequest request, CancellationToken cancellationToken = default)
    {
        var item = new TodoItem(request.Title, request.Description);

        db.Todos.Add(item);
        await db.SaveChangesAsync(cancellationToken);

        return TodoResponse.FromEntity(item);
    }

    public async Task<TodoResponse?> UpdateAsync(int id, UpdateTodoRequest request, CancellationToken cancellationToken = default)
    {
        var item = await db.Todos.FindAsync([id], cancellationToken);
        if (item is null)
            return null;

        item.Update(request.Title, request.Description);
        await db.SaveChangesAsync(cancellationToken);

        return TodoResponse.FromEntity(item);
    }

    public async Task<TodoResponse?> CompleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var item = await db.Todos.FindAsync([id], cancellationToken);
        if (item is null)
            return null;

        item.MarkAsCompleted();
        await db.SaveChangesAsync(cancellationToken);

        return TodoResponse.FromEntity(item);
    }

    public async Task<DeleteTodoResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var item = await db.Todos.FindAsync([id], cancellationToken);
        if (item is null)
            return DeleteTodoResult.NotFound;

        if (!item.CanBeDeleted)
            return DeleteTodoResult.AlreadyCompleted;

        db.Todos.Remove(item);
        await db.SaveChangesAsync(cancellationToken);

        return DeleteTodoResult.Deleted;
    }
}
