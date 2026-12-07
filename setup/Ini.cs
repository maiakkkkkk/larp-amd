using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;

namespace LarpSetup;

/// <summary>One `key = value` line, and nothing else touched: the files carry
/// the layer's own comments and this window must not eat them.</summary>
public static class Ini
{
    public static Dictionary<string, string> Read(string path)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path))
        {
            return values;
        }
        foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
        {
            var text = line.Trim();
            if (text.Length == 0 || text[0] == ';' || text[0] == '#')
            {
                continue;
            }
            var at = text.IndexOf('=');
            if (at < 1)
            {
                continue;
            }
            values[text[..at].Trim()] = text[(at + 1)..].Trim();
        }
        return values;
    }

    public static void Write(string path, Dictionary<string, string> values, params string[] drop)
    {
        var lines = new List<string>();
        if (File.Exists(path))
        {
            lines.AddRange(File.ReadAllLines(path, Encoding.UTF8));
        }
        foreach (var pair in values)
        {
            var line = pair.Key + " = " + pair.Value;
            var found = -1;
            for (var i = 0; i < lines.Count; i++)
            {
                var t = lines[i].TrimStart();
                if (t.StartsWith(pair.Key, StringComparison.OrdinalIgnoreCase)
                    && t.Length > pair.Key.Length
                    && t[pair.Key.Length..].TrimStart().StartsWith("=", StringComparison.Ordinal))
                {
                    found = i;
                    break;
                }
            }
            if (found >= 0)
            {
                lines[found] = line;
            }
            else
            {
                lines.Add(line);
            }
        }
        foreach (var key in drop)
        {
            for (var i = lines.Count - 1; i >= 0; i--)
            {
                var t = lines[i].TrimStart();
                if (t.StartsWith(key, StringComparison.OrdinalIgnoreCase)
                    && t.Length > key.Length
                    && t[key.Length..].TrimStart().StartsWith("=", StringComparison.Ordinal))
                {
                    lines.RemoveAt(i);
                }
            }
        }
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }
        File.WriteAllText(path, string.Join("\r\n", lines) + "\r\n", new UTF8Encoding(false));
    }
}

/// <summary>The pack's files, as the layer reads them.</summary>
public sealed class Pack
{
    public string Root { get; }
    public string OptionsFile => Path.Combine(Root, "options.ini");
    public string GameDirFile => Path.Combine(Root, "game-dir.txt");
    public string StateFile => Path.Combine(Root, "setup.ini");
    public string SettingsFile => Path.Combine(Root, "data", TitleId, "settings.ini");
    public string PlayLog => Path.Combine(Root, "logs", "play.log");
    public string CrashesLog => Path.Combine(Root, "data", TitleId, "crashes.log");
    public string LarpExe => Path.Combine(Root, "bin", "larp.exe");
    public string SetupExe => Path.Combine(AppContext.BaseDirectory, "LarpSetup.exe");

    public const string TitleId = "7952987A";

    public Pack(string root) => Root = root;

    /// <summary>The folder the window was started from, or the one above
    /// bin\ when it was started from there.</summary>
    public static Pack Discover()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        if (dir.Name.Equals("bin", StringComparison.OrdinalIgnoreCase) && dir.Parent is not null)
        {
            return new Pack(dir.Parent.FullName);
        }
        return new Pack(dir.FullName);
    }

    public string GameDir
    {
        get
        {
            if (!File.Exists(GameDirFile))
            {
                return string.Empty;
            }
            var lines = File.ReadAllLines(GameDirFile);
            return lines.Length > 0 ? lines[0].Trim() : string.Empty;
        }
        set
        {
            File.WriteAllText(GameDirFile, value + "\r\n", new UTF8Encoding(false));
        }
    }

    /// <summary>Whether the folder looks like the game's: an executable and
    /// the data files the game streams from. The name of the executable is
    /// not written here on purpose.</summary>
    public static bool LooksLikeGame(string dir)
    {
        if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
        {
            return false;
        }
        try
        {
            if (!Directory.EnumerateFiles(dir, "*.exe").Any())
            {
                return false;
            }
            return Directory.EnumerateFiles(dir, "*.ttpf").Any()
                || Directory.EnumerateDirectories(dir, "data", SearchOption.AllDirectories).Any();
        }
        catch
        {
            return false;
        }
    }

    public bool GameFound => LooksLikeGame(GameDir);

    public Dictionary<string, string> Options => Ini.Read(OptionsFile);
    public Dictionary<string, string> Settings => Ini.Read(SettingsFile);
    public Dictionary<string, string> State => Ini.Read(StateFile);

    public void SaveState(string language, string theme, string preset) =>
        Ini.Write(StateFile, new Dictionary<string, string>
        {
            ["language"] = language,
            ["theme"] = theme,
            ["preset"] = preset,
        });
}
