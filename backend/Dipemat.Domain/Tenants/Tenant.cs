namespace Dipemat.Domain.Tenants;

/// <summary>
/// A reserved space that one dental studio is assigned to. It has no login and no email.
/// State transitions are added by the signup changes; here only the shape and the rules of the data.
/// </summary>
public sealed class Tenant
{
    public const int CodeMaxLength = 10;
    public const int KeyMaxLength = 64;
    public const int NameMaxLength = 150;

    private Tenant()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>"TN-01", "TN-02"... Unique.</summary>
    public string Code { get; private set; } = string.Empty;

    /// <summary>Random and unique. Never shown, logged or put in a URL.</summary>
    public string TenantKey { get; private set; } = string.Empty;

    /// <summary>Empty until the owner registers.</summary>
    public string? Name { get; set; }

    public TenantStatus Status { get; set; }

    /// <summary>Empty until the owner registers. The relationship to the user comes with Identity.</summary>
    public Guid? OwnerUserId { get; set; }

    public DateTimeOffset? ReservedUntil { get; set; }

    public DateTimeOffset? AssignedAt { get; set; }

    public DateTimeOffset? ActivatedAt { get; set; }

    /// <summary>Concurrency token: PostgreSQL's xmin system column.</summary>
    public uint Version { get; private set; }

    public static Tenant Create(string code, TenantStatus status) => new()
    {
        Id = Guid.CreateVersion7(),
        Code = code,
        TenantKey = Tenants.TenantKey.Generate(),
        Status = status,
    };
}
