namespace EMServices.Api.Services;

public sealed class DemoAlertGenerator(IServiceProvider serviceProvider, ILogger<DemoAlertGenerator> logger) : BackgroundService
{
    // This periodic sample stands in for the real Operations Centre link, which is out of scope.
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = serviceProvider.CreateScope();
                var alertService = scope.ServiceProvider.GetRequiredService<IOpsAlertService>();
                alertService.CreateDemoAlert();
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to add a demo Ops Centre alert.");
            }
        }
    }
}
