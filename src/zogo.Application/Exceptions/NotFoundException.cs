namespace zogo.Application.Exceptions;

public class NotFoundException : ApplicationException
{
    public NotFoundException(string name, object key)
        : base($"The requested {Describe(name)} could not be found. It may have been removed.")
    {
        ResourceName = name;
        Key = key;
    }

    public string ResourceName { get; }

    public object Key { get; }

    // "PropertyMedia" -> "property media"
    private static string Describe(string name) =>
        System.Text.RegularExpressions.Regex
            .Replace(name ?? "item", "(?<=[a-z0-9])([A-Z])", " $1")
            .ToLowerInvariant();
}
