using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using static Buckets.HashMatrix;

namespace Buckets;

public partial class MainWindow : Window
{
    private HashMatrix? matrix;
    private CancellationTokenSource? active;
    private Camera camera = Camera.Home;
    private Point? last;
    private int[]? pixels;
    private WriteableBitmap? bitmap;
    private bool closed;

    public MainWindow()
    {
        InitializeComponent();
        Algorithm.ItemsSource = Algorithms.Select(f => f.Method.Name).ToArray();
        Algorithm.SelectedIndex = 4;
        Source.ItemsSource = Sources;
        Source.SelectedIndex = 0;
        Source.SelectionChanged += (_, _) => KeyLength.IsEnabled = Source.SelectedIndex < 2;
        Mode.SelectionChanged += (_, _) =>
        {
            SurfaceOptions.IsVisible = Surface;
            Hint.Text = Surface ? "Drag to pan · Right-drag to rotate · Scroll to zoom"
                                : "Brighter pixels indicate more keys per bucket.";
            Draw();
        };
        ColorMode.IsCheckedChanged += (_, _) => Draw();
        Adjustment.ValueChanged += (_, _) => Draw();
        Plot.PointerWheelChanged += (_, e) =>
        {
            if (!Surface) return;
            camera = camera with { Zoom = Math.Clamp(camera.Zoom * Math.Pow(1.12, e.Delta.Y), 0.2, 8) };
            e.Handled = true;
            Draw();
        };
        Plot.PointerPressed += (_, e) =>
        {
            if (!Surface) return;
            last = e.GetPosition(Plot);
            e.Pointer.Capture(Plot);
        };
        Plot.PointerReleased += (_, e) => { last = null; e.Pointer.Capture(null); };
        Plot.PointerCaptureLost += (_, _) => last = null;
        Plot.PointerMoved += (_, e) =>
        {
            if (!Surface || last is not Point previous) return;
            var point = e.GetCurrentPoint(Plot);
            var delta = point.Position - previous;
            last = point.Position;
            double scale = Side / Math.Max(1, Math.Min(Plot.Bounds.Width, Plot.Bounds.Height));
            if (point.Properties.IsLeftButtonPressed)
                camera = camera with { X = camera.X + delta.X * scale, Y = camera.Y + delta.Y * scale };
            else if (point.Properties.IsRightButtonPressed)
                camera = camera with { Angle = camera.Angle + delta.X / 100,
                    Tilt = Math.Clamp(camera.Tilt + delta.Y / 100, 0.08, 1.5) };
            Draw();
        };
        Closed += (_, _) => { closed = true; active?.Cancel(); bitmap?.Dispose(); };
    }

    private bool Surface => Mode.SelectedIndex == 1;

    private async void Run(object? sender, RoutedEventArgs e)
    {
        if (active != null) { active.Cancel(); return; }
        int algorithm = Algorithm.SelectedIndex, source = Source.SelectedIndex;
        int length = 8;
        if (!int.TryParse(LoadFactor.Text, out int load) || load < 1 ||
            (source < 2 && (!int.TryParse(KeyLength.Text, out length) || length is < 1 or > 65536)))
        {
            Status.Text = "Enter a positive whole load multiplier and a key length from 1 to 65,536.";
            return;
        }
        bool parallel = ParallelMode.IsChecked == true;
        using var job = new CancellationTokenSource();
        active = job;
        Inputs.IsEnabled = false;
        Process.Content = "Cancel";
        ProgressBar.Value = 0;
        Status.Text = $"Processing {(long)HashMatrix.Range * load:N0} keys…";
        var progress = new Progress<int>(p =>
        {
            if (active == job) ProgressBar.Value = Math.Max(p, ProgressBar.Value);
        });
        try
        {
            var timer = Stopwatch.StartNew();
            var result = await Task.Run(() => Compute(algorithm, source, length, load, parallel, progress, job.Token));
            job.Token.ThrowIfCancellationRequested();
            matrix = result;
            Draw();
            Heading.Text = $"{Algorithms[algorithm].Method.Name} · {Sources[source]}";
            Stats.Text = $"{result.Total:N0} keys     Lightest {result.Minimum:N0}     Heaviest {result.Maximum:N0}";
            Status.Text = $"Completed in {timer.Elapsed.TotalSeconds:N2} s";
            ProgressBar.Value = 100;
        }
        catch (OperationCanceledException) { Status.Text = "Canceled"; }
        catch (Exception ex) { Status.Text = ex.Message; }
        finally
        {
            active = null;
            Inputs.IsEnabled = true;
            Process.Content = "Process image";
        }
    }

    private void Reset(object? sender, RoutedEventArgs e)
    {
        camera = Camera.Home;
        Draw();
    }

    private void Draw()
    {
        if (closed || matrix == null) return;
        pixels = Renderer.Draw(matrix, ColorMode.IsChecked == true, Surface,
            Math.Clamp((int)(Adjustment.Value ?? 12), 1, 32767), camera);
        bitmap ??= new WriteableBitmap(new PixelSize(Side, Side), new Vector(96, 96),
            PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using (var frame = bitmap.Lock())
            for (int y = 0; y < Side; y++)
                Marshal.Copy(pixels, y * Side, frame.Address + y * frame.RowBytes, Side);
        Plot.Source = bitmap;
        Plot.InvalidateVisual();
        Placeholder.IsVisible = false;
        Save.IsEnabled = true;
    }

    private async void SaveImage(object? sender, RoutedEventArgs e)
    {
        if (pixels is not { } snapshot) return;
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save bucket image", SuggestedFileName = "Buckets", DefaultExtension = "png",
                FileTypeChoices = new[] { "png", "jpg", "bmp", "gif" }.Select(ext =>
                    new FilePickerFileType(ext.ToUpperInvariant()) { Patterns = ["*." + ext] }).ToArray()
            });
            if (file == null) return;
            var bytes = ImageExport.Encode(snapshot, Path.GetExtension(file.Name));
            await using var stream = await file.OpenWriteAsync();
            if (stream.CanSeek) stream.SetLength(0);
            await stream.WriteAsync(bytes);
            Status.Text = $"Saved {file.Name}";
        }
        catch (Exception ex) { Status.Text = $"Save failed. {ex.Message}"; }
    }
}
