using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;

namespace TirolerbandAalburg.Web.Services;

public sealed class PasswordResetCooldown
{
    private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(5);
    private readonly IMemoryCache _cache;
    private readonly object _sync = new();

    public PasswordResetCooldown(IMemoryCache cache)
    {
        _cache = cache;
    }

    public bool TryAcquire(string email)
    {
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant())));
        lock (_sync)
        {
            if (_cache.TryGetValue(key, out _))
                return false;

            _cache.Set(key, true, Cooldown);
            return true;
        }
    }
}
