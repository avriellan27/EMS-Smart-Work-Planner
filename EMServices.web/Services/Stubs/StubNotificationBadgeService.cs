namespace EMServices.Web.Services.Stubs;

// TODO(Jiayi): replace with real notifications
public sealed class StubNotificationBadgeService : INotificationBadgeService
{
    public Task<int> GetUnreadCountAsync() => Task.FromResult(3);
}
