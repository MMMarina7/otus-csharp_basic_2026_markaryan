using System.Text.Json;

public class FileUserRepository : IUserRepository
{
    private readonly string _basePath;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public FileUserRepository(string basePath)
    {
        _basePath = basePath;
        Directory.CreateDirectory(_basePath);
    }

    public async Task<ToDoUser?> GetUserAsync(
        Guid userId,
        CancellationToken ct)
    {
        string filePath = GetFilePath(userId);

        if (!File.Exists(filePath))
        {
            return null;
        }

        return await ReadUserAsync(filePath, ct);
    }

    public async Task<ToDoUser?> GetUserByTelegramUserIdAsync(
        long telegramUserId,
        CancellationToken ct)
    {
        foreach (string filePath in Directory.EnumerateFiles(_basePath, "*.json"))
        {
            ct.ThrowIfCancellationRequested();

            ToDoUser? user = await ReadUserAsync(filePath, ct);

            if (user?.TelegramUserId == telegramUserId)
            {
                return user;
            }
        }

        return null;
    }

    public async Task AddAsync(
        ToDoUser user,
        CancellationToken ct)
    {
        string filePath = GetFilePath(user.UserId);
        string json = JsonSerializer.Serialize(user, _jsonOptions);

        await File.WriteAllTextAsync(filePath, json, ct);
    }

    private string GetFilePath(Guid userId)
    {
        return Path.Combine(_basePath, $"{userId}.json");
    }

    private async Task<ToDoUser?> ReadUserAsync(
        string filePath,
        CancellationToken ct)
    {
        string json = await File.ReadAllTextAsync(filePath, ct);

        return JsonSerializer.Deserialize<ToDoUser>(json, _jsonOptions);
    }
}
