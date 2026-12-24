
namespace OptiPanel;
public sealed class OptimizationItem
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Category { get; init; }
    public required string Description { get; init; }
    public required string Risk { get; init; }
    public required string Hive { get; init; }
    public required string KeyPath { get; init; }
    public required string ValueName { get; init; }
    public required object TargetValue { get; init; }
    public string ValueKind { get; init; } = "DWord";
    public string Recommendation { get; init; } = "Изменение обратимо. Проверь результат в своей игре.";
}
public sealed class BackupEntry
{
    public string Id { get; set; } = "";
    public bool Existed { get; set; }
    public string? Kind { get; set; }
    public string? Value { get; set; }
}
