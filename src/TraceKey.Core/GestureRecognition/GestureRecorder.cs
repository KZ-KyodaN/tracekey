using System.Diagnostics;
using TraceKey.Core.Models;

namespace TraceKey.Core.GestureRecognition;

/// <summary>
/// Captures, filters jitter, and stores pointer/pen trajectory points during an active gesture.
/// </summary>
public sealed class GestureRecorder
{
    private readonly List<GesturePoint> _points = new();
    private readonly Stopwatch _stopwatch = new();

    public double JitterFilterPx { get; set; } = 2.5;
    public bool IsRecording { get; private set; }
    public IReadOnlyList<GesturePoint> Points => _points;

    public void Start()
    {
        _points.Clear();
        _stopwatch.Restart();
        IsRecording = true;
    }

    public bool AddPoint(double x, double y, float pressure = 1.0f)
    {
        if (!IsRecording) return false;

        long ts = _stopwatch.ElapsedMilliseconds;
        if (_points.Count > 0)
        {
            var last = _points[^1];
            double dist = TrajectoryUtils.Distance(last.X, last.Y, x, y);
            if (dist < JitterFilterPx)
                return false;
        }

        _points.Add(new GesturePoint(x, y, ts, pressure));
        return true;
    }

    public IReadOnlyList<GesturePoint> Stop()
    {
        IsRecording = false;
        _stopwatch.Stop();
        return _points.ToList();
    }

    public void Cancel()
    {
        IsRecording = false;
        _stopwatch.Stop();
        _points.Clear();
    }
}
