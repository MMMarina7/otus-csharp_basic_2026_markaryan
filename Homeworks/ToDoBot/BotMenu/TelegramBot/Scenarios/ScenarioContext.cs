public class ScenarioContext
{
    public long UserId { get; set; }
    public ScenarioType CurrentScenario { get; }
    public string? CurrentStep { get; set; }
    public Dictionary<string, object> Data { get; }

    public ScenarioContext(ScenarioType scenario)
    {
        CurrentScenario = scenario;
        Data = new Dictionary<string, object>();
    }
}
