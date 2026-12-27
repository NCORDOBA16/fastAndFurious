using FastAndFurious.Domain.Exceptions;
using FastAndFurious.Domain.ValueObjects;

namespace FastAndFurious.Domain.Settlement;

public sealed class SettlementService
{
    public SettlementResult Settle(SettlementRequest request, TariffParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(parameters);

        if (request.WeightKg <= 0)
        {
            throw new ContractValidationException("El peso debe ser mayor que cero.");
        }

        if (request.DeclaredValue <= 0 || request.DeclaredValue != decimal.Truncate(request.DeclaredValue))
        {
            throw new ContractValidationException("El valor declarado debe ser un entero COP mayor que cero.");
        }

        var dimensions = new PackageDimensions(request.LengthM, request.WidthM, request.HeightM);
        var volume = dimensions.VolumeM3();
        if (volume > parameters.TopeVolumenM3)
        {
            throw new BusinessRuleException(
                $"El volumen {volume} m³ supera el tope de {parameters.TopeVolumenM3} m³.",
                "VOLUME_LIMIT");
        }

        if (request.DeclaredValue > parameters.TopeValorDeclarado)
        {
            throw new BusinessRuleException(
                $"El valor declarado {request.DeclaredValue} supera el tope de {parameters.TopeValorDeclarado}.",
                "DECLARED_VALUE_LIMIT");
        }

        var bruto = CalculateGross(request.WeightKg, parameters);
        var range = ResolveRange(request.DeclaredValue, parameters.Ranges);
        var cargo = new Money(bruto.Amount * range.Rate).Round2AwayFromZero();
        var subtotal = (bruto + cargo).Round2AwayFromZero();
        var iva = new Money(subtotal.Amount * parameters.IvaTasa).Round2AwayFromZero();
        var total = (subtotal + iva).Round2AwayFromZero();

        return new SettlementResult
        {
            VolumeM3 = volume,
            ValorBruto = bruto.Amount,
            PorcentajeDeclarado = range.Rate,
            CargoDeclarado = cargo.Amount,
            Subtotal = subtotal.Amount,
            Iva = iva.Amount,
            Total = total.Amount
        };
    }

    private static Money CalculateGross(decimal weightKg, TariffParameters parameters)
    {
        if (weightKg <= parameters.PesoBaseKg)
        {
            return new Money(parameters.TarifaBase).Round2AwayFromZero();
        }

        var extraKg = Math.Max(0, weightKg - parameters.PesoBaseKg);
        var bruto = parameters.TarifaBase + (parameters.ValorKgAdicional * extraKg);
        return new Money(bruto).Round2AwayFromZero();
    }

    private static DeclaredValueRange ResolveRange(decimal declaredValue, IReadOnlyList<DeclaredValueRange> ranges)
    {
        var match = ranges
            .OrderBy(r => r.MaxInclusive)
            .FirstOrDefault(r => declaredValue > r.MinExclusive && declaredValue <= r.MaxInclusive);

        if (match is null)
        {
            throw new BusinessRuleException(
                "El valor declarado no corresponde a un rango tarifario vigente.",
                "DECLARED_VALUE_LIMIT");
        }

        return match;
    }
}
