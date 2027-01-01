namespace EMServices.Web.Models.ActivityLog;

// One line in the activity log.
public sealed class ActivityEntry
{
    public int Id { get; set; }
    public string UserName { get; set; } = "";
    public string Action { get; set; } = "";
    public DateTime At { get; set; } = DateTime.UtcNow;
}
