using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace LarpSetup;

/// <summary>Where the two things this window sits between are published: the
/// pack (the layer's own releases) and this window (ours). Checking is a plain
/// HTTPS GET to the public API; nothing is sent about the machine.</summary>
public sealed class Updates
{
    private const string PackRepo = "iceboerg00/larp-amd";
    private const string SetupRepo = "maiakkkkkk/larp-amd";

    public static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(12),
    };

    static Updates() => Http.DefaultRequestHeaders.UserAgent.ParseAdd("LarpSetup");

    public sealed record Release(string Tag, string Name, string Url, string? AssetName = null, string? AssetUrl = null);

    public static string Version =>
        typeof(Updates).Assembly.GetName().Version is { } v ? $"{v.Major}.{v.Minor}.{v.Build}" : "0.0.0";

    /// <summary>The newest release of a repository, or null when it cannot be
    /// read (no network, rate limit, no release yet).</summary>
    public static async Task<Release?> LatestAsync(string repo, string? assetPrefix = null)
    {
        try
        {
            var response = await Http.GetAsync($"https://api.github.com/repos/{repo}/releases?per_page=10").ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }
            var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            using var document = JsonDocument.Parse(body);
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (item.TryGetProperty("draft", out var draft) && draft.GetBoolean())
                {
                    continue;
                }
                var tag = item.GetProperty("tag_name").GetString() ?? "";
                var name = item.TryGetProperty("name", out var n) ? n.GetString() ?? tag : tag;
                var url = item.GetProperty("html_url").GetString() ?? "";
                string? assetName = null;
                string? assetUrl = null;
                if (assetPrefix is not null && item.TryGetProperty("assets", out var assets))
                {
                    foreach (var asset in assets.EnumerateArray())
                    {
                        var candidate = asset.GetProperty("name").GetString() ?? "";
                        if (candidate.StartsWith(assetPrefix, StringComparison.OrdinalIgnoreCase))
                        {
                            assetName = candidate;
                            assetUrl = asset.GetProperty("browser_download_url").GetString();
                            break;
                        }
                    }
                }
                return new Release(tag, name, url, assetName, assetUrl);
            }
        }
        catch
        {
            // offline, rate limited, or the API changed: the window says so
        }
        return null;
    }

    /// <summary>The numbers of a tag, for comparing: v1.2.3 / 2026.12.06-amd-4.5.</summary>
    public static long[] Numbers(string tag)
    {
        var digits = new List<long>();
        var current = "";
        foreach (var c in tag)
        {
            if (char.IsDigit(c))
            {
                current += c;
            }
            else if (current.Length > 0)
            {
                digits.Add(long.Parse(current));
                current = "";
            }
        }
        if (current.Length > 0)
        {
            digits.Add(long.Parse(current));
        }
        return digits.ToArray();
    }

    public static bool IsNewer(string candidate, string current)
    {
        var a = Numbers(candidate);
        var b = Numbers(current);
        for (var i = 0; i < Math.Max(a.Length, b.Length); i++)
        {
            var x = i < a.Length ? a[i] : 0;
            var y = i < b.Length ? b[i] : 0;
            if (x != y)
            {
                return x > y;
            }
        }
        return false;
    }

    /// <summary>Replaces this executable while it is not running any more: a
    /// small script waits for the process to go, copies the downloaded file
    /// over it, and starts it again. A running .exe cannot be overwritten on
    /// Windows, which is the whole reason for the script.</summary>
    public static bool ReplaceSelf(string downloaded, string target, out string why)
    {
        try
        {
            var script = Path.Combine(Path.GetTempPath(), "larp-setup-update.cmd");
            var lines = new[]
            {
                "@echo off",
                "setlocal",
                ":wait",
                "tasklist /fi \"imagename eq LarpSetup.exe\" 2>nul | find /i \"LarpSetup.exe\" >nul",
                "if not errorlevel 1 (timeout /t 1 /nobreak >nul & goto wait)",
                $"copy /y \"{downloaded}\" \"{target}\" >nul",
                $"start \"\" \"{target}\"",
                "del \"%~f0\"",
            };
            File.WriteAllText(script, string.Join("\r\n", lines) + "\r\n");
            Process.Start(new ProcessStartInfo("cmd.exe", "/c \"" + script + "\"")
            {
                UseShellExecute = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            });
            why = "";
            return true;
        }
        catch (Exception e)
        {
            why = e.Message;
            return false;
        }
    }

    public static async Task<(bool ok, string path, string why)> DownloadAsync(string url, string name)
    {
        try
        {
            var bytes = await Http.GetByteArrayAsync(url).ConfigureAwait(false);
            var path = Path.Combine(Path.GetTempPath(), name);
            await File.WriteAllBytesAsync(path, bytes).ConfigureAwait(false);
            return (true, path, "");
        }
        catch (Exception e)
        {
            return (false, "", e.Message);
        }
    }

    public static void Open(string url) =>
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
}
