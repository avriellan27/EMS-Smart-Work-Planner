using EMServices.Api.Models.Insights;

namespace EMServices.Api.Services.Insights;

public interface IInsightsDataSource
{
    Task<IReadOnlyList<InsightsTaskRecord>> GetRecordsAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default);
}

public sealed class InsightsDataSourceException(string message, Exception? innerException = null)
    : Exception(message, innerException);
