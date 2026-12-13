using System.Text.Json;
using Markdig;

namespace EnglandTechnologies.Models;

/// <summary>Fetches the latest ETVaultGuard release and markdown docs from GitHub, cached, with local fallback.</summary>
public class VaultGuardGithub(IHttpClientFactory http, IWebHostEnvironment env)
{
    private const string Repo = "awesomeshot5051/ETVaultGuard";
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(10);
    private readonly Dictionary<string, (DateTime At, string Value)> _cache = new();
    private readonly SemaphoreSlim _lock = new(1, 1);

    public async Task<string> LatestVersionAsync()
    {
        var json = await GetAsync("version", $"https://api.github.com/repos/{Repo}/releases/latest");
        if (json == null) return "";
        try
        {
            var tag = JsonDocument.Parse(json).RootElement.GetProperty("tag_name").GetString() ?? "";
            return tag.TrimStart('v', 'V');
        }
        catch { return ""; }
    }

    /// <summary>Raw markdown from the repo's master branch, else the bundled copy in Content/ETVaultGuard.</summary>
    public async Task<string?> MarkdownAsync(string file)
    {
        var text = await GetAsync("md:" + file, $"https://raw.githubusercontent.com/{Repo}/master/{file}");
        if (text != null) return text;
        var path = Path.Combine(env.ContentRootPath, "Content", "ETVaultGuard", file);
        return File.Exists(path) ? await File.ReadAllTextAsync(path) : null;
    }

    private async Task<string?> GetAsync(string key, string url)
    {
        await _lock.WaitAsync();
        try
        {
            if (_cache.TryGetValue(key, out var hit) && DateTime.UtcNow - hit.At < Ttl) return hit.Value;
            try
            {
                var c = http.CreateClient();
                c.Timeout = TimeSpan.FromSeconds(8);
                c.DefaultRequestHeaders.UserAgent.ParseAdd("EnglandTechnologies-Site");
                var v = await c.GetStringAsync(url);
                _cache[key] = (DateTime.UtcNow, v);
                return v;
            }
            catch
            {
                // Serve stale data if GitHub is unreachable; retry shortly.
                if (hit.Value != null) { _cache[key] = (DateTime.UtcNow - Ttl + TimeSpan.FromMinutes(1), hit.Value); return hit.Value; }
                return null;
            }
        }
        finally { _lock.Release(); }
    }
}
