namespace SaaSLoginConfigurator.Domain.Entities;

public class Tenant
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = default!;
    public bool IsDeleted { get; private set; }
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;

    private Tenant()
    {
    }

    public Tenant(string name)
    {
        Name = name;
    }

    public void SoftDelete()
    {
        IsDeleted = true;
    }
}