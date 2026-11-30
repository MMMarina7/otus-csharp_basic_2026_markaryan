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
                    new KeyboardButton("/showalltasks")
                },
                new[]
                {
                    new KeyboardButton("/showtasks"),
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
}
