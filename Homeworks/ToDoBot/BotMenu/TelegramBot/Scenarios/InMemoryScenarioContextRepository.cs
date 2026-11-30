public class InMemoryScenarioContextRepository : IScenarioContextRepository
{
    private readonly Dictionary<long, ScenarioContext> _contexts = new();

    public Task<ScenarioContext?> GetContext(
        long userId,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        _contexts.TryGetValue(userId, out ScenarioContext? context);

        return Task.FromResult(context);
    }

    public Task SetContext(
        long userId,
        ScenarioContext context,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        context.UserId = userId;
        _contexts[userId] = context;

        return Task.CompletedTask;
    }

    public Task ResetContext(
        long userId,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        _contexts.Remove(userId);

        return Task.CompletedTask;
    }
}
