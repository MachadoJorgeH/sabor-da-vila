using SaborDaVila.Api.Common;

namespace SaborDaVila.Api.Sales;

public class SaleService(SaleRepository repository)
{
    public Task<IReadOnlyList<Sale>> ListAsync(DateTime from, DateTime to) =>
        repository.ListAsync(from, to);

    public async Task<(Sale Sale, bool Created)> CreateAsync(SaleInput input, string? idempotencyKey)
    {
        var error = input.Validate();
        if (error is not null)
            throw new ValidationException(error);

        if (idempotencyKey is not null && await repository.GetByIdempotencyKeyAsync(idempotencyKey) is { } existing)
            return (existing, false);

        if (await repository.CreateAsync(input, idempotencyKey) is { } created)
            return (created, true);

        var winner = await repository.GetByIdempotencyKeyAsync(idempotencyKey!)
            ?? throw new ConflictException("sale with this idempotency key was not found");
        return (winner, false);
    }
}
