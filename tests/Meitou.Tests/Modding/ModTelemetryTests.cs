using System.Text.Json;
using Meitou.Game.Runtime;
using Xunit;

namespace Meitou.Tests.Modding;

public sealed class ModTelemetryTests
{
    [Fact]
    public void TelemetryRegistry_SerializesSafeProviders_IsolatesExceptions_AndEnforcesByteCaps()
    {
        var registry = new ModTelemetryRegistry();
        registry.Add("pza.narkos",
        [
            ("status", () => new { online = 12, bbsPosts = 4 }),
            ("oversized", () => new { blob = new string('x', 2000) }),
        ]);
        registry.Add("pza.broken", [("boom", () => throw new InvalidOperationException("simulated fault"))]);

        string json = registry.CollectJson(maxBytesPerProvider: 512, maxTotalBytes: 4096);
        using var document = JsonDocument.Parse(json);

        Assert.True(document.RootElement.TryGetProperty("pza.narkos:status", out var status));
        Assert.Equal(12, status.GetProperty("online").GetInt32());
        Assert.Equal(4, status.GetProperty("bbsPosts").GetInt32());
        Assert.False(document.RootElement.TryGetProperty("pza.narkos:oversized", out _));
        Assert.False(document.RootElement.TryGetProperty("pza.broken:boom", out _));
    }
}
