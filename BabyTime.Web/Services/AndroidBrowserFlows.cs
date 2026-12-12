using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;

namespace BabyTime.Services;

public sealed class AndroidBrowserFlows : IDisposable
{
    private readonly MemoryCache cache = new(new MemoryCacheOptions { SizeLimit = 256 });
    private readonly object gate = new();

    public string Start(string challenge, string name)
    {
        var id = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        cache.Set(id, new Flow(challenge, name), new MemoryCacheEntryOptions().SetSize(1).SetAbsoluteExpiration(TimeSpan.FromMinutes(10)));
        return id;
    }

    public string? GetDeviceName(string id)
    {
        lock (gate) return cache.TryGetValue<Flow>(id, out var flow) && flow!.UserId is null ? flow.Name : null;
    }

    public bool Approve(string id, string userId)
    {
        lock (gate)
        {
            if (!cache.TryGetValue<Flow>(id, out var flow) || flow!.UserId is not null) return false;
            cache.Set(id, flow with { UserId = userId },
                new MemoryCacheEntryOptions().SetSize(1).SetAbsoluteExpiration(TimeSpan.FromMinutes(2)));
            return true;
        }
    }

    public (string UserId, string Name)? Redeem(string id, string verifier, out bool pending)
    {
        lock (gate)
        {
            pending = false;
            if (!cache.TryGetValue<Flow>(id, out var flow)) return null;

            var actualChallenge = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
            if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(actualChallenge), Encoding.ASCII.GetBytes(flow!.Challenge)))
                return null;
            if (flow.UserId is null)
            {
                pending = true;
                return null;
            }

            cache.Remove(id);
            return (flow.UserId, flow.Name);
        }
    }

    public static bool IsToken(string? value) => value is { Length: 43 }
        && value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');

    public void Dispose() => cache.Dispose();

    private sealed record Flow(string Challenge, string Name, string? UserId = null);
}
