using System.Globalization;
using System.Security.Claims;
using SaborDaVila.Api.Database;

namespace SaborDaVila.Api.Audit;

public class AuditService(AuditRepository repository, IHttpContextAccessor httpContextAccessor)
{
    private static readonly NumberFormatInfo BrazilianMoney = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
        NumberDecimalDigits = 2
    };

    public Task RecordAsync(DbSession session, string action, string entity, string description)
    {
        var user = httpContextAccessor.HttpContext?.User;
        var userEmail = user?.FindFirstValue("email") ?? "system";
        Guid? userId = Guid.TryParse(user?.FindFirstValue("sub"), out var parsed) ? parsed : null;

        return repository.RecordAsync(session, action, entity, description, userId, userEmail);
    }

    public Task<IReadOnlyList<AuditLogEntry>> ListAsync(DateTime from, DateTime to, int limit) =>
        repository.ListAsync(from, to, limit);

    public static string Money(long cents) => $"R$ {(cents / 100m).ToString("N", BrazilianMoney)}";
}
