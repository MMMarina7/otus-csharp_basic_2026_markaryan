public class ToDoItemCallbackDto : CallbackDto
{
    public Guid ToDoItemId { get; set; }

    public static new ToDoItemCallbackDto FromString(string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        string[] parts = input.Split('|');

        if (parts.Length < 2 || !Guid.TryParse(parts[1], out Guid toDoItemId))
        {
            throw new ArgumentException("Некорректные данные задачи.", nameof(input));
        }

        return new ToDoItemCallbackDto
        {
            Action = parts[0],
            ToDoItemId = toDoItemId
        };
    }

    public override string ToString()
    {
        return $"{base.ToString()}|{ToDoItemId}";
    }
}
