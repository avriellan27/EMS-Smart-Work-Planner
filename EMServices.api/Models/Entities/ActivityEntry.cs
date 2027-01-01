namespace EMServices.Api.Models.Entities;

// Table: ActivityLog. One row per action anyone takes. (Faith)
public sealed class ActivityEntry
{
    public int Id { get; set; }
    public string UserName { get; set; } = "";
    public string Action { get; set; } = "";
    public DateTime At { get; set; } = DateTime.UtcNow; // UTC
}
