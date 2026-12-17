namespace EMServices.Web.Models;

public sealed record EmptyStateModel(string Title, string Message, string? ButtonText = null, string? ButtonUrl = null);
