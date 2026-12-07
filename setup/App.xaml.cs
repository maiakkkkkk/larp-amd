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
        if (Array.IndexOf(args, "--light") >= 0)
        {
            var state = Path.Combine(Pack.Discover().Root, "setup.ini");
            Ini.Write(state, new System.Collections.Generic.Dictionary<string, string> { ["theme"] = "light" });
        }
        if (Array.IndexOf(args, "--lang") is var l && l >= 0 && l + 1 < args.Length)
        {
            var state = Path.Combine(Pack.Discover().Root, "setup.ini");
            Ini.Write(state, new System.Collections.Generic.Dictionary<string, string> { ["language"] = args[l + 1] });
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
