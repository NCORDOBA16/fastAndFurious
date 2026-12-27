namespace FastAndFurious.Domain.ValueObjects;

public readonly record struct Money
{
    public Money(decimal amount)
    {
        Amount = amount;
    }

    public decimal Amount { get; }

    public Money Round2AwayFromZero() =>
        new(decimal.Round(Amount, 2, MidpointRounding.AwayFromZero));

    public static Money operator +(Money left, Money right) => new(left.Amount + right.Amount);

    public static Money operator *(Money left, decimal factor) => new(left.Amount * factor);
}
