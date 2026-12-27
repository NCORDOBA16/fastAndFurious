using FastAndFurious.Domain.Exceptions;

namespace FastAndFurious.Domain.ValueObjects;

public sealed class PackageDimensions
{
    public PackageDimensions(decimal lengthM, decimal widthM, decimal heightM)
    {
        if (lengthM <= 0 || widthM <= 0 || heightM <= 0)
        {
            throw new ContractValidationException("Las dimensiones deben ser mayores que cero.");
        }

        LengthM = lengthM;
        WidthM = widthM;
        HeightM = heightM;
    }

    public decimal LengthM { get; }
    public decimal WidthM { get; }
    public decimal HeightM { get; }

    public decimal VolumeM3() => LengthM * WidthM * HeightM;
}
