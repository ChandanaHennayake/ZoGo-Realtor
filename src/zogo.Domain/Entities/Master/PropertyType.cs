namespace zogo.Domain.Entities.Master;

public class PropertyType
{
    private PropertyType() { }

    public short Id { get; private set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public bool IsActive { get; private set; }

    public static PropertyType Create(string code, string name, bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Property type code is required.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Property type name is required.", nameof(name));

        return new PropertyType
        {
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            IsActive = isActive
        };
    }

    public void Update(string code, string name, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Property type code is required.", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Property type name is required.", nameof(name));

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        IsActive = isActive;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}