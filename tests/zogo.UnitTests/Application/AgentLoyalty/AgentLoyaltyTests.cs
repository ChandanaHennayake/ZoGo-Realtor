using System.Reflection;
using zogo.Application.DTOs.AgentLoyalty;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;
using zogo.Application.Services;
using zogo.Application.Validators.AgentLoyalty;
using zogo.Domain.Entities.Agent;
using zogo.Domain.Entities.Buyer;
using zogo.Domain.Entities.Master;
using Fake = zogo.UnitTests.Application.AgentApplications.AgentApplicationServiceTests.Fake;

namespace zogo.UnitTests.Application.AgentLoyalty;

public class AgentLoyaltyTests
{
    private sealed record Setup(AgentLoyaltyService Loyalty, AgentReviewService Reviews, Fake Repo, Fake Config, Fake Notifications, Fake Uow);

    private static T Make<T>(out Fake f) where T : class
    {
        var p = DispatchProxy.Create<T, Fake>();
        f = (Fake)(object)p;
        return p;
    }

    private static Setup Create()
    {
        var repo = Make<IAgentLoyaltyRepository>(out var repoF);
        var config = Make<ISystemConfigurationRepository>(out var configF);
        var notes = Make<IUserNotificationRepository>(out var notesF);
        var uow = Make<IUnitOfWork>(out var uowF);
        var loyalty = new AgentLoyaltyService(repo, config, notes, uow);
        return new Setup(loyalty, new AgentReviewService(repo, loyalty, notes, uow), repoF, configF, notesF, uowF);
    }

    private static AgentProfile Agent(out Guid userId)
    {
        userId = Guid.NewGuid();
        return AgentProfile.Create(userId, 1);
    }

    [Fact]
    public async Task Awards_default_points_and_ignores_duplicates()
    {
        var s = Create();
        var profile = Agent(out var agentUser);
        s.Repo.Answers["GetProfileByUserIdAsync"] = profile;

        var first = await s.Loyalty.AwardAsync(agentUser, AgentPointEntry.VisitCompleted, "visit-1");
        var again = await s.Loyalty.AwardAsync(agentUser, AgentPointEntry.VisitCompleted, "visit-1");

        Assert.Equal(10, first);
        Assert.Equal(0, again);
        Assert.Equal(10, profile.TotalPoints);
        Assert.Single(s.Repo.Added.OfType<AgentPointEntry>());
    }

    [Fact]
    public async Task Already_recorded_award_is_skipped()
    {
        var s = Create();
        var profile = Agent(out var agentUser);
        s.Repo.Answers["GetProfileByUserIdAsync"] = profile;
        s.Repo.Answers["PointEntryExistsAsync"] = true;

        Assert.Equal(0, await s.Loyalty.AwardAsync(agentUser, AgentPointEntry.SaleSettled, "tx-1"));
        Assert.Equal(0, profile.TotalPoints);
    }

    [Fact]
    public async Task Admin_points_rules_from_configuration_are_used()
    {
        var s = Create();
        var profile = Agent(out var agentUser);
        s.Repo.Answers["GetProfileByUserIdAsync"] = profile;
        s.Config.Answers["GetByKeyAsync"] = new SystemConfiguration { ConfigKey = AgentPointsRules.ConfigKey, ConfigValue = "{\"saleSettled\":250}" };

        Assert.Equal(250, await s.Loyalty.AwardAsync(agentUser, AgentPointEntry.SaleSettled, "tx-1"));
    }

    [Fact]
    public async Task No_points_for_non_agents_or_missing_agent()
    {
        var s = Create();
        Assert.Equal(0, await s.Loyalty.AwardAsync(null, AgentPointEntry.VisitCompleted, "v"));
        Assert.Equal(0, await s.Loyalty.AwardAsync(Guid.NewGuid(), AgentPointEntry.VisitCompleted, "v")); // no profile
    }

    [Theory]
    [InlineData(0.5, 25_000_000, 125_000)]
    [InlineData(1.0, 10_000_000, 100_000)]
    [InlineData(0.0, 10_000_000, 0)]
    public void Tier_bonus_is_percent_of_selling_amount(decimal bonusPercent, decimal price, decimal expectedBonus)
    {
        var tx = PropertyTransaction.Initiate(Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), price, 0.03m, null);
        tx.ApplyTierBonus("GOLD", bonusPercent);
        Assert.Equal(expectedBonus, tx.BonusAmount);
        Assert.Equal(price * 0.03m, tx.CommissionAmount); // base commission unchanged
    }

    [Fact]
    public async Task Settlement_uses_the_agents_assigned_tier()
    {
        var s = Create();
        var profile = Agent(out var agentUser);
        var gold = AgentTier.Create("GOLD", "Gold", 0.5m, 1500, "#D4A017", 3);
        typeof(AgentProfile).GetProperty(nameof(AgentProfile.Tier))!.SetValue(profile, gold);
        s.Repo.Answers["GetProfileByUserIdAsync"] = profile;

        var tx = PropertyTransaction.Initiate(Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(), agentUser, 20_000_000m, 0.03m, null);
        var tierName = await s.Loyalty.ApplySaleBonusAsync(tx);

        Assert.Equal("Gold", tierName);
        Assert.Equal(100_000m, tx.BonusAmount);
        Assert.Equal("GOLD", tx.AgentTierCode);
    }

    [Fact]
    public async Task Buyer_can_rate_completed_visit_once_and_agent_earns_points()
    {
        var s = Create();
        var profile = Agent(out var agentUser);
        var buyer = Guid.NewGuid();
        var visit = PropertyVisit.Create(Guid.NewGuid(), buyer, DateTime.UtcNow.AddDays(1), null, null, agentUser);
        visit.Complete(null);
        s.Repo.Answers["GetVisitAsync"] = visit;
        s.Repo.Answers["GetProfileByUserIdAsync"] = profile;

        await s.Reviews.SubmitAsync(buyer, new SubmitAgentReviewRequest { VisitId = visit.Id, Rating = 5, Comment = "Great" });

        Assert.Equal(5m, profile.RatingAverage);
        Assert.Equal(1, profile.RatingCount);
        Assert.Equal(20, profile.TotalPoints);
        Assert.Single(s.Repo.Added.OfType<AgentReview>());

        s.Repo.Answers["ReviewExistsAsync"] = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            s.Reviews.SubmitAsync(buyer, new SubmitAgentReviewRequest { VisitId = visit.Id, Rating = 4 }));
    }

    [Fact]
    public async Task Cannot_rate_someone_elses_or_unfinished_visit()
    {
        var s = Create();
        var agentUser = Guid.NewGuid();
        var visit = PropertyVisit.Create(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow.AddDays(1), null, null, agentUser);
        s.Repo.Answers["GetVisitAsync"] = visit;

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            s.Reviews.SubmitAsync(Guid.NewGuid(), new SubmitAgentReviewRequest { VisitId = visit.Id, Rating = 5 }));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            s.Reviews.SubmitAsync(visit.BuyerId, new SubmitAgentReviewRequest { VisitId = visit.Id, Rating = 5 }));
    }

    [Fact]
    public void Rating_average_is_running_mean()
    {
        var p = AgentProfile.Create(Guid.NewGuid(), 1);
        p.SetRating(5, 1);
        p.SetRating(((p.RatingAverage * p.RatingCount) + 3) / 2, 2);
        Assert.Equal(4m, p.RatingAverage);
        p.AddPoints(-50);
        Assert.Equal(0, p.TotalPoints);
    }

    [Fact]
    public void Validators_give_friendly_messages()
    {
        Assert.Contains(new SubmitAgentReviewRequestValidator().Validate(new SubmitAgentReviewRequest { VisitId = Guid.NewGuid(), Rating = 6 }).Errors,
            e => e.ErrorMessage == "Please choose a rating from 1 to 5 stars.");
        Assert.Contains(new UpdateAgentTierRequestValidator().Validate(new UpdateAgentTierRequest { Name = "Gold", BonusPercent = 9, Color = "#D4A017" }).Errors,
            e => e.ErrorMessage.StartsWith("Bonus must be between 0% and 5%"));
        Assert.False(new AdjustAgentPointsRequestValidator().Validate(new AdjustAgentPointsRequest { Points = 50, Note = "" }).IsValid);
        Assert.True(new AgentPointsRulesValidator().Validate(new AgentPointsRules()).IsValid);
    }
}
