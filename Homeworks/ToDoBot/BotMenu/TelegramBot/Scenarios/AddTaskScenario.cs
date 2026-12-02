using System.Globalization;
using Telegram.Bot;
using Telegram.Bot.Types;

public class AddTaskScenario : IScenario
{
    private const string NameStep = "Name";
    private const string DeadlineStep = "Deadline";
    private const string ListStep = "List";
    private const string UserDataKey = "User";
    private const string NameDataKey = "Name";
    private const string DeadlineDataKey = "Deadline";

    private readonly IUserService _userService;
    private readonly IToDoService _toDoService;
    private readonly IToDoListService _toDoListService;

    public AddTaskScenario(
        IUserService userService,
        IToDoService toDoService,
        IToDoListService toDoListService)
    {
        _userService = userService;
        _toDoService = toDoService;
        _toDoListService = toDoListService;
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
        return context.CurrentStep switch
        {
            null => await StartScenarioAsync(bot, context, update, ct),
            NameStep => await SaveNameAsync(bot, context, update, ct),
            DeadlineStep => await SaveDeadlineAsync(bot, context, update, ct),
            ListStep => await SaveListAsync(bot, context, update, ct),
            _ => throw new InvalidOperationException(
                $"Неизвестный шаг сценария: {context.CurrentStep}")
        };
    }

    private async Task<ScenarioResult> StartScenarioAsync(
        ITelegramBotClient bot,
        ScenarioContext context,
        Update update,
        CancellationToken ct)
    {
        ToDoUser user = await _userService.GetUserAsync(context.UserId, ct)
            ?? throw new InvalidOperationException("Пользователь не зарегистрирован.");

        context.Data[UserDataKey] = user;
        context.CurrentStep = NameStep;

        await bot.SendMessage(
            GetChatId(update),
            "Введите название задачи:",
            replyMarkup: BotKeyboards.CreateCancelKeyboard(),
            cancellationToken: ct);

        return ScenarioResult.Transition;
    }

    private async Task<ScenarioResult> SaveNameAsync(
        ITelegramBotClient bot,
        ScenarioContext context,
        Update update,
        CancellationToken ct)
    {
        Message message = update.Message
            ?? throw new ArgumentException("Ожидалось текстовое сообщение.", nameof(update));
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
        Update update,
        CancellationToken ct)
    {
        Message message = update.Message
            ?? throw new ArgumentException("Ожидалось текстовое сообщение.", nameof(update));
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

        context.Data[DeadlineDataKey] = deadline;
        context.CurrentStep = ListStep;

        IReadOnlyList<ToDoList> lists =
            await _toDoListService.GetUserLists(user.UserId, ct);

        await bot.SendMessage(
            message.Chat,
            "Выберите список:",
            replyMarkup: BotKeyboards.CreateTaskListKeyboard(lists),
            cancellationToken: ct);

        return ScenarioResult.Transition;
    }

    private async Task<ScenarioResult> SaveListAsync(
        ITelegramBotClient bot,
        ScenarioContext context,
        Update update,
        CancellationToken ct)
    {
        string data = update.CallbackQuery?.Data
            ?? throw new ArgumentException("Не выбран список.", nameof(update));
        ToDoListCallbackDto callback = ToDoListCallbackDto.FromString(data);

        if (callback.Action != "selectlist")
        {
            throw new ArgumentException("Некорректный выбор списка.", nameof(update));
        }

        if (!context.Data.TryGetValue(UserDataKey, out object? userValue) ||
            userValue is not ToDoUser user ||
            !context.Data.TryGetValue(NameDataKey, out object? nameValue) ||
            nameValue is not string name ||
            !context.Data.TryGetValue(DeadlineDataKey, out object? deadlineValue) ||
            deadlineValue is not DateTime deadline)
        {
            throw new InvalidOperationException("В сценарии отсутствуют данные задачи.");
        }

        ToDoList? list = null;

        if (callback.ToDoListId != null)
        {
            list = await _toDoListService.Get(callback.ToDoListId.Value, ct)
                ?? throw new InvalidOperationException("Список не найден.");

            if (list.User.UserId != user.UserId)
            {
                throw new InvalidOperationException("Список принадлежит другому пользователю.");
            }
        }

        ToDoItem task = await _toDoService.AddAsync(
            user,
            name,
            deadline,
            list,
            ct);

        await bot.SendMessage(
            GetChatId(update),
            $"Задача \"{task.Name}\" добавлена. Id: {task.Id}",
            replyMarkup: BotKeyboards.CreateMainKeyboard(),
            cancellationToken: ct);

        return ScenarioResult.Completed;
    }

    private static long GetChatId(Update update)
    {
        return update.Message?.Chat.Id
            ?? update.CallbackQuery?.Message?.Chat.Id
            ?? throw new ArgumentException("Не удалось определить чат.", nameof(update));
    }
}
