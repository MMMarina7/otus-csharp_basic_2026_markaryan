using Telegram.Bot;
using Telegram.Bot.Types;

public class DeleteTaskScenario : IScenario
{
    private const string DeleteStep = "Delete";
    private const string TaskDataKey = "Task";

    private readonly IToDoService _toDoService;

    public DeleteTaskScenario(IToDoService toDoService)
    {
        _toDoService = toDoService;
    }

    public bool CanHandle(ScenarioType scenario)
    {
        return scenario == ScenarioType.DeleteTask;
    }

    public async Task<ScenarioResult> HandleMessageAsync(
        ITelegramBotClient bot,
        ScenarioContext context,
        Update update,
        CancellationToken ct)
    {
        return context.CurrentStep switch
        {
            null => await RequestConfirmationAsync(bot, context, update, ct),
            DeleteStep => await DeleteTaskAsync(bot, context, update, ct),
            _ => throw new InvalidOperationException(
                $"Неизвестный шаг сценария: {context.CurrentStep}")
        };
    }

    private async Task<ScenarioResult> RequestConfirmationAsync(
        ITelegramBotClient bot,
        ScenarioContext context,
        Update update,
        CancellationToken ct)
    {
        string data = update.CallbackQuery?.Data
            ?? throw new ArgumentException("Не выбрана задача.", nameof(update));
        ToDoItemCallbackDto callback = ToDoItemCallbackDto.FromString(data);

        if (callback.Action != "deletetask")
        {
            throw new ArgumentException("Некорректный выбор задачи.", nameof(update));
        }

        ToDoItem task = await _toDoService.Get(callback.ToDoItemId, ct)
            ?? throw new InvalidOperationException("Задача не найдена.");

        context.Data[TaskDataKey] = task;
        context.CurrentStep = DeleteStep;

        await bot.SendMessage(
            GetChatId(update),
            $"Подтверждаете удаление задачи \"{task.Name}\"?",
            replyMarkup: BotKeyboards.CreateDeleteConfirmationKeyboard(),
            cancellationToken: ct);

        return ScenarioResult.Transition;
    }

    private async Task<ScenarioResult> DeleteTaskAsync(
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

        if (!context.Data.TryGetValue(TaskDataKey, out object? taskValue) ||
            taskValue is not ToDoItem task)
        {
            throw new InvalidOperationException("В сценарии отсутствуют данные задачи.");
        }

        await _toDoService.DeleteAsync(task.Id, ct);

        await bot.SendMessage(
            GetChatId(update),
            $"Задача \"{task.Name}\" удалена.",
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
