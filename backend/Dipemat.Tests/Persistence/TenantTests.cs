using Dipemat.Domain.Tenants;

namespace Dipemat.Tests.Persistence;

public class TenantTests
{
    [Fact]
    public void A_key_has_43_url_safe_characters()
    {
        for (var i = 0; i < 100; i++)
        {
            Assert.Matches("^[A-Za-z0-9_-]{43}$", TenantKey.Generate());
        }
    }

    [Fact]
    public void Keys_are_unique_over_a_large_sample()
    {
        var keys = Enumerable.Range(0, 100_000).Select(_ => TenantKey.Generate()).ToHashSet();

        Assert.Equal(100_000, keys.Count);
    }

    [Fact]
    public void A_new_tenant_is_unassigned_and_has_its_own_key()
    {
        var first = Tenant.Create("TN-01", TenantStatus.Draft);
        var second = Tenant.Create("TN-02", TenantStatus.Draft);

        Assert.Null(first.Name);
        Assert.Null(first.OwnerUserId);
        Assert.Null(first.ReservedUntil);
        Assert.Null(first.AssignedAt);
        Assert.Null(first.ActivatedAt);
        Assert.NotEqual(first.TenantKey, second.TenantKey);
        Assert.NotEqual(first.Id, second.Id);
        Assert.NotEqual(Guid.Empty, first.Id);
    }

    [Fact]
    public void The_key_does_not_contain_the_code_or_the_id()
    {
        var tenant = Tenant.Create("TN-01", TenantStatus.Draft);

        Assert.DoesNotContain("TN-01", tenant.TenantKey);
        Assert.DoesNotContain(tenant.Id.ToString("N"), tenant.TenantKey);
    }
}
