using System.Text.Json.Serialization;

public class ToDoItem
{
    public Guid Id { get; }
    public ToDoUser User { get; }
    public string Name { get; }
    public DateTime CreatedAt { get; }
    public DateTime Deadline { get; }
    public ToDoList? List { get; }
    public ToDoItemState State { get; set; }
    public DateTime? StateChangedAt { get; set; }

    public ToDoItem(
        string name,
        ToDoUser user,
        DateTime deadline,
        ToDoList? list)
        : this(
            Guid.NewGuid(),
            user,
            name,
            DateTime.UtcNow,
            deadline,
            list,
            ToDoItemState.Active,
            null)
    {
    }

    [JsonConstructor]
    public ToDoItem(
        Guid id,
        ToDoUser user,
        string name,
        DateTime createdAt,
        DateTime deadline,
        ToDoList? list,
        ToDoItemState state,
        DateTime? stateChangedAt)
    {
        Id = id;
        User = user;
        Name = name;
        CreatedAt = createdAt;
        Deadline = deadline;
        List = list;
        State = state;
        StateChangedAt = stateChangedAt;
    }
}
