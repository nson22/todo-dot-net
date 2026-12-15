namespace TodoApi.Domain;

public class TodoItem
{
    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsCompleted { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    /// <summary>Somente tarefas não concluídas podem ser excluídas.</summary>
    public bool CanBeDeleted => !IsCompleted;

    // Construtor usado pelo EF Core.
    private TodoItem() { }

    public TodoItem(string title, string? description)
    {
        SetContent(title, description);
        CreatedAt = DateTime.UtcNow;
    }

    public void Update(string title, string? description)
    {
        SetContent(title, description);
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkAsCompleted()
    {
        if (IsCompleted)
            return;

        IsCompleted = true;
        CompletedAt = DateTime.UtcNow;
        UpdatedAt = CompletedAt;
    }

    private void SetContent(string title, string? description)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("O título é obrigatório.", nameof(title));

        Title = title.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
