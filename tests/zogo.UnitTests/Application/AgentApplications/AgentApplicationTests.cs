using System.Reflection;
using zogo.Application.DTOs.Agent;
using zogo.Application.DTOs.AgentApplications;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;
using zogo.Application.Services;
using zogo.Application.Validators.AgentApplications;
using zogo.Domain.Entities.Agent;

namespace zogo.UnitTests.Application.AgentApplications;

public class AgentApplicationValidatorTests
{
    private static SubmitAgentApplicationRequest Valid() => new()
    {
        FirstName = "Nimal",
        LastName = "Perera",
        Email = "nimal@example.com",
        PhoneNumber = "077 123 4567",
        NicNumber = "199012345678",
        DistrictIds = [1, 2],
        CityId = 5,
        ExperienceYears = 3,
        Password = "Strong123",
        AcceptTerms = true
    };

    [Fact]
    public void Valid_application_passes()
    {
        var result = new SubmitAgentApplicationRequestValidator().Validate(Valid());
        Assert.True(result.IsValid, string.Join(" | ", result.Errors.Select(e => e.ErrorMessage)));
    }

    [Theory]
    [InlineData("12345", "Please enter a valid Sri Lankan phone number, e.g. 0771234567.")]
    [InlineData("+94771234567", null)]
    [InlineData("0112 345 678", null)]
    public void Phone_numbers_are_checked(string phone, string? expectedError)
    {
        var r = Valid(); r.PhoneNumber = phone;
        var result = new SubmitAgentApplicationRequestValidator().Validate(r);
        if (expectedError is null) Assert.True(result.IsValid);
        else Assert.Contains(result.Errors, e => e.ErrorMessage == expectedError);
    }

    [Theory]
    [InlineData("901234567V", true)]
    [InlineData("199012345678", true)]
    [InlineData("12345", false)]
    public void Nic_formats(string nic, bool ok)
    {
        var r = Valid(); r.NicNumber = nic;
        Assert.Equal(ok, new SubmitAgentApplicationRequestValidator().Validate(r).IsValid);
    }

    [Fact]
    public void Must_choose_district_accept_terms_and_strong_password()
    {
        var r = Valid(); r.DistrictIds = []; r.AcceptTerms = false; r.Password = "weak";
        var errors = new SubmitAgentApplicationRequestValidator().Validate(r).Errors.Select(e => e.ErrorMessage).ToList();
        Assert.Contains("Please choose at least one district you can cover.", errors);
        Assert.Contains("Please accept the agent terms to continue.", errors);
        Assert.Contains("Password must be at least 8 characters.", errors);
    }

    [Fact]
    public void Reject_needs_a_reason()
    {
        var result = new RejectAgentApplicationRequestValidator().Validate(new RejectAgentApplicationRequest { Reason = "" });
        Assert.Contains(result.Errors, e => e.ErrorMessage.StartsWith("Please give a reason"));
    }
}

public class AgentApplicationEntityTests
{
    private static AgentApplication New(string? hash = "hash") =>
        AgentApplication.Create(" Nimal ", "Perera", " Nimal@Example.com ", "0771234567", "901234567v", 5, [1, 2, 2], 3, "  hi ", hash);

    [Fact]
    public void Create_normalises_input()
    {
        var a = New();
        Assert.Equal("Nimal", a.FirstName);
        Assert.Equal("nimal@example.com", a.Email);
        Assert.Equal("901234567V", a.NicNumber);
        Assert.Equal(new short[] { 1, 2 }, a.DistrictIds);
        Assert.Equal(AgentApplication.StatusPending, a.Status);
    }

    [Fact]
    public void Approve_clears_password_and_cannot_be_reviewed_twice()
    {
        var a = New();
        a.Approve(Guid.NewGuid(), "ok");
        Assert.Equal(AgentApplication.StatusApproved, a.Status);
        Assert.Null(a.PasswordHash);
        Assert.Throws<InvalidOperationException>(() => a.Reject(Guid.NewGuid(), "late"));
    }

    [Fact]
    public void Reject_records_reason()
    {
        var a = New();
        a.Reject(Guid.NewGuid(), "Not enough experience");
        Assert.Equal(AgentApplication.StatusRejected, a.Status);
        Assert.Equal("Not enough experience", a.ReviewNotes);
    }
}

public class AgentApplicationServiceTests
{
    private sealed record Setup(AgentApplicationService Service, Fake Repo, Fake Agents, Fake Notifications, Fake Uow, Fake Passwords);

    private static Setup Create()
    {
        T Make<T>(out Fake f) where T : class { var p = DispatchProxy.Create<T, Fake>(); f = (Fake)(object)p; return p; }
        var repo = Make<IAgentApplicationRepository>(out var repoF);
        var agents = Make<IAdminAgentService>(out var agentsF);
        var pwd = Make<IPasswordService>(out var pwdF);
        var notes = Make<IUserNotificationRepository>(out var notesF);
        var uow = Make<IUnitOfWork>(out var uowF);
        return new Setup(new AgentApplicationService(repo, agents, pwd, notes, uow), repoF, agentsF, notesF, uowF, pwdF);
    }

    private static SubmitAgentApplicationRequest Request() => new()
    {
        FirstName = "Nimal", LastName = "Perera", Email = "nimal@example.com", PhoneNumber = "0771234567",
        DistrictIds = [1], CityId = 5, Password = "Strong123", AcceptTerms = true
    };

    [Fact]
    public async Task Submit_saves_application_with_hashed_password_and_notifies_admins()
    {
        var s = Create();
        var result = await s.Service.SubmitAsync(Request());

        Assert.Equal("PENDING", result.Status);
        var saved = Assert.IsType<AgentApplication>(s.Repo.Added.Single());
        Assert.Equal("HASH(Strong123)", saved.PasswordHash);
        Assert.Equal(2, s.Notifications.Added.Count); // two admins
        Assert.Equal(1, s.Uow.Count("SaveChangesAsync"));
    }

    [Fact]
    public async Task Submit_is_refused_while_an_application_is_pending()
    {
        var s = Create();
        s.Repo.Answers["HasPendingForEmailAsync"] = true;
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => s.Service.SubmitAsync(Request()));
        Assert.Contains("already have your application", ex.Message);
        Assert.Empty(s.Repo.Added);
    }

    [Fact]
    public async Task Existing_users_keep_their_password()
    {
        var s = Create();
        s.Repo.Answers["GetExistingUserEmailsAsync"] = new HashSet<string> { "nimal@example.com" };
        var result = await s.Service.SubmitAsync(Request());
        Assert.True(result.HasExistingAccount);
        Assert.Null(((AgentApplication)s.Repo.Added.Single()).PasswordHash);
    }

    [Fact]
    public async Task Approve_creates_agent_with_applicants_password()
    {
        var s = Create();
        var app = AgentApplication.Create("Nimal", "Perera", "nimal@example.com", "0771234567", null, 5, [1, 3], 2, null, "HASHED");
        s.Repo.Answers["GetByIdAsync"] = app;

        var result = await s.Service.ApproveAsync(app.Id, new ApproveAgentApplicationRequest(), Guid.NewGuid());

        var call = s.Agents.Args["CreateAgentAsync"];
        var request = Assert.IsType<CreateAgentRequest>(call[0]);
        Assert.Equal("HASHED", call[2]);
        Assert.Equal(5, request.CityId);
        Assert.Equal(new short[] { 1, 3 }, request.DistrictIds);
        Assert.Equal("APPROVED", result.Status);
        Assert.NotNull(app.CreatedAgentId);
    }

    [Fact]
    public async Task Approve_without_city_asks_admin_to_choose_one()
    {
        var s = Create();
        var app = AgentApplication.Create("A", "B", "a@b.com", "0771234567", null, null, [1], null, null, "H");
        s.Repo.Answers["GetByIdAsync"] = app;
        await Assert.ThrowsAsync<ArgumentException>(() => s.Service.ApproveAsync(app.Id, new ApproveAgentApplicationRequest(), Guid.NewGuid()));
        Assert.True(app.IsPending);
    }

    public class Fake : DispatchProxy
    {
        public Dictionary<string, object?> Answers { get; } = new();
        public Dictionary<string, object?[]> Args { get; } = new();
        public List<object?> Added { get; } = new();
        private readonly List<string> _calls = new();
        public int Count(string name) => _calls.Count(c => c == name);

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            var name = method!.Name;
            _calls.Add(name);
            Args[name] = args ?? [];
            if (name.StartsWith("Add") && name.EndsWith("Async") && args is { Length: > 0 }) Added.Add(args[0]);

            if (name == "HashPassword") return $"HASH({args![0]})";
            if (name == "VerifyPassword") return false;
            if (name == "GetAdminUserIdsAsync") return Task.FromResult<IReadOnlyList<Guid>>([Guid.NewGuid(), Guid.NewGuid()]);
            if (name == "CreateAgentAsync")
                return Task.FromResult(new AgentResponse { AgentId = Guid.NewGuid(), UserId = Guid.NewGuid(), Name = "x", FirstName = "x", LastName = "x", Email = "x" });

            var rt = method.ReturnType;
            if (Answers.TryGetValue(name, out var answer))
            {
                var inner = rt.GetGenericArguments()[0];
                return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(inner).Invoke(null, [answer]);
            }
            if (rt == typeof(Task)) return Task.CompletedTask;
            if (rt.IsGenericType && rt.GetGenericTypeDefinition() == typeof(Task<>))
            {
                var inner = rt.GetGenericArguments()[0];
                object? value = name switch
                {
                    "CountActiveDistrictsAsync" => ((IEnumerable<short>)args![0]!).Distinct().Count(),
                    "CityBelongsToDistrictsAsync" => true,
                    "GetExistingUserEmailsAsync" => new HashSet<string>(),
                    "GetDistrictNamesAsync" => new Dictionary<short, string>(),
                    "GetCityNamesAsync" => new Dictionary<int, string>(),
                    _ => inner.IsValueType ? Activator.CreateInstance(inner) : null
                };
                return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(inner).Invoke(null, [value]);
            }
            return null;
        }
    }
}
