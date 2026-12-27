namespace FastAndFurious.Domain.Entities;

public sealed class Usuario
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsBlocked { get; set; }
    public DateTime? BlockedAtUtc { get; set; }
    public int FailedLoginCount { get; set; }
    public DateTime? FailedWindowStartUtc { get; set; }

    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<Venta> Ventas { get; set; } = new List<Venta>();

    public bool IsCurrentlyBlocked(DateTime utcNow, TimeSpan blockDuration)
    {
        if (!IsBlocked || BlockedAtUtc is null)
        {
            return false;
        }

        return utcNow < BlockedAtUtc.Value.Add(blockDuration);
    }

    public void UnblockIfExpired(DateTime utcNow, TimeSpan blockDuration)
    {
        if (IsBlocked && BlockedAtUtc is not null && utcNow >= BlockedAtUtc.Value.Add(blockDuration))
        {
            IsBlocked = false;
            BlockedAtUtc = null;
            FailedLoginCount = 0;
            FailedWindowStartUtc = null;
        }
    }

    public void RegisterFailedLogin(DateTime utcNow, int maxFailedAttempts, TimeSpan window)
    {
        if (FailedWindowStartUtc is null || utcNow - FailedWindowStartUtc.Value > window)
        {
            FailedWindowStartUtc = utcNow;
            FailedLoginCount = 1;
        }
        else
        {
            FailedLoginCount++;
        }

        if (FailedLoginCount >= maxFailedAttempts)
        {
            IsBlocked = true;
            BlockedAtUtc = utcNow;
        }
    }

    public void RegisterSuccessfulLogin()
    {
        FailedLoginCount = 0;
        FailedWindowStartUtc = null;
        IsBlocked = false;
        BlockedAtUtc = null;
    }
}
