using Microsoft.EntityFrameworkCore;
using TodoApi.Contracts;
using TodoApi.Data;
using TodoApi.Services;

namespace TodoApi.Tests.Unit;

public class TodoServiceTests : IDisposable
{
    private readonly TodoDbContext _db;
    private readonly TodoService _service;

    public TodoServiceTests()
    {
        var options = new DbContextOptionsBuilder<TodoDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _db = new TodoDbContext(options);
        _service = new TodoService(_db);
    }

    public void Dispose() => _db.Dispose();

    private Task<TodoResponse> CreateAsync(string title = "Tarefa", string? description = null) =>
        _service.CreateAsync(new CreateTodoRequest { Title = title, Description = description });

    [Fact]
    public async Task Create_returns_pending_todo()
    {
        var todo = await CreateAsync("  Comprar pão  ", "Padaria");

        Assert.True(todo.Id > 0);
        Assert.Equal("Comprar pão", todo.Title);
        Assert.Equal("Padaria", todo.Description);
        Assert.False(todo.IsCompleted);
        Assert.Null(todo.CompletedAt);
    }

    [Fact]
    public async Task Update_changes_title_and_description()
    {
        var created = await CreateAsync("Antigo");

        var updated = await _service.UpdateAsync(created.Id,
            new UpdateTodoRequest { Title = "Novo", Description = "Detalhes" });

        Assert.NotNull(updated);
        Assert.Equal("Novo", updated.Title);
        Assert.Equal("Detalhes", updated.Description);
        Assert.NotNull(updated.UpdatedAt);
    }

    [Fact]
    public async Task Update_returns_null_when_not_found()
    {
        var updated = await _service.UpdateAsync(999, new UpdateTodoRequest { Title = "X" });

        Assert.Null(updated);
    }

    [Fact]
    public async Task Complete_marks_todo_as_completed()
    {
        var created = await CreateAsync();

        var completed = await _service.CompleteAsync(created.Id);

        Assert.NotNull(completed);
        Assert.True(completed.IsCompleted);
        Assert.NotNull(completed.CompletedAt);
    }

    [Fact]
    public async Task Complete_is_idempotent()
    {
        var created = await CreateAsync();
        var first = await _service.CompleteAsync(created.Id);

        var second = await _service.CompleteAsync(created.Id);

        Assert.Equal(first!.CompletedAt, second!.CompletedAt);
    }

    [Fact]
    public async Task Delete_removes_pending_todo()
    {
        var created = await CreateAsync();

        var result = await _service.DeleteAsync(created.Id);

        Assert.Equal(DeleteTodoResult.Deleted, result);
        Assert.Null(await _service.GetByIdAsync(created.Id));
    }

    [Fact]
    public async Task Delete_refuses_completed_todo()
    {
        var created = await CreateAsync();
        await _service.CompleteAsync(created.Id);

        var result = await _service.DeleteAsync(created.Id);

        Assert.Equal(DeleteTodoResult.AlreadyCompleted, result);
        Assert.NotNull(await _service.GetByIdAsync(created.Id));
    }

    [Fact]
    public async Task Delete_returns_not_found_for_missing_todo()
    {
        var result = await _service.DeleteAsync(999);

        Assert.Equal(DeleteTodoResult.NotFound, result);
    }

    [Fact]
    public async Task GetAll_filters_by_completion()
    {
        var pending = await CreateAsync("Pendente");
        var done = await CreateAsync("Feita");
        await _service.CompleteAsync(done.Id);

        var pendingList = await _service.GetAllAsync(completed: false);
        var doneList = await _service.GetAllAsync(completed: true);
        var all = await _service.GetAllAsync(completed: null);

        Assert.Equal(pending.Id, Assert.Single(pendingList).Id);
        Assert.Equal(done.Id, Assert.Single(doneList).Id);
        Assert.Equal(2, all.Count);
    }
}
