#nullable enable annotations
using Tag = System.Collections.Generic.KeyValuePair<string, object>;

namespace Abp.OpenTelemetry.Metric.SLO;

public class Objective
{
    public Objective(string objectiveName, ObjectivePercentile objectivePercentile)
        : this(objectiveName, objectivePercentile, default, ObjectiveType.SuccessRate) { }

    public Objective(string objectiveName, ObjectivePercentile objectivePercentile,
        ObjectiveLatency objectiveLatencyThreshold, ObjectiveType objectiveType)
    {
        ObjectiveName = objectiveName;
        ObjectivePercentile = objectivePercentile;
        ObjectiveLatencyThreshold = objectiveLatencyThreshold;
        ObjectiveType = objectiveType;
    }

    public ObjectiveLatency ObjectiveLatencyThreshold { get; }
    public string ObjectiveName { get; }
    public ObjectivePercentile ObjectivePercentile { get; }
    public ObjectiveType ObjectiveType { get; }

    private Tag[] Labels() =>
        [new("objective.name", ObjectiveName), new("objective.percentile", (int)ObjectivePercentile / 10d)];

    public Tag[] GetCallCountTags(List<Tag> callTags) =>
        ObjectiveType == ObjectiveType.LatencyThreshold ? [.. callTags] : [.. Labels(), .. callTags];

    public Tag[] GetCallDurationTags(List<Tag> callTags) =>
        ObjectiveType == ObjectiveType.SuccessRate ? [.. callTags] :
        [.. Labels(), new("objective.latency_threshold", (int)ObjectiveLatencyThreshold / 1000d), .. callTags];
}
