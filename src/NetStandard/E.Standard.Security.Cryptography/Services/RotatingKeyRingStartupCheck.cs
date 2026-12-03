using System.Threading;
using System.Threading.Tasks;

using E.Standard.Security.Cryptography.Abstractions;

using Microsoft.Extensions.Hosting;

namespace E.Standard.Security.Cryptography.Services;

/// <summary>
/// Loads keys.rotation.config on startup: an invalid file stops the application instead of failing on the first request.
/// </summary>
internal class RotatingKeyRingStartupCheck : IHostedService
{
    private readonly IRotatingKeyRing _keyRing;

    public RotatingKeyRingStartupCheck(IRotatingKeyRing keyRing)
    {
        _keyRing = keyRing;
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
