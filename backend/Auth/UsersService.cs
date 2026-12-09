using SaborDaVila.Api.Audit;
using SaborDaVila.Api.Common;
using SaborDaVila.Api.Database;

namespace SaborDaVila.Api.Auth;

public class UsersService(UserRepository repository, DbSessionFactory db, AuditService audit)
{
    public async Task<IReadOnlyList<UserSummary>> ListAsync()
    {
        var users = await repository.ListAsync();
        return users.Select(ToSummary).ToList();
    }

    public async Task<UserSummary> CreateAsync(CreateUserInput input)
    {
        var error = input.Validate();
        if (error is not null)
            throw new ValidationException(error);

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(input.Password);

        await using var session = await db.BeginAsync();
        var user = await repository.CreateAsync(
            session, EmailAddress.Normalize(input.Email), passwordHash, input.Name.Trim(), input.Role);
        await audit.RecordAsync(session, "create", "user", $"criou o usuário {Describe(user)}");
        await session.CommitAsync();
        return ToSummary(user);
    }

    public async Task<UserSummary?> UpdateAsync(Guid id, UpdateUserInput input)
    {
        var error = input.Validate();
        if (error is not null)
            throw new ValidationException(error);

        var passwordHash = input.Password is null ? null : BCrypt.Net.BCrypt.HashPassword(input.Password);

        await using var session = await db.BeginAsync();
        var adminCount = await repository.LockAdminsAsync(session);
        var current = await repository.GetForUpdateAsync(session, id);
        if (current is null)
            return null;

        if (current.Role == "admin" && input.Role != "admin" && adminCount <= 1)
            throw new ConflictException("the last admin cannot be demoted");

        var user = await repository.UpdateAsync(session, id, input.Name.Trim(), input.Role, passwordHash);
        var changes = new List<string>();
        if (current.Role != user!.Role) changes.Add($"perfil {current.Role} → {user.Role}");
        if (current.Name != user.Name) changes.Add($"nome '{current.Name}' → '{user.Name}'");
        if (passwordHash is not null) changes.Add("senha redefinida");
        var detail = changes.Count == 0 ? "" : $" ({string.Join(", ", changes)})";

        await audit.RecordAsync(session, "update", "user", $"atualizou o usuário {user.Email}{detail}");
        await session.CommitAsync();
        return ToSummary(user);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        await using var session = await db.BeginAsync();
        var adminCount = await repository.LockAdminsAsync(session);
        var current = await repository.GetForUpdateAsync(session, id);
        if (current is null)
            return false;

        if (current.Role == "admin" && adminCount <= 1)
            throw new ConflictException("the last admin cannot be deleted");

        await repository.DeleteAsync(session, id);
        await audit.RecordAsync(session, "delete", "user", $"excluiu o usuário {Describe(current)}");
        await session.CommitAsync();
        return true;
    }

    private static string Describe(User user) => $"{user.Email} ({user.Name}, {user.Role})";

    private static UserSummary ToSummary(User u) => new(u.Id, u.Email, u.Name, u.Role, u.CreatedAt);
}
