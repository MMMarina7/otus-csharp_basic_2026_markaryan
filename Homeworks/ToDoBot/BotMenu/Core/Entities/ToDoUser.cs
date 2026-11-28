using System.Text.Json.Serialization;

public class ToDoUser
{
    public Guid UserId { get; }
    public long TelegramUserId { get; }
    public string TelegramUserName { get; }
    public DateTime RegisteredAt { get; }

    public ToDoUser(long telegramUserId, string telegramUserName)
        : this(
            Guid.NewGuid(),
            telegramUserId,
            telegramUserName,
            DateTime.UtcNow)
    {
    }

    [JsonConstructor]
    public ToDoUser(
        Guid userId,
        long telegramUserId,
        string telegramUserName,
        DateTime registeredAt)
    {
        UserId = userId;
        TelegramUserId = telegramUserId;
        TelegramUserName = telegramUserName;
        RegisteredAt = registeredAt;
    }
}
