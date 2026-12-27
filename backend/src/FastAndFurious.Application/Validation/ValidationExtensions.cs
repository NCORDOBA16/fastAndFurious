using FastAndFurious.Domain.Exceptions;
using FluentValidation;

namespace FastAndFurious.Application.Validation;

public static class ValidationExtensions
{
    public static async Task EnsureValidAsync<T>(this IValidator<T> validator, T instance, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(instance, ct);
        if (!result.IsValid)
        {
            var errors = result.Errors.Select(e => e.ErrorMessage).Distinct().ToArray();
            throw new ContractValidationException("La solicitud no cumple el contrato.", errors);
        }
    }
}
