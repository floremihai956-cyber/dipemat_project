namespace Dipemat.Domain.Tenants;

/// <summary>ANALISI.md section 4. Subscription expiry is not a status: it comes from the subscription.</summary>
public enum TenantStatus
{
    /// <summary>Configuration incomplete.</summary>
    Draft,

    /// <summary>Free.</summary>
    Available,

    /// <summary>Held during a payment.</summary>
    Reserved,

    /// <summary>Paid, waiting for the owner to register.</summary>
    AwaitingOwner,

    /// <summary>Owner registered.</summary>
    Active,

    /// <summary>Blocked by the platform.</summary>
    Suspended,

    /// <summary>Closed, never reassigned.</summary>
    Retired,
}
