public interface IToDoService
{
    Task<ToDoItem?> Get(Guid toDoItemId, CancellationToken ct);

    Task<IReadOnlyList<ToDoItem>> GetAllByUserIdAsync(Guid userId, CancellationToken ct);

    Task<IReadOnlyList<ToDoItem>> GetActiveByUserIdAsync(Guid userId, CancellationToken ct);

    Task<ToDoItem> AddAsync(
        ToDoUser user,
        string name,
        DateTime deadline,
        ToDoList? list,
        CancellationToken ct);

    Task<IReadOnlyList<ToDoItem>> GetByUserIdAndList(
        Guid userId,
        Guid? listId,
        CancellationToken ct);

    Task MarkCompletedAsync(Guid id, CancellationToken ct);

    Task DeleteAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<ToDoItem>> FindAsync(ToDoUser user, string namePrefix, CancellationToken ct);
}
