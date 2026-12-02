using Telegram.Bot;
using Telegram.Bot.Types;

public class DeleteListScenario : IScenario
{
    private const string ApproveStep = "Approve";
    private const string DeleteStep = "Delete";
    private const string UserDataKey = "User";
    private const string ListDataKey = "List";

    private readonly IUserService _userService;
    private readonly IToDoListService _toDoListService;
    private readonly IToDoService _toDoService;

    public DeleteListScenario(
        IUserService userService,
        IToDoListService toDoListService,
        IToDoService toDoService)
    {
        _userService = userService;
        _toDoListService = toDoListService;
        _toDoService = toDoService;
    }

    public bool CanHandle(ScenarioType scenario)
    {
        return scenario == ScenarioType.DeleteList;
    }

    public async Task<ScenarioResult> HandleMessageAsync(
        ITelegramBotClient bot,
        ScenarioContext context,
        Update update,
        CancellationToken ct)
    {
        return context.CurrentStep switch
        {
            null => await StartScenario(bot, context, update, ct),
            ApproveStep => await RequestConfirmation(bot, context, update, ct),
            DeleteStep => await DeleteList(bot, context, update, ct),
            _ => throw new InvalidOperationException(
                $"Неизвестный шаг сценария: {context.CurrentStep}")
        };
    }

    private async Task<ScenarioResult> StartScenario(
        ITelegramBotClient bot,
        ScenarioContext context,
        Update update,
        CancellationToken ct)
    {
        ToDoUser user = await _userService.GetUserAsync(context.UserId, ct)
            ?? throw new InvalidOperationException("Пользователь не зарегистрирован.");
        IReadOnlyList<ToDoList> lists =
            await _toDoListService.GetUserLists(user.UserId, ct);

        if (!lists.Any())
        {
            await bot.SendMessage(
                GetChatId(update),
                "У вас нет списков для удаления.",
                replyMarkup: BotKeyboards.CreateMainKeyboard(),
                cancellationToken: ct);

            return ScenarioResult.Completed;
        }

        context.Data[UserDataKey] = user;
        context.CurrentStep = ApproveStep;

        await bot.SendMessage(
            GetChatId(update),
            "Для отмены используйте /cancel.",
            replyMarkup: BotKeyboards.CreateCancelKeyboard(),
            cancellationToken: ct);

        await bot.SendMessage(
            GetChatId(update),
            "Выберите список для удаления:",
            replyMarkup: BotKeyboards.CreateDeleteListsKeyboard(lists),
            cancellationToken: ct);

        return ScenarioResult.Transition;
    }

    private async Task<ScenarioResult> RequestConfirmation(
        ITelegramBotClient bot,
        ScenarioContext context,
        Update update,
        CancellationToken ct)
    {
        string data = update.CallbackQuery?.Data
            ?? throw new ArgumentException("Не выбрано действие.", nameof(update));
        ToDoListCallbackDto callback = ToDoListCallbackDto.FromString(data);

        if (callback.Action != "deletelist" || callback.ToDoListId == null)
        {
            throw new ArgumentException("Некорректный выбор списка.", nameof(update));
        }

        ToDoList list = await _toDoListService.Get(callback.ToDoListId.Value, ct)
            ?? throw new InvalidOperationException("Список не найден.");

        if (!context.Data.TryGetValue(UserDataKey, out object? userValue) ||
            userValue is not ToDoUser user ||
            list.User.UserId != user.UserId)
        {
            throw new InvalidOperationException("Список принадлежит другому пользователю.");
        }

        context.Data[ListDataKey] = list;
        context.CurrentStep = DeleteStep;

        await bot.SendMessage(
            GetChatId(update),
            $"Подтверждаете удаление списка {list.Name} и всех его задач?",
            replyMarkup: BotKeyboards.CreateDeleteConfirmationKeyboard(),
            cancellationToken: ct);

        return ScenarioResult.Transition;
    }

    private async Task<ScenarioResult> DeleteList(
        ITelegramBotClient bot,
        ScenarioContext context,
        Update update,
        CancellationToken ct)
    {
        string data = update.CallbackQuery?.Data
            ?? throw new ArgumentException("Не выбрано действие.", nameof(update));

        if (data == "no")
        {
            await bot.SendMessage(
                GetChatId(update),
                "Удаление отменено.",
                replyMarkup: BotKeyboards.CreateMainKeyboard(),
                cancellationToken: ct);

            return ScenarioResult.Completed;
        }

        if (data != "yes")
        {
            throw new ArgumentException("Некорректное действие.", nameof(update));
        }

        if (!context.Data.TryGetValue(UserDataKey, out object? userValue) ||
            userValue is not ToDoUser user ||
            !context.Data.TryGetValue(ListDataKey, out object? listValue) ||
            listValue is not ToDoList list)
        {
            throw new InvalidOperationException("В сценарии отсутствуют данные списка.");
        }

        IReadOnlyList<ToDoItem> tasks =
            await _toDoService.GetByUserIdAndList(user.UserId, list.Id, ct);

        foreach (ToDoItem task in tasks)
        {
            await _toDoService.DeleteAsync(task.Id, ct);
        }

        await _toDoListService.Delete(list.Id, ct);

        await bot.SendMessage(
            GetChatId(update),
            $"Список \"{list.Name}\" и его задачи удалены.",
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
