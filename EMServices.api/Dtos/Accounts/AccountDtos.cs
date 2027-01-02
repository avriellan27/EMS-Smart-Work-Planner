namespace EMServices.Api.Dtos.Accounts;

// What the API sends back about an account. Never includes the password hash.
public sealed record AccountDto(
    int Id, string Name, string Role, int? BuddyId, string? BuddyName,
    int FailedAttempts, DateTime? LockedUntil, bool IsLocked, DateTime CreatedAt);

public sealed record LoginRequest(string Name, string Password);
public sealed record LoginResponse(string Outcome, AccountDto? Account, int TriesLeft, int SecondsLeft);
public sealed record CreateAccountRequest(string Name, string Password);
public sealed record PasswordRequest(string Password);
public sealed record UpdateAccountRequest(string Name, string Role);
public sealed record BuddyRequest(int BuddyId);
public sealed record TempPasswordResponse(string TempPassword);
public sealed record ActivityDto(int Id, string UserName, string Action, DateTime At);
public sealed record LogRequest(string UserName, string Action);
public sealed record ErrorResponse(string Error);
