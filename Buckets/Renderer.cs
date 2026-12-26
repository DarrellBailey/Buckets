using static Buckets.HashMatrix;

namespace Buckets;

public readonly record struct Camera(double Angle, double Tilt, double Zoom, double X, double Y)
{
    public static Camera Home => new(Math.PI / 4, 0.6, 1, 0, 0);
}

public static class Renderer
{
    // Opaque BGRA pixels for both the displayed bitmap and the exported image.
    public static int[] Draw(HashMatrix data, bool color, bool surface, int adjustment, Camera view)
    {
        var pixels = new int[HashMatrix.Range];
        var palette = new int[256];
        for (int i = 0; i < palette.Length; i++)
        {
            int rgb = i * 0x010101;
            if (color)
            {
                // Dark blue through cyan to gold.
                int r = Math.Clamp(3 * i - 300, 0, 255);
                int g = Math.Min(2 * i, 218);
                int b = Math.Clamp(Math.Min(i * 4, 485 - 2 * i), 36, 244);
                rgb = (r << 16) | (g << 8) | b;
            }
            palette[i] = unchecked((int)0xff000000) | rgb;
        }

        int Shade(long value) => palette[(int)Math.Round(255.0 * value / data.Maximum)];
        if (!surface)
        {
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Shade(data.Counts[i]);
            return pixels;
        }

        Array.Fill(pixels, unchecked((int)0xff151c28));
        double cos = Math.Cos(view.Angle), sin = Math.Sin(view.Angle);
        double scale = 0.66 * view.Zoom;
        double rise = 180 * scale * Math.Cos(view.Tilt) * 12 / adjustment;
        double slope = scale * Math.Sin(view.Tilt);

        // Sweep each sight line from near to far. Only draw the portion of a
        // column above the current horizon, so nearer peaks hide distant ones.
        for (int x = 0; x < Side; x++)
        {
            double u = (x - Side / 2 - view.X) / scale;
            int horizon = Side;
            for (int depth = 425; depth >= -425 && horizon > 0; depth--)
            {
                int a = (int)Math.Floor(300 + u * cos - depth * sin);
                int b = (int)Math.Floor(300 + u * sin + depth * cos);
                if ((uint)a >= Side || (uint)b >= Side) continue;
                long value = data.Counts[b * Side + a];
                double floor = 345 + view.Y + depth * slope;
                int top = Math.Clamp((int)(floor - rise * value / data.Maximum), 0, Side);
                if (top >= horizon) continue;
                int bottom = Math.Min(horizon, (int)Math.Ceiling(floor + slope + 1));
                int shade = Shade(value);
                for (int y = top; y < bottom; y++) pixels[y * Side + x] = shade;
                horizon = top;
            }
        }
        return pixels;
    }
}
