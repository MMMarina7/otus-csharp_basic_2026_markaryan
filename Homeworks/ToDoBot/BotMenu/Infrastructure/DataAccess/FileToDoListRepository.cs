using System.Text.Json;

public class FileToDoListRepository : IToDoListRepository
{
    private readonly string _basePath;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public FileToDoListRepository(string basePath)
    {
        _basePath = basePath;
        Directory.CreateDirectory(_basePath);
    }

    public async Task<ToDoList?> Get(
        Guid id,
        CancellationToken ct)
    {
        string filePath = GetFilePath(id);

        if (!File.Exists(filePath))
        {
            return null;
        }

        return await ReadList(filePath, ct);
    }

    public async Task<IReadOnlyList<ToDoList>> GetByUserId(
        Guid userId,
        CancellationToken ct)
    {
        List<ToDoList> lists = new();

        foreach (string filePath in Directory.EnumerateFiles(_basePath, "*.json"))
        {
            ct.ThrowIfCancellationRequested();

            ToDoList? list = await ReadList(filePath, ct);

            if (list?.User.UserId == userId)
            {
                lists.Add(list);
            }
        }

        return lists;
    }

    public async Task Add(
        ToDoList list,
        CancellationToken ct)
    {
        string filePath = GetFilePath(list.Id);
        string json = JsonSerializer.Serialize(list, _jsonOptions);

        await File.WriteAllTextAsync(filePath, json, ct);
    }

    public Task Delete(Guid id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        string filePath = GetFilePath(id);

        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        return Task.CompletedTask;
    }

    public async Task<bool> ExistsByName(
        Guid userId,
        string name,
        CancellationToken ct)
    {
        IReadOnlyList<ToDoList> lists = await GetByUserId(userId, ct);

        return lists.Any(list =>
            list.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    private string GetFilePath(Guid id)
    {
        return Path.Combine(_basePath, $"{id}.json");
    }

    private async Task<ToDoList?> ReadList(
        string filePath,
        CancellationToken ct)
    {
        string json = await File.ReadAllTextAsync(filePath, ct);

        return JsonSerializer.Deserialize<ToDoList>(json, _jsonOptions);
    }
}
