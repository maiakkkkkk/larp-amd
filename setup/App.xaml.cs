using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace LarpSetup;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var args = e.Args;

        // --shot <file.png>: renders the window off the screen and closes, so
        // the layout can be checked without someone at the keyboard.
        var shotAt = Array.IndexOf(args, "--shot");
        var page = Array.IndexOf(args, "--page") is var p && p >= 0 && p + 1 < args.Length ? args[p + 1] : null;
        foreach (var (flag, theme) in new[] { ("--light", "light"), ("--dark", "dark") })
        {
            if (Array.IndexOf(args, flag) >= 0)
            {
                var state = Path.Combine(Pack.Discover().Root, "setup.ini");
                Ini.Write(state, new System.Collections.Generic.Dictionary<string, string> { ["theme"] = theme });
            }
        }
        if (Array.IndexOf(args, "--lang") is var l && l >= 0 && l + 1 < args.Length)
        {
            var state = Path.Combine(Pack.Discover().Root, "setup.ini");
            Ini.Write(state, new System.Collections.Generic.Dictionary<string, string> { ["language"] = args[l + 1] });
        }

        // --check: the update check without a window, so it can be run from a
        // script. It never runs the UI's own path: awaiting from a blocked
        // dispatcher thread deadlocks.
        if (Array.IndexOf(args, "--check") >= 0)
        {
            var pack = Pack.Discover();
            var setupRelease = Updates.LatestAsync("maiakkkkkk/larp-amd", "LarpSetup").GetAwaiter().GetResult();
            var packRelease = Updates.LatestAsync("iceboerg00/larp-amd").GetAwaiter().GetResult();
            var lines = new[]
            {
                "version: " + Updates.Version,
                "setup: " + (setupRelease is null ? "(unreadable)" : setupRelease.Tag + " " + setupRelease.Url),
                "pack: " + (packRelease is null ? "(unreadable)" : packRelease.Tag + " " + packRelease.Url),
                "setup is newer: " + (setupRelease is not null && Updates.IsNewer(setupRelease.Tag, "v" + Updates.Version)),
            };
            File.WriteAllText(Path.Combine(pack.Root, "setup-update-check.txt"), string.Join(Environment.NewLine, lines));
            Shutdown();
            return;
        }

        var window = new MainWindow();
        if (Array.IndexOf(args, "--save") >= 0)
        {
            window.SaveForTest();
            window.Close();
            Shutdown();
            return;
        }
        if (shotAt < 0 || shotAt + 1 >= args.Length)
        {
            window.ShowDialog();
            return;
        }

        if (page is not null)
        {
            window.Navigate(page);
        }
        var path = args[shotAt + 1];
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -20000;
        window.Top = -20000;
        window.Show();
        window.UpdateLayout();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Render);

        var width = (int)Math.Ceiling(window.ActualWidth);
        var height = (int)Math.Ceiling(window.ActualHeight);
        var bitmap = new RenderTargetBitmap(Math.Max(width, 1), Math.Max(height, 1), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(window);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using (var stream = File.Create(path))
        {
            encoder.Save(stream);
        }
        window.Close();
        Shutdown();
    }
}
