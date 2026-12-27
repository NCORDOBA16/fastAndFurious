using FastAndFurious.Domain.Exceptions;
using FastAndFurious.Domain.Settlement;

namespace FastAndFurious.Tests.Domain;

[TestFixture]
public sealed class SettlementServiceTests
{
    private readonly SettlementService _sut = new();

    [Test]
    [Category("Oficial")]
    public void Settle_FourKgDeclared80000_MatchesOfficialExample1()
    {
        var result = _sut.Settle(Request(0.4m, 0.3m, 0.2m, 4m, 80000m), Defaults());

        Assert.Multiple(() =>
        {
            Assert.That(result.VolumeM3, Is.EqualTo(0.024m));
            Assert.That(result.ValorBruto, Is.EqualTo(45000.00m));
            Assert.That(result.PorcentajeDeclarado, Is.EqualTo(0.010m));
            Assert.That(result.CargoDeclarado, Is.EqualTo(450.00m));
            Assert.That(result.Subtotal, Is.EqualTo(45450.00m));
            Assert.That(result.Iva, Is.EqualTo(8635.50m));
            Assert.That(result.Total, Is.EqualTo(54085.50m));
        });
    }

    [Test]
    [Category("Oficial")]
    public void Settle_EightKgDeclared600000_MatchesOfficialExample2()
    {
        var result = _sut.Settle(Request(0.5m, 0.5m, 0.4m, 8m, 600000m), Defaults());

        Assert.Multiple(() =>
        {
            Assert.That(result.VolumeM3, Is.EqualTo(0.100m));
            Assert.That(result.ValorBruto, Is.EqualTo(51000.00m));
            Assert.That(result.PorcentajeDeclarado, Is.EqualTo(0.025m));
            Assert.That(result.CargoDeclarado, Is.EqualTo(1275.00m));
            Assert.That(result.Subtotal, Is.EqualTo(52275.00m));
            Assert.That(result.Iva, Is.EqualTo(9932.25m));
            Assert.That(result.Total, Is.EqualTo(62207.25m));
        });
    }

    [Test]
    [Category("Oficial")]
    public void Settle_FifteenKgDeclared1200000_MatchesOfficialExample3()
    {
        var result = _sut.Settle(Request(1.0m, 1.0m, 1.0m, 15m, 1200000m), Defaults());

        Assert.Multiple(() =>
        {
            Assert.That(result.VolumeM3, Is.EqualTo(1.000m));
            Assert.That(result.ValorBruto, Is.EqualTo(65000.00m));
            Assert.That(result.PorcentajeDeclarado, Is.EqualTo(0.040m));
            Assert.That(result.CargoDeclarado, Is.EqualTo(2600.00m));
            Assert.That(result.Subtotal, Is.EqualTo(67600.00m));
            Assert.That(result.Iva, Is.EqualTo(12844.00m));
            Assert.That(result.Total, Is.EqualTo(80444.00m));
        });
    }

    [Test]
    [Category("Oficial")]
    public void Settle_FivePointOneKg_ChargesProportionalExtraKilogram()
    {
        var result = _sut.Settle(Request(0.2m, 0.2m, 0.2m, 5.1m, 80000m), Defaults());

        Assert.That(result.ValorBruto, Is.EqualTo(45200.00m));
    }

    [Test]
    [Category("Oficial")]
    public void Settle_DeclaredValue1500000_IsAllowed()
    {
        var result = _sut.Settle(Request(0.2m, 0.2m, 0.2m, 4m, 1500000m), Defaults());

        Assert.That(result.PorcentajeDeclarado, Is.EqualTo(0.040m));
    }

    [Test]
    [Category("Oficial")]
    public void Settle_DeclaredValue1500001_ThrowsBusinessRule()
    {
        Assert.That(
            () => _sut.Settle(Request(0.2m, 0.2m, 0.2m, 4m, 1500001m), Defaults()),
            Throws.TypeOf<BusinessRuleException>().And.Property("Code").EqualTo("DECLARED_VALUE_LIMIT"));
    }

    [Test]
    [Category("Oficial")]
    public void Settle_VolumeExactly1_2_IsAllowed()
    {
        var result = _sut.Settle(Request(1.2m, 1.0m, 1.0m, 4m, 80000m), Defaults());

        Assert.That(result.VolumeM3, Is.EqualTo(1.2m));
    }

    [Test]
    [Category("Oficial")]
    public void Settle_Volume1_21_ThrowsBusinessRule()
    {
        Assert.That(
            () => _sut.Settle(Request(1.1m, 1.1m, 1.0m, 4m, 80000m), Defaults()),
            Throws.TypeOf<BusinessRuleException>().And.Property("Code").EqualTo("VOLUME_LIMIT"));
    }

    [Test]
    [Category("Oficial")]
    public void Settle_WeightExactlyFive_UsesBaseTariff()
    {
        var result = _sut.Settle(Request(0.2m, 0.2m, 0.2m, 5.0m, 80000m), Defaults());

        Assert.That(result.ValorBruto, Is.EqualTo(45000.00m));
    }

    [Test]
    public void Settle_UsesTariffsFromParameters_NotHardcodedDefaults()
    {
        var baseline = Defaults();
        var custom = new TariffParameters
        {
            TarifaBase = 50000m,
            PesoBaseKg = baseline.PesoBaseKg,
            ValorKgAdicional = baseline.ValorKgAdicional,
            TopeValorDeclarado = baseline.TopeValorDeclarado,
            TopeVolumenM3 = baseline.TopeVolumenM3,
            IvaTasa = 0.10m,
            Ranges = baseline.Ranges
        };
        var result = _sut.Settle(Request(0.2m, 0.2m, 0.2m, 4m, 80000m), custom);

        Assert.Multiple(() =>
        {
            Assert.That(result.ValorBruto, Is.EqualTo(50000.00m));
            Assert.That(result.CargoDeclarado, Is.EqualTo(500.00m));
            Assert.That(result.Iva, Is.EqualTo(5050.00m));
        });
    }

    [Test]
    public void Settle_WeightNotPositive_ThrowsContractValidation()
    {
        Assert.That(
            () => _sut.Settle(Request(0.2m, 0.2m, 0.2m, 0m, 80000m), Defaults()),
            Throws.TypeOf<ContractValidationException>());
    }

    [Test]
    public void Settle_DeclaredValueNotInteger_ThrowsContractValidation()
    {
        Assert.That(
            () => _sut.Settle(Request(0.2m, 0.2m, 0.2m, 4m, 80000.5m), Defaults()),
            Throws.TypeOf<ContractValidationException>());
    }

    [Test]
    public void Settle_RangeBoundary100000_UsesInclusiveOnePercent()
    {
        var result = _sut.Settle(Request(0.2m, 0.2m, 0.2m, 4m, 100000m), Defaults());
        Assert.That(result.PorcentajeDeclarado, Is.EqualTo(0.010m));
    }

    [Test]
    public void Settle_RangeBoundary100000Point01_UsesOnePointFivePercent()
    {
        var parameters = Defaults();
        var result = _sut.Settle(Request(0.2m, 0.2m, 0.2m, 4m, 100001m), parameters);
        Assert.That(result.PorcentajeDeclarado, Is.EqualTo(0.015m));
    }

    private static SettlementRequest Request(decimal l, decimal w, decimal h, decimal kg, decimal declared) => new()
    {
        LengthM = l,
        WidthM = w,
        HeightM = h,
        WeightKg = kg,
        DeclaredValue = declared
    };

    internal static TariffParameters Defaults() => new()
    {
        TarifaBase = 45000m,
        PesoBaseKg = 5m,
        ValorKgAdicional = 2000m,
        TopeValorDeclarado = 1500000m,
        TopeVolumenM3 = 1.2m,
        IvaTasa = 0.19m,
        Ranges =
        [
            new DeclaredValueRange { MinExclusive = 0m, MaxInclusive = 100000m, Rate = 0.010m },
            new DeclaredValueRange { MinExclusive = 100000m, MaxInclusive = 500000m, Rate = 0.015m },
            new DeclaredValueRange { MinExclusive = 500000m, MaxInclusive = 750000m, Rate = 0.025m },
            new DeclaredValueRange { MinExclusive = 750000m, MaxInclusive = 1000000m, Rate = 0.030m },
            new DeclaredValueRange { MinExclusive = 1000000m, MaxInclusive = 1500000m, Rate = 0.040m }
        ]
    };
}
