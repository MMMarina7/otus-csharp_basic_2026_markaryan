using System.Globalization;
using Telegram.Bot;
using Telegram.Bot.Types;

public class AddTaskScenario : IScenario
{
    private const string NameStep = "Name";
    private const string DeadlineStep = "Deadline";
    private const string UserDataKey = "User";
    private const string NameDataKey = "Name";

    private readonly IUserService _userService;
    private readonly IToDoService _toDoService;

    public AddTaskScenario(
        IUserService userService,
        IToDoService toDoService)
    {
        _userService = userService;
        _toDoService = toDoService;
    }

    public bool CanHandle(ScenarioType scenario)
    {
        return scenario == ScenarioType.AddTask;
    }

    public async Task<ScenarioResult> HandleMessageAsync(
        ITelegramBotClient bot,
        ScenarioContext context,
        Update update,
        CancellationToken ct)
    {
        Message message = update.Message
            ?? throw new ArgumentException("Сообщение отсутствует.", nameof(update));

        return context.CurrentStep switch
        {
            null => await StartScenarioAsync(bot, context, message, ct),
            NameStep => await SaveNameAsync(bot, context, message, ct),
            DeadlineStep => await SaveDeadlineAsync(bot, context, message, ct),
            _ => throw new InvalidOperationException(
                $"Неизвестный шаг сценария: {context.CurrentStep}")
        };
    }

    private async Task<ScenarioResult> StartScenarioAsync(
        ITelegramBotClient bot,
        ScenarioContext context,
        Message message,
        CancellationToken ct)
    {
        ToDoUser user = await _userService.GetUserAsync(context.UserId, ct)
            ?? throw new InvalidOperationException("Пользователь не зарегистрирован.");

        context.Data[UserDataKey] = user;
        context.CurrentStep = NameStep;

        await bot.SendMessage(
            message.Chat,
            "Введите название задачи:",
            replyMarkup: BotKeyboards.CreateCancelKeyboard(),
            cancellationToken: ct);

        return ScenarioResult.Transition;
    }

    private async Task<ScenarioResult> SaveNameAsync(
        ITelegramBotClient bot,
        ScenarioContext context,
        Message message,
        CancellationToken ct)
    {
        string name = message.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name))
        {
            await bot.SendMessage(
                message.Chat,
                "Название не может быть пустым. Введите название задачи:",
                replyMarkup: BotKeyboards.CreateCancelKeyboard(),
                cancellationToken: ct);

            return ScenarioResult.Transition;
        }

        context.Data[NameDataKey] = name;
        context.CurrentStep = DeadlineStep;

        await bot.SendMessage(
            message.Chat,
            "Введите срок задачи в формате dd.MM.yyyy:",
            replyMarkup: BotKeyboards.CreateCancelKeyboard(),
            cancellationToken: ct);

        return ScenarioResult.Transition;
    }

    private async Task<ScenarioResult> SaveDeadlineAsync(
        ITelegramBotClient bot,
        ScenarioContext context,
        Message message,
        CancellationToken ct)
    {
        bool parsed = DateTime.TryParseExact(
            message.Text?.Trim(),
            "dd.MM.yyyy",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateTime deadline);

        if (!parsed)
        {
            await bot.SendMessage(
                message.Chat,
                "Неверный формат даты. Введите дату в формате dd.MM.yyyy:",
                replyMarkup: BotKeyboards.CreateCancelKeyboard(),
                cancellationToken: ct);

            return ScenarioResult.Transition;
        }

        if (!context.Data.TryGetValue(UserDataKey, out object? userValue) ||
            userValue is not ToDoUser user)
        {
            throw new InvalidOperationException("В сценарии отсутствует пользователь.");
        }

        if (!context.Data.TryGetValue(NameDataKey, out object? nameValue) ||
            nameValue is not string name)
        {
            throw new InvalidOperationException("В сценарии отсутствует название задачи.");
        }

        ToDoItem task = await _toDoService.AddAsync(
            user,
            name,
            deadline,
            ct);

        await bot.SendMessage(
            message.Chat,
            $"Задача \"{task.Name}\" добавлена. Id: {task.Id}",
            replyMarkup: BotKeyboards.CreateMainKeyboard(),
            cancellationToken: ct);

        return ScenarioResult.Completed;
    }
}
