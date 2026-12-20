namespace zogo.Application.DTOs.AdminUsers;

public sealed class AdminUserResponse
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public List<string> Roles { get; set; } = new();
    public bool IsActive { get; set; }
    /// <summary>Null when the user isn't an agent.</summary>
    public bool? AgentActive { get; set; }
    public Guid? AgentId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class AdminUserListResponse
{
    public List<AdminUserResponse> Items { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int ActiveCount { get; set; }
    public int InactiveCount { get; set; }
}

public sealed class SetUserStatusRequest
{
    public bool Active { get; set; }
    public string? Reason { get; set; }
}
