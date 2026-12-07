using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LarpSetup;

public partial class MainWindow : Window
{
    private const string IssueUrl = "https://github.com/iceboeing/larp-amd-community/issues/new";
    private const string ReportUrl = "https://github.com/iceboeing/larp-amd-community/issues";

    private static readonly string[] Resolutions =
        { "default", "3840x2160", "5120x1440", "3440x1440", "2560x1440", "1920x1080", "1664x936", "1280x720" };
    private static readonly string[] Upscalers = { "default", "fsr", "dlss", "dittosr", "off" };
    private static readonly string[] Modes =
        { "default", "native", "ultra quality", "quality", "balanced", "performance", "ultra performance" };
    private static readonly string[] Sharpenings = { "default", "off", "0.1", "0.2", "0.3", "0.5", "0.8", "1" };
    private static readonly string[] FgCounts = { "default", "off", "2x", "3x", "4x", "5x", "6x" };
    private static readonly string[] FgGensAll = { "default", "mvfg", "fsr", "xess", "dlss", "dittosr" };
    private static readonly string[] Caps = { "30", "40", "60" };
    private static readonly string[] Budgets = { "default", "2400", "3000", "4000", "5000" };
    private static readonly string[] Textures = { "default", "full", "1 level down", "2 levels down" };

    private readonly Pack _pack = Pack.Discover();
    private readonly Capabilities _caps;

    /// <summary>Flags for the language list. Windows draws these itself, so no
    /// image ships for them.</summary>
    private static readonly Dictionary<string, string> Flags = new()
    {
        ["pt"] = "\U0001F1E7\U0001F1F7", ["en"] = "\U0001F1FA\U0001F1F8", ["es"] = "\U0001F1EA\U0001F1F8",
        ["de"] = "\U0001F1E9\U0001F1EA", ["fr"] = "\U0001F1EB\U0001F1F7", ["it"] = "\U0001F1EE\U0001F1F9",
    };
    private string _lang = "en";
    private string _theme = "dark";
    private string _page = "start";

    private readonly Dictionary<string, TextBlock> _titles = new();
    private readonly Dictionary<string, string> _titleKeys = new();

    public MainWindow()
    {
        InitializeComponent();
        _caps = Capabilities.Read(_pack.LarpExe);
        LoadState();
        BuildLanguages();
        ApplyTheme();
        ApplyLanguage();
        LoadValues();
        Wire();
        ShowPage("start");
        Title = "larp setup";
    }

    // ------------------------------------------------------------------ state
    private void LoadState()
    {
        var state = _pack.State;
        _lang = state.TryGetValue("language", out var l) && Locales.Strings.ContainsKey(l) ? l : Locales.FromSystem();
        _theme = state.TryGetValue("theme", out var t) && (t == "light" || t == "dark") ? t : "dark";
        if (state.TryGetValue("preset", out var p) && (p == "s" || p == "x" || p == "c"))
        {
            _preset = p;
        }
    }

    private string _preset = "s";

    /// <summary>A release this window or the pack has above what is running.</summary>
    private Updates.Release? _setupUpdate;
    private Updates.Release? _packUpdate;
    private bool _checking;

    private string T(string key) => Locales.Text(_lang, key);

    // ------------------------------------------------------------------ theme
    private static readonly Dictionary<string, Dictionary<string, string>> Themes = new()
    {
        ["dark"] = new()
        {
            ["bg"] = "#0F1115", ["sidebar"] = "#14171D", ["card"] = "#171A21", ["card2"] = "#1C2029",
            ["border"] = "#252A34", ["text"] = "#E6E8EE", ["subtle"] = "#98A1B2",
            ["accent"] = "#E4552D", ["accentText"] = "#FFFFFF", ["ok"] = "#43B581", ["hover"] = "#20242D",
        },
        ["light"] = new()
        {
            ["bg"] = "#F3F4F7", ["sidebar"] = "#FFFFFF", ["card"] = "#FFFFFF", ["card2"] = "#F2F4F7",
            ["border"] = "#E1E5EB", ["text"] = "#12151C", ["subtle"] = "#5A6371",
            ["accent"] = "#C8412A", ["accentText"] = "#FFFFFF", ["ok"] = "#1F8A5B", ["hover"] = "#EDEFF3",
        },
    };

    private void ApplyTheme()
    {
        foreach (var pair in Themes[_theme])
        {
            var colour = (Color)ColorConverter.ConvertFromString(pair.Value);
            Resources[pair.Key] = new SolidColorBrush(colour);
        }
        var dark = _theme == "dark";
        ThemeSwitch.IsChecked = !dark;
        try
        {
            var hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                var on = dark ? 1 : 0;
                _ = DwmSetWindowAttribute(hwnd, 20, ref on, 4);
                _ = DwmSetWindowAttribute(hwnd, 19, ref on, 4);
            }
        }
        catch
        {
            // an older Windows: the title bar keeps the system's colours
        }
        _pack.SaveState(_lang, _theme, _preset);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        ApplyTheme();
    }

    // --------------------------------------------------------------- language
    private void BuildLanguages()
    {
        LangCombo.Items.Clear();
        foreach (var code in Locales.Order)
        {
            var item = new ComboBoxItem
            {
                Content = Flags[code] + "  " + Locales.NativeNames[code],
                Tag = code,
                ToolTip = code.ToUpperInvariant(),
            };
            if (code == _lang)
            {
                item.IsSelected = true;
            }
            LangCombo.Items.Add(item);
        }
        LangCombo.SelectionChanged += (_, _) =>
        {
            if (LangCombo.SelectedItem is not ComboBoxItem { Tag: string code } || code == _lang)
            {
                return;
            }
            _lang = code;
            _pack.SaveState(_lang, _theme, _preset);
            ApplyLanguage();
        };
    }

    private void ApplyLanguage()
    {
        AppName.Text = T("app_name");
        AppSub.Text = T("app_sub");
        NavStart.Content = T("nav_start");
        NavPicture.Content = T("nav_picture");
        NavFg.Content = T("nav_fg");
        NavPerf.Content = T("nav_perf");
        NavReport.Content = T("nav_report");

        GameCardTitle.Text = T("game_card");
        GameCardHint.Text = T("game_desc");
        BrowseButton.Content = T("browse");
        PresetCardTitle.Text = T("preset_card");
        PresetCardHint.Text = T("preset_sub");

        ResCardTitle.Text = T("resolution_card");
        ResCardHint.Text = T("resolution_hint");
        UpscalerCardTitle.Text = T("upscaler_card");
        UpscalerCardHint.Text = T("upscaler_hint");
        ModeCardTitle.Text = T("mode");
        ModeCardHint.Text = T("mode_hint");
        SharpCardTitle.Text = T("sharp_card");
        SharpCardHint.Text = T("sharp_hint");
        TextureCardTitle.Text = T("texture_card");
        TextureCardHint.Text = T("texture_hint");

        FgCountTitle.Text = T("fg_count_card");
        FgCountHint.Text = T("fg_count_hint");
        FgGenTitle.Text = T("fg_gen_card");
        FgGenHint.Text = T("fg_gen_hint");

        CapCardTitle.Text = T("cap_card");
        CapCardHint.Text = T("cap_hint");
        BudgetCardTitle.Text = T("budget_card");
        BudgetCardHint.Text = T("budget_hint");
        GpuCardTitle.Text = T("gpu_card");
        GpuCardHint.Text = T("gpu_hint");

        LogsCardTitle.Text = T("logs_card");
        LogsCardHint.Text = T("logs_hint");
        OpenLogsButton.Content = T("open_logs");
        ZipLogsButton.Content = T("save_logs");
        ReportCardTitle.Text = T("report_card");
        ReportCardHint.Text = T("report_hint");
        IssueButton.Content = T("open_issue");

        RestartNote.Text = T("restart_note");
        SaveButton.Content = T("save");
        PlayButton.Content = T("play");
        if (_updateLabel.Length == 0)
        {
            _updateLabel = T("update_check");
        }
        UpdateLabel.Text = _updateLabel;

        ShowPage(_page);
        LoadValues();
        UpdateGameStatus();
    }

    /// <summary>Opens a page by name, for --page in the screenshot mode.</summary>
    public void Navigate(string page) => ShowPage(page);

    /// <summary>Picks values, saves, and prints what the files then hold: the
    /// path the Save button takes, without somebody clicking it.</summary>
    public string SaveForTest()
    {
        void Pick(Panel panel, string value)
        {
            foreach (var child in panel.Children)
            {
                if (child is RadioButton pill && (string)pill.Tag == value)
                {
                    pill.IsChecked = true;
                }
            }
        }
        Pick(ResPills, "1920x1080");
        Pick(UpscalerPills, "fsr");
        Pick(ModePills, "balanced");
        Pick(SharpPills, "0.2");
        Pick(TexturePills, "2 levels down");
        Pick(FgCountPills, "2x");
        Pick(CapPills, "40");
        Pick(BudgetPills, "default");
        GpuSwitch.IsChecked = true;
        Save();

        var settings = Ini.Read(_pack.SettingsFile);
        var options = Ini.Read(_pack.OptionsFile);
        var lines = new List<string> { "generators: " + string.Join(", ", _caps.Generators()) };
        foreach (var key in new[] { "resolution", "upscaler", "upscaler_mode", "upscaler_sharpening",
                                    "frame_generation", "frame_generator", "texture_detail" })
        {
            lines.Add(key + " = " + (settings.TryGetValue(key, out var v) ? v : "(missing)"));
        }
        foreach (var key in new[] { "frame_rate", "stream_budget", "gpu_debug" })
        {
            lines.Add(key + " = " + (options.TryGetValue(key, out var v) ? v : "(missing)"));
        }
        // the theme, both ways: this is how the window failed to come back
        ThemeSwitch.IsChecked = true;
        SetThemeFromSwitch();
        var afterLight = _theme;
        ThemeSwitch.IsChecked = false;
        SetThemeFromSwitch();
        lines.Add("theme: dark -> " + afterLight + " -> " + _theme);
        lines.Add("theme = " + _theme + ", language = " + _lang);
        var report = string.Join(Environment.NewLine, lines);
        File.WriteAllText(Path.Combine(_pack.Root, "setup-selftest.txt"), report);
        return report;
    }

    // ----------------------------------------------------------------- values
    private string _updateLabel = "";

    private void SetUpdateState(string label, string colour)
    {
        _updateLabel = label;
        UpdateLabel.Text = label;
        UpdateDot.Fill = (Brush)Resources[colour];
    }

    private void ShowPage(string page)
    {
        _page = page;
        PageStart.Visibility = page == "start" ? Visibility.Visible : Visibility.Collapsed;
        PagePicture.Visibility = page == "picture" ? Visibility.Visible : Visibility.Collapsed;
        PageFg.Visibility = page == "fg" ? Visibility.Visible : Visibility.Collapsed;
        PagePerf.Visibility = page == "perf" ? Visibility.Visible : Visibility.Collapsed;
        PageReport.Visibility = page == "report" ? Visibility.Visible : Visibility.Collapsed;

        NavStart.IsChecked = page == "start";
        NavPicture.IsChecked = page == "picture";
        NavFg.IsChecked = page == "fg";
        NavPerf.IsChecked = page == "perf";
        NavReport.IsChecked = page == "report";

        HeaderTitle.Text = T(page switch
        {
            "start" => "start_title",
            "picture" => "picture_title",
            "fg" => "fg_title",
            "perf" => "perf_title",
            _ => "report_title",
        });
        HeaderSub.Text = T(page switch
        {
            "start" => "start_sub",
            "picture" => "picture_sub",
            "fg" => "fg_sub",
            "perf" => "perf_sub",
            _ => "report_sub",
        });
    }

    private void LoadValues()
    {
        _loading = true;
        try
        {
            LoadValuesCore();
        }
        finally
        {
            _loading = false;
        }
    }

    private void LoadValuesCore()
    {
        var options = _pack.Options;
        var settings = _pack.Settings;

        GamePath.Text = _pack.GameDir;
        UpdateGameStatus();

        Fill(PresetPills, new[] { "s", "x", "c" }, _preset, "preset", value =>
        {
            _preset = value;
            _pack.SaveState(_lang, _theme, _preset);
            ApplyPreset(value);
            LoadValues();
            SavedText.Text = T("saved");
        }, new Dictionary<string, string>
        {
            ["s"] = T("preset_s"), ["x"] = T("preset_x"), ["c"] = T("preset_c"),
        });

        var auto = T("auto_");
        Fill(ResPills, Resolutions, Get(settings, "resolution", "default"), "res",
            v => _pending["resolution"] = v, new Dictionary<string, string> { ["default"] = auto });
        Fill(UpscalerPills, Upscalers, Get(settings, "upscaler", "default"), "ups",
            v => _pending["upscaler"] = v, new Dictionary<string, string>
            {
                ["default"] = auto, ["fsr"] = "FSR", ["dlss"] = "DLSS", ["dittosr"] = "DittoSR", ["off"] = T("off"),
            });
        Fill(ModePills, Modes, Get(settings, "upscaler_mode", "default"), "mode",
            v => _pending["upscaler_mode"] = v, new Dictionary<string, string> { ["default"] = auto });
        Fill(SharpPills, Sharpenings, Get(settings, "upscaler_sharpening", "default"), "sharp",
            v => _pending["upscaler_sharpening"] = v, new Dictionary<string, string> { ["default"] = auto });
        Fill(TexturePills, Textures, Get(settings, "texture_detail", "default"), "tex",
            v => _pending["texture_detail"] = v, new Dictionary<string, string>
            {
                ["default"] = auto, ["full"] = T("texture_full"),
                ["1 level down"] = T("texture_1"), ["2 levels down"] = T("texture_2"),
            });
        Fill(FgCountPills, FgCounts, Get(settings, "frame_generation", "default"), "fgc",
            v => _pending["frame_generation"] = v, new Dictionary<string, string>
            {
                ["default"] = auto, ["off"] = T("off"),
            });
        Fill(FgGenPills, _caps.Generators().ToArray(), Get(settings, "frame_generator", "default"), "fgg",
            v => _pending["frame_generator"] = v, new Dictionary<string, string>
            {
                ["default"] = auto, ["mvfg"] = "MVFG", ["fsr"] = "FSR", ["xess"] = "XeSS", ["dlss"] = "DLSS",
                ["dittosr"] = "DittoSR",
            });

        Fill(CapPills, Caps, Get(options, "frame_rate", "30"), "cap",
            v => _pending["frame_rate"] = v, new Dictionary<string, string>());
        Fill(BudgetPills, Budgets, Get(options, "stream_budget", "default"), "budget",
            v => _pending["stream_budget"] = v, new Dictionary<string, string>
            {
                ["default"] = T("auto_mb"), ["2400"] = "2400 MB", ["3000"] = "3000 MB",
                ["4000"] = "4000 MB", ["5000"] = "5000 MB",
            });
        GpuSwitch.IsChecked = Get(options, "gpu_debug", "on") == "on";

        LogsStatus.Text = File.Exists(_pack.PlayLog) ? "" : T("logs_missing");
    }

    private readonly Dictionary<string, string> _pending = new();

    /// <summary>While the window is filling its pills from the files, the
    /// pills' own handlers must not run: one of them reads the files again.</summary>
    private bool _loading;

    private static string Get(Dictionary<string, string> values, string key, string fallback) =>
        values.TryGetValue(key, out var value) ? value : fallback;

    private void Fill(Panel panel, string[] items, string current, string group, Action<string> picked,
        Dictionary<string, string> labels)
    {
        panel.Children.Clear();
        if (current.Length > 0
            && !items.Any(i => string.Equals(i, current, StringComparison.OrdinalIgnoreCase)))
        {
            items = items.Append(current).ToArray();
        }
        RadioButton? first = null;
        RadioButton? match = null;
        foreach (var item in items)
        {
            var pill = new RadioButton
            {
                Style = (Style)Resources["Pill"],
                Tag = item,
                GroupName = group,
                Content = labels.TryGetValue(item, out var label) ? label : item,
            };
            var value = item;
            pill.Checked += (_, _) =>
            {
                if (!_loading)
                {
                    picked(value);
                }
            };
            first ??= pill;
            if (string.Equals(item, current, StringComparison.OrdinalIgnoreCase))
            {
                match = pill;
            }
            panel.Children.Add(pill);
        }
        if (match is not null)
        {
            match.IsChecked = true;
        }
        else if (first is not null)
        {
            first.IsChecked = true;
        }
    }

    private string Checked(Panel panel)
    {
        foreach (var child in panel.Children)
        {
            if (child is RadioButton { IsChecked: true } pill)
            {
                return (string)pill.Tag;
            }
        }
        return string.Empty;
    }

    private void ApplyPreset(string preset)
    {
        var settings = new Dictionary<string, string>
        {
            ["upscaler"] = "fsr",
            ["upscaler_mode"] = "quality",
            ["upscaler_sharpening"] = "0.2",
            ["frame_generation"] = "2x",
            ["frame_generator"] = "mvfg",
        };
        var options = new Dictionary<string, string>();
        switch (preset)
        {
            case "s":
                settings["resolution"] = "1920x1080";
                settings["texture_detail"] = "2 levels down";
                options["frame_rate"] = "30";
                options["stream_budget"] = "default";
                break;
            case "x":
                settings["resolution"] = "3840x2160";
                settings["texture_detail"] = "full";
                options["frame_rate"] = "40";
                options["stream_budget"] = "default";
                break;
            default:
                return;
        }
        Ini.Write(_pack.SettingsFile, settings, "darner_mouse");
        Ini.Write(_pack.OptionsFile, options);
    }

    private void UpdateGameStatus()
    {
        var dir = GamePath.Text.Trim();
        if (dir.Length == 0)
        {
            GameStatus.Text = T("game_empty");
            PlayButton.IsEnabled = false;
            return;
        }
        var ok = Pack.LooksLikeGame(dir);
        GameStatus.Text = ok ? T("game_ok") : T("game_bad");
        PlayButton.IsEnabled = ok;
    }

    // ----------------------------------------------------------------- events
    private void Wire()
    {
        NavStart.Checked += (_, _) => ShowPage("start");
        NavPicture.Checked += (_, _) => ShowPage("picture");
        NavFg.Checked += (_, _) => ShowPage("fg");
        NavPerf.Checked += (_, _) => ShowPage("perf");
        NavReport.Checked += (_, _) => ShowPage("report");

        // both ways: Unchecked never fires Checked, which is why the window
        // could go to light and never come back
        ThemeSwitch.Checked += (_, _) => SetThemeFromSwitch();
        ThemeSwitch.Unchecked += (_, _) => SetThemeFromSwitch();

        BrowseButton.Click += (_, _) =>
        {
            var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = T("pick"),
                UseDescriptionForTitle = true,
                ShowNewFolderButton = false,
            };
            var current = GamePath.Text.Trim();
            if (current.Length > 0 && Directory.Exists(current))
            {
                dialog.SelectedPath = current;
            }
            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                GamePath.Text = dialog.SelectedPath;
                UpdateGameStatus();
            }
        };

        GamePath.LostFocus += (_, _) => UpdateGameStatus();

        SaveButton.Click += (_, _) => Save();
        PlayButton.Click += (_, _) =>
        {
            Save();
            Launch();
        };

        OpenLogsButton.Click += (_, _) =>
        {
            if (File.Exists(_pack.PlayLog))
            {
                Process.Start(new ProcessStartInfo("notepad.exe", '"' + _pack.PlayLog + '"') { UseShellExecute = true });
            }
            else
            {
                LogsStatus.Text = T("logs_missing");
            }
        };

        ZipLogsButton.Click += (_, _) => ZipLogs();

        IssueButton.Click += (_, _) => Open(IssueUrl);

        UpdateButton.Click += async (_, _) =>
        {
            if (_setupUpdate is not null)
            {
                await SelfUpdateAsync(_setupUpdate);
            }
            else if (_packUpdate is not null)
            {
                Updates.Open(_packUpdate.Url);
            }
            else
            {
                await CheckUpdatesAsync();
            }
        };

    }

    private void SetThemeFromSwitch()
    {
        var wanted = ThemeSwitch.IsChecked == true ? "light" : "dark";
        if (wanted == _theme)
        {
            return;
        }
        _theme = wanted;
        ApplyTheme();
    }

    private void Save()
    {
        var settings = new Dictionary<string, string>();
        void Take(Panel panel, string key)
        {
            var value = Checked(panel);
            if (value.Length > 0)
            {
                settings[key] = value;
            }
        }
        Take(ResPills, "resolution");
        Take(UpscalerPills, "upscaler");
        Take(ModePills, "upscaler_mode");
        Take(SharpPills, "upscaler_sharpening");
        Take(TexturePills, "texture_detail");
        Take(FgCountPills, "frame_generation");
        Take(FgGenPills, "frame_generator");
        Ini.Write(_pack.SettingsFile, settings, "darner_mouse");

        var options = new Dictionary<string, string>();
        var cap = Checked(CapPills);
        if (cap.Length > 0)
        {
            options["frame_rate"] = cap;
        }
        var budget = Checked(BudgetPills);
        if (budget.Length > 0)
        {
            options["stream_budget"] = budget;
        }
        options["gpu_debug"] = GpuSwitch.IsChecked == true ? "on" : "off";
        Ini.Write(_pack.OptionsFile, options);

        var dir = GamePath.Text.Trim();
        if (dir.Length > 0)
        {
            _pack.GameDir = dir;
        }
        _pack.SaveState(_lang, _theme, _preset);
        UpdateGameStatus();
        SavedText.Text = T("saved") + "  " + DateTime.Now.ToString("HH:mm:ss");
    }

    private void Launch()
    {
        var console = _preset == "x" ? "series-x.cmd" : "series-s.cmd";
        var target = Path.Combine(_pack.Root, console);
        if (!File.Exists(target))
        {
            MessageBox.Show(this, target, "larp setup");
            return;
        }
        Process.Start(new ProcessStartInfo(target) { WorkingDirectory = _pack.Root, UseShellExecute = true });
        Close();
    }

    private void ZipLogs()
    {
        try
        {
            var logs = Path.Combine(_pack.Root, "logs");
            Directory.CreateDirectory(logs);
            var name = "larp-logs-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".zip";
            var path = Path.Combine(logs, name);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                foreach (var file in new[] { _pack.PlayLog, _pack.CrashesLog, _pack.OptionsFile, _pack.SettingsFile })
                {
                    if (File.Exists(file))
                    {
                        zip.CreateEntryFromFile(file, Path.GetFileName(file));
                    }
                }
            }
            LogsStatus.Text = T("zip_done") + ": " + name;
            Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"") { UseShellExecute = true });
        }
        catch (Exception e)
        {
            LogsStatus.Text = T("no_zip") + " (" + e.Message + ")";
        }
    }

    /// <summary>Asks both repositories what the newest release is: this window's
    /// own, and the pack's. The button then offers the one that applies.</summary>
    public async Task CheckUpdatesAsync()
    {
        if (_checking)
        {
            return;
        }
        _checking = true;
        SetUpdateState(T("update_checking"), "subtle");
        try
        {
            var setup = await Updates.LatestAsync("maiakkkkkk/larp-amd", "LarpSetup");
            var pack = await Updates.LatestAsync("iceboerg00/larp-amd");
            _setupUpdate = setup is not null && Updates.IsNewer(setup.Tag, "v" + Updates.Version) ? setup : null;
            _packUpdate = pack;

            if (_setupUpdate is not null)
            {
                SetUpdateState(T("update_setup") + _setupUpdate.Tag, "accent");
                UpdateButton.ToolTip = T("update_download");
                return;
            }
            if (_packUpdate is not null)
            {
                SetUpdateState(T("update_pack") + _packUpdate.Tag, "accent");
                UpdateButton.ToolTip = _packUpdate.Name;
                return;
            }
            SetUpdateState(T("update_current") + " (" + Updates.Version + ")", "ok");
            File.WriteAllText(Path.Combine(_pack.Root, "setup-update-check.txt"),
                "setup: " + (setup is null ? "(unreadable)" : setup.Tag) + Environment.NewLine
                + "pack: " + (pack is null ? "(unreadable)" : pack.Tag) + Environment.NewLine
                + "label: " + _updateLabel);
            UpdateButton.ToolTip = "";
        }
        finally
        {
            _checking = false;
        }
    }

    private async Task SelfUpdateAsync(Updates.Release release)
    {
        if (release.AssetUrl is null)
        {
            Updates.Open(release.Url);
            return;
        }
        SetUpdateState(T("update_checking"), "subtle");
        var (ok, path, why) = await Updates.DownloadAsync(release.AssetUrl, "LarpSetup-new.exe");
        if (!ok)
        {
            SetUpdateState(T("update_failed"), "accent");
            UpdateButton.ToolTip = why;
            return;
        }
        var target = Path.Combine(_pack.Root, "LarpSetup.exe");
        if (!Updates.ReplaceSelf(path, target, out var replaceWhy))
        {
            SetUpdateState(T("update_failed"), "accent");
            UpdateButton.ToolTip = replaceWhy;
            return;
        }
        SetUpdateState(T("update_restart"), "ok");
        // the window closes so the script can swap the file it is running from
        Application.Current.Shutdown();
    }

    private static void Open(string url) =>
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
}
