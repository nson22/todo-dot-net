using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using TodoApi.Contracts;

namespace TodoApi.Tests.Integration;

/// <summary>
/// Testes de integração dos endpoints /api/todos.
/// O xUnit cria uma instância da classe por teste, então cada teste
/// tem sua própria API e seu próprio banco.
/// </summary>
public sealed class TodosEndpointsTests : IDisposable
{
    private const string BaseUrl = "/api/todos";

    private readonly TodoApiFactory _factory = new();
    private readonly HttpClient _client;

    public TodosEndpointsTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private async Task<TodoResponse> CreateTodoAsync(string title = "Tarefa", string? description = null)
    {
        var response = await _client.PostAsJsonAsync(BaseUrl, new { title, description });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TodoResponse>())!;
    }

    private async Task<TodoResponse> CompleteTodoAsync(int id)
    {
        var response = await _client.PatchAsync($"{BaseUrl}/{id}/complete", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TodoResponse>())!;
    }

    // ---------- POST /api/todos ----------

    [Fact]
    public async Task Post_creates_todo_and_returns_201_with_location()
    {
        var response = await _client.PostAsJsonAsync(BaseUrl,
            new { title = "Estudar .NET", description = "API TODO" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var todo = await response.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.NotNull(todo);
        Assert.True(todo.Id > 0);
        Assert.Equal("Estudar .NET", todo.Title);
        Assert.Equal("API TODO", todo.Description);
        Assert.False(todo.IsCompleted);
        Assert.Null(todo.CompletedAt);

        Assert.NotNull(response.Headers.Location);
        Assert.EndsWith($"{BaseUrl}/{todo.Id}", response.Headers.Location.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Post_without_title_returns_400(string? title)
    {
        var response = await _client.PostAsJsonAsync(BaseUrl, new { title });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains("Title", problem.Errors.Keys);
    }

    [Fact]
    public async Task Post_with_title_too_long_returns_400()
    {
        var response = await _client.PostAsJsonAsync(BaseUrl, new { title = new string('a', 201) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- GET /api/todos ----------

    [Fact]
    public async Task GetAll_returns_empty_list_when_there_are_no_todos()
    {
        var todos = await _client.GetFromJsonAsync<List<TodoResponse>>(BaseUrl);

        Assert.NotNull(todos);
        Assert.Empty(todos);
    }

    [Fact]
    public async Task GetAll_filters_by_completed()
    {
        var pending = await CreateTodoAsync("Pendente");
        var done = await CreateTodoAsync("Feita");
        await CompleteTodoAsync(done.Id);

        var all = await _client.GetFromJsonAsync<List<TodoResponse>>(BaseUrl);
        var onlyPending = await _client.GetFromJsonAsync<List<TodoResponse>>($"{BaseUrl}?completed=false");
        var onlyDone = await _client.GetFromJsonAsync<List<TodoResponse>>($"{BaseUrl}?completed=true");

        Assert.Equal(2, all!.Count);
        Assert.Equal(pending.Id, Assert.Single(onlyPending!).Id);
        Assert.Equal(done.Id, Assert.Single(onlyDone!).Id);
    }

    // ---------- GET /api/todos/{id} ----------

    [Fact]
    public async Task GetById_returns_todo()
    {
        var created = await CreateTodoAsync("Ler um livro");

        var todo = await _client.GetFromJsonAsync<TodoResponse>($"{BaseUrl}/{created.Id}");

        Assert.NotNull(todo);
        Assert.Equal(created.Id, todo.Id);
        Assert.Equal("Ler um livro", todo.Title);
    }

    [Fact]
    public async Task GetById_returns_404_when_not_found()
    {
        var response = await _client.GetAsync($"{BaseUrl}/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- PUT /api/todos/{id} ----------

    [Fact]
    public async Task Put_updates_title_and_description()
    {
        var created = await CreateTodoAsync("Antigo", "Desc antiga");

        var response = await _client.PutAsJsonAsync($"{BaseUrl}/{created.Id}",
            new { title = "Novo", description = "Desc nova" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updated = await response.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.Equal("Novo", updated!.Title);
        Assert.Equal("Desc nova", updated.Description);
        Assert.NotNull(updated.UpdatedAt);

        // Confirma que foi persistido
        var fetched = await _client.GetFromJsonAsync<TodoResponse>($"{BaseUrl}/{created.Id}");
        Assert.Equal("Novo", fetched!.Title);
    }

    [Fact]
    public async Task Put_returns_404_when_not_found()
    {
        var response = await _client.PutAsJsonAsync($"{BaseUrl}/999", new { title = "Qualquer" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Put_without_title_returns_400()
    {
        var created = await CreateTodoAsync();

        var response = await _client.PutAsJsonAsync($"{BaseUrl}/{created.Id}", new { title = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- PATCH /api/todos/{id}/complete ----------

    [Fact]
    public async Task Patch_complete_marks_todo_as_completed()
    {
        var created = await CreateTodoAsync();

        var response = await _client.PatchAsync($"{BaseUrl}/{created.Id}/complete", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var todo = await response.Content.ReadFromJsonAsync<TodoResponse>();
        Assert.True(todo!.IsCompleted);
        Assert.NotNull(todo.CompletedAt);
    }

    [Fact]
    public async Task Patch_complete_twice_keeps_original_completion_date()
    {
        var created = await CreateTodoAsync();
        var first = await CompleteTodoAsync(created.Id);

        var second = await CompleteTodoAsync(created.Id);

        Assert.Equal(first.CompletedAt, second.CompletedAt);
    }

    [Fact]
    public async Task Patch_complete_returns_404_when_not_found()
    {
        var response = await _client.PatchAsync($"{BaseUrl}/999/complete", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- DELETE /api/todos/{id} ----------

    [Fact]
    public async Task Delete_pending_todo_returns_204_and_removes_it()
    {
        var created = await CreateTodoAsync();

        var response = await _client.DeleteAsync($"{BaseUrl}/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var get = await _client.GetAsync($"{BaseUrl}/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task Delete_completed_todo_returns_409_and_keeps_it()
    {
        var created = await CreateTodoAsync();
        await CompleteTodoAsync(created.Id);

        var response = await _client.DeleteAsync($"{BaseUrl}/{created.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(409, problem!.Status);
        Assert.Equal("Tarefa concluída não pode ser excluída.", problem.Title);

        var get = await _client.GetAsync($"{BaseUrl}/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
    }

    [Fact]
    public async Task Delete_returns_404_when_not_found()
    {
        var response = await _client.DeleteAsync($"{BaseUrl}/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
