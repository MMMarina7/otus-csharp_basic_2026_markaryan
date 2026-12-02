using System.Text.Json.Serialization;

public class ToDoList
{
    public Guid Id { get; }
    public string Name { get; }
    public ToDoUser User { get; }
    public DateTime CreatedAt { get; }

    public ToDoList(string name, ToDoUser user)
        : this(
            Guid.NewGuid(),
            name,
            user,
            DateTime.UtcNow)
    {
    }

    [JsonConstructor]
    public ToDoList(
        Guid id,
        string name,
        ToDoUser user,
        DateTime createdAt)
    {
        Id = id;
        Name = name;
        User = user;
        CreatedAt = createdAt;
    }
}
