using Telegram.Bot.Types.ReplyMarkups;

public static class BotKeyboards
{
    public static ReplyKeyboardMarkup CreateStartKeyboard()
    {
        return new ReplyKeyboardMarkup(
            new[]
            {
                new[]
                {
                    new KeyboardButton("/start")
                }
            })
        {
            ResizeKeyboard = true
        };
    }

    public static ReplyKeyboardMarkup CreateMainKeyboard()
    {
        return new ReplyKeyboardMarkup(
            new[]
            {
                new[]
                {
                    new KeyboardButton("/addtask")
                },
                new[]
                {
                    new KeyboardButton("/show"),
                    new KeyboardButton("/report")
                }
            })
        {
            ResizeKeyboard = true
        };
    }

    public static ReplyKeyboardMarkup CreateCancelKeyboard()
    {
        return new ReplyKeyboardMarkup(
            new[]
            {
                new[]
                {
                    new KeyboardButton("/cancel")
                }
            })
        {
            ResizeKeyboard = true
        };
    }

    public static InlineKeyboardMarkup CreateShowListsKeyboard(
        IReadOnlyList<ToDoList> lists)
    {
        List<InlineKeyboardButton[]> rows = new()
        {
            new[]
            {
                InlineKeyboardButton.WithCallbackData(
                    "📌Без списка",
                    new PagedListCallbackDto
                    {
                        Action = "show",
                        ToDoListId = null,
                        Page = 0
                    }.ToString())
            }
        };

        rows.AddRange(lists.Select(list =>
            new[]
            {
                InlineKeyboardButton.WithCallbackData(
                    list.Name,
                    new PagedListCallbackDto
                    {
                        Action = "show",
                        ToDoListId = list.Id,
                        Page = 0
                    }.ToString())
            }));

        rows.Add(
            new[]
            {
                InlineKeyboardButton.WithCallbackData("🆕Добавить", "addlist"),
                InlineKeyboardButton.WithCallbackData("❌Удалить", "deletelist")
            });

        return new InlineKeyboardMarkup(rows);
    }

    public static InlineKeyboardMarkup CreateTaskListKeyboard(
        IReadOnlyList<ToDoList> lists)
    {
        List<InlineKeyboardButton[]> rows = new()
        {
            new[]
            {
                InlineKeyboardButton.WithCallbackData(
                    "📌Без списка",
                    new ToDoListCallbackDto
                    {
                        Action = "selectlist",
                        ToDoListId = null
                    }.ToString())
            }
        };

        rows.AddRange(lists.Select(list =>
            new[]
            {
                InlineKeyboardButton.WithCallbackData(
                    list.Name,
                    new ToDoListCallbackDto
                    {
                        Action = "selectlist",
                        ToDoListId = list.Id
                    }.ToString())
            }));

        return new InlineKeyboardMarkup(rows);
    }

    public static InlineKeyboardMarkup CreateDeleteListsKeyboard(
        IReadOnlyList<ToDoList> lists)
    {
        IEnumerable<InlineKeyboardButton[]> rows = lists.Select(list =>
            new[]
            {
                InlineKeyboardButton.WithCallbackData(
                    list.Name,
                    new ToDoListCallbackDto
                    {
                        Action = "deletelist",
                        ToDoListId = list.Id
                    }.ToString())
            });

        return new InlineKeyboardMarkup(rows);
    }

    public static InlineKeyboardMarkup CreateDeleteConfirmationKeyboard()
    {
        return new InlineKeyboardMarkup(
            new[]
            {
                new[]
                {
                    InlineKeyboardButton.WithCallbackData("✅Да", "yes"),
                    InlineKeyboardButton.WithCallbackData("❌Нет", "no")
                }
            });
    }

    public static InlineKeyboardMarkup CreateTaskActionsKeyboard(Guid taskId)
    {
        return new InlineKeyboardMarkup(
            new[]
            {
                new[]
                {
                    InlineKeyboardButton.WithCallbackData(
                        "✅Выполнить",
                        new ToDoItemCallbackDto
                        {
                            Action = "completetask",
                            ToDoItemId = taskId
                        }.ToString()),
                    InlineKeyboardButton.WithCallbackData(
                        "❌Удалить",
                        new ToDoItemCallbackDto
                        {
                            Action = "deletetask",
                            ToDoItemId = taskId
                        }.ToString())
                }
            });
    }
}
