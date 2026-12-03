using System;
using System.Threading.Tasks;

using E.Standard.Custom.Core.Abstractions;
using E.Standard.MessageQueues.Services.Abstraction;
using E.Standard.Security.Cryptography.Abstractions;

namespace Portal.Core.AppCode.Services.Worker;

public class MessageQueueWorkerService : IWorkerService
{
    private readonly IMessageQueueService _messageQueue;
    private readonly InMemoryPortalAppCache _cache;
    private readonly IRotatingKeyRing _keyRing;

    public MessageQueueWorkerService(
            IMessageQueueService messageQueue,
            InMemoryPortalAppCache cache,
            IRotatingKeyRing keyRing
        )
    {
        _messageQueue = messageQueue;
        _cache = cache;
        _keyRing = keyRing;
    }

    public int DurationSeconds => 5;

    async public Task<bool> DoWork()
    {
        foreach (var message in await _messageQueue.DequeueAsync(5))
        {
            if (message.StartsWith("cacheclear:"))
            {
                var cacheId = message.Substring("cacheclear:".Length);

                Console.WriteLine($"MessageQueueWorkerService: ClearCache {cacheId}");
                _cache.Clear();
            }
            else if (message.StartsWith("reloadkeys:"))
            {
                Console.WriteLine("MessageQueueWorkerService: ReloadKeys");
                try
                {
                    _keyRing.Reload();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"MessageQueueWorkerService: ReloadKeys failed: {ex.Message}");
                }
            }
        }

        return true;
    }

    public Task<bool> Init()
    {
        return _messageQueue.RegisterQueueAsync(60, 30);
    }
}
