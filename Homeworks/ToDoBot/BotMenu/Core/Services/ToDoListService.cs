public class ToDoListService : IToDoListService
{
    private const int MaxNameLength = 10;

    private readonly IToDoListRepository _repository;

    public ToDoListService(IToDoListRepository repository)
    {
        _repository = repository;
    }

    public async Task<ToDoList> Add(
        ToDoUser user,
        string name,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Название списка не может быть пустым.",
                nameof(name));
        }

        name = name.Trim();

        if (name.Length > MaxNameLength)
        {
            throw new ArgumentException(
                $"Название списка не может быть длиннее {MaxNameLength} символов.",
                nameof(name));
        }

        bool exists = await _repository.ExistsByName(
            user.UserId,
            name,
            ct);

        if (exists)
        {
            throw new ArgumentException(
                $"Список с названием \"{name}\" уже существует.",
                nameof(name));
        }

        ToDoList list = new(name, user);
        await _repository.Add(list, ct);

        return list;
    }

    public Task<ToDoList?> Get(Guid id, CancellationToken ct)
    {
        return _repository.Get(id, ct);
    }

    public async Task Delete(Guid id, CancellationToken ct)
    {
        ToDoList? list = await _repository.Get(id, ct);

        if (list == null)
        {
            throw new ArgumentException(
                $"Список с идентификатором {id} не найден.",
                nameof(id));
        }

        await _repository.Delete(id, ct);
    }

    public Task<IReadOnlyList<ToDoList>> GetUserLists(
        Guid userId,
        CancellationToken ct)
    {
        return _repository.GetByUserId(userId, ct);
    }
}
