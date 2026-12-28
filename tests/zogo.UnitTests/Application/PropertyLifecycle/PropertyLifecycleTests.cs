using System.Reflection;
using zogo.Application.Exceptions;

using zogo.Application.Interfaces.Repositories;
using zogo.Application.Services;
using zogo.Domain.Entities.Agent;
using zogo.Domain.Entities.Master;
using Fake = zogo.UnitTests.Application.AgentApplications.AgentApplicationServiceTests.Fake;

namespace zogo.UnitTests.Application.PropertyLifecycle;

public class PropertyLifecycleTests
{
    private const short District = 5;

    private sealed record Setup(PropertyLifecycleService Service, Fake Properties, Fake Agents, Fake Audit, Fake Uow, Fake Interactions, Fake Offers);

    private static T Proxy<T>(out Fake fake) where T : class
    {
        var p = DispatchProxy.Create<T, Fake>();
        fake = (Fake)(object)p;
        return p;
    }

    private static Setup Create()
    {
        var props = Proxy<IPropertyRepository>(out var fp);
        var agents = Proxy<IAgentRepository>(out var fa);
        var inter = Proxy<IBuyerPropertyInteractionRepository>(out var fi);
        var audit = Proxy<IPropertyAuditLogRepository>(out var fau);
        var notes = Proxy<IUserNotificationRepository>(out _);
        var uow = Proxy<IUnitOfWork>(out var fu);
        var offers = Proxy<IPropertyOfferRepository>(out var fo);
        fo.Answers["GetActiveOffersByPropertyIdAsync"] = (IReadOnlyList<zogo.Domain.Entities.Buyer.PropertyOffer>)new List<zogo.Domain.Entities.Buyer.PropertyOffer>();
        return new Setup(new PropertyLifecycleService(props, agents, inter, audit, notes, offers, uow), fp, fa, fau, fu, fi, fo);
    }

    private static Property NewProperty(Guid owner, short status = 2)
    {
        var p = Property.CreateDraft("P-1", owner, 1, 1, "House", null, 1, District, null, null, 1, "Main St", null, null, null, null, 1_000_000m, false, owner);
        if (status != 1) p.ChangeStatus(status, owner);
        return p;
    }

    private static AgentProfile NewAgent(Guid userId, short district, bool active = true)
    {
        var a = AgentProfile.Create(userId, 1, active);
        var list = (List<AgentDistrict>)typeof(AgentProfile).GetField("_agentDistricts", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(a)!;
        list.Add(AgentDistrict.Create(a.Id == Guid.Empty ? Guid.NewGuid() : a.Id, district));
        return a;
    }

    [Fact]
    public async Task Assigned_agent_marks_sold_and_audit_is_written()
    {
        var s = Create();
        var owner = Guid.NewGuid(); var agent = Guid.NewGuid();
        var p = NewProperty(owner);
        s.Properties.Answers["GetByIdAsync"] = p;
        s.Agents.Answers["GetByUserIdAsync"] = NewAgent(agent, District);

        var buyer = Guid.NewGuid();
        var interaction = zogo.Domain.Entities.Buyer.BuyerPropertyInteraction.Create(p.Id, buyer, 4);
        s.Interactions.Answers["GetAsync"] = interaction;

        var r = await s.Service.MarkSoldByAgentAsync(agent, p.Id, buyer, 950_000m);

        Assert.Equal(5, r.Status);
        Assert.Equal(10, interaction.CurrentStatus);
        var recorded = Assert.Single(s.Offers.Added.OfType<zogo.Domain.Entities.Buyer.PropertyOffer>());
        Assert.Equal(3, recorded.Status);
        Assert.Equal(950_000m, recorded.OfferAmount);
        Assert.Equal(agent, p.SoldByUserId);
        Assert.NotNull(p.SoldAt);
        var log = Assert.Single(s.Audit.Added.OfType<PropertyAuditLog>());
        Assert.Equal(PropertyAuditLog.MarkedSold, log.Action);
        Assert.Equal(1, s.Uow.Count("SaveChangesAsync"));
    }

    [Fact]
    public async Task Agent_outside_district_gets_forbidden()
    {
        var s = Create();
        var agent = Guid.NewGuid();
        var p = NewProperty(Guid.NewGuid());
        s.Properties.Answers["GetByIdAsync"] = p;
        s.Agents.Answers["GetByUserIdAsync"] = NewAgent(agent, 99);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => s.Service.MarkSoldByAgentAsync(agent, p.Id, null));
        Assert.Equal(2, p.Status);
    }

    [Fact]
    public async Task Seller_cannot_mark_own_property_sold()
    {
        var s = Create();
        var owner = Guid.NewGuid();
        var p = NewProperty(owner);
        s.Properties.Answers["GetByIdAsync"] = p;
        s.Agents.Answers["GetByUserIdAsync"] = NewAgent(owner, District);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => s.Service.MarkSoldByAgentAsync(owner, p.Id, null));
    }

    [Fact]
    public async Task Removed_property_cannot_be_marked_sold()
    {
        var s = Create();
        var agent = Guid.NewGuid();
        var p = NewProperty(Guid.NewGuid());
        p.SoftDelete(p.OwnerUserId);
        s.Properties.Answers["GetByIdAsync"] = p;
        s.Agents.Answers["GetByUserIdAsync"] = NewAgent(agent, District);

        await Assert.ThrowsAsync<NotFoundException>(() => s.Service.MarkSoldByAgentAsync(agent, p.Id, null));
    }

    [Fact]
    public async Task Already_sold_gives_conflict()
    {
        var s = Create();
        var agent = Guid.NewGuid();
        var p = NewProperty(Guid.NewGuid());
        p.MarkSold(agent);
        s.Properties.Answers["GetByIdAsync"] = p;
        s.Agents.Answers["GetByUserIdAsync"] = NewAgent(agent, District);

        await Assert.ThrowsAsync<InvalidOperationException>(() => s.Service.MarkSoldByAgentAsync(agent, p.Id, null));
    }

    [Fact]
    public async Task Owner_removes_property_soft_delete_with_audit()
    {
        var s = Create();
        var owner = Guid.NewGuid();
        var p = NewProperty(owner);
        s.Properties.Answers["GetByIdAsync"] = p;

        await s.Service.RemoveBySellerAsync(owner, p.Id);

        Assert.True(p.IsDeleted);
        Assert.Equal(owner, p.DeletedByUserId);
        Assert.Equal(PropertyAuditLog.Removed, Assert.Single(s.Audit.Added.OfType<PropertyAuditLog>()).Action);
    }

    [Fact]
    public async Task Sold_property_can_still_be_removed()
    {
        var s = Create();
        var owner = Guid.NewGuid();
        var p = NewProperty(owner);
        p.MarkSold(Guid.NewGuid());
        s.Properties.Answers["GetByIdAsync"] = p;

        await s.Service.RemoveBySellerAsync(owner, p.Id);

        Assert.True(p.IsDeleted);
    }

    [Fact]
    public async Task Non_owner_cannot_remove_and_already_removed_is_not_found()
    {
        var s = Create();
        var p = NewProperty(Guid.NewGuid());
        s.Properties.Answers["GetByIdAsync"] = p;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => s.Service.RemoveBySellerAsync(Guid.NewGuid(), p.Id));
        Assert.False(p.IsDeleted);

        p.SoftDelete(p.OwnerUserId);
        await Assert.ThrowsAsync<NotFoundException>(() => s.Service.RemoveBySellerAsync(p.OwnerUserId, p.Id));
    }

    [Fact]
    public async Task Sold_needs_a_buyer()
    {
        var s = Create();
        var owner = Guid.NewGuid(); var agent = Guid.NewGuid();
        var p = NewProperty(owner);
        s.Properties.Answers["GetByIdAsync"] = p;
        s.Agents.Answers["GetByUserIdAsync"] = NewAgent(agent, District);

        await Assert.ThrowsAsync<InvalidOperationException>(() => s.Service.MarkSoldByAgentAsync(agent, p.Id, null, 1m));
        Assert.Equal(2, p.Status);
    }

    [Fact]
    public async Task Pending_offer_blocks_sold_until_seller_accepts()
    {
        var s = Create();
        var owner = Guid.NewGuid(); var agent = Guid.NewGuid(); var buyer = Guid.NewGuid();
        var p = NewProperty(owner);
        s.Properties.Answers["GetByIdAsync"] = p;
        s.Agents.Answers["GetByUserIdAsync"] = NewAgent(agent, District);
        s.Interactions.Answers["GetAsync"] = zogo.Domain.Entities.Buyer.BuyerPropertyInteraction.Create(p.Id, buyer, 6);
        s.Offers.Answers["GetLatestForBuyerAsync"] = zogo.Domain.Entities.Buyer.PropertyOffer.Create(p.Id, buyer, 900_000m, null, null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => s.Service.MarkSoldByAgentAsync(agent, p.Id, buyer, 900_000m));
        Assert.Equal(2, p.Status);
    }

    [Fact]
    public async Task Accepted_offer_allows_sold_without_a_price()
    {
        var s = Create();
        var owner = Guid.NewGuid(); var agent = Guid.NewGuid(); var buyer = Guid.NewGuid();
        var p = NewProperty(owner);
        s.Properties.Answers["GetByIdAsync"] = p;
        s.Agents.Answers["GetByUserIdAsync"] = NewAgent(agent, District);
        var interaction = zogo.Domain.Entities.Buyer.BuyerPropertyInteraction.Create(p.Id, buyer, 7);
        s.Interactions.Answers["GetAsync"] = interaction;
        var offer = zogo.Domain.Entities.Buyer.PropertyOffer.Create(p.Id, buyer, 900_000m, null, null);
        offer.Accept(null);
        s.Offers.Answers["GetLatestForBuyerAsync"] = offer;

        var r = await s.Service.MarkSoldByAgentAsync(agent, p.Id, buyer);

        Assert.Equal(5, r.Status);
        Assert.Equal(10, interaction.CurrentStatus);
        Assert.Empty(s.Offers.Added);
    }

    [Fact]
    public async Task No_offer_and_no_price_is_refused()
    {
        var s = Create();
        var owner = Guid.NewGuid(); var agent = Guid.NewGuid(); var buyer = Guid.NewGuid();
        var p = NewProperty(owner);
        s.Properties.Answers["GetByIdAsync"] = p;
        s.Agents.Answers["GetByUserIdAsync"] = NewAgent(agent, District);
        s.Interactions.Answers["GetAsync"] = zogo.Domain.Entities.Buyer.BuyerPropertyInteraction.Create(p.Id, buyer, 3);

        await Assert.ThrowsAsync<InvalidOperationException>(() => s.Service.MarkSoldByAgentAsync(agent, p.Id, buyer));
        Assert.Equal(2, p.Status);
    }
}
