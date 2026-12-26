using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Buckets;
using ImageMagick;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

for (int i = 0; i < HashMatrix.Algorithms.Length; i++)
{
    var result = HashMatrix.Compute(i, 2, 8, 1, false);
    Check(result.Counts.Sum() == HashMatrix.Range, $"Lost keys for algorithm {i}");
    if (i == 0)
    {
        var multi = HashMatrix.Compute(i, 2, 8, 1, true);
        Check(result.Counts.SequenceEqual(multi.Counts), "Parallel counts differ");
    }
}

for (int source = 0; source < HashMatrix.Sources.Length; source++)
{
    var data = HashMatrix.Compute(4, source, 8, 2, true);
    Check(data.Counts.Sum() == 2 * HashMatrix.Range, "Wrong total");
    Check(data.Maximum == data.Counts.Max() && data.Minimum == data.Counts.Min(), "Wrong extrema");
    if (source != 2) continue;
    foreach (bool surface in new[] { false, true })
    foreach (bool color in new[] { false, true })
    {
        var pixels = Renderer.Draw(data, color, surface, 12, Camera.Home);
        Check(pixels.Distinct().Count() > 1, "Empty rendering");
        foreach (string extension in new[] { ".jpg", ".gif", ".png", ".bmp" })
        {
            using var info = new MagickImage(ImageExport.Encode(pixels, extension));
            Check(info.Width == 600 && info.Height == 600, "Bad image dimensions");
        }
    }
}
try
{
    HashMatrix.Compute(0, 2, 8, 1, true, token: new CancellationToken(true));
    throw new Exception("Ignored cancellation");
}
catch (OperationCanceledException) { }

AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions()).SetupWithoutStarting();
var window = new MainWindow();
window.Show();
T Find<T>(string name) where T : Control => window.FindControl<T>(name)!;
var run = Find<Button>("Process");
run.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
var timeout = System.Diagnostics.Stopwatch.StartNew();
while (!Find<Button>("Save").IsEnabled && timeout.Elapsed.TotalSeconds < 10)
{
    Dispatcher.UIThread.RunJobs();
    Thread.Sleep(10);
}
Check(Find<Button>("Save").IsEnabled, Find<TextBlock>("Status").Text ?? "No result");
Find<ComboBox>("Mode").SelectedIndex = 1;
Check(Find<StackPanel>("SurfaceOptions").IsVisible, "Missing camera controls");
window.Close();
Console.WriteLine("Passed computation, rendering, export, cancellation and window checks.");
