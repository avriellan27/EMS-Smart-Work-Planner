using System.Security.Cryptography;

namespace EMServices.Web.Services.Auth;

// 6 digit codes for sign in and password reset, kept in the session.
public static class VerificationCode
{
    public const string Login = "login";
    public const string Reset = "reset";

    private const int Minutes = 5;
    private const int MaxTries = 5;

    public static string Start(ISession s, int userId, string purpose)
    {
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        s.SetInt32("code.user", userId);
        s.SetString("code.value", code);
        s.SetString("code.purpose", purpose);
        s.SetString("code.expires", DateTime.UtcNow.AddMinutes(Minutes).ToString("O"));
        s.SetInt32("code.tries", 0);
        // Real build: email the code to the officer's work email here.
        return code;
    }

    public static int? PendingUser(ISession s, string purpose) =>
        s.GetString("code.purpose") == purpose ? s.GetInt32("code.user") : null;

    // Demo only: lets the page show the code on screen.
    public static string? DemoCode(ISession s) => s.GetString("code.value");

    // Returns null when the code is right, otherwise an error message.
    // restart = true means they must start again from the first step.
    public static string? Check(ISession s, string purpose, string? code, out bool restart)
    {
        restart = false;
        if (PendingUser(s, purpose) is null) { restart = true; return "Your session has ended. Please start again."; }
        code = (code ?? "").Trim();
        if (code.Length != 6 || !code.All(char.IsDigit)) return "Enter the 6 digit code.";
        if (DateTime.UtcNow > DateTime.Parse(s.GetString("code.expires")!).ToUniversalTime())
            return "This code has expired. Press Resend code.";

        if (code != s.GetString("code.value"))
        {
            var tries = (s.GetInt32("code.tries") ?? 0) + 1;
            s.SetInt32("code.tries", tries);
            if (tries >= MaxTries) { Clear(s); restart = true; return "Too many wrong codes. Please start again."; }
            return $"Wrong code. {MaxTries - tries} tries left.";
        }
        return null;
    }

    public static void Clear(ISession s)
    {
        foreach (var key in new[] { "code.user", "code.value", "code.purpose", "code.expires", "code.tries" })
            s.Remove(key);
    }
}
