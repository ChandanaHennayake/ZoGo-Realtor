namespace zogo.Domain.Entities.Identity;

public class Agreement
{
    private Agreement()
    {
    }

    public Guid Id { get; private set; }
    public string Type { get; private set; } = null!; // "BUYER" | "SELLER"
    public string Title { get; private set; } = null!;
    public string Version { get; private set; } = null!;
    public string Content { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public static Agreement Create(
        string type,
        string title,
        string version,
        string content,
        bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(type))
            throw new ArgumentException("Agreement type is required.", nameof(type));
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Agreement title is required.", nameof(title));
        if (string.IsNullOrWhiteSpace(version))
            throw new ArgumentException("Agreement version is required.", nameof(version));
        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Agreement content is required.", nameof(content));

        return new Agreement
        {
            Id = Guid.NewGuid(),
            Type = type.Trim().ToUpperInvariant(),
            Title = title.Trim(),
            Version = version.Trim(),
            Content = content.Trim(),
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow
        };
    }
}

