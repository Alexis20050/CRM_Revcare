namespace CRM.infrastructure.data;

public sealed class ModuleDefinition
{
    public string ModuleId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Description { get; set; } = "";
    public bool IsImplemented { get; set; }
    public string RequiredDependencies { get; set; } = ""; // Comma-delimited list of parent ModuleIds
}
