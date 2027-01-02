using System.Collections.Concurrent;

namespace EMServices.Api.Services.Insights;

public sealed class InMemoryInsightsSuggestionStore : IInsightsSuggestionStore
{
    private readonly ConcurrentDictionary<string, bool> _states = new(StringComparer.Ordinal);

    public bool IsEnabled(string scopeKey, string suggestionId) =>
        !_states.TryGetValue(BuildKey(scopeKey, suggestionId), out var isEnabled) || isEnabled;

    public bool Toggle(string scopeKey, string suggestionId) =>
        _states.AddOrUpdate(BuildKey(scopeKey, suggestionId), false, static (_, current) => !current);

    private static string BuildKey(string scopeKey, string suggestionId) => $"{scopeKey}\u001f{suggestionId}";
}
