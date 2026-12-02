using System.Collections.Concurrent;

public class InMemoryScenarioContextRepository : IScenarioContextRepository
{
    private readonly ConcurrentDictionary<long, ScenarioContext> _contexts = new();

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

        _contexts.TryRemove(userId, out _);

        return Task.CompletedTask;
    }
}
