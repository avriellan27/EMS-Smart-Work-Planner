namespace EMServices.Api.Services.Insights;

public interface IInsightsSuggestionStore
{
    bool IsEnabled(string scopeKey, string suggestionId);
    bool Toggle(string scopeKey, string suggestionId);
}

public sealed class InsightsSuggestionStoreException(string message, Exception? innerException = null)
    : Exception(message, innerException);
