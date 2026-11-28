using System.Text.Json;

public class FileToDoRepository : IToDoRepository
{
    private const string IndexFileName = "index.json";

    private readonly string _basePath;
    private readonly string _indexFilePath;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public FileToDoRepository(string basePath)
    {
        _basePath = basePath;
        _indexFilePath = Path.Combine(_basePath, IndexFileName);

        Directory.CreateDirectory(_basePath);
        EnsureIndexExists();
    }

    public async Task<IReadOnlyList<ToDoItem>> GetAllByUserIdAsync(
        Guid userId,
        CancellationToken ct)
    {
        string userDirectoryPath = GetUserDirectoryPath(userId);

        if (!Directory.Exists(userDirectoryPath))
        {
            return Array.Empty<ToDoItem>();
        }

        List<ToDoItem> tasks = new();

        foreach (string filePath in Directory.EnumerateFiles(userDirectoryPath, "*.json"))
        {
            ct.ThrowIfCancellationRequested();

            ToDoItem? task = await ReadTaskAsync(filePath, ct);

            if (task != null)
            {
                tasks.Add(task);
            }
        }

        return tasks;
    }

    public async Task<IReadOnlyList<ToDoItem>> GetActiveByUserIdAsync(
        Guid userId,
        CancellationToken ct)
    {
        IReadOnlyList<ToDoItem> tasks = await GetAllByUserIdAsync(userId, ct);

        return tasks
            .Where(task => task.State == ToDoItemState.Active)
            .ToList();
    }

    public async Task<ToDoItem?> GetAsync(
        Guid id,
        CancellationToken ct)
    {
        Dictionary<Guid, Guid> index = await ReadIndexAsync(ct);

        if (!index.TryGetValue(id, out Guid userId))
        {
            return null;
        }

        string filePath = GetTaskFilePath(userId, id);

        if (!File.Exists(filePath))
        {
            return null;
        }

        return await ReadTaskAsync(filePath, ct);
    }

    public async Task AddAsync(
        ToDoItem item,
        CancellationToken ct)
    {
        string userDirectoryPath = GetUserDirectoryPath(item.User.UserId);
        Directory.CreateDirectory(userDirectoryPath);

        await WriteTaskAsync(item, ct);

        Dictionary<Guid, Guid> index = await ReadIndexAsync(ct);
        index[item.Id] = item.User.UserId;
        await WriteIndexAsync(index, ct);
    }

    public async Task UpdateAsync(
        ToDoItem item,
        CancellationToken ct)
    {
        string filePath = GetTaskFilePath(item.User.UserId, item.Id);

        if (File.Exists(filePath))
        {
            await WriteTaskAsync(item, ct);
        }
    }

    public async Task DeleteAsync(
        Guid id,
        CancellationToken ct)
    {
        Dictionary<Guid, Guid> index = await ReadIndexAsync(ct);

        if (!index.TryGetValue(id, out Guid userId))
        {
            return;
        }

        string filePath = GetTaskFilePath(userId, id);

        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        index.Remove(id);
        await WriteIndexAsync(index, ct);
    }

    public async Task<bool> ExistsByNameAsync(
        Guid userId,
        string name,
        CancellationToken ct)
    {
        IReadOnlyList<ToDoItem> tasks = await GetAllByUserIdAsync(userId, ct);

        return tasks.Any(task =>
            task.Name.Equals(
                name,
                StringComparison.OrdinalIgnoreCase));
    }

    public async Task<int> CountActiveAsync(
        Guid userId,
        CancellationToken ct)
    {
        IReadOnlyList<ToDoItem> tasks = await GetAllByUserIdAsync(userId, ct);

        return tasks.Count(task => task.State == ToDoItemState.Active);
    }

    public async Task<IReadOnlyList<ToDoItem>> FindAsync(
        Guid userId,
        Func<ToDoItem, bool> predicate,
        CancellationToken ct)
    {
        IReadOnlyList<ToDoItem> tasks = await GetAllByUserIdAsync(userId, ct);

        return tasks.Where(predicate).ToList();
    }

    private string GetUserDirectoryPath(Guid userId)
    {
        return Path.Combine(_basePath, userId.ToString());
    }

    private string GetTaskFilePath(Guid userId, Guid taskId)
    {
        return Path.Combine(
            GetUserDirectoryPath(userId),
            $"{taskId}.json");
    }

    private async Task<ToDoItem?> ReadTaskAsync(
        string filePath,
        CancellationToken ct)
    {
        string json = await File.ReadAllTextAsync(filePath, ct);

        return JsonSerializer.Deserialize<ToDoItem>(json, _jsonOptions);
    }

    private async Task WriteTaskAsync(
        ToDoItem item,
        CancellationToken ct)
    {
        string filePath = GetTaskFilePath(item.User.UserId, item.Id);
        string json = JsonSerializer.Serialize(item, _jsonOptions);

        await File.WriteAllTextAsync(filePath, json, ct);
    }

    private async Task<Dictionary<Guid, Guid>> ReadIndexAsync(
        CancellationToken ct)
    {
        string json = await File.ReadAllTextAsync(_indexFilePath, ct);

        return JsonSerializer.Deserialize<Dictionary<Guid, Guid>>(
                json,
                _jsonOptions)
            ?? new Dictionary<Guid, Guid>();
    }

    private async Task WriteIndexAsync(
        Dictionary<Guid, Guid> index,
        CancellationToken ct)
    {
        string json = JsonSerializer.Serialize(index, _jsonOptions);

        await File.WriteAllTextAsync(_indexFilePath, json, ct);
    }

    private void EnsureIndexExists()
    {
        if (File.Exists(_indexFilePath))
        {
            return;
        }

        Dictionary<Guid, Guid> index = BuildIndex();
        string json = JsonSerializer.Serialize(index, _jsonOptions);

        File.WriteAllText(_indexFilePath, json);
    }

    private Dictionary<Guid, Guid> BuildIndex()
    {
        Dictionary<Guid, Guid> index = new();

        foreach (string directoryPath in Directory.EnumerateDirectories(_basePath))
        {
            string? directoryName = Path.GetFileName(directoryPath);

            if (!Guid.TryParse(directoryName, out Guid userId))
            {
                continue;
            }

            foreach (string filePath in Directory.EnumerateFiles(directoryPath, "*.json"))
            {
                string? fileName = Path.GetFileNameWithoutExtension(filePath);

                if (Guid.TryParse(fileName, out Guid taskId))
                {
                    index[taskId] = userId;
                }
            }
        }

        return index;
    }
}
