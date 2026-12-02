using Telegram.Bot;
using Telegram.Bot.Types;

public class AddListScenario : IScenario
{
    private const string NameStep = "Name";
    private const string UserDataKey = "User";

    private readonly IUserService _userService;
    private readonly IToDoListService _toDoListService;

    public AddListScenario(
        IUserService userService,
        IToDoListService toDoListService)
    {
        _userService = userService;
        _toDoListService = toDoListService;
    }

    public bool CanHandle(ScenarioType scenario)
    {
        return scenario == ScenarioType.AddList;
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
            NameStep => await SaveName(bot, context, update, ct),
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

        context.Data[UserDataKey] = user;
        context.CurrentStep = NameStep;

        await bot.SendMessage(
            GetChatId(update),
            "Введите название списка:",
            replyMarkup: BotKeyboards.CreateCancelKeyboard(),
            cancellationToken: ct);

        return ScenarioResult.Transition;
    }

    private async Task<ScenarioResult> SaveName(
        ITelegramBotClient bot,
        ScenarioContext context,
        Update update,
        CancellationToken ct)
    {
        Message message = update.Message
            ?? throw new ArgumentException("Ожидалось текстовое сообщение.", nameof(update));

        if (!context.Data.TryGetValue(UserDataKey, out object? userValue) ||
            userValue is not ToDoUser user)
        {
            throw new InvalidOperationException("В сценарии отсутствует пользователь.");
        }

        ToDoList list = await _toDoListService.Add(
            user,
            message.Text ?? string.Empty,
            ct);

        await bot.SendMessage(
            message.Chat,
            $"Список \"{list.Name}\" добавлен.",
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
