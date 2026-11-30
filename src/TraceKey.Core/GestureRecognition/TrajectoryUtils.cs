using TraceKey.Core.Models;

namespace TraceKey.Core.GestureRecognition;

/// <summary>
/// Geometric and kinematic utilities for gesture trajectory processing.
/// </summary>
public static class TrajectoryUtils
{
    public static double Distance(double x1, double y1, double x2, double y2)
    {
        double dx = x2 - x1;
        double dy = y2 - y1;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    public static double PathLength(IReadOnlyList<(double X, double Y)> points)
    {
        double total = 0;
        for (int i = 1; i < points.Count; i++)
            total += Distance(points[i - 1].X, points[i - 1].Y, points[i].X, points[i].Y);
        return total;
    }

    /// <summary>
    /// Resamples a 2D polyline into <paramref name="count"/> equidistant points.
    /// </summary>
    public static List<(double X, double Y)> Resample(IReadOnlyList<(double X, double Y)> points, int count)
    {
        var result = new List<(double X, double Y)>(count);
        if (points.Count == 0) return result;
        if (points.Count == 1 || count <= 1)
        {
            for (int i = 0; i < count; i++) result.Add(points[0]);
            return result;
        }

        double totalLength = PathLength(points);
        if (totalLength < 1e-6)
        {
            for (int i = 0; i < count; i++) result.Add(points[0]);
            return result;
        }

        double step = totalLength / (count - 1);
        double accumulated = 0;
        result.Add(points[0]);

        var prev = points[0];
        int idx = 1;
        while (idx < points.Count && result.Count < count)
        {
            var curr = points[idx];
            double segLen = Distance(prev.X, prev.Y, curr.X, curr.Y);

            if (accumulated + segLen >= step)
            {
                double t = (step - accumulated) / Math.Max(segLen, 1e-9);
                double nx = prev.X + t * (curr.X - prev.X);
                double ny = prev.Y + t * (curr.Y - prev.Y);
                var nextPt = (nx, ny);
                result.Add(nextPt);
                prev = nextPt;
                accumulated = 0;
            }
            else
            {
                accumulated += segLen;
                prev = curr;
                idx++;
            }
        }

        while (result.Count < count)
            result.Add(points[^1]);

        return result;
    }

    /// <summary>
    /// Computes average point-to-point Euclidean distance between two equal-length resampled paths.
    /// </summary>
    public static double MeanPointDistance(
        IReadOnlyList<(double X, double Y)> a,
        IReadOnlyList<(double X, double Y)> b)
    {
        int n = Math.Min(a.Count, b.Count);
        if (n == 0) return double.MaxValue;

        double sum = 0;
        for (int i = 0; i < n; i++)
            sum += Distance(a[i].X, a[i].Y, b[i].X, b[i].Y);

        return sum / n;
    }

    /// <summary>
    /// Computes turning angle (radians, 0..PI) at point <paramref name="index"/>.
    /// Higher values indicate sharper corners (intentional key pivots).
    /// </summary>
    public static double TurningAngle(IReadOnlyList<GesturePoint> points, int index)
    {
        if (index <= 0 || index >= points.Count - 1) return 0;

        double v1x = points[index].X - points[index - 1].X;
        double v1y = points[index].Y - points[index - 1].Y;
        double v2x = points[index + 1].X - points[index].X;
        double v2y = points[index + 1].Y - points[index].Y;

        double m1 = Math.Sqrt(v1x * v1x + v1y * v1y);
        double m2 = Math.Sqrt(v2x * v2x + v2y * v2y);
        if (m1 < 1e-5 || m2 < 1e-5) return 0;

        double cos = Math.Clamp((v1x * v2x + v1y * v2y) / (m1 * m2), -1.0, 1.0);
        return Math.Acos(cos);
    }
}
