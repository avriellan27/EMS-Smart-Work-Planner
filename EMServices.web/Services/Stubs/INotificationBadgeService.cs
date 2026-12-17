namespace EMServices.Web.Services.Stubs;

public interface INotificationBadgeService
{
    Task<int> GetUnreadCountAsync();
}
