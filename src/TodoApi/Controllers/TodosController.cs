using Microsoft.AspNetCore.Mvc;
using TodoApi.Contracts;
using TodoApi.Services;

namespace TodoApi.Controllers;

[ApiController]
[Route("api/todos")]
[Produces("application/json")]
public class TodosController(ITodoService todoService) : ControllerBase
{
    /// <summary>Lista as tarefas. Use ?completed=true|false para filtrar.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TodoResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TodoResponse>>> GetAll(
        [FromQuery] bool? completed, CancellationToken cancellationToken)
    {
        return Ok(await todoService.GetAllAsync(completed, cancellationToken));
    }

    /// <summary>Busca uma tarefa pelo id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<TodoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TodoResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var todo = await todoService.GetByIdAsync(id, cancellationToken);
        return todo is null ? NotFound() : Ok(todo);
    }

    /// <summary>Cria uma nova tarefa.</summary>
    [HttpPost]
    [ProducesResponseType<TodoResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TodoResponse>> Create(
        CreateTodoRequest request, CancellationToken cancellationToken)
    {
        var todo = await todoService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = todo.Id }, todo);
    }

    /// <summary>Edita o título e a descrição de uma tarefa.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType<TodoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TodoResponse>> Update(
        int id, UpdateTodoRequest request, CancellationToken cancellationToken)
    {
        var todo = await todoService.UpdateAsync(id, request, cancellationToken);
        return todo is null ? NotFound() : Ok(todo);
    }

    /// <summary>Marca uma tarefa como concluída.</summary>
    [HttpPatch("{id:int}/complete")]
    [ProducesResponseType<TodoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TodoResponse>> Complete(int id, CancellationToken cancellationToken)
    {
        var todo = await todoService.CompleteAsync(id, cancellationToken);
        return todo is null ? NotFound() : Ok(todo);
    }

    /// <summary>Exclui uma tarefa. Tarefas concluídas não podem ser excluídas.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await todoService.DeleteAsync(id, cancellationToken);

        return result switch
        {
            DeleteTodoResult.Deleted => NoContent(),
            DeleteTodoResult.NotFound => NotFound(),
            DeleteTodoResult.AlreadyCompleted => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Tarefa concluída não pode ser excluída.",
                detail: $"A tarefa {id} já foi concluída e por isso não pode ser excluída."),
            _ => throw new InvalidOperationException($"Resultado inesperado: {result}")
        };
    }
}
