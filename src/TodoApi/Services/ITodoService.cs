using TodoApi.Contracts;

namespace TodoApi.Services;

public enum DeleteTodoResult
{
    Deleted,
    NotFound,
    AlreadyCompleted
}

public interface ITodoService
{
    Task<IReadOnlyList<TodoResponse>> GetAllAsync(bool? completed, CancellationToken cancellationToken = default);
    Task<TodoResponse?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<TodoResponse> CreateAsync(CreateTodoRequest request, CancellationToken cancellationToken = default);
    Task<TodoResponse?> UpdateAsync(int id, UpdateTodoRequest request, CancellationToken cancellationToken = default);
    Task<TodoResponse?> CompleteAsync(int id, CancellationToken cancellationToken = default);
    Task<DeleteTodoResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
