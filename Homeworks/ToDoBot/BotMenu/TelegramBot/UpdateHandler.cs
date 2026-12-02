using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;
using Telegram.Bot.Types.Enums;

public class UpdateHandler : IUpdateHandler
{
    private static int _pageSize = 5;

    private readonly IUserService _userService;
    private readonly IToDoService _toDoService;
    private readonly IToDoReportService _toDoReportService;
    private readonly IToDoListService _toDoListService;
    private readonly IReadOnlyList<IScenario> _scenarios;
    private readonly IScenarioContextRepository _contextRepository;

    public UpdateHandler(
        IUserService userService,
        IToDoService toDoService,
        IToDoReportService toDoReportService,
        IToDoListService toDoListService,
        IEnumerable<IScenario> scenarios,
        IScenarioContextRepository contextRepository)
    {
        _userService = userService;
        _toDoService = toDoService;
        _toDoReportService = toDoReportService;
        _toDoListService = toDoListService;
        _scenarios = scenarios.ToList();
        _contextRepository = contextRepository;
    }

    public async Task HandleUpdateAsync(
        ITelegramBotClient botClient,
        Update update,
        CancellationToken ct)
    {
        try
        {
            switch (update)
            {
                case { Message: { Text: not null, From: not null } message }:
                    await OnMessageAsync(botClient, update, message, ct);
                    break;
                case { CallbackQuery: { } callbackQuery }:
                    await OnCallbackQueryAsync(botClient, update, callbackQuery, ct);
                    break;
            }
        }
        catch (Exception exception)
        {
            long? chatId = update.Message?.Chat.Id
                ?? update.CallbackQuery?.Message?.Chat.Id;

            if (chatId != null)
            {
                await botClient.SendMessage(
                    chatId,
                    exception.Message,
                    cancellationToken: ct);
            }
        }
    }

    private async Task OnMessageAsync(
        ITelegramBotClient botClient,
        Update update,
        Message message,
        CancellationToken ct)
    {
        string command = message.Text!.Trim();
        long telegramUserId = message.From!.Id;
        ToDoUser? user = await _userService.GetUserAsync(telegramUserId, ct);

        if (command.Equals("/cancel", StringComparison.OrdinalIgnoreCase))
        {
            await _contextRepository.ResetContext(telegramUserId, ct);

            await botClient.SendMessage(
                message.Chat,
                "Сценарий отменён.",
                replyMarkup: user == null
                    ? BotKeyboards.CreateStartKeyboard()
                    : BotKeyboards.CreateMainKeyboard(),
                cancellationToken: ct);

            return;
        }

        ScenarioContext? context =
            await _contextRepository.GetContext(telegramUserId, ct);

        if (context != null)
        {
            await ProcessScenarioAsync(
                botClient,
                context,
                update,
                ct);

            return;
        }

        switch (command.ToLowerInvariant())
        {
            case "/start":
                await HandleStartAsync(botClient, message, user, ct);
                return;
            case "/help":
                await HandleHelpAsync(botClient, message, user, ct);
                return;
            case "/info":
                await HandleInfoAsync(botClient, message, ct);
                return;
            case "/hidekeyboard":
                await HandleHideKeyboardAsync(botClient, message, ct);
                return;
        }

        if (user == null)
        {
            await botClient.SendMessage(
                message.Chat,
                "Сначала зарегистрируйтесь с помощью команды /start.",
                replyMarkup: BotKeyboards.CreateStartKeyboard(),
                cancellationToken: ct);

            return;
        }

        const string findCommand = "/find";
        if (command.Equals(findCommand, StringComparison.OrdinalIgnoreCase) ||
            command.StartsWith(findCommand + " ", StringComparison.OrdinalIgnoreCase))
        {
            await HandleFindAsync(botClient, message, user, command, ct);
            return;
        }

        if (command.Equals("/report", StringComparison.OrdinalIgnoreCase))
        {
            await HandleReportAsync(botClient, message, user, ct);
            return;
        }

        if (command.Equals("/addtask", StringComparison.OrdinalIgnoreCase))
        {
            ScenarioContext addTaskContext = new(ScenarioType.AddTask)
            {
                UserId = telegramUserId
            };

            await ProcessScenarioAsync(
                botClient,
                addTaskContext,
                update,
                ct);

            return;
        }

        if (command.Equals("/show", StringComparison.OrdinalIgnoreCase))
        {
            await HandleShowListsAsync(botClient, message.Chat.Id, user, ct);
            return;
        }

        await botClient.SendMessage(
            message.Chat,
            "Неизвестная команда. Используйте /help для получения справки.",
            cancellationToken: ct);
    }

    private async Task OnCallbackQueryAsync(
        ITelegramBotClient botClient,
        Update update,
        CallbackQuery query,
        CancellationToken ct)
    {
        if (query.Data == null || query.Message == null)
        {
            return;
        }

        await botClient.AnswerCallbackQuery(
            query.Id,
            cancellationToken: ct);

        ToDoUser? user = await _userService.GetUserAsync(query.From.Id, ct);

        if (user == null)
        {
            return;
        }

        ScenarioContext? context =
            await _contextRepository.GetContext(query.From.Id, ct);

        if (context != null)
        {
            await ProcessScenarioAsync(botClient, context, update, ct);
            return;
        }

        CallbackDto callback = CallbackDto.FromString(query.Data);

        switch (callback.Action)
        {
            case "show":
                PagedListCallbackDto showCallback =
                    PagedListCallbackDto.FromString(query.Data);
                await HandleShowTasksByListAsync(
                    botClient,
                    query.Message,
                    user,
                    showCallback,
                    ToDoItemState.Active,
                    ct);
                return;
            case "show_completed":
                PagedListCallbackDto completedCallback =
                    PagedListCallbackDto.FromString(query.Data);
                await HandleShowTasksByListAsync(
                    botClient,
                    query.Message,
                    user,
                    completedCallback,
                    ToDoItemState.Completed,
                    ct);
                return;
            case "showtask":
                ToDoItemCallbackDto showTaskCallback =
                    ToDoItemCallbackDto.FromString(query.Data);
                await HandleShowTaskAsync(
                    botClient,
                    query.Message,
                    user,
                    showTaskCallback.ToDoItemId,
                    ct);
                return;
            case "completetask":
                ToDoItemCallbackDto completeTaskCallback =
                    ToDoItemCallbackDto.FromString(query.Data);
                await HandleCompleteTaskAsync(
                    botClient,
                    query.Message,
                    user,
                    completeTaskCallback.ToDoItemId,
                    ct);
                return;
            case "deletetask":
                ToDoItemCallbackDto deleteTaskCallback =
                    ToDoItemCallbackDto.FromString(query.Data);
                await EnsureTaskBelongsToUserAsync(
                    deleteTaskCallback.ToDoItemId,
                    user,
                    ct);
                await StartScenarioAsync(
                    botClient,
                    update,
                    query.From.Id,
                    ScenarioType.DeleteTask,
                    ct);
                return;
            case "addlist":
                await StartScenarioAsync(
                    botClient,
                    update,
                    query.From.Id,
                    ScenarioType.AddList,
                    ct);
                return;
            case "deletelist":
                await StartScenarioAsync(
                    botClient,
                    update,
                    query.From.Id,
                    ScenarioType.DeleteList,
                    ct);
                return;
        }
    }

    public Task HandleErrorAsync(
        ITelegramBotClient botClient,
        Exception exception,
        HandleErrorSource source,
        CancellationToken ct)
    {
        Console.WriteLine($"Ошибка Telegram ({source}): {exception.Message}");
        return Task.CompletedTask;
    }

    private async Task StartScenarioAsync(
        ITelegramBotClient botClient,
        Update update,
        long telegramUserId,
        ScenarioType scenarioType,
        CancellationToken ct)
    {
        ScenarioContext context = new(scenarioType)
        {
            UserId = telegramUserId
        };

        await ProcessScenarioAsync(botClient, context, update, ct);
    }

    private async Task HandleShowListsAsync(
        ITelegramBotClient botClient,
        long chatId,
        ToDoUser user,
        CancellationToken ct)
    {
        IReadOnlyList<ToDoList> lists =
            await _toDoListService.GetUserLists(user.UserId, ct);

        await botClient.SendMessage(
            chatId,
            "Выберите список",
            replyMarkup: BotKeyboards.CreateShowListsKeyboard(lists),
            cancellationToken: ct);
    }

    private async Task HandleShowTasksByListAsync(
        ITelegramBotClient botClient,
        Message message,
        ToDoUser user,
        PagedListCallbackDto listDto,
        ToDoItemState state,
        CancellationToken ct)
    {
        string listName = "Без списка";

        if (listDto.ToDoListId != null)
        {
            ToDoList list = await _toDoListService.Get(listDto.ToDoListId.Value, ct)
                ?? throw new InvalidOperationException("Список не найден.");

            if (list.User.UserId != user.UserId)
            {
                throw new InvalidOperationException("Список принадлежит другому пользователю.");
            }

            listName = list.Name;
        }

        IReadOnlyList<ToDoItem> allTasks =
            await _toDoService.GetByUserIdAndList(
                user.UserId,
                listDto.ToDoListId,
                ct);

        IReadOnlyList<ToDoItem> tasks = allTasks
            .Where(task => task.State == state)
            .OrderBy(task => task.CreatedAt)
            .ToList();

        if (!tasks.Any())
        {
            InlineKeyboardMarkup? replyMarkup = null;

            if (state == ToDoItemState.Active)
            {
                replyMarkup = new InlineKeyboardMarkup(
                    new[]
                    {
                        new[]
                        {
                            InlineKeyboardButton.WithCallbackData(
                                "☑️Посмотреть выполненные",
                                new PagedListCallbackDto
                                {
                                    Action = "show_completed",
                                    ToDoListId = listDto.ToDoListId,
                                    Page = 0
                                }.ToString())
                        }
                    });
            }

            await botClient.EditMessageText(
                message.Chat.Id,
                message.Id,
                "Задач нет",
                replyMarkup: replyMarkup,
                cancellationToken: ct);
            return;
        }

        IReadOnlyList<KeyValuePair<string, string>> callbackData = tasks
            .Select(task => new KeyValuePair<string, string>(
                task.Name,
                new ToDoItemCallbackDto
                {
                    Action = "showtask",
                    ToDoItemId = task.Id
                }.ToString()))
            .ToList();

        string title = state == ToDoItemState.Active
            ? $"Активные задачи списка \"{listName}\""
            : $"Выполненные задачи списка \"{listName}\"";

        await botClient.EditMessageText(
            message.Chat.Id,
            message.Id,
            title,
            replyMarkup: BuildPagedButtons(callbackData, listDto),
            cancellationToken: ct);
    }

    private async Task HandleShowTaskAsync(
        ITelegramBotClient botClient,
        Message message,
        ToDoUser user,
        Guid taskId,
        CancellationToken ct)
    {
        ToDoItem task = await EnsureTaskBelongsToUserAsync(taskId, user, ct);
        string state = task.State == ToDoItemState.Active
            ? "Активна"
            : "Выполнена";
        string deadline = task.Deadline == default
            ? "не указан"
            : task.Deadline.ToString("dd.MM.yyyy");
        string listName = task.List?.Name ?? "Без списка";
        string responseText = string.Join(
            Environment.NewLine,
            $"Задача: {task.Name}",
            $"Список: {listName}",
            $"Статус: {state}",
            $"Срок: {deadline}",
            $"Создана: {task.CreatedAt:dd.MM.yyyy HH:mm:ss}");

        await botClient.EditMessageText(
            message.Chat.Id,
            message.Id,
            responseText,
            replyMarkup: BotKeyboards.CreateTaskActionsKeyboard(task.Id),
            cancellationToken: ct);
    }

    private async Task HandleCompleteTaskAsync(
        ITelegramBotClient botClient,
        Message message,
        ToDoUser user,
        Guid taskId,
        CancellationToken ct)
    {
        ToDoItem task = await EnsureTaskBelongsToUserAsync(taskId, user, ct);

        await _toDoService.MarkCompletedAsync(task.Id, ct);
        await botClient.EditMessageText(
            message.Chat.Id,
            message.Id,
            $"Задача \"{task.Name}\" отмечена как выполненная.",
            cancellationToken: ct);
    }

    private async Task<ToDoItem> EnsureTaskBelongsToUserAsync(
        Guid taskId,
        ToDoUser user,
        CancellationToken ct)
    {
        ToDoItem task = await _toDoService.Get(taskId, ct)
            ?? throw new InvalidOperationException("Задача не найдена.");

        if (task.User.UserId != user.UserId)
        {
            throw new InvalidOperationException("Задача принадлежит другому пользователю.");
        }

        return task;
    }

    private static InlineKeyboardMarkup BuildPagedButtons(
        IReadOnlyList<KeyValuePair<string, string>> callbackData,
        PagedListCallbackDto listDto)
    {
        int totalPages = (int)Math.Ceiling(callbackData.Count / (double)_pageSize);

        if (listDto.Page >= totalPages)
        {
            throw new ArgumentOutOfRangeException(
                nameof(listDto.Page),
                "Страница не существует.");
        }

        List<InlineKeyboardButton[]> rows = callbackData
            .GetBatchByNumber(_pageSize, listDto.Page)
            .Select(item => new[]
            {
                InlineKeyboardButton.WithCallbackData(item.Key, item.Value)
            })
            .ToList();

        List<InlineKeyboardButton> navigationButtons = new();

        if (listDto.Page > 0)
        {
            navigationButtons.Add(
                InlineKeyboardButton.WithCallbackData(
                    "⬅️",
                    new PagedListCallbackDto
                    {
                        Action = listDto.Action,
                        ToDoListId = listDto.ToDoListId,
                        Page = listDto.Page - 1
                    }.ToString()));
        }

        if (listDto.Page < totalPages - 1)
        {
            navigationButtons.Add(
                InlineKeyboardButton.WithCallbackData(
                    "➡️",
                    new PagedListCallbackDto
                    {
                        Action = listDto.Action,
                        ToDoListId = listDto.ToDoListId,
                        Page = listDto.Page + 1
                    }.ToString()));
        }

        if (navigationButtons.Any())
        {
            rows.Add(navigationButtons.ToArray());
        }

        if (listDto.Action == "show")
        {
            rows.Add(
                new[]
                {
                    InlineKeyboardButton.WithCallbackData(
                        "☑️Посмотреть выполненные",
                        new PagedListCallbackDto
                        {
                            Action = "show_completed",
                            ToDoListId = listDto.ToDoListId,
                            Page = 0
                        }.ToString())
                });
        }

        return new InlineKeyboardMarkup(rows);
    }

    private async Task HandleStartAsync(
        ITelegramBotClient botClient,
        Message message,
        ToDoUser? user,
        CancellationToken ct)
    {
        if (user == null)
        {
            long telegramUserId = message.From!.Id;
            string telegramUserName = message.From.Username ?? $"User_{telegramUserId}";
            user = await _userService.RegisterUserAsync(telegramUserId, telegramUserName, ct);

           await botClient.SendMessage(
                message.Chat,
                $"Привет, {user.TelegramUserName}! Вы зарегистрированы.",
                replyMarkup: BotKeyboards.CreateMainKeyboard(),
                cancellationToken: ct);
            return;
        }

        await botClient.SendMessage(
            message.Chat,
            $"{user.TelegramUserName}, вы уже зарегистрированы.",
            replyMarkup: BotKeyboards.CreateMainKeyboard(),
            cancellationToken: ct);
    }

    private async Task HandleHelpAsync(
        ITelegramBotClient botClient,
        Message message,
        ToDoUser? user,
        CancellationToken ct)
    {
        string responseText;

        if (user == null)
        {
            responseText = string.Join(
                Environment.NewLine,
                "/start - Начало работы",
                "/help - Помощь",
                "/info - Информация");
        }
        else
        {
            responseText = string.Join(
                Environment.NewLine,
                "/help - Помощь",
                "/info - Информация",
                "/find <начало названия> - Найти задачи",
                "/report - Показать статистику по задачам",
                "/addtask - Добавить задачу",
                "/cancel - Отменить текущий сценарий",
                "/show - Показать задачи по спискам");
        }

        ReplyKeyboardMarkup keyboard = user == null
            ? BotKeyboards.CreateStartKeyboard()
            : BotKeyboards.CreateMainKeyboard();

        await botClient.SendMessage(
            message.Chat,
            responseText,
            replyMarkup: keyboard,
            cancellationToken: ct);
    }

    private async Task HandleInfoAsync(
        ITelegramBotClient botClient,
        Message message,
        CancellationToken ct)
    {
        await botClient.SendMessage(
            message.Chat,
            "Версия программы: 1.0. Дата создания: 18.07.2026.",
            cancellationToken: ct);
    }

    private async Task HandleFindAsync(
        ITelegramBotClient botClient,
        Message message,
        ToDoUser user,
        string command,
        CancellationToken ct)
    {
        const string findCommand = "/find";
        string namePrefix = command[findCommand.Length..].Trim();
        IReadOnlyList<ToDoItem> tasks = await _toDoService.FindAsync(user, namePrefix, ct);

        if (!tasks.Any())
        {
            await botClient.SendMessage(
                message.Chat,
                "Подходящие задачи не найдены.",
                cancellationToken: ct);
            return;
        }

        string responseText = "Найденные задачи:";
        foreach (ToDoItem task in tasks)
        {
            string deadline = task.Deadline == default
                ? "не указан"
                : task.Deadline.ToString("dd.MM.yyyy");

            responseText +=
                $"\n{task.Name} — " +
                $"{task.CreatedAt:dd.MM.yyyy HH:mm:ss} — " +
                $"срок: {deadline} — " +
                $"`{task.Id}`";
        }

        await botClient.SendMessage(
            message.Chat,
            responseText,
            parseMode: ParseMode.Markdown,
            cancellationToken: ct);
    }

    private async Task HandleReportAsync(
        ITelegramBotClient botClient,
        Message message,
        ToDoUser user,
        CancellationToken ct)
    {
        (
            int total,
            int completed,
            int active,
            DateTime generatedAt
        ) stats = await _toDoReportService.GetUserStatsAsync(user.UserId, ct);

        string responseText =
            "Статистика по задачам на " +
            $"{stats.generatedAt:dd.MM.yyyy HH:mm:ss}. " +
            $"Всего: {stats.total}; " +
            $"Завершенных: {stats.completed}; " +
            $"Активных: {stats.active};";

        await botClient.SendMessage(
            message.Chat,
            responseText,
            cancellationToken: ct);
    }

    private async Task HandleHideKeyboardAsync(
        ITelegramBotClient botClient,
        Message message,
        CancellationToken ct)
    {
        await botClient.SendMessage(
            message.Chat,
            "Клавиатура скрыта. Чтобы вернуть её, используйте /start.",
            replyMarkup: new ReplyKeyboardRemove(),
            cancellationToken: ct);
    }

    private IScenario GetScenario(ScenarioType scenario)
    {
        return _scenarios.FirstOrDefault(item => item.CanHandle(scenario))
            ?? throw new InvalidOperationException(
                $"Обработчик сценария {scenario} не найден.");
    }

    private async Task ProcessScenarioAsync(
        ITelegramBotClient botClient,
        ScenarioContext context,
        Update update,
        CancellationToken ct)
    {
        IScenario scenario = GetScenario(context.CurrentScenario);
        ScenarioResult result = await scenario.HandleMessageAsync(
            botClient,
            context,
            update,
            ct);

        if (result == ScenarioResult.Completed)
        {
            await _contextRepository.ResetContext(context.UserId, ct);
            return;
        }

        await _contextRepository.SetContext(
            context.UserId,
            context,
            ct);
    }
}
