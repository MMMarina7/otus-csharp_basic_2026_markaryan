public class PagedListCallbackDto : ToDoListCallbackDto
{
    public int Page { get; set; }

    public static new PagedListCallbackDto FromString(string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        string[] parts = input.Split('|');
        Guid? listId = null;

        if (parts.Length > 1 && Guid.TryParse(parts[1], out Guid parsedListId))
        {
            listId = parsedListId;
        }

        if (parts.Length < 3 || !int.TryParse(parts[2], out int page) || page < 0)
        {
            throw new ArgumentException("Некорректный номер страницы.", nameof(input));
        }

        return new PagedListCallbackDto
        {
            Action = parts[0],
            ToDoListId = listId,
            Page = page
        };
    }

    public override string ToString()
    {
        return $"{base.ToString()}|{Page}";
    }
}
