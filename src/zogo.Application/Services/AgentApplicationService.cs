using zogo.Application.DTOs.Agent;
using zogo.Application.DTOs.AgentApplications;
using zogo.Application.Exceptions;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;
using zogo.Application.Validators.AgentApplications;
using zogo.Domain.Entities.Agent;
using zogo.Domain.Entities.Notification;

namespace zogo.Application.Services;

/// <summary>
/// "Join ZoGo as an agent" flow:
/// public submit → admins notified → admin approves (account + agent profile
/// created with the applicant's own password) or rejects with a reason.
/// </summary>
public sealed class AgentApplicationService : IAgentApplicationService
{
    private readonly IAgentApplicationRepository _repository;
    private readonly IAdminAgentService _adminAgentService;
    private readonly IPasswordService _passwordService;
    private readonly IUserNotificationRepository _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public AgentApplicationService(
        IAgentApplicationRepository repository,
        IAdminAgentService adminAgentService,
        IPasswordService passwordService,
        IUserNotificationRepository notifications,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _adminAgentService = adminAgentService;
        _passwordService = passwordService;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<SubmitAgentApplicationResponse> SubmitAsync(
        SubmitAgentApplicationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _repository.IsActiveAgentEmailAsync(email, cancellationToken))
            throw new InvalidOperationException("This email already belongs to a ZoGo agent. Please sign in instead.");

        if (await _repository.HasPendingForEmailAsync(email, cancellationToken))
            throw new InvalidOperationException("We already have your application and our team is reviewing it. We'll contact you soon.");

        var districtIds = request.DistrictIds.Distinct().ToList();
        if (await _repository.CountActiveDistrictsAsync(districtIds, cancellationToken) != districtIds.Count)
            throw new ArgumentException("Please choose valid districts.");

        if (request.CityId is int cityId &&
            !await _repository.CityBelongsToDistrictsAsync(cityId, districtIds, cancellationToken))
            throw new ArgumentException("Please choose a city inside one of your selected districts.");

        var hasAccount = (await _repository.GetExistingUserEmailsAsync([email], cancellationToken)).Count > 0;

        var application = AgentApplication.Create(
            request.FirstName,
            request.LastName,
            email,
            SubmitAgentApplicationRequestValidator.Normalize(request.PhoneNumber),
            request.NicNumber,
            request.CityId,
            districtIds,
            request.ExperienceYears,
            request.Message,
            // Existing users keep their current password, so don't store a new one.
            hasAccount ? null : _passwordService.HashPassword(request.Password));

        await _repository.AddAsync(application, cancellationToken);

        var adminIds = await _notifications.GetAdminUserIdsAsync(cancellationToken);
        foreach (var adminId in adminIds)
        {
            await _notifications.AddAsync(UserNotification.Create(
                adminId,
                "ADMIN_AGENT_APPLICATION",
                "New agent application",
                $"{application.FirstName} {application.LastName} applied to join ZoGo as an agent.",
                application.Id.ToString(),
                "AgentApplication"), cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new SubmitAgentApplicationResponse
        {
            ApplicationId = application.Id,
            Status = application.Status,
            HasExistingAccount = hasAccount
        };
    }

    public async Task<IReadOnlyList<AgentApplicationResponse>> GetAllAsync(string? status, CancellationToken cancellationToken = default)
    {
        var items = await _repository.GetAllAsync(status, cancellationToken);
        return await MapAsync(items, cancellationToken);
    }

    public async Task<AgentApplicationResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await _repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Agent application", id);
        return (await MapAsync([item], cancellationToken))[0];
    }

    public Task<int> CountPendingAsync(CancellationToken cancellationToken = default) =>
        _repository.CountPendingAsync(cancellationToken);

    public async Task<AgentApplicationResponse> ApproveAsync(
        Guid id,
        ApproveAgentApplicationRequest request,
        Guid adminUserId,
        CancellationToken cancellationToken = default)
    {
        var application = await _repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Agent application", id);
        if (!application.IsPending)
            throw new InvalidOperationException("This application has already been reviewed.");

        var districtIds = (request.DistrictIds is { Count: > 0 } ? request.DistrictIds : application.DistrictIds.ToList())
            .Distinct().ToList();
        var cityId = request.CityId ?? application.CityId
            ?? throw new ArgumentException("Please choose the agent's office city before approving.");

        var passwordHash = application.PasswordHash;

        // Marked approved first: it is saved in the same transaction as the new
        // agent account, so a failure leaves the application pending.
        application.Approve(adminUserId, request.Notes);

        var agent = await _adminAgentService.CreateAgentAsync(new CreateAgentRequest
        {
            FirstName = application.FirstName,
            LastName = application.LastName,
            Email = application.Email,
            PhoneNumber = application.PhoneNumber,
            CityId = cityId,
            DistrictIds = districtIds
        }, adminUserId, passwordHash, cancellationToken);

        application.LinkAgent(agent.AgentId);
        await _notifications.AddAsync(UserNotification.Create(
            agent.UserId,
            "AGENT_APPLICATION_APPROVED",
            "Welcome to the ZoGo agent team",
            "Your agent application was approved. You can now sign in and start helping buyers in your districts.",
            application.Id.ToString(),
            "AgentApplication"), cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return (await MapAsync([application], cancellationToken))[0];
    }

    public async Task<AgentApplicationResponse> RejectAsync(
        Guid id,
        RejectAgentApplicationRequest request,
        Guid adminUserId,
        CancellationToken cancellationToken = default)
    {
        var application = await _repository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Agent application", id);
        if (!application.IsPending)
            throw new InvalidOperationException("This application has already been reviewed.");

        application.Reject(adminUserId, request.Reason);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return (await MapAsync([application], cancellationToken))[0];
    }

    private async Task<List<AgentApplicationResponse>> MapAsync(
        IReadOnlyList<AgentApplication> items,
        CancellationToken cancellationToken)
    {
        var districtNames = await _repository.GetDistrictNamesAsync(items.SelectMany(i => i.DistrictIds), cancellationToken);
        var cityNames = await _repository.GetCityNamesAsync(items.Where(i => i.CityId.HasValue).Select(i => i.CityId!.Value), cancellationToken);
        var existing = await _repository.GetExistingUserEmailsAsync(
            items.Where(i => i.IsPending).Select(i => i.Email), cancellationToken);

        return items.Select(i => new AgentApplicationResponse
        {
            Id = i.Id,
            FirstName = i.FirstName,
            LastName = i.LastName,
            Email = i.Email,
            PhoneNumber = i.PhoneNumber,
            NicNumber = i.NicNumber,
            CityId = i.CityId,
            CityName = i.CityId is int c && cityNames.TryGetValue(c, out var cn) ? cn : null,
            DistrictIds = i.DistrictIds.ToList(),
            DistrictNames = i.DistrictIds.Select(d => districtNames.TryGetValue(d, out var n) ? n : $"District {d}").ToList(),
            ExperienceYears = i.ExperienceYears,
            Message = i.Message,
            Status = i.Status,
            ReviewNotes = i.ReviewNotes,
            ReviewedAt = i.ReviewedAt,
            CreatedAgentId = i.CreatedAgentId,
            HasExistingAccount = i.IsPending && existing.Contains(i.Email),
            CreatedAt = i.CreatedAt
        }).ToList();
    }
}
