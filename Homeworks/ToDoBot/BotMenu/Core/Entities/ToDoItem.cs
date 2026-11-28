using System.Text.Json.Serialization;

public class ToDoItem
{
    public Guid Id { get; }
    public ToDoUser User { get; }
    public string Name { get; }
    public DateTime CreatedAt { get; }
    public ToDoItemState State { get; set; }
    public DateTime? StateChangedAt { get; set; }

    public ToDoItem(string name, ToDoUser user)
        : this(
            Guid.NewGuid(),
            user,
            name,
            DateTime.UtcNow,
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
        ToDoItemState state,
        DateTime? stateChangedAt)
    {
        Id = id;
        User = user;
        Name = name;
        CreatedAt = createdAt;
        State = state;
        StateChangedAt = stateChangedAt;
    }
}
