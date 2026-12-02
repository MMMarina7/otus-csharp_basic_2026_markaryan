public class CallbackDto
{
    public string Action { get; set; } = string.Empty;

    public static CallbackDto FromString(string input)
    {
        ArgumentNullException.ThrowIfNull(input);

        string action = input.Split('|', 2)[0];

        return new CallbackDto
        {
            Action = action
        };
    }

    public override string ToString()
    {
        return Action;
    }
}
