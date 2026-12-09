namespace SaborDaVila.Api.Common;

public static class IdempotencyKey
{
    public const string Header = "Idempotency-Key";
    private const int MaxLength = 100;

    public static string? From(HttpRequest request)
    {
        var value = request.Headers[Header].ToString().Trim();
        if (value.Length == 0)
            return null;
        if (value.Length > MaxLength)
            throw new ValidationException($"{Header} must have at most {MaxLength} characters");
        return value;
    }
}
