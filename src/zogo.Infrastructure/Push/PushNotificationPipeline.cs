using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using zogo.Domain.Entities.Notification;
using zogo.Infrastructure.Persistence;

namespace zogo.Infrastructure.Push;

public sealed record PushItem(Guid UserId, string Title, string Body, string Type, string? ReferenceId, string? ReferenceType);

/// <summary>Queue between "notification saved" and "push sent", so requests never wait on Firebase.</summary>
public sealed class PushQueue
{
    private readonly Channel<PushItem> _channel = Channel.CreateBounded<PushItem>(
        new BoundedChannelOptions(5000) { FullMode = BoundedChannelFullMode.DropOldest });

    public void Enqueue(PushItem item) => _channel.Writer.TryWrite(item);
    public ChannelReader<PushItem> Reader => _channel.Reader;
}

/// <summary>
/// Every in-app notification that is saved (UserNotification) also goes out as a push.
/// Works for all existing services without changing them.
/// </summary>
public sealed class PushOnNotificationInterceptor : SaveChangesInterceptor
{
    private readonly PushQueue _queue;
    private readonly ConditionalWeakTable<DbContext, List<PushItem>> _pending = new();

    public PushOnNotificationInterceptor(PushQueue queue) => _queue = queue;

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Capture(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Capture(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Flush(eventData.Context);
        return base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        Flush(eventData.Context);
        return base.SavedChanges(eventData, result);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        if (eventData.Context is not null) _pending.Remove(eventData.Context);
        base.SaveChangesFailed(eventData);
    }

    private void Capture(DbContext? context)
    {
        if (context is null) return;
        var added = context.ChangeTracker.Entries<UserNotification>()
            .Where(e => e.State == EntityState.Added)
            .Select(e => new PushItem(e.Entity.UserId, e.Entity.Title, e.Entity.Message, e.Entity.Type, e.Entity.ReferenceId, e.Entity.ReferenceType))
            .ToList();
        if (added.Count > 0)
            _pending.AddOrUpdate(context, added);
    }

    private void Flush(DbContext? context)
    {
        if (context is null || !_pending.TryGetValue(context, out var items)) return;
        _pending.Remove(context);
        foreach (var item in items) _queue.Enqueue(item);
    }
}

/// <summary>Sends queued pushes to every phone of the user; forgets phones Firebase says are gone.</summary>
public sealed class PushDispatcher : BackgroundService
{
    private readonly PushQueue _queue;
    private readonly IServiceScopeFactory _scopes;
    private readonly FcmPushSender _sender;
    private readonly ILogger<PushDispatcher> _logger;

    public PushDispatcher(PushQueue queue, IServiceScopeFactory scopes, FcmPushSender sender, ILogger<PushDispatcher> logger)
    {
        _queue = queue;
        _scopes = scopes;
        _sender = sender;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var item in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            if (!_sender.IsConfigured) continue;
            try
            {
                await SendAsync(item, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Push for user {UserId} failed.", item.UserId);
            }
        }
    }

    private async Task SendAsync(PushItem item, CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var tokens = await db.DeviceTokens.AsNoTracking()
            .Where(t => t.UserId == item.UserId && t.IsActive)
            .Select(t => t.Token)
            .ToListAsync(ct);
        if (tokens.Count == 0) return;

        var data = new Dictionary<string, string>
        {
            ["type"] = item.Type,
            ["referenceId"] = item.ReferenceId ?? string.Empty,
            ["referenceType"] = item.ReferenceType ?? string.Empty
        };

        var dead = new List<string>();
        foreach (var token in tokens)
        {
            if (await _sender.SendAsync(token, item.Title, item.Body, data, ct) == PushSendResult.InvalidToken)
                dead.Add(token);
        }

        if (dead.Count > 0)
            await db.DeviceTokens.Where(t => dead.Contains(t.Token)).ExecuteDeleteAsync(ct);
    }
}
